@echo off
docker compose -f "%~dp0docker-compose.dev.yml" up --build
pause
