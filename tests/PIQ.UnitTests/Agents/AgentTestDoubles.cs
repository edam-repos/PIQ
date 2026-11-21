using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Model;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// A clock that does not move, so an agent-turn record's instant is asserted rather than observed.
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    public FixedTimeProvider(DateTimeOffset utcNow) => UtcNow = utcNow;

    public DateTimeOffset UtcNow { get; }

    public override DateTimeOffset GetUtcNow() => UtcNow;
}

/// <summary>
/// A model client that answers deterministically and keeps every ask it received, so a test can assert what the engine
/// actually sent rather than what it was configured to send. No network, no key, no package.
/// </summary>
internal sealed class RecordingAgentModelClient : IAgentModelClient
{
    /// <summary>The identifier this double reports on every answer.</summary>
    public const string ModelIdentifier = "piq-test-model";

    private readonly Func<AgentModelRequest, CancellationToken, ValueTask<AgentModelResponse>> _answer;

    public RecordingAgentModelClient(
        Func<AgentModelRequest, CancellationToken, ValueTask<AgentModelResponse>>? answer = null) =>
        _answer = answer ?? ((request, _) => ValueTask.FromResult(new AgentModelResponse
        {
            Text = $"test answer for {request.Role}",
            ModelId = ModelIdentifier,
        }));

    /// <inheritdoc />
    public string ModelId => ModelIdentifier;

    /// <summary>Every ask the engine sent, in order.</summary>
    public List<AgentModelRequest> Requests { get; } = [];

    /// <inheritdoc />
    public ValueTask<AgentModelResponse> CompleteAsync(
        AgentModelRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Requests.Add(request);

        return _answer(request, cancellationToken);
    }
}

/// <summary>
/// A tool a test registers under a name of its choosing — including a name the guardrail should never allow to run — and
/// which counts how often it was reached.
/// </summary>
internal sealed class StubReadTool : IAgentReadTool
{
    private readonly Func<AgentToolCall, AgentToolResult> _answer;

    public StubReadTool(string name, Func<AgentToolCall, AgentToolResult>? answer = null)
    {
        Name = name;
        _answer = answer ?? (call => AgentToolResult.Answered(
            call,
            [$"{name} read one recorded row"],
            AgentGuardrail.EvidenceFingerprint(name, [$"{name} read one recorded row"])));
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public string Description => "a test tool";

    /// <summary>How many times the tool was actually reached.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc />
    public ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        Calls++;

        return ValueTask.FromResult(_answer(call));
    }
}
