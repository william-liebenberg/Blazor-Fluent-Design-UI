# FluentWorkspace — agent contract

## Read first
- Read this file, `docs/design-system.md`, `docs/components.md` and `SKILLS.md` before UI changes. Inspect existing Razor components, gallery and CSS before proposing new ones.
- Follow applicable scoped instructions and load the relevant skill. Explicit user requirements take precedence; report conflicts instead of silently changing the design system.

## Non-negotiable architecture
- Use .NET 11, Blazor and Microsoft Fluent UI Blazor; preserve central package management. Do not introduce Bootstrap, Tailwind, MudBlazor or another component/chart library without approval.
- `src/FluentWorkspace.UI` is a reusable Razor Class Library. It must never reference the demo, business services, domain models, authentication providers or persistence implementations. Accept display models, parameters, RenderFragment slots and EventCallback events.
- The demo/consumer owns routing, application state, authorization, data retrieval and business rules. Do not put demo data in the library.
- Prefer existing components, then composition, then a generic library extension only when justified. Preserve public APIs and static asset paths; document breaking changes and request approval.
- Use native Fluent controls for interactive behavior; CSS Grid/Flexbox for layout. Do not recreate controls using divs or override private shadow DOM internals.
- Follow the visual tokens, responsive behavior and accessibility rules in `docs/design-system.md`. Do not invent page-specific palettes or duplicate the shell.
- Keep JS minimal, isolated, lifecycle-safe and disposable. Do not invoke browser APIs during prerendering. Do not store secrets or sensitive data in localStorage.

## Workflow and definition of done
1. Inspect existing APIs and package versions; do not invent Fluent parameters. Identify the smallest change and relevant skill.
2. Implement with loading, empty, error and success states where applicable; wire real callbacks. Never present mock functionality as production-ready.
3. Update component gallery and docs for new public APIs, tokens or behavior. Add focused tests when behavior changes; do not claim a test suite exists if absent.
4. From repository root run `dotnet restore FluentWorkspace.slnx`, `dotnet build FluentWorkspace.slnx --no-restore`, and when library changes `dotnet pack src/FluentWorkspace.UI -c Release -o artifacts`. Run `dotnet test --solution FluentWorkspace.slnx` (xUnit v3 + bUnit under `tests/`) and add or update tests there for library behavior changes. Follow `docs/verification.md` for browser checks.
5. Report changed files, verification actually performed, failures, assumptions and remaining risks. Never claim a build or browser check passed if it was not run. Do not publish packages, push changes or add dependencies without authorization.

Known baseline: Interactive Server demo and standalone WebAssembly demo (with demo Web API) verified; Interactive Auto and hosted WebAssembly untested; Fluent UI Blazor pinned to 5.1.0 in `Directory.Packages.props` (CPM disallows floating versions; bump deliberately); command palette focus management needs improvement. Treat these as existing limitations, not completed features.
