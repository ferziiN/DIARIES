using Diaries.Application.DTOs;
using Diaries.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diaries.API.Controllers;

[ApiController]
[Authorize]
[Route("api/care-links")]
public sealed class CareLinksController(CareLinkService careLinkService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CareLinkResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CareLinkResponse>> RequestAsync([FromBody] RequestCareLinkRequest request, CancellationToken cancellationToken)
    {
        var response = await careLinkService.RequestAsync(request, cancellationToken);
        return Created($"/api/care-links/{response.Id}", response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CareLinkResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CareLinkResponse>>> ListMineAsync(CancellationToken cancellationToken)
    {
        var response = await careLinkService.ListMineAsync(cancellationToken);
        return Ok(response);
    }

    [HttpPost("{careLinkId:guid}/accept")]
    [ProducesResponseType(typeof(CareLinkResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CareLinkResponse>> AcceptAsync(Guid careLinkId, CancellationToken cancellationToken)
    {
        var response = await careLinkService.AcceptAsync(careLinkId, cancellationToken);
        return Ok(response);
    }

    [HttpPost("{careLinkId:guid}/revoke")]
    [ProducesResponseType(typeof(CareLinkResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CareLinkResponse>> RevokeAsync(Guid careLinkId, CancellationToken cancellationToken)
    {
        var response = await careLinkService.RevokeAsync(careLinkId, cancellationToken);
        return Ok(response);
    }
}
