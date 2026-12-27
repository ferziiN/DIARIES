using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;
using Xunit;

namespace Diaries.Tests;

// Testes unitários das regras centrais do padrão Locker e do ciclo de vida do CareLink.
public sealed class DomainLockerTests
{
    [Fact]
    public void NewDiary_MustBeLockedByDefault_PrivacyByDefault()
    {
        var patientId = Guid.NewGuid();
        var diary = Diary.Create(patientId, "My Personal Journal", "Daily reflections", "#4f46e5");

        Assert.True(diary.IsLocked);
        Assert.False(diary.IsArchived);
        Assert.Equal("#4F46E5", diary.ColorHex);
    }

    [Fact]
    public void ShareWith_WhenDiaryIsLocked_ShouldThrowDomainException()
    {
        var patientId = Guid.NewGuid();
        var professionalId = Guid.NewGuid();

        var careLink = CareLink.Request(patientId, professionalId, professionalId);
        careLink.Accept(patientId);

        var diary = Diary.Create(patientId, "Locked Diary");

        var ex = Assert.Throws<DomainException>(() => diary.ShareWith(patientId, careLink));
        Assert.Equal("diary_is_locked", ex.Code);
    }

    [Fact]
    public void ShareWith_WhenCareLinkIsPending_ShouldThrowForbidden()
    {
        var patientId = Guid.NewGuid();
        var professionalId = Guid.NewGuid();

        var pendingLink = CareLink.Request(patientId, professionalId, professionalId);
        var diary = Diary.Create(patientId, "Unlocked Diary");
        diary.Unlock(patientId);

        var ex = Assert.Throws<ForbiddenDomainException>(() => diary.ShareWith(patientId, pendingLink));
        Assert.Equal("active_care_link_required", ex.Code);
    }

    [Fact]
    public void LockerAccess_RequiresUnlockedAndActiveShareAndActiveCareLink()
    {
        var patientId = Guid.NewGuid();
        var professionalId = Guid.NewGuid();
        var otherProfessionalId = Guid.NewGuid();

        var careLink = CareLink.Request(patientId, professionalId, professionalId);
        careLink.Accept(patientId);

        var diary = Diary.Create(patientId, "Therapy Notebook");
        diary.Unlock(patientId);
        diary.ShareWith(patientId, careLink);

        Assert.True(diary.CanBeAccessedByProfessional(professionalId, hasActiveCareLink: true));
        Assert.False(diary.CanBeAccessedByProfessional(otherProfessionalId, hasActiveCareLink: true));
        Assert.False(diary.CanBeAccessedByProfessional(professionalId, hasActiveCareLink: false));

        // Trancar o caderno bloqueia imediatamente o profissional.
        diary.Lock(patientId);
        Assert.False(diary.CanBeAccessedByProfessional(professionalId, hasActiveCareLink: true));

        // Ao destrancar novamente e revogar o share explícito, o acesso segue bloqueado.
        diary.Unlock(patientId);
        Assert.True(diary.CanBeAccessedByProfessional(professionalId, hasActiveCareLink: true));

        diary.RevokeShare(patientId, professionalId);
        Assert.False(diary.CanBeAccessedByProfessional(professionalId, hasActiveCareLink: true));
    }

    [Fact]
    public void CareLink_RequesterCannotSelfAccept_CounterpartCanAcceptAndRevoke()
    {
        var patientId = Guid.NewGuid();
        var professionalId = Guid.NewGuid();

        var link = CareLink.Request(patientId, professionalId, requestedByUserId: professionalId);

        Assert.Equal(CareLinkStatus.Pending, link.Status);
        Assert.Throws<ForbiddenDomainException>(() => link.Accept(professionalId));

        link.Accept(patientId);
        Assert.Equal(CareLinkStatus.Active, link.Status);
        Assert.NotNull(link.AcceptedAtUtc);

        link.Revoke(patientId);
        Assert.Equal(CareLinkStatus.Revoked, link.Status);
        Assert.NotNull(link.RevokedAtUtc);
    }

    [Fact]
    public void NonOwner_CannotUnlockOrArchiveAnotherPatientsDiary()
    {
        var patientId = Guid.NewGuid();
        var intruderId = Guid.NewGuid();
        var diary = Diary.Create(patientId, "Private Notes");

        Assert.Throws<ForbiddenDomainException>(() => diary.Unlock(intruderId));
        Assert.Throws<ForbiddenDomainException>(() => diary.Archive(intruderId));
    }

    [Fact]
    public void Archive_ShouldAutomaticallyLockDiary()
    {
        var patientId = Guid.NewGuid();
        var diary = Diary.Create(patientId, "Old Diary");
        diary.Unlock(patientId);
        Assert.False(diary.IsLocked);

        diary.Archive(patientId);
        Assert.True(diary.IsArchived);
        Assert.True(diary.IsLocked);
    }
}
