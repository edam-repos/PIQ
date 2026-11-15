using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using PIQ.Infrastructure.Security;

namespace PIQ.WebAPI.Security;

/// <summary>
/// Wires the Security Connector Framework into the ASP.NET Core pipeline: application token gateway,
/// JWT bearer authentication (Entra ID and local development issuers) and capability-based
/// authorization policies (PIQ 06, §3.1-§3.3).
/// </summary>
public static class SecurityServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Default Security Provider, JWT bearer authentication and one authorization policy
    /// per platform capability.
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddPiqSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddPiqDefaultSecurity(configuration);

        services.AddOptions<JwtAuthenticationOptions>()
            .Bind(configuration.GetSection(JwtAuthenticationOptions.SectionName));
        services.AddOptions<LocalDevelopmentTokenOptions>()
            .Bind(configuration.GetSection(LocalDevelopmentTokenOptions.SectionName));
        services.AddOptions<PiqSecurityEndpointOptions>()
            .Bind(configuration.GetSection(PiqSecurityEndpointOptions.SectionName));

        services.AddSingleton<IDevelopmentTokenIssuer, LocalDevelopmentTokenIssuer>();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = PiqAuthenticationSchemes.Default;
                options.DefaultChallengeScheme = PiqAuthenticationSchemes.Default;
                options.DefaultScheme = PiqAuthenticationSchemes.Default;
            })
            .AddPolicyScheme(
                PiqAuthenticationSchemes.Default,
                "Entra ID or local development bearer tokens",
                options => options.ForwardDefaultSelector = SelectScheme)
            .AddJwtBearer(PiqAuthenticationSchemes.LocalDevelopment, options =>
            {
                options.MapInboundClaims = false;
                options.RequireHttpsMetadata = false;
            })
            .AddJwtBearer(PiqAuthenticationSchemes.EntraId, options =>
            {
                options.MapInboundClaims = false;
            });

        // Validation parameters are resolved from the bound options rather than read eagerly from the
        // configuration object, so every configuration source added by the host (environment variables,
        // test overrides, key vault) participates in the final decision.
        services.AddOptions<JwtBearerOptions>(PiqAuthenticationSchemes.LocalDevelopment)
            .Configure<IOptions<LocalDevelopmentTokenOptions>>((options, localAccessor) =>
            {
                var local = localAccessor.Value;

                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = local.Issuer,
                    ValidateAudience = true,
                    ValidAudience = local.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = BuildLocalSigningKey(local),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                    RoleClaimType = PiqClaims.Roles,
                };
            });

        services.AddOptions<JwtBearerOptions>(PiqAuthenticationSchemes.EntraId)
            .Configure<IOptions<JwtAuthenticationOptions>>((options, authenticationAccessor) =>
            {
                var entra = authenticationAccessor.Value.EntraId;

                options.RequireHttpsMetadata = entra.RequireHttpsMetadata;

                if (!entra.Enabled || string.IsNullOrWhiteSpace(entra.Authority))
                {
                    return;
                }

                var validateAudience = !string.IsNullOrWhiteSpace(entra.Audience);

                options.Authority = entra.Authority;
                options.Audience = validateAudience ? entra.Audience : null;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = validateAudience,
                    ValidAudience = validateAudience ? entra.Audience : null,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "name",
                    RoleClaimType = PiqClaims.Roles,
                };
            });

        services.AddAuthorization(options =>
        {
            options.DefaultPolicy = new AuthorizationPolicyBuilder(PiqAuthenticationSchemes.Default)
                .RequireAuthenticatedUser()
                .Build();

            foreach (var capability in PiqCapabilities.All)
            {
                options.AddPolicy(capability, policy => policy
                    .RequireAuthenticatedUser()
                    .AddRequirements(new CapabilityRequirement(capability)));
            }
        });

        services.AddSingleton<IAuthorizationHandler, CapabilityAuthorizationHandler>();

        return services;
    }

    /// <summary>
    /// Adds the platform gateway middleware: application token validation runs before authentication
    /// so no caller reaches business functions without a valid platform credential.
    /// </summary>
    /// <param name="app">Application pipeline builder.</param>
    /// <returns>The same pipeline builder for chaining.</returns>
    public static IApplicationBuilder UsePiqSecurity(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseMiddleware<ApplicationTokenValidationMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }

    private static string SelectScheme(HttpContext context)
    {
        var localOptions = context.RequestServices
            .GetRequiredService<IOptions<LocalDevelopmentTokenOptions>>().Value;
        var entraOptions = context.RequestServices
            .GetRequiredService<IOptions<JwtAuthenticationOptions>>().Value.EntraId;

        var entraEnabled = entraOptions.Enabled &&
                           !string.IsNullOrWhiteSpace(entraOptions.Authority) &&
                           !string.IsNullOrWhiteSpace(entraOptions.Audience);

        var authorization = context.Request.Headers.Authorization.ToString();
        const string bearerPrefix = "Bearer ";

        if (authorization.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var rawToken = authorization[bearerPrefix.Length..].Trim();
            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (handler.CanReadToken(rawToken))
                {
                    var issuer = handler.ReadJwtToken(rawToken).Issuer;

                    if (string.Equals(issuer, localOptions.Issuer, StringComparison.Ordinal))
                    {
                        return PiqAuthenticationSchemes.LocalDevelopment;
                    }

                    return entraEnabled
                        ? PiqAuthenticationSchemes.EntraId
                        : PiqAuthenticationSchemes.LocalDevelopment;
                }
            }
            catch (ArgumentException)
            {
                // Malformed tokens fall through to the local handler, which rejects them.
            }
        }

        return entraEnabled && !localOptions.IsUsable
            ? PiqAuthenticationSchemes.EntraId
            : PiqAuthenticationSchemes.LocalDevelopment;
    }

    private static SymmetricSecurityKey BuildLocalSigningKey(LocalDevelopmentTokenOptions options)
    {
        if (options.IsUsable)
        {
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        }

        // Registration requires a key even when issuance is disabled: an ephemeral key makes the handler
        // reject every locally signed token instead of failing at configuration time.
        return new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
    }
}
