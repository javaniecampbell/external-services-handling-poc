using Microsoft.AspNetCore.Mvc;
using EmailSystem.API.Services;
using EmailSystem.API.DTOs;

namespace EmailSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicationsController : ControllerBase
{
    private readonly ApplicationService _applicationService;

    public ApplicationsController(ApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpPost]
    public async Task<ActionResult<ApplicationResponseDto>> SubmitApplication(
        [FromBody] ApplicationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _applicationService.CreateApplicationAsync(request, cancellationToken);
        return Accepted(result);
    }

    [HttpGet("emails/audit")]
    public async Task<ActionResult<IEnumerable<EmailAuditResponseDto>>> GetEmailAudit(
        [FromQuery] Guid? applicationId = null,
        CancellationToken cancellationToken = default)
    {
        var auditLogs = await _applicationService.GetEmailAuditAsync(applicationId, cancellationToken);
        return Ok(auditLogs);
    }
}
