# Component reference
All components are in `FluentWorkspace.UI.Components`. Render inside WorkspaceShell for theme tokens.

| Component | Parameters / slots |
|---|---|
| WorkspaceShell | Brand, UserName, StorageKey, Links, ChildContent, PinnedContent |
| GlassCard | Title, Class, HeaderActions, ChildContent |
| MetricCard | Title, Value, Description, ChildContent |
| PageHeader | Title, Eyebrow, Description, Actions |
| ProgressCard | Title, Items (IReadOnlyList<ProgressItem>) |
| BarChartCard | Title, Description, Points (IReadOnlyList<ChartPoint>) |

WorkspaceShell uses normal document scrolling. Fluent UI Blazor v5 locks `body` to the viewport (`height: 100dvh; overflow: hidden`) for its own layout components, so `workspace.css` restores scrolling with `body:has(.workspace)`; Fluent's dialog scroll lock (`body:has(.prevent-scroll)`) still applies. Do not wrap the shell in another fixed-height scroll container.

## Custom theme
Load host CSS after the library stylesheet. Public override tokens inherit into the shell (defaults in `docs/design-system.md`). Example:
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
These tokens style the workspace surfaces, not the native Fluent control accent. Use Fluent UI design tokens separately for native controls; setting them on `.workspace` scopes them to the shell, for example:
```css
.workspace { --colorBrandBackground: #6d5dfc; --colorBrandBackgroundHover: #5d4dea; --colorBrandBackgroundPressed: #4e3fd6; --colorBrandForeground1: #5a4ae3; --colorCompoundBrandBackground: #6d5dfc; --colorCompoundBrandStroke: #6d5dfc; }
```
The demo's `wwwroot/app.css` shows a full light/dark brand token set.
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
