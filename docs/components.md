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
| StatusMessage | Value (PageStatus?), Actions, OnDismiss (Dismiss button shown only when set), DismissText, DismissLabel, Class |
| ChecklistCard | Title, Items (IReadOnlyList<ChecklistItem>), MaxItems, OnToggle (EventCallback<ChecklistItemToggle>), OnAdd (EventCallback<ChecklistAddEventArgs>), Error, Loading, LoadingText, EmptyText, ViewAllHref, ViewAllText (`{0}` = item count), AddButtonText, AddLabel, AddPlaceholder, AddText, AddingText, Class |
| Sparkline | Values (IReadOnlyList<double>), Label (required; used in the accessible summary), Height (px, 12–240, default 36), ShowArea (default true), ValueFormat, Class |
| DonutChartCard | Title, Description, Segments (IReadOnlyList<ChartSegment>), TotalLabel, ValueFormat, EmptyText |
| RadarChartCard | Title, Description, Axes (IReadOnlyList<string>), Series (IReadOnlyList<ChartSeries>), Max (default: largest value), ValueFormat, EmptyText |
| TimelineCard | Title, Description, Items (IReadOnlyList<TimelineItem>), EmptyText |
| CalendarHeatmapCard | Title, Description, Days (IReadOnlyList<HeatmapDay>), EndDate (default: latest day), Weeks (1–53, default 26), FirstDayOfWeek (default: current culture), Unit (default "contributions"), ValueFormat, EmptyText |
| WorkspaceCalendar | Entries (IReadOnlyList<CalendarEntry>), View / ViewChanged (default Week), Date / DateChanged (DateOnly?; default today), AvailableViews, FirstDayOfWeek (default: current culture), FirstHour (7), LastHour (21), HourHeight (px, 28–120, default 48), SlotMinutes (5–240, default 30), MaxEventsPerDay (1–10, default 3), AgendaDays (1–90, default 14), TimeZone (default: server local), Title, ShowDetails (default true), DetailsActions (RenderFragment<CalendarEntry>), ToolbarContent, ShowAlarms (default true), SnoozeMinutes (default 5; 0 hides snooze), OnAlarm, OnEntrySelected, OnSlotSelected, Loading, LoadingText, EmptyText, Class |
| ThemePicker | Label (visible label; otherwise labelled "Theme" for assistive technology), Width, Class, OnThemeChanged (EventCallback<WorkspaceTheme>) |
| ThemeEditor | Class, OnThemeSaved (EventCallback<WorkspaceTheme>), OnThemeDeleted (EventCallback<string> theme id) |

WorkspaceShell uses normal document scrolling. Fluent UI Blazor v5 locks `body` to the viewport (`height: 100dvh; overflow: hidden`) for its own layout components, so `workspace.css` restores scrolling with `body:has(.workspace)`; Fluent's dialog scroll lock (`body:has(.prevent-scroll)`) still applies. Do not wrap the shell in another fixed-height scroll container.

## Themes
A theme (`WorkspaceTheme`) is a named set of workspace tokens with a light palette, a dark palette or both (`Modes`: `Light`, `Dark`, `Both`). Each `WorkspaceThemePalette` holds `#rrggbb` colours for background, card surface (plus opacity), text, muted text, accent, secondary accent, four ambient glows (plus opacity) and an optional Fluent `Brand` colour; the theme also sets corner radius (0–32px), glass blur (0–48px) and a surface `Style` (`WorkspaceThemeStyle`, default `Glass`). Every style works in light and dark mode, and the editor's **Surface style** radio group selects it:

| Style | Shell classes on `.workspace` | Look |
|---|---|---|
| `Glass` | none | Translucent cards with backdrop blur, sheen, specular edges and pointer reveal over drifting ambient glows. |
| `Solid` | `fw-solid` | Opaque cards (`--fw-surface-solid`) with a subtle border. No blur, sheen or specular edge. Ambient glows (set glow strength to 0 for a plain page), pointer edge glow, hover reveal and motion remain. |
| `Flat` | `fw-solid fw-flat` | Opaque cards with hairline borders on a plain `--fw-background`. No ambient glows, gradients (bars, progress, metrics and title use solid ink or accent), shadows, edge light, pointer reveal or hover lift. Entrance motion remains. |
| `Neon` | `fw-solid fw-neon` | Opaque cards outlined in a glowing accent→secondary-accent rim with an accent halo. Metrics and the page title glow (the text stays the ink colour, so contrast is unchanged). Bars, progress, sparklines, donut, radar, heatmap, timeline, calendar entries and the active nav item glow, and a faint accent grid replaces the second glow layer. Halos are stronger in dark mode. |

Non-glass styles use `--fw-surface-solid`: the surface composited over the background at its opacity, which is exactly what the contrast checks measure. They are also cheaper to render (no backdrop blur). Flat and neon effects are inside `@media (forced-colors: none)`, so forced-colours mode renders every style the same way. `Glass` remains as a compatibility shortcut: it is `true` only for the Glass style, setting it to `false` turns Glass into Solid, and it is still serialised so older readers see non-glass styles as glass off. Themes saved before `Style` existed load as Glass, or as Solid if they had `"glass": false`. Independently of the theme, users whose OS asks to reduce transparency (`prefers-reduced-transparency: reduce`, where the browser supports it) get solid surfaces in the Glass style.

- **Built-in themes** (`WorkspaceThemes`, listed in `All` grouped by style). They are read-only; duplicate one to customise it.

  | Style | Presets |
  |---|---|
  | Glass | Aurora (default, matches the stylesheet defaults), Ocean, Ember, Daylight (light only), Midnight (dark only) |
  | Solid | Nordic (slate and frost blue), Sandstone (warm sand and terracotta, rounder corners) |
  | Flat | Paper (neutral grey, blue accent), Graphite (monochrome zinc, emerald accent, near-square corners), Linen (light only; warm off-white, berry accent) |
  | Neon | Synthwave (magenta and cyan), Circuit (dark only; electric cyan and amber, sharp corners), Volt (acid lime and violet) |

  Presets not marked otherwise support light and dark.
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
- **Native Fluent controls:** when a palette sets `Brand`, the shell derives Fluent brand tokens (`--colorBrandBackground`, hover/pressed, `--colorBrandForeground1`, links, compound brand and strokes) for that mode, scoped to `.workspace`. Without `Brand`, Fluent's defaults remain. Independently of `Brand`, workspace.css maps Fluent's neutral and subtle tokens (`--colorNeutralBackground1*`, `--colorNeutralBackground2`, `--colorSubtleBackground*`, `--colorNeutralForeground1–4`, `--colorNeutralStroke1/2`, `--colorNeutralStrokeAccessible*`, disabled tokens, `--borderRadiusMedium`) onto the workspace ink, muted, accent, background and radius. Default, outline and subtle buttons, selects/dropdowns, inputs and checkboxes therefore use tinted translucent fills and accent hovers in both modes. Listboxes, menus, tooltips and dialogs get a near-opaque blurred surface.
- **Scrollbars:** `.workspace` sets `color-scheme` and an inherited `scrollbar-color` (accent-tinted thumb, clear track), so the calendar, heatmap, sidebar and any other scroller inside the workspace, including Fluent shadow DOM, follow the theme. Inner scrollers are thin. Browsers without `scrollbar-color` get an equivalent `::-webkit-scrollbar` style. The shell also emits `:where(html:has(.workspace.<scope>)){color-scheme;scrollbar-color}` from the active palette for the page scrollbar. Because that rule is computed from the theme, host `--fw-accent` overrides do not reach the page scrollbar; override it with `html { scrollbar-color: … }`.
- **First paint:** the shell mirrors the display preference into a cookie named StorageKey (`<prefersDark>.<dark>.<themeId>`, for example `1.1.ember`; not sensitive, `path=/`, one year, `SameSite=Lax`, `Secure` on HTTPS). Before its first render it asks the registered `IWorkspaceCookieReader` for that cookie. `AddFluentWorkspace()` registers a reader that reads `document.cookie` synchronously under WebAssembly and returns null elsewhere. Server hosts that prerender register their own reader for the request cookies (see the README; registrations before or after `AddFluentWorkspace()` win). A value read during prerendering is handed to the interactive render through `PersistentComponentState`, which takes precedence over the reader. Either way the first frame already uses the saved mode and built-in or configured theme. Malformed values are ignored. The cookie is also written the first time the shell loads for users who only had localStorage. Cookies are shared by every port on a host, so give each app a unique StorageKey.
- **Limitation:** custom (user-created) themes live in the theme store, so until it loads the first frame shows the default theme in the remembered mode, then cross-fades once. The same applies on a first visit without the cookie, and on prerendering hosts that do not register an `IWorkspaceCookieReader`. A WebAssembly app can paint its loading screen in the saved mode with a small inline script that reads the same cookie (see `src/FluentWorkspace.Demo.Wasm/wwwroot/boot.js`).

## Status messages and checklists
`StatusMessage` reports the outcome of a page action. Keep a `PageStatus?` field, set it with `PageStatus.Success`, `Error`, `Warning` or `Info` (title plus optional detail), and clear it in `OnDismiss`. It always renders a `role="status"` polite live region, so messages are announced when they appear; put follow-up buttons such as Undo or Retry in `Actions`.

```razor
<StatusMessage Value="status" OnDismiss="@(() => status = null)">
    <Actions><FluentButton OnClick="Undo">Undo</FluentButton></Actions>
</StatusMessage>
```

`ChecklistCard` is a card of tickable items such as tasks. It never changes `Items`: map your own models to `ChecklistItem(Id, Text, Done, Meta)` (sorted as you want them shown; `Meta` is optional badge text such as a due date) and update your data in the callbacks.
- **Toggle:** `OnToggle` receives the item and its new state. Without a delegate the checkboxes are disabled (read-only list).
- **Add:** with an `OnAdd` delegate the header shows an add button that opens an input; Enter or the Add button submits trimmed, non-blank text, Escape closes it. While your handler runs the input is read-only (it keeps focus) and the Add button is disabled and reads `AddingText`, so the item cannot be submitted twice. Set `e.Cancel = true` when saving fails to keep the row open with the typed text, and show the reason with `Error` (rendered as `role="alert"`).
- **Long lists:** `MaxItems` limits the rows and `ViewAllHref`/`ViewAllText` link to the full list. `Loading` shows `LoadingText` instead of `EmptyText` while there are no items yet.
- **Accessibility:** each checkbox is labelled with the item text, completed items are struck through and dimmed (not colour alone), the add button exposes `aria-expanded`, and focus moves to the input when the row opens and back to the add button when it closes.

The demos' Overview task widget is a thin adapter over ChecklistCard: the server demo updates in-memory state, the WebAssembly demo calls the API and reports failures through `Error`.

## Charts
All charts are SVG/CSS inside the library (no chart library, no JavaScript). Pick the chart by question:

| Use | Component | Data |
|---|---|---|
| Trend beside a KPI | Sparkline (inside MetricCard's ChildContent) | Ordered values; `NaN` starts a gap; negatives allowed |
| Totals per category | BarChartCard | Nonnegative `ChartPoint`s |
| Share of a whole | DonutChartCard | `ChartSegment`s; non-positive/non-finite slices count as 0 and are only listed in the legend; keep to about 6 slices |
| Profiles across 3+ dimensions | RadarChartCard | Axes plus 1–3 `ChartSeries` on one scale; values clamp to 0..Max; missing or non-finite values plot at the centre and read as "—" |
| Dated milestones and status | TimelineCard | `TimelineItem(Title, When, Description, State)`; `When` is display text, so order items yourself |
| Daily activity over months | CalendarHeatmapCard | `HeatmapDay`s; same-day values are summed; days outside the range and non-positive values are ignored |

- **Colours:** series use `--chart-1`…`--chart-6` (accent, secondary accent, then pink, amber, teal, blue tuned per mode), overridable with `--fw-chart-1`…`--fw-chart-6`. The heatmap uses accent intensity in five levels (0–4, quartiles of the busiest day).
- **Non-colour cues:** legends list every value and percentage; the second radar series is dashed; timeline states show text and a marker glyph; heatmap cells have per-day labels and the busiest day is named in the summary.
- **Assistive technology:** Sparkline and the donut are `role="img"` with a text summary; the radar exposes a hidden data table; the timeline is an ordered list (`aria-current="step"` on the current item); the heatmap is a table with weekday row headers, month column headers, a caption and a text summary.
- **Interaction:** hovering a donut segment, radar series or legend entry highlights it (needs an interactive render mode; static SSR shows the same data without highlighting). Charts are not keyboard-focusable because all values are already available as text.
- **Responsive:** charts use container queries, so the donut and radar stack their legends in narrow cards; the heatmap scrolls horizontally inside its card when there are more weeks than fit.
- **Formatting:** values use `ValueFormat` with the current culture, so set the request culture as needed. Built-in words (timeline state names, "active days", "busiest", "Less/More", "Scale") are English.

## Calendar
`WorkspaceCalendar` shows consumer-owned entries in Month, Week, Day and Agenda views, with a details panel and alarms. It never changes entries; wire `OnSlotSelected`, `OnEntrySelected` and `DetailsActions` to your own create, edit and delete flows.

- **Entries** (`CalendarEntry(Id, Title, Start, End)` with `AllDay`, `Location`, `Description`, `Color` 1–6 → `--fw-chart-N`, `Alarms`):
  - Timed entries span `Start` up to (not including) `End`, from minutes to weeks. An `End` at or before `Start` is a zero-length reminder.
  - All-day entries (`CalendarEntry.ForDays(id, title, first, last)`) cover whole dates, inclusive.
  - Times are wall-clock times in the calendar's time zone; `DateTime.Kind` is ignored. `Id` must be unique and stable; selection and alarms follow it across parameter updates.
  - Recurrence is not built in: expand repeating entries for the visible range yourself.
- **Layout:**
  - All-day entries and entries of 24 hours or more are bars: in Week/Day view they sit in the all-day lane, in Month view they span the week row. Bars that continue past the visible range show `‹`/`›` and squared ends.
  - Shorter timed entries are positioned blocks in Week/Day view. Overlapping entries split the column, and entries crossing midnight appear on each day.
  - The hour range is `FirstHour`–`LastHour` and widens automatically to fit visible entries. Blocks shorter than 20 minutes still get a readable minimum height. A line marks the current time.
  - Month view shows `MaxEventsPerDay` lanes and a "+N more" button that opens Day view. Day numbers and Week column headers also open Day view (when available).
  - Agenda lists `AgendaDays` days from the anchor date. Multi-day entries appear on each day with "day k of n".
- **Navigation:** previous/next/Today and the view buttons are internal state; use `@bind-View`/`@bind-Date` to persist or drive them. A changed `View` or `Date` parameter replaces the internal state.
- **Slots:** with `OnSlotSelected`, clicking an empty time raises a `CalendarSlot` snapped to `SlotMinutes` (Week/Day). Clicking an all-day or month cell raises an all-day slot for that date. Slot picking is pointer-only, so always provide a keyboard path such as a New button.
- **Alarms** (`CalendarAlarm(At, Label)`, or `CalendarAlarm.Before(start, lead, label)`):
  - Each alarm fires once when the calendar clock passes `At`, raising `OnAlarm` with a `CalendarAlarmNotification`.
  - With `ShowAlarms`, a banner (`aria-live="assertive"`, up to 5) offers Snooze (`SnoozeMinutes`) and Dismiss.
  - Alarms only run while the calendar is rendered interactively. Alarms that came due before it rendered, or while the user was on another page, do not fire. Use a server-side scheduler or push notifications for guaranteed delivery.
  - The clock is the registered `TimeProvider` (default `TimeProvider.System`), so tests can control time.
- **Time zone:** with Interactive Server rendering, "now" and "today" default to the server's local time zone. Pass `TimeZone` (for example the user's zone) when that differs.
- **Accessibility:**
  - The calendar is a labelled region and the period title is a polite live region.
  - Every entry is a button whose accessible text includes the full date, time, duration, location and alarm count.
  - Day buttons announce "today" and the event count; the alarm glyph has a text alternative. Selecting an entry moves focus to the details heading.
  - Status does not rely on colour: past entries are faded *and* described by time, current entries have an outline, and continuation uses arrows.
- **States:** `Loading` sets `aria-busy` and shows `LoadingText`; `EmptyText` appears when nothing is in range.
- **Motion:** entries fade in and alarms ring once; both are disabled by `prefers-reduced-motion`. Forced-colours mode uses system colours and borders.
- **Strings:** UI text (view names, "Today", "All day", alarm messages) is English. Dates and times use the current culture.

```razor
<WorkspaceCalendar Entries="@entries" @bind-View="view" @bind-Date="date"
                   OnSlotSelected="StartNewEvent" OnAlarm="Notify">
    <DetailsActions Context="entry">
        <FluentButton OnClick="() => Edit(entry.Id)">Edit</FluentButton>
    </DetailsActions>
</WorkspaceCalendar>

@code {
    IReadOnlyList<CalendarEntry> entries = [
        new("review", "Design review", today.AddHours(13), today.AddHours(14)) { Location = "Room 4", Color = 2,
            Alarms = [CalendarAlarm.Before(today.AddHours(13), TimeSpan.FromMinutes(15))] },
        CalendarEntry.ForDays("leave", "Annual leave", DateOnly.FromDateTime(today).AddDays(7), DateOnly.FromDateTime(today).AddDays(11)),
    ];
}
```

## Custom theme with CSS
Load host CSS after the library stylesheet. Public override tokens inherit into the shell and take precedence over the active theme (defaults in `docs/design-system.md`). Example:
```css
.workspace {
  --fw-accent: #0078d4;
  --fw-accent-2: #00b7c3;
  --fw-radius: 12px;
  --fw-blur: 18px;
  --fw-sidebar-width: 250px;
  --fw-scrollbar-thumb: #0078d4aa; /* default: accent/muted mix */
  --fw-scrollbar-track: transparent;
  --fw-glow-1: #bcd7ff;
  --fw-ambient-motion: paused; /* stop background drift, e.g. on low-power devices */
}
.workspace.dark { --fw-surface: #202b3cdd; --fw-glow-1: #1f5fbf99; }
.workspace.fw-solid { --fw-surface-solid: #ffffff; } /* card colour for the Solid, Flat and Neon styles */
.workspace.fw-neon { --neon: #ff4fd8; --neon-2: #22e5ff; } /* neon rim and halo colours (default: accent and secondary accent) */
```
These tokens style the workspace surfaces and the neutral parts of native controls (fills, hovers, strokes, corners), not the native Fluent brand accent. Themes set Fluent brand tokens from `Brand` (see Themes); to override them in CSS, set Fluent UI design tokens on `.workspace`, for example:
```css
.workspace { --colorBrandBackground: #6d5dfc; --colorBrandBackgroundHover: #5d4dea; --colorBrandBackgroundPressed: #4e3fd6; --colorBrandForeground1: #5a4ae3; --colorCompoundBrandBackground: #6d5dfc; --colorCompoundBrandStroke: #6d5dfc; }
```
Light/dark mode is managed by the shell: the workspace preference is stored in localStorage under StorageKey (use a unique key for each application on the same origin) and mirrored into a cookie of the same name for the first render (see Themes). Native Fluent controls are switched through Fluent UI's `IThemeService` (registered by `AddFluentWorkspace()`), which also caches its own theme setting in localStorage.

Mode toggles and theme switches cross-fade the whole page with one View Transition (0.4s). The shell captures the old frame, applies the change in a single render and then lets the transition run, so colours do not animate element by element under the blurred glass. Edits to a theme being previewed apply instantly. Without View Transitions support, with reduced motion or in a hidden tab, the switch is instant. A stalled circuit releases the frozen frame after 1s.

## Motion and effects
- The shell adds `fw-motion` to `.workspace` after its first interactive render (immediately for static SSR). Entrance animations (`@starting-style`) only run while it is present, so prerendered content does not animate twice.
- Children of `.metrics` and `.dashboard-grid` are staggered automatically (first 5). Hosts can stagger their own grids by setting `--fw-i: <index>` on children.
- BarChartCard grows bars from the baseline, highlights the highest value and reveals each value on pointer hover (every value is always present in the DOM for assistive technology). ProgressCard fills with a staggered sweep and sheen using the Fluent progress bar's public `indicator` part.
- WorkspaceCalendar entries fade in when the period changes, and fired alarms ring once.
- Charts animate in once: sparklines wipe in and ping the latest point, donut segments sweep around, radar series scale from the centre, timeline entries slide in (the current one pulses), and heatmap cells ripple diagonally. Without `fw-motion` the visuals are revealed after a short fallback, so they are never left hidden.
- `workspace.js` sets `--fw-mx`/`--fw-my` on the hovered `.glass` element for the pointer glow (fine pointers only, skipped for the Flat style; listener removed on dispose).
- `prefers-reduced-motion: reduce` disables all of the above; `forced-colors` drops decorative layers and gradient text.
- Uses `@starting-style`, View Transitions, `color-mix()` and `backdrop-filter`; older browsers fall back to static glass without entrance motion and switch themes instantly. Many blurred cards over animated glows cost GPU time, so the theme colours and glows are deliberately not transitioned per element. Pause ambient motion if needed.

## Example
```razor
<PageHeader Title="Operations" Description="Service health" />
<MetricCard Title="Requests" Value="1200" Description="Last hour" />
<ProgressCard Items="@(new ProgressItem[] { new("Migration", 75) })" />
```
The demo owns its task list and state. The library only receives display data and content slots. Use the demo gallery to explore components.
