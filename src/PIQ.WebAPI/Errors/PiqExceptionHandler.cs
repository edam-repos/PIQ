using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace PIQ.WebAPI.Errors;

/// <summary>
/// Turns a request the platform could not read into a <c>400</c> the caller can act on (<c>WAVE-6.9</c>, <c>WI-0336</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>A malformed query is the caller's error, not the server's.</b> Minimal APIs throw
/// <see cref="BadHttpRequestException"/> when a typed parameter cannot be bound from the query — an empty <c>groupId=</c>, a word where a
/// number belongs — and the default handler reported every one of those as <c>500</c>, which says the platform broke. It did not: the
/// request did.
/// </para>
/// <para>
/// <b>Everything else still falls through.</b> The handler answers only for the binding failure; any other exception is left to the
/// platform's default handler, so a real fault is still a <c>500</c> with its trace and not disguised as a bad request.
/// </para>
/// </remarks>
public sealed class PiqExceptionHandler : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        await httpContext.Response
            .WriteAsJsonAsync(
                new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "The request could not be read",
                    Detail = badRequest.Message,
                },
                cancellationToken)
            .ConfigureAwait(false);

        return true;
    }
}
