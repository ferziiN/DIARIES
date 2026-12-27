using Diaries.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diaries.API.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class HealthController(DiariesDbContext dbContext) : ControllerBase
{
    // Endpoint usado pelo Docker Compose, Render e monitoramento para verificar saúde da API e conectividade com o PostgreSQL.
    [HttpGet("/health")]
    [HttpGet("/api/health")]
    public async Task<IActionResult> GetAsync(CancellationToken cancellationToken)
    {
        var dbHealthy = await dbContext.Database.CanConnectAsync(cancellationToken);
        var payload = new
        {
            status = dbHealthy ? "healthy" : "degraded",
            database = dbHealthy ? "connected" : "unreachable",
            timestampUtc = DateTime.UtcNow
        };

        return dbHealthy ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
