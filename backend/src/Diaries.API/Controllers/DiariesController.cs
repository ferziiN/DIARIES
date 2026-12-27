using Diaries.Application.DTOs;
using Diaries.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diaries.API.Controllers;

[ApiController]
[Authorize]
[Route("api/diaries")]
public sealed class DiariesController(DiaryService diaryService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(DiaryDetailResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DiaryDetailResponse>> CreateAsync([FromBody] CreateDiaryRequest request, CancellationToken cancellationToken)
    {
        var response = await diaryService.CreateAsync(request, cancellationToken);
        return Created($"/api/diaries/{response.Id}", response);
    }

    [HttpGet]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(IReadOnlyList<DiarySummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DiarySummaryResponse>>> ListMineAsync(
        [FromQuery] bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        var response = await diaryService.ListMineAsync(includeArchived, cancellationToken);
        return Ok(response);
    }

    [HttpGet("shared")]
    [Authorize(Roles = "Professional")]
    [ProducesResponseType(typeof(IReadOnlyList<SharedDiaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SharedDiaryResponse>>> ListSharedWithMeAsync(CancellationToken cancellationToken)
    {
        var response = await diaryService.ListSharedWithMeAsync(cancellationToken);
        return Ok(response);
    }

    [HttpGet("{diaryId:guid}")]
    [ProducesResponseType(typeof(DiaryDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiaryDetailResponse>> GetByIdAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        var response = await diaryService.GetByIdAsync(diaryId, cancellationToken);
        return Ok(response);
    }

    [HttpPut("{diaryId:guid}")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(DiaryDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiaryDetailResponse>> UpdateAsync(
        Guid diaryId,
        [FromBody] UpdateDiaryRequest request,
        CancellationToken cancellationToken)
    {
        var response = await diaryService.UpdateAsync(diaryId, request, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{diaryId:guid}")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ArchiveAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        await diaryService.ArchiveAsync(diaryId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{diaryId:guid}/unlock")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(DiaryDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiaryDetailResponse>> UnlockAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        var response = await diaryService.UnlockAsync(diaryId, cancellationToken);
        return Ok(response);
    }

    [HttpPost("{diaryId:guid}/lock")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(DiaryDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiaryDetailResponse>> LockAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        var response = await diaryService.LockAsync(diaryId, cancellationToken);
        return Ok(response);
    }

    [HttpPost("{diaryId:guid}/shares")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(DiaryShareResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DiaryShareResponse>> ShareAsync(
        Guid diaryId,
        [FromBody] ShareDiaryRequest request,
        CancellationToken cancellationToken)
    {
        var response = await diaryService.ShareAsync(diaryId, request, cancellationToken);
        return Created(string.Empty, response);
    }

    [HttpDelete("{diaryId:guid}/shares/{professionalId:guid}")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokeShareAsync(Guid diaryId, Guid professionalId, CancellationToken cancellationToken)
    {
        await diaryService.RevokeShareAsync(diaryId, professionalId, cancellationToken);
        return NoContent();
    }
}
