# RBAC-Learning

Multi-tenant, multi-branch **HRIS RBAC** implementation using **Angular + ASP.NET Core Web API (.NET 10) + PostgreSQL 18**, following [HRIS_RBAC_Guide.md](HRIS_RBAC_Guide.md).

## Architecture
- **Roles:** `SUPER_ADMIN` (Global), `COMPANY_ADMIN` (Company), `BRANCH_ADMIN` (Branch), `DEPARTMENT_MANAGER` (Department), `EMPLOYEE` (Self)
- **Two-Gate Security:** Permission gate (`[HasPermission("module.action")]`) + Scope gate (filtered in Dapper SQL & EF Core checks)
- **Backend Pattern:** `Controller -> Service -> Repository -> DbContext / Dapper`
  - **Reads (`GET`):** Dapper
  - **Writes (`Add / Update / Delete`):** Entity Framework Core

## Quick Start
1. Update `ConnectionStrings:DefaultConnection` in `backend/Hris.Api/appsettings.json` (or `appsettings.Development.json`) with your PostgreSQL credentials.
2. Run both backend and frontend on Windows:
   ```bat
   start-hris.bat
   ```
   - Frontend: `http://localhost:4200`
   - Backend API: `http://localhost:5022` (Swagger: `http://localhost:5022/swagger`)

## Seeded Demo Accounts (password: `Password@123`)
- `root@platform.com` — `SUPER_ADMIN` (Global)
- `ceo@acme.com` — `COMPANY_ADMIN` (ACME Corp)
- `ravi@acme.com` — `BRANCH_ADMIN` (Chennai)
- `priya@acme.com` — `DEPARTMENT_MANAGER` (IT, Chennai)
- `arun@acme.com` — `EMPLOYEE` (Self)
- `admin@globex.com` — `COMPANY_ADMIN` (Globex Inc)
