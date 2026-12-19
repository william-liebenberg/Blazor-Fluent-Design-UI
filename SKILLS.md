# Agent skill index

Canonical task playbooks live in `.github/skills/<name>/SKILL.md`. GitHub Copilot can discover these in supported agent environments; other agents should read the file explicitly. Claude Code mirrors are provided under `.claude/skills/`. Root instructions always apply.

| Skill | Use when |
|---|---|
| `build-workspace-app` | Bootstrap or integrate a consumer app |
| `build-workspace-page` | Create dashboard, CRUD, settings or detail pages |
| `extend-workspace-component` | Add or modify reusable Razor components |
| `customize-workspace-theme` | Brand, theme or responsive styling changes |
| `review-workspace-ui` | Review accessibility, behavior, architecture and release readiness |

Load only relevant playbooks. Read the referenced source files before editing. Keep both skill copies synchronized using `scripts/sync-agent-skills.ps1`. `SKILLS.md` is an index, not a universal automatic discovery mechanism.

See [skill catalogue](docs/agents/skills.md) and [maintenance](docs/agents/maintenance.md) for PowerShell usage.
