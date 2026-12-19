---
name: build-workspace-page
description: Create or extend dashboard, CRUD, settings and detail pages using existing workspace components.
---

# Build Workspace Page

Follow AGENTS.md and docs/design-system.md.

1. Inspect Home.razor, Gallery.razor, docs/components.md and relevant component sources. Identify route, user goal, data contract and primary action.
2. Use PageHeader and GlassCard; use MetricCard, ProgressCard and BarChartCard only for appropriate data. Use existing grid classes. Prefer FluentDataGrid and Fluent form controls for CRUD.
3. Bind typed data and callbacks; implement loading, empty, error, validation and success states where relevant. Keep application state in host. Avoid hardcoded colors and inline layout duplication.
4. Register navigation if appropriate; verify keyboard, both themes, long content and mobile widths. Report unfinished integrations.
