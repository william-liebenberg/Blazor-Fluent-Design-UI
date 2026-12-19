# Skill catalogue

All five skills live in `.github/skills/<name>/SKILL.md` and are mirrored in `.claude/skills/`. Load only relevant skills; the root contract always applies.

| Skill | When to use | Expected outcome |
|---|---|---|
| build-workspace-app | New app or integration | Host registration, static assets, interactive rendering, shell, navigation, theme and run instructions |
| build-workspace-page | Dashboard, CRUD, settings or details | Existing components composed with typed data, callbacks, loading/empty/error/success states and responsive layout |
| extend-workspace-component | New reusable widget or API change | Domain-independent parameters, slots and callbacks; gallery example, docs and focused tests where feasible |
| customize-workspace-theme | Branding, spacing or responsive styling | Scoped host token overrides, verified native Fluent tokens, contrast and both themes checked |
| review-workspace-ui | Pull request or release review | Findings by severity, file references, reproduction, suggested fixes and actual verification results |

## Workflow

Identify the user goal and relevant skill. Read the actual SKILL.md and referenced source before editing. For a new app followed by feature work, apply the app skill first and then the page skill. Extend the library only if composition is insufficient. Use the review skill after implementation; it does not replace tests or human review.

Inputs include the target host, resolved package versions, data contracts, desired behavior and brand requirements. Ask for missing essentials rather than inventing production data or APIs. Report incomplete integrations and unavailable tools.
