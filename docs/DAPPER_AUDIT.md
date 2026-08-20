# DAPPER_AUDIT.md — raw-SQL portability audit (Phase 1.4 / 1.4b)

> Audited 2026-08-21 during the Postgres migration. All four Dapper repositories were
> rewritten to run on **both** providers through `IDbConnectionFactory` + `SqlDialect`
> ([Data/DbConnectionFactory.cs](../MedConnect.API/Data/DbConnectionFactory.cs)).
> The two medicine-cache repositories are **MongoDB**, not Dapper — no SQL to audit.

## The one finding that affected every query

EF created the columns with **quoted PascalCase** names (`"UserId"`), but the Dapper SQL
used **unquoted** `UserId`. SQL Server matches that case-insensitively; PostgreSQL folds
unquoted identifiers to lowercase (`userid`) → every single query would fail on Postgres.
Fix used everywhere: double-quote all column identifiers — valid on both engines
(SQL Server ADO.NET connections default to `QUOTED_IDENTIFIER ON`; table names are
already lowercase). This also sidesteps the `patients` spatial-index Msg 1934 gotcha
for hand-run sqlcmd (see MIGRATION_PLAN 1.4 note).

## Portable rewrites (no dialect branch needed)

| T-SQL-ism | Where it was | Portable replacement |
|---|---|---|
| `GETUTCDATE()` | OtpRepository (valid-check), ProviderRepository | `@NowUtc` / `@CreatedAt` parameter computed in C# (`DateTime.UtcNow`) |
| `DATEADD(DAY, -7, GETUTCDATE())` | OtpRepository.CleanupExpiredAsync | `@CutoffUtc` parameter |
| `CAST(CreatedAt AS DATE) = CAST(GETUTCDATE() AS DATE)` | ProviderRepository.GetTodayScansCountAsync | half-open range `>= @DayStartUtc AND < @DayEndUtc` (also index-friendly) |
| bit literals `IsActive = 1`, `IsUsed = 0` | all repos | `@IsActive` / `@IsUsed` bool parameters (Dapper maps bool → bit/boolean) |
| `OFFSET n ROWS FETCH NEXT n ROWS ONLY` | PrescriptionRefRepository paging | kept as-is — SQL-standard, supported by both engines |
| `SELECT @Id` after uuid insert | OtpRepository.CreateAsync | dropped; the Guid is generated in C# |

## Dialect-branched fragments (`SqlDialect`)

| Concern | SQL Server | PostgreSQL/PostGIS |
|---|---|---|
| Point from params | `geography::Point(@Latitude, @Longitude, 4326)` | `ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography` (note the **argument order swap**) |
| Extract lat / lng | `col.Lat` / `col.Long` | `ST_Y(col::geometry)` / `ST_X(col::geometry)` |
| Distance (meters) | `col.STDistance(point)` | `ST_Distance(col, point)` (both return meters for geography) |
| Generated int id | `; SELECT CAST(SCOPE_IDENTITY() AS INT)` | ` RETURNING "Id"` |

## File-by-file

- `Repositories/ProviderRepository.cs` — quoting everywhere; shared SELECT column list built once with dialect lat/lng; create/update use `GeographyPoint`; nearby-search uses `DistanceMeters`; identity via `ReturnInsertedId`; today-scans uses UTC day range. ✅ rewritten
- `Repositories/CommonRepositories.cs` / `OtpRepository` — quoting; `@NowUtc`, `@CutoffUtc`, bool params. ✅ rewritten
- `Repositories/CommonRepositories.cs` / `PrescriptionRefRepository` — quoting; `ReturnInsertedId`; paging kept. ✅ rewritten
- `Repositories/CommonRepositories.cs` / `AuditLogRepository` — quoting only. ✅ rewritten
- `Repositories/EnhancedMedicineCacheRepository.cs`, `Repositories/BasicMedicineCacheRepository.cs` — MongoDB (`IMongoDatabase`), listed in the original 1.4 scope by mistake. ✅ n/a
- `Services/DatabaseSeeder.cs` — was raw T-SQL; replaced by EF seeder in 1.5b (out of audit scope as planned). ✅

## Residual risks to watch in 1.6+ smoke tests

- Npgsql maps `timestamp with time zone` only from `DateTime` values with `Kind=Utc` — every timestamp parameter here is `DateTime.UtcNow`(-derived), so OK; new code must keep doing that.
- `Provider.DocumentUrls` is stored as a plain string column on both providers (JSON blob) — no change, but don't assume `nvarchar` semantics in future SQL.
- The nearby-provider search (`SearchNearbyAsync`) has no PostGIS spatial index yet (`CREATE INDEX ... USING GIST ("Location")`); fine at current data volumes, revisit before launch.
