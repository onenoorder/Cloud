# EpicCloud – Project-wide agent instructions

Self-hosted file storage app. Read [plan.md](./plan.md) first: it is the source of truth for architecture, security and phases.
Also read [backend/AGENTS.md](./backend/AGENTS.md) or [frontend/AGENTS.md](./frontend/AGENTS.md) for the part you change.

## Stack
- Backend: C# / .NET 10, ASP.NET Core gRPC, EF Core + SQLite.
- Frontend: TypeScript, React (Vite), MUI blue theme, PWA.
- Contract: one unversioned gRPC contract in `/proto` (no `v1` package suffix). Never hand-edit generated code.
- Deployment: docker-compose (prod + dev override). HTTPS is done by an external reverse proxy.

## Engineering principles (apply to all code)
- **DRY, KISS, SOLID, GRASP.** Prefer the simplest design that works.
- **Use a design pattern when one fits** (Strategy, Factory, Repository, Gateway, Decorator, Mapper, Builder, Observer, ...). Name the pattern in the class name when natural. Do not force one where it adds nothing.
- **Small classes**: one responsibility, high cohesion, low coupling. Split a class when it does more than one thing.
- **Small methods**: at most **5 lines of code** per method.
  - Extract every `for`, `while`, `switch` and `if` body/branch into a well-named private method.
  - Prefer guard-free, flat code; extract conditions into named predicates.
- **Single return statement per method.** Assign to a result variable or compose expressions instead of returning early.
- **Dependency inversion**: depend on interfaces; inject dependencies; no hidden globals or `new` of collaborators inside business logic.
- **Names express intent.** Comment only code that needs clarification.

## Error handling
- Never throw raw framework exceptions (`Exception`, `InvalidOperationException`, `ArgumentException`, `Error`, ...) from our code.
- Always throw a wrapper exception derived from the base **`EpicCloudException`** (backend) / **`EpicCloudError`** (frontend), e.g. `NotFoundException`, `ValidationException`, `UnauthorizedException`. Wrap and chain the original as the inner exception/cause.
- Map wrapper exceptions to transport errors (gRPC status codes) only at the API boundary.
- Never leak secrets, tokens, passwords, file contents or other users' resource existence in errors or logs.

## Testing (all projects)
- Write every test in **AAA style** with explicit `// Arrange`, `// Act`, `// Assert` sections (blank-line separated). One logical behavior per test; test names describe behavior (`Method_Condition_ExpectedResult` / `does X when Y`).
- Tests must be deterministic, independent and fast; no shared mutable state between tests.
- Coverage targets (line coverage, enforced in CI):

| Area | Minimum |
|---|---|
| Backend **Domain** layer | **100%** |
| Backend **Services** layer | **100%** |
| All other code (Api, Persistence, Storage, Crypto, Host, frontend) | **80%** |

- A change that lowers coverage below its target is not done.
- Bug fix = add a failing test first, then fix.

## Security rules (non-negotiable)
- Each user only sees their own root tree; other users' resources return `NotFound`.
- Validate names in the Domain; Storage re-checks paths against traversal.
- Passwords: Argon2id. Tokens: HMAC-SHA-512. Never log passwords, tokens or file contents.
- Never commit secrets (`secrets/` is git-ignored).

## Definition of done
1. Code follows the principles above (method length, single return, wrapper exceptions).
2. Tests added in AAA style; coverage targets met.
3. Build, lint and tests pass (`dotnet test`, `npm test`, `buf lint`).
4. [plan.md](./plan.md) and docs updated if behavior or architecture changed.
