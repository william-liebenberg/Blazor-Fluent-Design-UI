---
name: extend-workspace-component
description: Add or change a reusable Razor Class Library component or its public API.
---

# Extend Workspace Component

Follow AGENTS.md and docs/design-system.md.

1. Check existing component API and composition options. Explain why a new abstraction is needed.
2. Design generic parameters, slots and callbacks; use safe defaults and EditorRequired where appropriate. No demo dependencies or hidden business state. Use supported Fluent components.
3. Scope styling; handle null/empty and boundary values. Ensure accessibility and JS disposal if needed. Avoid breaking APIs without approval.
4. Add gallery examples, document parameters and usage, add focused tests where feasible, build and pack. Check static assets in a clean host if possible.
