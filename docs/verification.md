# Verification checklist
- Restore, build and pack with .NET 11; pin resolved Fluent UI dependency.
- Run `dotnet test --solution FluentWorkspace.slnx`; all unit (xUnit) and component (bUnit) tests must pass. These do not replace the browser checks below.
- Run demo and navigate every route, including /components.
- Add and complete tasks; verify overview metrics.
- On Tasks, Projects, Calendar and Team, submit empty and invalid forms, then create items; verify validation, success and empty-filter states. Save Settings and verify the shell brand and user name update.
- Toggle dark mode and reload; verify persistence.
- Switch themes from the top bar picker: single-mode themes (Daylight, Midnight) force their mode and hide the toggle; native Fluent buttons follow the theme brand. On /themes, duplicate, edit (with live preview), validate a blank or duplicate name, save, apply, reload, then delete the active custom theme and verify it reverts to the default.
- Check each surface style in light and dark: Aurora (Glass), Nordic or Sandstone (Solid), Paper, Graphite or Linen (Flat: plain background, no glows or gradients) and Synthwave, Circuit or Volt (Neon: glowing rims, metrics and charts over a faint grid). Text must stay legible; in forced-colours mode all styles look the same.
- Collapse sidebar and test at 375, 768 and 1440px widths.
- Open command palette with Ctrl/Cmd+K, search, navigate and close with Escape.
- Test keyboard navigation and contrast; improve dialog focus management before production.
- Install packed library into a clean interactive Blazor host; verify CSS and JS static assets.
- WebAssembly demo: start `src/FluentWorkspace.Demo.Api` (http://localhost:5294) and `src/FluentWorkspace.Demo.Wasm` (http://localhost:5296). Open each route directly by URL (deep links), repeat the task, calendar, settings and theme checks above, and check the browser console is clean. Reload with dark mode saved and verify the loading screen and first frame are dark. Stop the API (or block it in dev tools), reload and verify the error state, then restart it and use **Try again**. Run `dotnet test --project tests/FluentWorkspace.Demo.Api.Tests` after API changes.
- After visual changes, run the demo and regenerate the README screenshots with `node scripts/capture-screenshots.mjs http://localhost:56292/` (writes `docs/images/components-*.webp`); review them before committing.

- Run `pwsh -NoProfile -File scripts/sync-agent-skills.ps1 -Check` after agent skill changes (PowerShell 7 required).
