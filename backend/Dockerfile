FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Optional extra CA certificates (certs/*.crt) for networks with a TLS-intercepting proxy.
COPY certs/ /usr/local/share/ca-certificates/extra/
RUN update-ca-certificates
COPY proto/ proto/
COPY backend/ backend/
RUN dotnet publish backend/EpicCloud.Host/EpicCloud.Host.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://+:8080
# Named volumes inherit this ownership on first use, so the non-root user can write without an init step.
RUN mkdir -p /data/db /data/files /data/keys && chown -R $APP_UID:$APP_UID /data
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=30s --timeout=10s --start-period=20s --retries=3 CMD ["dotnet", "EpicCloud.Host.dll", "--healthcheck"]
ENTRYPOINT ["dotnet", "EpicCloud.Host.dll"]
