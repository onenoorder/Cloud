# Reverse proxy checklist

EpicCloud does **not** terminate TLS. An external reverse proxy must do it, and it is also where the quantum-resistant
transport lives (see [plan.md](../plan.md) §1 and §4). The frontend service (plain HTTP on host port `8080`) serves the
PWA and forwards browser `/grpc/` requests to the backend. The backend is also published on host port `8081` for
direct access through `backend.cloud.epicsoft.nl`.

## Checklist

- [ ] TLS **1.3 only**, hybrid key exchange **X25519MLKEM768** preferred, classic `X25519` as fallback.
  Needs OpenSSL 3.5+ (nginx, HAProxy), Caddy 2.10+, or Traefik built with Go 1.24+.
- [ ] Valid certificate (the PWA service worker only works over HTTPS).
- [ ] HTTP on port 80 redirects to HTTPS.
- [ ] `Strict-Transport-Security: max-age=31536000; includeSubDomains` sent by the proxy.
- [ ] Request body limit **>= 16 MB** on `/grpc/` (default upload chunk is 8 MiB, max gRPC message 10 MiB).
- [ ] **No response buffering** and no request buffering for `/grpc/` (downloads are server streams).
- [ ] Long timeouts (read/send **1 h**) so large transfers are not cut.
- [ ] `X-Forwarded-For` is **set to the real client address** (overwrite, never forward a client-supplied value) and
  `X-Forwarded-Proto: https` is set. The backend refuses non-HTTPS requests (`Transport__RequireHttps=true`) and uses
  the first `X-Forwarded-For` value for login rate limiting.
- [ ] Frontend port `8080` and backend port `8081` are reachable **only from the proxy** (in Swarm host mode, restrict
  both with the host firewall). Never expose them to untrusted networks.
- [ ] **Admin lock-down** (plan.md §10.2): the admin account only works for *local* requests. The backend treats a request
  as local only when the `Host` header is `localhost`, `127.0.0.1` or `[::1]` (configurable with `Admin__LocalHosts`),
  every `X-Forwarded-For` address is a loopback address and `X-Forwarded-Host` (if present) is local too. Therefore:
  - the proxy must **append or overwrite** `X-Forwarded-For` with the real client address and never pass a
    client-supplied value through unchanged (a forged `X-Forwarded-For: 127.0.0.1` must not survive);
  - the proxy must route **only the configured public domain(s)** to EpicCloud: no default/catch-all server that
    forwards `Host: localhost` (or an IP address) to the frontend;
  - the proxy should pass the original `Host` (`proxy_set_header Host $host`) so the public domain is what the backend sees.
- [ ] The proxy does not add `Server`/version information and does not duplicate the application's security headers
  (HSTS is the only header the proxy owns).
- [ ] If the proxy runs on another machine, use a trusted private network or enable TLS between the proxy and both
  upstream services.

## nginx (OpenSSL 3.5+)

```nginx
server {
  listen 80;
  server_name cloud.epicsoft.nl backend.cloud.epicsoft.nl;
  return 301 https://$host$request_uri;
}

server {
  listen 443 ssl;
  http2 on;
  server_name cloud.epicsoft.nl;
  server_tokens off;

  ssl_certificate     /etc/ssl/cloud.epicsoft.nl/fullchain.pem;
  ssl_certificate_key /etc/ssl/cloud.epicsoft.nl/privkey.pem;
  ssl_protocols       TLSv1.3;
  ssl_ecdh_curve      X25519MLKEM768:X25519:secp384r1;

  add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;
  client_max_body_size 16m;

  location /grpc/ {
    proxy_pass http://127.0.0.1:8080;
    proxy_http_version 1.1;
    proxy_buffering off;
    proxy_request_buffering off;
    proxy_read_timeout 1h;
    proxy_send_timeout 1h;
    proxy_hide_header Strict-Transport-Security;  # avoid a duplicate of the header above
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
  }

  location / {
    proxy_pass http://127.0.0.1:8080;
    proxy_http_version 1.1;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
  }
}

server {
  listen 443 ssl;
  http2 on;
  server_name backend.cloud.epicsoft.nl;
  server_tokens off;

  ssl_certificate     /etc/ssl/cloud.epicsoft.nl/fullchain.pem;
  ssl_certificate_key /etc/ssl/cloud.epicsoft.nl/privkey.pem;
  ssl_protocols       TLSv1.3;
  ssl_ecdh_curve      X25519MLKEM768:X25519:secp384r1;

  add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;
  client_max_body_size 16m;

  location / {
    proxy_pass http://127.0.0.1:8081;
    proxy_http_version 1.1;
    proxy_buffering off;
    proxy_request_buffering off;
    proxy_read_timeout 1h;
    proxy_send_timeout 1h;
    proxy_hide_header Strict-Transport-Security;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
  }
}
```

`add_header` in a `location` drops inherited `add_header` lines; the example avoids that by only using it at server level.
The certificate must cover both names. The production Nginx config in the `reverseproxy` project proxies to
`192.168.1.74:8080` (frontend) and `192.168.1.74:8081` (backend), matching the Compose published ports. Firewall both
ports so only the reverse proxy host can reach them. The frontend continues to serve browser API calls at
`https://cloud.epicsoft.nl/grpc/`; the backend hostname provides direct API access. These upstreams use HTTP on the
private LAN; if that network is untrusted, use a VPN or configure TLS between the proxy and both services.

## Caddy (2.10+)

```caddyfile
cloud.example.com {
  tls {
    protocols tls1.3
    curves x25519mlkem768 x25519 secp384r1
  }

  header Strict-Transport-Security "max-age=31536000; includeSubDomains"
  request_body {
    max_size 16MB
  }

  reverse_proxy 127.0.0.1:8080 {
    flush_interval -1
    transport http {
      read_timeout 1h
      write_timeout 1h
    }
  }
}
```

Caddy redirects HTTP to HTTPS, requests certificates automatically, and sets `X-Forwarded-For`/`X-Forwarded-Proto`
itself (it replaces client-supplied values unless `trusted_proxies` is configured). `flush_interval -1` disables response buffering.

## Traefik (Go 1.24+ build)

Go 1.24 enables X25519MLKEM768 by default; the options below only pin TLS 1.3 and the timeouts.

```yaml
# static configuration
entryPoints:
  web:
    address: ":80"
    http:
      redirections:
        entryPoint: { to: websecure, scheme: https }
  websecure:
    address: ":443"
    transport:
      respondingTimeouts: { readTimeout: 1h, writeTimeout: 1h, idleTimeout: 2h }

# dynamic configuration
tls:
  options:
    default:
      minVersion: VersionTLS13
http:
  routers:
    epiccloud:
      rule: Host(`cloud.example.com`)
      entryPoints: [websecure]
      service: epiccloud
      tls: {}
      middlewares: [hsts]
  middlewares:
    hsts:
      headers:
        stsSeconds: 31536000
        stsIncludeSubdomains: true
  services:
    epiccloud:
      loadBalancer:
        servers:
          - url: http://127.0.0.1:8080
```

Do not add Traefik's `buffering` middleware (it would buffer streamed downloads). Traefik sets `X-Forwarded-*`
itself; the frontend nginx already enforces `client_max_body_size 16m` on `/grpc/`.

## Verification

```bash
# Negotiated group must be X25519MLKEM768 (OpenSSL 3.5+)
openssl s_client -connect cloud.epicsoft.nl:443 -tls1_3 -groups X25519MLKEM768 </dev/null 2>&1 | grep -E "group|Protocol"

# TLS 1.2 must be refused
openssl s_client -connect cloud.epicsoft.nl:443 -tls1_2 </dev/null 2>&1 | grep -iE "alert|error"

# curl built with OpenSSL 3.5+
curl -sv --curves X25519MLKEM768 https://cloud.epicsoft.nl/ -o /dev/null 2>&1 | grep -iE "SSL connection|using"

# Security headers on the site and on the API
curl -sI https://cloud.epicsoft.nl/ | grep -iE "strict-transport|content-security|x-frame|x-content-type|referrer|permissions|cache-control|^server"
curl -si -X POST https://cloud.epicsoft.nl/grpc/epiccloud.AuthService/Login -H "content-type: application/grpc-web+proto" | grep -iE "^HTTP|cache-control|strict-transport"

# HTTP redirects, health endpoints answer
curl -sI http://cloud.epicsoft.nl/ | head -n 1
curl -sI http://backend.cloud.epicsoft.nl/ | head -n 1
curl -s https://cloud.epicsoft.nl/health               # frontend: ok
curl -s https://cloud.epicsoft.nl/grpc/health/ready    # backend via frontend: Healthy
curl -s https://backend.cloud.epicsoft.nl/health/ready # backend directly: Healthy

# The frontend port must not be reachable from other hosts (expect refused/timeout)
curl -m 3 http://<docker-host-public-ip>:8080/health
curl -m 3 http://<docker-host-public-ip>:8081/health/ready

# A forged Host must not reach the app (expect the proxy's default response, never EpicCloud content)
curl -sk -o /dev/null -w "%{http_code}\n" -H "Host: localhost" https://<proxy-public-ip>/health
```

Browsers: in Chrome/Edge/Firefox DevTools -> Security tab, the connection should show `X25519MLKEM768`.

See also [operations.md](operations.md) and [backup-and-restore.md](backup-and-restore.md).
