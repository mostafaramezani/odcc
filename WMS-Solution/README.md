# Enterprise Warehouse & Asset Management System (WMS)

A production-grade, multi-tenant Warehouse & Asset Management System built with **Clean Architecture**.

- **Backend:** ASP.NET Core 8 Web API (Domain / Application / Infrastructure / API)
- **Frontend:** React 18 + TypeScript (Vite), mobile-first, RTL (Persian), dark/light mode
- **Database:** SQL Server 2022 + EF Core 8 migrations
- **Auth:** OTP-only login (SMS/Email provider abstraction) + JWT + RBAC
- **Capabilities:** inventory engine (no negative stock), serialized asset lifecycle, approval
  workflows, audit logging, file storage, barcode/QR generation, notifications.

```
WMS-Solution/
├── backend/
│   ├── WMS.Domain/          # Entities, enums, domain exceptions (no dependencies)
│   ├── WMS.Application/      # DTOs, service interfaces + business logic, Result types
│   ├── WMS.Infrastructure/   # EF Core, migrations, JWT, OTP, storage, notifications, audit
│   ├── WMS.API/              # Controllers, middleware, Program.cs, configuration
│   └── WMS.Tests/            # xUnit end-to-end flow tests (EF Core InMemory)
├── frontend/                 # React + TypeScript SPA
├── database/                 # schema.sql (manual provisioning)
├── shared/                   # API contract documentation
├── scripts/                  # system-test.sh end-to-end smoke test
└── docker-compose.yml        # SQL Server 2022
```

## Prerequisites
- .NET 8 SDK
- Node.js 18+ (frontend)
- SQL Server 2022 (or Docker)

## 1. Start the database
```bash
docker compose up -d sqlserver
```
This exposes SQL Server on `localhost:1433` (sa / `Your_strong_Password123`). Adjust the
connection string in `backend/WMS.API/appsettings.json` if you use an existing instance.

## 2. Run the backend
```bash
cd backend
dotnet restore
dotnet run --project WMS.API
```
On startup the API **applies EF Core migrations** and **seeds a demo tenant**:
- Company: `Demo Logistics Co.`
- Admin employee code **`EMP-0001`**, mobile **`09120000000`** (has all roles)
- Two warehouses, a consumable and an asset item.

Swagger UI: `http://localhost:5080/swagger`

> The default SMS/Email providers log the OTP instead of sending it. In development
> `Auth:ReturnOtpInResponse=true` also returns the code in the API response so you can log in
> without a real gateway. **Set this to `false` in production** and register a real provider.

### EF Core migration commands (optional)
```bash
dotnet tool install --global dotnet-ef
dotnet ef database update -p WMS.Infrastructure -s WMS.API   # apply migrations manually
```

## 3. Run the frontend
```bash
cd frontend
npm install
npm run dev          # http://localhost:5173 (proxies /api -> :5080)
```
Log in with employee code `EMP-0001`; copy the displayed dev OTP code.

## 4. Run the tests
```bash
cd backend
dotnet test
```
`WMS.Tests` simulates the mandated final system test: create item → receive → issue (with
no-negative-stock enforcement) → transfer → asset assign/return → approval workflow execution.

## 5. End-to-end smoke test (against a running API)
```bash
./scripts/system-test.sh http://localhost:5080
```

## Architecture notes
- **Multi-tenancy:** every tenant-scoped entity derives from `TenantEntity` (carries `CompanyId`).
  Services filter by the authenticated user's `CompanyId`, resolved from the JWT.
- **Auditing:** `AuditableEntityInterceptor` stamps created/updated columns and converts deletes
  into soft deletes; `AuditService` writes explicit business audit rows (who/what/before/after/IP).
- **No negative stock:** enforced in `InventoryService` and by a DB `CHECK (Quantity >= 0)` constraint.
- **Approval workflow:** `Request → Approver → Execution`. Approving an issue/assignment request
  atomically performs the underlying stock issue or asset assignment.
- **Provider abstractions:** `INotificationSender` (SMS/Email), `IFileStorageService`,
  `IBarcodeService`, `IJwtTokenService` — all swappable via DI.

## Deployment (IIS)
1. `dotnet publish backend/WMS.API -c Release -o ./publish`
2. Install the **ASP.NET Core Hosting Bundle** on the server.
3. Point an IIS site at `./publish` (includes `web.config`).
4. Set `ConnectionStrings:DefaultConnection`, a strong `Jwt:SigningKey`, and
   `Auth:ReturnOtpInResponse=false` via environment variables or `appsettings.Production.json`.
5. Build the frontend (`npm run build`) and serve `frontend/dist` behind the same host or a CDN.
