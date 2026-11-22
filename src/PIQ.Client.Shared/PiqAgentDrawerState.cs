namespace PIQ.Client.Shared;

/// <summary>
/// The slide-out agent reasoning panel's open state (<c>WI-0036</c> zone 6). The shell renders the drawer, the top bar
/// toggles it, and a page that owns a zone about agent reasoning can ask for it — which is why the state lives here
/// rather than in the layout's own field.
/// </summary>
/// <remarks>
/// It follows <c>WI-0045</c>'s discipline: one event, no state that outlives the shell, and a disposed container that
/// neither opens nor publishes. A page that requests the drawer subscribes while it is alive and unsubscribes in
/// <c>Dispose</c>, so a released renderer cannot be told to re-render.
/// </remarks>
public sealed class PiqAgentDrawerState : IDisposable
{
    private bool _disposed;

    /// <summary>Raised when the drawer opens or closes, so the shell can re-render.</summary>
    public event Action? Changed;

    /// <summary>Whether the drawer is showing.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether the container has been disposed.</summary>
    public bool IsDisposed => _disposed;

    /// <summary>Opens the drawer.</summary>
    public void Open() => Set(open: true);

    /// <summary>Closes the drawer.</summary>
    public void Close() => Set(open: false);

    /// <summary>Opens the drawer when it is closed and closes it when it is open.</summary>
    public void Toggle() => Set(!IsOpen);

    /// <summary>Closes the drawer and stops publishing, so a disposed shell cannot be asked to show anything.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        IsOpen = false;
        Changed = null;
    }

    private void Set(bool open)
    {
        if (_disposed || IsOpen == open)
        {
            return;
        }

        IsOpen = open;
        Changed?.Invoke();
    }
}
