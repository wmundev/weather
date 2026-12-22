---
name: bruno-collection-sync
description: Keeps the Bruno API collection in bruno/ in lockstep with the controllers in weather-backend/Controllers/. Use whenever an HTTP endpoint is added, renamed, removed, or has its route, verb, parameters, or request body changed - and whenever asked to audit, update, refresh, or check the Bruno collection or API request collection.
---

# Bruno collection sync

The Bruno collection at `bruno/` is the hand-maintained, executable catalogue of
every HTTP endpoint this API exposes. It has to be updated in the same change
that touches an endpoint, otherwise it silently rots.

This skill audits the collection against the controllers and fixes the drift.

## When this runs

Run it whenever any of these happen:

- A new action method or controller is added.
- A `[Route]`, `[HttpGet]`/`[HttpPost]`/etc. attribute changes.
- A query parameter, route parameter, or request-body DTO is added, removed, or
  renamed.
- A response shape changes in a way the collection asserts on.
- Someone asks to audit or refresh the collection.

## Step 1 - Build the endpoint inventory from source

Enumerate every routable action. Do not trust the existing collection as the
starting point; derive the truth from code each time.

```bash
rg -n "Http(Get|Post|Put|Patch|Delete)|\[Route\(" weather-backend/Controllers --glob '!*.cs.bak'
```

For each controller, resolve the full path by combining:

- The class-level `[Route(...)]`. `[Route("[controller]")]` expands to the class
  name minus the `Controller` suffix (`LanguageTranslatorController` →
  `LanguageTranslator`), and Bruno must use that exact casing.
- The method-level `[Route(...)]`. **A leading `/` makes it absolute** and
  discards the class-level prefix. `WeatherForecastController` (`/weather/*`) and
  `AcademicController` (`/academic`) have no class-level route and use absolute
  method routes throughout.

Also capture, per action:

- HTTP verb.
- `[FromQuery]` parameters, their defaults, and whether `[Required]`.
- `[FromRoute]` parameters.
- `[FromBody]` DTO shape (find the record/class in `weather-backend/Contracts/Requests/`).
- Declared `[ProducesResponseType]` status codes, which tell you which negative
  cases are worth a request of their own. `429` and `500` are added to every
  action by `StandardErrorResponsesConvention` and do not need requests.

Skip anything fully commented out (`KafkaController` currently is) - but leave a
note in the folder docs if a whole controller is disabled.

Endpoints registered outside controllers count too. `Hosting/WeatherApiPipeline.cs` maps
`/health` via `endpoints.MapHealthChecks("/health")`; check for new
`Map*` calls there as well.

## Step 2 - Diff against the collection

```bash
rg -n "^\s*(method|url):" bruno --glob '*.yml' --glob '!environments/**'
```

Produce three lists:

1. **Missing** - in the controllers, absent from `bruno/`.
2. **Stale** - in `bruno/`, no longer in the controllers (route renamed or action
   deleted).
3. **Drifted** - present in both, but the verb, path, params, or body no longer
   match.

Report all three before changing anything.

## Step 3 - Apply the changes

### Adding a request

Place it in the folder that matches its controller. If no folder fits, create
one with a `folder.yml` whose `seq` is one higher than the current maximum.

Filenames are kebab-case and describe the scenario, not the route
(`validate-phone-number-invalid.yml`, not `phone-2.yml`).

The collection uses Bruno's **OpenCollection YAML** format (`opencollection.yml`
at the root, one `.yml` per request, `folder.yml` per folder,
`environments/*.yml`). The legacy `.bru` format is gone - do not add `.bru`
files; the CLI ignores them in a YAML collection.

Template - keep the key order (`info`, `http`, `runtime`, `settings`, `docs`):

```yaml
info:
  name: Human Readable Name
  type: http
  seq: <next free seq in this folder>

http:
  method: GET
  url: "{{baseUrl}}/some/path/:pathParam?queryParam=value"
  params:
    - name: queryParam
      value: value
      type: query
    - name: pathParam
      value: value
      type: path
  auth: inherit

runtime:
  assertions:
    - expression: res.status
      operator: eq
      value: "200"

settings:
  encodeUrl: true
  timeout: 0
  followRedirects: true
  maxRedirects: 5
  forwardAuthorizationHeader: true

docs: |-
  `GET /some/path/{pathParam}`

  What it does, in one or two sentences.

  | Param        | Required | Default | Notes |
  | ------------ | -------- | ------- | ----- |
  | `queryParam` | yes      | -       | ...   |
```

Quote any scalar YAML would otherwise mistype or misparse: URLs containing
`{{...}}`, assertion values (`"200"`), numeric-looking param values
(`"2643743"`), and names containing `: ` (`"London, UK (ID: 2643743)"`).

For a request with a JSON body, add `headers` and `body` under `http`:

```yaml
http:
  method: POST
  url: "{{baseUrl}}/api/thing"
  headers:
    - name: Content-Type
      value: application/json
  body:
    type: json
    data: |-
      {
        "field": "value"
      }
  auth: inherit
```

Tests go in `runtime.scripts`:

```yaml
runtime:
  scripts:
    - type: tests
      code: |-
        test("does the thing", function () {
          expect(res.getBody()).to.have.property("field");
        });
```

A new folder's `folder.yml`:

```yaml
info:
  name: Folder Name
  type: folder
  seq: <next free folder seq>

request:
  auth: inherit

docs:
  content: "`SomethingController` - what it covers."
  type: text/markdown
```

### Removing a request

Delete the `.yml` file. If the folder is now empty, delete the folder and
renumber the remaining `folder.yml` `seq` values so they stay contiguous.

### Updating a drifted request

Change `http.url`, `http.params`, and `http.body` together - Bruno keeps the
query string in the `url` and the `type: query` params in sync, so an edit to
one without the other shows up as a phantom diff the next time anyone opens the
GUI.

## Conventions this collection follows

Match these; do not invent new ones.

- **`{{baseUrl}}` only.** Never hardcode a host. Environments live in
  `bruno/environments/` (`Local`, `Local HTTPS`, `Docker`).
- **`auth: inherit`** on every request and folder; the collection sets no auth
  (`none`).
- **Path params use `:name`** in the URL plus a `type: path` entry in
  `http.params`, not an inlined literal.
- **`settings.encodeUrl: true`** on every request (Bruno's default), so query
  values such as `+61412345678` are percent-encoded on the wire.
- **Assert only what is deterministic.** Add a `res.status` `eq` `"200"` assertion when
  the endpoint reliably returns 200 with no external dependency. Omit the assert
  and say why in `docs` when the result depends on a feature flag, a race, an
  unseeded data store, or the caller's IP - see `Geolocation/get-location.yml`,
  `Prime Number/check-prime-number.yml`, and `City Data/list-australian-cities.yml`.
- **Cover documented failure modes.** If the action has a
  `[ProducesResponseType(400)]` branch that is easy to trigger, add a sibling
  request asserting it, named `... - Invalid (400)` or `... - Over Limit (400)`.
- **Chain with variables rather than copy-paste.** Capture with a
  `runtime.actions` entry (`type: set-variable`, `phase: after-response`,
  `selector.expression: res.body.field`, `variable.name: name`) and consume as
  `{{name}}`. See the `Encryption` and `Text Utilities` folders.
- **Every request and folder gets a `docs` block.** Include the raw route, a
  parameter table, and any prerequisite (external service, ordering, feature
  flag). Call out side effects and costs explicitly - `Legacy Endpoint` bypasses the cache and
  spends OpenWeatherMap quota on every call.

## Step 4 - Verify

There is no offline linter, so check by hand:

- Every request `.yml` has an `info` block with a `seq` that is unique in its
  folder.
- Multiline values (`docs`, `code`, `body.data`) use a `|-` block scalar and
  are indented consistently under their key.
- Query params appear in both the `url` and `http.params` (`type: query`).

Then confirm the count lines up:

```bash
find bruno -name '*.yml' ! -name 'folder.yml' ! -name 'opencollection.yml' -not -path '*environments*' | wc -l
```

At the time of writing that is **54 requests across 17 folders**, covering all
24 routable endpoints - 23 controller actions plus `/health`. Some endpoints have a
second request for a negative case.

A run against a live API is the real check. Node is managed by fnm, so activate
it first or `npx` will not be found (see CLAUDE.md):

```bash
eval "$(fnm env --shell bash)" && fnm use default && cd bruno && npx --yes @usebruno/cli@latest run -r --env Local
```

The CLI must run from inside `bruno/` (the collection root); run from the repo
root it stops with `You can run only at the root of a collection`. Older CLI
releases cannot read the YAML format; this was verified with `@usebruno/cli`
4.4.0.

The CLI parses every `.yml` file before issuing any request and prints
`Warning: Skipping invalid file ...` for any it cannot parse, so watch for that
line - a skipped file is silently missing from the run otherwise.

A full run includes `Legacy Endpoint`, which spends OpenWeatherMap quota; when
the API has a real key configured, run the other folders by name instead.

Expect failures for folders whose backing services (DynamoDB, Redis, ConfigCat,
OpenWeatherMap) are not configured locally - that is not collection drift.

## Related

- `add-api-endpoint` invokes this skill as its final step.
- `api.yaml` at the repo root is the generated OpenAPI spec and is a useful
  cross-check on route shapes - regenerate it with the `openapi-docs` skill.
