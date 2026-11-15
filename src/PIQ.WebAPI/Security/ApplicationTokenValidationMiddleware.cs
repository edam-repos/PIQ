using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PIQ.Domain.Interfaces;

namespace PIQ.WebAPI.Security;

/// <summary>
/// First security checkpoint of the platform gateway (PIQ 06, §3.1). Validates the application,
/// API, license or subscription token before authentication, so unlicensed callers never reach
/// identity or business processing.
/// </summary>
public sealed class ApplicationTokenValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ISecurityProvider _securityProvider;
    private readonly PiqSecurityEndpointOptions _options;
    private readonly ILogger<ApplicationTokenValidationMiddleware> _logger;

    /// <summary>Creates the middleware.</summary>
    /// <param name="next">Next delegate in the pipeline.</param>
    /// <param name="securityProvider">Active security provider.</param>
    /// <param name="options">Platform gateway options.</param>
    /// <param name="logger">Logger for security diagnostics.</param>
    public ApplicationTokenValidationMiddleware(
        RequestDelegate next,
        ISecurityProvider securityProvider,
        Microsoft.Extensions.Options.IOptions<PiqSecurityEndpointOptions> options,
        ILogger<ApplicationTokenValidationMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(securityProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _next = next;
        _securityProvider = securityProvider;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Validates the platform credential and continues the pipeline.</summary>
    /// <param name="context">Current HTTP context.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!_options.RequireApplicationToken ||
            context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var applicationToken = context.Request.Headers[PiqSecurityHeaders.ApplicationToken].ToString();
        var result = await _securityProvider
            .ValidateApplicationTokenAsync(applicationToken, context.RequestAborted)
            .ConfigureAwait(false);

        if (!result.IsValid)
        {
            _logger.LogWarning(
                "Application token validation failed for {Method} {Path}: {Reason}",
                context.Request.Method,
                context.Request.Path,
                result.Reason);

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(
                new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Application token validation failed",
                    Detail = result.Reason,
                    Type = "https://piq.local/problems/application-token-invalid",
                    Instance = context.Request.Path,
                }).ConfigureAwait(false);

            return;
        }

        context.Items[PiqSecurityHeaders.ApplicationTokenResult] = result;
        await _next(context).ConfigureAwait(false);
    }
}
