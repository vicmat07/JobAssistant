using JobAssistant.API.Extensions;
using JobAssistant.API.Models;
using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Controllers;

[Route("api/profiles")]
public class CandidateProfilesController(ICandidateProfileService profileService) : ApiControllerBase
{
    [HttpPost]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> CreateProfile(
        [FromBody] CreateProfileRequest request, 
        CancellationToken cancellationToken = default)
    {
        var result = await profileService.CreateProfileAsync(request.ToCandidateProfile(), cancellationToken);
        
        return result.IsSuccess
            ? CreatedAtAction(actionName: nameof(GetProfile), routeValues: new { profileId = result.Value }, value: result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet("{profileId:guid}")]
    [ProducesResponseType<CandidateProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandidateProfileDto>> GetProfile(
        [FromRoute] Guid profileId, 
        CancellationToken cancellationToken = default)
    {
        var result = await profileService.GetByIdAsync(profileId, cancellationToken);
        
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>For example, the imported profiles that are waiting for approval: ?status=Draft</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProfileSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProfileSummaryDto>>> List(
        [FromQuery] ProfileStatus? status, CancellationToken cancellationToken) =>
        Ok(await profileService.ListAsync(status, cancellationToken));

    /// <summary>Replaces the whole profile. The response of the GET can be edited and sent back as it is.</summary>
    [HttpPut("{profileId:guid}")]
    [ProducesResponseType<CandidateProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandidateProfileDto>> Update(
        Guid profileId, [FromBody] CreateProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await profileService.UpdateAsync(profileId, request.ToCandidateProfile(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>Approves an imported draft, so it can be used for applications and job searches.</summary>
    [HttpPost("{profileId:guid}/approve")]
    [ProducesResponseType<CandidateProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CandidateProfileDto>> Approve(Guid profileId, CancellationToken cancellationToken)
    {
        var result = await profileService.ApproveAsync(profileId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>Throws an imported draft away. Approved profiles cannot be deleted.</summary>
    [HttpDelete("{profileId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> DeleteDraft(Guid profileId, CancellationToken cancellationToken)
    {
        var result = await profileService.DeleteDraftAsync(profileId, cancellationToken);

        return result.IsSuccess ? NoContent() : ToProblem(result.Error);
    }
}
