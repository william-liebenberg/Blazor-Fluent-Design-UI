using FluentWorkspace.Demo.Contracts;
using FluentWorkspace.Demo.Wasm;
using FluentWorkspace.UI;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The demo API address comes from wwwroot/appsettings.json; a relative value resolves against the app's own address.
var apiBase = new Uri(new Uri(builder.HostEnvironment.BaseAddress), builder.Configuration["DemoApi:BaseAddress"] ?? "/");
builder.Services.AddFluentWorkspace();
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = apiBase, Timeout = TimeSpan.FromSeconds(20) });
builder.Services.AddScoped<WorkspaceApiClient>();
builder.Services.AddScoped<WorkspaceState>();

await builder.Build().RunAsync();
