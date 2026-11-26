using System.Text.RegularExpressions;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the diagram interop surface is the surface the component calls (<c>WI-0039</c>, <c>DEC-083</c>,
/// <c>DEC-088</c>): four exports by the names the C# passes to <c>InvokeVoidAsync</c>, the vendored Mermaid engine and
/// its licence inside the application's own <c>wwwroot</c>, a lazy same-origin load rather than a CDN, an engine
/// initialised so the escaped entities decode, and a disposal that removes the SVG and every listener the module added.
/// </summary>
/// <remarks>
/// A browser is not available to this suite and Mermaid's layout engine needs SVG measurement a stubbed DOM does not
/// provide, so what can be proven without one is proven here; whether the diagram paints is build + unit + host facts
/// (<c>DEC-066</c>, <c>DEC-088</c>).
/// </remarks>
public sealed class PiqMermaidInteropContractTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string Module => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-mermaid.js"));

    [Fact]
    public void TheModuleExportsTheEntryPointsTheComponentInvokes()
    {
        var module = Module;

        Assert.Contains("export async function isAvailable(", module, StringComparison.Ordinal);
        Assert.Contains("export async function render(", module, StringComparison.Ordinal);
        Assert.Contains("export function zoom(", module, StringComparison.Ordinal);
        Assert.Contains("export function dispose(", module, StringComparison.Ordinal);
        Assert.Equal(4, Regex.Matches(module, @"(?m)^export (?:async )?function ").Count);

        // The component imports this exact module and calls these exact names.
        var component = File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqMermaidDiagram.razor"));

        Assert.Contains("\"./js/piq-mermaid.js\"", component, StringComparison.Ordinal);
        foreach (var call in new[] { "\"isAvailable\"", "\"render\"", "\"zoom\"", "\"dispose\"" })
        {
            Assert.Contains(call, component, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheEngineIsLoadedLazilyFromThisApplicationsOwnOriginAndNeverFromTheShell()
    {
        var module = Module;

        // The path is relative to this module, so the script resolves to this application's own origin (DEC-069).
        Assert.Contains("const VendorPath = './vendor/mermaid.min.js';", module, StringComparison.Ordinal);
        Assert.Contains("script.src = new URL(VendorPath, import.meta.url).href;", module, StringComparison.Ordinal);
        Assert.Contains("document.head.appendChild(script);", module, StringComparison.Ordinal);
        Assert.DoesNotContain("https://", module, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cdn.", module, StringComparison.OrdinalIgnoreCase);

        // The shell does not load a 5.28 MB engine on every page: only a page that draws a diagram pays for it (DEC-083).
        // The built shell's import map lists every JavaScript asset under wwwroot — a name mapping that fetches nothing —
        // so what is asserted here is the source shell: no <script> tag and no origin outside this application.
        var shell = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "index.html"));

        Assert.DoesNotContain("mermaid", shell, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("src=\"http", shell, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheVendoredEngineTravelsWithItsLicenceInsideTheApplication()
    {
        var vendor = Path.Combine(ClientRoot, "wwwroot", "js", "vendor");
        var library = Path.Combine(vendor, "mermaid.min.js");
        var licence = Path.Combine(vendor, "mermaid.LICENSE");

        Assert.True(File.Exists(library), "The vendored Mermaid engine is missing from wwwroot/js/vendor.");
        Assert.True(File.Exists(licence), "The vendored engine's licence is missing from wwwroot/js/vendor.");
        Assert.True(new FileInfo(library).Length > 5_000_000, "The vendored engine is suspiciously small for 12.3.0.");

        var text = File.ReadAllText(licence);

        Assert.Contains("MIT License", text, StringComparison.Ordinal);
        Assert.Contains("Knut Sveidqvist", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEngineIsInitialisedStrictWithHtmlLabelsSoTheEscapedEntitiesDecode()
    {
        var module = Module;

        // HTML labels are what makes the C# escaper's entities decode; with SVG text labels they would print literally.
        Assert.Contains("securityLevel: 'strict'", module, StringComparison.Ordinal);
        Assert.Contains("htmlLabels: true", module, StringComparison.Ordinal);
        Assert.Contains("startOnLoad: false", module, StringComparison.Ordinal);
        Assert.Contains("useMaxWidth: false", module, StringComparison.Ordinal);
    }

    [Fact]
    public void DisposalRemovesTheDiagramAndEveryListenerItAttached()
    {
        var module = Module;

        Assert.Contains("diagrams.delete(handle);", module, StringComparison.Ordinal);
        Assert.Contains("detachListeners(state);", module, StringComparison.Ordinal);
        Assert.Contains("state.container.replaceChildren();", module, StringComparison.Ordinal);

        // Every event the module subscribes to is unsubscribed by the same name: a torn-down component holds no handler
        // (DEC-071, DEC-088).
        var added = Regex.Matches(module, @"addEventListener\('([a-z]+)'").Select(match => match.Groups[1].Value).Distinct();
        var removed = Regex.Matches(module, @"removeEventListener\('([a-z]+)'").Select(match => match.Groups[1].Value).Distinct();

        Assert.NotEmpty(added);
        Assert.Equal(added.Order(), removed.Order());
        Assert.Contains("wheel", added);
        Assert.Contains("pointerdown", added);
        Assert.Contains("dblclick", added);
    }

    [Fact]
    public void TheOnlyMarkupInsertedIsTheSvgTheLibraryProduced()
    {
        var module = Module;

        // The library's output is inserted; the module never assembles markup of its own from the source text.
        Assert.Contains("container.innerHTML = result.svg;", module, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", module, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML = `", module, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML = '<", module, StringComparison.Ordinal);
        Assert.DoesNotContain("<svg", module, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSourceIsComposedInCSharpAndHandedOverUnchanged()
    {
        // The builder — not the module — is what emits nodes and edges, which is what makes "no invented structure" a
        // unit fact (DEC-084, DEC-088). The module forwards the source as its second argument and never rewrites it.
        var module = Module;

        Assert.Contains("mermaid.render(`piq-mermaid-${handle}`, source)", module, StringComparison.Ordinal);
        Assert.DoesNotContain("source.replace(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("'graph ", module, StringComparison.Ordinal);

        var component = File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqMermaidDiagram.razor"));

        // The SVG reaches the DOM through the interop module, never through Blazor's MarkupString: no recorded statement
        // is handed to the renderer as HTML by this component (DEC-084, trap 4 of the wave's kickoff).
        Assert.DoesNotContain("MarkupString", component, StringComparison.Ordinal);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PIQ.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
