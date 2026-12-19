---
name: review-workspace-ui
description: Review a FluentWorkspace change for architecture, accessibility, responsive behavior and release readiness.
---

# Review Workspace Ui

Follow AGENTS.md and docs/design-system.md.

1. Inspect diff, AGENTS.md, design contract and verification checklist. Check dependency direction, API compatibility, package changes and static assets.
2. Review semantics, keyboard, focus, contrast, status cues, responsive overflow, theme persistence and error/empty/loading states. Check JS lifecycle and sensitive data handling.
3. Run restore/build, existing tests and pack for library changes when tools exist. Exercise demo routes and gallery; distinguish baseline defects from regressions.
4. Report findings by severity with file references, reproduction steps and suggested fixes. List commands actually run and unverified checks; do not certify production readiness without evidence.
