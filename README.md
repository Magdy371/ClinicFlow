# ClinicFlow — Refactored Outpatient Clinic System (.NET 11 & C# 15)

Modernized Clean Architecture implementation of ClinicFlow targeting **.NET 11** (`net11.0`) and **C# 15** with **PostgreSQL 17**, **HybridCache + Redis**, and **Permission-Based RBAC**.

> **LTS Note:** To target **.NET 10 LTS** instead of `.NET 11` (STS), update `<TargetFramework>net10.0</TargetFramework>` and `<LangVersion>14.0</LangVersion>` in `Directory.Build.props` and align `11.0.0` package versions in `Directory.Packages.props` to `10.0.0`.

## Quick Start (Docker Compose)

```bash
docker compose up --build
```

- **API:** `http://localhost:8080`
- **OpenAPI Spec:** `http://localhost:8080/openapi/v1.json`
- **Health Checks:** `GET /health/live` and `GET /health/ready`
- **Dev Bootstrap Admin:** `admin@clinicflow.local` / `ChangeMe!12345`

## Local Development (.NET 11 SDK)

```bash
# 1. Start PostgreSQL & Redis
docker compose up -d postgres redis

# 2. Build & run unit tests
dotnet test ClinicFlow.sln

# 3. Apply PostgreSQL exclusion constraint & BRIN index after first startup/migration
psql "Host=localhost;Port=5432;Database=clinicflow;Username=clinicflow;Password=clinicflow_dev" -f database/init_schema_and_indexes.sql

# 4. Run the API
dotnet run --project src/ClinicFlow.API
```

See [ARCHITECTURE.md](ARCHITECTURE.md) for the full system design, PostgreSQL indexing matrix, HybridCache invalidation strategy, and RBAC permission model.
