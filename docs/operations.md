# Operations

## Compose commands

```bash
# Production: needs a secret file first (empty file = backend generates and stores a key in the keys volume)
mkdir -p secrets && touch secrets/master_key && chmod 444 secrets/master_key
docker compose up -d --build
docker compose ps                      # STATUS shows (healthy) for both services
docker compose logs -f backend
docker compose down                    # keeps the volumes
```

| | Production (`docker-compose.yml`) | Development (`+ docker-compose.dev.yml`) |
|---|---|---|
| Command | `docker compose up -d` | `docker compose -f docker-compose.yml -f docker-compose.dev.yml up --build` |
| Frontend port | `127.0.0.1:8080` (only the reverse proxy may reach it) | `8080` on all interfaces |
| `ASPNETCORE_ENVIRONMENT` | `Production` | `Development` (gRPC reflection enabled) |
| `Transport__RequireHttps` | `true` (requests need `X-Forwarded-Proto: https`, HSTS is sent) | `false` (plain `http://localhost:8080`) |

The containers run with a read-only root filesystem, `/tmp` as tmpfs, all Linux capabilities dropped (nginx keeps the
three it needs to switch to its worker user) and `no-new-privileges`. The backend runs as the non-root user `app`
(uid 1654). The data directories `/data/db`, `/data/files`, `/data/keys` are created and owned by that user in the image,
so new named volumes are writable without an init step. For **bind mounts** instead of named volumes run
`chown -R 1654:1654 <dir>` on the host directories.

## Building behind a TLS-intercepting proxy

If `npm ci` or `dotnet restore` fails inside `docker compose build` with `UNABLE_TO_GET_ISSUER_CERT_LOCALLY` (or npm's
"Exit handler never called"), your network re-signs HTTPS traffic with its own root CA. Put that root certificate
(PEM, `*.crt`) into `certs/`; both Dockerfiles add it to their trust store. Certificates in `certs/` are git-ignored.
Certificate verification stays on; never disable it.

## Master key secret

- `secrets/master_key` is mounted at `/run/secrets/master_key`; it must be readable by uid 1654 (`chmod 444`).
- Content: 32 random bytes as base64 (`openssl rand -base64 32 > secrets/master_key`).
- Empty/missing: the backend generates a key and stores it in `/data/keys/master.key` (warning in the log; back it up).
- Invalid content: the backend **refuses to start** (the log names the source but never the value).
- `secrets/` is git-ignored; never commit it.

## Health endpoints

| Endpoint | Meaning |
|---|---|
| backend `/health` | Liveness: always `200 Healthy` while the process runs |
| backend `/health/ready` | Readiness: `200` when the database answers and the storage root is writable, else `503` |
| frontend `/health` | nginx is up (`200 ok`) |

Both backend endpoints are exempt from `RequireHttps`. Compose health checks: the backend runs
`dotnet EpicCloud.Host.dll --healthcheck` (GET `http://127.0.0.1:8080/health/ready`, exit code 0/1, no server started;
the runtime image has no curl), the frontend runs `wget -qO- http://127.0.0.1:8080/health`. The frontend waits for a
healthy backend. Through the proxy: `curl https://<host>/grpc/health/ready`.

## Admin account

EpicCloud has one built-in **admin** account that manages users (list users, grant/revoke storage access, remove users).
It has no files and cannot see the files of users. See [plan.md](../plan.md) §10.

**First login**

1. On the docker host open `http://localhost:8080` (production binds the frontend to `127.0.0.1:8080`). From another
   machine use an SSH tunnel: `ssh -L 8080:127.0.0.1:8080 user@server`, then open `http://localhost:8080` locally.
2. Sign in as `admin` with the first password `admin`. The backend logs the warning
   `The admin account still uses the default password` at every start until it is changed.
3. The default password must be changed immediately (min. 12 characters, not a common password). Until then every admin
   call except `ChangePassword`, `GetCurrentUser`, `RefreshToken` and `Logout` answers `PermissionDenied` with the
   error code `ADMIN_PASSWORD_CHANGE_REQUIRED`.

**Localhost only.** The admin can sign in only for local requests (Host `localhost`/`127.0.0.1`/`[::1]` and no
non-loopback `X-Forwarded-For`). Through the public domain the admin login answers the same `Unauthenticated`
"invalid credentials" as a wrong password; remote attempts never count towards the admin lockout. Local requests
are also exempt from `Transport__RequireHttps`, because they never pass the reverse proxy. Custom local host names:
`Admin__LocalHosts__0=localhost` (replaces the default list).

**Storage approval.** New users can sign in, browse, download, rename, move and delete, but cannot upload or create
folders (`PermissionDenied`, error code `STORAGE_NOT_APPROVED`) until the admin approves them. Existing users of an
upgraded installation are approved automatically. Revoking access removes the user's open upload sessions and part files;
existing files stay. Removing a user deletes the account, all folders, files, upload sessions and the directory
`/data/files/<user id>` (irreversible; back up first).

**Forgot the admin password?** Run inside the backend container (resets to `admin`, forces a change, revokes all admin
refresh tokens; the server keeps running):

```bash
docker compose exec backend dotnet EpicCloud.Host.dll --reset-admin-password
```

If a regular user already uses the name `admin` (from before this feature), the backend logs
`A regular user named 'admin' blocks the admin account` and starts without an admin: remove or rename that user in the
database first.

## Log warnings to watch

| Message | Action |
|---|---|
| `Transport:RequireHttps is false. Use this only for local development.` | Must not appear in production |
| `No master key secret found; generated a new key at ...` | Provide `secrets/master_key` or back up the keys volume |
| `The admin account still uses the default password; sign in on localhost and change it.` | Follow "Admin account" above |
| Repeated `Unauthenticated` / `ResourceExhausted` on `Login` | Brute force attempt: rate limit (10/min per client address) and account lockout (5 failures) are active; check the proxy sends the real client address |
| Readiness `503` | Check disk space and permissions of the db/files volumes |

Logs never contain passwords, tokens, keys or file contents.

## Upgrade

1. Back up first: [backup-and-restore.md](backup-and-restore.md).
2. `git pull`, then `docker compose build --pull` and `docker compose up -d`.
3. Database migrations run automatically at backend start; wait for `(healthy)` in `docker compose ps`.
4. Verify: `curl https://<host>/grpc/health/ready` and the header checks in [reverse-proxy-checklist.md](reverse-proxy-checklist.md).
5. Roll back by restoring the backup and checking out the previous version (migrations are forward-only).

Reverse proxy setup: [reverse-proxy-checklist.md](reverse-proxy-checklist.md).
