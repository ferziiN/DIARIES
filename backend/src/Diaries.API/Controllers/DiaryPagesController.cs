using Diaries.Application.DTOs;
using Diaries.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diaries.API.Controllers;

[ApiController]
[Authorize]
[Route("api/diaries/{diaryId:guid}/pages")]
public sealed class DiaryPagesController(DiaryPageService pageService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(DiaryPageResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DiaryPageResponse>> CreateAsync(
        Guid diaryId,
        [FromBody] CreateDiaryPageRequest request,
        CancellationToken cancellationToken)
    {
        var response = await pageService.CreateAsync(diaryId, request, cancellationToken);
        return Created($"/api/diaries/{diaryId}/pages/{response.Id}", response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DiaryPageResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DiaryPageResponse>>> ListAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        var response = await pageService.ListByDiaryAsync(diaryId, cancellationToken);
        return Ok(response);
    }

    [HttpGet("{pageId:guid}")]
    [ProducesResponseType(typeof(DiaryPageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiaryPageResponse>> GetByIdAsync(Guid diaryId, Guid pageId, CancellationToken cancellationToken)
    {
        var response = await pageService.GetByIdAsync(diaryId, pageId, cancellationToken);
        return Ok(response);
    }

    [HttpPut("{pageId:guid}")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(DiaryPageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiaryPageResponse>> UpdateAsync(
        Guid diaryId,
        Guid pageId,
        [FromBody] UpdateDiaryPageRequest request,
        CancellationToken cancellationToken)
    {
        var response = await pageService.UpdateAsync(diaryId, pageId, request, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{pageId:guid}")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid diaryId, Guid pageId, CancellationToken cancellationToken)
    {
        await pageService.DeleteAsync(diaryId, pageId, cancellationToken);
        return NoContent();
    }
}
