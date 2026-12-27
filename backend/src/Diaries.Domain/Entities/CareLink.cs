using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Domain.Entities;

// Representa o vínculo terapêutico entre um paciente e um profissional de saúde mental.
// Sem um CareLink ativo, nenhum caderno pode ser compartilhado ou acessado pelo profissional.
public sealed class CareLink
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid ProfessionalId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public CareLinkStatus Status { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime? AcceptedAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }

    public User? Patient { get; private set; }
    public User? Professional { get; private set; }

    private CareLink() { }

    public static CareLink Request(Guid patientId, Guid professionalId, Guid requestedByUserId)
    {
        if (patientId == Guid.Empty || professionalId == Guid.Empty)
            throw new DomainException("Patient and professional identifiers are required.", "invalid_care_link");

        if (patientId == professionalId)
            throw new DomainException("A user cannot establish a care link with themselves.", "self_care_link_not_allowed");

        if (requestedByUserId != patientId && requestedByUserId != professionalId)
            throw new DomainException("Requester must be either the patient or the professional.", "invalid_requester");

        return new CareLink
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            ProfessionalId = professionalId,
            RequestedByUserId = requestedByUserId,
            Status = CareLinkStatus.Pending,
            RequestedAtUtc = DateTime.UtcNow
        };
    }

    // Regra de consentimento: quem recebeu a solicitação (ou o paciente) precisa aprovar para ativar o vínculo.
    public void Accept(Guid actorUserId)
    {
        if (Status != CareLinkStatus.Pending)
            throw new DomainException("Only pending care links can be accepted.", "care_link_not_pending");

        // Quem criou a solicitação não pode auto-aceitar o vínculo; a outra parte precisa consentir.
        if (actorUserId == RequestedByUserId)
            throw new ForbiddenDomainException("The requester cannot accept their own care link request.", "cannot_self_accept");

        if (actorUserId != PatientId && actorUserId != ProfessionalId)
            throw new ForbiddenDomainException("Only participants of the care link can accept it.", "not_care_link_participant");

        Status = CareLinkStatus.Active;
        AcceptedAtUtc = DateTime.UtcNow;
    }

    // Revogação imediata: tanto o paciente quanto o profissional podem encerrar o vínculo a qualquer momento.
    public void Revoke(Guid actorUserId)
    {
        if (actorUserId != PatientId && actorUserId != ProfessionalId)
            throw new ForbiddenDomainException("Only participants of the care link can revoke it.", "not_care_link_participant");

        if (Status == CareLinkStatus.Revoked)
            return;

        Status = CareLinkStatus.Revoked;
        RevokedAtUtc = DateTime.UtcNow;
    }

    public bool IsActive => Status == CareLinkStatus.Active;
}
