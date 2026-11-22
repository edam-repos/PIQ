using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PIQ.Client.Shared;
using PIQ.Client.Wasm;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The API's origin is the only thing this client configures. The WASM bundle is downloadable, so a key, a token or a
// connection string in appsettings.json would be a published secret (DEC-062, WAVE-1.6 constraint 5).
var apiBaseAddress = builder.Configuration["PiqApi:BaseAddress"] ?? "http://localhost:5100/";

builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(apiBaseAddress, UriKind.Absolute),
});

// One credential store and one session container per tab, both in memory: a refresh drops the token by design. The
// drawer state is per shell too, so a page can ask for the agent panel without a static or a JS round trip.
builder.Services.AddScoped<PiqCredentials>();
builder.Services.AddScoped<PiqSessionState>();
builder.Services.AddScoped<PiqAgentDrawerState>();
builder.Services.AddScoped<PiqApiClient>();

await builder.Build().RunAsync();
