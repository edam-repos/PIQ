using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the provider-agnostic seam of WI-0030: the ask carries the role, the instruction and the evidence it will explain,
/// its digest covers the evidence and not the clock, and the shipped answerer is a deterministic stub that says what it
/// is instead of pretending to read anything (DEC-046).
/// </summary>
public sealed class AgentModelSeamTests
{
    private static readonly Guid Opportunity = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [Fact]
    public async Task TheStubAnswersTheSameQuestionWithTheSameWords()
    {
        var client = new DeterministicAgentModelClient();
        var request = new AgentModelRequest
        {
            Role = PiqAgentRole.ThesisGuardian,
            SystemPrompt = "Audit the assumptions against recorded fundamentals. Set no score.",
            Input = "Which assumption is contradicted by the latest filing?",
            EvidenceFingerprint = "assessment-fingerprint-a",
            OpportunityId = Opportunity,
            TemperatureCeiling = 0.2m,
        };

        var first = await client.CompleteAsync(request);
        var second = await client.CompleteAsync(request);

        Assert.Equal(first.Text, second.Text);
        Assert.Equal(first.Fingerprint, second.Fingerprint);
        Assert.Equal(DeterministicAgentModelClient.Identifier, first.ModelId);
    }

    [Fact]
    public async Task TheStubAnswersDifferentEvidenceWithDifferentWords()
    {
        var client = new DeterministicAgentModelClient();

        var first = await client.CompleteAsync(Ask("assessment-fingerprint-a"));
        var second = await client.CompleteAsync(Ask("assessment-fingerprint-b"));

        Assert.NotEqual(first.Text, second.Text);
        Assert.NotEqual(first.Fingerprint, second.Fingerprint);
    }

    [Fact]
    public async Task TheStubSaysWhatItIsAndNamesTheEvidenceItDidNotRead()
    {
        var client = new DeterministicAgentModelClient();

        var response = await client.CompleteAsync(Ask("assessment-fingerprint-a"));

        Assert.Contains(DeterministicAgentModelClient.Identifier, response.Text, StringComparison.Ordinal);
        Assert.Contains("assessment-", response.Text, StringComparison.Ordinal);
        Assert.Contains("reads no evidence", response.Text, StringComparison.Ordinal);
        Assert.Contains(nameof(PiqAgentRole.RiskAnalyst), response.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheAskDigestCoversTheEvidenceAndNotTheMomentItWasAsked()
    {
        var first = Ask("assessment-fingerprint-a");
        var repeat = Ask("assessment-fingerprint-a");
        var otherEvidence = Ask("assessment-fingerprint-b");

        // Two asks built at different instants are the same ask: nothing clock-shaped is in the digest (DEC-039).
        Assert.Equal(first.Fingerprint, repeat.Fingerprint);
        Assert.NotEqual(first.Fingerprint, otherEvidence.Fingerprint);
        Assert.Equal(64, first.Fingerprint.Length);
    }

    private static AgentModelRequest Ask(string evidenceFingerprint) =>
        new()
        {
            Role = PiqAgentRole.RiskAnalyst,
            SystemPrompt = "Explain the recorded risk profile. Set no score.",
            Input = "Where did the drawdown come from?",
            EvidenceFingerprint = evidenceFingerprint,
            OpportunityId = Opportunity,
            TemperatureCeiling = 0.2m,
        };
}
