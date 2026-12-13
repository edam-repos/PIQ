using System.Linq.Expressions;
using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// The one rule that decides whether an opportunity is a security a reader may be shown (<c>WAVE-4.13</c>, <c>WI-0265</c>):
/// it is not the platform's fixture, its symbol has the shape of a ticker, and its identity resolved to an exchange.
/// </summary>
/// <remarks>
/// The same evidence `WAVE-3.55` already used to refuse an ineligible fill, promoted to a **visibility** rule so that no
/// user-facing surface lists or opens a row that is not a usable security. It is deliberately narrow: a brand-new ticker
/// whose identity resolved and whose bars have not arrived yet is <b>visible</b>, because absence of history is not
/// absence of a security.
/// <para>
/// The rule exists twice because EF cannot execute an arbitrary method inside a query: <see cref="Visible"/> is the
/// translated form the repository uses for a page and its count, <see cref="IsVisible"/> is the in-memory form the
/// by-id reads use. A unit fact runs both over the same table of cases and fails if they ever disagree — that is what
/// keeps one rule from becoming two.
/// </para>
/// </remarks>
public static class OpportunityVisibility
{
    /// <summary>Longest symbol a ticker may have before it is treated as something else.</summary>
    public const int MaximumSymbolLength = 12;

    /// <summary>The platform's render and smoke fixture, which the gates own and no reader should see.</summary>
    public const string FixtureSymbolPrefix = "SMOKE";

    /// <summary>The translated form of the rule, for a page and the count that must agree with it.</summary>
    /// <remarks>
    /// A row is visible when its exchange is recorded, its symbol is no longer than a ticker may be, carries no space,
    /// and is not the fixture. An empty exchange is the decisive clause: ingestion only records one when the provider
    /// resolved the symbol to a real security.
    /// </remarks>
    public static Expression<Func<OpportunityItem, bool>> Visible =>
        opportunity =>
            opportunity.Identity.Exchange != string.Empty &&
            opportunity.Identity.Symbol.Length > 0 &&
            opportunity.Identity.Symbol.Length <= MaximumSymbolLength &&
            !opportunity.Identity.Symbol.Contains(" ") &&
            !opportunity.Identity.Symbol.StartsWith(FixtureSymbolPrefix);

    /// <summary>The in-memory form of the same rule, for a read that already holds the identity.</summary>
    /// <param name="identity">The security identity as recorded.</param>
    /// <returns><c>true</c> when the row may be shown to a reader.</returns>
    public static bool IsVisible(SecurityIdentity? identity) =>
        identity is not null &&
        !string.IsNullOrWhiteSpace(identity.Exchange) &&
        !string.IsNullOrEmpty(identity.Symbol) &&
        identity.Symbol.Length <= MaximumSymbolLength &&
        !identity.Symbol.Contains(' ', StringComparison.Ordinal) &&
        !identity.Symbol.StartsWith(FixtureSymbolPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Why a row is not visible, phrased for the reader who reached it by identifier, or <c>null</c> when it is.
    /// </summary>
    /// <param name="identity">The security identity as recorded.</param>
    /// <returns>The reason, or <c>null</c>.</returns>
    public static string? Ineligibility(SecurityIdentity? identity)
    {
        if (identity is null)
        {
            return "it has no recorded security identity";
        }

        if (string.IsNullOrEmpty(identity.Symbol))
        {
            return "it has no recorded symbol";
        }

        if (identity.Symbol.Length > MaximumSymbolLength)
        {
            return $"its symbol is longer than the {MaximumSymbolLength} characters a ticker may have";
        }

        if (identity.Symbol.Contains(' ', StringComparison.Ordinal))
        {
            return "its symbol contains a space, so it is not a ticker";
        }

        if (identity.Symbol.StartsWith(FixtureSymbolPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return "it is the platform's fixture, which the smoke and render gates own";
        }

        if (string.IsNullOrWhiteSpace(identity.Exchange))
        {
            return "its identity never resolved to an exchange";
        }

        return null;
    }
}
