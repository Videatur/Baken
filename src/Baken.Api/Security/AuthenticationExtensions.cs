using Baken.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;

namespace Baken.Api.Security;

/// <summary>
/// Chooses how callers sign in: with a token from Microsoft Entra ID, or, only in
/// Development and when <c>Authentication:Mode</c> is <c>Demo</c>, as a demo user.
/// </summary>
public static class AuthenticationExtensions
{
    public static IHostApplicationBuilder AddCallerAuthentication(this IHostApplicationBuilder builder)
    {
        if (IsDemoMode(builder.Configuration))
        {
            AddDemoAuthentication(builder);
        }
        else
        {
            AddEntraIdAuthentication(builder);
        }

        builder.Services.AddAuthorization(Policies.Register);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<CurrentUser>();
        builder.Services.AddScoped<ICurrentUser>(services => services.GetRequiredService<CurrentUser>());
        return builder;
    }

    private static bool IsDemoMode(IConfiguration configuration) =>
        string.Equals(configuration["Authentication:Mode"], "Demo", StringComparison.OrdinalIgnoreCase);

    private static void AddDemoAuthentication(IHostApplicationBuilder builder)
    {
        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("Demo authentication can only be used in the Development environment.");
        }

        builder.Services
            .AddAuthentication(DemoAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(DemoAuthenticationHandler.SchemeName, null);
    }

    private static void AddEntraIdAuthentication(IHostApplicationBuilder builder)
    {
        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

        RestrictToCustomers(builder);
    }

    /// <summary>
    /// A multi-tenant app accepts tokens from any Entra ID directory in the world, so the
    /// directories of the customers are listed in <c>Authentication:AllowedTenants</c>.
    /// An empty list lets nobody in.
    /// </summary>
    private static void RestrictToCustomers(IHostApplicationBuilder builder)
    {
        var allowedTenants = builder.Configuration.GetSection("Authentication:AllowedTenants").Get<Guid[]>() ?? [];

        builder.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            var previousHandler = options.Events.OnTokenValidated;
            options.Events.OnTokenValidated = async context =>
            {
                await previousHandler(context);
                if (context.Principal?.FindTenantId() is not { } tenantId || !allowedTenants.Contains(tenantId))
                {
                    context.Fail("This organisation is not a Baken customer.");
                }
            };
        });
    }
}
