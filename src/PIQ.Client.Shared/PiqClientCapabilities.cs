namespace PIQ.Client.Shared;

/// <summary>
/// The capability names the client asks its own session about (<c>WAVE-3.21</c> refinement). The token carries them
/// (<c>DEC-128</c>), the server enforces them, and a control the principal cannot use is not offered — a client that shows
/// an action it will be refused is telling the reader a capability they do not have.
/// </summary>
public static class PiqClientCapabilities
{
    /// <summary>Read the canonical opportunity list and detail.</summary>
    public const string OpportunityRead = "Opportunity.Read";

    /// <summary>Change what the platform tracks: onboarding, archiving and restoring a ticker.</summary>
    public const string OpportunityUpdate = "Opportunity.Update";

    /// <summary>Read the living thesis, its assumptions, its expectations and its audit trail.</summary>
    public const string ThesisRead = "Thesis.Read";

    /// <summary>Author a thesis: state it, move it, and record the evidence behind it.</summary>
    public const string ThesisModify = "Thesis.Modify";

    /// <summary>Administer the platform: destroy a record, trigger a scheduled job (<c>DEC-153</c>).</summary>
    public const string AdministrationManage = "Administration.Manage";
}
