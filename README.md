# ClinicFlow — Outpatient Clinic Management System (.NET 11 & C# 15)

ClinicFlow is a modernized, Clean Architecture backend for multi-clinic outpatient operations, refactored from a legacy `.NET 8` scaffold to [**.NET 11**](https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/) and [**C# 15**](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15). It combines **PostgreSQL** with strategic database indexing, two-tier **HybridCache + Redis** caching, and **permission-based RBAC** with multi-clinic tenant isolation.

> **LTS Alternative:** To target **.NET 10 LTS** instead of `.NET 11` (STS), change `<TargetFramework>net10.0</TargetFramework>` and `<LangVersion>14.0</LangVersion>` in `Directory.Build.props` and align the `11.0.0` package versions in `Directory.Packages.props` to `10.0.0`.

## Architecture & Tech Stack

| Layer / Concern | Implementation |
| :--- | :--- |
| **Runtime & Language** | [.NET 11.0](https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/) + [C# 15](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15) with Central Package Management (`Directory.Packages.props`) |
| **Architecture** | Clean Architecture (`Domain` → `Application` → `Infrastructure` → `API` + `Tests`) |
| **Database** | PostgreSQL 17 via [Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0](https://www.nuget.org/packages/npgsql.entityframeworkcore.postgresql/) with UUIDv7 PKs, `xmin` optimistic concurrency, global soft-delete filters, and `jsonb` |
| **Database Indexing** | Covering B-Tree (`INCLUDE`), Partial Indexes, GIN Trigram (`pg_trgm`), GIN `jsonb_path_ops`, BRIN on audit logs, and `btree_gist` Exclusion Constraints (zero double-booking) |
| **Caching** | L1 In-Memory + L2 Redis via [Microsoft.Extensions.Caching.Hybrid 11.0.1](https://www.nuget.org/packages/Microsoft.Extensions.Caching.Hybrid) and [StackExchangeRedis 11.0.0](https://www.nuget.org/packages/Microsoft.Extensions.Caching.StackExchangeRedis) with stampede protection & tag invalidation |
| **Security & RBAC** | [JWT Bearer 11.0.0](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer), SHA-256 refresh token rotation, [BCrypt.Net-Next 4.2.0](https://www.nuget.org/packages/BCrypt.Net-Next/), dynamic `IAuthorizationPolicyProvider` permission policies, and clinic-level tenant guards |
| **API & Operations** | Minimal APIs, [FluentValidation 12.2.0](https://www.nuget.org/packages/fluentvalidation.dependencyinjectionextensions/), [Microsoft.AspNetCore.OpenApi 11.0.0](https://www.nuget.org/packages/Microsoft.AspNetCore.OpenApi), RFC 9457 `ProblemDetails`, built-in Rate Limiting, transactional `AuditLog` interceptor, and Health Checks |

## Project Structure

```text
ClinicFlow-Refactored/
├── ClinicFlow.sln
├── Directory.Build.props                # Shared net11.0 / C# 15 / nullable settings
├── Directory.Packages.props             # Central NuGet version management
├── Dockerfile                           # Multi-stage .NET 11 container build
├── docker-compose.yml                   # PostgreSQL 17 + Redis 7 + API stack
├── ARCHITECTURE.md                      # Deep-dive system design & indexing blueprint
├── database/
│   └── init_schema_and_indexes.sql      # PostgreSQL btree_gist exclusion & BRIN DDL
├── src/
│   ├── ClinicFlow.Domain/               # Entities, enums, RBAC permissions, domain rules
│   ├── ClinicFlow.Application/          # Use-case services, DTOs, validators, cache keys
│   ├── ClinicFlow.Infrastructure/       # EF Core DbContext, indexes, HybridCache, JWT/RBAC
│   └── ClinicFlow.API/                  # Minimal API endpoints, middleware, rate limiting
└── tests/
    └── ClinicFlow.Tests/                # xUnit domain, RBAC, and cache key tests
```

## Key System Design Highlights

### 1. PostgreSQL Indexing Strategy
- **Zero Double-Booking (`btree_gist`)**: `excl_appointments_no_doctor_overlap` uses `EXCLUDE USING gist` over `("DoctorId", tstzrange("ScheduledStartUtc", "ScheduledEndUtc", '[)'))` to reject overlapping doctor bookings at the database engine level (`SQLSTATE 23P01` → HTTP `409 Conflict`).
- **Covering Index (`INCLUDE`)**: `ix_appointments_doctor_schedule_covering` enables Index-Only Scans for doctor daily schedules.
- **GIN Trigram Search (`pg_trgm`)**: `ix_patients_last_name_trgm` and `ix_patients_first_name_trgm` accelerate `ILIKE '%term%'` patient lookups.
- **Partial Indexes**: Active-only unique MRN per clinic (`"IsDeleted" = false`), idempotent booking keys (`"IdempotencyKey" IS NOT NULL`), and low-stock inventory alerts (`"QuantityOnHand" <= "ReorderThreshold"`).
- **BRIN & JSONB GIN**: BRIN index on append-only `audit_logs("TimestampUtc")` and `jsonb_path_ops` GIN index on `medical_records("VitalsJson")`.

### 2. Two-Tier Caching (`HybridCache` + Redis)
- **L1 (Memory, 30s)** + **L2 (Redis, 3–15m)** with built-in cache-stampede protection.
- Deterministic, tenant-namespaced keys (`clinicflow:v1:clinic:{clinicId}:patient:{patientId}`, `clinicflow:v1:doctor:{doctorId}:schedule:{yyyy-MM-dd}`, `clinicflow:v1:rbac:user:{userId}:permissions`).
- Immediate tag invalidation (`RemoveByTagAsync`) on mutations and role changes.

### 3. Permission-Based RBAC & Tenant Isolation
- Built-in roles: `SuperAdmin`, `ClinicAdmin`, `Doctor`, `Nurse`, `Receptionist`, `BillingClerk`, `Patient`.
- Endpoints authorize against atomic permissions (e.g., `patients:write`, `emr:write`, `appointments:schedule`) resolved live through `HybridCache` so revocations take effect immediately.
- Clinic-scoped routes enforce `user.IsSuperAdmin || user.ClinicId == clinicId`.

---

## Prerequisites & Setup on openSUSE

### 1. Install .NET 11 SDK & C# 15 on openSUSE

Installing the **.NET 11 SDK** automatically installs the **C# 15 compiler**, the `dotnet` CLI, and the ASP.NET Core 11 runtime (no separate C# installation is required).

#### Option A: Official Microsoft Script (Recommended for openSUSE Tumbleweed & Leap)

Uses the official [Microsoft `dotnet-install.sh` script](https://learn.microsoft.com/en-us/dotnet/core/install/linux-scripted-manual):

```bash
# 1. Install required native runtime libraries
sudo zypper refresh
sudo zypper install -y libicu krb5 libopenssl3

# 2. Download and run the official .NET 11 SDK installer
curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 11.0

# 3. Add .NET to PATH (append to ~/.bashrc or ~/.zshrc)
echo 'export DOTNET_ROOT="$HOME/.dotnet"' >> ~/.bashrc
echo 'export PATH="$PATH:$DOTNET_ROOT:$DOTNET_ROOT/tools"' >> ~/.bashrc
source ~/.bashrc

# 4. Verify installation
dotnet --info
```

#### Option B: Via `zypper` (openSUSE Package Manager)

Follow [Microsoft Learn — Install .NET on openSUSE](https://learn.microsoft.com/en-us/dotnet/core/install/linux-opensuse):

```bash
sudo zypper refresh
sudo zypper install -y dotnet-sdk-11.0
dotnet --list-sdks
```

*(Optional for VS Code: install the **C# Dev Kit** extension `ms-dotnettools.csdevkit`.)*

### 2. Install PostgreSQL on openSUSE

Per the [openSUSE PostgreSQL Wiki](https://en.opensuse.org/SDB:PostgreSQL), install the server and `postgresql-contrib` (required for `pg_trgm` and `btree_gist`):

```bash
# 1. Install PostgreSQL server, client, and contrib extensions
sudo zypper refresh
sudo zypper install -y postgresql postgresql-server postgresql-contrib

# 2. Enable and start PostgreSQL (initializes /var/lib/pgsql/data automatically on openSUSE)
sudo systemctl enable --now postgresql
sudo systemctl status postgresql

# 3. Create the ClinicFlow database user, database, and required extensions
sudo -u postgres psql -c "CREATE USER clinicflow WITH PASSWORD 'clinicflow_dev';"
sudo -u postgres psql -c "CREATE DATABASE clinicflow OWNER clinicflow;"
sudo -u postgres psql -d clinicflow -c "CREATE EXTENSION IF NOT EXISTS pg_trgm;"
sudo -u postgres psql -d clinicflow -c "CREATE EXTENSION IF NOT EXISTS btree_gist;"
```

**Important openSUSE Authentication Note:**
If `localhost` TCP connections fail with `Ident authentication failed`, edit `/var/lib/pgsql/data/pg_hba.conf` and change `ident` to `scram-sha-256` for `127.0.0.1/32` and `::1/128`, then reload:

```bash
sudo systemctl reload postgresql
```

### 3. Install Redis (or Valkey) on openSUSE (Optional for Native Run)

```bash
sudo zypper install -y redis
sudo systemctl enable --now redis@default
```

*(Alternatively, run PostgreSQL and Redis via Docker Compose while running the API natively.)*

---

## How to Run the Project

### Option 1: Full Stack with Docker Compose (Fastest)

```bash
docker compose up --build
```

- **API Base URL:** `http://localhost:8080`
- **OpenAPI Spec:** `http://localhost:8080/openapi/v1.json`
- **Health Checks:** `GET /health/live` and `GET /health/ready`

### Option 2: Run Natively on openSUSE

```bash
# 1. Restore packages and run unit tests
dotnet restore ClinicFlow.sln
dotnet test ClinicFlow.sln

# 2. Start the API (Development mode auto-creates schema and seeds RBAC roles + default clinic)
dotnet run --project src/ClinicFlow.API

# 3. Apply PostgreSQL exclusion constraint & BRIN index (in a second terminal)
psql "Host=localhost;Port=5432;Database=clinicflow;Username=clinicflow;Password=clinicflow_dev" \
  -f database/init_schema_and_indexes.sql
```

### Default Development Bootstrap Credentials

| Field | Value |
| :--- | :--- |
| **Email** | `admin@clinicflow.local` |
| **Password** | `ChangeMe!12345` |
| **Role** | `SuperAdmin` |

## Core API Endpoints

| Method | Route | Required Permission | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/auth/login` | Public (Rate-Limited) | Authenticate and receive JWT + Refresh Token |
| `POST` | `/api/v1/auth/refresh` | Public (Rate-Limited) | Rotate refresh token and issue new JWT |
| `POST` | `/api/v1/auth/staff` | `users:manage` | Provision clinic staff with an RBAC role |
| `GET` | `/api/v1/clinics/{clinicId}/patients` | `patients:read` | Trigram-indexed patient search (paginated) |
| `GET` | `/api/v1/clinics/{clinicId}/patients/{patientId}` | `patients:read` | Fetch patient (HybridCache L1/L2 backed) |
| `POST` | `/api/v1/clinics/{clinicId}/patients` | `patients:write` | Register a new patient (unique active MRN) |
| `GET` | `/api/v1/clinics/{clinicId}/appointments/doctors/{doctorId}/daily` | `appointments:read` | Doctor daily schedule (covering index + cache) |
| `POST` | `/api/v1/clinics/{clinicId}/appointments` | `appointments:schedule` | Idempotent, overlap-safe appointment booking |
| `PATCH` | `/api/v1/clinics/{clinicId}/appointments/{appointmentId}/status` | `appointments:manage_status` | State-machine status transition |
| `GET` | `/api/v1/clinics/{clinicId}/medical-records/patients/{patientId}` | `emr:read` | Patient EMR history |
| `POST` | `/api/v1/clinics/{clinicId}/medical-records` | `emr:write` | Create clinical EMR entry with `jsonb` vitals |
