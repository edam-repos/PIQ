namespace PIQ.Domain.Models;

/// <summary>
/// Company, industry or macroeconomic event recorded against an opportunity and mapped to
/// expectations (PIQ 05, Domain 12 - Event Intelligence). Impact classification ranges from
/// Strong Positive to Strong Negative, per the Event-to-Expectation pipeline.
/// </summary>
public class CorporateEvent
{
    /// <summary>Date the event occurred or was announced.</summary>
    public DateTime EventDate { get; set; }

    /// <summary>Event category (Earnings, Leadership, M&amp;A, Product, Dividend, Buyback, Macro, ...).</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>Headline of the event.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Narrative summary of the event and its context.</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Impact classification from Strong Positive through Strong Negative.</summary>
    public string ImpactClassification { get; set; } = string.Empty;

    /// <summary>Measured impact on the opportunity confidence score.</summary>
    public decimal ConfidenceImpact { get; set; }

    /// <summary>Measured impact on the opportunity risk score.</summary>
    public decimal RiskImpact { get; set; }

    /// <summary>Measured impact on the recorded expectations.</summary>
    public decimal ExpectationImpact { get; set; }
}
