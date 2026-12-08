---
name: dotnet-conventions
description: Code conventions for the weather solution - layering, dependency injection, model binding, routing quirks, the weather cache pattern, shared JsonSerializerOptions, test naming, secrets, and formatting. Use when writing or modifying any C# in weather-backend, weather-application, weather-repository, weather-domain, or the test projects.
---

# C# conventions in this solution

These are the patterns the existing code follows. Match them rather than
importing habits from elsewhere.

## Layering

`weather-backend` → `weather-application` + `weather-repository` → `weather-domain`.

Domain never depends on the API. Keep that direction intact.

**Controllers coordinate; they do not compute.** Logic belongs in a service under
`weather-backend/Services/` behind an interface in `Services/Interfaces/`,
registered in `AddWeatherApi` (`weather-backend/Hosting/WeatherApiServices.cs`). `weather-application` and
`weather-repository` register their own services through their
`DependencyInjection.cs`.

Controllers reach data through a service, not a repository. Repositories are
purpose-named, one per store, each with its own interface file:
`weather-repository/City/` (`ICityRepository`), `EmailCode/`
(`IEmailCodeRepository`), `Music/` (`IMusicRepository`). `MusicController` is the
one deliberate exception - a demo of cancelling its own load.

## Dependency injection

Constructor-inject and null-guard:

```csharp
_client = client ?? throw new ArgumentNullException(nameof(client));
```

Newer files use primary constructors (`CityController(ICityList cityList)`) and
still guard. Either is fine; guard regardless.

The host uses minimal hosting (`Program.cs` + `Hosting/`). Configuration read
while registering services is evaluated **before** a test host's
`ConfigureAppConfiguration` overrides apply, so tests cannot change it. Prefer
binding options (`services.Configure<T>(section)`) and reading `IOptions<T>` or
`IConfiguration` when the value is used. When a registration genuinely has to
branch on config (optional Redis, Postgres), tests swap the service with
`ConfigureTestServices` instead.

## Model binding

Be explicit. Use `[FromQuery]`, `[FromRoute]`, `[FromBody]`, and `[Required]`
rather than relying on `[ApiController]` inference - inference for complex types
is the thing that surprises people: without an attribute a complex parameter is
inferred `[FromBody]`, so `EncryptionController.EncryptMessage` marks its
`EncryptMessageRequest` parameter `[FromQuery]` (its properties then bind from
`?message=` with no prefix).

Put constraints on the parameter as data annotations (`[Required]`,
`[Range(1, 500)]` on `CityController.GetCities`'s `num`) rather than hand-rolled
checks: `[ApiController]` turns a violation into a standard `400`
`ValidationProblemDetails` before the action runs, and Swashbuckle writes the
bounds into `api.yaml`.

Give parameters real defaults where the API has one (`units = WeatherUnit.Metric`,
`countryCode = "us"`) instead of special-casing null downstream.

Request and response DTOs live in `weather-backend/Contracts/` - `Requests/`
(namespace `weather_backend.Contracts.Requests`) and `Responses/`
(`weather_backend.Contracts.Responses`). Types shared across projects live in
`weather-domain/`. Use `record` with `required` init-only properties for request
bodies.

Never return a database row from an action. DynamoDB entities
(`weather-repository/Entities/`) and Dapper rows (`weather-backend/Models/Academic.cs`)
are mapped to a response record in `Contracts/Responses/` first (each has a
static `From(...)`), so a column or attribute rename cannot change the wire shape.

Persistence types stay in `weather-repository/`; `weather-domain` has no AWS SDK
reference and must not gain one.

## Declaring outcomes

Every action declares all of its outcomes with `[ProducesResponseType]`, failures
included, and carries `<summary>` / `<param>` / `<returns>` / `<response>` XML doc
comments.

These are not decoration - Swashbuckle turns both into `api.yaml`, and the
declared failure codes tell `bruno-collection-sync` which negative cases deserve
their own request.

Do **not** declare `429` or `500`. Every action can produce both (rate limiter,
`GlobalExceptionHandler`), so `StandardErrorResponsesConvention`
(`weather-backend/Hosting/`, registered in `AddWeatherApi`) adds them as
`ProblemDetails` to every controller. Do not copy a class-level
`[ProducesResponseType(429)]`/`(500)` pair onto new controllers.

### One error shape

Every failure body is `ProblemDetails` (or `ValidationProblemDetails` from model
validation) - never a bare string or an anonymous object. Build hand-mapped ones
with `ProblemResults` (`weather-backend/Http/`): `ServiceUnavailable(title, detail)`
for `503`, `BadGateway(title, detail)` for `502`, `Create(status, title, detail)`
otherwise. The one deliberate exception is `PrimeNumberController`'s documented
`400 "Not enabled"` plain string.

## Routing

Routing in this repo is deliberately mixed, so choose rather than copy:

- Literal class-level prefix - `[Route("city")]`, `[Route("api/email")]`,
  `[Route("phone-number")]`.
- `[Route("[controller]")]` derives the prefix from the class name minus the
  `Controller` suffix. `LanguageTranslatorController` → `/api/LanguageTranslator`,
  and that casing is what clients must send.
- **A method-level route with a leading `/` is absolute** and discards the class
  prefix entirely. `WeatherForecastController` and `AcademicController` have no
  class-level route at all - every action carries an absolute one (`/weather/*`,
  `/academic`). Adding a class-level route there would change nothing, and a
  relative method route would then pick it up.

Prefer an explicit literal class-level route with relative method routes for new
work. Reserve absolute method routes for holding an existing public URL stable.

## Weather lookups go through the cache

Follow `WeatherForecastController.GetOrFetchAsync`:

1. Generate a cache key from the request DTO via `IWeatherCacheService.GenerateCacheKey`.
2. Call `IWeatherCacheService.GetOrFetchAsync(key, token => fetch(token), cancellationToken)`. It is
   backed by `HybridCache`: a hit returns the cached value, and concurrent misses for the same key
   share one upstream call. Failures are never cached. Don't hand-roll a get-then-set.
3. Pass the action's `CancellationToken` through - HybridCache only cancels the shared fetch once
   every waiting caller has gone.
4. Map upstream failures by what they mean, not by exception type alone:
   - `HttpRequestException` with status `404` → `404`; with status `400` → `400`
     ProblemDetails. Those are the only caller-attributable outcomes.
   - Any other `HttpRequestException` (a rejected API key, upstream throttling, a
     5xx, or no status at all) → `502` ProblemDetails.
   - `TimeoutRejectedException` / `BrokenCircuitException` from the resilience
     pipeline → `503` ProblemDetails. This applies to any upstream behind
     `AddStandardResilienceHandler`, not just weather - `GeolocationController.GetLocation`
     maps them the same way.
   - Everything else is a server fault: do **not** catch it. Let it reach
     `GlobalExceptionHandler`, which answers `500` without echoing exception text.

Never return `ex.Message` in a response body - exception text names
configuration keys and can carry request URLs, and the OpenWeatherMap key travels
in the query string.

TTL is one hour and the key covers the whole query, units and language included -
so changing any parameter is a different cache entry.

The shared `IMemoryCache` is size-limited in **approximate bytes**
(`WeatherApiServices.SharedMemoryCacheSizeLimitBytes`). Anything else written to it must call
`SetSize` with a byte estimate, not `1`.

## Shared JsonSerializerOptions

Use `Constants.DefaultJsonOptions` and `Constants.CamelCaseJsonOptions`. Do not
`new` up options per call: `System.Text.Json` caches serialisation metadata per
options object, so a fresh instance throws that cache away. They are `static
readonly` fields rather than properties for exactly this reason.

Integration tests deserialise with `Constants.CamelCaseJsonOptions` to match what
the API emits.

## Tests

xunit + NSubstitute across all three test projects. Name tests
`Method_WhenCondition_ShouldOutcome`.

- Service-level unit tests → `weather-test/Services/`.
- Controller behaviour → `Weather.API.IntegrationTests/Controllers/`, one test
  class per controller. New controllers are expected to keep that one-to-one.

Cover the failure branches you declared with `[ProducesResponseType]`, not just
the happy path.

See the `dotnet-test` skill for running them.

## Secrets

Secrets come from AWS Parameter Store through `ISecretService` / `AllSecrets`.
Never commit credentials. `weather-infra/secret-variables.tfvars` is gitignored
and must stay that way.

## Formatting

`.editorconfig` at the repo root is authoritative. CI runs
`dotnet format --verify-no-changes` as a non-blocking step - run it before
pushing.
