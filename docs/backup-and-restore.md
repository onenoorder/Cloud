# Backup and restore

EpicCloud keeps all state in three named docker volumes (see [docker-compose.yml](../docker-compose.yml)):

| Volume | Mount | Content | Needed for restore |
|---|---|---|---|
| `epiccloud-db` | `/data/db` | SQLite database (users, folder/file metadata, refresh tokens, upload sessions) | Yes |
| `epiccloud-files` | `/data/files` | The user files with their real names (`<userId>/<folders>/<file>`), plus `.uploads` for unfinished uploads | Yes |
| `epiccloud-keys` | `/data/keys` | `master.key` (only when no `master_key` secret is used) | Yes, **keep it separate** |

> **Security note:** data at rest is **not encrypted yet** (plan phase 11). Anyone with a backup can read all files and
> the database. Store backups on encrypted media or in an encrypted repository, and keep the keys backup apart from
> the db/files backups.

## Backup

The database and the files must match: take them from the same moment.

1. **Preferred (consistent, short downtime):** stop the backend so nothing writes.
   ```bash
   docker compose stop backend
   docker run --rm -v epiccloud-db:/src:ro -v "$PWD/backup":/dst alpine tar czf /dst/db-$(date +%F).tgz -C /src .
   docker run --rm -v epiccloud-files:/src:ro -v "$PWD/backup":/dst alpine tar czf /dst/files-$(date +%F).tgz -C /src .
   docker compose start backend
   ```
2. **Online alternative for the database:** use SQLite's backup API (safe while the backend runs; the image has no
   `sqlite3`, so use a helper container that mounts the volume):
   ```bash
   docker run --rm -v epiccloud-db:/data/db -v "$PWD/backup":/dst alpine \
     sh -c "apk add --no-cache sqlite >/dev/null && sqlite3 /data/db/epiccloud.db \".backup '/dst/epiccloud-$(date +%F).db'\""
   ```
   Then copy the files volume right afterwards. A file uploaded between the two steps may be missing from the database
   copy (it is then an orphan on disk); a deleted file may still be listed. Use option 1 when exact consistency matters.
3. **Keys volume, separately** (and also keep a copy of the `secrets/master_key` file if you use it):
   ```bash
   docker run --rm -v epiccloud-keys:/src:ro -v "$PWD/backup-keys":/dst alpine tar czf /dst/keys-$(date +%F).tgz -C /src .
   ```

Never copy the `.db` file alone while the backend runs: the `-wal`/`-shm` files belong to it.

## Restore

```bash
docker compose down
# recreate the volumes empty
docker volume rm epiccloud-db epiccloud-files epiccloud-keys
docker volume create epiccloud-db && docker volume create epiccloud-files && docker volume create epiccloud-keys
# unpack into the volumes, owned by the container user (uid 1654)
docker run --rm -v epiccloud-db:/dst -v "$PWD/backup":/src alpine sh -c "tar xzf /src/db-DATE.tgz -C /dst && chown -R 1654:1654 /dst"
docker run --rm -v epiccloud-files:/dst -v "$PWD/backup":/src alpine sh -c "tar xzf /src/files-DATE.tgz -C /dst && chown -R 1654:1654 /dst"
docker run --rm -v epiccloud-keys:/dst -v "$PWD/backup-keys":/src alpine sh -c "tar xzf /src/keys-DATE.tgz -C /dst && chown -R 1654:1654 /dst"
docker compose up -d
curl -s http://127.0.0.1:8080/grpc/health/ready   # Healthy
```

If you restored a database backup made with `sqlite3 .backup`, copy it to `/data/db/epiccloud.db` and remove stale
`epiccloud.db-wal`/`-shm` files. Migrations run automatically on start.

## What happens when the keys volume (or the master key) is lost

The master key signs the access tokens and derives the other keys (HKDF). Without the original key:

- All issued **access tokens** become invalid (they are HMAC-signed with a key derived from the master key); clients
  recover through their refresh token, which is a random value stored hashed in the database. **Passwords, files and
  metadata are unaffected** (Argon2id hashes do not depend on the master key).
- If no `secrets/master_key` is present, the backend silently generates a **new** key on start and logs a warning
  (`No master key secret found; generated a new key`). This is safe today, but once encryption at rest exists (phase 11)
  losing the key will make encrypted data unrecoverable, so back the key up now.
- A `master_key` secret that is set but invalid (not 32 bytes of base64) stops the backend at startup instead of being
  replaced.
