-- ============================================================================
-- ClinicFlow PostgreSQL 17 Production Schema & Strategic Indexing Blueprint
-- ============================================================================
CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE EXTENSION IF NOT EXISTS btree_gist;

-- 1. Enforce zero overlapping active appointments per doctor at the DB engine level.
--    Even under concurrent HTTP bursts, PostgreSQL rejects overlapping tstzrange
--    with SQLSTATE 23P01 (mapped to HTTP 409 Conflict by GlobalExceptionHandler).
ALTER TABLE IF EXISTS appointments
    DROP CONSTRAINT IF EXISTS excl_appointments_no_doctor_overlap;

ALTER TABLE IF EXISTS appointments
    ADD CONSTRAINT excl_appointments_no_doctor_overlap
    EXCLUDE USING gist (
        "DoctorId" WITH =,
        tstzrange("ScheduledStartUtc", "ScheduledEndUtc", '[)') WITH &&
    )
    WHERE ("Status" NOT IN (4, 5) AND "IsDeleted" = false);

-- 2. BRIN index on append-only audit_logs timestamp (tiny footprint for multi-million-row tables)
CREATE INDEX IF NOT EXISTS ix_audit_logs_timestamp_brin
    ON audit_logs USING brin ("TimestampUtc");

-- 3. Verification queries (run after seeding data to validate Index-Only & Bitmap Index Scans)
-- EXPLAIN (ANALYZE, BUFFERS)
-- SELECT "Id", "PatientId", "Status", "ScheduledStartUtc", "ScheduledEndUtc"
-- FROM appointments
-- WHERE "DoctorId" = '<doctor-uuid>'
--   AND "ScheduledStartUtc" >= '2026-11-28T00:00:00Z'
--   AND "ScheduledStartUtc" <  '2026-11-29T00:00:00Z'
--   AND "IsDeleted" = false;
