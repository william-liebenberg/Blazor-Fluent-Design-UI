# Working with coding agents
Open the repository root in your agent-enabled IDE. Copilot uses repository instructions, scoped instructions, skills and reusable prompts where supported by its client/version. Claude Code reads CLAUDE.md and project skills. Other agents can start with AGENTS.md and SKILLS.md. If automatic discovery is unavailable, explicitly attach or ask the agent to read those files. No external tools or permissions are required by these instructions.

Example requests:
- Use build-workspace-app to create an operations portal consuming the RCL.
- Use build-workspace-page to add a customer list with search and empty/error states.
- Use extend-workspace-component to add a generic status summary widget and gallery example.
- Use customize-workspace-theme to apply our brand without modifying the library.
- Use review-workspace-ui to review the current diff before merging.

For new consumer repositories, copy AGENTS.md, SKILLS.md, CLAUDE.md, .github instruction/skill/prompt files, .claude/skills, docs/design-system.md and component reference, plus the sync script. Adapt paths, build commands and architecture to the consumer repository; keep visual rules and public API references aligned with the installed library version. The instructions are repository files, not automatically installed by NuGet.

Maintain canonical skills in .github/skills and run `pwsh -NoProfile -File scripts/sync-agent-skills.ps1` after edits; `-Check` verifies parity. Review stale mirrors manually. Agent instructions are guidance, not security enforcement; use CI, tests and code review for enforcement. No agent client execution has been verified in this release.

See the [agent engineering handbook](agents/README.md) for the full architecture, rules, skill catalogue and example prompts.
