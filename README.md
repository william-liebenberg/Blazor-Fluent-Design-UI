# FluentWorkspace UI · 0.3.0
A reusable Pane-inspired design system for Blazor, built on Microsoft Fluent UI. Two .NET 11 demos show the same sample workspace: an Interactive Server app and a standalone Blazor WebAssembly app that loads its data from a demo ASP.NET Core Web API. No business state or demo routes are included in the library.

## Screenshots
The full `/components` gallery with the built-in Aurora theme (click an image for full size):

<table>
  <tr>
    <th>Light</th>
    <th>Dark</th>
  </tr>
  <tr>
    <td><a href="docs/images/components-light.webp"><img src="docs/images/components-light.webp" alt="FluentWorkspace component gallery in light mode: glass shell, metrics, charts, calendar and theme controls" width="420"></a></td>
    <td><a href="docs/images/components-dark.webp"><img src="docs/images/components-dark.webp" alt="FluentWorkspace component gallery in dark mode: glass shell, metrics, charts, calendar and theme controls" width="420"></a></td>
  </tr>
</table>

<details>
<summary>Mobile (390px)</summary>

<table>
  <tr>
    <th>Light</th>
    <th>Dark</th>
  </tr>
  <tr>
    <td><a href="docs/images/components-mobile-light.webp"><img src="docs/images/components-mobile-light.webp" alt="Component gallery at 390px wide in light mode with bottom navigation" width="240"></a></td>
    <td><a href="docs/images/components-mobile-dark.webp"><img src="docs/images/components-mobile-dark.webp" alt="Component gallery at 390px wide in dark mode with bottom navigation" width="240"></a></td>
  </tr>
</table>

</details>

Regenerate with the demo running (Node 22+ and Microsoft Edge or Chrome; set `BROWSER_PATH` to choose a browser): `node scripts/capture-screenshots.mjs http://localhost:56292/`. Captures use reduced motion so animations show their final state; ambient glows and the sidebar are pinned to the 1440×900 or 390×844 viewport so the full-page image matches what users see while scrolling.

## Run the demo
Install the .NET 11 SDK. From this directory:
```sh
dotnet restore FluentWorkspace.slnx
dotnet build FluentWorkspace.slnx
dotnet run --project src/FluentWorkspace.Demo.Server
```
Open the URL printed by the host. Visit `/components` for the gallery. The demo also includes sample Overview, Tasks, Projects, Calendar, Insights, Team and Settings pages that compose the library components with Fluent forms and data grids.

### WebAssembly demo with Web API
The same pages run client-side in `src/FluentWorkspace.Demo.Wasm`, with data served by `src/FluentWorkspace.Demo.Api`. Start both, in two terminals:
```sh
dotnet run --project src/FluentWorkspace.Demo.Api    # http://localhost:5294
dotnet run --project src/FluentWorkspace.Demo.Wasm   # http://localhost:5296
```
Then open http://localhost:5296. The app starts a session (`POST /api/sessions`) and sends its id in the `X-Workspace-Session` header. Each session holds its own in-memory copy of the sample data, so changes last until you reload. Sessions end after 30 idle minutes, and at most 1000 are kept (`Sessions` in the API's appsettings.json). The API only allows the origin listed in `Cors:AllowedOrigins`; the client reads the API address from `wwwroot/appsettings.json` (`DemoApi:BaseAddress`). If you change either port, update both. The DTOs and the typed `WorkspaceApiClient` are in `src/FluentWorkspace.Demo.Contracts`. The API has no authentication and is for local demos only. If it is not running, the app shows an error with a **Try again** button.

## Consume in another Blazor Web App
Add a project reference to `src/FluentWorkspace.UI/FluentWorkspace.UI.csproj` or install the locally packed NuGet package. Register `builder.Services.AddFluentWorkspace();` (namespace `FluentWorkspace.UI`) instead of separately registering Fluent UI. Enable interactive server rendering in the host and render Routes interactively. Add the following to App.razor head:
```html
<link rel="stylesheet" href="_content/Microsoft.FluentUI.AspNetCore.Components/css/reboot.css" />
<link rel="stylesheet" href="_content/Microsoft.FluentUI.AspNetCore.Components/Microsoft.FluentUI.AspNetCore.Components.bundle.scp.css" />
<link rel="stylesheet" href="_content/FluentWorkspace.UI/workspace.css" />
```
Set body margin to zero in your host CSS. The shell loads its own JS module. Add `@using FluentWorkspace.UI` and `@using FluentWorkspace.UI.Components` to your imports. Fluent UI Blazor 5 requires `<FluentProviders />` once, after the shell in the top-level layout (dialogs, tooltips and message bars depend on it). Example layout:
```razor
@inherits LayoutComponentBase
<WorkspaceShell Brand="My app" UserName="Guest" Links="Links">
    <ChildContent>@Body</ChildContent>
</WorkspaceShell>
<FluentProviders />
@code {
    private static readonly WorkspaceLink[] Links = [new("Home", "/", "⌂")];
}
```
See docs/components.md for component contracts and theming. Users can switch themes with `<ThemePicker />` (for example in the shell's `TopbarContent`) and create, edit, duplicate and delete themes with `<ThemeEditor />`; each theme supports light, dark or both modes and a Glass, Solid, Flat or Neon surface style (13 built-in presets cover every style: for example Nordic and Sandstone are solid, Paper, Graphite and Linen are flat, and Synthwave, Circuit and Volt are neon). Configure built-in themes, the default and storage with `AddFluentWorkspace(themes => ...)`.

The library has no dependency on the ASP.NET Core shared framework, so it also works in standalone WebAssembly apps. Register the same services there, link the same stylesheets in `wwwroot/index.html`, and give the shell a unique `StorageKey` (see `src/FluentWorkspace.Demo.Wasm`). Server hosts that prerender should let the shell read its display-preference cookie from the request, so the first frame paints the saved mode and theme:
```csharp
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IWorkspaceCookieReader, RequestCookieReader>();

sealed class RequestCookieReader(IHttpContextAccessor accessor) : IWorkspaceCookieReader
{
    public string? Read(string name) =>
        accessor.HttpContext is { } context && !context.WebSockets.IsWebSocketRequest ? context.Request.Cookies[name] : null;
}
```

## Package
```sh
dotnet pack src/FluentWorkspace.UI -c Release -o ./artifacts
```
Add `artifacts` as a local NuGet source and install FluentWorkspace.UI 0.3.0. The package includes static web assets. **Upgrading from 0.2.0:** the package no longer references `Microsoft.AspNetCore.App`, and the shell no longer reads cookies from a cascading `HttpContext`. Server hosts that prerender must register an `IWorkspaceCookieReader` (above) to keep the flash-free first paint; without one, the first frame uses the defaults and then cross-fades. The centrally managed Fluent UI Blazor version is pinned to 5.1.0 in `Directory.Packages.props` (Central Package Management rejects floating versions, NU1011); update it deliberately and re-verify before packing or releasing. No package has been published.

## Tests
```sh
dotnet test --solution FluentWorkspace.slnx
```
- `tests/FluentWorkspace.UI.Tests` (xUnit v3): theme models, colour parsing, validation, CSS generation, `WorkspaceThemeService`, the localStorage store, the cookie reader and DI registration.
- `tests/FluentWorkspace.UI.ComponentTests` (xUnit v3 + bUnit): `ThemePicker`, `ThemeEditor`, `WorkspaceShell`, `StatusMessage`, `ChecklistCard` and the dashboard cards.
- `tests/FluentWorkspace.Demo.Api.Tests` (xUnit v3): runs the demo API on Kestrel on a random loopback port and calls it through `WorkspaceApiClient`. Covers sessions and their isolation, validation, conflicts, CRUD, undo/restore, CORS and the unreachable-API error.

The projects use Microsoft Testing Platform (enabled for `dotnet test` by `global.json`; it does not pin the SDK) and also run in Visual Studio Test Explorer. `tests/Shared/InMemoryWorkspaceThemeStore.cs` is a shared fake `IWorkspaceThemeStore`. Component tests use bUnit's loose JS interop, so they do not cover real browser behaviour, CSS, motion or responsive layout; use docs/verification.md for those.

## Verification and limitations
Automated tests cover the library logic and component rendering (see Tests); browser checks remain manual. The design remains an interpretation, not a pixel-perfect clone. The library targets net11.0 and runs in Interactive Server and standalone WebAssembly (verified with the two demos; Interactive Auto and WebAssembly hosted in a Blazor Web App are not tested). The shell assumes one instance per interactive page; its command palette is a basic dialog, without production-grade focus trapping. Demo tasks, projects, events, team members and settings are sample data held in memory per interactive circuit (server demo) or per API session (WebAssembly demo); they reset on reload and nothing is persisted. Charts (bar, sparkline, donut, radar, timeline, calendar heatmap) are SVG/CSS without a chart library; the bar chart supports nonnegative values, highlight-on-hover needs an interactive render mode, and built-in chart words are English. WorkspaceCalendar (Month/Week/Day/Agenda, alarms) has no built-in recurrence, uses the server's time zone unless `TimeZone` is set, fires alarms only while it is rendered interactively (missed alarms do not fire), supports slot picking by pointer only, and uses English UI strings. Insights mixes live demo state with labelled sample trends and activity. Custom themes are stored in browser localStorage by default (replace `IWorkspaceThemeStore` for server storage) and load after the interactive circuit starts. The saved mode and built-in theme are restored on the first frame from a cookie (by the host's `IWorkspaceCookieReader` during prerendering, or from `document.cookie` in WebAssembly), so only custom themes (and first visits) briefly show the default theme before cross-fading. The library intentionally uses native NavLink for navigation styling. See docs/verification.md for smoke tests.

## AI-assisted development

Start with [AGENTS.md](AGENTS.md), [SKILLS.md](SKILLS.md) and the [design contract](docs/design-system.md). See [agent workflows](docs/agent-workflows.md) for Copilot, Claude Code and consumer repository setup.

The [agent engineering handbook](docs/agents/README.md) contains the instruction architecture, repository map, artifact responsibilities, skill descriptions, design rules, example prompts and maintenance guide. Synchronize skills with PowerShell 7:

```powershell
pwsh -NoProfile -File scripts/sync-agent-skills.ps1
pwsh -NoProfile -File scripts/sync-agent-skills.ps1 -Check
```
