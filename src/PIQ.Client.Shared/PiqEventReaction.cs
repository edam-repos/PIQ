using System.Globalization;

namespace PIQ.Client.Shared;

/// <summary>
/// How the market answered a recorded event (<c>WAVE-3.50</c>, <c>WI-0232</c>): the first session that traded after the event, the change
/// into that session and the volume it carried against the sessions before the event. It is arithmetic over recorded bars, not a
/// judgement: the platform reports what the tape did, not what it means.
/// </summary>
/// <param name="SessionDate">The first trading session after the event.</param>
/// <param name="ReturnPercent">Change from the last close before the session to the session's close, in percent.</param>
/// <param name="VolumeRatio">The session's volume against the average of the recorded sessions before it.</param>
/// <param name="BaselineSessions">How many sessions the volume average was taken over.</param>
public sealed record PiqEventReaction(
    DateOnly SessionDate,
    decimal ReturnPercent,
    decimal VolumeRatio,
    int BaselineSessions)
{
    /// <summary>The line the timeline shows, in the same shape for every event.</summary>
    /// <returns>The sentence, culture-invariant so the evidence reads the same everywhere.</returns>
    public string Describe()
    {
        var session = SessionDate.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        var change = ReturnPercent.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture);
        var volume = BaselineSessions > 0
            ? string.Create(
                CultureInfo.InvariantCulture,
                $" · volume {VolumeRatio:0.##}× the {BaselineSessions}-session average")
            : string.Empty;

        return $"Next session: {change}%{volume} ({session}).";
    }
}

/// <summary>
/// Computes <see cref="PiqEventReaction"/> from the recorded bar series the page already holds. Nothing is inferred: when the series has
/// no session after the event, or no close before it, the answer is <c>null</c> and the timeline says the impact was not measured.
/// </summary>
public static class PiqEventReactions
{
    /// <summary>How many sessions the volume baseline averages.</summary>
    public const int BaselineSessions = 20;

    /// <summary>Computes the reaction to an event dated <paramref name="eventDate"/>.</summary>
    /// <param name="eventDate">The event's date; the reaction is the first session strictly after it.</param>
    /// <param name="bars">Recorded bars, in any order.</param>
    /// <returns>The reaction, or <c>null</c> when the recorded series cannot answer.</returns>
    public static PiqEventReaction? TryCompute(DateTime eventDate, IReadOnlyList<RecordedBar>? bars)
    {
        if (bars is null || bars.Count < 2)
        {
            return null;
        }

        var ordered = bars
            .OrderBy(bar => bar.TradingDate)
            .ToArray();

        var eventDay = DateOnly.FromDateTime(eventDate);
        var index = Array.FindIndex(ordered, bar => DateOnly.FromDateTime(bar.TradingDate) > eventDay);

        if (index <= 0)
        {
            return null;
        }

        var prior = ordered[index - 1];
        var session = ordered[index];

        if (prior.Close <= 0 || session.Close <= 0)
        {
            return null;
        }

        var returnPercent = Math.Round((session.Close - prior.Close) / prior.Close * 100m, 2);

        // The baseline excludes the reaction session itself: comparing the session with itself would flatter every quiet day.
        var baselineStart = Math.Max(0, index - BaselineSessions);
        var baseline = ordered.Skip(baselineStart).Take(index - baselineStart).ToArray();
        var volumeRatio = 0m;

        if (baseline.Length > 0)
        {
            var average = baseline.Average(bar => (decimal)bar.Volume);
            volumeRatio = average > 0 ? Math.Round(session.Volume / average, 2) : 0m;
        }

        return new PiqEventReaction(
            DateOnly.FromDateTime(session.TradingDate),
            returnPercent,
            volumeRatio,
            baseline.Length);
    }
}
