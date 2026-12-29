# EpicCloud frontend – agent instructions

Applies in addition to the project-wide [AGENTS.md](../AGENTS.md). Architecture details: [plan.md](../plan.md) §5.

## Stack
TypeScript (strict), React + Vite, MUI with the blue theme, TanStack Query, Connect-ES gRPC-Web clients generated from `/proto` into `src/gen/` (never edit), `vite-plugin-pwa`, Vitest + React Testing Library, Playwright for E2E.

## Structure
`src/api/` (gRPC client classes, interceptors) · `src/components/` · `src/pages/` · `src/hooks/` · `src/state/` · `src/theme/theme.ts` · `src/errors/`.

## Programming model: hooks **and** classes
Do not write only functional/procedural code. Combine:
- **React hooks** for UI state, effects and wiring: custom hooks in `src/hooks/` (e.g. `useAuth`, `useFolderContents`, `useUpload`). Components stay thin and presentational.
- **Classes** for logic and infrastructure, injected into hooks via context/props:
  - API clients: `AuthApiClient`, `FolderApiClient`, `FileApiClient`.
  - `AuthInterceptor` (bearer token, auto refresh), `TokenStore` (in-memory access token).
  - `UploadManager` (chunking, progress, retry), `PathBuilder`, mappers (`FolderMapper`), validators (`ItemNameValidator`).
  - `EpicCloudError` hierarchy.
- Use class-based design patterns where they fit: Strategy, Factory, Observer (upload progress), Adapter (gRPC → UI models), Decorator, Facade.
- Prefer composition and dependency injection (constructor parameters, React context providers); no module-level mutable singletons.
- React error boundaries are the one place class components are required; use them for the app/page error boundary.

## Code style
- **Max 5 lines per method/function/hook body statement block**; extract every `for`, `while`, `switch` and `if` body into a named private method/helper. Hooks compose smaller hooks.
- **One `return` per function/method.** For components use a single `return` of JSX; compute conditional parts in variables or small sub-components.
- Small components (one responsibility), small classes, DRY (shared logic in hooks/classes), SOLID, KISS.
- No `any`; prefer `readonly` and immutable data. All colors come from the theme, never hard-coded in components.
- Mobile first, accessible (WCAG AA), PWA installable.
- Access token in memory only; never store tokens in `localStorage`.

## Errors
- Never `throw new Error(...)` or throw strings. Throw `EpicCloudError` subclasses (`NotFoundError`, `ValidationError`, `UnauthorizedError`, `NetworkError`, ...) and keep the original as `cause`.
- API clients translate gRPC/Connect errors into `EpicCloudError` subclasses at the boundary; UI shows messages from these types only.

## Testing
- Vitest + React Testing Library; mock API client classes through their interfaces.
- **AAA in every test** with `// Arrange`, `// Act`, `// Assert` comments; test names describe behavior (`does X when Y`).
- Test classes with plain unit tests, hooks with `renderHook`, components via user-visible behavior (`userEvent`), no testing of implementation details.
- No loops/conditionals in tests; use `it.each` for variations.
- **Coverage (line)**: ≥ **80%** overall, enforced in `vitest.config.ts` (`coverage.thresholds.lines = 80`). Generated code in `src/gen/` is excluded.

## Commands
- Dev: `npm run dev` (proxies `/grpc` to the backend)
- Test: `npm test` · Coverage: `npm run test:coverage`
- Lint/typecheck: `npm run lint` · `npm run typecheck`
- Build: `npm run build`
