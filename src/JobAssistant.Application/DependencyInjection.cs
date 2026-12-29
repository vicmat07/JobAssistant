using JobAssistant.Application.Common.Users;
using JobAssistant.Application.Features.JobApplications;
using JobAssistant.Application.Features.JobSearches;
using JobAssistant.Application.Features.ProfileImports;
using JobAssistant.Application.Features.Profiles;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddScoped<CurrentUser>()
        .AddProfiles()
        .AddProfileImports()
        .AddJobApplications()
        .AddJobSearches();
}
