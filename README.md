# VET POOINT – Veterinary Clinic Appointment & Patient Tracking System

A web application for a veterinary clinic: online appointment booking, pet records, vaccination tracking, and a clinic admin panel. Built for the Sakarya University *Web Programming* course, on top of a reusable multi-role business core (**BusinessCore**).

- **UI:** ASP.NET Core 10 MVC (Razor), Turkish and English
- **API:** REST API with DTOs and proper HTTP status codes
- **AI integration:** MCP server (`POST /mcp`) with 6 tools (4 read, 2 write)
- **Data:** PostgreSQL via Entity Framework Core + Npgsql

---

## 1. Prerequisites

| Tool | Version | Notes |
|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0 (see `global.json`) | `dotnet --version` |
| [PostgreSQL](https://www.postgresql.org/download/) | 14 or newer | Must be running; you need the `postgres` user's password |
| `dotnet-ef` | latest | `dotnet tool install --global dotnet-ef` |
| PowerShell | 5.1+ | Used by the database setup script (Windows) |

## 2. Install dependencies

From the repository root:

```powershell
dotnet restore VetPooint.slnx
dotnet tool install --global dotnet-ef    # skip if already installed
```

NuGet packages (EF Core, Npgsql, ASP.NET Core Identity, …) are restored automatically. Front-end libraries (jQuery, jquery-validate) ship inside `wwwroot`, so no `npm` step is needed.

## 3. Set up the database

One command creates the database, applies the migrations, installs the booking lock function, and stores the connection string in **User Secrets** (it is never written to a tracked file):

```powershell
.\scripts\setup-database.ps1 -PgPassword "<your postgres password>"
```

Options: `-PgHost`, `-PgPort`, `-PgUser`, `-Database` (default `vet_pooint`). Add `-RestoreFromCore` to also copy data from a local `business_core_dev` database.

What the script does:

1. Locates `psql` (adds the PostgreSQL `bin` folder to `PATH` for the session if needed).
2. Creates the `vet_pooint` database if it does not exist.
3. Saves `ConnectionStrings:BusinessCore` with `dotnet user-secrets`.
4. Applies the EF Core migrations (`dotnet ef database update`).
5. Runs `scripts/create-lock-function.sql`, which defines `public.lock_active_business(uuid)`. The booking service uses it to serialize concurrent bookings.

> If booking fails with `function lock_active_business(uuid) does not exist`, run the SQL file manually:
> `psql -U postgres -d vet_pooint -f scripts/create-lock-function.sql`

### Manual alternative

```powershell
dotnet user-secrets set "ConnectionStrings:BusinessCore" "Host=localhost;Port=5432;Database=vet_pooint;Username=postgres;Password=<password>" --project src\VetPooint.Web
dotnet ef database update --project src\BusinessCore.Infrastructure --startup-project src\VetPooint.Web
psql -U postgres -d vet_pooint -f scripts/create-lock-function.sql
```

## 4. Run

```powershell
dotnet run --project src\VetPooint.Web --launch-profile https
```

Open **https://localhost:7100** (HTTP on `http://localhost:5100` redirects). Use HTTPS: the session cookie is marked `Secure`.

In the Development environment, pending migrations and **demo data** (services, vets, members, pets, appointments) load automatically on first start (`Database:AutoMigrate`, `Seed:Demo`).

### Demo accounts

Password for all: `Demo123!`

| Role | Accounts (`@vetpooint.example`) |
|---|---|
| Admin | `admin` |
| Veterinarian | `elif`, `mehmet`, `zeynep` |
| Member (pet owner) | `ayse`, `hasan`, `berna` |

These are development-only placeholders. Change `Seed:DemoPassword` and `Mcp:ApiKeys` before any real deployment.

## 5. What was built

**Roles**

| Role | Can do |
|---|---|
| Admin | Manage services, vets, pets, vaccine records, appointments; approve/reject requests |
| Veteriner (vet) | See own appointments and patients (with search), complete or cancel appointments, record vaccinations |
| Üye (member) | Register, manage own pets, book appointments, cancel own bookings, view own history |

**Features**

- CRUD for services, vets, pets, vaccine records, and appointments
- Booking with **conflict detection that takes service duration into account**, backed by a PostgreSQL lock
- Approval flow: new appointments start as *Bekliyor* (pending); admin approves or rejects (a rejection reason is required)
- Ownership-based authorization: members only see and change their own pets and appointments (403 otherwise)
- Client-side (jquery-validate) and server-side (DataAnnotations) validation
- Admin panel, public landing page, registration and login
- Responsive layout (mobile drawer navigation)
- Turkish/English switch (`TR | EN` in the header; remembered in a cookie)

## 6. REST API

Endpoints live under `/api/...` and share the MVC cookie session (log in first). DTOs are used for all inputs and outputs; LINQ queries run in the services. The **/Teknik/API** page in the app lists the endpoints. The OpenAPI document is available in Development at `/openapi/v1.json`.

## 7. MCP server

`POST /mcp` speaks JSON-RPC 2.0 (`initialize`, `tools/list`, `tools/call`) with a Bearer key from `Mcp:ApiKeys` in `appsettings.Development.json`.

```powershell
curl -k https://localhost:7100/mcp `
  -H "Authorization: Bearer dev-mcp-key-ayse" `
  -H "Content-Type: application/json" `
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/list"}'
```

Each key maps to a user, so every tool call runs with that user's permissions. Six tools are exposed: four read-only (list services, free slots, my pets, my appointments) and two that change data (`randevu_olustur`, `randevu_iptal_et`).

## 8. Project structure

```
src/
  BusinessCore.Domain/          Entities and rules (incl. Veterinary/ for pets and vaccines)
  BusinessCore.Application/     Service contracts and result types
  BusinessCore.Infrastructure/  EF Core DbContext, configurations, migrations, services
  VetPooint.Web/                MVC app, REST API, MCP handler, views, static files
    Controllers/ Controllers/Api/ Mcp/ Views/ Localization/ Services/ wwwroot/
scripts/
  setup-database.ps1            One-step database setup
  create-lock-function.sql      Booking lock function
docs/
  requirements.md               Course requirements
  core/                         BusinessCore architecture and database notes
```

Layering: `Web → Application ← Infrastructure → Domain`. The web project never talks to the database directly; it goes through the BusinessCore services, which enforce permissions and business rules.

## 9. Configuration and security

- The connection string is read from `ConnectionStrings:BusinessCore` in **User Secrets**; nothing sensitive is committed. Do not put it in `appsettings*.json`.
- `appsettings.json` holds clinic settings (name, time zone, currency, business id). `appsettings.Development.json` holds dev-only switches and demo values.
- Password policy: at least 8 characters with upper-case, lower-case, and a digit.
- Forms use anti-forgery tokens; the auth cookie is marked `Secure`.

## 10. Troubleshooting

| Problem | Fix |
|---|---|
| `psql` not found | Add `C:\Program Files\PostgreSQL\<ver>\bin` to `PATH` |
| `dotnet ef` not found | `dotnet tool install --global dotnet-ef`, then reopen the terminal |
| Connection refused / auth failed | Check PostgreSQL is running; re-run the setup script with the right password |
| Browser certificate warning | `dotnet dev-certs https --trust` |
| `lock_active_business ... does not exist` | Run `scripts/create-lock-function.sql` against `vet_pooint` |
| Empty page / HTTP 400 on a form | Reload the page (anti-forgery token expired) and retry |
