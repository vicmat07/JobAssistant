using JobAssistant.API.Common;
using JobAssistant.Application.Common;
using JobAssistant.Application.Features.ProfileImports;
using JobAssistant.Application.Features.ProfileImports.Commands.ImportProfile;
using JobAssistant.Application.Features.ProfileImports.Queries.GetProfileImport;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Features.ProfileImports;

[Route("api/profile-imports")]
public class ProfileImportsController : ApiControllerBase
{
    private const int MaxFileSize = 10 * 1024 * 1024;

    /// <summary>Uploads a resume as PDF. A draft profile is created from it in the background.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxFileSize)]
    [ProducesResponseType<ProfileImportDto>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<ProfileImportDto>> Create(
        [FromServices] ImportProfileHandler handler, IFormFile file, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, cancellationToken);
        var result = await handler.HandleAsync(file.FileName, content.ToArray(), cancellationToken);

        return result.IsSuccess
            ? AcceptedAtAction(nameof(Get), new { importId = result.Value.Id }, result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet("{importId:guid}")]
    [ProducesResponseType<ProfileImportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileImportDto>> Get(
        [FromServices] GetProfileImportHandler handler, Guid importId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(importId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }
}
