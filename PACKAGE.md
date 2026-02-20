# Demarbit.Shared.Api

Shared ASP.NET Core API library for DDD/Clean Architecture projects providing configurable exception handling, correlation ID tracking, security headers, session resolution, and OpenAPI transformers.

- **Target framework:** .NET 10.0
- **Key dependencies:** `Demarbit.Shared.Application` (v1.0.4), `Demarbit.Shared.Domain` (v1.0.4), `Demarbit.Shared.Infrastructure` (v1.0.4), `Microsoft.AspNetCore.OpenApi` (v10.0.3)

---

## Quick Start

```csharp
// Program.cs — Service registration
builder.Services.AddSharedApi();

// Program.cs — Middleware pipeline
var app = builder.Build();

app.UseSharedApi();              // Security headers + Correlation ID + Global error handler

// Consumer-specific middleware:
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SessionResolutionMiddleware>();

// Endpoints:
app.MapControllers();
app.MapSharedHealthChecks();     // /healthz (liveness) + /readyz (readiness)

app.Run();
```

---

## Core Concepts

### Exception-to-ProblemDetails Mapping

All exceptions thrown in controllers are caught by a global `IExceptionFilter` and converted to RFC 7807 ProblemDetails responses. The mapping from exception types to HTTP status codes is configurable and ships with defaults for the `Demarbit.Shared` exception hierarchy:

| Exception Type | Status Code | Title |
|---|---|---|
| `ValidationFailedException` | 400 | Validation failed |
| `AppException` | 400 | Application error |
| `ForbiddenException` | 403 | Forbidden |
| `NotFoundException` | 404 | Not found |
| `ConflictException` | 409 | Conflict |
| `DomainException` | 422 | Domain rule violation |
| *(unmapped)* | 500 | Unexpected error |

Resolution walks the type hierarchy most-specific-first: a `NotFoundException` (which extends `AppException`) resolves to 404, not 400.

### Correlation ID Propagation

Every request gets an `X-Correlation-ID` header — either forwarded from the incoming request or generated as a new GUID. The ID is echoed on the response and available via `ICorrelationIdAccessor` throughout the DI scope.

### Security Headers

Sensible security response headers are applied to every response by default (HSTS, CSP, X-Frame-Options, etc.). Each header can be customized or disabled individually.

### Session Resolution

An optional `ISessionResolver` contract lets consuming projects resolve authenticated user identity from JWT claims and populate `ICurrentUserProvider` / `ICurrentTenantProvider`. If no resolver is registered, the middleware is a no-op.

### OpenAPI Transformers

Three document transformers clean up and customize the generated OpenAPI spec: custom document titles, removal of non-JSON content types, and proper schema representation for `Optional<T>` (PATCH semantics).

---

## Public API Reference

### Configuration (`Demarbit.Shared.Api.Configuration`)

#### `SharedApiOptions`

```csharp
public sealed class SharedApiOptions
{
    public ExceptionProblemDetailsMap ExceptionMapping { get; set; }
    public SecurityHeadersOptions SecurityHeaders { get; set; }
}
```

Top-level options container passed to `AddSharedApi()`. Both properties are pre-initialized with defaults.

#### `ExceptionProblemDetailsMap`

```csharp
public sealed class ExceptionProblemDetailsMap
{
    public ExceptionProblemDetailsMap Map<TException>(
        int statusCode,
        string title,
        string typeUri,
        Func<TException, string>? detailFactory = null) where TException : Exception;
}
```

Configurable mapping from exception types to ProblemDetails descriptors. Supports chaining. Register most-specific types first — order matters for hierarchy resolution.

- `Map<TException>(...)` — Registers a mapping. Returns `this` for chaining.
- `detailFactory` — Optional function to produce a custom detail message. If `null`, the exception's `Message` is used.
- `Resolve(Exception)` — *(internal)* Walks the type hierarchy to find the best match. Falls back to 500.

Default mappings for the Demarbit exception hierarchy are registered automatically by `AddSharedApi()`.

#### `ProblemDetailsDescriptor`

```csharp
public sealed class ProblemDetailsDescriptor
{
    public required int StatusCode { get; init; }
    public required string Title { get; init; }
    public required string TypeUri { get; init; }
    public string? Detail { get; init; }
}
```

Describes how an exception maps to a ProblemDetails response. Produced internally by `ExceptionProblemDetailsMap.Resolve()`.

#### `SecurityHeadersOptions`

```csharp
public sealed class SecurityHeadersOptions
{
    public string? XContentTypeOptions { get; set; }          // Default: "nosniff"
    public string? XFrameOptions { get; set; }                // Default: "DENY"
    public string? ReferrerPolicy { get; set; }               // Default: "strict-origin-when-cross-origin"
    public string? PermissionsPolicy { get; set; }            // Default: "geolocation=(), microphone=(), camera=()"
    public string? ContentSecurityPolicy { get; set; }        // Default: "default-src 'none'; frame-ancestors 'none'"
    public string? StrictTransportSecurity { get; set; }      // Default: "max-age=31536000; includeSubDomains"
    public string? XPermittedCrossDomainPolicies { get; set; }// Default: "none"
}
```

Set any property to `null` to disable that header.

### Constants (`Demarbit.Shared.Api.Constants`)

#### `HttpHeaders`

```csharp
public static class HttpHeaders
{
    public const string CorrelationId = "X-Correlation-ID";
    public const string XContentTypeOptions = "X-Content-Type-Options";
    public const string XFrameOptions = "X-Frame-Options";
    public const string ReferrerPolicy = "Referrer-Policy";
    public const string PermissionsPolicy = "Permissions-Policy";
    public const string ContentSecurityPolicy = "Content-Security-Policy";
    public const string StrictTransportSecurity = "Strict-Transport-Security";
    public const string XPermittedCrossDomainPolicies = "X-Permitted-Cross-Domain-Policies";
}
```

### Contracts (`Demarbit.Shared.Api.Contracts`)

#### `ICorrelationIdAccessor`

```csharp
public interface ICorrelationIdAccessor
{
    string? CorrelationId { get; }
}
```

Provides access to the current request's correlation ID from anywhere in the DI scope. Returns `null` outside an HTTP request scope. Registered automatically by `AddSharedApi()`.

#### `ISessionResolver`

```csharp
public interface ISessionResolver
{
    Task ResolveAsync(
        HttpContext context,
        ClaimsPrincipal user,
        ICurrentUserProvider userProvider,
        ICurrentTenantProvider tenantProvider);
}
```

Implement in the consuming project to resolve authenticated user identity from JWT claims. Called by `SessionResolutionMiddleware` after authentication succeeds. If no `ISessionResolver` is registered in DI, the middleware is a no-op.

- `ICurrentUserProvider` and `ICurrentTenantProvider` come from `Demarbit.Shared.Domain.Contracts`.

### Filters (`Demarbit.Shared.Api.Filters`)

#### `ProblemDetailsExceptionFilter`

```csharp
public sealed class ProblemDetailsExceptionFilter : IExceptionFilter
```

Primary constructor dependencies: `ILogger<ProblemDetailsExceptionFilter>`, `IWebHostEnvironment`, `ICorrelationIdAccessor`, `IOptions<SharedApiOptions>`.

Global exception filter registered automatically by `AddSharedApi()`. Converts exceptions to RFC 7807 ProblemDetails responses using `ExceptionProblemDetailsMap`. Every response includes `traceId` and `correlationId` extensions. `ValidationFailedException` responses include an `errors` extension with structured validation errors. In development, stack traces and inner exception details are included. Logs 4xx as warnings, 5xx as errors.

### Middleware (`Demarbit.Shared.Api.Middleware`)

#### `CorrelationIdMiddleware`

```csharp
public sealed class CorrelationIdMiddleware(RequestDelegate next)
```

Reads `X-Correlation-ID` from the incoming request header or generates a new GUID (`ToString("N")`). Stores the value in `HttpContext.Items` and echoes it on the response header. Registered automatically by `UseSharedApi()`.

#### `SecurityHeadersMiddleware`

```csharp
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IOptions<SecurityHeadersOptions> options)
```

Applies configurable security response headers to every request. Headers with `null` values are skipped. Registered automatically by `UseSharedApi()`.

#### `SessionResolutionMiddleware`

```csharp
public sealed class SessionResolutionMiddleware(RequestDelegate next)
```

Resolves the authenticated user's identity by delegating to an optional `ISessionResolver`. The resolver is injected as a nullable parameter — if not registered, the middleware is a no-op. Only invoked when `context.User.Identity?.IsAuthenticated == true`.

**Not registered automatically** — the consumer must add it explicitly after `UseAuthentication()` / `UseAuthorization()`:

```csharp
app.UseMiddleware<SessionResolutionMiddleware>();
```

### OpenApi Attributes (`Demarbit.Shared.Api.OpenApi.Attributes`)

#### `OpenApiGroupTitleAttribute`

```csharp
[AttributeUsage(AttributeTargets.Class)]
public sealed class OpenApiGroupTitleAttribute(string title) : Attribute
{
    public string Title { get; }
}
```

Assigns a human-readable title to a controller's OpenAPI group. Used by `CustomTitleTransformer` to generate document titles.

### OpenApi Transformers (`Demarbit.Shared.Api.OpenApi.Transformers`)

All transformers implement `IOpenApiDocumentTransformer` and are **not registered automatically** — the consumer adds them to their OpenAPI configuration.

#### `CustomTitleTransformer`

```csharp
public class CustomTitleTransformer(IOptions<OpenApiOptions> options) : IOpenApiDocumentTransformer
```

Sets the OpenAPI document title based on `OpenApiOptions.ApplicationName` and the document name. Transforms dot-separated document names into readable titles:
- `"clients"` → `"My API | Clients"`
- `"admin.users"` → `"My API | Users (Admin)"`

#### `RemoveUnnecessaryContentTypesTransformer`

```csharp
public class RemoveUnnecessaryContentTypesTransformer : IOpenApiDocumentTransformer
```

Removes non-JSON content types (`text/plain`, `application/*+json`, etc.) from request bodies and responses. Keeps only `application/json`.

#### `OptionalSchemaDocumentTransformer`

```csharp
public class OptionalSchemaDocumentTransformer : IOpenApiDocumentTransformer
```

Fixes OpenAPI schema generation for `Optional<T>` from `Demarbit.Shared.Application`. Replaces `OptionalOfString`, `OptionalOfInt32`, etc. wrapper schemas by inlining the inner type directly and marking the property as optional (not required). This is the correct representation for PATCH semantics.

### Options (`Demarbit.Shared.Api.Options`)

#### `OpenApiOptions`

```csharp
public class OpenApiOptions
{
    public string ApplicationName { get; set; } = "API";
}
```

Configures the application name used in OpenAPI document titles by `CustomTitleTransformer`.

### Extensions (`Demarbit.Shared.Api.Extensions`)

#### `ServiceCollectionExtensions`

```csharp
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSharedApi(
        this IServiceCollection services,
        Action<SharedApiOptions>? configure = null);
}
```

#### `WebApplicationExtensions`

```csharp
public static class WebApplicationExtensions
{
    public static WebApplication UseSharedApi(this WebApplication app);
    public static WebApplication MapSharedHealthChecks(this WebApplication app);
}
```

---

## Usage Patterns & Examples

### Basic Setup

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSharedApi();

var app = builder.Build();

app.UseSharedApi();
app.MapControllers();
app.MapSharedHealthChecks();

app.Run();
```

### Custom Exception Mappings

```csharp
builder.Services.AddSharedApi(options =>
{
    // Add custom mappings — register before default base types
    options.ExceptionMapping.Map<PaymentDeclinedException>(
        402, "Payment Required", "https://httpstatuses.io/402");

    // Custom detail factory
    options.ExceptionMapping.Map<RateLimitExceededException>(
        429, "Too Many Requests", "https://httpstatuses.io/429",
        ex => $"Retry after {ex.RetryAfterSeconds} seconds.");
});
```

### Customizing Security Headers

```csharp
builder.Services.AddSharedApi(options =>
{
    // Disable HSTS (e.g. for development)
    options.SecurityHeaders.StrictTransportSecurity = null;

    // Custom Content Security Policy
    options.SecurityHeaders.ContentSecurityPolicy = "default-src 'self'";
});
```

### Implementing Session Resolution

```csharp
// 1. Implement ISessionResolver in the consuming project:
internal sealed class AppSessionResolver(IUserRepository userRepo) : ISessionResolver
{
    public async Task ResolveAsync(
        HttpContext context,
        ClaimsPrincipal user,
        ICurrentUserProvider userProvider,
        ICurrentTenantProvider tenantProvider)
    {
        var authId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(authId, out var id))
        {
            var profile = await userRepo.FindByAuthIdAsync(id);
            if (profile is not null)
            {
                userProvider.SetUserId(profile.Id);
                tenantProvider.SetTenantId(profile.TenantId);
            }
        }
    }
}

// 2. Register in DI:
builder.Services.AddScoped<ISessionResolver, AppSessionResolver>();

// 3. Add middleware after authentication:
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SessionResolutionMiddleware>();
```

### Using the Correlation ID

```csharp
public class OrdersController(ICorrelationIdAccessor correlationId, HttpClient httpClient) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest request)
    {
        // Forward correlation ID to downstream services
        httpClient.DefaultRequestHeaders.Add("X-Correlation-ID", correlationId.CorrelationId);
        await httpClient.PostAsJsonAsync("https://payments-api/charge", request);
        return Ok();
    }
}
```

### Configuring OpenAPI Transformers

```csharp
// Register OpenApiOptions:
builder.Services.Configure<Demarbit.Shared.Api.Options.OpenApiOptions>(o =>
{
    o.ApplicationName = "My Service";
});

// Add OpenAPI with transformers:
builder.Services.AddOpenApi("clients", options =>
{
    options.AddDocumentTransformer<CustomTitleTransformer>();
    options.AddDocumentTransformer<RemoveUnnecessaryContentTypesTransformer>();
    options.AddDocumentTransformer<OptionalSchemaDocumentTransformer>();
});
```

### Using OpenApiGroupTitleAttribute

```csharp
[ApiExplorerSettings(GroupName = "admin.users")]
[OpenApiGroupTitle("User Management")]
[ApiController]
[Route("api/admin/users")]
public class UsersController : ControllerBase { }
// Document title becomes: "My Service | User Management (Admin)"
```

### Adding Readiness Health Checks

```csharp
// In DI setup — tag readiness checks with "ready":
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>(name: "database", tags: ["ready"])
    .AddNpgSql(connectionString, name: "postgres", tags: ["ready"]);

// In pipeline:
app.MapSharedHealthChecks();
// Exposes:
//   /healthz — liveness (self-check, always healthy)
//   /readyz  — readiness (database, external services)
```

---

## Integration Points

### Service Registration (`AddSharedApi`)

Registers the following into the DI container:

- `IOptions<SharedApiOptions>` — exception mapping + security header configuration
- `IOptions<SecurityHeadersOptions>` — security header values
- `ProblemDetailsExceptionFilter` — global MVC exception filter
- `ICorrelationIdAccessor` → `CorrelationIdAccessor` (scoped)
- `IHttpContextAccessor` (via `AddHttpContextAccessor()`)
- `OptionalJsonConverterFactory` — JSON converter for `Optional<T>` on controller JSON serialization
- Health check: `"self"` tagged `"live"` (always healthy)
- MVC controllers with the global exception filter applied

### Middleware Pipeline (`UseSharedApi`)

Registers middleware in this order:

1. **`SecurityHeadersMiddleware`** — outermost, applies security headers to all responses including errors
2. **`CorrelationIdMiddleware`** — reads/generates `X-Correlation-ID` before the error handler so error responses include it
3. **Global exception handler** — catches unhandled middleware pipeline exceptions and returns ProblemDetails (500)

### Health Check Endpoints (`MapSharedHealthChecks`)

- `GET /healthz` — Kubernetes liveness probe. Runs checks tagged `"live"`.
- `GET /readyz` — Kubernetes readiness probe. Runs checks tagged `"ready"`.

### What Is NOT Registered

`AddSharedApi()` does **not** register authentication, CORS, rate limiting, or OpenAPI. These are project-specific concerns the consumer configures separately.

`SessionResolutionMiddleware` is **not** added by `UseSharedApi()`. The consumer adds it explicitly after authentication middleware.

The OpenAPI transformers (`CustomTitleTransformer`, `RemoveUnnecessaryContentTypesTransformer`, `OptionalSchemaDocumentTransformer`) are **not** registered automatically. The consumer adds them to their OpenAPI configuration.

---

## Dependencies & Compatibility

### NuGet Dependencies

| Package | Version | Purpose |
|---|---|---|
| `Demarbit.Shared.Application` | 1.0.4 | Exception types (`AppException`, `ValidationFailedException`, `NotFoundException`, `ForbiddenException`, `ConflictException`), `OptionalJsonConverterFactory`, `ICurrentUserProvider` |
| `Demarbit.Shared.Domain` | 1.0.4 | `DomainException`, `ICurrentUserProvider`, `ICurrentTenantProvider` |
| `Demarbit.Shared.Infrastructure` | 1.0.4 | Transitive dependency |
| `Microsoft.AspNetCore.OpenApi` | 10.0.3 | `IOpenApiDocumentTransformer` and OpenAPI document types |

### Peer Dependencies

- Requires `Demarbit.Shared.Domain` contracts (`ICurrentUserProvider`, `ICurrentTenantProvider`) to be registered in DI if using `SessionResolutionMiddleware`.
- Requires the ASP.NET Core shared framework (`Microsoft.AspNetCore.App`).

### Required Middleware Order

```
UseSharedApi()                          ← must be first (security headers, correlation ID, error handler)
  ↓
UseCors() / UseRateLimiter()            ← consumer-specific
  ↓
UseAuthentication()
  ↓
UseAuthorization()
  ↓
UseMiddleware<SessionResolutionMiddleware>()  ← after auth, before controllers
  ↓
MapControllers()
MapSharedHealthChecks()
```
