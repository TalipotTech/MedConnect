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
# /data/logs). Railway mounts volumes root-owned, so the Railway service sets
# RAILWAY_RUN_UID=0: the entrypoint then fixes /data ownership as root and drops to
# `app` via setpriv before starting dotnet — the API process itself never runs as root.
# Plain `docker run` starts as `app` (USER below) and skips straight to dotnet.
RUN mkdir -p /data/uploads /data/logs && \
    chown -R app:app /app /data
USER app

ENV ASPNETCORE_ENVIRONMENT=Production

# Railway injects PORT; default 8080 for local docker runs.
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS "http://localhost:${PORT:-8080}/health" || exit 1

ENTRYPOINT ["/bin/sh", "-c", "if [ \"$(id -u)\" = 0 ]; then mkdir -p /data/uploads /data/logs && chown app:app /data /data/uploads /data/logs && exec setpriv --reuid=app --regid=app --init-groups dotnet MedConnect.API.dll --urls http://0.0.0.0:${PORT:-8080}; fi; exec dotnet MedConnect.API.dll --urls http://0.0.0.0:${PORT:-8080}"]
