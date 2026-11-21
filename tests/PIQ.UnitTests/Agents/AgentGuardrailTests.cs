using System.Reflection;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the guardrail of WI-0032 — <i>analytics determine facts; AI explains meaning</i> — where it is enforced: at the
/// only boundary a tool call crosses. A write-shaped name is refused before the registry is consulted (so even a
/// mistakenly registered write tool cannot run), an unregistered name is refused, an answer without the fingerprint of
/// what it read is refused, and the contracts an agent speaks through have no member that could express a write.
/// </summary>
public sealed class AgentGuardrailTests
{
    private static readonly Guid Correlation = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Theory]
    [InlineData("OpportunityMetrics.Assess")]
    [InlineData("Moif.Score.Set")]
    [InlineData("Thesis.Health.Override")]
    [InlineData("Expectation.Record.Create")]
    [InlineData("Orders.Place")]
    [InlineData("Trade.Execute")]
    [InlineData("SqlServerDbContext.Database.ExecuteSql")]
    public async Task AnAgentCannotNameItsWayToAWrite(string toolName)
    {
        // The tool is deliberately registered: the guardrail must refuse the name even when the composition root made
        // the mistake of handing the agent a write tool.
        var tool = new StubReadTool(toolName);
        var runner = Runner(tool);

        var result = await runner.ReadAsync(Call(toolName));

        Assert.True(result.IsRefused);
        Assert.Equal(0, tool.Calls);
        Assert.Contains("Analytics determine facts", result.Reason, StringComparison.Ordinal);
        Assert.Contains(toolName, result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnregisteredToolIsRefusedAndTheReasonSaysEveryToolOnlyReads()
    {
        var runner = new GuardrailedAgentToolRunner(new ReadOnlyAgentToolbox([]), AgentRoleCatalog.Default);

        var result = await runner.ReadAsync(Call("Memory.Search"));

        Assert.True(result.IsRefused);
        Assert.Contains("Memory.Search", result.Reason, StringComparison.Ordinal);
        Assert.Contains("every tool in this toolbox reads", result.Reason, StringComparison.Ordinal);
        Assert.Equal(Correlation, result.CorrelationId);
        Assert.Equal(PiqAgentRole.Historian, result.RequestedBy);
    }

    [Fact]
    public async Task ARegisteredReadToolAnswersWithItsEvidenceAndItsFingerprint()
    {
        var tool = new StubReadTool(
            "read-thesis",
            call => AgentToolResult.Answered(call, ["assumption 2 is contradicted"], "evidence-fingerprint"));
        var runner = Runner(tool);

        var result = await runner.ReadAsync(Call("read-thesis"));

        Assert.Equal(AgentToolOutcome.Answered, result.Outcome);
        Assert.False(result.IsRefused);
        Assert.Equal(1, tool.Calls);
        Assert.Equal("evidence-fingerprint", result.EvidenceFingerprint);
        Assert.Single(result.Evidence);
    }

    [Fact]
    public async Task AnAnswerWithoutTheFingerprintOfWhatItReadIsRefusedAsUngrounded()
    {
        var tool = new StubReadTool(
            AgentToolNames.ReadMemory,
            call => AgentToolResult.Answered(call, ["a number nobody can point at"], string.Empty));
        var runner = Runner(tool);

        var result = await runner.ReadAsync(Call(AgentToolNames.ReadMemory));

        Assert.True(result.IsRefused);
        Assert.Equal(1, tool.Calls);
        Assert.Contains("without the fingerprint", result.Reason, StringComparison.Ordinal);
        Assert.Empty(result.Evidence);
    }

    [Fact]
    public async Task AToolThatFoundNothingIsAnAnswerRatherThanARefusal()
    {
        var tool = new StubReadTool(
            AgentToolNames.ReadMemory,
            call => AgentToolResult.NotFound(call, "no event is recorded for this opportunity"));
        var runner = Runner(tool);

        var result = await runner.ReadAsync(Call(AgentToolNames.ReadMemory));

        Assert.Equal(AgentToolOutcome.NotFound, result.Outcome);
        Assert.False(result.IsRefused);
        Assert.Empty(result.EvidenceFingerprint);
        Assert.Contains("no event is recorded", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARoleMayNotBorrowAnotherRolesTool()
    {
        // The News Analyst's contract names the memory search and nothing else, so the thesis behind a number is not its
        // to read even though the toolbox holds the tool.
        var tool = new StubReadTool(AgentToolNames.ReadThesis);
        var runner = Runner(tool);

        var result = await runner.ReadAsync(new AgentToolCall
        {
            ToolName = AgentToolNames.ReadThesis,
            RequestedBy = PiqAgentRole.NewsAnalyst,
            CorrelationId = Correlation,
        });

        Assert.True(result.IsRefused);
        Assert.Equal(0, tool.Calls);
        Assert.Contains("NewsAnalystAgent may not call", result.Reason, StringComparison.Ordinal);
        Assert.Contains(AgentToolNames.ReadMemory, result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoToolsCannotShareAName()
    {
        var exception = Assert.Throws<ArgumentException>(() => new ReadOnlyAgentToolbox(
        [
            new StubReadTool("read-thesis"),
            new StubReadTool("READ-THESIS"),
        ]));

        Assert.Contains("read-thesis", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheToolSurfaceHasNoMemberThatStatesAWrite()
    {
        // The first lock, asserted rather than described: a read-tool contract that grew a member named after a write
        // would be caught here before a single agent used it.
        foreach (var type in new[] { typeof(IAgentReadTool), typeof(IAgentToolbox) })
        {
            foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.False(
                    AgentGuardrail.IsWriteShaped(member.Name),
                    $"{type.Name}.{member.Name} states a write.");

                if (member is MethodInfo method && !method.IsSpecialName)
                {
                    Assert.Equal(typeof(ValueTask<AgentToolResult>), method.ReturnType);
                }
            }
        }
    }

    [Fact]
    public void TheContractsAnAgentSpeaksThroughCannotExpressAWrite()
    {
        // No field for a score, an order, a position or a target price anywhere the agent layer speaks: a write cannot be
        // requested because there is nowhere to put the request (WI-0032, WI-0030).
        foreach (var type in new[]
                 {
                     typeof(AgentMessageEnvelope),
                     typeof(AgentModelRequest),
                     typeof(AgentModelResponse),
                     typeof(AgentToolCall),
                 })
        {
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.False(
                    AgentGuardrail.IsWriteShaped(property.Name),
                    $"{type.Name}.{property.Name} states a write.");
            }
        }
    }

    private static GuardrailedAgentToolRunner Runner(params IAgentReadTool[] tools) =>
        new(new ReadOnlyAgentToolbox(tools), AgentRoleCatalog.Default);

    private static AgentToolCall Call(string toolName) =>
        new()
        {
            ToolName = toolName,
            RequestedBy = PiqAgentRole.Historian,
            CorrelationId = Correlation,
        };
}


