@echo off
docker compose -f "%~dp0docker-compose.yml" -f "%~dp0docker-compose.dev.yml" down --rmi all --volumes --remove-orphans
pause
