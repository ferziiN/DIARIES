using Diaries.Application.DTOs;
using Diaries.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diaries.API.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/audit-logs")]
public sealed class AuditLogsController(AuditLogService auditLogService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<AuditLogResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AuditLogResponse>>> ListMineAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var response = await auditLogService.ListMineAsync(page, pageSize, cancellationToken);
        return Ok(response);
    }
}
