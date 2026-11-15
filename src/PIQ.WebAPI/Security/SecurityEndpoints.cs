using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using PIQ.Infrastructure.Security;

namespace PIQ.WebAPI.Security;

/// <summary>
/// Security endpoints: identity introspection and development token issuance
/// (PIQ 06, §3.11 - Development Convenience Features).
/// </summary>
public static class SecurityEndpoints
{
    /// <summary>Maps the security endpoint group.</summary>
    /// <param name="endpoints">Endpoint route builder to extend.</param>
    /// <returns>The same route builder for chaining.</returns>
    public static IEndpointRouteBuilder MapPiqSecurityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup("/api/security").WithTags("Security");

        group.MapGet("/me", (HttpContext context) =>
            {
                var principal = context.User.ToSecurityPrincipal();

                return Results.Ok(new PrincipalResponse(
                    principal.PrincipalId,
                    principal.Name,
                    principal.PrincipalType.ToString(),
                    principal.TenantId,
                    principal.Subscription.ToString(),
                    principal.AgentRole?.ToString(),
                    principal.Capabilities.Order(StringComparer.Ordinal).ToArray()));
            })
            .RequireAuthorization()
            .WithName("GetCurrentPrincipal")
            .WithSummary("Returns the authenticated principal, its tenant, subscription and capabilities.");

        group.MapPost("/development-token", IssueDevelopmentTokenAsync)
            .WithName("IssueDevelopmentToken")
            .WithSummary("Issues a locally signed development bearer token. Disabled unless development tokens are configured.");

        return endpoints;
    }

    private static async Task<IResult> IssueDevelopmentTokenAsync(
        DevelopmentTokenRequest request,
        IAuthenticationProvider authenticationProvider,
        IAgentSecurityProvider agentSecurityProvider,
        IDevelopmentTokenIssuer tokenIssuer,
        IOptions<DefaultSecurityOptions> defaultSecurityOptions,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!tokenIssuer.IsEnabled)
        {
            return Results.Problem(
                title: "Development token issuance is disabled",
                detail: "Configure Authentication:LocalDevelopment to issue development tokens.",
                statusCode: StatusCodes.Status404NotFound);
        }

        AuthenticationRequest authenticationRequest;

        if (request.AgentRole is { } agentRole)
        {
            var profile = agentSecurityProvider.FindAgentProfile(agentRole);
            if (profile is null)
            {
                return Results.Problem(
                    title: "Unknown agent role",
                    detail: $"No agent identity is provisioned for role '{agentRole}'.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            authenticationRequest = new AuthenticationRequest
            {
                Method = AuthenticationMethod.AgentToken,
                Token = $"{defaultSecurityOptions.Value.AgentTokenPrefix}:{profile.AgentName}",
            };
        }
        else
        {
            authenticationRequest = new AuthenticationRequest
            {
                Method = AuthenticationMethod.LocalCredentials,
                UserName = request.UserName,
                Password = request.Password,
            };
        }

        var authentication = await authenticationProvider
            .AuthenticateAsync(authenticationRequest, cancellationToken)
            .ConfigureAwait(false);

        if (!authentication.Succeeded || authentication.Principal is null)
        {
            return Results.Problem(
                title: "Authentication failed",
                detail: authentication.FailureReason,
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var principal = authentication.Principal;
        var accessToken = tokenIssuer.IssueToken(principal);

        return Results.Ok(new DevelopmentTokenResponse(
            accessToken,
            "Bearer",
            (int)tokenIssuer.TokenLifetime.TotalSeconds,
            principal.PrincipalId,
            principal.Name,
            principal.PrincipalType.ToString(),
            principal.TenantId,
            principal.Subscription.ToString(),
            principal.AgentRole?.ToString(),
            principal.Capabilities.Order(StringComparer.Ordinal).ToArray()));
    }

    /// <summary>Request to issue a development bearer token for a local user or an agent identity.</summary>
    /// <param name="UserName">Local user name. Ignored when <paramref name="AgentRole"/> is supplied.</param>
    /// <param name="Password">Local user password. Ignored when <paramref name="AgentRole"/> is supplied.</param>
    /// <param name="AgentRole">Agent role to issue a token for, for example <c>RiskAnalyst</c>.</param>
    public sealed record DevelopmentTokenRequest(
        string? UserName = null,
        string? Password = null,
        PiqAgentRole? AgentRole = null);

    /// <summary>Issued development bearer token and the principal it represents.</summary>
    public sealed record DevelopmentTokenResponse(
        string AccessToken,
        string TokenType,
        int ExpiresIn,
        Guid PrincipalId,
        string Name,
        string PrincipalType,
        string TenantId,
        string Subscription,
        string? AgentRole,
        IReadOnlyList<string> Capabilities);

    /// <summary>Authenticated principal projection returned by <c>/api/security/me</c>.</summary>
    public sealed record PrincipalResponse(
        Guid PrincipalId,
        string Name,
        string PrincipalType,
        string TenantId,
        string Subscription,
        string? AgentRole,
        IReadOnlyList<string> Capabilities);
}
