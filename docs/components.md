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

## Custom theme
Load host CSS after the library stylesheet. Public override tokens inherit into the shell. Example:
```css
.workspace {
  --fw-accent: #0078d4;
  --fw-radius: 12px;
  --fw-blur: 18px;
  --fw-sidebar-width: 250px;
}
.workspace.dark { --fw-surface: #202b3cdd; }
```
These tokens style the workspace surfaces, not the native Fluent control accent. Use Fluent UI design tokens separately for native controls. Light/dark mode is managed by the shell with FluentDesignTheme and localStorage; use a unique StorageKey for each application on the same origin.

## Example
```razor
<PageHeader Title="Operations" Description="Service health" />
<MetricCard Title="Requests" Value="1200" Description="Last hour" />
<ProgressCard Items="@(new ProgressItem[] { new("Migration", 75) })" />
```
The demo owns its task list and state. The library only receives display data and content slots. Use the demo gallery to explore components.
