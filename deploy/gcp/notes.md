# notes.md — GCP-specific code removed from Program.cs (Phase 4.3/4.4, 2026-08-25)

Two pieces of `Program.cs` existed only because of App Engine quirks. Both were removed/gated
for Railway; the exact code is preserved here in case the app returns to App Engine Flex.

## 1. Hand-rolled CORS middleware (removed in Phase 4.3)

**Why it existed**: App Engine Flexible's front end stripped the `Origin` header before requests
reached the app, so the standard ASP.NET `UseCors` middleware never saw a cross-origin request
and emitted no `Access-Control-Allow-*` headers. The workaround stamped permissive headers on
EVERY response (defaulting the origin to `https://app.suhamai.com` when the header was missing)
and answered all OPTIONS preflights with a catch-all route.

**Why it's gone**: Railway/any normal host passes `Origin` through, so the standard
`UseCors("MobileApp")` policy reading `CORS:AllowedOrigins` works. The workaround also had the
drawback of always sending `Access-Control-Allow-Credentials: true` with a reflected origin.
Reinstate this ONLY if a host provably strips Origin again.

Removed code, verbatim:

```csharp
// ============================================================================
// CORS HANDLER - Explicit headers because App Engine strips Origin header
// ============================================================================
string ResolveAllowedOrigin(string origin)
{
    string allowedOrigin = "https://app.suhamai.com";

    if (!string.IsNullOrEmpty(origin))
    {
        try
        {
            var uri = new Uri(origin);
            var host = uri.Host;

            if (host == "localhost" || host == "127.0.0.1" ||
                host.EndsWith(".booming-being-472504-s5.el.r.appspot.com") ||
                host == "booming-being-472504-s5.el.r.appspot.com" ||
                host == "suhamai.com" || host == "www.suhamai.com" ||
                host == "api.suhamai.com" || host == "app.suhamai.com")
            {
                allowedOrigin = origin;
            }
            else
            {
                Log.Debug("CORS - Unknown origin, using default: {Origin}", origin);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "CORS URI parse error for: {Origin}", origin);
        }
    }

    return allowedOrigin;
}

void ApplyCorsHeaders(IHeaderDictionary headers, string allowedOrigin)
{
    headers["Access-Control-Allow-Origin"] = allowedOrigin;
    headers["Access-Control-Allow-Credentials"] = "true";
    headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, DELETE, PATCH, OPTIONS";
    headers["Access-Control-Allow-Headers"] = "Content-Type, Authorization, X-Requested-With, Accept, Origin, Cookie";
    headers["Access-Control-Max-Age"] = "86400";
    headers["Access-Control-Expose-Headers"] = "Content-Length, Content-Type";
    headers["Vary"] = "Origin";
}

app.Use(async (context, next) =>
{
    var origin = context.Request.Headers["Origin"].ToString();
    var allowedOrigin = ResolveAllowedOrigin(origin);
    
    // Set CORS headers for all requests
    ApplyCorsHeaders(context.Response.Headers, allowedOrigin);
    
    await next();
});
```

```csharp
// NOTE: Built-in CORS disabled - custom middleware handles CORS above
// because App Engine Flexible strips the Origin header before it reaches the app.
// app.UseCors("MobileApp");
```

```csharp
app.MapMethods("/{**corsPreflight}", new[] { "OPTIONS" }, (HttpContext context) =>
{
    var origin = context.Request.Headers["Origin"].ToString();
    var allowedOrigin = ResolveAllowedOrigin(origin);
    ApplyCorsHeaders(context.Response.Headers, allowedOrigin);
    return Results.NoContent();
});
```

The old hardcoded origin list from the (bypassed) `AddCors` policy, for reference when
populating `CORS__AllowedOrigins__N` on a GCP return: localhost/127.0.0.1 on 3000/5000/8080,
`https://booming-being-472504-s5.el.r.appspot.com`,
`https://suhamai-api-dot-booming-being-472504-s5.el.r.appspot.com`,
`https://suhamai-web-dot-booming-being-472504-s5.el.r.appspot.com`,
`https://suhamai.com`, `https://www.suhamai.com`, `https://api.suhamai.com`,
`https://app.suhamai.com`.

## 2. Cloud SQL Proxy connection-string rewrite (gated in Phase 4.4)

**Why it existed**: on App Engine Flex the container reached Cloud SQL through an in-container
`cloud_sql_proxy` on `localhost:1433` (see `app.yaml` beta_settings), so in Production the app
ignored `ConnectionStrings:SqlServer` and rebuilt the connection string from `Database:*` keys.

**Why it's gated**: Railway also runs with `ASPNETCORE_ENVIRONMENT=Production`, and the rewrite
would silently discard the real connection string. It now fires only when BOTH
`Database:Provider=SqlServer` AND `Database:UseCloudSqlSocket=true` (default false; set in this
folder's app.yaml). Original ungated code:

```csharp
// For GCP Cloud SQL, use TCP connection through Cloud SQL Proxy in production
if (builder.Environment.IsProduction())
{
    var instanceConnectionName = builder.Configuration["Database:InstanceConnectionName"];
    var databaseName = builder.Configuration["Database:DatabaseName"];
    var username = builder.Configuration["Database:Username"];
    var password = builder.Configuration["Database:Password"];

    // SQL Server on Cloud SQL uses TCP through Cloud SQL Proxy (localhost:1433)
    connectionString = $"Server=localhost,1433;Database={databaseName};User Id={username};Password={password};TrustServerCertificate=true;Encrypt=true;";
}
```
