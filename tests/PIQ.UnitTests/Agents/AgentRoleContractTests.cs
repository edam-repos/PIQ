using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Roles;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the eight role contracts of WI-0031: one per baseline role, the same name its default agent identity carries, a
/// prompt that states the rule and the prohibitions in every case, and tools that are only the read tools the platform
/// actually exposes.
/// </summary>
public sealed class AgentRoleContractTests
{
    [Fact]
    public void TheEightBaselineRolesEachHaveExactlyOneContractNamedAsTheirIdentity()
    {
        var catalog = AgentRoleCatalog.Default;

        Assert.Equal(8, catalog.Contracts.Count);
        Assert.Equal(
            Enum.GetValues<PiqAgentRole>().Where(role => role != PiqAgentRole.Platform).OrderBy(role => role).ToArray(),
            catalog.Contracts.Select(contract => contract.Role).ToArray());

        foreach (var contract in catalog.Contracts)
        {
            Assert.Equal(PiqAgentIdentities.Get(contract.Role).AgentName, contract.Name);
            Assert.False(string.IsNullOrWhiteSpace(contract.Purpose));
            Assert.NotEmpty(contract.ToolNames);
        }
    }

    [Fact]
    public void EveryPromptStatesTheRuleAndWhatAnExplanationMayNotDo()
    {
        foreach (var contract in AgentRoleCatalog.Default.Contracts)
        {
            Assert.Contains(AgentGuardrail.Rule, contract.SystemPrompt, StringComparison.Ordinal);
            Assert.Contains("Never state a score", contract.SystemPrompt, StringComparison.Ordinal);
            Assert.Contains("Cite the evidence fingerprint", contract.SystemPrompt, StringComparison.Ordinal);
            Assert.Contains("never present a figure the evidence does not contain", contract.SystemPrompt, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EveryRoleNamesOnlyToolsThePlatformExposesAndNoneOfThemStatesAWrite()
    {
        foreach (var contract in AgentRoleCatalog.Default.Contracts)
        {
            foreach (var toolName in contract.ToolNames)
            {
                Assert.Contains(toolName, AgentToolNames.All);
                Assert.False(
                    AgentGuardrail.IsWriteShaped(toolName),
                    $"{contract.Name} names '{toolName}', which states a write.");
            }
        }
    }

    [Fact]
    public void ARoleMayCallOnlyTheToolsItsContractNames()
    {
        var guardian = AgentRoleCatalog.Default.Get(PiqAgentRole.ThesisGuardian);

        Assert.True(guardian.MayCall(AgentToolNames.ReadThesis));
        Assert.True(guardian.MayCall("READ-THESIS"));
        Assert.False(guardian.MayCall(AgentToolNames.ReadMemory));
        Assert.False(guardian.MayCall("OpportunityMetrics.Assess"));
        Assert.False(guardian.MayCall(null));
        Assert.False(guardian.MayCall(string.Empty));
    }

    [Fact]
    public void ACatalogRefusesTwoContractsForOneRole()
    {
        var contract = AgentRoleCatalog.Default.Get(PiqAgentRole.Historian);

        var exception = Assert.Throws<ArgumentException>(() => new AgentRoleCatalog([contract, contract]));

        Assert.Contains("Historian", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACatalogRefusesAContractThatNamesOneToolTwice()
    {
        var duplicate = AgentRoleCatalog.Default.Get(PiqAgentRole.Historian) with
        {
            ToolNames = [AgentToolNames.ReadMemory, AgentToolNames.ReadMemory],
        };

        var exception = Assert.Throws<ArgumentException>(() => new AgentRoleCatalog([duplicate]));

        Assert.Contains("same tool twice", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AContractWithNoInstructionIsRefused()
    {
        var blank = AgentRoleCatalog.Default.Get(PiqAgentRole.Historian) with { SystemPrompt = "  " };

        Assert.Throws<ArgumentException>(() => new AgentRoleCatalog([blank]));
    }
}
