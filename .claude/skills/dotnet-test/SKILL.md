---
name: dotnet-test
description: Runs the weather solution's test suites the same way CI does - API unit tests, CLI unit tests, and integration tests - with optional Cobertura coverage collection. Use when asked to run the tests, run unit or integration tests, check coverage, or verify a change builds and passes before committing.
---

# Running the tests

The solution has three separate test projects and CI runs each with its own
`dotnet test` invocation from its own working directory. Running `dotnet test`
at the solution root works but hides which suite failed and mixes the coverage
output, so mirror the CI layout.

## Project map

| Project                        | Kind              | Needs external services |
| ------------------------------ | ----------------- | ----------------------- |
| `weather-test`                 | API unit tests    | no                      |
| `Weather.CLI.UnitTests`        | CLI unit tests    | no                      |
| `Weather.API.IntegrationTests` | API integration   | no - config only, see below |

All three are xunit + NSubstitute on .NET 10, with `coverlet.collector` for
coverage.

## Fast loop

Build once, then run the two dependency-free suites:

```bash
dotnet build --configuration Release
```

```bash
dotnet test weather-test --no-build --configuration Release
```

```bash
dotnet test Weather.CLI.UnitTests --no-build --configuration Release
```

Use `--no-build` only when the build above succeeded and nothing changed since;
drop it if in doubt.

To run a single test or class:

```bash
dotnet test weather-test --filter "FullyQualifiedName~WeatherCacheServiceTest"
```

## Integration tests

These spin up the real host through `CustomWebApplicationFactory<Program>`, but
the tests substitute the AWS and ConfigCat clients they exercise, so they pass
with no AWS credentials and only a placeholder ConfigCat key. The host still has
to start, which needs:

- a non-empty `ConfigCat:Key` - `AddFeatureFlags` throws on an empty one. The
  tracked `appsettings.Development.json` / `appsettings.Production.json` carry a
  `{{REPLACE_ME_CONFIG_CAT_SDK_KEY}}` placeholder, which is enough; a
  `ConfigCat__Key` environment variable overrides it.
- an AWS region - `appsettings.Development.json` sets `us-east-1`, and the tests
  that switch to Production set `AWS:Region` themselves.

```bash
dotnet test Weather.API.IntegrationTests --configuration Release
```

CI passes the UAT ConfigCat key as `ConfigCat__Key` (from the
`CONFIG_CAT_SDK_KEY_UAT` secret), but it is not needed for a green run, and
configures no AWS credentials. The `api.yaml` check after them
(`scripts/generate-openapi-docs.sh`) likewise only needs a non-empty
`ConfigCat:Key`.

A failure here is a real failure. If one complains about credentials, Parameter
Store or DynamoDB, a test has reached a real AWS client - fix the test's
substitution rather than supplying credentials.

## With coverage

This is what CI runs:

```bash
dotnet test weather-test --no-build --no-restore --configuration Release --collect:"XPlat Code Coverage" --results-directory ./coverage
```

Each project writes `coverage/<guid>/coverage.cobertura.xml` under its own
directory. Coverage is uploaded to Codecov (`wmundev/weather`) from the
`coverage` job, which merges the unit and integration artifacts - so a local
number from one project alone will read lower than the badge.

The root `/coverage` directory is gitignored.

## Formatting gate

CI also runs, as a non-blocking step:

```bash
dotnet format --verify-no-changes --verbosity diagnostic
```

Run it before pushing. Formatting rules come from `.editorconfig` at the repo
root.

## Reporting results

State plainly which suites ran, which passed, and which were skipped for missing
credentials. Do not describe a change as verified if only the unit tests ran and
the change touched a controller - controllers are covered by
`Weather.API.IntegrationTests`.
