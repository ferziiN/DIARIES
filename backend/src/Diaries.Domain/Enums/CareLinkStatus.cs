namespace Diaries.Domain.Enums;

// Ciclo de vida do vínculo terapêutico: apenas vínculos ativos permitem o compartilhamento de cadernos.
public enum CareLinkStatus
{
    Pending = 1,
    Active = 2,
    Revoked = 3
}
