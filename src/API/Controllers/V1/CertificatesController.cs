using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.Common;
using Portfolio.Application.Certificates;

namespace Portfolio.API.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class CertificatesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<CertificateDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCertificates(
        [FromQuery] string? skill,
        [FromQuery] string? search,
        [FromQuery] bool verifiedOnly = false,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetCertificatesQuery(skill, search, verifiedOnly), cancellationToken);
        return Ok(new ApiEnvelope<IReadOnlyCollection<CertificateDto>>(true, 200, "Certificates loaded", result));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CertificateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCertificate(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetCertificateByIdQuery(id), cancellationToken);
        return Ok(new ApiEnvelope<CertificateDto>(true, 200, "Certificate loaded", result));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CertificateDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCertificate(
        [FromBody] UpsertCertificateCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetCertificate), new { id = result.Id }, new ApiEnvelope<CertificateDto>(true, 201, "Certificate created", result));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CertificateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCertificate(
        Guid id,
        [FromBody] UpsertCertificateCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(command with { Id = id }, cancellationToken);
        return Ok(new ApiEnvelope<CertificateDto>(true, 200, "Certificate updated", result));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiEnvelope<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCertificate(Guid id, CancellationToken cancellationToken = default)
    {
        await mediator.Send(new DeleteCertificateCommand(id), cancellationToken);
        return NoContent();
    }
}
