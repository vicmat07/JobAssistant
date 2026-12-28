using JobAssistant.API.Extensions;
using JobAssistant.API.Models;
using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Controllers;

[Route("api/job-applications")]
public class JobApplicationsController(IApplicationJobService applicationJobService) : ApiControllerBase
{
    private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    [HttpPost]
    [ProducesResponseType<JobSubmissionResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<JobSubmissionResponse>> Submit(
        [FromBody] JobSubmissionRequest request, 
        CancellationToken cancellationToken)
    {
        var result = await applicationJobService.CreateJobAsync(request.ToModel(), cancellationToken);
        
        return result.IsSuccess
            ? AcceptedAtAction(nameof(Get), new { referenceId = result.Value }, new JobSubmissionResponse(result.Value))
            : ToProblem(result.Error);
    }

    [HttpGet("{referenceId:guid}")]
    [ProducesResponseType<ApplicationSubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationSubmissionDto>> Get(
        Guid referenceId, 
        CancellationToken cancellationToken)
    {
        var result = await applicationJobService.GetJobAsync(referenceId, cancellationToken);
        
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>For example, everything that is waiting for a decision: ?status=AwaitingApproval</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ApplicationSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApplicationSummaryDto>>> List(
        [FromQuery] Guid? candidateProfileId,
        [FromQuery] SubmissionStatus? status,
        CancellationToken cancellationToken) =>
        Ok(await applicationJobService.ListAsync(candidateProfileId, status, cancellationToken));

    [HttpPost("{referenceId:guid}/approve")]
    [ProducesResponseType<ApplicationSubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationSubmissionDto>> Approve(Guid referenceId, CancellationToken cancellationToken)
    {
        var result = await applicationJobService.ApproveAsync(referenceId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    [HttpPost("{referenceId:guid}/reject")]
    [ProducesResponseType<ApplicationSubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationSubmissionDto>> Reject(Guid referenceId, CancellationToken cancellationToken)
    {
        var result = await applicationJobService.RejectAsync(referenceId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    [HttpGet("{referenceId:guid}/documents/{type}")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, DocxContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetDocument(
        Guid referenceId,
        DocumentType type,
        CancellationToken cancellationToken)
    {
        var result = await applicationJobService.GetDocumentAsync(referenceId, type, cancellationToken);

        return result.IsSuccess
            ? File(result.Value.Content, DocxContentType, result.Value.Name)
            : ToProblem(result.Error);
    }
}
