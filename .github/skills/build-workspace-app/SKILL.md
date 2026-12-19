---
name: build-workspace-app
description: Bootstrap or integrate a Blazor application using FluentWorkspace.UI, including shell, services and static assets.
---

# Build Workspace App

Follow AGENTS.md and docs/design-system.md.

1. Inspect README, demo Program.cs, App.razor and MainLayout.razor; identify project reference or approved package source. Do not assume package is published.
2. Match target framework and interactive render mode; register AddFluentWorkspace(), import namespaces, load Fluent reboot, Fluent bundle (`Microsoft.FluentUI.AspNetCore.Components.bundle.scp.css`) and workspace CSS in documented order, and render `<FluentProviders />` once after the shell in the top-level layout.
3. Configure WorkspaceShell Brand, UserName, Links, ChildContent and unique StorageKey. Keep routes base-path compatible. Use actual authentication state if available; no fake authorization.
4. Compose pages using existing components; keep data/services in host. Verify navigation, static assets, theme persistence and startup. Document run steps and limitations.
