using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Roles;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins <c>WAVE-6.1</c> (<c>WI-0308</c>): the roles declare only tools the read-only surface holds, and a declared-but-unavailable
/// name is reported rather than routed.
/// </summary>
public sealed class AgentCapabilitySurfaceTests
{
    [Fact]
    public void TheDefaultCatalogAgreesWithTheReadOnlySurface()
    {
        var reconciliation = AgentCapabilitySurface.Reconcile(AgentRoleCatalog.Default, AgentToolNames.All);

        Assert.True(reconciliation.IsConsistent);
        Assert.Empty(reconciliation.UnavailableTools);
        Assert.Equal(
            Enum.GetValues<PIQ.Domain.Security.PiqAgentRole>().Count(role => role != PIQ.Domain.Security.PiqAgentRole.Platform),
            reconciliation.Roles.Count);
        Assert.All(
            reconciliation.Roles,
            role => Assert.All(role.Tools, tool => Assert.Contains(tool, reconciliation.AvailableTools)));
        Assert.Contains("cannot ask for a write", reconciliation.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ADeclaredToolTheSurfaceDoesNotHoldIsReported()
    {
        // A surface missing four of the five tools: every role that declares them is asking for something it can never receive.
        var reconciliation = AgentCapabilitySurface.Reconcile(AgentRoleCatalog.Default, [AgentToolNames.ReadThesis]);

        Assert.False(reconciliation.IsConsistent);
        Assert.Contains(AgentToolNames.ReadMetrics, reconciliation.UnavailableTools);
        Assert.Contains(AgentToolNames.ReadMemory, reconciliation.UnavailableTools);
        Assert.DoesNotContain(AgentToolNames.ReadThesis, reconciliation.UnavailableTools);
        Assert.Contains(
            reconciliation.Roles,
            role => role.UnavailableTools.Contains(AgentToolNames.ReadMetrics, StringComparer.Ordinal));
        Assert.Contains("must be reconciled", reconciliation.Note, StringComparison.OrdinalIgnoreCase);
    }
}
