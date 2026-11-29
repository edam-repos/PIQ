namespace PIQ.Client.Wasm.Services;

/// <summary>
/// Whether the docked diagnostics panel is open (<c>WAVE-3.14</c>, <c>DEC-137</c>).
/// <para>
/// The panel used to own the flag, which was fine while its bar was the only control. Now the navigation drawer also
/// opens it, and the auto-expand-on-a-new-issue rule lives in the panel: one state behind every control is what keeps
/// the bar, the drawer entry and that rule from disagreeing. It is per page — no storage key — and it raises
/// <see cref="Changed"/> only when the value actually moves.
/// </para>
/// </summary>
public sealed class PiqDiagnosticsView
{
    /// <summary>Whether the panel is showing its entries.</summary>
    public bool IsExpanded { get; private set; }

    /// <summary>Raised after the value changed, never for a no-op.</summary>
    public event Action? Changed;

    /// <summary>Opens the panel. Idempotent: an already-open panel publishes nothing.</summary>
    public void Expand()
    {
        if (IsExpanded)
        {
            return;
        }

        IsExpanded = true;
        Changed?.Invoke();
    }

    /// <summary>Closes the panel. Idempotent: an already-closed panel publishes nothing.</summary>
    public void Collapse()
    {
        if (!IsExpanded)
        {
            return;
        }

        IsExpanded = false;
        Changed?.Invoke();
    }

    /// <summary>Flips the panel and publishes once.</summary>
    public void Toggle()
    {
        IsExpanded = !IsExpanded;
        Changed?.Invoke();
    }
}
