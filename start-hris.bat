@echo off
setlocal

set "ROOT_DIR=%~dp0"

echo Starting HRIS RBAC Backend (http://localhost:5022)...
start "HRIS Backend (5022)" cmd /k "cd /d "%ROOT_DIR%backend\Hris.Api" && dotnet run"

echo Starting HRIS RBAC Frontend (http://localhost:4200)...
start "HRIS Frontend (4200)" cmd /k "cd /d "%ROOT_DIR%frontend\hris-web" && npm start"

echo.
echo Both services are launching in separate windows:
echo   Frontend : http://localhost:4200
echo   Backend  : http://localhost:5022
echo   Swagger  : http://localhost:5022/swagger
echo.
endlocal
