namespace PIQ.Client.Shared;

/// <summary>
/// The one place the client decides what a recorded score looks like: healthy at 75 and above, a warning from 50 to
/// 74, critical below 50, and <see cref="PiqScoreTone.Unknown"/> when there is no score at all. The thresholds are
/// named here rather than written into a view, which is what <c>WI-0059</c> asks for and what lets 49/50 and 74/75
/// be unit-tested without a rendering package (<c>DEC-061</c>).
/// </summary>
public static class PiqScoreScale
{
    /// <summary>Lowest score rendered as healthy.</summary>
    public const decimal HealthyFloor = 75m;

    /// <summary>Lowest score rendered as a warning; below it the score is critical.</summary>
    public const decimal CautionFloor = 50m;

    /// <summary>
    /// Maps a recorded score to its tone. A missing score is not zero and not "critical": it is
    /// <see cref="PiqScoreTone.Unknown"/>, because an absent measurement is a different fact from a bad one
    /// (<c>DEC-044</c>, WAVE-1.6 constraint 4).
    /// </summary>
    /// <param name="score">Score as the platform recorded it, or <c>null</c> when none was recorded.</param>
    /// <returns>The tone the score is presented in.</returns>
    public static PiqScoreTone ToneFor(decimal? score) => score switch
    {
        null => PiqScoreTone.Unknown,
        >= HealthyFloor => PiqScoreTone.Healthy,
        >= CautionFloor => PiqScoreTone.Caution,
        _ => PiqScoreTone.Critical,
    };

    /// <summary>CSS class that carries the tone's colour, so the view holds no threshold.</summary>
    /// <param name="tone">Tone to render.</param>
    /// <returns>A class name defined in the client's stylesheet.</returns>
    public static string CssClass(PiqScoreTone tone) => tone switch
    {
        PiqScoreTone.Healthy => "piq-tone-healthy",
        PiqScoreTone.Caution => "piq-tone-caution",
        PiqScoreTone.Critical => "piq-tone-critical",
        _ => "piq-tone-unknown",
    };

    /// <summary>Short label for the tone, used where a colour alone would be the only signal.</summary>
    /// <param name="tone">Tone to describe.</param>
    /// <returns>A word a reader can act on.</returns>
    public static string Label(PiqScoreTone tone) => tone switch
    {
        PiqScoreTone.Healthy => "Healthy",
        PiqScoreTone.Caution => "Watch",
        PiqScoreTone.Critical => "Critical",
        _ => "Not recorded",
    };
}

/// <summary>How a recorded score is presented.</summary>
public enum PiqScoreTone
{
    /// <summary>No score was recorded; the absence must be visible as an absence.</summary>
    Unknown = 0,

    /// <summary>Below the caution floor.</summary>
    Critical = 1,

    /// <summary>Between the caution floor and the healthy floor.</summary>
    Caution = 2,

    /// <summary>At or above the healthy floor.</summary>
    Healthy = 3,
}
