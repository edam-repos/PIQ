namespace PIQ.AgentEngine.Bus;

/// <summary>
/// The bounded memory of envelopes a process has already admitted (<c>WI-0116</c>, <c>DEC-097</c>).
/// </summary>
/// <remarks>
/// <para>
/// A broker delivers at least once, so the same <c>MessageId</c> can arrive twice. The ledger admits an identifier once
/// and remembers a bounded number of them — the oldest is forgotten when the window is full. Beyond the window a
/// redelivery runs again and writes its own audit row, which is visible rather than silently swallowed; this is a
/// per-process window, never a distributed exactly-once claim.
/// </para>
/// <para>
/// The instance is a singleton and is entered from the receive paths of several roles, so every operation is
/// synchronised. The identifiers are content-derived (<c>DEC-039</c>), which is what makes two deliveries of one request
/// recognisable as one message.
/// </para>
/// </remarks>
public sealed class AgentMessageLedger
{
    private readonly int _capacity;
    private readonly HashSet<Guid> _admitted = [];
    private readonly Queue<Guid> _order = new();
    private readonly Lock _gate = new();

    /// <summary>Creates a ledger that remembers at most <paramref name="capacity"/> identifiers.</summary>
    /// <param name="capacity">Window size; must be positive.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
    public AgentMessageLedger(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        _capacity = capacity;
    }

    /// <summary>How many identifiers the ledger remembers before it forgets the oldest.</summary>
    public int Capacity => _capacity;

    /// <summary>How many identifiers are remembered right now.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _admitted.Count;
            }
        }
    }

    /// <summary>
    /// Admits an identifier once. A second call with the same value is a duplicate and returns <c>false</c> until the
    /// identifier has fallen out of the window.
    /// </summary>
    /// <param name="messageId">Content-derived envelope identity.</param>
    /// <returns><c>true</c> the first time within the window; <c>false</c> for a repeat.</returns>
    public bool TryAdmit(Guid messageId)
    {
        lock (_gate)
        {
            if (!_admitted.Add(messageId))
            {
                return false;
            }

            _order.Enqueue(messageId);

            while (_admitted.Count > _capacity)
            {
                _admitted.Remove(_order.Dequeue());
            }

            return true;
        }
    }

    /// <summary>Forgets every identifier. A test seam, not a production path.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _admitted.Clear();
            _order.Clear();
        }
    }
}
