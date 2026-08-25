# MedConnect API — Railway image (Phase 4.2).
# Build context = MedConnect.API/ (set the Railway service Root Directory accordingly).
# No Cloud SQL proxy here — that was App Engine-only (deploy/gcp/Dockerfile.appengine).

# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY MedConnect.API.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish -c Release -o /app/publish

# ---------- Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# curl only, for the HEALTHCHECK (aspnet:8.0 doesn't ship it)
RUN apt-get update && \
    apt-get install -y --no-install-recommends curl && \
    rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# Non-root: the aspnet:8.0 image ships user `app` (UID 1654, $APP_UID). /data is the
# Railway volume mount point (Storage__LocalPath=/data/uploads, Serilog file sink
# /data/logs). If volume writes fail with permission errors on Railway, set the
# service variable RAILWAY_RUN_UID=0 (see deploy/railway/README.md).
RUN mkdir -p /data/uploads /data/logs && \
    chown -R app:app /app /data
USER app

ENV ASPNETCORE_ENVIRONMENT=Production

# Railway injects PORT; default 8080 for local docker runs.
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS "http://localhost:${PORT:-8080}/health" || exit 1

ENTRYPOINT ["/bin/sh", "-c", "exec dotnet MedConnect.API.dll --urls http://0.0.0.0:${PORT:-8080}"]
