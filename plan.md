# EpicCloud â€“ Project Plan & Architecture

EpicCloud is a self-hosted file storage application, similar to Dropbox or FileCloud.
Each user has a private **root folder** and can only see and manage their own files and folders.

| Aspect | Choice |
|---|---|
| Frontend | TypeScript + React (Vite), **blue theme**, installable on mobile as a **PWA** |
| Backend | C# / .NET 10, ASP.NET Core gRPC |
| Communication | gRPC (gRPC-Web from the browser), **one unversioned `.proto` contract** |
| Database | **SQLite** file (not encrypted) via Entity Framework Core, stored in a Docker volume (NFS-backed in production) |
| File storage | Plain files with the **real file and folder names** of the user in a Docker volume (NFS-backed in production; file encryption is postponed) |
| Encryption | Post-quantum: TLS 1.3 with hybrid ML-KEM key exchange in transit, Argon2id for passwords, HMAC-SHA-512 tokens. Data at rest (database + files) is **not encrypted** for now |
| Authentication | Username + password |
| Deployment | Docker Compose for local use; Docker Swarm for production |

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
            Nginx["nginx (plain HTTP :8080)<br/>serves React PWA<br/>proxies /grpc â†’ backend"]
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
    RP -- "cloud.epicsoft.nl :8080" --> Nginx
    RP -- "backend.cloud.epicsoft.nl :8081 (direct API)" --> Api
    Nginx -- "HTTP gRPC-Web (internal docker network)" --> Api
    Api --- VolDb
    Api --- VolFiles
    Api --- VolKeys
    Secret -.-> Api
```

- **HTTPS is done by the existing reverse proxy.** The containers do not handle TLS and have no certificates.
- The frontend is published on host port `8080`; the backend is published on host port `8081` for the
  `backend.cloud.epicsoft.nl` route. Both ports must be restricted to the external reverse proxy by the host firewall.
- Browser app traffic uses `cloud.epicsoft.nl`; its `/grpc/` requests still pass through the frontend container to the backend.
- All volumes are mounted **only in the backend container**.
- The master key comes from an optional docker secret. If the secret is missing or empty, the backend **generates one at startup** and stores it in the `epiccloud-keys` volume (see Â§4.2). It is never stored in an image or the repository.

### Reverse proxy requirements

| Requirement | Why |
|---|---|
| TLS 1.3, preferably with hybrid key exchange **X25519MLKEM768** (e.g. nginx/HAProxy with OpenSSL 3.5+, Caddy 2.10+, Traefik on Go 1.24+) | This is where the quantum-resistant transport encryption now happens |
| Valid certificate | The PWA (service worker, "install on phone") only works over HTTPS |
| Upload body size â‰¥ chunk size (e.g. 8 MB) and long timeouts | Chunked uploads and long downloads |
| Response buffering off for `/grpc` | Server-streaming downloads must stream |
| Sets `X-Forwarded-For` / `X-Forwarded-Proto` | Correct client IP for login rate limiting and logging |
| Frontend port `8080` not reachable from the internet, only from the proxy | Traffic behind the proxy is unencrypted |

> **Double encryption?** Re-encrypting between the proxy and the containers works fine (it only costs a little CPU and
> certificate management), but it is not needed when the proxy and docker host are on the same machine or a trusted
> network. If the proxy runs on **another machine** over an untrusted network, enable TLS on the frontend nginx as well.

### docker-compose services (outline)

| Service | Image | Ports | Volumes / secrets |
|---|---|---|---|
| `frontend` | `epiccloud-frontend` (multi-stage: node build â†’ nginx) | `8080:8080` (Swarm host mode; firewall to proxy) | â€“ |
| `backend` | `epiccloud-backend` (multi-stage: dotnet sdk â†’ aspnet runtime) | `8081:8080` (Swarm host mode; firewall to proxy) | `epiccloud-db`, `epiccloud-files`, `epiccloud-keys`, optional secret `master_key` |

### Environments: production vs. local development

The **quantum-resistant transport stays in production**. For local development it is **disabled** to make testing easier.

```mermaid
flowchart LR
    subgraph Prod["Production (docker-compose-prod.yml, Docker Swarm)"]
        PB["Browser / phone"] -- "HTTPS Â· TLS 1.3 Â· X25519MLKEM768" --> PRP["Reverse proxy"]
        PRP -- "cloud.epicsoft.nl :8080" --> PFE["frontend"] -- "HTTP /grpc/" --> PBE["backend"]
        PRP -- "backend.cloud.epicsoft.nl :8081" --> PBE
    end
    subgraph Dev["Local development (docker-compose.dev.yml)"]
        DB["Browser on dev machine"] -- "plain HTTP<br/>http://localhost:8080" --> DFE["frontend :8080"] -- "HTTP" --> DBE["backend"]
    end
```

| Setting | Production | Local development |
|---|---|---|
| Compose files | `docker-compose-prod.yml` (Docker Swarm stack) | `docker-compose.dev.yml` (`docker compose -f docker-compose.dev.yml up --build`) |
| `ASPNETCORE_ENVIRONMENT` | `Production` | `Development` |
| Transport | HTTPS with PQ hybrid TLS via the reverse proxy | Plain HTTP on `localhost`, no proxy, no certificates |
| `Transport:RequireHttps` (backend) | `true` â€“ requests whose `X-Forwarded-Proto` is not `https` are rejected | `false` |
| Published ports | frontend `8080`, backend `8081`, restricted to the proxy by the host firewall (Swarm host mode) | `localhost:8080` (directly in the browser) |
| HSTS / `Secure` cookies | on | off |
| Master key | docker secret or generated | generated automatically (empty secret) |
| Extra dev tools | â€“ | gRPC reflection, detailed gRPC errors, Vite dev server with hot reload (`npm run dev`, proxies `/grpc` to the backend) |

- The PWA still works on `http://localhost`, because browsers treat localhost as a secure context.
- To test the installable app on a **real phone** during development, use a tunnel with HTTPS (e.g. a dev tunnel) or a test setup with the reverse proxy. A phone cannot use `localhost` of the dev machine.
- Development mode must never be used on a public server: the startup logs a clear warning when `Transport:RequireHttps` is `false`.

> **Database:** plain **SQLite** (not encrypted) through EF Core (`Microsoft.EntityFrameworkCore.Sqlite`). The database file lives in the `epiccloud-db`
> volume of the backend. Because Persistence is behind gateway interfaces, the provider can be swapped later without
> changes to the other layers.

---

## 2. gRPC contract â€“ "no version"

- A single folder `/proto` at the repository root contains the `.proto` files. It is the **only** source of truth.
- The package name has **no version suffix** (`package epiccloud;`, not `epiccloud.v1`).
- Both sides generate code from the same files at build time:
  - Backend: `Grpc.Tools` (`<Protobuf Include="../../proto/*.proto" GrpcServices="Server" />`).
  - Frontend: `@bufbuild/protoc-gen-es` + Connect-ES (gRPC-Web transport).
- Frontend and backend are built from the same commit and deployed together: Compose builds locally, while production
  pushes both images to the registry before deploying the Swarm stack. So there is always exactly one contract version,
  and both sides use it.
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
  rpc GetCurrentUser (Empty) returns (CurrentUser);              // phase 11
}

service AdminService {                                           // phase 11, localhost only
  rpc ListUsers (Empty) returns (UserList);
  rpc SetStorageAccess (SetStorageAccessRequest) returns (UserSummary);
  rpc DeleteUser (DeleteUserRequest) returns (Empty);
}

service FolderService {
  rpc GetRoot (Empty) returns (Folder);
  rpc ListFolder (ListFolderRequest) returns (FolderContent);
  rpc CreateFolder (CreateFolderRequest) returns (Folder);
  rpc EnsureFolderPath (EnsureFolderPathRequest) returns (Folder); // phase 12, folder upload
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
> Uploads therefore use a chunked unary protocol (`StartUpload` â†’ `UploadChunk`* â†’ `CompleteUpload`), and downloads use server streaming.

Ids in the contract are opaque GUIDs. The client never sends physical paths.

---

## 3. Backend architecture

### 3.1 Layers and allowed communication

```mermaid
flowchart TB
    Client(["Frontend (gRPC-Web)"])

    subgraph ApiLayer["gRPC-API layer â€“ EpicCloud.Api"]
        GrpcSvc["AuthGrpcService<br/>FolderGrpcService<br/>FileGrpcService"]
        Interceptors["Interceptors: exception mapping,<br/>token â†’ caller identity"]
    end

    subgraph ServiceLayer["Service layer â€“ EpicCloud.Services"]
        ISvc[["IAuthService Â· IFolderService Â· IFileService<br/>(EpicCloud.Framework)"]]
        SvcImpl["Service implementations<br/>logging Â· authorization checks Â· validation"]
    end

    subgraph DomainLayer["Domain layer â€“ EpicCloud.Domain"]
        IRepo[["IUserRepository Â· IFolderRepository Â· IFileRepository<br/>(EpicCloud.Domain.Contracts)"]]
        Entities["Domain entities & rules<br/>User Â· Folder Â· FileItem Â· UploadSession"]
        IGateway[["IUserGateway Â· IFolderGateway Â· IFileGateway<br/>ISessionGateway Â· IFileStorageGateway<br/>(EpicCloud.Domain.Contracts)"]]
    end

    subgraph PersistenceLayer["Persistence layer â€“ EpicCloud.Persistence"]
        PGw["Gateway implementations"]
        EF["EF Core DbContext<br/>persistence entities + mappers"]
    end

    subgraph StorageLayer["Storage layer â€“ EpicCloud.Storage"]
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
| Persistence | Database (EF Core) | â€“ | Services, gRPC-API |
| Storage | File system volume | â€“ | Services, gRPC-API, Persistence |

Rules:

1. **Only interfaces cross a layer boundary.** No layer gets a concrete class from another layer. Everything is wired via dependency injection.
2. **Domain entities â‰  persistence entities.** `Domain.User` is mapped to/from `Persistence.UserRecord` inside the Persistence layer. EF Core attributes and navigation properties never leak into the Domain.
3. **Gateways are defined by the Domain** (dependency inversion) and implemented by Persistence and Storage.
4. **Repositories are defined in Domain contracts** and are the only entry point for the Service layer into the Domain.
5. Data passed across boundaries uses layer-specific types: protobuf messages (API) â†’ service DTOs (Framework) â†’ domain entities / value objects (Domain) â†’ persistence records (Persistence).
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
- Maps protobuf messages â†” service DTOs.
- Interceptor reads the bearer token and builds an `ICallerContext` (user id, roles) for the Service layer. It does **not** make authorization decisions.
- Maps `EpicCloudException` subtypes (from `EpicCloud.Framework`) to gRPC status codes: `NotFoundException` â†’ `NotFound`, `ValidationException` â†’ `InvalidArgument`, `UnauthenticatedException` â†’ `Unauthenticated`, `PermissionDeniedException` â†’ `PermissionDenied`, `ConflictException` â†’ `AlreadyExists`, `QuotaExceededException` â†’ `ResourceExhausted`, anything else â†’ `Internal` (details only logged, not returned).
- Enables gRPC-Web (`app.UseGrpcWeb()`), request size limits and rate limiting for `Login`.

**Service layer (`EpicCloud.Services`)**
- Use cases: register, login, list/create/rename/move/delete folders and files, upload/download, folder upload (`EnsureFolderPath`), admin user management (Â§10).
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
- Mappers: record â†” domain entity.
- Gateway implementations: `UserGateway`, `FolderGateway`, `FileGateway`, `SessionGateway`.
- EF Core migrations, applied at startup.
- The database is the metadata index (ids, owner, sizes, hashes, dates). The real files and folders are on disk.

**Storage layer (`EpicCloud.Storage`)**
- Implements `IFileStorageGateway`: `CreateUserRootAsync`, `CreateFolderAsync`, `RenameFolderAsync`, `MoveFolderAsync`, `DeleteFolderAsync`, `WriteChunkAsync`, `CommitFileAsync`, `OpenReadAsync`, `RenameFileAsync`, `MoveFileAsync`, `DeleteFileAsync`.
- Physical layout mirrors the user's tree with the **real names**, **not encrypted**:

  ```
  /data/files/
  â”œâ”€ {userIdA}/                 # root folder of user A
  â”‚  â”œâ”€ Documents/
  â”‚  â”‚  â””â”€ Invoice 2026.pdf
  â”‚  â””â”€ Photos/
  â”‚     â””â”€ Holiday/
  â”‚        â””â”€ beach.jpg
  â”œâ”€ {userIdB}/                 # root folder of user B
  â””â”€ .uploads/                  # temporary upload chunks (per session)
  ```

- The user root directory is named after the user **id** (GUID), not the username, so a username change does not move data.
- The gateway receives a domain path (user id + list of folder names) and builds the physical path itself.
- **Path traversal protection** (very important now that real names are used): names are validated in the Domain, and the Storage layer again resolves the full path (`Path.GetFullPath`) and rejects any path that is not inside `/data/files/{userId}/`. Symlinks are not followed.
- Uploads are written to `/data/files/.uploads/{sessionId}.part` first and moved to the final path with an atomic rename on commit.
- Encryption of stored files is **postponed** (see Â§9). The gateway interface stays the same, so encryption can be added later inside the Storage layer only.

### 3.4 Domain model

```mermaid
classDiagram
    class User {
        Guid Id
        UserName UserName
        PasswordHash PasswordHash
        Guid? RootFolderId
        long QuotaBytes
        UserRole Role
        bool StorageApproved
        bool MustChangePassword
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

`UserRole` is `User` or `Admin`. `StorageApproved` and `MustChangePassword` are added in phase 11 (see Â§10). The admin account has no root folder (`RootFolderId` is `null`).

---

## 4. Security & quantum-resistant encryption

### 4.1 Algorithms

| Purpose | Algorithm | Why it is quantum resistant |
|---|---|---|
| Transport (browser â†” reverse proxy) | **Production:** TLS 1.3 with hybrid key exchange **X25519MLKEM768**, done by the existing reverse proxy. **Local development:** disabled (plain HTTP on localhost) | ML-KEM (FIPS 203) resists Shor's algorithm; the hybrid keeps classic security too |
| Database file | **Not encrypted for now** (plain SQLite) | See Â§9 â€“ planned for later |
| Key derivation | **HKDF-SHA3-512** (token signing key derived from the master key) | Hash-based, quantum resistant |
| Password hashing | **Argon2id** (memory-hard, per-user salt) | Hash-based, no public-key math |
| Tokens | HMAC-SHA-512 signed access tokens (15 min) + opaque refresh tokens (stored as SHA3-256 hash) | Symmetric / hash-based |
| Integrity | SHA3-256 content hash per file | Hash-based |
| Stored files | **Not encrypted for now** (real names, plain content) | See Â§9 â€“ planned for later |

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
    Save["Write /data/keys/master.key<br/>atomic write Â· chmod 600<br/>log WARNING 'master key generated' (never the key itself)"]
    Validate{"Key is 32 bytes<br/>(Base64)?"}
    Fail(["Stop startup with clear error"])
    Ready(["Derive token key Â· start serving"])

    Start --> Secret
    Secret -- yes --> UseSecret --> Validate
    Secret -- no --> File
    File -- yes --> UseFile --> Validate
    File -- no --> Gen --> Save --> Validate
    Validate -- yes --> Ready
    Validate -- no --> Fail
```

- Order of precedence: **docker secret** â†’ **stored key in `epiccloud-keys` volume** â†’ **generate new key**.
- The generated key is saved so it stays the same after a restart or container rebuild. Otherwise all login tokens would become invalid on every start.
- A secret that exists but is invalid (wrong length or not Base64) stops startup. It is not silently replaced.
- If a secret is configured later, it takes precedence over the stored key. Users then have to log in again, because existing tokens were signed with the old key.
- If the `epiccloud-keys` volume is deleted, a new key is generated and users have to log in again. No data is lost, because the database and files are not encrypted with this key.
- Implemented as `MasterKeyProvider` in `EpicCloud.Crypto` (interface `IMasterKeyProvider` in `EpicCloud.Framework`) and run by `EpicCloud.Host` before the gRPC endpoints start.
- When encryption at rest is added (phase 13), the key becomes critical. The `epiccloud-keys` volume must then be backed up separately from the data volumes.

- Passwords are only stored as Argon2id hashes and refresh tokens only as SHA3-256 hashes, so they are safe even though the database is not encrypted.
- The database and the file volume are **not** encrypted for now: anyone with access to the host or the volumes can read the metadata and the files. Protect the host (disk encryption, access rights) until encryption at rest is added.
- Future encryption at rest (Â§9): SQLCipher (AES-256) for the database and ML-KEM-1024 + AES-256-GCM envelope encryption for files. Both are added inside Persistence and Storage only, behind the existing gateway interfaces.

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
    PER-->>DOM: UserRecord â†’ User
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
    SVC->>SVC: authorize: folder belongs to caller Â· log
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
        Pages["Pages<br/>Login Â· Register Â· Browser (folder view) Â· Settings"]
        Components["Components<br/>FolderTree Â· FileList Â· UploadDropzone Â· Breadcrumbs Â· ContextMenu"]
        State["State: TanStack Query (server state)<br/>AuthContext (session)"]
        ApiClient["gRPC clients<br/>generated from /proto (Connect-ES, gRPC-Web)"]
        AuthIc["Auth interceptor<br/>bearer token Â· auto refresh"]
        SW["Service worker + Web App Manifest<br/>(vite-plugin-pwa)"]
    end

    Pages --> Components
    Components --> State
    State --> ApiClient
    ApiClient --> AuthIc
    AuthIc -- "HTTPS gRPC-Web" --> Backend(["reverse proxy â†’ nginx â†’ backend"])
```

- **Mobile installable**: Web App Manifest (name, icons, `display: standalone`), service worker for caching the app shell, responsive layout (mobile first), touch gestures, upload from the camera / file picker.
- Optional later: wrap the PWA with Capacitor for app-store distribution.
- Features: login/logout, browse own folders with breadcrumbs, create/rename/move/delete folders and files, drag-and-drop and chunked upload with progress, **folder upload** (phase 12, Â§11), download, search in the current folder.
- Admin pages (phase 11, Â§10) are only offered when the app is opened on `localhost`.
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
        AppBar["AppBar â€“ primary.main #1565C0<br/>logo Â· search Â· user menu"]
        subgraph Body[" "]
            Nav["Side nav / folder tree<br/>primary.dark #0D47A1<br/>(drawer on mobile)"]
            Main["Main area â€“ background #E3F2FD<br/>Breadcrumbs Â· FileList (white cards, blue borders)<br/>drag & drop zone (dashed blue border)"]
        end
        Fab["FAB â€“ secondary #00B0FF<br/>Upload Â· New folder"]
        BottomNav["Bottom navigation (mobile only) â€“ primary.main"]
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

- Login and register pages: blue gradient background (`#0D47A1` â†’ `#42A5F5`) with a white card.
- Dark mode variant: navy background (`#0A1929`) with the same blue accents.
- PWA manifest: `theme_color: #1565C0`, `background_color: #E3F2FD`, blue app icon. On mobile the status bar is blue too.
- Accessibility: text/background combinations meet WCAG AA contrast (white text on `#1565C0` and `#0D47A1`).

---

## 6. Repository layout

```
EpicCloud/
â”œâ”€ proto/                         # single unversioned gRPC contract
â”‚  â”œâ”€ auth.proto
â”‚  â”œâ”€ folders.proto
â”‚  â””â”€ files.proto
â”œâ”€ backend/
â”‚  â”œâ”€ EpicCloud.sln
â”‚  â”œâ”€ Dockerfile
â”‚  â”œâ”€ EpicCloud.Host/
â”‚  â”œâ”€ EpicCloud.Api/
â”‚  â”œâ”€ EpicCloud.Framework/
â”‚  â”œâ”€ EpicCloud.Services/
â”‚  â”œâ”€ EpicCloud.Domain.Contracts/
â”‚  â”œâ”€ EpicCloud.Domain/
â”‚  â”œâ”€ EpicCloud.Persistence/
â”‚  â”œâ”€ EpicCloud.Storage/
â”‚  â”œâ”€ EpicCloud.Crypto/
â”‚  â”œâ”€ EpicCloud.ArchitectureTests/
â”‚  â”œâ”€ EpicCloud.Domain.Tests/
â”‚  â”œâ”€ EpicCloud.Services.Tests/
â”‚  â”œâ”€ EpicCloud.Storage.Tests/
â”‚  â”œâ”€ EpicCloud.Crypto.Tests/
â”‚  â””â”€ EpicCloud.IntegrationTests/
â”œâ”€ frontend/
â”‚  â”œâ”€ src/
â”‚  â”‚  â”œâ”€ gen/                     # generated from /proto (build step)
â”‚  â”‚  â”œâ”€ api/  components/  pages/  hooks/  state/
â”‚  â”‚  â”œâ”€ theme/theme.ts           # blue MUI theme (single source of colors)
â”‚  â”œâ”€ public/manifest.webmanifest
â”‚  â”œâ”€ nginx.conf
â”‚  â””â”€ Dockerfile
â”œâ”€ docker-compose.yml             # local Compose production (behind the reverse proxy, PQ-TLS)
â”œâ”€ docker-compose-prod.yml        # production Docker Swarm stack (NFS volumes)
â”œâ”€ docker-compose.dev.yml         # standalone local development (plain HTTP on localhost)
â”œâ”€ secrets/                       # git-ignored, optional master_key (generated at startup when empty)
â””â”€ plan.md
```

---

## 7. Implementation phases

| # | Phase | Deliverables |
|---|---|---|
| 1 | Solution skeleton | Repo layout, .NET projects with correct references, `EpicCloud.Framework` (service interfaces, DTOs, `EpicCloudException` hierarchy), Vite React app, Dockerfiles, `docker-compose.yml` + `docker-compose.dev.yml`, volumes, secret |
| 2 | Contract | `/proto` files, code generation for backend + frontend, `buf lint` in CI |
| 3 | Crypto | `EpicCloud.Crypto`: master key provider (secret â†’ stored file â†’ generate), Argon2id password hashing, HKDF key derivation, HMAC-SHA-512 tokens + unit tests |
| 4 | Domain | Entities, value objects, rules (incl. file/folder name validation), repository + gateway interfaces, repositories + unit tests |
| 5 | Persistence | DbContext (SQLite), records, mappers, gateways, migrations |
| 6 | Storage | File storage gateway with real names in plain files, path traversal guard, temp file + atomic move |
| 7 | Services | Auth, folder, file services with logging + authorization + unit tests |
| 8 | gRPC-API | gRPC services, interceptors, gRPC-Web, error mapping, rate limiting |
| 9 | Frontend | Blue MUI theme + layout, auth pages, folder browser, upload/download, PWA manifest + service worker |
| 10 | Hardening | Architecture tests, isolation + path traversal tests, reverse proxy checklist (PQ-TLS, body size, buffering, forwarded headers), security headers, health checks, backup notes |
| 11 | Admin user | Seeded `admin` account (first password `admin`, must be changed at first login), admin login **only on localhost**, `AdminService` (list users, grant/revoke storage access, remove users), `StorageApproved` flag (default **off** for new users: no uploads/folder creation until an admin approves), admin pages in the frontend. See Â§10 |
| 12 | Folder upload & folder creation | Upload whole folders (folder picker + drag & drop) with the nested structure, empty sub folders and overall progress; `EnsureFolderPath` get-or-create RPC; "New folder" action everywhere in the browser (FAB, context menu, toolbar). See Â§11 |
| 13 | *(later)* Encryption at rest | SQLCipher (AES-256) for the database in Persistence; ML-KEM-1024 + AES-256-GCM encryption of stored files in Storage; migration of existing data |

### Implementation status

| Phases | Status | Notes |
|---|---|---|
| 1 Skeleton | Done | Solution, projects, `EpicCloud.Host` composition root, Vite React skeleton, Dockerfiles, `docker-compose.yml` + `docker-compose.dev.yml`. Create an (empty) `secrets/master_key` file before `docker compose up`: an empty secret makes the backend generate and store a key |
| 2 Contract | Done | `/proto` (`common`, `auth`, `folders`, `files`), `buf.yaml` (BASIC lint). Backend generates server + client code through `Grpc.Tools`; the frontend generation is part of phase 9 |
| 3-8 Backend | Done | Crypto, Domain (+ `Domain.Contracts` with entities/value objects/gateway and repository interfaces), Persistence (initial migration), Storage, Services (logging decorators), Api (interceptors, rate limiting, gRPC-Web) |
| 9 Frontend | Open | Frontend features (blue MUI theme, auth pages, folder browser, upload/download, PWA); owned by the frontend work stream |
| 10 Hardening | Done | `SecurityHeadersMiddleware` (CSP, nosniff, DENY, Referrer/Permissions-Policy, COOP, no-store, HSTS when `RequireHttps`), no `Server` header, `/health` + `/health/ready` (database + storage writable), `dotnet EpicCloud.Host.dll --healthcheck`, hardened compose (read-only, `cap_drop: ALL`, non-root backend), nginx headers/caching/gzip, architecture tests (Framework contracts, composition root, service interface isolation), integration tests for user isolation, path traversal, rate limit, lockout, tokens, headers, health and master key startup |
| 11 Admin user | Done | Backend + contract + docs done: `admin.proto`, `UserRole`/`GetCurrentUser`/extra `AuthResponse` fields, `AdminService`, `AdminSeeder`, `--reset-admin-password`, local-only admin (`LocalRequestDetector`, `Admin:LocalHosts`), `StorageApproved` rule in the Domain, user removal with disk cleanup, migration `AdminAndStorageApproval`. Frontend done: `AdminPage` (`/admin`), forced `ChangePasswordPage`, approval banner + disabled actions, admin redirect, local-host hint. See Â§10.8 and Â§10.9 |
| 12 Folder upload & folder creation | Done | Backend + contract done: `EnsureFolderPath` (get-or-create, limits, rollback), approval check on `CreateFolder`. Frontend done: "New folder" everywhere, folder upload (picker + drag & drop), pre-check/conflict dialogs, upload panel. Open: quota pre-check has no data source yet and no Playwright E2E. See Â§11.6 and Â§11.7 |
| 13 Encryption at rest | Later | â€“ |

Docs: [reverse proxy checklist](docs/reverse-proxy-checklist.md) (PQ-TLS, nginx/Caddy/Traefik examples, verification), [backup and restore](docs/backup-and-restore.md), [operations](docs/operations.md) (compose, secrets, health, upgrade).

Design decisions made during implementation:
- Entities, value objects, gateway and repository **interfaces** live in `EpicCloud.Domain.Contracts`; `EpicCloud.Domain` holds the repository implementations and rules. Both are covered to 100% by `EpicCloud.Domain.Tests`.
- Every mutation runs the database change inside an `ITransactionGateway` transaction and commits only after the disk step succeeded.
- The `Transport:RequireHttps` setting is enforced by `RequireHttpsMiddleware` in the Host (`X-Forwarded-Proto`); `/health` and `/health/ready` are exempt.
- `Api` generates gRPC client code as well as server code so integration tests can reuse it; `EpicCloud.IntegrationTests` runs the real Host with temp volumes.
- A download stream starts with a metadata-only `FileChunk` (name, size, content type), followed by data chunks.

## 8. Testing strategy

- **Architecture tests**: layer references and "only interfaces cross boundaries".
- **Unit tests**: Domain rules (name validation, move into own subtree), Services (authorization + logging, mocked repositories), Crypto (hashing, key derivation, token validation, master key provider: secret wins, empty secret â†’ stored key, nothing â†’ generated and persisted, invalid secret â†’ startup error).
- **Storage tests**: real temp directory; create/rename/move/delete keep disk and names correct; paths outside the user root are rejected.
- **Integration tests**: `WebApplicationFactory` + temp volumes, full gRPC flows, database and disk stay in sync, user isolation tests.
- **Frontend**: Vitest + React Testing Library; Playwright E2E against `docker compose up`.

## 9. Open points / assumptions

- Database: SQLite (confirmed), **not encrypted for now**.
- **Stored files are not encrypted for now** and keep the real file and folder names of the user.
- Encryption at rest (database + files) is planned for a later phase (phase 13) and only changes the Persistence and Storage layers.
- Files added directly to the volume (outside the app) are not visible in the app, because the database is the index. A "rescan" admin job can be added later.
- No file sharing between users (by design each user only sees their own root folder).
- Default quota per user is configurable (e.g. 10 GB).
- HTTPS and certificates are handled by the existing reverse proxy, not by this project. For quantum-resistant transport the proxy must support X25519MLKEM768 (needs e.g. OpenSSL 3.5+); current Chrome, Edge and Firefox support it. Local development has quantum-resistant transport **disabled** and runs on plain `http://localhost:8080` (see "Environments" in Â§1).

---

## 10. Admin user (phase 11)

One built-in **admin** account manages users. The admin is a management account only: it has **no root folder**, cannot store files and **cannot see the files of users** (user privacy stays intact).

### 10.1 Rules

| Rule | Detail |
|---|---|
| First start | If no user with role `Admin` exists, `AdminSeeder` (run by the Host at startup, after migrations) creates user `admin` with password **`admin`** (Argon2id hash) and `MustChangePassword = true`. A WARNING is logged on every start while the default password is still active (never the password itself). |
| Default password | The default password does not meet the password policy, so it must be changed at the first login. Until then every call of the admin except `ChangePassword`, `GetCurrentUser`, `RefreshToken` and `Logout` returns `PermissionDenied` (`ADMIN_PASSWORD_CHANGE_REQUIRED`). The new password follows the normal policy (min. 12 characters, not a common password). |
| Localhost only | The admin can **only log in from localhost**, never through the public domain (see Â§10.2). A remote login attempt for `admin` returns the same `Unauthenticated` "invalid credentials" error as a wrong password, so the remote side cannot tell that the account exists. Remote attempts are rejected **before** password verification and do not count towards the admin lockout (no remote lock-out of the admin). |
| Every admin call | Not only `Login`: `RefreshToken` and every `AdminService` call also require role `Admin` **and** a local request. An admin token used from a non-local request is rejected with `Unauthenticated`. |
| Reserved name | `Register` rejects the user name `admin` (case-insensitive) with `AlreadyExists`/`Conflict` like any taken name. |
| Admin cannot be removed | `DeleteUser` on the admin account (or on oneself) returns `PermissionDenied`. Exactly one admin exists. |
| Forgotten admin password | `dotnet EpicCloud.Host.dll --reset-admin-password` (run inside the backend container) resets the password to `admin` with `MustChangePassword = true` and revokes all admin refresh tokens. Documented in `docs/operations.md`. |
| Audit log | Every admin action is logged (admin id, action, target user id, result). Never passwords, tokens or file names/contents. |

### 10.2 "Localhost" detection

The decision is made in the **Service layer** (authorization), based on facts that the **Api layer** collects into `ICallerContext` (`Role`, `IsLocalRequest`). `ICallerContext` is also built for anonymous calls such as `Login`.

`LocalRequestDetector` (Api/Security, interface `ILocalRequestDetector`) returns `true` only when **all** checks pass:

1. The `Host` header (forwarded unchanged by nginx as `$host`) is `localhost`, `127.0.0.1` or `[::1]` (any port). Configurable list `Admin:LocalHosts`, default exactly these three.
2. Every address in `X-Forwarded-For` (if present) is a loopback address. The reverse proxy always appends the real client IP, so a request from the internet with a forged `Host: localhost` is still rejected.
3. `X-Forwarded-Host`, if present, also matches rule 1.

Consequences:

- In production the admin opens `http://localhost:8080` **on the docker host** (the frontend port is bound to `127.0.0.1`), or uses an SSH tunnel (`ssh -L 8080:127.0.0.1:8080 server`), which is local for the server too.
- In development `http://localhost:8080` / the Vite dev server works directly.
- `docs/reverse-proxy-checklist.md` gets two extra requirements: the proxy must **append** `X-Forwarded-For` (never pass a client value through unchanged), and must only route the configured public domain(s) to EpicCloud (no default server that forwards `Host: localhost`).
- Integration tests: admin login succeeds with `Host: localhost`; fails with the public domain; fails with `Host: localhost` + a non-loopback `X-Forwarded-For`; an admin token is rejected from a non-local request.

```mermaid
flowchart TB
    Req(["Login(admin, password)"])
    Local{"ICallerContext.IsLocalRequest?<br/>(Host + X-Forwarded-For loopback)"}
    Deny(["Unauthenticated 'invalid credentials'<br/>(no password check, no lockout count)"])
    Verify{"Argon2id verify +<br/>lockout check"}
    Fail(["Unauthenticated"])
    Must{"MustChangePassword?"}
    Change(["Tokens with role Admin<br/>frontend forces 'change password'"])
    Ok(["Tokens with role Admin<br/>â†’ admin dashboard"])

    Req --> Local
    Local -- no --> Deny
    Local -- yes --> Verify
    Verify -- no --> Fail
    Verify -- yes --> Must
    Must -- yes --> Change
    Must -- no --> Ok
```

### 10.3 Storage approval for users

- New field `User.StorageApproved`, **default `false`** for every newly registered user.
- A user without approval can log in, see the (empty) root folder, download, rename, move and delete own items, but **cannot store new data**: `StartUpload`, `UploadChunk`, `CompleteUpload`, `CreateFolder` and `EnsureFolderPath` return `PermissionDenied` (`STORAGE_NOT_APPROVED`). This is about the caller's own account, so the error may say so.
- The check is a Domain rule (`User.EnsureCanStore()`, throws `PermissionDeniedException`) called by the repositories, so it cannot be skipped by a service.
- The admin grants or revokes access with `SetStorageAccess`. Revoking removes the user's open upload sessions and their `.uploads/*.part` files; existing files stay and remain downloadable.
- Migration: existing users get `StorageApproved = true` so current installations keep working; only users registered afterwards need approval.
- Quota (`QuotaBytes`) still applies on top of the approval.

### 10.4 Removing users

`DeleteUser(user_id)` removes the user completely:

1. In one DB transaction (`ITransactionGateway`): delete refresh tokens, upload sessions, file and folder records and the user record.
2. Delete the physical directory `/data/files/{userId}` and the user's `.uploads/*.part` files via `IFileStorageGateway.DeleteUserRootAsync` (path guard: must be exactly a direct child of `/data/files` named after the GUID).
3. Commit the transaction only after the disk step succeeded (same pattern as every other mutation).

The user's tokens stop working immediately because the refresh tokens are gone and access-token validation checks that the user still exists.

### 10.5 Contract (additions)

```proto
// auth.proto
message AuthResponse {
  // ... existing fields ...
  UserRole role = 5;
  bool storage_approved = 6;
  bool must_change_password = 7;
}
message CurrentUser {
  string user_name = 1;
  UserRole role = 2;
  bool storage_approved = 3;
  bool must_change_password = 4;
}
enum UserRole { USER_ROLE_UNSPECIFIED = 0; USER_ROLE_USER = 1; USER_ROLE_ADMIN = 2; }

// admin.proto
service AdminService {
  rpc ListUsers (Empty) returns (UserList);
  rpc SetStorageAccess (SetStorageAccessRequest) returns (UserSummary);
  rpc SetQuota (SetQuotaRequest) returns (UserSummary);
  rpc DeleteUser (DeleteUserRequest) returns (Empty);
}
message UserSummary {
  string id = 1;
  string user_name = 2;
  bool storage_approved = 3;
  int64 used_bytes = 4;
  int64 quota_bytes = 5;
  google.protobuf.Timestamp created_at = 6;
}
message UserList { repeated UserSummary users = 1; }
message SetStorageAccessRequest { string user_id = 1; bool approved = 2; }
message SetQuotaRequest { string user_id = 1; int64 quota_bytes = 2; }
message DeleteUserRequest { string user_id = 1; }
```

### 10.6 Changes per layer

| Layer | Changes |
|---|---|
| Proto | `admin.proto` (new), `auth.proto` (`UserRole`, `CurrentUser`, `GetCurrentUser`, extra `AuthResponse` fields) |
| Framework | `IAdminService`, `UserSummaryDto`, `CurrentUserDto`, `UserRole`; `ICallerContext` gets `Role` and `IsLocalRequest` |
| Api | `AdminGrpcService`, `LocalRequestDetector`, role claim read from the token into `ICallerContext`, mappers, rate limiting on `AdminService` |
| Services | `AdminService` (+ logging decorator): authorization = role `Admin` + local request + password changed; `AuthService`: local-only admin login/refresh, role in tokens, `GetCurrentUser`, reserved name `admin`; `AdminSeeder` |
| Domain (+ Contracts) | `User.Role`, `User.StorageApproved`, `User.MustChangePassword`, nullable `RootFolderId`; rules `EnsureCanStore`, `EnsureDeletable`, admin cannot use files/folders; `IUserRepository.ListAsync`, `SetStorageAccessAsync`, `DeleteAsync` (incl. used bytes per user) |
| Crypto | Access token carries the role claim (still HMAC-SHA-512) |
| Persistence | Columns `Role`, `StorageApproved`, `MustChangePassword` on `UserRecord`; migration (existing users â†’ approved); cascade delete of a user's data; used-bytes query |
| Storage | `DeleteUserRootAsync`, delete a user's pending `.part` files |
| Host | Run `AdminSeeder` at startup, `--reset-admin-password` command |
| Frontend | `AdminPage` (route `/admin`): user table (name, created, used/quota, storage access switch, delete button with "type the user name to confirm" dialog); forced `ChangePasswordPage` when `must_change_password`; admin role â†’ redirect to `/admin` (no file browser); for unapproved users a banner "Waiting for approval by the administrator" and disabled Upload / New folder buttons. Admin UI only offered when `location.hostname` is local â€“ a UX hint only, the backend enforces it |
| Docs | `operations.md` (first admin login, change password, reset command, SSH tunnel), `reverse-proxy-checklist.md` (forwarded headers rules above) |

### 10.7 Tests

- Domain/Services 100%: seeding (only when no admin exists), default password forces change, remote admin login rejected without password check, storage approval rule on every write use case, revoke cancels upload sessions, admin cannot delete itself, delete user removes DB + disk, audit logging.
- Api: `LocalRequestDetector` matrix (hosts, IPv4/IPv6 loopback, forwarded headers), role mapping, error mapping of the new codes.
- Integration: full admin flow on `localhost`; admin blocked via public host and forged headers; unapproved user gets `PermissionDenied` on upload and folder creation, then succeeds after approval; deleted user cannot refresh or call anything; user isolation unchanged.
- Frontend: admin page, confirm dialog, forced password change, approval banner and disabled actions.

### 10.8 Implementation notes (backend, done)

- **Contract**: `admin.proto` (`AdminService`: `ListUsers`, `SetStorageAccess`, `DeleteUser`; messages `UserSummary`, `UserList`, `SetStorageAccessRequest`, `DeleteUserRequest`); `auth.proto` gets `rpc GetCurrentUser (Empty) returns (CurrentUser)`, `message CurrentUser`, `enum UserRole` and `AuthResponse.role/storage_approved/must_change_password`.
- **Error codes**: PermissionDenied reasons travel in the gRPC trailer `error-code` (`STORAGE_NOT_APPROVED`, `ADMIN_PASSWORD_CHANGE_REQUIRED`); other exceptions carry their lowercase code (`not_found`, ...). Internal errors carry no trailer. The status message is human readable only; clients must switch on the trailer.
- **Service contract**: `IAuthService.LoginAsync` and `RefreshTokenAsync` take the `ICallerContext` (needed for `IsLocalRequest`, also built for anonymous calls). The access token carries the role (1 byte in the signed payload).
- **Admin guard**: `AdminAccessGuard` (role Admin + local request + changed password). `GetCurrentUser`, `ChangePassword` and `RefreshToken` of the admin also require a local request; a remote admin token behaves like an invalid token (`Unauthenticated`).
- **Rate limiting**: `LoginRateLimitInterceptor` also limits every `AdminService` call (`Api:RateLimit:AdminCalls`, default 60 per window and client address).
- **Local requests and HTTPS**: `RequireHttpsMiddleware` lets *local* requests through without `X-Forwarded-Proto`, so `http://localhost:8080` works on the docker host in production (`Transport:RequireHttps=true`). A forged `Host: localhost` with a non-loopback `X-Forwarded-For` is still rejected.
- **Seeder**: `AdminSeeder` runs after the migrations. A regular user already named `admin` blocks the seed: an error is logged and the host keeps starting without admin.
- **Migration** `AdminAndStorageApproval`: `Role` (default 1 = User), `StorageApproved` (default true for existing rows), `MustChangePassword`, `RootFolderId` nullable.
- **Deleted users**: tokens stop working because the refresh tokens are gone (`Unauthenticated` on refresh); an old access token (max. 15 min) gets `NotFound` from every call because the user no longer exists.

### 10.9 Implementation notes (frontend, done)

- **Account state**: `useAccount` (TanStack Query, key per user name, refetch on window focus) loads `GetCurrentUser`; `AccountGate` wraps all protected routes and applies `AccessPolicy` (forced password change, admin -> `/admin`, user on `/admin` -> `/`).
- **Admin UI**: `AdminPage` + `UserTable` + `DeleteUserDialog` (type the user name to confirm), `AdminApiClient`. Only available when `location.hostname` is local (`LocalHostDetector`); otherwise `RemoteAdminNotice` (UX hint, the backend enforces it).
- **Errors**: `ConnectErrorTranslator` reads the `error-code` trailer into `StorageNotApprovedError` and `AdminPasswordChangeRequiredError` (both `PermissionDeniedError`).
- **Approval**: `ApprovalBanner` ("Waiting for approval by the administrator") and disabled Upload / Upload folder / New folder actions (`UploadEntry.enabled`).

---

## 11. Folder upload and folder creation (phase 12)

Users can **create folders** and **upload whole folders** (including all sub folders and files) from desktop and mobile browsers. Both require storage approval (Â§10.3) and respect the quota.

### 11.1 Create folder

- Backend: `CreateFolder(parent_id, name)` already exists (name rules, case-insensitive uniqueness, DB + disk in one transaction). Phase 12 adds the storage approval check.
- Frontend: "New folder" is available in the FAB menu, the folder toolbar, the context menu of a folder and the empty-folder placeholder. The dialog validates the name with the same rules as the Domain (shared client-side validator, UX only) and shows server errors (`AlreadyExists`, `InvalidArgument`) inline. After creation the list refreshes (TanStack Query invalidation) and the new folder is selected.

### 11.2 New RPC: `EnsureFolderPath`

```proto
message EnsureFolderPathRequest {
  string parent_id = 1;            // folder of the caller where the upload starts
  repeated string segments = 2;    // e.g. ["Holiday", "2026", "Beach"]
}
// returns Folder: the deepest folder of the path
```

- **Get-or-create** and idempotent: existing folders (case-insensitive name match) are reused, missing ones are created. Safe to retry and safe for parallel uploads that share a path.
- Every segment is validated with the normal name rules; any invalid segment rejects the whole call (`InvalidArgument`) before anything is created.
- Limits (Domain rules, configurable): max **32 segments** per call and a max total folder depth of **64**.
- If a **file** with the same name as a segment exists, the call fails with `AlreadyExists`.
- All creates run in one DB transaction; directories are created on disk first, the transaction commits afterwards. Directories created on disk before a failure are removed again.
- Authorization: `parent_id` must be in the caller's own tree (otherwise `NotFound`), and the caller needs storage approval.

### 11.3 Folder upload flow (frontend)

Folder upload reuses the existing chunked file protocol (`StartUpload` â†’ `UploadChunk`* â†’ `CompleteUpload`); there is no new upload protocol and no zip.

```mermaid
sequenceDiagram
    actor U as User
    participant FE as React PWA
    participant FS as FolderService
    participant FI as FileService

    U->>FE: pick folder (input webkitdirectory) or drop folder
    FE->>FE: read tree (webkitRelativePath / FileSystemEntry), validate names, sum sizes
    FE->>FE: pre-check: quota, limits, top-level name conflict â†’ dialog
    loop each distinct folder path (parents first, incl. empty folders)
        FE->>FS: EnsureFolderPath(parentId, segments)
        FS-->>FE: Folder (id cached per path)
    end
    par max 3 files in parallel
        FE->>FI: StartUpload(folderId, name, size)
        loop each chunk
            FE->>FI: UploadChunk(sessionId, offset, bytes)
        end
        FE->>FI: CompleteUpload(sessionId, sha3)
    end
    FE->>U: summary: uploaded Â· skipped Â· failed (retry button)
```

- **Selecting a folder**: an "Upload folder" action next to "Upload files" uses `<input type="file" webkitdirectory multiple>`; drag & drop uses `DataTransferItem.webkitGetAsEntry()` and reads directories recursively, so **empty sub folders** are created too. Mixed drops (files + folders) are supported. On mobile browsers without folder picking the action is hidden (feature detection) and "Upload files" stays available.
- **Name conflicts**: if the top-level folder already exists in the target, a dialog offers **Merge** (reuse folders; files with an existing name are **skipped** and listed in the summary) or **Keep both** (upload as `Name (1)`, `Name (2)`, ...). Cancel aborts before anything is sent.
- **Invalid names** (e.g. `:` from a macOS folder, reserved Windows names) are reported in the pre-check; the user can skip them or cancel. Hidden system files (`.DS_Store`, `Thumbs.db`, `desktop.ini`) are skipped by default.
- **Quota**: the total size is checked against the remaining quota before the upload starts; the server still enforces the quota per file.
- **Progress**: one upload panel with overall progress (bytes and files), current files, and per-file errors. Cancel stops queued files and abandons running sessions (they expire on the server).
- **Errors**: a failed file does not stop the others; the summary offers "Retry failed". `PermissionDenied` (`STORAGE_NOT_APPROVED`) stops the whole upload with a clear message.
- Implemented with small units (frontend AGENTS rules): `FolderTreeReader` (input/drop â†’ tree), `UploadPlanBuilder` (validation, conflicts, skips, totals), `FolderPathResolver` (`EnsureFolderPath` + path â†’ id cache), `UploadQueue` (concurrency, cancel, retry), `useFolderUpload` hook and `UploadPanel` component.

### 11.4 Changes per layer

| Layer | Changes |
|---|---|
| Proto | `EnsureFolderPath` + `EnsureFolderPathRequest` in `folders.proto` |
| Framework | `IFolderService.EnsureFolderPathAsync`, `EnsureFolderPathDto` |
| Api | `FolderGrpcService.EnsureFolderPath`, mapper |
| Services | `FolderService.EnsureFolderPathAsync` (+ logging decorator): ownership check, storage approval |
| Domain (+ Contracts) | `FolderPath` value object (segments, limits), `IFolderRepository.EnsurePathAsync` get-or-create with transaction + disk rollback; storage approval on create/upload |
| Persistence | Lookup of a child folder by normalized name (existing unique index reused) |
| Storage | No new operation (`CreateFolderAsync` per missing segment); cleanup of created directories on failure |
| Frontend | "Upload folder" action, folder drop support, conflict + pre-check dialogs, upload panel, "New folder" in FAB/toolbar/context menu/empty state |

### 11.5 Tests

- Domain/Services 100%: `FolderPath` validation and limits, get-or-create reuses existing folders (case-insensitive), file-name collision, rollback of created directories, approval and ownership checks.
- Integration: upload a nested tree incl. an empty folder and verify DB and disk match; repeated `EnsureFolderPath` is idempotent; path traversal segments (`..`, `%2e%2e`, `a/b`) are rejected; another user's `parent_id` returns `NotFound`.
- Frontend: tree reading from input and drop (mocked entries), plan building (skips, invalid names, conflicts, quota), queue concurrency/cancel/retry, merge vs. keep-both, progress UI.
- E2E (Playwright): create folder, upload a folder by picker, verify the structure in the browser.

### 11.6 Implementation notes (backend, done)

- **Contract**: `rpc EnsureFolderPath (EnsureFolderPathRequest) returns (Folder)` in `folders.proto`, `EnsureFolderPathRequest { parent_id, repeated segments }`.
- **Rules**: `FolderPath` value object (1-32 segments, configurable `Domain:MaxPathSegments`; every segment is an `ItemName`; a percent-encoded name such as `%2e%2e` is rejected as well). Total depth is limited by `Domain:MaxFolderDepth` (64) in `FolderDepthGuard`.
- **Get-or-create**: `FolderPathEnsurer` + `FolderPathWalker` reuse an existing child (case-insensitive, `IFolderGateway.FindChildAsync`), create missing ones (DB row + directory) in one transaction; a file with a segment name returns `AlreadyExists`; on a failed walk or commit the top-most directory created by the call is removed again.
- **Approval**: `StorageApprovalGuard` runs first in `StartUpload`, `UploadChunk`, `CompleteUpload`, `CreateFolder` and `EnsureFolderPath`.
- **Concurrency**: two simultaneous calls that both create the same missing folder can lose the race on the unique index and one of them gets `AlreadyExists`; clients should resolve shared paths sequentially (or retry).

### 11.7 Implementation notes (frontend, done)

- **New folder**: FAB menu, `FolderToolbar`, folder context menu (creates inside that folder) and `EmptyFolderPlaceholder`; `NameDialog` validates with `ItemNameValidator` and shows server errors inline; `useCreateFolder` invalidates the queries and selects the new folder.
- **Folder upload units** (`src/api/upload`): `FolderTreeReader` (picker `webkitRelativePath` + drop `webkitGetAsEntry`, incl. empty folders), `UploadPlanBuilder` (invalid names, hidden `.DS_Store`/`Thumbs.db`/`desktop.ini`, depth limit 32, quota, top-level conflicts), `TopLevelRenamer` (`Name (1)`), `FolderPathEnsurer` (`EnsureFolderPath` + path -> id cache; folders are resolved sequentially, parents first), `ExistingNameLookup` (merge skips existing files), `ConcurrencyLimiter` + `UploadQueue` (3 parallel, `cancelAll`, `retryFailed`), `FolderUploadCoordinator` (orchestration + state). UI: `useFolderUpload`, `UploadPanel`, `UploadPrecheckDialog`, `UploadConflictDialog`. `STORAGE_NOT_APPROVED` stops the whole upload.
- **Drops**: drops containing only files keep using the single-file queue; drops with folders use the folder flow. The "Upload folder" actions are hidden when `webkitdirectory` is not supported.
- **Open**: the quota pre-check uses a `QuotaSource` that currently returns "unknown" because the contract exposes the quota to the admin only (`UnknownQuotaSource`); the server still enforces the quota per file. No Playwright E2E yet (Playwright is not set up in the repo).