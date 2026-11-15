using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Security;

/// <summary>
/// Composition root for the Security Connector Framework. Registers the Default Security Provider
/// against all provider-agnostic security contracts so that application code never depends on the
/// concrete implementation (PIQ 06, §3.11 - Architectural Principle).
/// </summary>
public static class SecurityServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Default Security Provider and binds <see cref="DefaultSecurityOptions"/> from the
    /// <c>PIQ:Security:Default</c> configuration section.
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddPiqDefaultSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<DefaultSecurityOptions>()
            .Bind(configuration.GetSection(DefaultSecurityOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ApplicationToken),
                "PIQ:Security:Default:ApplicationToken is not configured. Set the environment variable named by "
                + "the ${...} placeholder in appsettings (PIQ_LOCAL_DEV_APPLICATION_TOKEN in development); the "
                + "platform refuses to start without a gateway credential (DEC-016).")
            .Validate(
                options => !options.DevelopmentMode || !options.EnableDevelopmentConvenience || options.Users.Count > 0,
                "PIQ:Security:Default:Users is empty while development token issuance is enabled. Configure the "
                + "local users (with ${...} password placeholders) in appsettings.Development.json; no development "
                + "identity is compiled into the assembly (DEC-016).")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DefaultSecurityProvider>();
        services.TryAddSingleton<ISecurityProvider>(sp => sp.GetRequiredService<DefaultSecurityProvider>());
        services.TryAddSingleton<IAuthenticationProvider>(sp => sp.GetRequiredService<DefaultSecurityProvider>());
        services.TryAddSingleton<IAuthorizationProvider>(sp => sp.GetRequiredService<DefaultSecurityProvider>());
        services.TryAddSingleton<IAgentSecurityProvider>(sp => sp.GetRequiredService<DefaultSecurityProvider>());

        return services;
    }
}
