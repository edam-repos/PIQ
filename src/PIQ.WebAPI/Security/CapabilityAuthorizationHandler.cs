using Microsoft.AspNetCore.Authorization;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Security;

/// <summary>
/// Authorization requirement expressing that the caller must hold a specific capability
/// (PIQ 06, §3.3 - Authorization Services).
/// </summary>
public sealed class CapabilityRequirement : IAuthorizationRequirement
{
    /// <summary>Creates the requirement.</summary>
    /// <param name="capability">Capability that must be granted, for example <c>Thesis.Modify</c>.</param>
    public CapabilityRequirement(string capability)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(capability);
        Capability = capability;
    }

    /// <summary>Capability that must be granted.</summary>
    public string Capability { get; }
}

/// <summary>
/// Evaluates <see cref="CapabilityRequirement"/> instances through the provider-agnostic
/// <see cref="PIQ.Domain.Interfaces.IAuthorizationProvider"/>, so the Web API never encodes
/// authorization rules of its own.
/// </summary>
public sealed class CapabilityAuthorizationHandler : AuthorizationHandler<CapabilityRequirement>
{
    private readonly PIQ.Domain.Interfaces.IAuthorizationProvider _authorizationProvider;
    private readonly ILogger<CapabilityAuthorizationHandler> _logger;

    /// <summary>Creates the handler.</summary>
    /// <param name="authorizationProvider">Provider-agnostic authorization service.</param>
    /// <param name="logger">Logger for authorization diagnostics.</param>
    public CapabilityAuthorizationHandler(
        PIQ.Domain.Interfaces.IAuthorizationProvider authorizationProvider,
        ILogger<CapabilityAuthorizationHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(authorizationProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _authorizationProvider = authorizationProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CapabilityRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        var principal = context.User.ToSecurityPrincipal();
        if (!principal.IsAuthenticated)
        {
            return;
        }

        var cancellationToken = context.Resource is HttpContext httpContext
            ? httpContext.RequestAborted
            : CancellationToken.None;

        var decision = await _authorizationProvider
            .AuthorizeAsync(principal, requirement.Capability, cancellationToken)
            .ConfigureAwait(false);

        if (decision.IsAllowed)
        {
            context.Succeed(requirement);
            return;
        }

        _logger.LogInformation(
            "Authorization denied for principal '{PrincipalName}' ({PrincipalId}) requesting capability '{Capability}': {Reason}",
            principal.Name,
            principal.PrincipalId,
            requirement.Capability,
            decision.Reason);
    }
}
