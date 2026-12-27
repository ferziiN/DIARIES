using Diaries.Domain.Enums;

namespace Diaries.Application.DTOs;

// Solicitação de vínculo terapêutico pelo e-mail da contraparte (paciente convida profissional ou vice-versa).
public sealed record RequestCareLinkRequest(string CounterpartEmail);

public sealed record CareLinkResponse(
    Guid Id,
    Guid PatientId,
    string PatientName,
    string PatientEmail,
    Guid ProfessionalId,
    string ProfessionalName,
    string ProfessionalEmail,
    string? ProfessionalLicense,
    Guid RequestedByUserId,
    CareLinkStatus Status,
    DateTime RequestedAtUtc,
    DateTime? AcceptedAtUtc,
    DateTime? RevokedAtUtc);
