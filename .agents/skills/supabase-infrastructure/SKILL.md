---
name: Supabase Infrastructure Conventions
description: >
  Standards for Supabase infrastructure: PostgreSQL schema, Row-Level Security, Edge Functions,
  Realtime, Storage, and Auth. This skill MUST be consulted before creating or modifying any
  database schema, migration, Edge Function, or Supabase configuration.
---

# Supabase Infrastructure Conventions

> **Mandate**: Before creating or modifying ANY database schema, migration, Edge Function,
> RLS policy, or Supabase configuration, consult this skill and verify compliance.

> **Related skills:**
> - For C# backend patterns → `csharp-backend`
> - For design patterns (Repository, Observer) → `design-patterns`
> - For monorepo layout → `project-architecture`

---

## 1 · Database Schema

### 1.1 Naming Conventions

| Element | Convention | Example |
|---|---|---|
| Tables | `snake_case`, plural | `properties`, `deal_events`, `property_attributes` |
| Columns | `snake_case` | `purchase_price`, `created_at`, `is_estimate` |
| Primary keys | `id` (UUID, `gen_random_uuid()`) | `id uuid default gen_random_uuid() primary key` |
| Foreign keys | `{referenced_table_singular}_id` | `property_id`, `user_id`, `deal_id` |
| Indexes | `idx_{table}_{columns}` | `idx_properties_postal_code` |
| Constraints | `chk_{table}_{description}` | `chk_valuations_positive_price` |
| Enums | `snake_case` type name | `deal_status`, `property_type`, `afa_method` |

### 1.2 Standard Columns

| Rule | Every table MUST include these columns: |
|---|---|

```sql
id          uuid        default gen_random_uuid() primary key,
created_at  timestamptz default now() not null,
updated_at  timestamptz default now() not null
```

### 1.3 Soft Delete (Where Applicable)

| Rule | Tables with user-visible data (deals, properties) use soft delete. Audit tables (deal_events, price_history) are append-only, never deleted. |
|---|---|

```sql
deleted_at  timestamptz  -- null = active, non-null = soft-deleted
```

### 1.4 UUID for All Primary Keys

| Rule | ALL tables use UUID primary keys. No serial integers. |
|---|---|
| **Why** | UUIDs are globally unique, safe for distributed systems, and don't leak record counts. |

### 1.5 Use PostgreSQL Enums

| Rule | Enumerated values (deal status, property type, AfA method) MUST use PostgreSQL `CREATE TYPE ... AS ENUM`. No stringly-typed enum columns. |
|---|---|

```sql
CREATE TYPE deal_status AS ENUM (
  'sourced', 'valued', 'triaged', 'dismissed', 'interesting',
  'deep_dive', 'offer', 'purchased'
);

CREATE TYPE afa_method AS ENUM (
  'linear_2', 'linear_2_5', 'linear_3', 'degressive_5'
);
```

---

## 2 · Row-Level Security (RLS)

### 2.1 RLS is Mandatory

| Rule | **Every table** MUST have RLS enabled. No exceptions. |
|---|---|
| **Why** | Without RLS, any authenticated user can read/write any row. This is a critical security vulnerability. |

```sql
ALTER TABLE properties ENABLE ROW LEVEL SECURITY;
```

### 2.2 Policy Naming

| Rule | Policies follow `{action}_{table}_{description}` naming. |
|---|---|

```sql
CREATE POLICY select_properties_own
  ON properties FOR SELECT
  USING (user_id = auth.uid());

CREATE POLICY insert_properties_own
  ON properties FOR INSERT
  WITH CHECK (user_id = auth.uid());
```

### 2.3 User Isolation

| Rule | Users can ONLY access their own data. Every user-facing table must have a `user_id` column with policies filtering on `auth.uid()`. |
|---|---|

### 2.4 Service Role for Backend

| Rule | The C# backend uses the `service_role` key to bypass RLS for cross-user operations (e.g., scraping jobs that discover properties for multiple users). Client-side access always goes through RLS. |
|---|---|

---

## 3 · Migrations

### 3.1 Migration Naming

| Rule | Migrations follow `YYYYMMDDHHMMSS_description_in_snake_case.sql` format. |
|---|---|

```
20260301180000_create_properties_table.sql
20260301180100_create_property_attributes_table.sql
20260301180200_add_deal_status_enum.sql
```

### 3.2 Idempotent Migrations

| Rule | Migrations SHOULD be idempotent where possible. Use `IF NOT EXISTS` for CREATE statements. |
|---|---|

### 3.3 No Data in Schema Migrations

| Rule | Schema migrations (DDL) and data migrations (DML) are separate files. Never mix `CREATE TABLE` with `INSERT INTO` in the same migration. |
|---|---|

### 3.4 Always Include Rollback

| Rule | Every migration file should document the rollback SQL in a comment block, even if rollbacks are rarely executed. |
|---|---|

```sql
-- Migration: Create properties table
CREATE TABLE IF NOT EXISTS properties ( ... );

-- Rollback:
-- DROP TABLE IF EXISTS properties;
```

---

## 4 · Edge Functions (Deno)

### 4.1 Purpose

| Rule | Edge Functions are used for: scraping triggers, webhook handlers, scheduled jobs (via `pg_cron`), and lightweight HTTP proxying. Heavy business logic belongs in the C# backend. |
|---|---|

### 4.2 Naming Conventions

| Rule | Edge Function names use `kebab-case` matching their purpose. |
|---|---|

```
scrape-immoscout
scrape-kensington
webhook-deal-update
cron-daily-enrichment
```

### 4.3 Error Handling

| Rule | Edge Functions MUST return proper HTTP status codes and handle errors gracefully. Use try/catch with structured error responses. |
|---|---|

```typescript
Deno.serve(async (req) => {
  try {
    const result = await processRequest(req);
    return new Response(JSON.stringify(result), {
      headers: { "Content-Type": "application/json" },
      status: 200,
    });
  } catch (error) {
    console.error("Edge Function error:", error);
    return new Response(JSON.stringify({ error: error.message }), {
      headers: { "Content-Type": "application/json" },
      status: 500,
    });
  }
});
```

### 4.4 Secrets Management

| Rule | API keys (Gemini, proxy service) are stored as Supabase secrets, accessed via `Deno.env.get()`. Never hard-coded. |
|---|---|

---

## 5 · Realtime

### 5.1 Channel Naming

| Rule | Realtime channels follow `{resource}:{user_id}` pattern. |
|---|---|

```
deals:550e8400-e29b-41d4-a716-446655440000
properties:550e8400-e29b-41d4-a716-446655440000
```

### 5.2 Use Cases

| Channel | Event | Purpose |
|---|---|---|
| `deals:{userId}` | `INSERT`, `UPDATE` | New deal discovered, status changed, price drop detected |
| `properties:{userId}` | `UPDATE` | Property enrichment complete, new attributes available |
| `scraping_jobs:{userId}` | `UPDATE` | Scraping job status update (running → complete → error) |

### 5.3 RLS Applies to Realtime

| Rule | Realtime channels respect RLS policies. A user can only subscribe to changes on rows they can `SELECT`. |
|---|---|

---

## 6 · Storage

### 6.1 Bucket Structure

| Bucket | Access | Content |
|---|---|---|
| `property-images` | Private (signed URLs) | Property photos, thumbnails |
| `exposes` | Private | PDF exposés uploaded by user or scraped |
| `user-documents` | Private | Financial documents (OCR input) |

### 6.2 Signed URLs

| Rule | All private bucket access uses signed URLs with expiration (default: 1 hour). Never make buckets public unless explicitly required. |
|---|---|

### 6.3 File Naming

| Rule | Files are stored with structured paths: `{user_id}/{property_id}/{filename}`. |
|---|---|

---

## 7 · Auth

### 7.1 Auth Provider

| Rule | Supabase Auth is the single auth provider. JWT tokens are used for all API calls. |
|---|---|

### 7.2 User ID Source

| Rule | The canonical user ID is `auth.uid()` from the JWT. Never store or trust user IDs from request bodies. |
|---|---|

### 7.3 Protected Routes

| Rule | All API endpoints (except health checks) require a valid JWT. Edge Functions verify JWT unless explicitly configured otherwise. |
|---|---|

---

## 8 · Scheduled Jobs (`pg_cron`)

### 8.1 Job Naming

| Rule | Cron jobs follow `{frequency}_{action}` naming. |
|---|---|

```sql
SELECT cron.schedule(
  'daily_scrape_trigger',
  '0 6 * * *',  -- 6 AM UTC daily
  $$SELECT net.http_post(
    url := 'https://project-ref.supabase.co/functions/v1/scrape-immoscout',
    headers := '{"Authorization": "Bearer ' || current_setting('app.settings.service_role_key') || '"}'::jsonb
  )$$
);
```

### 8.2 Monitoring

| Rule | Every cron job logs its start, completion, and any errors to a `cron_job_log` table for observability. |
|---|---|

---

## 9 · Performance

### 9.1 Indexes

| Rule | Every foreign key and frequently-filtered column MUST have an index. |
|---|---|

```sql
CREATE INDEX idx_property_attributes_property_id ON property_attributes(property_id);
CREATE INDEX idx_property_attributes_key ON property_attributes(key);
CREATE INDEX idx_deals_user_id_status ON deals(user_id, status);
CREATE INDEX idx_properties_dedup_hash ON properties(dedup_hash);
```

### 9.2 Materialized Views for EAV

| Rule | For performance-critical property listing queries, create materialized views that pivot EAV attributes into flat columns. Refresh on a schedule or trigger. |
|---|---|

### 9.3 Connection Pooling

| Rule | Use Supabase's built-in PgBouncer connection pooling. The C# backend should connect via the pooled connection string. |
|---|---|

---

## 10 · Pre-Flight Checklist

**Before modifying any Supabase resource, verify:**

- [ ] RLS enabled on all new tables (§2.1)
- [ ] RLS policies created for SELECT, INSERT, UPDATE, DELETE (§2.2)
- [ ] `user_id` column exists for user-scoped tables (§2.3)
- [ ] Standard columns included (`id`, `created_at`, `updated_at`) (§1.2)
- [ ] UUIDs for all primary keys (§1.4)
- [ ] Migration named correctly and is idempotent (§3.1, §3.2)
- [ ] Foreign key indexes created (§9.1)
- [ ] Edge Function secrets not hard-coded (§4.4)
- [ ] Realtime channels follow naming convention (§5.1)
- [ ] Storage buckets are private with signed URLs (§6.2)

---

## 11 · Enforcement Rules

1. **RLS First** — Before writing any application code that queries a new table, verify RLS is enabled and policies exist.
2. **Migration Review** — Every migration should be reviewed for rollback documentation and idempotency.
3. **No Direct DB Access from Flutter** — The Flutter client uses the Supabase client SDK for auth and realtime, but business logic queries go through the C# backend REST API.
4. **Run Advisors** — After DDL changes, run Supabase security and performance advisors to catch missing RLS or missing indexes.
