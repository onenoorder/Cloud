# EpicCloud backend – agent instructions

Applies in addition to the project-wide [AGENTS.md](../AGENTS.md). Architecture details: [plan.md](../plan.md) §3.

## Layers and references
`Host → Api → Services.Contracts`, `Services → Domain.Contracts (+ Crypto)`, `Domain → Domain.Contracts`, `Persistence → Domain.Contracts`, `Storage → Domain.Contracts`.

| Layer | Responsibility | Must not use |
|---|---|---|
| `EpicCloud.Api` | gRPC services, protobuf ↔ DTO mapping, interceptors, exception → status code mapping | Domain, Persistence, Storage |
| `EpicCloud.Services` | Use cases, logging, authorization, validation orchestration | Persistence, Storage, gRPC types |
| `EpicCloud.Domain` | Entities, value objects, rules, repositories, gateway **interfaces** usage | EF Core, file system, gRPC |
| `EpicCloud.Persistence` | EF Core SQLite, records, mappers, gateways, migrations | Services, Api |
| `EpicCloud.Storage` | Plain files with real names, path traversal guard | Services, Api, Persistence |
| `EpicCloud.Crypto` | Argon2id, HKDF, HMAC-SHA-512 tokens, master key provider | business logic |
| `EpicCloud.Host` | Composition root, DI (`AddApi()`, `AddServices()`, ...) | – |

Rules:
- Only interfaces cross layer boundaries; wire through DI in `Host` only.
- Domain entities are not persistence records; map in Persistence (Mapper pattern). No EF attributes in Domain.
- Gateways are defined in Domain.Contracts and implemented in Persistence/Storage.
- Architecture tests (`EpicCloud.ArchitectureTests`) must pass; extend them when adding projects.

## Code style (C#)
- Target `net10.0`, nullable enabled, warnings as errors, file-scoped namespaces, `sealed` by default, `async` methods end in `Async` and take a `CancellationToken`.
- **Never use `var`.** Always write the explicit type (`Guid id = ...`, `List<Folder> folders = ...`; target-typed `new()` is fine). Enforced by `IDE0008` as an error in `backend/.editorconfig`.
- **One top-level type per file**, and the file is named after the type (`FolderMapper.cs` contains only `FolderMapper`). This includes small records, interfaces, options, test doubles and test classes; split them instead of grouping.
- **Namespace = project name + folder path** (e.g. `EpicCloud.Api/Mapping/FolderMapper.cs` → `namespace EpicCloud.Api.Mapping;`). Never put a type in the project root namespace when it lives in a subfolder; add a `using` instead. Enforced by `IDE0130` as an error.
- **Max 5 lines per method.** Extract each `for`/`foreach`/`while`/`switch`/`if` branch into a private method with an intention-revealing name.
- **One `return` per method.** Use a result variable or expression-bodied composition; no early returns, no `return` inside loops/branches.
- Small classes (single responsibility). Split when a class grows past roughly 100 lines or mixes concerns.
- Prefer patterns where they fit: Repository, Gateway, Mapper, Strategy (e.g. name rules, key derivation), Factory (entities, tokens), Decorator (logging/authorization around services), Builder (test data), Specification (rules).
- Value objects (`UserName`, `ItemName`, `FileSize`, `ContentHash`) are immutable and validate on creation.
- Use constructor injection; no static state, no service locator.

## Exceptions
- Base type `EpicCloudException` (in `Domain.Contracts` or a shared contracts project) with derived types: `NotFoundException`, `ValidationException`, `UnauthorizedException`, `ConflictException`, `StorageException`, `CryptoException`.
- **Never `throw new Exception/InvalidOperationException/ArgumentException/NotSupportedException/FormatException/...`** in our code (production **and** test helpers). Catch third-party exceptions (EF Core, `IOException`, crypto, parsing) at the boundary and rethrow them as a custom wrapper derived from `EpicCloudException` with the original as `InnerException`. If no existing subtype fits, add a new one to `EpicCloud.Framework/Exceptions` instead of using a framework type. Only tests that simulate a foreign third-party failure may define their own `Exception` subclass.
- Only the Api interceptor maps `EpicCloudException` subtypes to gRPC status codes (`NotFound`, `Unauthenticated`, `PermissionDenied`, `InvalidArgument`, `AlreadyExists`, `Internal`). Unknown exceptions become `Internal` without details.
- Resources of other users are reported as `NotFound`.

## Logging
- `ILogger<T>` with structured properties (user id, action, resource id, result, duration) in the Services layer.
- Never log passwords, tokens, keys or file contents.

## Testing
- Frameworks: xUnit, NSubstitute (or Moq), FluentAssertions, Coverlet. Test projects: `*.Tests` per layer plus `EpicCloud.ArchitectureTests` and `EpicCloud.IntegrationTests`.
- **AAA layout in every test**, with `// Arrange`, `// Act`, `// Assert` comments. Name: `Method_Condition_ExpectedResult`.
- Use test data builders (Builder pattern) to keep Arrange short; no logic (loops/ifs) in tests; use `[Theory]` for variations.
- Test exception paths: assert the wrapper type (`EpicCloudException` subtype) and the inner exception.
- Storage tests use a real temp directory and clean it up; integration tests use `WebApplicationFactory` with temp volumes.
- **Coverage (line)**: `EpicCloud.Domain` = **100%**, `EpicCloud.Services` = **100%**, every other project ≥ **80%**. Enforce with:

```
dotnet test /p:CollectCoverage=true /p:Threshold=<n> /p:ThresholdType=line /p:ThresholdStat=total
```
  Use per-project thresholds (100 for Domain/Services, 80 for the rest). Do not exclude code from coverage to reach a target, except generated code (`[ExcludeFromCodeCoverage]` on generated/migration files only).

## Commands
- Build: `dotnet build backend/EpicCloud.sln`
- Test: `dotnet test backend/EpicCloud.sln --collect:"XPlat Code Coverage"`
- Migrations (Persistence): `dotnet ef migrations add <Name> -p EpicCloud.Persistence -s EpicCloud.Host`
