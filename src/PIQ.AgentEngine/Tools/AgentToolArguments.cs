using System.Globalization;
using PIQ.AgentEngine.Guardrails;

namespace PIQ.AgentEngine.Tools;

/// <summary>
/// Turns a tool call's opaque string arguments into the three things a read tool needs: which opportunity, which search,
/// how many rows (<c>WI-0031</c>).
/// </summary>
/// <remarks>
/// A missing or malformed argument is answered as <see cref="AgentToolResult.NotFound"/> rather than as a refusal: the
/// call was allowed to run, there was simply nothing it could look for, and a caller that mistook one for the other
/// would report a policy failure where the mistake was its own.
/// </remarks>
internal static class AgentToolArguments
{
    private const int FallbackTake = 5;
    private const int MaximumTake = 25;

    /// <summary>Reads the required <c>opportunityId</c> argument.</summary>
    /// <param name="call">The call being served.</param>
    /// <param name="opportunityId">The parsed identifier when one was supplied.</param>
    /// <returns><c>true</c> when a non-empty identifier was supplied.</returns>
    public static bool TryGetOpportunityId(AgentToolCall call, out Guid opportunityId)
    {
        ArgumentNullException.ThrowIfNull(call);

        opportunityId = Guid.Empty;

        return call.Arguments.TryGetValue("opportunityId", out var raw) &&
               Guid.TryParse(raw, out opportunityId) &&
               opportunityId != Guid.Empty;
    }

    /// <summary>Answers a call that named no opportunity, naming what was missing.</summary>
    /// <param name="call">The call being served.</param>
    /// <param name="what">The recorded fact the tool reads.</param>
    /// <returns>A recorded "nothing to look for", not a refusal.</returns>
    public static AgentToolResult NoOpportunity(AgentToolCall call, string what) =>
        AgentToolResult.NotFound(
            call,
            string.Create(
                CultureInfo.InvariantCulture,
                $"The call named no usable opportunityId, and {what} belongs to one opportunity."));

    /// <summary>Reads the optional <c>query</c> argument.</summary>
    /// <param name="call">The call being served.</param>
    /// <returns>The query text, trimmed, or an empty string.</returns>
    public static string GetQuery(AgentToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return call.Arguments.TryGetValue("query", out var raw) ? raw.Trim() : string.Empty;
    }

    /// <summary>Reads the optional <c>take</c> argument, bounded so one call cannot ask for the whole table.</summary>
    /// <param name="call">The call being served.</param>
    /// <returns>A positive row count, at most <c>25</c>.</returns>
    public static int GetTake(AgentToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return call.Arguments.TryGetValue("take", out var raw) &&
               int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var take) &&
               take > 0
            ? Math.Min(take, MaximumTake)
            : FallbackTake;
    }
}
