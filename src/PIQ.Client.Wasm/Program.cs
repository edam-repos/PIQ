using ApexCharts;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PIQ.Client.Shared;
using PIQ.Client.Wasm;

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

// One credential store and one session container per tab, both in memory: a refresh drops the token by design. The
// drawer state is per shell too, so a page can ask for the agent panel without a static or a JS round trip.
builder.Services.AddScoped<PiqCredentials>();
builder.Services.AddScoped<PiqSessionState>();
builder.Services.AddScoped<PiqAgentDrawerState>();
builder.Services.AddScoped<PiqApiClient>();

// ApexCharts for Blazor (MIT, DEC-068) owns one chart service per scope; its JavaScript is served from this app's own
// origin through the package's static web assets, so no CDN and no external origin is introduced.
builder.Services.AddApexCharts();

await builder.Build().RunAsync();
