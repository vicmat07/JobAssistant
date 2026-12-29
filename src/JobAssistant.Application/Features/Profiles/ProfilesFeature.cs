using FluentValidation;
using JobAssistant.Application.Features.Profiles.Commands.ApproveProfile;
using JobAssistant.Application.Features.Profiles.Commands.CreateProfile;
using JobAssistant.Application.Features.Profiles.Commands.DeleteDraftProfile;
using JobAssistant.Application.Features.Profiles.Commands.UpdateProfile;
using JobAssistant.Application.Features.Profiles.Queries.GetProfile;
using JobAssistant.Application.Features.Profiles.Queries.ListProfiles;
using JobAssistant.Domain.Profiles;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.Application.Features.Profiles;

internal static class ProfilesFeature
{
    public static IServiceCollection AddProfiles(this IServiceCollection services) => services
        .AddScoped<CreateProfileHandler>()
        .AddScoped<UpdateProfileHandler>()
        .AddScoped<ApproveProfileHandler>()
        .AddScoped<DeleteDraftProfileHandler>()
        .AddScoped<GetProfileHandler>()
        .AddScoped<ListProfilesHandler>()
        .AddSingleton<IValidator<CandidateProfile>, CandidateProfileValidator>();
}
