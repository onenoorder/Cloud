@echo off
setlocal
cd /d "%~dp0"

docker compose -f docker-compose-prod.yml build
if errorlevel 1 goto :failed

docker compose -f docker-compose-prod.yml push
if errorlevel 1 goto :failed

echo Production images built and pushed to the configured registry.
goto :finish

:failed
echo Release failed. Check the Docker output above.
pause
exit /b 1

:finish
pause
