# CLAUDE.md

.NET 10 weather API (`weather-backend`) wrapping OpenWeatherMap with an in-memory
response cache, plus utility endpoints, a CLI, and Terraform infra. Deployed to
AWS Elastic Beanstalk via `aws-dotnet-deploy`.

## Layout

| Path                            | What lives there                                    |
| ------------------------------- | --------------------------------------------------- |
| `weather-backend/`              | ASP.NET Core API - controllers, services, hosted services |
| `weather-backend/Contracts/`    | API request and response DTOs (`Requests/`, `Responses/`) |
| `weather-application/`          | Application services (`EncryptionService`)          |
| `weather-repository/`           | Data access - city repository, DynamoDB entities                  |
| `weather-domain/`               | Plain domain entities (`City`, `Coordinate`) - no persistence types |
| `Weather.CLI/`                  | Console app - algorithm scratchpad                  |
| `weather-test/`                 | API unit tests                                      |
| `Weather.API.IntegrationTests/` | API integration tests                               |
| `Weather.CLI.UnitTests/`        | CLI unit tests                                      |
| `test-shared/`                  | Test helpers linked into both unit test projects (`RecordingLogger`) |
| `weather-infra/`                | Terraform - DynamoDB, IAM, Parameter Store          |
| `weather-backend.Deployment/`   | Generated `aws-dotnet-deploy` CDK project           |
| `bruno/`                        | Bruno API collection - the endpoint catalogue       |
| `database/`                     | Local DynamoDB / SQL Server / Postgres containers   |

`weather-backend` → `weather-application` + `weather-repository` →
`weather-domain`. Domain never depends on the API, and holds no AWS SDK or
database types. Actions return records from `Contracts/Responses/`, never rows.

## Skills

In `.claude/skills/`. They carry conventions that are not obvious from the code -
prefer them over improvising.

| Skill                   | Use when                                                      |
| ----------------------- | ------------------------------------------------------------- |
| `bruno-collection-sync` | **Any** endpoint is added, renamed, removed, or has its route, verb, params, or body changed |
| `add-api-endpoint`      | Adding a controller or action - the full checklist            |
| `dotnet-conventions`    | Writing or modifying any C# here                              |
| `dotnet-test`           | Running tests or checking coverage                            |
| `openapi-docs`          | Regenerating `api.yaml`                                       |
| `commit-changes`        | Committing - straight to `main`, never pushed, only this change's paths |

## Endpoint changes require the Bruno sync skill

`bruno/` holds one request per HTTP endpoint plus negative cases for documented
failure branches, in Bruno's OpenCollection YAML format (`opencollection.yml`,
one `.yml` per request). It is committed and expected to stay correct.

**Any change to a route, HTTP verb, query/route parameter, or request body must
invoke `bruno-collection-sync` in the same change.** Do not hand-write request
`.yml` files from memory. This covers endpoints registered outside controllers too, such
as `MapHealthChecks("/health")` in `weather-backend/Hosting/WeatherApiPipeline.cs`.

The same change should regenerate `api.yaml` - the `pre-commit` hook does this
automatically once hooks are installed (`git config core.hooksPath .githooks`).

## Commands

Run the API - `http://localhost:5000` / `https://localhost:5001`, Swagger at
`/swagger` in Development:

```bash
dotnet run --project weather-backend/weather-backend.csproj
```

```bash
dotnet build --configuration Release
```

Tests and coverage: see the `dotnet-test` skill.

## Node is installed via fnm

Node comes from [fnm](https://github.com/Schniz/fnm), which puts it on `PATH`
through a per-shell hook - so `node --version` fails in a non-interactive shell
even though Node is installed. Activate it first (`default` is Node 22):

```bash
eval "$(fnm env --shell bash)" && fnm use default
```

Nothing in the .NET build, test, or deploy path needs Node. It is only used for
tooling such as the Bruno CLI.

## Never hand-edit

- `api.yaml` - generated; regenerate with the `openapi-docs` skill
- `weather-backend/Assets/Generated` - AWS Translate output
- `weather-backend.Deployment/cdk.out`, `out/`, `coverage/`, `bin/`, `obj/`

## Gotchas

- `GET /weather` is **legacy** and **uncached** - every call spends OpenWeatherMap
  quota. Never use it for smoke or load testing. It sends no email; the daily
  digest email comes from the `Scheduler` hosted service at 22:00 UTC.
- `GET /city/all` reads `weather-backend/Assets/city.list.json`, a gitignored 40 MB file,
  and answers `503` without it. In Development, `CityListDownloadService` downloads it at
  startup when it is missing. The deploy workflow runs `scripts/download-city-list.sh`
  instead, and stops the deploy if the download is not usable.
- `GET /api/prime-number` is gated behind the `primenumber` ConfigCat flag and
  returns `400 "Not enabled"` when off.
- `POST /api/LanguageTranslator/generate` is a deliberate no-op - the AWS
  Translate call is commented out so test runs do not spend credits.
- `GET /api/email/code` and `GET /api/music/song-title` return fixed placeholder values
  for now; neither has a data store.
- `KafkaController` is entirely commented out.
- `GET /api/email/code` needs an `X-Api-Key` header matching `EmailCode:ApiKey`
  (env var `EmailCode__ApiKey`; set from the `EMAIL_CODE_API_KEY` GitHub secret on
  deploy). With no key configured it answers `503`.
- `GET /academic` reads Postgres via `ConnectionStrings:Academic` and answers `503`
  when it is unset (as in production). The local container is defined in
  `weather-backend/database/docker-compose.yml`, which is gitignored because it
  holds the database password - it exists only on the author's machine, so a fresh
  clone has to supply its own (a `postgres` service whose
  `/docker-entrypoint-initdb.d/` mounts `weather-backend/database/create/`, which
  is committed). Dapper maps rows onto
  `Models/Academic` (column names, `ACNUM` etc.); the response is
  `AcademicResponse` with camelCase names (`academicNumber`, `familyName`, ...).
