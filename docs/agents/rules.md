# Engineering and design rules

The authoritative rules are [AGENTS.md](../../AGENTS.md) and the [visual contract](../design-system.md). This page summarizes their practical application.

## Architecture and reuse

Prefer reuse → composition → generic library extension → new dependency only with approval. Keep the RCL independent of host business logic, domain services, auth and persistence. Hosts own routes, data, authorization and state. Use typed parameters, RenderFragment slots and EventCallback events. Preserve public APIs and static asset paths. Use native Fluent controls and verify actual APIs against the resolved package. No Bootstrap, Tailwind, MudBlazor, arbitrary palettes, duplicated shells or unsupported shadow DOM overrides. Keep JS isolated and disposable; never store secrets in browser storage.

## Visual contract

| Element | Default |
|---|---|
| Card radius | 18px |
| Backdrop blur | 24px |
| Desktop card padding | 22px |
| Grid gap | 16px |
| Sidebar width | 236px |
| Desktop metric typography | 36px |
| Tablet breakpoint | 900px |
| Mobile breakpoint | 600px |
| Light accent / surface | #7771c7 / #ffffffa6 |
| Dark accent / surface | #a8a1f1 / #242b40bd |
| Light foreground / muted | #263148 / #626e85 |
| Dark foreground / muted | #eef0fa / #b0b9d0 |

Use the vivid glass language (frosted cards over drifting ambient glows, violet→blue accent gradients, reduced-motion-safe "woosh" motion), clear hierarchy and generous whitespace. Prefer one primary action per section. Use WorkspaceShell once, PageHeader for hierarchy, GlassCard for sections, MetricCard for KPIs and appropriate progress/chart components. Override public tokens in host CSS after the library stylesheet; native Fluent accents are configured separately. See the full design contract for backgrounds and layout classes.

## Definition of done

- Wire real callbacks and applicable loading, empty, error, validation and success states. Do not fabricate metrics or authorization.
- Verify keyboard access, focus, accessible names, heading order, non-color status cues, contrast and reduced motion. Check both themes and 375/768/1440px widths. Target WCAG 2.2 AA; do not claim compliance without evidence.
- Restore and build, run existing tests, pack library changes and smoke-test static assets in a clean host where possible.
- Update gallery and docs for public API changes. Report assumptions, changed files, actual checks, failures and unverified items.
- Do not publish, push, introduce dependencies or break public APIs without authorization.

Known baseline limitations: Interactive Server and standalone WebAssembly demos verified in the browser; Interactive Auto and hosted WebAssembly untested; Fluent UI Blazor pinned to 5.1.0 (update deliberately); command palette needs improved focus management. See README and verification checklist.
