# ClinicFlow System Design & Refactoring Blueprint (.NET 11 & C# 15)

## 1. Legacy Codebase Audit vs. Refactored Target

| Area | Legacy `ClinicFlow.zip` | Refactored `ClinicFlow` (.NET 11 / C# 15) |
| :--- | :--- | :--- |
| **Runtime & Language** | `.NET 8.0` (End of Support: Nov 10, 2026) | [`.NET 11.0`](https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/) + [`C# 15`](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15) (centralized in `Directory.Build.props`; 1-line toggle to `net10.0` LTS) |
| **Solution Hygiene** | Duplicate `.sln` files, `WeatherForecast`, `Class1.cs`, `.txt` notes | Single root `ClinicFlow.sln`, Central Package Management (`Directory.Packages.props`), zero boilerplate |
| **Database** | Planned SQL Server; no persistence implemented | **PostgreSQL 17** via [`Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0`](https://www.nuget.org/packages/npgsql.entityframeworkcore.postgresql/) with UUIDv7 PKs, `xmin` concurrency, `jsonb`, and soft-delete filters |
| **Database Indexing** | None | Covering B-Tree (`INCLUDE`), Partial Indexes, GIN Trigram (`pg_trgm`), GIN `jsonb_path_ops`, BRIN, and `btree_gist` Exclusion Constraints |
| **Caching** | None | Two-tier L1 Memory + L2 Redis via [`Microsoft.Extensions.Caching.Hybrid 11.0.1`](https://www.nuget.org/packages/Microsoft.Extensions.Caching.Hybrid) with stampede protection and tag invalidation |
| **Access Control** | None (`UseAuthorization()` only) | JWT Bearer + Refresh Token Rotation + Dynamic Permission-Based RBAC (`IAuthorizationPolicyProvider`) + Multi-Clinic Tenant Isolation |
| **Compliance & Ops** | None | Transactional `AuditLog` EF Core Interceptor, RFC 9457 `ProblemDetails`, Rate Limiting, Idempotent Booking, Health Checks |

---

## 2. High-Level System Architecture

```mermaid
flowchart TB
    Client["Web / Mobile / Clinic Portal"] --> RL["ASP.NET Core 11 Rate Limiter"]
    RL --> Auth["JWT Auth + Dynamic RBAC Policy Handler"]
    Auth --> API["ClinicFlow.API (Minimal APIs + FluentValidation)"]
    API --> App["ClinicFlow.Application (Use Cases & Result<T>)"]
    App --> Domain["ClinicFlow.Domain (Entities, Invariants, State Machine)"]
    App --> Cache["HybridCache (L1 In-Memory)"]
    Cache <--> Redis[("Redis 7 (L2 Distributed Cache)")]
    App --> Repo["EF Core 11 Repositories + Audit Interceptor"]
    Repo --> PG[("PostgreSQL 17 (B-Tree, Covering, Partial, GIN, GiST)")]
```

---

## 3. PostgreSQL Database Indexing Strategy

Every index is mapped to a specific clinical read/write workload:

| Table | Index / Constraint | Type | Purpose & Query Pattern |
| :--- | :--- | :--- | :--- |
| `patients` | `ux_patients_clinic_mrn_active` | Unique Partial B-Tree | Enforces unique MRN per clinic only for `is_deleted = false` |
| `patients` | `ix_patients_last_name_trgm`, `ix_patients_first_name_trgm` | GIN (`gin_trgm_ops`) | Sub-millisecond `ILIKE '%term%'` patient search |
| `appointments` | `ix_appointments_doctor_schedule_covering` | Covering B-Tree (`INCLUDE`) | **Index-Only Scan** for doctor daily schedule without heap fetches |
| `appointments` | `ix_appointments_clinic_status_start` | Composite Partial B-Tree | Clinic reception check-in queue & status dashboards |
| `appointments` | `ux_appointments_idempotency_key` | Unique Partial B-Tree | Prevents duplicate bookings on client network retries |
| `appointments` | `excl_appointments_no_doctor_overlap` | `EXCLUDE USING gist` (`btree_gist`) | **Engine-level race-free prevention** of overlapping doctor time slots |
| `medical_records` | `ix_emr_vitals_gin` | GIN (`jsonb_path_ops`) | Fast containment queries (`@>`) on flexible structured vitals |
| `inventory_items` | `ix_inventory_low_stock_partial` | Partial B-Tree | Indexes *only* `quantity_on_hand <= reorder_threshold` for instant reorder alerts |
| `audit_logs` | `ix_audit_logs_timestamp_brin` | BRIN | Ultra-compact time-range scans over append-only compliance logs |

### Why UUIDv7 Primary Keys?
All entities initialize `Id = Guid.CreateVersion7()`. Unlike random UUIDv4 keys that cause random B-Tree page splits and write amplification in PostgreSQL, UUIDv7 embeds a 48-bit millisecond timestamp prefix so inserts append sequentially to the right edge of B-Tree indexes.

---

## 4. Two-Tier Caching Strategy (`HybridCache` + Redis)

- **L1 (In-Process Memory)**: 30-second local TTL eliminates Redis network round-trips on hot reads (e.g., RBAC permission lookups, active doctor daily schedules).
- **L2 (Redis 7)**: 3–15 minute shared TTL across horizontally scaled API replicas.
- **Cache-Stampede Protection**: Built into `HybridCache`—concurrent misses for the same key coalesce into a single PostgreSQL query.
- **Deterministic Key & Tag Namespace**:
  - `clinicflow:v1:rbac:user:{userId}:permissions` -> Tag: `rbac:user:{userId}`
  - `clinicflow:v1:clinic:{clinicId}:patient:{patientId}` -> Tags: `clinic:{clinicId}`, `patient:{patientId}`
  - `clinicflow:v1:doctor:{doctorId}:schedule:{yyyy-MM-dd}` -> Tags: `clinic:{clinicId}`, `doctor:{doctorId}:schedule`
- **Invalidation**: Write paths call `RemoveByTagAsync(...)` immediately after `SaveChangesAsync`, preventing stale schedules or revoked permissions.

---

## 5. Role-Based Access Control (RBAC) & Tenant Isolation

1. **Permission-Decoupled RBAC**: Endpoints authorize against atomic permissions (e.g., `.RequirePermission(Permissions.MedicalRecordsWrite)`), not hardcoded role names.
2. **Immediate Revocation**: `PermissionAuthorizationHandler` resolves effective permissions through `HybridCache` rather than trusting long-lived permission claims inside the JWT. Revoking a role and invalidating `rbac:user:{userId}` takes effect immediately.
3. **Multi-Clinic Tenant Guard**: Every clinic-scoped route enforces `user.IsSuperAdmin || user.ClinicId == clinicId` so staff from Clinic A cannot query Clinic B's patients or EMRs.
4. **Refresh Token Rotation**: Access tokens expire in 15 minutes; refresh tokens are stored as SHA-256 hashes in PostgreSQL and rotated on every refresh.
