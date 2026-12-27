namespace Diaries.Domain.Enums;

// Ações sensíveis registradas na trilha de auditoria (LGPD) para transparência total ao paciente.
public enum AuditAction
{
    UserRegistered = 1,
    UserLoggedIn = 2,
    CareLinkRequested = 10,
    CareLinkAccepted = 11,
    CareLinkRevoked = 12,
    DiaryCreated = 20,
    DiaryUnlocked = 21,
    DiaryLocked = 22,
    DiaryShared = 23,
    DiaryShareRevoked = 24,
    DiaryViewedByProfessional = 25,
    DiaryPageCreated = 30,
    DiaryPageUpdated = 31,
    DiaryPageDeleted = 32,
    ClinicalAnnotationAdded = 40,
    ClinicalAnnotationUpdated = 41,
    ClinicalAnnotationDeleted = 42
}
