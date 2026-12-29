FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY proto/ proto/
COPY backend/ backend/
RUN dotnet publish backend/EpicCloud.Host/EpicCloud.Host.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EpicCloud.Host.dll"]
