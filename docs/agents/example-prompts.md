# Copy-ready example prompts

Use these in Copilot Chat, Claude Code or another coding agent with repository access. If automatic skill discovery is unavailable, explicitly ask it to read the corresponding SKILL.md. These are examples, not instructions to execute automatically.

## Create a new application

> Use the build-workspace-app skill to create a new customer management portal using FluentWorkspace.UI. Follow AGENTS.md and the design system guidelines. Include dashboard, customers, projects and settings pages.

## Build a feature

> Use the build-workspace-page skill to create an Azure resource monitoring dashboard with service health metrics, resource inventory and recent incidents. Reuse existing design system components wherever possible.

## Extend the design system

> Use the extend-workspace-component skill to create a reusable Kanban board component. Keep it domain-independent, support RenderFragment templates and EventCallback events, and add examples to the component gallery.

## Rebrand a consumer application

> Use the customize-workspace-theme skill to apply our brand through host-level public token overrides. Use accent #526479, radius 16px and blur 12px as an example, not a new library default. Preserve both themes, native Fluent behavior and accessibility. Document overrides and verify responsive layouts.

## Review a pull request

> Use the review-workspace-ui skill to review all changes in the current branch. Identify violations of AGENTS.md, design system inconsistencies, accessibility issues and opportunities for component reuse.

For all tasks, request a summary of changed files, actual build/test results and remaining limitations. Do not assume sample data is production data. Existing IDE prompt files are in `.github/prompts/`.
