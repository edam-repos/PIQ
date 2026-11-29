using ApexCharts;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PIQ.Client.Shared;
using PIQ.Client.Wasm;
using PIQ.Client.Wasm.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The API's origin is the only thing this client configures. The WASM bundle is downloadable, so a key, a token or a
// connection string in appsettings.json would be a published secret (DEC-062, WAVE-1.6 constraint 5).
//
// WAVE-3.3-Refinement (DEC-124): the value may be absolute (the API on another origin, as in development) or
// root-relative ("/" when the API itself serves this bundle from the same origin). A relative value resolves against
// the document base, so one bundle works from either host and no origin is baked into it.
var configuredBaseAddress = builder.Configuration["PiqApi:BaseAddress"];
var apiBaseAddress = new Uri(new Uri(builder.HostEnvironment.BaseAddress), configuredBaseAddress ?? "/");

builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = apiBaseAddress,
});

// One credential store and one session container per browser: the session is restored on load and remembered until it
// expires or the analyst signs out (WAVE-3.8). The drawer state is per shell too, so a page can ask for the agent
// panel without a static or a JS round trip.
builder.Services.AddScoped<PiqCredentials>();
builder.Services.AddScoped<PiqSessionState>();
builder.Services.AddScoped<PiqAgentDrawerState>();
builder.Services.AddScoped<PiqApiClient>();

// One diagnostics sink for the page (WAVE-3.10, DEC-129): every failed call and every uncaught browser error is reported
// here, and the panel in the shell reads it.
builder.Services.AddScoped<PiqDiagnostics>();

// Whether the docked panel is open is one page state shared by its bar and the drawer entry (WAVE-3.14, DEC-137).
builder.Services.AddScoped<PiqDiagnosticsView>();

// The session survives a page load (WAVE-3.8, DEC-128): one record in browser storage, owned by these two services.
builder.Services.AddScoped<PiqSessionStorage>();

// The diagnostics trace level survives a page load too (WAVE-3.20, DEC-145): one preference under `piq-trace`, owned by
// one module and one service, read before the first trace.
builder.Services.AddScoped<PiqTraceStorage>();

// The two Blazor-rendered chart libraries take their colours from the same stylesheet tokens the page uses
// (WAVE-3.11, WI-0170): one palette per page, re-read when the theme changes, so no panel carries a private palette.
builder.Services.AddScoped<PiqChartTheme>();

// ApexCharts for Blazor (MIT, DEC-068) owns one chart service per scope; its JavaScript is served from this app's own
// origin through the package's static web assets, so no CDN and no external origin is introduced.
builder.Services.AddApexCharts();

var host = builder.Build();

// The trace level is read before anything can be traced or restored, so a Verbose restore is admitted at the level the
// reader chose rather than at the quiet default it would have had a moment earlier (WAVE-3.20, DEC-145).
await PiqTracePreference.InitializeAsync(host.Services);

// Restore before the first render, so a refresh keeps the analyst signed in and an expired or refused record is cleared
// instead of showing a session the platform will not accept.
await PiqSessionPersistence.InitializeAsync(host.Services);

await host.RunAsync();
