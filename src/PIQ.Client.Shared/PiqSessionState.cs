namespace PIQ.Client.Shared;

/// <summary>
/// The client's single mutable state container (<c>WI-0045</c>): who is signed in, which opportunity a workbench is
/// looking at, and the last failure a page had to report. It exists so a page transition does not have to carry state
/// through the URL, and it is disposable so a disposed shell cannot keep handing out credentials or raise events.
/// </summary>
public sealed class PiqSessionState : IDisposable
{
    private bool _disposed;

    /// <summary>Creates the container over an in-memory credential store.</summary>
    /// <param name="credentials">Credentials for the current tab.</param>
    public PiqSessionState(PiqCredentials credentials)
    {
        ArgumentNullException.ThrowIfNull(credentials);

        Credentials = credentials;
        Credentials.Changed += OnCredentialsChanged;
    }

    /// <summary>Raised when the session changes, so a subscribed page re-renders.</summary>
    public event Action? Changed;

    /// <summary>Credentials the session runs under.</summary>
    public PiqCredentials Credentials { get; }

    /// <summary>Opportunity the last workbench selected, when one was selected.</summary>
    public Guid? SelectedOpportunityId { get; private set; }

    /// <summary>Symbol of the selected opportunity, when the selection knows one.</summary>
    public string? SelectedSymbol { get; private set; }

    /// <summary>Whether the container has been disposed.</summary>
    public bool IsDisposed => _disposed;

    /// <summary>
    /// Records which opportunity the analyst is looking at. Publishes <see cref="Changed"/> only when the selection is
    /// really different (<c>WI-0100</c>, <c>DEC-074</c>, <c>DEC-075</c>): a page that selects the opportunity it just
    /// loaded must not schedule another load for it.
    /// </summary>
    /// <param name="opportunityId">Opportunity identifier, or <c>null</c> to clear the selection.</param>
    /// <param name="symbol">Ticker of the selected opportunity, when known; blank is stored as <c>null</c>.</param>
    public void SelectOpportunity(Guid? opportunityId, string? symbol = null)
    {
        if (_disposed)
        {
            return;
        }

        // "No symbol" and "an empty symbol" are the same absence, so one representation reaches the drawer (DEC-075).
        var recordedSymbol = string.IsNullOrWhiteSpace(symbol) ? null : symbol;

        // The identifier alone is not enough: a ticker rename is a real change the shell must redraw (DEC-075).
        if (SelectedOpportunityId == opportunityId
            && string.Equals(SelectedSymbol, recordedSymbol, StringComparison.Ordinal))
        {
            return;
        }

        SelectedOpportunityId = opportunityId;
        SelectedSymbol = recordedSymbol;
        Changed?.Invoke();
    }

    /// <summary>Signs the tab out and clears the selection.</summary>
    public void SignOut()
    {
        if (_disposed)
        {
            return;
        }

        SelectedOpportunityId = null;
        SelectedSymbol = null;
        Credentials.Forget();
    }

    /// <summary>
    /// Drops the credentials and stops listening. Called when the shell is torn down, so a disposed container cannot
    /// keep a token in memory or raise an event into a component that no longer exists.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Credentials.Changed -= OnCredentialsChanged;
        Credentials.Forget();
        Changed = null;
    }

    private void OnCredentialsChanged()
    {
        if (_disposed)
        {
            return;
        }

        Changed?.Invoke();
    }
}
