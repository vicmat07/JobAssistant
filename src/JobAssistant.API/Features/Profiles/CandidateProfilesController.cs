using JobAssistant.API.Common;
using JobAssistant.Application.Common;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Application.Features.Profiles.Commands.ApproveProfile;
using JobAssistant.Application.Features.Profiles.Commands.CreateProfile;
using JobAssistant.Application.Features.Profiles.Commands.DeleteDraftProfile;
using JobAssistant.Application.Features.Profiles.Commands.UpdateProfile;
using JobAssistant.Application.Features.Profiles.Queries.GetProfile;
using JobAssistant.Application.Features.Profiles.Queries.ListProfiles;
using JobAssistant.Domain.Profiles;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Features.Profiles;

[Route("api/profiles")]
public class CandidateProfilesController : ApiControllerBase
{
    [HttpPost]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> CreateProfile(
        [FromServices] CreateProfileHandler handler,
        [FromBody] CreateProfileRequest request, 
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(request.ToCandidateProfile(), cancellationToken);
        
        return result.IsSuccess
            ? CreatedAtAction(actionName: nameof(GetProfile), routeValues: new { profileId = result.Value }, value: result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet("{profileId:guid}")]
    [ProducesResponseType<CandidateProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandidateProfileDto>> GetProfile(
        [FromServices] GetProfileHandler handler,
        [FromRoute] Guid profileId, 
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(profileId, cancellationToken);
        
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>For example, the imported profiles that are waiting for approval: ?status=Draft</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProfileSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProfileSummaryDto>>> List(
        [FromServices] ListProfilesHandler handler,
        [FromQuery] ProfileStatus? status, CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(status, cancellationToken));

    /// <summary>Replaces the whole profile. The response of the GET can be edited and sent back as it is.</summary>
    [HttpPut("{profileId:guid}")]
    [ProducesResponseType<CandidateProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandidateProfileDto>> Update(
        [FromServices] UpdateProfileHandler handler,
        Guid profileId, [FromBody] CreateProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(profileId, request.ToCandidateProfile(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>Approves an imported draft, so it can be used for applications and job searches.</summary>
    [HttpPost("{profileId:guid}/approve")]
    [ProducesResponseType<CandidateProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CandidateProfileDto>> Approve(
        [FromServices] ApproveProfileHandler handler, Guid profileId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(profileId, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    /// <summary>Throws an imported draft away. Approved profiles cannot be deleted.</summary>
    [HttpDelete("{profileId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> DeleteDraft(
        [FromServices] DeleteDraftProfileHandler handler, Guid profileId, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(profileId, cancellationToken);

        return result.IsSuccess ? NoContent() : ToProblem(result.Error);
    }
}
