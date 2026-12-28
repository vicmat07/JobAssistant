using JobAssistant.API.Extensions;
using JobAssistant.API.Models;
using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Controllers;

[Route("api/job-searches")]
public class JobSearchesController(IJobSearchService jobSearchService) : ApiControllerBase
{
    /// <summary>Creates an active search. Its first run starts within seconds.</summary>
    [HttpPost]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<JobSearchDto>> Create(
        [FromBody] CreateJobSearchRequest request, CancellationToken cancellationToken)
    {
        var result = await jobSearchService.CreateAsync(request.ToJobSearch(), cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { jobSearchId = result.Value.Id }, result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<JobSearchDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<JobSearchDto>>> List(
        [FromQuery] Guid? candidateProfileId, CancellationToken cancellationToken) =>
        Ok(await jobSearchService.ListAsync(candidateProfileId, cancellationToken));

    [HttpGet("{jobSearchId:guid}")]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobSearchDto>> Get(Guid jobSearchId, CancellationToken cancellationToken)
    {
        var result = await jobSearchService.GetAsync(jobSearchId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>Resumes the search and runs it right away.</summary>
    [HttpPost("{jobSearchId:guid}/activate")]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<JobSearchDto>> Activate(Guid jobSearchId, CancellationToken cancellationToken) =>
        SetActiveAsync(jobSearchId, true, cancellationToken);

    [HttpPost("{jobSearchId:guid}/deactivate")]
    [ProducesResponseType<JobSearchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<JobSearchDto>> Deactivate(Guid jobSearchId, CancellationToken cancellationToken) =>
        SetActiveAsync(jobSearchId, false, cancellationToken);

    private async Task<ActionResult<JobSearchDto>> SetActiveAsync(
        Guid jobSearchId, bool isActive, CancellationToken cancellationToken)
    {
        var result = await jobSearchService.SetActiveAsync(jobSearchId, isActive, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }
}
