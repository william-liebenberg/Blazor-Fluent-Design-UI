# Component reference
All components are in `FluentWorkspace.UI.Components`; theming types (`WorkspaceTheme`, `WorkspaceThemeService`, …) are in `FluentWorkspace.UI`. Render inside WorkspaceShell for theme tokens.

| Component | Parameters / slots |
|---|---|
| WorkspaceShell | Brand, UserName, StorageKey, Links, ChildContent, PinnedContent, TopbarContent (extra top bar controls, rendered before the light/dark toggle) |
| GlassCard | Title, Class, HeaderActions, ChildContent |
| MetricCard | Title, Value, Description, ChildContent |
| PageHeader | Title, Eyebrow, Description, Actions |
| ProgressCard | Title, Items (IReadOnlyList<ProgressItem>) |
| BarChartCard | Title, Description, Points (IReadOnlyList<ChartPoint>) |
| ThemePicker | Label (visible label; otherwise labelled "Theme" for assistive technology), Width, Class, OnThemeChanged (EventCallback<WorkspaceTheme>) |
| ThemeEditor | Class, OnThemeSaved (EventCallback<WorkspaceTheme>), OnThemeDeleted (EventCallback<string> theme id) |

WorkspaceShell uses normal document scrolling. Fluent UI Blazor v5 locks `body` to the viewport (`height: 100dvh; overflow: hidden`) for its own layout components, so `workspace.css` restores scrolling with `body:has(.workspace)`; Fluent's dialog scroll lock (`body:has(.prevent-scroll)`) still applies. Do not wrap the shell in another fixed-height scroll container.

## Themes
A theme (`WorkspaceTheme`) is a named set of workspace tokens with a light palette, a dark palette or both (`Modes`: `Light`, `Dark`, `Both`). Each `WorkspaceThemePalette` holds `#rrggbb` colours for background, card surface (plus opacity), text, muted text, accent, secondary accent, four ambient glows (plus opacity) and an optional Fluent `Brand` colour; the theme also sets corner radius (0–32px) and glass blur (0–48px).

- **Built-in themes** (`WorkspaceThemes`): Aurora (default, matches the stylesheet defaults), Ocean, Ember (light and dark), Daylight (light only) and Midnight (dark only). They are read-only; duplicate one to customise it.
- **Switching:** the shell renders the active theme's tokens for the current mode. Themes that support both modes keep the user's light/dark toggle; single-mode themes force their mode and hide the toggle without overwriting the saved preference.
- **ThemePicker** applies and saves a theme. Place it in the shell with `<TopbarContent><ThemePicker /></TopbarContent>` or anywhere inside the shell.
- **ThemeEditor** lists themes (apply, duplicate, edit and delete custom themes with confirmation) and edits drafts with Fluent colour pickers, opacity/radius/blur sliders, a mini preview, an optional live preview on the whole workspace, and estimated WCAG contrast checks (text and muted text 4.5:1, accent 3:1, white on brand 4.5:1, measured on the card colour without glows). Drafts are only saved with Create/Save; cancelling, saving or leaving the page removes the live preview.
- **WorkspaceThemeService** (scoped) is the API behind both components: `Themes`, `CustomThemes`, `ActiveTheme`, `EffectiveTheme`, `IsLoaded`, `LoadError`, `LoadAsync`, `SetActiveThemeAsync`, `CreateDraft`, `SaveThemeAsync`, `DuplicateThemeAsync`, `DeleteThemeAsync`, `SetPreview` and the `Changed` event. Saves validate with `WorkspaceThemeValidator` (throws `WorkspaceThemeValidationException`) and keep state unchanged if storage fails; deleting the active theme reverts to the default. `WorkspaceThemeColor` exposes the hex and contrast helpers.
- **Configuration and storage:**
```csharp
builder.Services.AddFluentWorkspace(themes =>
{
    themes.StorageKey = "my-app-themes";        // unique per application on the same origin
    themes.Themes.Add(myBrandTheme);              // read-only themes offered to everyone
    themes.DefaultThemeId = myBrandTheme.Id;
    themes.MaxCustomThemes = 20;
});
```
  Custom themes and the selected theme are saved as JSON in browser localStorage by `BrowserWorkspaceThemeStore` (theme colours only; no personal data). To store them per user on the server, register your own scoped `IWorkspaceThemeStore` before `AddFluentWorkspace` (it is registered with `TryAdd`); enforce authorization in your store. Configured themes are validated at startup (invalid values or duplicate ids throw).
- **Rendering and security:** the shell emits a `<style>` block scoped to its instance with `:where(...)` (zero specificity), so host CSS overrides below still win. Only validated hex colours and clamped integers are written, so theme data cannot inject CSS.
- **Native Fluent controls:** when a palette sets `Brand`, the shell derives Fluent brand tokens (`--colorBrandBackground`, hover/pressed, `--colorBrandForeground1`, links, compound brand and strokes) for that mode, scoped to `.workspace`. Without `Brand`, Fluent's defaults remain.
- **Limitation:** saved themes load after the interactive circuit starts, so prerendered HTML uses the default theme and switches once loaded (the same brief flash as the existing light/dark preference).

## Custom theme with CSS
Load host CSS after the library stylesheet. Public override tokens inherit into the shell and take precedence over the active theme (defaults in `docs/design-system.md`). Example:
```css
.workspace {
  --fw-accent: #0078d4;
  --fw-accent-2: #00b7c3;
  --fw-radius: 12px;
  --fw-blur: 18px;
  --fw-sidebar-width: 250px;
  --fw-glow-1: #bcd7ff;
  --fw-ambient-motion: paused; /* stop background drift, e.g. on low-power devices */
}
.workspace.dark { --fw-surface: #202b3cdd; --fw-glow-1: #1f5fbf99; }
```
These tokens style the workspace surfaces, not the native Fluent control accent. Themes set Fluent brand tokens from `Brand` (see Themes); to override them in CSS, set Fluent UI design tokens on `.workspace`, for example:
```css
.workspace { --colorBrandBackground: #6d5dfc; --colorBrandBackgroundHover: #5d4dea; --colorBrandBackgroundPressed: #4e3fd6; --colorBrandForeground1: #5a4ae3; --colorCompoundBrandBackground: #6d5dfc; --colorCompoundBrandStroke: #6d5dfc; }
```
Light/dark mode is managed by the shell: the workspace preference is stored in localStorage under StorageKey (use a unique key for each application on the same origin) and native Fluent controls are switched through Fluent UI's `IThemeService` (registered by `AddFluentWorkspace()`), which also caches its own theme setting in localStorage.

## Motion and effects
- The shell adds `fw-motion` to `.workspace` after its first interactive render (immediately for static SSR). Entrance animations (`@starting-style`) only run while it is present, so prerendered content does not animate twice.
- Children of `.metrics` and `.dashboard-grid` are staggered automatically (first 5). Hosts can stagger their own grids by setting `--fw-i: <index>` on children.
- BarChartCard grows bars from the baseline, highlights the highest value and reveals each value on pointer hover (every value is always present in the DOM for assistive technology). ProgressCard fills with a staggered sweep and sheen using the Fluent progress bar's public `indicator` part.
- `workspace.js` sets `--fw-mx`/`--fw-my` on the hovered `.glass` element for the pointer glow (fine pointers only; listener removed on dispose).
- `prefers-reduced-motion: reduce` disables all of the above; `forced-colors` drops decorative layers and gradient text.
- Uses `@starting-style`, `@property`, `color-mix()` and `backdrop-filter`; older browsers fall back to static glass without entrance motion. Many blurred cards over animated glows cost GPU time; pause ambient motion if needed.

## Example
```razor
<PageHeader Title="Operations" Description="Service health" />
<MetricCard Title="Requests" Value="1200" Description="Last hour" />
<ProgressCard Items="@(new ProgressItem[] { new("Migration", 75) })" />
```
The demo owns its task list and state. The library only receives display data and content slots. Use the demo gallery to explore components.
