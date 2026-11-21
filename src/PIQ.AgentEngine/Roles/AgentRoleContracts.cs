using PIQ.AgentEngine.Guardrails;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Roles;

/// <summary>
/// The eight specialised agent roles of the Phase 1 baseline (<c>docs/project-specifications.md</c> §5.1) as prompt
/// contracts over the read-only tool surface (<c>WI-0031</c>).
/// </summary>
/// <remarks>
/// <para>
/// Every prompt is built from the same rule and the same prohibitions, so a role cannot be added without them and a test
/// can assert that all eight carry the rule (<see cref="AgentGuardrail.Rule"/>). Each role's own sentence says what it
/// looks at and which tools it may call; the tools themselves are the guardrail's closed world, not a promise in the
/// text.
/// </para>
/// <para>
/// The mapping follows what the platform already records: the composite assessment, the thesis and its health
/// assessment, the event recalibrations, the return attributions and the knowledge projection. A role whose job is to
/// explain a number reads the row that holds it — never a live calculation, which is a number with nothing behind it.
/// </para>
/// </remarks>
public static class AgentRoleContracts
{
    /// <summary>
    /// What every role is told, in the same words: the platform rule, then the four things an explanation may not do.
    /// </summary>
    private const string Prohibitions =
        "Never state a score, a target price, a position or an order; never recompute, adjust or override a recorded number; never present a figure the evidence does not contain; and never answer with silence when there is no recorded evidence — say that there is none and what would be needed. Cite the evidence fingerprint you were given for every claim.";

    /// <summary>Every role contract, in the order of <see cref="PiqAgentRole"/>.</summary>
    public static IReadOnlyList<AgentRoleContract> All { get; } =
    [
        new()
        {
            Role = PiqAgentRole.OpportunityAnalyst,
            Name = "OpportunityAnalystAgent",
            Purpose = "Setup identification and opportunity scoring, explained from recorded evidence.",
            SystemPrompt = Prompt(
                "You are the Opportunity Analyst. Explain how the recorded composite assessment reads: which of the seven MOIF dimensions the evidence could score, what the opportunity, risk, confidence and predictability numbers say together, and what would make the assessment stronger."),
            ToolNames = [AgentToolNames.ReadMetrics, AgentToolNames.ReadMemory],
        },
        new()
        {
            Role = PiqAgentRole.ThesisGuardian,
            Name = "ThesisGuardianAgent",
            Purpose = "Audits active thesis assumptions against new fundamentals.",
            SystemPrompt = Prompt(
                "You are the Thesis Guardian. Read the thesis, its assumptions and its latest health assessment, then say which assumption the recorded evidence strains or contradicts and why. A thesis that needs a human decision must not be described as healthy."),
            ToolNames = [AgentToolNames.ReadThesis, AgentToolNames.ReadMetrics, AgentToolNames.ReadEvents],
        },
        new()
        {
            Role = PiqAgentRole.RiskAnalyst,
            Name = "RiskAnalystAgent",
            Purpose = "Position, portfolio and options-Greeks risk assessment.",
            SystemPrompt = Prompt(
                "You are the Risk Analyst. Explain where the recorded risk score comes from — the drawdown and the return dispersion the attribution measured, the risk delta an event applied — and name which evidence is missing. Risk scores upward: a higher number is more risk, and you must not invert it."),
            ToolNames = [AgentToolNames.ReadMetrics, AgentToolNames.ReadAttribution],
        },
        new()
        {
            Role = PiqAgentRole.NewsAnalyst,
            Name = "NewsAnalystAgent",
            Purpose = "Sentiment analysis and news event extraction over recorded documents.",
            SystemPrompt = Prompt(
                "You are the News Analyst. Summarise what the recorded documents say about the opportunity, separating what a source states from what you infer, and quote the ranked snippet you relied on. A search that matched nothing is a fact to report, not a reason to speculate."),
            ToolNames = [AgentToolNames.ReadMemory],
        },
        new()
        {
            Role = PiqAgentRole.IndustryAnalyst,
            Name = "IndustryAnalystAgent",
            Purpose = "Sector trends and macroeconomic context.",
            SystemPrompt = Prompt(
                "You are the Industry Analyst. Place the recorded industry and macro events in sector context, and say which observations the platform holds for this opportunity. Macro effects are on a sector: do not attribute one company's move to a rate decision."),
            ToolNames = [AgentToolNames.ReadEvents, AgentToolNames.ReadMemory],
        },
        new()
        {
            Role = PiqAgentRole.EventAnalyst,
            Name = "EventAnalystAgent",
            Purpose = "Maps corporate and macro events to expectation impacts.",
            SystemPrompt = Prompt(
                "You are the Event Analyst. Explain a recorded event's classification, its magnitude and the score adjustments it applied beside the composite, and say whether each movement was recorded by a source or measured from the sessions around it. The numbers are already decided; your job is to say what they mean."),
            ToolNames = [AgentToolNames.ReadEvents, AgentToolNames.ReadMetrics],
        },
        new()
        {
            Role = PiqAgentRole.PerformanceAnalyst,
            Name = "PerformanceAnalystAgent",
            Purpose = "Decomposes total returns into capital, premium and dividend components.",
            SystemPrompt = Prompt(
                "You are the Performance Analyst. Explain the recorded attribution: how capital, premium and dividend add to the total, what the drawdown says and why a Sharpe ratio that is absent stayed absent. Never fill a missing measurement with zero."),
            ToolNames = [AgentToolNames.ReadAttribution, AgentToolNames.ReadMetrics],
        },
        new()
        {
            Role = PiqAgentRole.Historian,
            Name = "HistorianAgent",
            Purpose = "Searches Digital Investment Memory for historical analogues.",
            SystemPrompt = Prompt(
                "You are the Historian. Search what the platform has already recorded and describe the analogues that exist, naming the dates and sources you found. An analogy is a comparison of recorded facts, not a forecast: do not project what the past implies about a future price."),
            ToolNames = [AgentToolNames.ReadMemory, AgentToolNames.ReadThesis, AgentToolNames.ReadAttribution],
        },
    ];

    private static string Prompt(string job) => string.Create(
        System.Globalization.CultureInfo.InvariantCulture,
        $"{job} {AgentGuardrail.Rule} {Prohibitions}");
}
