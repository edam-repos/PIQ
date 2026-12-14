namespace PIQ.Domain.Security;

/// <summary>
/// The eight specialized PIQ agent roles defined by the Phase 1 technical baseline
/// (docs/project-specifications.md §5.1).
/// </summary>
public enum PiqAgentRole
{
    /// <summary>Setup identification and opportunity scoring.</summary>
    OpportunityAnalyst = 0,

    /// <summary>Audits active thesis assumptions against new fundamentals.</summary>
    ThesisGuardian = 1,

    /// <summary>Position, portfolio and options Greeks risk assessment.</summary>
    RiskAnalyst = 2,

    /// <summary>Sentiment analysis and news event extraction.</summary>
    NewsAnalyst = 3,

    /// <summary>Sector trends and macroeconomic context.</summary>
    IndustryAnalyst = 4,

    /// <summary>Maps corporate and macro events to expectation impacts.</summary>
    EventAnalyst = 5,

    /// <summary>Decomposes total returns into capital, premium and dividend components.</summary>
    PerformanceAnalyst = 6,

    /// <summary>Searches the Digital Investment Memory for historical analogues.</summary>
    Historian = 7,

    /// <summary>
    /// The platform itself, as the sender of a request a route raises (<c>WAVE-6.1</c>, <c>WI-0327</c>). It runs no turns and holds no
    /// tools: it is the identity a request comes from, not an agent that answers.
    /// </summary>
    Platform = 8,
}
