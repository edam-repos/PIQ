using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using System.IdentityModel.Tokens.Jwt;

namespace PIQ.WebAPI.Security;

/// <summary>
/// Issues locally signed bearer tokens for development and demonstration use
/// (PIQ 06, §3.11 - Development Convenience Features). The token carries the same identity and
/// capability claims that a production provider emits, so the rest of the pipeline is identical.
/// </summary>
public sealed class LocalDevelopmentTokenIssuer : IDevelopmentTokenIssuer
{
    private readonly LocalDevelopmentTokenOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LocalDevelopmentTokenIssuer> _logger;

    /// <summary>Creates the issuer.</summary>
    /// <param name="options">Development token options.</param>
    /// <param name="timeProvider">Clock abstraction used for token lifetime.</param>
    /// <param name="logger">Logger for configuration diagnostics.</param>
    public LocalDevelopmentTokenIssuer(
        IOptions<LocalDevelopmentTokenOptions> options,
        TimeProvider timeProvider,
        ILogger<LocalDevelopmentTokenIssuer> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;

        if (_options.Enabled && !_options.IsUsable)
        {
            _logger.LogWarning(
                "Local development tokens are enabled but the signing key is shorter than {MinimumLength} characters. Token issuance stays disabled.",
                LocalDevelopmentTokenOptions.MinimumSigningKeyLength);
        }
    }

    /// <inheritdoc />
    public bool IsEnabled => _options.IsUsable;

    /// <inheritdoc />
    public TimeSpan TokenLifetime => TimeSpan.FromMinutes(Math.Max(1, _options.TokenLifetimeMinutes));

    /// <inheritdoc />
    public string IssueToken(SecurityPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        if (!IsEnabled)
        {
            throw new InvalidOperationException(
                "Local development token issuance is not enabled. Configure Authentication:LocalDevelopment.");
        }

        var claims = new List<Claim>
        {
            new(PiqClaims.PrincipalId, principal.PrincipalId.ToString()),
            new(PiqClaims.PrincipalType, principal.PrincipalType.ToString()),
            new(PiqClaims.Tenant, principal.TenantId),
            new(PiqClaims.Subscription, principal.Subscription.ToString()),
            new(ClaimTypes.Name, principal.Name),
        };

        foreach (var capability in principal.Capabilities)
        {
            claims.Add(new Claim(PiqClaims.Capability, capability));
        }

        foreach (var deniedCapability in principal.DeniedCapabilities)
        {
            claims.Add(new Claim(PiqClaims.DeniedCapability, deniedCapability));
        }

        if (principal.AgentRole is { } agentRole)
        {
            claims.Add(new Claim(PiqClaims.AgentRole, agentRole.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(principal.DelegatedFrom))
        {
            claims.Add(new Claim(PiqClaims.DelegatedFrom, principal.DelegatedFrom));
        }

        var now = _timeProvider.GetUtcNow();
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.UtcDateTime.Add(TokenLifetime),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
