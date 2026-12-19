# Visual and interaction design contract

## Visual language
Pane-inspired calm workspace: translucent cards on soft blue/lavender gradients, restrained accents, generous whitespace, clear typography. Avoid heavy borders, excessive shadows, nested glass panels, gratuitous gradients and decorative badges. Use one primary action per section where practical.

## Existing tokens (source: workspace.css)
| Token | Default / meaning |
|---|---|
| `--fw-accent` | light #7771c7; dark #a8a1f1 |
| `--fw-surface` | light #ffffffa6; dark #242b40bd |
| `--fw-radius` | 18px |
| `--fw-blur` | 24px |
| `--fw-sidebar-width` | 236px |
| `--ink` / `--muted` | theme-specific foregrounds; internal tokens |
| `--border` / `--track` / `--hover` | internal semantic tokens |

Light background #edf0f5 with #dce5f7 / #e1dafa gradients; dark #171c2b with #293b5a / #3d3056. Use Segoe UI Variable, Segoe UI, system-ui. Existing spacing: shell 20px padding, 24px gap; cards 22px padding, grid 16px gap; h1 26–42px, h2 17px, metrics 36px, muted text 13px. Prefer existing values; extend tokens centrally only when needed. Public overrides belong in host CSS loaded after library CSS, scoped to `.workspace`. Native Fluent accent is separate; use supported Fluent design tokens. Do not assume workspace accent changes native controls.

## Composition
Use WorkspaceShell once per app layout, PageHeader for page hierarchy, GlassCard for sections, MetricCard for KPIs, ProgressCard for bounded percentages, BarChartCard for nonnegative activity values. See actual component parameters in `docs/components.md`. Use `.metrics`, `.dashboard-grid`, `.wide` for existing dashboard layout. Keep new CSS scoped to `.workspace` or isolated component styles; avoid new global selectors and !important. Do not copy CSS into every consumer. Preserve existing static asset URLs.

## Responsive and accessible behavior
Desktop: full sidebar; at <=900px compact sidebar and single-column dashboard; at <=600px bottom navigation and single-column metrics. Check 375, 768, 1440px; avoid horizontal page overflow, clipped labels and overlapping fixed navigation. Support long labels, zoom, empty data and large datasets. Use semantic landmarks, heading order, visible focus, accessible names, keyboard operation and non-color status cues. Aim for WCAG 2.2 AA contrast (4.5:1 normal text, 3:1 large text and relevant UI boundaries). Verify both themes and reduced motion. Dialogs need focus entry, trapping, Escape and restoration; existing palette is not yet fully compliant. Charts need textual values or equivalent accessible summaries. Do not claim compliance without testing.

## Application states
Use Fluent inputs/buttons/dialogs and validation; disable duplicate submissions, show actionable errors, preserve user input on failure, distinguish loading from empty results. Never fabricate metrics. Keep demo placeholders explicitly labeled. For tables prefer FluentDataGrid; confirm supported API against resolved package. Keep authorization on the server; hiding UI is not authorization.
