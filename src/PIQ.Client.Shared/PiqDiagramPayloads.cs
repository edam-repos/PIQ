using System.Globalization;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Client.Shared;

/// <summary>
/// The text Mermaid receives, and the one place a diagram's labels are escaped (<c>WI-0039</c>, <c>DEC-084</c>,
/// <c>DEC-088</c>).
/// </summary>
/// <remarks>
/// The source is composed here rather than in JavaScript so that "the diagram draws only recorded facts" is a unit fact
/// instead of a review opinion: the payload builders are the only code that emits a node or an edge, and a test asserts
/// every edge they emit is one of the recorded kinds. A recorded statement can contain quotes, angle brackets and
/// ampersands, so labels are escaped into HTML entities before they cross into Mermaid's grammar; the library's own SVG
/// output is inserted by the interop module, which means no recorded text is ever spliced into HTML by hand
/// (<c>DEC-084</c>).
/// </remarks>
public static class PiqMermaidText
{
    /// <summary>Escape sequence for an ampersand.</summary>
    public const string Ampersand = "&amp;";

    /// <summary>Escape sequence for a double quote, which would otherwise end a quoted label.</summary>
    public const string Quote = "&quot;";

    /// <summary>Escape sequence for an opening angle bracket.</summary>
    public const string LessThan = "&lt;";

    /// <summary>Escape sequence for a closing angle bracket.</summary>
    public const string GreaterThan = "&gt;";

    /// <summary>Escape sequence for a carriage return and a line feed, both collapsed to a space.</summary>
    public const char Space = ' ';

    /// <summary>
    /// Escapes recorded text into a Mermaid quoted label: entities for the four characters that would break the grammar
    /// or the markup, and every run of whitespace collapsed to one space so a statement with a newline stays on one node.
    /// </summary>
    /// <param name="text">Recorded text, which may be <c>null</c> or blank.</param>
    /// <returns>The escaped label; an empty string when nothing was recorded.</returns>
    public static string EscapeLabel(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var escaped = new StringBuilder(text.Length + 16);
        var pendingSpace = false;

        foreach (var character in text.Trim())
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = escaped.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                _ = escaped.Append(Space);
                pendingSpace = false;
            }

            if (character == '&')
            {
                _ = escaped.Append(Ampersand);
            }
            else if (character == '"')
            {
                _ = escaped.Append(Quote);
            }
            else if (character == '<')
            {
                _ = escaped.Append(LessThan);
            }
            else if (character == '>')
            {
                _ = escaped.Append(GreaterThan);
            }
            else
            {
                _ = escaped.Append(character);
            }
        }

        return escaped.ToString();
    }

    /// <summary>
    /// The Mermaid class name that carries a recorded tone (<c>DEC-085</c>). It is derived from
    /// <see cref="PiqScoreTone"/> — the scale's answer, not a second threshold table — and is identifier-safe because
    /// Mermaid's own class statements are tokenised.
    /// </summary>
    /// <param name="tone">The tone <see cref="PiqScoreScale"/> returned for the recorded score.</param>
    /// <returns>The class name the source assigns to the node.</returns>
    public static string ClassName(PiqScoreTone tone) => tone switch
    {
        PiqScoreTone.Healthy => "piqHealthy",
        PiqScoreTone.Caution => "piqCaution",
        PiqScoreTone.Critical => "piqCritical",
        _ => "piqUnknown",
    };

    /// <summary>
    /// The four <c>classDef</c> lines, one per tone. The colours mirror the stylesheet's
    /// <c>--piq-healthy</c> / <c>--piq-caution</c> / <c>--piq-critical</c> / <c>--piq-unknown</c> values because a Mermaid
    /// diagram is an SVG string with its styling embedded, not a styled DOM node that could read a CSS variable.
    /// </summary>
    /// <returns>The four class definitions, separated by newlines.</returns>
    public static string ClassDefinitions() =>
        "classDef piqHealthy fill:#12261a,stroke:#2ea043,stroke-width:2px,color:#e6edf3\n" +
        "classDef piqCaution fill:#2a2113,stroke:#d29922,stroke-width:2px,color:#e6edf3\n" +
        "classDef piqCritical fill:#2a1416,stroke:#f85149,stroke-width:2px,color:#e6edf3\n" +
        "classDef piqUnknown fill:#18202b,stroke:#6e7681,stroke-width:2px,color:#94a3b8";

    /// <summary>The accessible title every diagram carries, so a screen reader is told what the grouping is.</summary>
    public const string AccessibleTitle =
        "PIQ living thesis: recorded assumptions grouped by their recorded validation status";

    /// <summary>
    /// The accessible description of the assumption diagram, which states in words what the edges mean — the same
    /// sentence the page prints (<c>DEC-044</c>: an absence the diagram cannot draw is said, not implied).
    /// </summary>
    public const string AssumptionDescription =
        "The platform records no parent/child link between assumptions, so no dependency edge is drawn. " +
        "The edges below are the recorded validation status grouping each assumption, not a relationship between assumptions.";

    /// <summary>
    /// The accessible description of the event flow, which names the leg it cannot draw.
    /// </summary>
    public const string EventFlowDescription =
        "Recorded edges only: the event that triggered a recalibration, and the assumptions that recalibration " +
        "implicated. No row records an event-to-expectation link, so no expectation is drawn.";
}

/// <summary>
/// One recorded assumption as the assumption diagram draws it (<c>WI-0039</c>, <c>DEC-084</c>, <c>DEC-085</c>): the
/// recorded statement, the recorded validation status, the recorded confidence and the tone the one threshold table
/// assigns to it. Nothing here is judged by the client.
/// </summary>
/// <param name="NodeKey">Identifier Mermaid uses for the node, stable for a given thesis.</param>
/// <param name="AssumptionKey">The recorded assumption identity this node stands for.</param>
/// <param name="Statement">The recorded statement, unescaped.</param>
/// <param name="Status">The recorded validation status.</param>
/// <param name="Confidence">The recorded confidence, exactly as served.</param>
/// <param name="IsAssessed">Whether the platform ever evaluated the assumption (<c>LastEvaluatedDate</c> is recorded).</param>
/// <param name="Tone">The tone <see cref="PiqScoreScale"/> returns for the recorded confidence, or Unknown.</param>
public sealed record PiqAssumptionNode(
    string NodeKey,
    Guid AssumptionKey,
    string Statement,
    string Status,
    decimal Confidence,
    bool IsAssessed,
    PiqScoreTone Tone)
{
    /// <summary>The CSS class that carries the tone, from the one threshold table (<c>DEC-085</c>).</summary>
    public string CssClass => PiqScoreScale.CssClass(Tone);

    /// <summary>
    /// The node's text: the recorded statement, then the recorded facts that colour and group it. An assumption nobody
    /// evaluated says so rather than printing the stored zero as a measurement (<c>DEC-044</c>).
    /// </summary>
    public string Label
    {
        get
        {
            var statement = string.IsNullOrWhiteSpace(Statement) ? "No statement recorded" : Statement;

            return IsAssessed
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} (confidence {1:0.##}, {2})",
                    statement,
                    Confidence,
                    Status)
                : string.Format(CultureInfo.InvariantCulture, "{0} (not evaluated, {1})", statement, Status);
        }
    }
}

/// <summary>
/// One group of the assumption diagram: the recorded validation status and the assumptions recorded under it
/// (<c>DEC-084</c>). The status is the grouping; it is not a relationship between the assumptions in it.
/// </summary>
/// <param name="Status">The recorded validation status this group stands for.</param>
/// <param name="Nodes">The recorded assumptions carrying that status, in the order the read served them.</param>
public sealed record PiqAssumptionGroup(string Status, IReadOnlyList<PiqAssumptionNode> Nodes)
{
    /// <summary>The group's Mermaid title: the recorded status and how many recorded assumptions carry it.</summary>
    public string Title => string.Format(CultureInfo.InvariantCulture, "{0} · {1}", Status, Nodes.Count);
}

/// <summary>
/// The living-thesis assumption diagram (<c>WI-0039</c>): the thesis at the root, one group per recorded validation
/// status, one node per recorded assumption — the status-grouped graph <c>DEC-084</c> decided the recorded data supports.
/// </summary>
/// <remarks>
/// This is a projection, not an analysis. The platform records a flat assumption list with a validation status and a
/// confidence; it records no parent/child link, so no dependency edge is emitted and the grouping is labelled as a
/// grouping. The colour is <see cref="PiqScoreScale"/>'s answer for the recorded confidence, and an assumption nobody
/// evaluated is Unknown rather than red (<c>DEC-044</c>, <c>DEC-085</c>). A thesis with no assumption produces no
/// diagram, so the view can state the absence instead of drawing an empty root.
/// </remarks>
/// <param name="ThesisHealthScore">The thesis's recorded health score, shown on the root node.</param>
/// <param name="Groups">The recorded status groups, in the platform vocabulary's order.</param>
/// <param name="NodeCount">How many recorded assumptions the diagram draws.</param>
/// <param name="UnassessedCount">Of those, how many the platform never evaluated.</param>
public sealed record PiqThesisDiagram(
    decimal ThesisHealthScore,
    IReadOnlyList<PiqAssumptionGroup> Groups,
    int NodeCount,
    int UnassessedCount)
{
    /// <summary>The root node's Mermaid identifier.</summary>
    public const string RootNodeKey = "t";

    /// <summary>Whether the diagram has anything to draw.</summary>
    public bool IsDrawable => NodeCount > 0;

    /// <summary>
    /// Projects the recorded thesis into the diagram, or <c>null</c> when no assumption is recorded — an absence the view
    /// states, never an empty root node.
    /// </summary>
    /// <param name="thesis">The living thesis as <c>GET /api/thesis/{opportunityId}</c> served it.</param>
    /// <returns>The diagram, or <c>null</c> when there is nothing recorded to group.</returns>
    public static PiqThesisDiagram? From(RecordedThesis? thesis)
    {
        if (thesis is null || thesis.Assumptions.Count == 0)
        {
            return null;
        }

        var nodes = new List<PiqAssumptionNode>(thesis.Assumptions.Count);
        var groups = new List<PiqAssumptionGroup>();

        // The platform's own vocabulary order, so the picture does not depend on the order rows were stored in.
        foreach (var status in AssumptionValidationStatus.All)
        {
            var group = new List<PiqAssumptionNode>();

            foreach (var assumption in thesis.Assumptions)
            {
                if (!string.Equals(assumption.ValidationStatus, status, StringComparison.Ordinal))
                {
                    continue;
                }

                var node = ToNode(assumption, nodes.Count);
                nodes.Add(node);
                group.Add(node);
            }

            if (group.Count > 0)
            {
                groups.Add(new PiqAssumptionGroup(status, group));
            }
        }

        // A status outside the vocabulary cannot be stored (ThesisInvariants rejects it); if one ever appears it is
        // grouped under its own recorded name rather than dropped, because dropping a recorded row would be a lie.
        foreach (var group in thesis.Assumptions
                     .Where(assumption => !AssumptionValidationStatus.IsKnown(assumption.ValidationStatus))
                     .GroupBy(assumption => assumption.ValidationStatus, StringComparer.Ordinal)
                     .OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            var groupNodes = new List<PiqAssumptionNode>();

            foreach (var assumption in group)
            {
                var node = ToNode(assumption, nodes.Count);
                nodes.Add(node);
                groupNodes.Add(node);
            }

            groups.Add(new PiqAssumptionGroup(group.Key, groupNodes));
        }

        var unassessed = nodes.Count(node => !node.IsAssessed);

        return new PiqThesisDiagram(thesis.ThesisHealthScore, groups, nodes.Count, unassessed);
    }

    /// <summary>
    /// The Mermaid source for this diagram: a top-down graph whose only edges are the recorded grouping edges, each
    /// labelled with the recorded status and its count (<c>DEC-084</c>).
    /// </summary>
    /// <returns>The source text, ready for <c>mermaid.render</c>.</returns>
    public string ToMermaidSource()
    {
        var source = new StringBuilder();

        _ = source.AppendLine("graph TD");
        _ = source.AppendLine("  accTitle: " + PiqMermaidText.AccessibleTitle);
        _ = source.AppendLine("  accDescr: " + PiqMermaidText.AssumptionDescription);

        _ = source.AppendFormat(
            CultureInfo.InvariantCulture,
            "  {0}[\"Living thesis · health {1:0.##}\"]{2}",
            RootNodeKey,
            ThesisHealthScore,
            Environment.NewLine);

        for (var index = 0; index < Groups.Count; index++)
        {
            var group = Groups[index];
            var groupKey = string.Format(CultureInfo.InvariantCulture, "g{0}", index);

            _ = source.AppendFormat(
                CultureInfo.InvariantCulture,
                "  subgraph {0}[\"{1}\"]{2}",
                groupKey,
                PiqMermaidText.EscapeLabel(group.Title),
                Environment.NewLine);

            foreach (var node in group.Nodes)
            {
                _ = source.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "    {0}[\"{1}\"]{2}",
                    node.NodeKey,
                    PiqMermaidText.EscapeLabel(node.Label),
                    Environment.NewLine);
            }

            _ = source.AppendLine("  end");

            // The one edge kind this diagram emits: the grouping. It is labelled with the recorded status and count so
            // a reader cannot mistake it for a dependency between two assumptions.
            _ = source.AppendFormat(
                CultureInfo.InvariantCulture,
                "  {0} -->|\"{1}\"| {2}{3}",
                RootNodeKey,
                PiqMermaidText.EscapeLabel(group.Title),
                groupKey,
                Environment.NewLine);
        }

        _ = source.AppendLine(PiqMermaidText.ClassDefinitions());

        foreach (var node in Groups.SelectMany(group => group.Nodes))
        {
            _ = source.AppendFormat(
                CultureInfo.InvariantCulture,
                "  class {0} {1}{2}",
                node.NodeKey,
                PiqMermaidText.ClassName(node.Tone),
                Environment.NewLine);
        }

        return source.ToString();
    }

    /// <summary>The nodes of every group, flattened — the flow diagram names the same assumptions by the same keys.</summary>
    /// <returns>One node per recorded assumption.</returns>
    public IEnumerable<PiqAssumptionNode> AllNodes => Groups.SelectMany(group => group.Nodes);

    private static PiqAssumptionNode ToNode(RecordedAssumption assumption, int index)
    {
        // A recorded evaluation is what makes the stored confidence a measurement; without one the stored 0 is not a
        // score the platform stood behind (DEC-044, DEC-085).
        var isAssessed = assumption.LastEvaluatedDate is not null;
        var tone = isAssessed ? PiqScoreScale.ToneFor(assumption.ConfidenceScore) : PiqScoreTone.Unknown;

        return new PiqAssumptionNode(
            string.Format(CultureInfo.InvariantCulture, "a{0}", index),
            assumption.AssumptionId,
            assumption.Statement,
            assumption.ValidationStatus,
            assumption.ConfidenceScore,
            isAssessed,
            tone);
    }
}

/// <summary>What kind of recorded row a flow node stands for (<c>DEC-086</c>).</summary>
public enum PiqEventFlowNodeKind
{
    /// <summary>The event a recalibration recorded as its trigger.</summary>
    Event,

    /// <summary>A recorded recalibration.</summary>
    Recalibration,

    /// <summary>A recorded thesis assumption the recalibration implicated.</summary>
    Assumption,
}

/// <summary>The kind of recorded edge a flow arrow stands for (<c>DEC-086</c>).</summary>
public enum PiqEventFlowEdgeKind
{
    /// <summary><c>EventRecalibration.TriggerEventId</c>: the event that forced the recalibration.</summary>
    RecordedTrigger,

    /// <summary><c>EventRecalibration.ImpactedAssumptionIdsJson</c>: an assumption the recalibration implicated.</summary>
    ImplicatedAssumption,
}

/// <summary>One node of the event flow.</summary>
/// <param name="NodeKey">Identifier Mermaid uses for the node.</param>
/// <param name="Label">The node's text, composed from recorded columns.</param>
/// <param name="Kind">Which recorded row the node stands for.</param>
/// <param name="Tone">The recorded confidence tone for an assumption node; Unknown for the other two kinds.</param>
public sealed record PiqEventFlowNode(string NodeKey, string Label, PiqEventFlowNodeKind Kind, PiqScoreTone Tone);

/// <summary>One recorded edge of the event flow; <see cref="Kind"/> is the recorded column it came from.</summary>
/// <param name="FromNodeKey">The node the recorded row starts at.</param>
/// <param name="ToNodeKey">The node the recorded row points at.</param>
/// <param name="Kind">Which recorded column records this edge.</param>
public sealed record PiqEventFlowEdge(string FromNodeKey, string ToNodeKey, PiqEventFlowEdgeKind Kind);

/// <summary>
/// The recorded event flow (<c>WI-0039</c>, <c>DEC-086</c>): event → recalibration → the assumptions it implicated.
/// </summary>
/// <remarks>
/// Exactly two edges exist in the platform's records and exactly those two are drawn. There is <b>no</b> recorded
/// event→expectation edge — <c>ExpectationRecord</c> carries no event identifier and <c>EventRecalibration</c> carries no
/// expectation identifier — so no expectation node or edge is emitted, and the view says so instead (<c>DEC-044</c>).
/// A recalibration with no recorded trigger is drawn alone and counted; an implicated identifier that names no recorded
/// assumption of this thesis is counted and left out, because a node needs a recorded label.
/// </remarks>
/// <param name="Nodes">The recorded rows the diagram draws, edges' endpoints included.</param>
/// <param name="Edges">The recorded edges, each one backed by a recorded column.</param>
/// <param name="RecalibrationsDrawn">How many recorded recalibrations the diagram draws.</param>
/// <param name="RecalibrationsWithoutTrigger">Of those, how many recorded no trigger event.</param>
/// <param name="UnresolvedImpactCount">How many implicated identifiers named no assumption of this thesis.</param>
/// <param name="IsTruncated">Whether the read served more recalibrations than the diagram draws.</param>
public sealed record PiqEventFlowDiagram(
    IReadOnlyList<PiqEventFlowNode> Nodes,
    IReadOnlyList<PiqEventFlowEdge> Edges,
    int RecalibrationsDrawn,
    int RecalibrationsWithoutTrigger,
    int UnresolvedImpactCount,
    bool IsTruncated)
{
    /// <summary>How many recorded recalibrations the diagram draws, newest first.</summary>
    public const int MaximumRecalibrations = 6;

    /// <summary>Whether the diagram has any recorded row to draw.</summary>
    public bool IsDrawable => Nodes.Count > 0;

    /// <summary>Whether any recorded edge was drawn; a flow of lone rows is legible but says something different.</summary>
    public bool HasRecordedEdges => Edges.Count > 0;

    /// <summary>
    /// Projects the recorded recalibrations and the recorded thesis into the flow, or <c>null</c> when nothing was
    /// recorded to draw.
    /// </summary>
    /// <param name="recalibrations">The recalibrations as <c>GET …/recalibrations</c> served them, newest first.</param>
    /// <param name="thesis">The living thesis, whose assumption labels the implicated nodes reuse.</param>
    /// <returns>The flow, or <c>null</c> when no recalibration is recorded.</returns>
    public static PiqEventFlowDiagram? From(
        IReadOnlyList<RecordedRecalibration>? recalibrations,
        RecordedThesis? thesis)
    {
        if (recalibrations is null || recalibrations.Count == 0)
        {
            return null;
        }

        var assumptions = PiqThesisDiagram
            .From(thesis)?
            .AllNodes
            .ToDictionary(node => node.AssumptionKey) ?? [];

        var drawn = recalibrations.Take(MaximumRecalibrations).ToArray();
        var nodes = new List<PiqEventFlowNode>();
        var edges = new List<PiqEventFlowEdge>();
        var added = new HashSet<string>(StringComparer.Ordinal);
        var withoutTrigger = 0;
        var unresolved = 0;

        // Oldest first: the read serves newest first, and a flow reads left to right in the order it happened.
        for (var index = drawn.Length - 1; index >= 0; index--)
        {
            var recalibration = drawn[index];
            var recalibrationKey = string.Format(CultureInfo.InvariantCulture, "r{0}", index);

            Add(nodes, added, recalibrationKey, RecalibrationLabel(recalibration), PiqEventFlowNodeKind.Recalibration);

            if (recalibration.TriggerEventId is { } trigger && trigger != Guid.Empty)
            {
                var eventKey = string.Format(CultureInfo.InvariantCulture, "e{0}", index);

                Add(nodes, added, eventKey, EventLabel(recalibration), PiqEventFlowNodeKind.Event);
                edges.Add(new PiqEventFlowEdge(eventKey, recalibrationKey, PiqEventFlowEdgeKind.RecordedTrigger));
            }
            else
            {
                withoutTrigger++;
            }

            foreach (var assumptionId in recalibration.ImpactedAssumptionIds.Distinct())
            {
                if (!assumptions.TryGetValue(assumptionId, out var assumption))
                {
                    // The recalibration names an assumption this thesis does not record: nothing recorded can label it.
                    unresolved++;
                    continue;
                }

                Add(nodes, added, assumption.NodeKey, assumption.Label, PiqEventFlowNodeKind.Assumption, assumption.Tone);
                edges.Add(new PiqEventFlowEdge(recalibrationKey, assumption.NodeKey, PiqEventFlowEdgeKind.ImplicatedAssumption));
            }
        }

        return new PiqEventFlowDiagram(
            nodes,
            edges,
            drawn.Length,
            withoutTrigger,
            unresolved,
            recalibrations.Count > MaximumRecalibrations);
    }

    /// <summary>
    /// The Mermaid source for the flow: left-to-right, with one arrow kind per recorded column (<c>DEC-086</c>).
    /// </summary>
    /// <returns>The source text, ready for <c>mermaid.render</c>.</returns>
    public string ToMermaidSource()
    {
        var source = new StringBuilder();

        _ = source.AppendLine("graph LR");
        _ = source.AppendLine("  accTitle: " + PiqMermaidText.AccessibleTitle);
        _ = source.AppendLine("  accDescr: " + PiqMermaidText.EventFlowDescription);

        foreach (var node in Nodes)
        {
            _ = source.AppendFormat(
                CultureInfo.InvariantCulture,
                "  {0}[\"{1}\"]{2}",
                node.NodeKey,
                PiqMermaidText.EscapeLabel(node.Label),
                Environment.NewLine);
        }

        foreach (var edge in Edges)
        {
            _ = source.AppendFormat(
                CultureInfo.InvariantCulture,
                "  {0} -->|\"{1}\"| {2}{3}",
                edge.FromNodeKey,
                EdgeLabel(edge.Kind),
                edge.ToNodeKey,
                Environment.NewLine);
        }

        _ = source.AppendLine(PiqMermaidText.ClassDefinitions());

        foreach (var node in Nodes.Where(node => node.Kind == PiqEventFlowNodeKind.Assumption))
        {
            _ = source.AppendFormat(
                CultureInfo.InvariantCulture,
                "  class {0} {1}{2}",
                node.NodeKey,
                PiqMermaidText.ClassName(node.Tone),
                Environment.NewLine);
        }

        return source.ToString();
    }

    /// <summary>The recorded words an arrow stands for, so no arrow is unexplained.</summary>
    /// <param name="kind">The recorded edge kind.</param>
    /// <returns>The label the diagram prints on the arrow.</returns>
    public static string EdgeLabel(PiqEventFlowEdgeKind kind) => kind switch
    {
        PiqEventFlowEdgeKind.RecordedTrigger => "triggered",
        PiqEventFlowEdgeKind.ImplicatedAssumption => "implicated",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown recorded edge kind."),
    };

    private static void Add(
        List<PiqEventFlowNode> nodes,
        HashSet<string> added,
        string key,
        string label,
        PiqEventFlowNodeKind kind,
        PiqScoreTone tone = PiqScoreTone.Unknown)
    {
        if (!added.Add(key))
        {
            return;
        }

        nodes.Add(new PiqEventFlowNode(key, label, kind, tone));
    }

    private static string RecalibrationLabel(RecordedRecalibration recalibration)
    {
        var title = string.IsNullOrWhiteSpace(recalibration.EventTitle)
            ? recalibration.EventType
            : recalibration.EventTitle;

        if (string.IsNullOrWhiteSpace(title))
        {
            title = "Recalibration";
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} · {1} · magnitude {2:0.#} · {3:yyyy-MM-dd}",
            title,
            recalibration.Classification,
            recalibration.Magnitude,
            recalibration.OccurredAt);
    }

    private static string EventLabel(RecordedRecalibration recalibration)
    {
        var title = string.IsNullOrWhiteSpace(recalibration.EventTitle)
            ? "Recorded event"
            : recalibration.EventTitle;

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} · {1} · {2:yyyy-MM-dd}",
            title,
            recalibration.EventType,
            recalibration.OccurredAt);
    }
}
