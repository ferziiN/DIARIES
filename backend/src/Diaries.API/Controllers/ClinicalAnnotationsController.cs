using Diaries.Application.DTOs;
using Diaries.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diaries.API.Controllers;

[ApiController]
[Authorize]
[Route("api/diaries/{diaryId:guid}/annotations")]
public sealed class ClinicalAnnotationsController(ClinicalAnnotationService annotationService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Professional")]
    [ProducesResponseType(typeof(ClinicalAnnotationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ClinicalAnnotationResponse>> CreateAsync(
        Guid diaryId,
        [FromBody] CreateClinicalAnnotationRequest request,
        CancellationToken cancellationToken)
    {
        var response = await annotationService.CreateAsync(diaryId, request, cancellationToken);
        return Created(string.Empty, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ClinicalAnnotationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClinicalAnnotationResponse>>> ListAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        var response = await annotationService.ListByDiaryAsync(diaryId, cancellationToken);
        return Ok(response);
    }

    [HttpPut("{annotationId:guid}")]
    [Authorize(Roles = "Professional")]
    [ProducesResponseType(typeof(ClinicalAnnotationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClinicalAnnotationResponse>> UpdateAsync(
        Guid diaryId,
        Guid annotationId,
        [FromBody] UpdateClinicalAnnotationRequest request,
        CancellationToken cancellationToken)
    {
        var response = await annotationService.UpdateAsync(diaryId, annotationId, request, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{annotationId:guid}")]
    [Authorize(Roles = "Professional")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid diaryId, Guid annotationId, CancellationToken cancellationToken)
    {
        await annotationService.DeleteAsync(diaryId, annotationId, cancellationToken);
        return NoContent();
    }
}
