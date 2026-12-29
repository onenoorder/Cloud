# EpicCloud – Project Plan & Architecture

EpicCloud is a self-hosted file storage application, similar to Dropbox or FileCloud.
Each user has a private **root folder** and can only see and manage their own files and folders.

| Aspect | Choice |
|---|---|
| Frontend | TypeScript + React (Vite), **blue theme**, installable on mobile as a **PWA** |
| Backend | C# / .NET 10, ASP.NET Core gRPC |
| Communication | gRPC (gRPC-Web from the browser), **one unversioned `.proto` contract** |
| Database | **SQLite** file (not encrypted) via Entity Framework Core, stored in a docker-compose volume |
| File storage | Plain files with the **real file and folder names** of the user in a docker-compose volume (file encryption is postponed) |
| Encryption | Post-quantum: TLS 1.3 with hybrid ML-KEM key exchange in transit, Argon2id for passwords, HMAC-SHA-512 tokens. Data at rest (database + files) is **not encrypted** for now |
| Authentication | Username + password |
| Deployment | `docker-compose` |

---

## 1. System overview (docker-compose)

```mermaid
flowchart LR
    subgraph Client["Client devices"]
        Browser["Desktop browser"]
        Mobile["Mobile phone<br/>(installed PWA)"]
    end

    RP["Existing reverse proxy<br/>(outside this project)<br/>HTTPS / TLS termination"]

    subgraph Compose["docker-compose"]
        subgraph FE["frontend container"]
            Nginx["nginx (plain HTTP :8080)<br/>serves React PWA<br/>proxies /grpc → backend"]
        end
        subgraph BE["backend container"]
            Api["ASP.NET Core<br/>gRPC + gRPC-Web"]
        end
        VolDb[("volume: epiccloud-db<br/>/data/db/epiccloud.db")]
        VolFiles[("volume: epiccloud-files<br/>/data/files/{userId}/...")]
        VolKeys[("volume: epiccloud-keys<br/>/data/keys/master.key<br/>(generated if no secret)")]
        Secret{{"docker secret (optional):<br/>master_key"}}
    end

    Browser -- "HTTPS / gRPC-Web" --> RP
    Mobile -- "HTTPS / gRPC-Web" --> RP
    RP -- "HTTP (trusted network)" --> Nginx
    Nginx -- "HTTP gRPC-Web (internal docker network)" --> Api
    Api --- VolDb
    Api --- VolFiles
    Api --- VolKeys
    Secret -.-> Api
```

- **HTTPS is done by the existing reverse proxy.** The containers do not handle TLS and have no certificates.
- Only the `frontend` container exposes a port (`8080`, plain HTTP), and only for the reverse proxy. The backend lives on an internal docker network.
- All volumes are mounted **only in the backend container**.
- The master key comes from an optional docker secret. If the secret is missing or empty, the backend **generates one at startup** and stores it in the `epiccloud-keys` volume (see §4.2). It is never stored in an image or the repository.

### Reverse proxy requirements

| Requirement | Why |
|---|---|
| TLS 1.3, preferably with hybrid key exchange **X25519MLKEM768** (e.g. nginx/HAProxy with OpenSSL 3.5+, Caddy 2.10+, Traefik on Go 1.24+) | This is where the quantum-resistant transport encryption now happens |
| Valid certificate | The PWA (service worker, "install on phone") only works over HTTPS |
| Upload body size ≥ chunk size (e.g. 8 MB) and long timeouts | Chunked uploads and long downloads |
| Response buffering off for `/grpc` | Server-streaming downloads must stream |
| Sets `X-Forwarded-For` / `X-Forwarded-Proto` | Correct client IP for login rate limiting and logging |
| Frontend port `8080` not reachable from the internet, only from the proxy | Traffic behind the proxy is unencrypted |

> **Double encryption?** Re-encrypting between the proxy and the containers works fine (it only costs a little CPU and
> certificate management), but it is not needed when the proxy and docker host are on the same machine or a trusted
> network. If the proxy runs on **another machine** over an untrusted network, enable TLS on the frontend nginx as well.

### docker-compose services (outline)

| Service | Image | Ports | Volumes / secrets |
|---|---|---|---|
| `frontend` | `epiccloud-frontend` (multi-stage: node build → nginx) | `8080:8080` (bind to the proxy's interface, e.g. `127.0.0.1:8080:8080`) | – |
| `backend` | `epiccloud-backend` (multi-stage: dotnet sdk → aspnet runtime) | internal only (`8080`) | `epiccloud-db`, `epiccloud-files`, `epiccloud-keys`, optional secret `master_key` |

### Environments: production vs. local development

The **quantum-resistant transport stays in production**. For local development it is **disabled** to make testing easier.

```mermaid
flowchart LR
    subgraph Prod["Production (docker-compose.yml)"]
        PB["Browser / phone"] -- "HTTPS · TLS 1.3 · X25519MLKEM768" --> PRP["Reverse proxy"]
        PRP -- "HTTP" --> PFE["frontend :8080"] -- "HTTP" --> PBE["backend"]
    end
    subgraph Dev["Local development (docker-compose.dev.yml)"]
        DB["Browser on dev machine"] -- "plain HTTP<br/>http://localhost:8080" --> DFE["frontend :8080"] -- "HTTP" --> DBE["backend"]
    end
```

| Setting | Production | Local development |
|---|---|---|
| Compose files | `docker-compose.yml` | `docker-compose.dev.yml` (`docker compose -f docker-compose.dev.yml up --build`) |
| `ASPNETCORE_ENVIRONMENT` | `Production` | `Development` |
| Transport | HTTPS with PQ hybrid TLS via the reverse proxy | Plain HTTP on `localhost`, no proxy, no certificates |
| `Transport:RequireHttps` (backend) | `true` – requests whose `X-Forwarded-Proto` is not `https` are rejected | `false` |
| Frontend port | `127.0.0.1:8080` (only for the proxy) | `localhost:8080` (directly in the browser) |
| HSTS / `Secure` cookies | on | off |
| Master key | docker secret or generated | generated automatically (empty secret) |
| Extra dev tools | – | gRPC reflection, detailed gRPC errors, Vite dev server with hot reload (`npm run dev`, proxies `/grpc` to the backend) |

- The PWA still works on `http://localhost`, because browsers treat localhost as a secure context.
- To test the installable app on a **real phone** during development, use a tunnel with HTTPS (e.g. a dev tunnel) or a test setup with the reverse proxy. A phone cannot use `localhost` of the dev machine.
- Development mode must never be used on a public server: the startup logs a clear warning when `Transport:RequireHttps` is `false`.

> **Database:** plain **SQLite** (not encrypted) through EF Core (`Microsoft.EntityFrameworkCore.Sqlite`). The database file lives in the `epiccloud-db`
> volume of the backend. Because Persistence is behind gateway interfaces, the provider can be swapped later without
> changes to the other layers.

---

## 2. gRPC contract – "no version"

- A single folder `/proto` at the repository root contains the `.proto` files. It is the **only** source of truth.
- The package name has **no version suffix** (`package epiccloud;`, not `epiccloud.v1`).
- Both sides generate code from the same files at build time:
  - Backend: `Grpc.Tools` (`<Protobuf Include="../../proto/*.proto" GrpcServices="Server" />`).
  - Frontend: `@bufbuild/protoc-gen-es` + Connect-ES (gRPC-Web transport).
- Frontend and backend are built from the same commit and deployed together by one `docker compose up --build`.
  So there is always exactly one contract version, and both sides use it.
- A CI check fails the build if the generated code is out of date or if `buf breaking`/`buf lint` reports problems.

### Services (draft)

```proto
syntax = "proto3";
package epiccloud;

service AuthService {
  rpc Register (RegisterRequest) returns (AuthResponse);
  rpc Login (LoginRequest) returns (AuthResponse);
  rpc RefreshToken (RefreshTokenRequest) returns (AuthResponse);
  rpc Logout (LogoutRequest) returns (Empty);
  rpc ChangePassword (ChangePasswordRequest) returns (Empty);
}

service FolderService {
  rpc GetRoot (Empty) returns (Folder);
  rpc ListFolder (ListFolderRequest) returns (FolderContent);
  rpc CreateFolder (CreateFolderRequest) returns (Folder);
  rpc RenameFolder (RenameFolderRequest) returns (Folder);
  rpc MoveFolder (MoveFolderRequest) returns (Folder);
  rpc DeleteFolder (DeleteFolderRequest) returns (Empty);
}

service FileService {
  rpc StartUpload (StartUploadRequest) returns (UploadSession);
  rpc UploadChunk (UploadChunkRequest) returns (UploadChunkResponse);
  rpc CompleteUpload (CompleteUploadRequest) returns (FileItem);
  rpc Download (DownloadRequest) returns (stream FileChunk);
  rpc RenameFile (RenameFileRequest) returns (FileItem);
  rpc MoveFile (MoveFileRequest) returns (FileItem);
  rpc DeleteFile (DeleteFileRequest) returns (Empty);
}
```

> gRPC-Web from the browser supports unary and **server streaming**, but not client streaming.
> Uploads therefore use a chunked unary protocol (`StartUpload` → `UploadChunk`* → `CompleteUpload`), and downloads use server streaming.

Ids in the contract are opaque GUIDs. The client never sends physical paths.

---

## 3. Backend architecture

### 3.1 Layers and allowed communication

```mermaid
flowchart TB
    Client(["Frontend (gRPC-Web)"])

    subgraph ApiLayer["gRPC-API layer – EpicCloud.Api"]
        GrpcSvc["AuthGrpcService<br/>FolderGrpcService<br/>FileGrpcService"]
        Interceptors["Interceptors: exception mapping,<br/>token → caller identity"]
    end

    subgraph ServiceLayer["Service layer – EpicCloud.Services"]
        ISvc[["IAuthService · IFolderService · IFileService<br/>(EpicCloud.Framework)"]]
        SvcImpl["Service implementations<br/>logging · authorization checks · validation"]
    end

    subgraph DomainLayer["Domain layer – EpicCloud.Domain"]
        IRepo[["IUserRepository · IFolderRepository · IFileRepository<br/>(EpicCloud.Domain.Contracts)"]]
        Entities["Domain entities & rules<br/>User · Folder · FileItem · UploadSession"]
        IGateway[["IUserGateway · IFolderGateway · IFileGateway<br/>ISessionGateway · IFileStorageGateway<br/>(EpicCloud.Domain.Contracts)"]]
    end

    subgraph PersistenceLayer["Persistence layer – EpicCloud.Persistence"]
        PGw["Gateway implementations"]
        EF["EF Core DbContext<br/>persistence entities + mappers"]
    end

    subgraph StorageLayer["Storage layer – EpicCloud.Storage"]
        SGw["FileStorageGateway<br/>(plain files & folders with real names)"]
    end

    DB[("epiccloud.db<br/>volume")]
    Files[("/data/files<br/>volume")]

    Client --> GrpcSvc
    GrpcSvc -- "interfaces" --> ISvc
    ISvc -.implemented by.-> SvcImpl
    SvcImpl -- "repository interfaces" --> IRepo
    IRepo -.implemented by.-> Entities
    Entities -- "gateway interfaces" --> IGateway
    IGateway -.implemented by.-> PGw
    IGateway -.implemented by.-> SGw
    PGw --> EF --> DB
    SGw --> Files
```

| From | May call | Via | Must **not** call |
|---|---|---|---|
| gRPC-API | Service layer | `I*Service` interfaces | Domain, Persistence, Storage |
| Service | Domain layer | `I*Repository` interfaces | Persistence, Storage, gRPC types |
| Domain | Persistence & Storage | `I*Gateway` interfaces (defined in Domain, implemented outside) | EF Core, file system, gRPC |
| Persistence | Database (EF Core) | – | Services, gRPC-API |
| Storage | File system volume | – | Services, gRPC-API, Persistence |

Rules:

1. **Only interfaces cross a layer boundary.** No layer gets a concrete class from another layer. Everything is wired via dependency injection.
2. **Domain entities ≠ persistence entities.** `Domain.User` is mapped to/from `Persistence.UserRecord` inside the Persistence layer. EF Core attributes and navigation properties never leak into the Domain.
3. **Gateways are defined by the Domain** (dependency inversion) and implemented by Persistence and Storage.
4. **Repositories are defined in Domain contracts** and are the only entry point for the Service layer into the Domain.
5. Data passed across boundaries uses layer-specific types: protobuf messages (API) → service DTOs (Framework) → domain entities / value objects (Domain) → persistence records (Persistence).
6. **Errors** are thrown as `EpicCloudException` subtypes (from `EpicCloud.Framework`) in every layer and mapped to gRPC status codes only in the gRPC-API layer.

### 3.2 Project structure and references

```mermaid
flowchart TB
    Host["EpicCloud.Host<br/>(composition root, Program.cs, DI)"]
    Fw["EpicCloud.Framework<br/>(global interfaces, DTOs, exceptions)"]
    Api["EpicCloud.Api"]
    Svc["EpicCloud.Services"]
    DomC["EpicCloud.Domain.Contracts"]
    Dom["EpicCloud.Domain"]
    Per["EpicCloud.Persistence"]
    Sto["EpicCloud.Storage"]
    Cry["EpicCloud.Crypto"]

    Host --> Api
    Host --> Svc
    Host --> Dom
    Host --> Per
    Host --> Sto
    Host --> Cry

    Api --> Fw
    Svc --> Fw
    Svc --> DomC
    Dom --> DomC
    Per --> DomC
    Sto --> DomC
    DomC --> Fw
    Cry --> Fw
```

- `EpicCloud.Host` is the **only** project that knows all concrete implementations. It registers them in DI (`AddApi()`, `AddServices()`, `AddDomain()`, `AddPersistence()`, `AddStorage()`, `AddCrypto()`).
- `EpicCloud.Framework` contains only **global interfaces, DTOs and exceptions**, with no implementations and no dependencies on other EpicCloud projects:
  - Service interfaces + DTOs: `IAuthService`, `IFolderService`, `IFileService`, `LoginDto`, `FolderDto`, `FileItemDto`, ...
  - Exceptions: `EpicCloudException` (base, with an `ErrorCode`) and `NotFoundException`, `ValidationException`, `UnauthenticatedException`, `PermissionDeniedException`, `ConflictException`, `QuotaExceededException`.
  - Cross-cutting interfaces: `ICallerContext`, `IPasswordHasher`, `ITokenService`, `IMasterKeyProvider`, `IClock`, `IContentHasher` (SHA3-256; implemented in Crypto, injected into Storage and Domain-side hashing).
- `EpicCloud.Api` references only `Framework`, so it cannot use the Domain by accident.
- `EpicCloud.Services` references `Framework` and `Domain.Contracts` (repository interfaces + domain entities), never Persistence, Storage or Crypto.
- Persistence and Storage reference only `Domain.Contracts` (gateway interfaces + domain entities), and through it `Framework` for the exceptions.
- `EpicCloud.Crypto` is a technical helper library that **implements** `IPasswordHasher`, `ITokenService` and `IMasterKeyProvider` from `Framework`. Services only use these interfaces, so no concrete Crypto class crosses a boundary. It will also be used by Storage and Persistence once encryption at rest is added.
- `EpicCloud.Services.Contracts` is **removed**; its content moved to `EpicCloud.Framework`.
- Architecture tests (NetArchTest / ArchUnitNET) enforce these references, the "interfaces only" rule, and that `Framework` contains no implementations. They also check that Persistence, Storage and Domain never use the service interfaces, even though they can see them through `Framework`.

### 3.3 Layer responsibilities

**gRPC-API layer (`EpicCloud.Api`)**
- Implements the generated gRPC base classes (`AuthService.AuthServiceBase`, ...).
- Maps protobuf messages ↔ service DTOs.
- Interceptor reads the bearer token and builds an `ICallerContext` (user id, roles) for the Service layer. It does **not** make authorization decisions.
- Maps `EpicCloudException` subtypes (from `EpicCloud.Framework`) to gRPC status codes: `NotFoundException` → `NotFound`, `ValidationException` → `InvalidArgument`, `UnauthenticatedException` → `Unauthenticated`, `PermissionDeniedException` → `PermissionDenied`, `ConflictException` → `AlreadyExists`, `QuotaExceededException` → `ResourceExhausted`, anything else → `Internal` (details only logged, not returned).
- Enables gRPC-Web (`app.UseGrpcWeb()`), request size limits and rate limiting for `Login`.

**Service layer (`EpicCloud.Services`)**
- Use cases: register, login, list/create/rename/move/delete folders and files, upload/download.
- **Logging**: structured logging (`ILogger<T>` + Serilog) of every use case: user id, action, resource id, result, duration. No passwords, tokens or file contents in logs.
- **Authorization checks**: every call checks that the caller is authenticated and that the target folder/file is in the **caller's own root tree**. Resources of other users return `NotFound` (not `PermissionDenied`), so their existence is not revealed.
- Token handling: issues and validates access and refresh tokens.
- Only talks to `I*Repository` interfaces.

**Domain layer (`EpicCloud.Domain`)**
- Entities: `User`, `Folder`, `FileItem`, `UploadSession`, `RefreshToken`. Value objects: `UserName`, `ItemName`, `FileSize`, `ContentHash`.
- Business rules: names are unique within a folder, no move of a folder into its own subtree, the root folder cannot be deleted/renamed/moved, quota checks, valid file names.
- Name rules: no `/ \ : * ? " < > |`, no control characters, not `.` or `..`, no reserved names (`CON`, `NUL`, ...), max 255 characters, and names are unique **case-insensitively** within a folder (works for Linux disks and Windows/macOS clients).
- Repositories (`UserRepository`, `FolderRepository`, `FileRepository`) implement the repository interfaces and coordinate gateways. Every change is done in the database **and** on disk, e.g. "rename folder" = update metadata via `IFolderGateway` + rename the directory via `IFileStorageGateway`. If the disk step fails, the database change is rolled back (DB transaction is committed only after the disk step succeeds).
- Has no dependency on EF Core, the file system or gRPC.

**Persistence layer (`EpicCloud.Persistence`)**
- `EpicCloudDbContext` (EF Core, SQLite) with persistence records: `UserRecord`, `FolderRecord`, `FileRecord`, `UploadSessionRecord`, `RefreshTokenRecord`.
- Mappers: record ↔ domain entity.
- Gateway implementations: `UserGateway`, `FolderGateway`, `FileGateway`, `SessionGateway`.
- EF Core migrations, applied at startup.
- The database is the metadata index (ids, owner, sizes, hashes, dates). The real files and folders are on disk.

**Storage layer (`EpicCloud.Storage`)**
- Implements `IFileStorageGateway`: `CreateUserRootAsync`, `CreateFolderAsync`, `RenameFolderAsync`, `MoveFolderAsync`, `DeleteFolderAsync`, `WriteChunkAsync`, `CommitFileAsync`, `OpenReadAsync`, `RenameFileAsync`, `MoveFileAsync`, `DeleteFileAsync`.
- Physical layout mirrors the user's tree with the **real names**, **not encrypted**:

  ```
  /data/files/
  ├─ {userIdA}/                 # root folder of user A
  │  ├─ Documents/
  │  │  └─ Invoice 2026.pdf
  │  └─ Photos/
  │     └─ Holiday/
  │        └─ beach.jpg
  ├─ {userIdB}/                 # root folder of user B
  └─ .uploads/                  # temporary upload chunks (per session)
  ```

- The user root directory is named after the user **id** (GUID), not the username, so a username change does not move data.
- The gateway receives a domain path (user id + list of folder names) and builds the physical path itself.
- **Path traversal protection** (very important now that real names are used): names are validated in the Domain, and the Storage layer again resolves the full path (`Path.GetFullPath`) and rejects any path that is not inside `/data/files/{userId}/`. Symlinks are not followed.
- Uploads are written to `/data/files/.uploads/{sessionId}.part` first and moved to the final path with an atomic rename on commit.
- Encryption of stored files is **postponed** (see §9). The gateway interface stays the same, so encryption can be added later inside the Storage layer only.

### 3.4 Domain model

```mermaid
classDiagram
    class User {
        Guid Id
        UserName UserName
        PasswordHash PasswordHash
        Guid RootFolderId
        long QuotaBytes
        DateTime CreatedAt
    }
    class Folder {
        Guid Id
        Guid OwnerId
        Guid? ParentId
        ItemName Name
        bool IsRoot
    }
    class FileItem {
        Guid Id
        Guid OwnerId
        Guid FolderId
        ItemName Name
        FileSize Size
        string ContentType
        ContentHash Sha3_256
        DateTime ModifiedAt
    }
    class UploadSession {
        Guid Id
        Guid OwnerId
        Guid TargetFolderId
        long ExpectedSize
        long ReceivedBytes
        DateTime ExpiresAt
    }
    User "1" --> "1" Folder : root
    Folder "1" --> "*" Folder : children
    Folder "1" --> "*" FileItem : files
    User "1" --> "*" UploadSession
```

Every `Folder` and `FileItem` has an `OwnerId`. Every query in the gateways filters on `OwnerId` (defense in depth on top of the Service checks).

---

## 4. Security & quantum-resistant encryption

### 4.1 Algorithms

| Purpose | Algorithm | Why it is quantum resistant |
|---|---|---|
| Transport (browser ↔ reverse proxy) | **Production:** TLS 1.3 with hybrid key exchange **X25519MLKEM768**, done by the existing reverse proxy. **Local development:** disabled (plain HTTP on localhost) | ML-KEM (FIPS 203) resists Shor's algorithm; the hybrid keeps classic security too |
| Database file | **Not encrypted for now** (plain SQLite) | See §9 – planned for later |
| Key derivation | **HKDF-SHA3-512** (token signing key derived from the master key) | Hash-based, quantum resistant |
| Password hashing | **Argon2id** (memory-hard, per-user salt) | Hash-based, no public-key math |
| Tokens | HMAC-SHA-512 signed access tokens (15 min) + opaque refresh tokens (stored as SHA3-256 hash) | Symmetric / hash-based |
| Integrity | SHA3-256 content hash per file | Hash-based |
| Stored files | **Not encrypted for now** (real names, plain content) | See §9 – planned for later |

### 4.2 Key hierarchy

```mermaid
flowchart TB
    MK["Master key (256-bit)<br/>docker secret, or generated at startup"]
    TK["Token signing key (HMAC-SHA-512)<br/>HKDF-SHA3-512(MK, 'token')"]
    DB[("epiccloud.db<br/>plain SQLite, not encrypted")]
    Tok["Access tokens"]
    Files[("/data/files<br/>plain files, not encrypted")]

    MK --> TK --> Tok
    Files ~~~ DB
```

#### Master key at startup

```mermaid
flowchart TB
    Start(["Backend starts"])
    Secret{"Docker secret<br/>/run/secrets/master_key<br/>exists and not empty?"}
    File{"/data/keys/master.key<br/>exists and not empty?"}
    UseSecret["Use secret"]
    UseFile["Use stored key"]
    Gen["Generate 256-bit key<br/>RandomNumberGenerator (CSPRNG)"]
    Save["Write /data/keys/master.key<br/>atomic write · chmod 600<br/>log WARNING 'master key generated' (never the key itself)"]
    Validate{"Key is 32 bytes<br/>(Base64)?"}
    Fail(["Stop startup with clear error"])
    Ready(["Derive token key · start serving"])

    Start --> Secret
    Secret -- yes --> UseSecret --> Validate
    Secret -- no --> File
    File -- yes --> UseFile --> Validate
    File -- no --> Gen --> Save --> Validate
    Validate -- yes --> Ready
    Validate -- no --> Fail
```

- Order of precedence: **docker secret** → **stored key in `epiccloud-keys` volume** → **generate new key**.
- The generated key is saved so it stays the same after a restart or container rebuild. Otherwise all login tokens would become invalid on every start.
- A secret that exists but is invalid (wrong length or not Base64) stops startup. It is not silently replaced.
- If a secret is configured later, it takes precedence over the stored key. Users then have to log in again, because existing tokens were signed with the old key.
- If the `epiccloud-keys` volume is deleted, a new key is generated and users have to log in again. No data is lost, because the database and files are not encrypted with this key.
- Implemented as `MasterKeyProvider` in `EpicCloud.Crypto` (interface `IMasterKeyProvider` in `EpicCloud.Framework`) and run by `EpicCloud.Host` before the gRPC endpoints start.
- When encryption at rest is added (phase 11), the key becomes critical. The `epiccloud-keys` volume must then be backed up separately from the data volumes.

- Passwords are only stored as Argon2id hashes and refresh tokens only as SHA3-256 hashes, so they are safe even though the database is not encrypted.
- The database and the file volume are **not** encrypted for now: anyone with access to the host or the volumes can read the metadata and the files. Protect the host (disk encryption, access rights) until encryption at rest is added.
- Future encryption at rest (§9): SQLCipher (AES-256) for the database and ML-KEM-1024 + AES-256-GCM envelope encryption for files. Both are added inside Persistence and Storage only, behind the existing gateway interfaces.

### 4.3 Authentication flow

```mermaid
sequenceDiagram
    actor U as User
    participant FE as React PWA
    participant API as gRPC-API
    participant SVC as AuthService (Services)
    participant DOM as UserRepository (Domain)
    participant PER as UserGateway (Persistence)

    U->>FE: username + password
    FE->>API: Login(LoginRequest) over HTTPS (reverse proxy, TLS 1.3 PQ hybrid)
    API->>SVC: IAuthService.LoginAsync(dto)
    SVC->>DOM: IUserRepository.GetByUserNameAsync()
    DOM->>PER: IUserGateway.FindByUserNameAsync()
    PER-->>DOM: UserRecord → User
    DOM-->>SVC: User
    SVC->>SVC: Argon2id verify (constant time), lockout check, log attempt
    SVC->>DOM: IUserRepository.AddRefreshTokenAsync()
    SVC-->>API: AuthResult (access + refresh token)
    API-->>FE: AuthResponse
    FE->>FE: keep access token in memory, refresh token in secure storage
```

- Registration creates the user, the user's root folder record and the physical root directory `/data/files/{userId}`.
- Brute-force protection: rate limiting per IP + account lockout with backoff.
- Password policy: minimum 12 characters, checked against a common-password list.

### 4.4 Upload flow (layers)

```mermaid
sequenceDiagram
    participant FE as React PWA
    participant API as FileGrpcService
    participant SVC as FileService
    participant DOM as FileRepository
    participant PER as FileGateway (Persistence)
    participant STO as FileStorageGateway (Storage)

    FE->>API: StartUpload(folderId, name, size)
    API->>SVC: IFileService.StartUploadAsync(caller, dto)
    SVC->>SVC: authorize: folder belongs to caller · log
    SVC->>DOM: IFileRepository.StartUploadAsync()
    DOM->>DOM: rules: valid + unique name, quota
    DOM->>PER: ISessionGateway.CreateAsync()
    loop each chunk
        FE->>API: UploadChunk(sessionId, offset, bytes)
        API->>SVC: IFileService.UploadChunkAsync()
        SVC->>DOM: IFileRepository.AppendChunkAsync()
        DOM->>STO: IFileStorageGateway.WriteChunkAsync() (.uploads/{sessionId}.part)
    end
    FE->>API: CompleteUpload(sessionId, sha3)
    API->>SVC: IFileService.CompleteUploadAsync()
    SVC->>DOM: IFileRepository.CompleteUploadAsync()
    DOM->>STO: IFileStorageGateway.CommitFileAsync() (verify hash, atomic move to /data/files/{userId}/Documents/report.pdf)
    DOM->>PER: IFileGateway.AddAsync(FileItem)
    API-->>FE: FileItem
```

### 4.5 User isolation

1. The Service layer authorizes every request against the caller's id from the token. The client never sends a user id or a physical path.
2. Gateways always filter by `OwnerId`.
3. Physical storage is under `/data/files/{userId}/`. The Storage layer checks that every resolved path stays inside this folder (no `..`, no absolute paths, no symlinks).
4. Resources of other users return `NotFound`.
5. Integration tests check that user A cannot list, read, move, rename or delete anything of user B, including path traversal attempts such as `..` or `%2e%2e` in names.

---

## 5. Frontend architecture

```mermaid
flowchart TB
    subgraph PWA["React PWA (TypeScript, Vite)"]
        Pages["Pages<br/>Login · Register · Browser (folder view) · Settings"]
        Components["Components<br/>FolderTree · FileList · UploadDropzone · Breadcrumbs · ContextMenu"]
        State["State: TanStack Query (server state)<br/>AuthContext (session)"]
        ApiClient["gRPC clients<br/>generated from /proto (Connect-ES, gRPC-Web)"]
        AuthIc["Auth interceptor<br/>bearer token · auto refresh"]
        SW["Service worker + Web App Manifest<br/>(vite-plugin-pwa)"]
    end

    Pages --> Components
    Components --> State
    State --> ApiClient
    ApiClient --> AuthIc
    AuthIc -- "HTTPS gRPC-Web" --> Backend(["reverse proxy → nginx → backend"])
```

- **Mobile installable**: Web App Manifest (name, icons, `display: standalone`), service worker for caching the app shell, responsive layout (mobile first), touch gestures, upload from the camera / file picker.
- Optional later: wrap the PWA with Capacitor for app-store distribution.
- Features: login/logout, browse own folders with breadcrumbs, create/rename/move/delete folders and files, drag-and-drop and chunked upload with progress, download, search in the current folder.
- The access token is kept in memory only. The refresh token is in an `HttpOnly` cookie or secure storage.
- UI library: **MUI (Material UI)** with a custom blue theme (see below).

### 5.1 Blue layout & theme

The whole UI uses a blue design. All colors come from one theme file (`src/theme/theme.ts`, MUI `createTheme`), so components never hard-code colors.

| Token | Color | Used for |
|---|---|---|
| `primary.main` | `#1565C0` (blue 800) | App bar, primary buttons, active navigation item, links |
| `primary.dark` | `#0D47A1` (blue 900) | Side navigation background, hover on primary buttons |
| `primary.light` | `#42A5F5` (blue 400) | Upload progress bars, focus rings, selected icons |
| `secondary.main` | `#00B0FF` (light blue A400) | Floating "Upload / New folder" button, badges |
| `background.default` | `#E3F2FD` (blue 50) | Page background |
| `background.paper` | `#FFFFFF` with `#BBDEFB` (blue 100) borders | Cards, file list, dialogs |
| `action.selected` | `#BBDEFB` (blue 100) | Selected rows in the file list |
| `text.primary` | `#0A2540` (navy) | Text |
| Folder icons | `#1E88E5` (blue 600) | Folder icons in tree and list |
| File icons | `#64B5F6` (blue 300) | File icons |
| `error` / `warning` / `success` | red / amber / green (default MUI) | Kept non-blue so errors stay clearly visible |

```mermaid
flowchart TB
    subgraph Layout["App layout (blue)"]
        AppBar["AppBar – primary.main #1565C0<br/>logo · search · user menu"]
        subgraph Body[" "]
            Nav["Side nav / folder tree<br/>primary.dark #0D47A1<br/>(drawer on mobile)"]
            Main["Main area – background #E3F2FD<br/>Breadcrumbs · FileList (white cards, blue borders)<br/>drag & drop zone (dashed blue border)"]
        end
        Fab["FAB – secondary #00B0FF<br/>Upload · New folder"]
        BottomNav["Bottom navigation (mobile only) – primary.main"]
    end
    AppBar --> Body
    Main --> Fab
    Body --> BottomNav

    style AppBar fill:#1565C0,color:#fff
    style Nav fill:#0D47A1,color:#fff
    style Main fill:#E3F2FD,color:#0A2540
    style Fab fill:#00B0FF,color:#fff
    style BottomNav fill:#1565C0,color:#fff
```

- Login and register pages: blue gradient background (`#0D47A1` → `#42A5F5`) with a white card.
- Dark mode variant: navy background (`#0A1929`) with the same blue accents.
- PWA manifest: `theme_color: #1565C0`, `background_color: #E3F2FD`, blue app icon. On mobile the status bar is blue too.
- Accessibility: text/background combinations meet WCAG AA contrast (white text on `#1565C0` and `#0D47A1`).

---

## 6. Repository layout

```
EpicCloud/
├─ proto/                         # single unversioned gRPC contract
│  ├─ auth.proto
│  ├─ folders.proto
│  └─ files.proto
├─ backend/
│  ├─ EpicCloud.sln
│  ├─ Dockerfile
│  ├─ EpicCloud.Host/
│  ├─ EpicCloud.Api/
│  ├─ EpicCloud.Framework/
│  ├─ EpicCloud.Services/
│  ├─ EpicCloud.Domain.Contracts/
│  ├─ EpicCloud.Domain/
│  ├─ EpicCloud.Persistence/
│  ├─ EpicCloud.Storage/
│  ├─ EpicCloud.Crypto/
│  ├─ EpicCloud.ArchitectureTests/
│  ├─ EpicCloud.Domain.Tests/
│  ├─ EpicCloud.Services.Tests/
│  ├─ EpicCloud.Storage.Tests/
│  ├─ EpicCloud.Crypto.Tests/
│  └─ EpicCloud.IntegrationTests/
├─ frontend/
│  ├─ src/
│  │  ├─ gen/                     # generated from /proto (build step)
│  │  ├─ api/  components/  pages/  hooks/  state/
│  │  ├─ theme/theme.ts           # blue MUI theme (single source of colors)
│  ├─ public/manifest.webmanifest
│  ├─ nginx.conf
│  └─ Dockerfile
├─ docker-compose.yml             # production (behind the reverse proxy, PQ-TLS)
├─ docker-compose.dev.yml         # standalone local development (plain HTTP on localhost)
├─ secrets/                       # git-ignored, optional master_key (generated at startup when empty)
└─ plan.md
```

---

## 7. Implementation phases

| # | Phase | Deliverables |
|---|---|---|
| 1 | Solution skeleton | Repo layout, .NET projects with correct references, `EpicCloud.Framework` (service interfaces, DTOs, `EpicCloudException` hierarchy), Vite React app, Dockerfiles, `docker-compose.yml` + `docker-compose.dev.yml`, volumes, secret |
| 2 | Contract | `/proto` files, code generation for backend + frontend, `buf lint` in CI |
| 3 | Crypto | `EpicCloud.Crypto`: master key provider (secret → stored file → generate), Argon2id password hashing, HKDF key derivation, HMAC-SHA-512 tokens + unit tests |
| 4 | Domain | Entities, value objects, rules (incl. file/folder name validation), repository + gateway interfaces, repositories + unit tests |
| 5 | Persistence | DbContext (SQLite), records, mappers, gateways, migrations |
| 6 | Storage | File storage gateway with real names in plain files, path traversal guard, temp file + atomic move |
| 7 | Services | Auth, folder, file services with logging + authorization + unit tests |
| 8 | gRPC-API | gRPC services, interceptors, gRPC-Web, error mapping, rate limiting |
| 9 | Frontend | Blue MUI theme + layout, auth pages, folder browser, upload/download, PWA manifest + service worker |
| 10 | Hardening | Architecture tests, isolation + path traversal tests, reverse proxy checklist (PQ-TLS, body size, buffering, forwarded headers), security headers, health checks, backup notes |
| 11 | *(later)* Encryption at rest | SQLCipher (AES-256) for the database in Persistence; ML-KEM-1024 + AES-256-GCM encryption of stored files in Storage; migration of existing data |

### Implementation status

| Phases | Status | Notes |
|---|---|---|
| 1 Skeleton | Done | Solution, projects, `EpicCloud.Host` composition root, Vite React skeleton, Dockerfiles, `docker-compose.yml` + `docker-compose.dev.yml`. Create an (empty) `secrets/master_key` file before `docker compose up`: an empty secret makes the backend generate and store a key |
| 2 Contract | Done | `/proto` (`common`, `auth`, `folders`, `files`), `buf.yaml` (BASIC lint). Backend generates server + client code through `Grpc.Tools`; the frontend generation is part of phase 9 |
| 3-8 Backend | Done | Crypto, Domain (+ `Domain.Contracts` with entities/value objects/gateway and repository interfaces), Persistence (initial migration), Storage, Services (logging decorators), Api (interceptors, rate limiting, gRPC-Web) |
| 9 Frontend | Open | Frontend features (blue MUI theme, auth pages, folder browser, upload/download, PWA); owned by the frontend work stream |
| 10 Hardening | Done | `SecurityHeadersMiddleware` (CSP, nosniff, DENY, Referrer/Permissions-Policy, COOP, no-store, HSTS when `RequireHttps`), no `Server` header, `/health` + `/health/ready` (database + storage writable), `dotnet EpicCloud.Host.dll --healthcheck`, hardened compose (read-only, `cap_drop: ALL`, non-root backend), nginx headers/caching/gzip, architecture tests (Framework contracts, composition root, service interface isolation), integration tests for user isolation, path traversal, rate limit, lockout, tokens, headers, health and master key startup |

Docs: [reverse proxy checklist](docs/reverse-proxy-checklist.md) (PQ-TLS, nginx/Caddy/Traefik examples, verification), [backup and restore](docs/backup-and-restore.md), [operations](docs/operations.md) (compose, secrets, health, upgrade).

Design decisions made during implementation:
- Entities, value objects, gateway and repository **interfaces** live in `EpicCloud.Domain.Contracts`; `EpicCloud.Domain` holds the repository implementations and rules. Both are covered to 100% by `EpicCloud.Domain.Tests`.
- Every mutation runs the database change inside an `ITransactionGateway` transaction and commits only after the disk step succeeded.
- The `Transport:RequireHttps` setting is enforced by `RequireHttpsMiddleware` in the Host (`X-Forwarded-Proto`); `/health` and `/health/ready` are exempt.
- `Api` generates gRPC client code as well as server code so integration tests can reuse it; `EpicCloud.IntegrationTests` runs the real Host with temp volumes.
- A download stream starts with a metadata-only `FileChunk` (name, size, content type), followed by data chunks.

## 8. Testing strategy

- **Architecture tests**: layer references and "only interfaces cross boundaries".
- **Unit tests**: Domain rules (name validation, move into own subtree), Services (authorization + logging, mocked repositories), Crypto (hashing, key derivation, token validation, master key provider: secret wins, empty secret → stored key, nothing → generated and persisted, invalid secret → startup error).
- **Storage tests**: real temp directory; create/rename/move/delete keep disk and names correct; paths outside the user root are rejected.
- **Integration tests**: `WebApplicationFactory` + temp volumes, full gRPC flows, database and disk stay in sync, user isolation tests.
- **Frontend**: Vitest + React Testing Library; Playwright E2E against `docker compose up`.

## 9. Open points / assumptions

- Database: SQLite (confirmed), **not encrypted for now**.
- **Stored files are not encrypted for now** and keep the real file and folder names of the user.
- Encryption at rest (database + files) is planned for a later phase (phase 11) and only changes the Persistence and Storage layers.
- Files added directly to the volume (outside the app) are not visible in the app, because the database is the index. A "rescan" admin job can be added later.
- No file sharing between users (by design each user only sees their own root folder).
- Default quota per user is configurable (e.g. 10 GB).
- HTTPS and certificates are handled by the existing reverse proxy, not by this project. For quantum-resistant transport the proxy must support X25519MLKEM768 (needs e.g. OpenSSL 3.5+); current Chrome, Edge and Firefox support it. Local development has quantum-resistant transport **disabled** and runs on plain `http://localhost:8080` (see "Environments" in §1).
