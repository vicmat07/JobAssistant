using JobAssistant.API.Common;
using JobAssistant.Application.Common;
using JobAssistant.Application.Features.JobApplications;
using JobAssistant.Application.Features.JobApplications.Commands.ApproveApplication;
using JobAssistant.Application.Features.JobApplications.Commands.RejectApplication;
using JobAssistant.Application.Features.JobApplications.Commands.SubmitApplication;
using JobAssistant.Application.Features.JobApplications.Queries.GetApplication;
using JobAssistant.Application.Features.JobApplications.Queries.GetDocument;
using JobAssistant.Application.Features.JobApplications.Queries.ListApplications;
using JobAssistant.Domain.JobApplications;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Features.JobApplications;

[Route("api/job-applications")]
public class JobApplicationsController : ApiControllerBase
{
    private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    [HttpPost]
    [ProducesResponseType<JobSubmissionResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<JobSubmissionResponse>> Submit(
        [FromServices] SubmitApplicationHandler handler,
        [FromBody] JobSubmissionRequest request, 
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToModel(), cancellationToken);
        
        return result.IsSuccess
            ? AcceptedAtAction(nameof(Get), new { referenceId = result.Value }, new JobSubmissionResponse(result.Value))
            : ToProblem(result.Error);
    }

    [HttpGet("{referenceId:guid}")]
    [ProducesResponseType<ApplicationSubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationSubmissionDto>> Get(
        [FromServices] GetApplicationHandler handler,
        Guid referenceId, 
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(referenceId, cancellationToken);
        
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>For example, everything that is waiting for a decision: ?status=AwaitingApproval</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ApplicationSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApplicationSummaryDto>>> List(
        [FromServices] ListApplicationsHandler handler,
        [FromQuery] Guid? candidateProfileId,
        [FromQuery] SubmissionStatus? status,
        CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(candidateProfileId, status, cancellationToken));

    [HttpPost("{referenceId:guid}/approve")]
    [ProducesResponseType<ApplicationSubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationSubmissionDto>> Approve(
        [FromServices] ApproveApplicationHandler handler, Guid referenceId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(referenceId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    [HttpPost("{referenceId:guid}/reject")]
    [ProducesResponseType<ApplicationSubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationSubmissionDto>> Reject(
        [FromServices] RejectApplicationHandler handler, Guid referenceId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(referenceId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    [HttpGet("{referenceId:guid}/documents/{type}")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, DocxContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetDocument(
        [FromServices] GetDocumentHandler handler,
        Guid referenceId,
        DocumentType type,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(referenceId, type, cancellationToken);

        return result.IsSuccess
            ? File(result.Value.Content, DocxContentType, result.Value.Name)
            : ToProblem(result.Error);
    }
}
