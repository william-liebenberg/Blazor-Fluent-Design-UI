# Agent instruction architecture

Four layers keep context focused and avoid loading every playbook for every task:

```mermaid
flowchart TD
    A[Copilot / Claude / other agents] --> B[Layer 1: AGENTS.md]
    B --> C[Layer 2: Design contract and scoped instructions]
    C --> D[Layer 3: Relevant task skill]
    D --> E[Layer 4: Verification and definition of done]
```

1. Always applicable: architecture, constraints and definition of done in AGENTS.md. Client-specific entry points reference it.
2. Contextual: visual design, tokens, accessibility, component contracts and path-scoped coding rules.
3. Task-specific: load the relevant skill, inspect actual source and use reusable prompts as starting points.
4. Quality control: build, tests, accessibility, responsive design, documentation and honest verification reporting.

Explicit user requirements take precedence; surface conflicts with the design contract rather than silently changing it. Agent instructions are guidance, not a security boundary. Automatic discovery varies by client/version; explicitly request reading files when necessary.

## Repository structure

```text
AGENTS.md
SKILLS.md
CLAUDE.md
README.md
.github/
  copilot-instructions.md
  instructions/
    razor.instructions.md
    styles.instructions.md
    library.instructions.md
    demo.instructions.md
  skills/                  # canonical, five named folders each with SKILL.md
  prompts/
    new-page.prompt.md
    new-component.prompt.md
    review-ui.prompt.md
.claude/skills/             # identical mirrors of canonical skills
  build-workspace-app/SKILL.md
  build-workspace-page/SKILL.md
  extend-workspace-component/SKILL.md
  customize-workspace-theme/SKILL.md
  review-workspace-ui/SKILL.md
docs/
  agents/                  # this handbook
  design-system.md
  agent-workflows.md
  components.md
  verification.md
scripts/sync-agent-skills.ps1
src/FluentWorkspace.UI/     # reusable RCL
src/FluentWorkspace.Demo.Server/     # Interactive Server host and business state
src/FluentWorkspace.Demo.Wasm/       # standalone WebAssembly demo (same pages, data from the API)
src/FluentWorkspace.Demo.Api/        # demo Web API with per-session in-memory sample data
src/FluentWorkspace.Demo.Contracts/  # DTOs and typed client shared by the API and the WebAssembly demo
tests/                      # xUnit v3 unit, bUnit component and demo API tests
```

## Artifact responsibilities

| Artifact | Responsibility |
|---|---|
| AGENTS.md | Canonical architecture and engineering rules |
| SKILLS.md | Skill catalogue and discovery entry point |
| CLAUDE.md | Claude Code entry point importing shared rules |
| .github/copilot-instructions.md | Copilot repository-wide guidance |
| .github/instructions/*.instructions.md | Path-scoped coding and architecture rules |
| .github/skills/*/SKILL.md | Canonical task-specific implementation playbooks |
| .claude/skills/*/SKILL.md | Byte-identical Claude skill mirrors |
| .github/prompts/*.prompt.md | Reusable Copilot prompts |
| docs/design-system.md | Canonical visual and interaction contract |
| docs/components.md | Component API reference |
| docs/agent-workflows.md | Developer onboarding and consumer setup |
| docs/verification.md | Build and browser verification checklist |
| docs/agents/ | Explanatory handbook and example prompts |
| scripts/sync-agent-skills.ps1 | Synchronize and check skill mirrors without Python |

Do not independently edit Claude mirrors. Update canonical skills and synchronize. Keep explanatory documentation aligned with the root contract and source.
