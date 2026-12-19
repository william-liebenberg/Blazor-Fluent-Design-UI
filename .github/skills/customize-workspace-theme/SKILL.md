---
name: customize-workspace-theme
description: Customize branding, color tokens, light/dark themes, spacing or responsive layout.
---

# Customize Workspace Theme

Follow AGENTS.md and docs/design-system.md.

1. Read docs/design-system.md and workspace.css. Prefer host-level public token overrides to library edits.
2. Preserve semantic foreground/background pairs and existing breakpoints. Configure native Fluent design tokens separately using verified APIs. Avoid hardcoded page colors and shadow DOM hacks.
3. If adding a public token, document default, scope and both theme behaviors. Keep overrides after library stylesheet.
4. Check contrast, focus, reduced motion, zoom and 375/768/1440px layouts. Capture screenshots if browser tools exist; otherwise report missing verification.
