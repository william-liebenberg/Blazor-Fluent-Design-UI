# Visual and interaction design contract

## Visual language
Pane-inspired vivid glass workspace: frosted translucent cards (blur + saturation, gradient rim light, inner highlight, soft depth shadow) floating over slowly drifting colour glows, with a violet→blue/cyan accent pair. Gradients are reserved for the system: ambient background, card rims, accent fills (bars, progress, active nav), metric values and the page title. Keep whitespace generous and typography clear; avoid heavy borders, nested glass panels, page-specific gradients and decorative badges. Use one primary action per section where practical. Surface style is a theme option (`WorkspaceTheme.Style`). **Glass** is the default described above. **Solid** (also used for Glass when users request reduced transparency) has opaque cards with a subtle border and no blur, sheen or specular edge; accents, glows and motion stay. **Flat** has opaque cards with hairline borders on a plain background, with no glows, gradients, shadows or edge light; accents become solid fills. **Neon** has opaque cards with glowing accent rims and halos, glowing metrics, titles and data visuals, and a faint accent grid. Keep text in ink colours: glow is decoration, never the source of contrast. Components must not depend on translucency, gradients or glow to be legible.

## Motion
Motion is fast and springy ("woosh"): cards and rows slide/scale in with a short stagger, bars grow from the baseline, progress fills sweep with a sheen, cards lift on hover and a pointer-following glow lights the glass. All motion is CSS (`@starting-style`, transitions, View Transitions) inside `prefers-reduced-motion: no-preference`; reduced motion shows final state immediately and stops the ambient drift. Theme and mode changes use a single page cross-fade (View Transition), never per-element colour transitions, because repainting every blurred surface each frame is slow. Entrances are gated by the shell's `fw-motion` class (added after the first interactive render, or immediately for static SSR) so the Blazor prerender → interactive DOM swap does not play animations twice. Bars/progress hold at zero only until `fw-motion` arrives, with a 4s CSS fallback reveal. Never make content depend on animation to become visible.

## Existing tokens (source: workspace.css)
| Token | Default / meaning |
|---|---|
| `--fw-accent` | primary accent; light #6d5dfc; dark #a59bff |
| `--fw-accent-2` | secondary gradient accent (graphics only, not text); light #1e88e5; dark #5cd6ff |
| `--fw-surface` | glass fill; light #ffffff8c; dark #141a30a6 |
| `--fw-surface-solid` | opaque card fill for the Solid, Flat and Neon styles (`.fw-solid`) and reduced transparency; themes set it to the surface composited over the background; fallback light #f8f9fd, dark #10162a |
| `--neon` / `--neon-2` | Neon style rim and halo colours on `.workspace.fw-neon`; default accent / secondary accent |
| `--fw-glow-1` … `--fw-glow-4` | ambient background glows; light #c2cfff / #dcc6ff / #ffcfe8 / #b5f0f3; dark #3346d6b3 / #7b3fe4a6 / #d23d9373 / #0fa3b18c |
| `--fw-ambient-motion` | `running` (default) or `paused` to stop the ambient drift |
| `--fw-radius` | 18px |
| `--fw-blur` | 24px |
| `--fw-sidebar-width` | 236px |
| `--fw-scrollbar-thumb` / `--fw-scrollbar-track` | scrollbar colours inside the workspace; default thumb = 60% accent + 40% muted, track transparent |
| `--fw-chart-1`…`--fw-chart-6` | chart series colours; default accent, secondary accent, then pink, amber, teal, blue (lighter in dark mode) |
| `--fw-background` | page base colour under the glows; light #eef0fa; dark #0a0f1f |
| `--fw-ink` / `--fw-muted` | primary / secondary text; light #1f2640 / #4a536d; dark #eef0ff / #b4bdd8 (feed the internal `--ink` / `--muted`) |
| `--border` / `--track` / `--hover` / `--sheen` / `--highlight` / `--shadow` | internal semantic tokens |
| `--fw-i`, `--fw-bar`, `--fw-row`, `--fw-mx`, `--fw-my` | internal motion/pointer variables set by components and JS; do not set |

The active `WorkspaceTheme` sets the public `--fw-*` colour, radius and blur tokens for the current mode (and Fluent brand tokens when its palette has a `Brand`) at zero specificity; host CSS on `.workspace` still overrides them. Without a theme the defaults above apply. Themes and their editor are documented in `docs/components.md`; custom palettes should keep the editor's contrast checks passing.

Light base #eef0fa, dark base #0a0f1f, each overlaid by the four glow tokens (the whole page cross-fades on theme change). Light glows must stay pastel (relative luminance ≥ ~0.6) so muted text keeps 4.5:1 over glass. Use Segoe UI Variable, Segoe UI, system-ui. Existing spacing: shell 20px padding, 24px gap; cards 22px padding, grid 16px gap; h1 26–42px, h2 17px, metrics 36px, muted text 13px. Prefer existing values; extend tokens centrally only when needed. Public overrides belong in host CSS loaded after library CSS, scoped to `.workspace`. Native Fluent accent is separate; themes derive it from their `Brand` colour, otherwise use supported Fluent design tokens (for example `--colorBrandBackground` set on `.workspace`, see `docs/components.md`). Do not assume workspace accent changes native controls' brand fill. Neutral control fills, subtle hovers, text, strokes, corners, popup surfaces and scrollbars do follow the workspace tokens (workspace.css maps Fluent neutral/subtle tokens onto `--ink`, `--muted`, `--fw-accent`, `--fw-background` and `--fw-radius`).

## Composition
Use WorkspaceShell once per app layout, PageHeader for page hierarchy, GlassCard for sections, MetricCard for KPIs, ProgressCard for bounded percentages, BarChartCard for nonnegative activity values, Sparkline for a trend inside a MetricCard, DonutChartCard for share of a whole (about 6 slices or fewer), RadarChartCard for comparing 1–3 profiles on one scale, TimelineCard for milestones and CalendarHeatmapCard for daily activity. Use WorkspaceCalendar for scheduled entries (meetings, all-day and multi-day events, alarms); the consumer owns entries and editing. Do not use a chart where a single number or a table is clearer. See actual component parameters in `docs/components.md`. Use `.metrics`, `.dashboard-grid`, `.wide` for existing dashboard layout. Keep new CSS scoped to `.workspace` or isolated component styles; avoid new global selectors and !important. Do not copy CSS into every consumer. Preserve existing static asset URLs.

## Responsive and accessible behavior
Desktop: full sidebar; at <=900px compact sidebar and single-column dashboard; at <=600px bottom navigation and single-column metrics. Check 375, 768, 1440px; avoid horizontal page overflow, clipped labels and overlapping fixed navigation. Support long labels, zoom, empty data and large datasets. Use semantic landmarks, heading order, visible focus, accessible names, keyboard operation and non-color status cues. Aim for WCAG 2.2 AA contrast (4.5:1 normal text, 3:1 large text and relevant UI boundaries). Verify both themes and reduced motion. Dialogs need focus entry, trapping, Escape and restoration; existing palette is not yet fully compliant. Charts need textual values or equivalent accessible summaries. Do not claim compliance without testing.

## Application states
Use Fluent inputs/buttons/dialogs and validation; disable duplicate submissions, show actionable errors, preserve user input on failure, distinguish loading from empty results. Never fabricate metrics. Keep demo placeholders explicitly labeled. For tables prefer FluentDataGrid; confirm supported API against resolved package. Keep authorization on the server; hiding UI is not authorization.
