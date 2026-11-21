using System.Globalization;
using PIQ.AgentEngine.Guardrails;
using PIQ.Domain.Interfaces;

namespace PIQ.AgentEngine.Tools;

/// <summary>
/// Reads the return attributions recorded for an opportunity (<c>WI-0031</c>): the resolved strategy, the three
/// components of the return, the ratio the window could define and the drawdown it carried.
/// </summary>
/// <remarks>
/// A missing Sharpe ratio is reported as missing, never as zero: the platform records <c>null</c> when the window never
/// dispersed (<c>DEC-044</c>), and a tool that turned that into <c>0.00</c> would hand the model a number the analyst
/// never recorded.
/// </remarks>
public sealed class ReadAttributionTool : IAgentReadTool
{
    private readonly IPerformanceAttributionRepository _attributions;

    /// <summary>Creates the tool.</summary>
    /// <param name="attributions">Recorded return attributions.</param>
    /// <exception cref="ArgumentNullException"><paramref name="attributions"/> is null.</exception>
    public ReadAttributionTool(IPerformanceAttributionRepository attributions)
    {
        ArgumentNullException.ThrowIfNull(attributions);

        _attributions = attributions;
    }

    /// <inheritdoc />
    public string Name => AgentToolNames.ReadAttribution;

    /// <inheritdoc />
    public string Description =>
        "Reads the recorded return attributions of the opportunity: strategy, capital gain, premium income, dividends and total, with the Sharpe ratio and maximum drawdown the measurement could define.";

    /// <inheritdoc />
    public async ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (!AgentToolArguments.TryGetOpportunityId(call, out var opportunityId))
        {
            return AgentToolArguments.NoOpportunity(call, "a return attribution");
        }

        var take = AgentToolArguments.GetTake(call);

        var recorded = await _attributions
            .GetHistoryAsync(opportunityId, take, cancellationToken)
            .ConfigureAwait(false);

        if (recorded.Count == 0)
        {
            return AgentToolResult.NotFound(
                call,
                "No return has been attributed for this opportunity, so there is no decomposition to explain.");
        }

        var evidence = recorded
            .Select(record => string.Create(
                CultureInfo.InvariantCulture,
                $"{record.MeasurementDate:yyyy-MM-dd} {record.Strategy}: capital {record.CapitalGainReturn}%, premium {record.PremiumIncomeReturn}%, dividends {record.DividendReturn}%, total {record.TotalReturn}%; Sharpe {(record.SharpeRatio is { } sharpe ? sharpe.ToString("0.####", CultureInfo.InvariantCulture) : "not defined over this window")}, maximum drawdown {record.MaxDrawdown}%"))
            .ToList();

        return AgentToolResult.Answered(call, evidence, AgentGuardrail.EvidenceFingerprint(Name, evidence));
    }
}
