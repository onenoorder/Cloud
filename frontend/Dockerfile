FROM node:22-alpine AS build
WORKDIR /app
# Optional extra CA certificates (certs/*.crt) for networks with a TLS-intercepting proxy.
COPY certs/ /extra-certs/
RUN cat /extra-certs/*.crt > /extra-ca.pem 2>/dev/null || : > /extra-ca.pem
ENV NODE_EXTRA_CA_CERTS=/extra-ca.pem
COPY frontend/package*.json ./frontend/
RUN cd frontend && npm ci
COPY proto/ ./proto/
COPY frontend/ ./frontend/
RUN cd frontend && npm run build

FROM nginx:1.27-alpine
COPY frontend/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/frontend/dist /usr/share/nginx/html
EXPOSE 8080
