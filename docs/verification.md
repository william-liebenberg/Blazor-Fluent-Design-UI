# Verification checklist
- Restore, build and pack with .NET 11; pin resolved Fluent UI dependency.
- Run `dotnet test --solution FluentWorkspace.slnx`; all unit (xUnit) and component (bUnit) tests must pass. These do not replace the browser checks below.
- Run demo and navigate every route, including /components.
- Add and complete tasks; verify overview metrics.
- On Tasks, Projects, Calendar and Team, submit empty and invalid forms, then create items; verify validation, success and empty-filter states. Save Settings and verify the shell brand and user name update.
- Toggle dark mode and reload; verify persistence.
- Switch themes from the top bar picker: single-mode themes (Daylight, Midnight) force their mode and hide the toggle; native Fluent buttons follow the theme brand. On /themes, duplicate, edit (with live preview), validate a blank or duplicate name, save, apply, reload, then delete the active custom theme and verify it reverts to the default.
- Collapse sidebar and test at 375, 768 and 1440px widths.
- Open command palette with Ctrl/Cmd+K, search, navigate and close with Escape.
- Test keyboard navigation and contrast; improve dialog focus management before production.
- Install packed library into a clean interactive Blazor host; verify CSS and JS static assets.
- After visual changes, run the demo and regenerate the README screenshots with `node scripts/capture-screenshots.mjs http://localhost:56292/` (writes `docs/images/components-*.webp`); review them before committing.

- Run `pwsh -NoProfile -File scripts/sync-agent-skills.ps1 -Check` after agent skill changes (PowerShell 7 required).
