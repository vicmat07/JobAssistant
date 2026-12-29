using JobAssistant.API.Common;
using JobAssistant.Application.Common;
using JobAssistant.Application.Features.JobSearches;
using JobAssistant.Application.Features.JobSearches.Commands.CreateJobSearch;
using JobAssistant.Application.Features.JobSearches.Commands.SetJobSearchActive;
using JobAssistant.Application.Features.JobSearches.Queries.GetJobSearch;
using JobAssistant.Application.Features.JobSearches.Queries.ListJobSearches;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Features.JobSearches;

[Route("api/job-searches")]
public class JobSearchesController : ApiControllerBase
{
    /// <summary>Creates an active search. Its first run starts within seconds.</summary>
    [HttpPost]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<JobSearchDto>> Create(
        [FromServices] CreateJobSearchHandler handler,
        [FromBody] CreateJobSearchRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToJobSearch(), cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { jobSearchId = result.Value.Id }, result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<JobSearchDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<JobSearchDto>>> List(
        [FromServices] ListJobSearchesHandler handler,
        [FromQuery] Guid? candidateProfileId, CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(candidateProfileId, cancellationToken));

    [HttpGet("{jobSearchId:guid}")]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobSearchDto>> Get(
        [FromServices] GetJobSearchHandler handler, Guid jobSearchId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(jobSearchId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>Resumes the search and runs it right away.</summary>
    [HttpPost("{jobSearchId:guid}/activate")]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobSearchDto>> Activate(
        [FromServices] SetJobSearchActiveHandler handler, Guid jobSearchId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(jobSearchId, isActive: true, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    [HttpPost("{jobSearchId:guid}/deactivate")]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobSearchDto>> Deactivate(
        [FromServices] SetJobSearchActiveHandler handler, Guid jobSearchId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(jobSearchId, isActive: false, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }
}
