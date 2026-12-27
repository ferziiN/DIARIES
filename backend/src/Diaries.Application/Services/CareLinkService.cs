using System.Text.Json;
using Diaries.Application.Abstractions;
using Diaries.Application.DTOs;
using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Application.Services;

// Gerencia vínculos terapêuticos (CareLinks) entre pacientes e profissionais de saúde mental.
public sealed class CareLinkService(
    IUserRepository userRepository,
    ICareLinkRepository careLinkRepository,
    IDiaryRepository diaryRepository,
    IAuditLogRepository auditLogRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork)
{
    public async Task<CareLinkResponse> RequestAsync(RequestCareLinkRequest request, CancellationToken cancellationToken = default)
    {
        var currentUser = await userRepository.GetByIdAsync(currentUserService.UserId, cancellationToken)
            ?? throw new NotFoundDomainException("Authenticated user not found.", "user_not_found");

        var counterpartEmail = User.NormalizeEmail(request.CounterpartEmail);
        var counterpart = await userRepository.GetByEmailAsync(counterpartEmail, cancellationToken)
            ?? throw new NotFoundDomainException("Target user not found.", "counterpart_not_found");

        if (!counterpart.IsActive)
            throw new DomainException("Target user account is inactive.", "counterpart_inactive");

        // O vínculo sempre deve conectar exatamente um Paciente e um Profissional.
        if (currentUser.Role == counterpart.Role)
            throw new DomainException("A care link must connect a patient and a mental health professional.", "invalid_care_link_roles");

        var patient = currentUser.Role == UserRole.Patient ? currentUser : counterpart;
        var professional = currentUser.Role == UserRole.Professional ? currentUser : counterpart;

        var existing = await careLinkRepository.GetActiveOrPendingBetweenAsync(patient.Id, professional.Id, cancellationToken);
        if (existing is not null)
            throw new ConflictDomainException("An active or pending care link already exists between these users.", "care_link_already_exists");

        var careLink = CareLink.Request(patient.Id, professional.Id, currentUser.Id);
        await careLinkRepository.AddAsync(careLink, cancellationToken);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: patient.Id,
                actorUserId: currentUser.Id,
                actorRole: currentUser.Role,
                action: AuditAction.CareLinkRequested,
                entityType: nameof(CareLink),
                entityId: careLink.Id,
                metadataJson: JsonSerializer.Serialize(new { professionalId = professional.Id }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResponse(careLink, patient, professional);
    }

    public async Task<IReadOnlyList<CareLinkResponse>> ListMineAsync(CancellationToken cancellationToken = default)
    {
        var links = await careLinkRepository.ListByUserIdAsync(currentUserService.UserId, cancellationToken);
        return links
            .Where(l => l.Patient is not null && l.Professional is not null)
            .Select(l => MapResponse(l, l.Patient!, l.Professional!))
            .ToList();
    }

    public async Task<CareLinkResponse> AcceptAsync(Guid careLinkId, CancellationToken cancellationToken = default)
    {
        var careLink = await careLinkRepository.GetByIdAsync(careLinkId, cancellationToken)
            ?? throw new NotFoundDomainException("Care link not found.", "care_link_not_found");

        careLink.Accept(currentUserService.UserId);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: careLink.PatientId,
                actorUserId: currentUserService.UserId,
                actorRole: currentUserService.Role,
                action: AuditAction.CareLinkAccepted,
                entityType: nameof(CareLink),
                entityId: careLink.Id,
                metadataJson: JsonSerializer.Serialize(new { professionalId = careLink.ProfessionalId }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResponse(careLink, careLink.Patient!, careLink.Professional!);
    }

    public async Task<CareLinkResponse> RevokeAsync(Guid careLinkId, CancellationToken cancellationToken = default)
    {
        var careLink = await careLinkRepository.GetByIdAsync(careLinkId, cancellationToken)
            ?? throw new NotFoundDomainException("Care link not found.", "care_link_not_found");

        careLink.Revoke(currentUserService.UserId);

        // Defesa em profundidade: além de o vínculo passar para Revoked, revogamos imediatamente todos os DiaryShares ativos ligados a ele.
        var activeShares = await diaryRepository.ListActiveSharesByCareLinkAsync(careLink.Id, cancellationToken);
        foreach (var share in activeShares)
        {
            share.Revoke();
        }

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: careLink.PatientId,
                actorUserId: currentUserService.UserId,
                actorRole: currentUserService.Role,
                action: AuditAction.CareLinkRevoked,
                entityType: nameof(CareLink),
                entityId: careLink.Id,
                metadataJson: JsonSerializer.Serialize(new
                {
                    professionalId = careLink.ProfessionalId,
                    revokedSharesCount = activeShares.Count
                }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResponse(careLink, careLink.Patient!, careLink.Professional!);
    }

    private static CareLinkResponse MapResponse(CareLink link, User patient, User professional) =>
        new(
            link.Id,
            patient.Id,
            patient.FullName,
            patient.Email,
            professional.Id,
            professional.FullName,
            professional.Email,
            professional.ProfessionalLicense,
            link.RequestedByUserId,
            link.Status,
            link.RequestedAtUtc,
            link.AcceptedAtUtc,
            link.RevokedAtUtc);
}
