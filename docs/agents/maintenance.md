# Maintaining and distributing agent instructions

Requires PowerShell 7 (`pwsh`); no Python dependency. From the repository root:

```powershell
pwsh -NoProfile -File scripts/sync-agent-skills.ps1
pwsh -NoProfile -File scripts/sync-agent-skills.ps1 -Check
```

The first command copies missing or changed canonical SKILL.md files byte-for-byte into Claude mirrors. The second is read-only and exits 1 for missing, different or stale mirrors. Both modes report stale mirrors without deleting them; review and remove obsolete files manually. An empty canonical directory fails safely. Successful runs exit 0. Paths are resolved relative to the script, not the working directory. Other files in skill directories are not synchronized; the current skills are self-contained.

Suggested CI step (GitHub Actions):

```yaml
- name: Verify agent skill mirrors
  shell: pwsh
  run: ./scripts/sync-agent-skills.ps1 -Check
```

For new consumer repositories, use a GitHub template or copy root instructions, .github instruction/skill/prompt files, .claude skills, docs/agents, design contract, component reference, verification/workflow docs and the sync script. Adapt host paths and build commands, keep visual rules aligned with the installed library version, and verify agent discovery in your IDE. NuGet does not automatically install these repository instructions. No MCP servers or automatic permissions are required.

PowerShell execution has not been tested in the generation environment; run both commands locally before relying on them in CI.
