using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the bounded-channel envelope of WI-0030: an identity derived from content rather than from an instant, a
/// correlation that survives the reply, the evidence fingerprint carried on both halves, and the two invariants that
/// keep the topology loop-free (two distinct roles, a named conversation).
/// </summary>
public sealed class AgentMessageEnvelopeTests
{
    private static readonly Guid Correlation = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private static readonly Guid Opportunity = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [Fact]
    public void TheSameRequestTwiceIsTheSameMessage()
    {
        var first = AgentMessageEnvelope.Request(
            PiqAgentRole.ThesisGuardian,
            PiqAgentRole.RiskAnalyst,
            Correlation,
            "Where did the drawdown come from?",
            "assessment-fingerprint",
            Opportunity);

        var repeat = AgentMessageEnvelope.Request(
            PiqAgentRole.ThesisGuardian,
            PiqAgentRole.RiskAnalyst,
            Correlation,
            "Where did the drawdown come from?",
            "assessment-fingerprint",
            Opportunity);

        Assert.Equal(first.MessageId, repeat.MessageId);
        Assert.Equal(first.Fingerprint, repeat.Fingerprint);
        Assert.Equal(AgentMessageKind.Request, first.Kind);
        Assert.Null(first.Text);
        Assert.Equal(Correlation, first.CorrelationId);
        Assert.Equal(Opportunity, first.OpportunityId);
    }

    [Fact]
    public void DifferentEvidenceIsADifferentMessage()
    {
        var first = AgentMessageEnvelope.Request(
            PiqAgentRole.ThesisGuardian,
            PiqAgentRole.RiskAnalyst,
            Correlation,
            "Where did the drawdown come from?",
            "assessment-fingerprint-a");

        var second = AgentMessageEnvelope.Request(
            PiqAgentRole.ThesisGuardian,
            PiqAgentRole.RiskAnalyst,
            Correlation,
            "Where did the drawdown come from?",
            "assessment-fingerprint-b");

        Assert.NotEqual(first.MessageId, second.MessageId);
        Assert.NotEqual(first.Fingerprint, second.Fingerprint);
    }

    [Fact]
    public void AReplyReversesTheRolesAndKeepsTheCorrelationAndTheEvidence()
    {
        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.Historian,
            PiqAgentRole.IndustryAnalyst,
            Correlation,
            "Have we seen this sector rotation before?",
            "analogue-fingerprint",
            Opportunity);

        var response = AgentMessageEnvelope.Reply(
            request,
            new AgentModelResponse { Text = "the recorded analogue is ...", ModelId = "piq-test-model" });

        Assert.Equal(AgentMessageKind.Response, response.Kind);
        Assert.Equal(PiqAgentRole.IndustryAnalyst, response.Sender);
        Assert.Equal(PiqAgentRole.Historian, response.Recipient);
        Assert.Equal(request.CorrelationId, response.CorrelationId);
        Assert.Equal(request.EvidenceFingerprint, response.EvidenceFingerprint);
        Assert.Equal(request.OpportunityId, response.OpportunityId);
        Assert.Equal(request.Input, response.Input);
        Assert.Equal("the recorded analogue is ...", response.Text);
        Assert.NotEqual(request.MessageId, response.MessageId);
    }

    [Fact]
    public void ARoleCannotRaiseATurnForItself()
    {
        var exception = Assert.Throws<ArgumentException>(() => AgentMessageEnvelope.Request(
            PiqAgentRole.RiskAnalyst,
            PiqAgentRole.RiskAnalyst,
            Correlation,
            "Assess the same position again."));

        Assert.Contains("two different roles", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AConversationMustBeNamed()
    {
        var exception = Assert.Throws<ArgumentException>(() => AgentMessageEnvelope.Request(
            PiqAgentRole.ThesisGuardian,
            PiqAgentRole.RiskAnalyst,
            Guid.Empty,
            "Where did the drawdown come from?"));

        Assert.Contains("correlation", exception.Message, StringComparison.Ordinal);
    }
}
