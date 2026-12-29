using System.Security.Claims;
using JobAssistant.Application.Common.Users;
using JobAssistant.Infrastructure;
using JobAssistant.Infrastructure.Features.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace JobAssistant.API.Features.Accounts;

/// <summary>Accounts and tokens come from ASP.NET Core Identity.</summary>
public static class AccountsFeature
{
    public static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddAuthorization();
        services
            .AddIdentityApiEndpoints<User>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
            })
            .AddUserStore();
        return services;
    }

    /// <summary>Checks who sends the request and limits it to the data of that user.</summary>
    public static void UseAccounts(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        app.Use((context, next) =>
        {
            if (Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                context.RequestServices.GetRequiredService<CurrentUser>().ActAs(userId);
            return next(context);
        });
    }

    public static void MapAccounts(this WebApplication app)
    {
        var group = app.MapGroup("api/account").WithTags("Account");
        group.MapIdentityApi<User>();
        // Identity has no endpoint for this. A browser cannot remove the login cookie itself, because scripts
        // have no access to it.
        group.MapPost("logout", async (SignInManager<User> signInManager) =>
            {
                await signInManager.SignOutAsync();
                return TypedResults.NoContent();
            })
            .RequireAuthorization();
    }

    /// <summary>Tells API clients that they have to send a token.</summary>
    public static void AddBearerToken(this OpenApiOptions options) =>
        options.AddDocumentTransformer((document, _, _) =>
        {
            const string name = "Bearer";
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[name] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                Description = "The accessToken from /api/account/login"
            };
            document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(name, document)] = [] }];
            return Task.CompletedTask;
        });
}
