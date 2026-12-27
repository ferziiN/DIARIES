using System.Security.Cryptography;
using System.Text;
using Diaries.Application.Abstractions;
using Diaries.Application.DTOs;
using Diaries.Application.Services;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;
using Diaries.Infrastructure.Options;
using Diaries.Infrastructure.Persistence;
using Diaries.Infrastructure.Persistence.Repositories;
using Diaries.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Diaries.Tests;

// Teste ponta-a-ponta dos serviços de aplicação com banco EF Core em memória e criptografia AES-256-GCM real.
public sealed class EndToEndLockerFlowTests
{
    private sealed class MutableCurrentUser : ICurrentUserService
    {
        public bool IsAuthenticated { get; private set; }
        public Guid UserId { get; private set; }
        public UserRole Role { get; private set; }
        public string Email { get; private set; } = string.Empty;
        public string? IpAddress => "127.0.0.1";

        public void ActAs(UserProfileResponse user)
        {
            IsAuthenticated = true;
            UserId = user.Id;
            Role = user.Role;
            Email = user.Email;
        }
    }

    [Fact]
    public async Task FullPatientAndProfessionalFlow_EnforcesLockerEncryptionVisibilityAndAuditTrail()
    {
        var dbOptions = new DbContextOptionsBuilder<DiariesDbContext>()
            .UseInMemoryDatabase($"diaries-test-{Guid.NewGuid():N}")
            .Options;

        await using var dbContext = new DiariesDbContext(dbOptions);

        var keyBytes = new byte[32];
        RandomNumberGenerator.Fill(keyBytes);

        var encryptionService = new AesGcmEncryptionService(
            Microsoft.Extensions.Options.Options.Create(new EncryptionOptions
            {
                MasterKey = Convert.ToBase64String(keyBytes),
                KeyVersion = 1
            }));

        var jwtService = new JwtTokenService(
            Microsoft.Extensions.Options.Options.Create(new JwtOptions
            {
                Secret = "test-super-secret-jwt-key-with-more-than-32-bytes-123456",
                Issuer = "Diaries.Tests",
                Audience = "Diaries.Tests",
                ExpirationMinutes = 60
            }));

        var passwordService = new PasswordHashService();
        var currentUser = new MutableCurrentUser();

        var userRepo = new UserRepository(dbContext);
        var careLinkRepo = new CareLinkRepository(dbContext);
        var diaryRepo = new DiaryRepository(dbContext);
        var annotationRepo = new ClinicalAnnotationRepository(dbContext);
        var auditRepo = new AuditLogRepository(dbContext);

        var authService = new AuthService(userRepo, auditRepo, passwordService, jwtService, currentUser, dbContext);
        var careLinkService = new CareLinkService(userRepo, careLinkRepo, diaryRepo, auditRepo, currentUser, dbContext);
        var diaryService = new DiaryService(diaryRepo, careLinkRepo, userRepo, auditRepo, currentUser, dbContext);
        var pageService = new DiaryPageService(diaryRepo, careLinkRepo, auditRepo, encryptionService, currentUser, dbContext);
        var annotationService = new ClinicalAnnotationService(diaryRepo, careLinkRepo, annotationRepo, userRepo, auditRepo, encryptionService, currentUser, dbContext);
        var auditService = new AuditLogService(auditRepo, currentUser);

        // 1. Registro de paciente e profissional.
        var patientAuth = await authService.RegisterAsync(new RegisterRequest(
            "patient@example.com", "StrongPass!123", "Ana Paciente", UserRole.Patient));
        var professionalAuth = await authService.RegisterAsync(new RegisterRequest(
            "dr.silva@example.com", "StrongPass!123", "Dr. Carlos Silva", UserRole.Professional, "CRP-06/12345"));

        Assert.False(string.IsNullOrWhiteSpace(patientAuth.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(professionalAuth.AccessToken));

        // 2. Paciente cria caderno (nasce trancado) e escreve uma página sensível.
        currentUser.ActAs(patientAuth.User);
        var diary = await diaryService.CreateAsync(new CreateDiaryRequest("Anxiety Journal", "Weekly notes", "#2563EB"));
        Assert.True(diary.IsLocked);

        const string secretEntry = "Today I felt overwhelmed before the presentation, then breathing exercises helped.";
        var page = await pageService.CreateAsync(diary.Id, new CreateDiaryPageRequest("Monday", secretEntry, new DateOnly(2026, 12, 26), 3, "anxious"));
        Assert.Equal(secretEntry, page.Content);

        // Valida que no banco o texto está criptografado e não existe em texto puro.
        var rawPage = await dbContext.DiaryPages.AsNoTracking().SingleAsync(p => p.Id == page.Id);
        Assert.DoesNotContain("overwhelmed", Encoding.UTF8.GetString(rawPage.EncryptedContent));

        // 3. Profissional solicita vínculo; paciente aceita.
        currentUser.ActAs(professionalAuth.User);
        var careLink = await careLinkService.RequestAsync(new RequestCareLinkRequest(patientAuth.User.Email));
        Assert.Equal(CareLinkStatus.Pending, careLink.Status);

        // Enquanto trancado e não compartilhado, profissional não acessa o caderno.
        await Assert.ThrowsAsync<ForbiddenDomainException>(() => diaryService.GetByIdAsync(diary.Id));

        currentUser.ActAs(patientAuth.User);
        var acceptedLink = await careLinkService.AcceptAsync(careLink.Id);
        Assert.Equal(CareLinkStatus.Active, acceptedLink.Status);

        // 4. Paciente destranca e compartilha o caderno explicitamente.
        await diaryService.UnlockAsync(diary.Id);
        await diaryService.ShareAsync(diary.Id, new ShareDiaryRequest(professionalAuth.User.Id));

        // 5. Profissional lista cadernos compartilhados, lê páginas e adiciona 1 orientação visível + 1 nota privada.
        currentUser.ActAs(professionalAuth.User);
        var sharedList = await diaryService.ListSharedWithMeAsync();
        Assert.Single(sharedList);
        Assert.Equal(diary.Id, sharedList[0].Id);

        var professionalPages = await pageService.ListByDiaryAsync(diary.Id);
        Assert.Single(professionalPages);
        Assert.Equal(secretEntry, professionalPages[0].Content);

        var visibleGuidance = await annotationService.CreateAsync(
            diary.Id,
            new CreateClinicalAnnotationRequest(page.Id, "Great job applying breathing exercises!", IsVisibleToPatient: true));

        var privateClinicalNote = await annotationService.CreateAsync(
            diary.Id,
            new CreateClinicalAnnotationRequest(page.Id, "Explore social anxiety triggers in next session.", IsVisibleToPatient: false));

        var profAnnotations = await annotationService.ListByDiaryAsync(diary.Id);
        Assert.Equal(2, profAnnotations.Count);

        // 6. Paciente vê apenas a orientação visível, nunca a nota privada do profissional.
        currentUser.ActAs(patientAuth.User);
        var patientAnnotations = await annotationService.ListByDiaryAsync(diary.Id);
        Assert.Single(patientAnnotations);
        Assert.Equal(visibleGuidance.Id, patientAnnotations[0].Id);
        Assert.DoesNotContain(patientAnnotations, a => a.Id == privateClinicalNote.Id);

        // 7. Paciente tranca o caderno -> acesso do profissional é bloqueado imediatamente.
        await diaryService.LockAsync(diary.Id);

        currentUser.ActAs(professionalAuth.User);
        Assert.Empty(await diaryService.ListSharedWithMeAsync());
        await Assert.ThrowsAsync<ForbiddenDomainException>(() => diaryService.GetByIdAsync(diary.Id));
        await Assert.ThrowsAsync<ForbiddenDomainException>(() => pageService.ListByDiaryAsync(diary.Id));
        await Assert.ThrowsAsync<ForbiddenDomainException>(() =>
            annotationService.CreateAsync(diary.Id, new CreateClinicalAnnotationRequest(null, "Should fail", true)));

        // 8. Paciente destranca novamente e revoga o CareLink -> shares são revogados e acesso cortado imediatamente.
        currentUser.ActAs(patientAuth.User);
        await diaryService.UnlockAsync(diary.Id);
        await careLinkService.RevokeAsync(careLink.Id);

        currentUser.ActAs(professionalAuth.User);
        await Assert.ThrowsAsync<ForbiddenDomainException>(() => diaryService.GetByIdAsync(diary.Id));

        // 9. Paciente consulta trilha de auditoria (LGPD) e confirma eventos registrados.
        currentUser.ActAs(patientAuth.User);
        var auditTrail = await auditService.ListMineAsync(page: 1, pageSize: 50);
        Assert.Contains(auditTrail.Items, a => a.Action == AuditAction.DiaryCreated);
        Assert.Contains(auditTrail.Items, a => a.Action == AuditAction.DiaryUnlocked);
        Assert.Contains(auditTrail.Items, a => a.Action == AuditAction.DiaryShared);
        Assert.Contains(auditTrail.Items, a => a.Action == AuditAction.DiaryViewedByProfessional);
        Assert.Contains(auditTrail.Items, a => a.Action == AuditAction.ClinicalAnnotationAdded);
        Assert.Contains(auditTrail.Items, a => a.Action == AuditAction.DiaryLocked);
        Assert.Contains(auditTrail.Items, a => a.Action == AuditAction.CareLinkRevoked);
    }
}
