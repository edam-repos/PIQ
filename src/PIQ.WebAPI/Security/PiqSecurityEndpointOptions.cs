namespace PIQ.WebAPI.Security;

/// <summary>
/// Platform gateway settings bound from the <c>PIQ:Security</c> configuration section.
/// </summary>
public sealed class PiqSecurityEndpointOptions
{
    /// <summary>Configuration section that binds these options.</summary>
    public const string SectionName = "PIQ:Security";

    /// <summary>
    /// Requires a valid application / subscription token on every non-anonymous request
    /// (PIQ 06, §3.1). Disable only for isolated local diagnostics.
    /// </summary>
    public bool RequireApplicationToken { get; set; } = true;
}
