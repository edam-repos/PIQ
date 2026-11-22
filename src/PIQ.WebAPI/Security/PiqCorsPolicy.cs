namespace PIQ.WebAPI.Security;

/// <summary>
/// The cross-origin boundary the WASM client calls through (<c>DEC-062</c>). The API and the client are two
/// processes with two origins during development, so the browser needs a policy to permit the call; the
/// policy is configuration, never a wildcard, and never credentialed.
/// </summary>
public sealed class PiqCorsOptions
{
    /// <summary>Configuration section that carries the allowed origins.</summary>
    public const string SectionName = "PIQ:Cors";

    /// <summary>Name of the policy every client request is evaluated against.</summary>
    public const string PolicyName = "piq-client";

    /// <summary>
    /// Origins allowed to call the API. An empty list allows no cross-origin caller at all, which is the
    /// safe default for a host that has not been told which client it serves (<c>DEC-062</c>).
    /// </summary>
    public IReadOnlyList<string> AllowedOrigins { get; set; } = Array.Empty<string>();
}

/// <summary>Wires the client origin boundary into the host.</summary>
public static class PiqCorsPolicy
{
    /// <summary>
    /// Registers the <c>piq-client</c> policy from <c>PIQ:Cors:AllowedOrigins</c>. Headers and methods are open
    /// because the client sends <c>Authorization</c>, <c>Content-Type</c> and the platform's application token
    /// header and needs <c>OPTIONS</c>; credentials are deliberately not allowed, because the client carries a
    /// bearer token in memory and never a cookie.
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Configuration the origins are read from, at resolution time (<c>DEC-004</c>).</param>
    /// <returns>The same collection for chaining.</returns>
    public static IServiceCollection AddPiqClientCors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(PiqCorsOptions.SectionName);
        services.Configure<PiqCorsOptions>(section);

        var origins = section.Get<PiqCorsOptions>()?.AllowedOrigins ?? Array.Empty<string>();
        var allowed = origins
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        services.AddCors(options => options.AddPolicy(PiqCorsOptions.PolicyName, policy =>
        {
            policy.AllowAnyHeader().AllowAnyMethod();

            if (allowed.Length > 0)
            {
                policy.WithOrigins(allowed);
            }
        }));

        return services;
    }
}
