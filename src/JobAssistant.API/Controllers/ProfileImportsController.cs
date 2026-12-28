using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Controllers;

[Route("api/profile-imports")]
public class ProfileImportsController(IProfileImportService importService) : ApiControllerBase
{
    private const int MaxFileSize = 10 * 1024 * 1024;

    /// <summary>Uploads a resume as PDF. A draft profile is created from it in the background.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxFileSize)]
    [ProducesResponseType<ProfileImportDto>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<ProfileImportDto>> Create(IFormFile file, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, cancellationToken);
        var result = await importService.CreateAsync(file.FileName, content.ToArray(), cancellationToken);

        return result.IsSuccess
            ? AcceptedAtAction(nameof(Get), new { importId = result.Value.Id }, result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet("{importId:guid}")]
    [ProducesResponseType<ProfileImportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileImportDto>> Get(Guid importId, CancellationToken cancellationToken)
    {
        var result = await importService.GetAsync(importId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }
}
