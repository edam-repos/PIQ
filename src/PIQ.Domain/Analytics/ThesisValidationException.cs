namespace PIQ.Domain.Analytics;

/// <summary>
/// Raised when a thesis submission breaks one of the framework's invariants
/// (<see cref="ThesisInvariants"/>). Carries every violation, not the first, so a caller fixes one document
/// instead of one field per round trip. The API maps it to <c>400 Bad Request</c>.
/// </summary>
public sealed class ThesisValidationException : Exception
{
    /// <summary>Creates the exception from the violations that were found.</summary>
    /// <param name="violations">Human-readable invariant violations.</param>
    public ThesisValidationException(IReadOnlyList<string> violations)
        : base(BuildMessage(violations))
    {
        Violations = violations;
    }

    /// <summary>Every violation that was found.</summary>
    public IReadOnlyList<string> Violations { get; }

    private static string BuildMessage(IReadOnlyList<string> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);

        return "The thesis submission is invalid: " + string.Join(" ", violations);
    }
}
