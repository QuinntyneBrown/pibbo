# Pibbo content service

A small .NET 10 service that serves Pibbo's content: everything a child is shown or hears, as
documents of reviewed kinds published together as numbered releases, with the pictures and
recordings they name. Its public API is read-only and holds nothing about a child
([ADR 0035](../docs/adr/0035-content-backend.md), [ADR 0036](../docs/adr/0036-data-driven-content.md)).
Staff with the `content-editor` role change documents in one draft, upload files into an asset
library and publish releases. The frontend does not call it yet; its types for it are generated
from the contract.

## Run it

```bash
cd backend/src/Pibbo.Api
dotnet run
```

It listens on `http://localhost:5183`, creates its SQLite database and its blob folder in
`src/Pibbo.Api/data/`, and on the first request seeds that empty store from the reviewed pack in
`backend/content/pack/`, with the pictures and recordings in `frontend/projects/pibbo/public`, as
release 1.

```bash
cd backend
dotnet test
```

runs the domain unit tests (`tests/Pibbo.Domain.Tests`: the kinds, the check, references, the
rules, the resolver) and the acceptance tests. The acceptance tests host the API in memory and
call it over HTTP, each test on its own database and blob folder: EF Core InMemory, and a real
SQLite file for the database and concurrency tests. They use the small kinds and pack in
`tests/Pibbo.Api.AcceptanceTests/Fixtures/content/`, except `ReviewedContentPackTests`, which
seeds the real pack with the files the frontend bundles.

## The API

| Request | Answers |
|---------|---------|
| `GET /api/v1/content/manifest` | The release served: its number as `contentVersion`, the activities in catalogue order, the lessons, every document with its ETag, and every picture and recording with its hash, size and type. |
| `GET /api/v1/activities/{id}` | One activity: its catalogue entry, its kind, its content with every embedded reference filled in, the numbers it says, and every picture and recording it names. |
| `GET /api/v1/lessons/{id}` | One lesson: kicker, title, recording and its activities in order. |
| `GET /api/v1/documents/{id}` | Any published document (`catalogue`, `interface`, `lessons`, `numbers`, `lexicon`, …) in the same shape. |
| `GET /pictures/…`, `GET /recordings/…` | The bytes the release served holds at that path, with their hash as ETag. |
| `GET /health/live` | 200 while the process runs. |
| `GET /health/ready` | 200 while the kinds are well formed and a release can be served, otherwise 503. |
| `GET /metrics` | OpenTelemetry metrics in the Prometheus format. |
| `GET /openapi/v1.json` | The public OpenAPI 3.1 contract. |
| `GET /openapi/admin.json` | The administration contract. |
| `/api/v1/admin/…` | Staff: the kinds, the draft, checks, previews, export, the asset library and releases (below). |

- **The contracts** are committed as [`openapi/v1.json`](openapi/v1.json) and
  [`openapi/admin.json`](openapi/admin.json), with descriptions from the code's doc comments.
  The frontend's types are generated from `v1.json` by
  [`tools/content-api/generate-client.mjs`](../tools/content-api/generate-client.mjs), and every
  frontend build fails if they drift. Generate any other client from those files; each operation has an id (`getManifest`, `getActivity`, `getLesson`, `getDocument`, and one per admin operation). A test fails
  when the API drifts from it. To publish a deliberate change, run
  `PIBBO_UPDATE_OPENAPI=1 dotnet test` and commit the file.
- **Caching.** Each answer carries a strong `ETag` and `Cache-Control: no-cache`. Send it back as
  `If-None-Match` and the answer is 304 until it changes. A document's ETag is a hash of what is
  served, so a document that did not change keeps it across releases; a file's is its hash; the
  manifest's is the release's. The manifest gives every one of them, so a client fetches only
  what changed. A path never carries a query string.
- **Errors** are RFC 9457 problem details (`application/problem+json`) with a `traceId` that
  matches the log: 400 with an `errors` object naming each field for an id that does not match
  `^[a-z0-9-]{1,64}$`, 404, 405 for any write, 429 with `Retry-After`, 500, and 503 while no
release can be served.
- **Versioning.** A breaking change is a new `/api/v2`; `/api/v1` only gains optional fields.

## Content

Content is documents of reviewed kinds ([`content/README.md`](content/README.md) is the
reference): `content/kinds/` holds one kind per file and the shared `definitions.json`, read and
checked once at start; a kind that is not well formed keeps `/health/ready` at 503 and is logged.
`content/pack/` holds the reviewed content pack, one file per document.

- **The pack seeds an empty store once.** Before the first read the service applies its
  migrations and, when the store holds no release, checks the pack, keeps every picture and
  recording its documents name (read from `Content:AssetsRoot`) and publishes it as release 1 by
  `content-pack`, with the note in `pack/pack.json`. A pack that fails is logged with each problem,
  nothing is written and readiness stays 503; it is tried again only once the pack's files change.
  A store that holds a release is never seeded again: a changed pack publishes nothing. Nor is
  a draft that holds staff work: with no release yet, staff publish that draft as release 1.
- **The store is where content changes.** Staff save documents into one draft, which passes every
  check at all times, and publish it; the newest release is served from the next request on, on
  every instance. A release is never rewritten; going back is a restore and a new release.
- **The check** is the domain's: each field against its kind (types, required fields, text on
  the allow-list and at most 80 characters, ranges, sizes, choices, no unknown field), each file
  in the asset library, each reference, and the kind's content rules. A problem names the
  document, the field's path and a code, and never repeats what was sent.
- **Files are kept by their hash** in `Content:BlobsRoot`, `{hash[..2]}/{hash}`. A release keeps
  the hash it was published with, so an upload changes nothing a release serves and is public
  only once a release names it.

## Database

SQLite through EF Core: the draft in `draft_state` (its version token), `draft_documents` and
`assets` (the library), and the releases in `releases`, `release_documents` and `release_assets`.
It has no table for anything else. Every write to the draft is one `SaveChangesAsync` guarded by
`draft_state.Version`; a release is added by one `SaveChangesAsync`, and the key on its number lets
only one of two publishes at the same moment take it. Migrations are applied when the service first
reads the database; `ContentDocuments` moves a store of journey 27 forward (its `content_versions`,
`activities` and `lessons` are dropped). To add one after changing the model:

```bash
dotnet ef migrations add <Name> --project src/Pibbo.Infrastructure --startup-project src/Pibbo.Infrastructure --output-dir Persistence/Migrations
```

To use another database, change the provider in `InfrastructureServices.AddInfrastructure` and
regenerate the migrations; nothing outside `Pibbo.Infrastructure` knows which one it is.

## Settings

Each can be set in `appsettings.json` or as an environment variable (`Content__Root`).

| Setting | Default | Meaning |
|---------|---------|---------|
| `ConnectionStrings:Content` | `Data Source={app}/data/pibbo-content.db` | The SQLite connection string. `/data/pibbo-content.db` in the image. |
| `Content:Root` | `content` | The folder that holds `kinds/` and `pack/`. Relative to the application. |
| `Content:AssetsRoot` | `{Content:Root}/assets` | The folder that holds the `pictures/` and `recordings/` the pack names, read once to seed an empty store. |
| `Content:BlobsRoot` | `blobs` beside the database file | Where every picture and recording is kept by its hash. `/data/blobs` in the image. |
| `Transport:RequireHttps` | `true` | Redirect HTTP to HTTPS (308). Health probes and `/metrics` are not redirected. |
| `Transport:HttpsPort` | `443` | The port the redirect names. |
| `Cors:FrontendOrigin` | empty | The one other origin allowed to read (GET and HEAD) outside `/api/v1/admin`. Empty allows none: serve the frontend from the same origin. |
| `Cors:AdminOrigin` | empty | The one origin an administration site may call `/api/v1/admin` from: GET, PUT, POST and DELETE with `Authorization`, `Content-Type` and `If-Match`; `ETag` and `Location` are exposed. Empty allows none. |
| `RateLimit:RequestsPerMinute` | `300` | Requests one client may make in a minute before 429. Health probes and `/metrics` are not counted. |
| `Authentication:Schemes:Bearer:ValidIssuer`, `ValidAudiences`, `SigningKeys` | none | The staff tokens trusted. `dotnet user-jwts` writes them in Development. None trusts no token. |
| `Authentication:Schemes:Bearer:Authority` | none | An OIDC provider whose tokens are trusted instead of local keys. |
| `Serilog:MinimumLevel` | `Information`; `Warning` for ASP.NET Core and EF Core | What is logged. Standard Serilog configuration. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | unset | Set to `true` behind a proxy that ends TLS, so the redirect and the rate limit see the real scheme and client. |
| `ASPNETCORE_HTTP_PORTS` | `8080` in the image | The port it listens on. |

In `Development` the kinds and pack are read from this repository, the seed files from
`frontend/projects/pibbo/public`, HTTPS is not required and `http://localhost:4200` may read.

## Container

```bash
docker build -t pibbo-api backend
```

```bash
docker run --read-only -p 8080:8080 -v /path/to/public:/app/content/assets:ro -v pibbo-data:/data pibbo-api
```

Both base images are pinned by digest and the service runs as a non-root user with no shell.
The image holds the kinds and the pack (`/app/content`); the folder mounted at
`/app/content/assets` holds the `pictures/` and `recordings/` that seed an empty store; the
database and the blobs are kept in `/data`. Move traffic only after `/health/ready`
answers 200, and promote the same image between environments.

## Administration

Only `/api/v1/admin` accepts writes, and only with a bearer token carrying the
`content-editor` role: 401 without a trusted token, 403 without the role. There is no OIDC
provider for the MVP: tokens are signed with keys configured under
`Authentication:Schemes:Bearer`. With nothing configured, no token is trusted. To trust an
OIDC provider later, set `Authentication:Schemes:Bearer:Authority` (and the audience) instead.

Locally:

```bash
cd backend/src/Pibbo.Api
dotnet user-jwts create --role content-editor --name editor --output token
```

| Request | Answers |
|---------|---------|
| `GET /kinds`, `GET /kinds/{kind}` | The kinds, with the shared definitions, to draw an editor's form from. |
| `GET /documents` | Every draft document with its kind, ETag, who saved it and when, and whether it differs from the release served; and the ids the release holds that the draft no longer does. |
| `GET /documents/{id}` | One document with its body and its `ETag`. |
| `PUT /documents/{id}` with `{ kind, body }` | Saves it: 201 new, 200 changed. An existing document needs `If-Match` (428 without, 412 when stale). 400 names each problem in it; 409 names the documents the change would leave failing. |
| `DELETE /documents/{id}` | 204; 404; 409 when another document refers into it; 412; 428. |
| `POST /changes` with `{ save: [{ id, kind, body, ifMatch? }], remove: [{ id, ifMatch? }], replaceAll? }` | Several documents as one change, all or nothing. An item for a document that exists needs `ifMatch` (its ETag, or `*`) as PUT and DELETE need `If-Match`: 428 without, 412 when stale; `replaceAll` (a whole pack) needs none. To copy an export to an empty store, upload its files first, then send its documents with `replaceAll`. |
| `POST /checks` with the same body | `{ passes, problems }`; saves nothing. |
| `GET /preview/manifest`, `/preview/activities/{id}`, `/preview/lessons/{id}`, `/preview/documents/{id}` | The draft in the public shapes; `contentVersion` is `"draft"`. |
| `GET /export` | The draft as one content pack, and every file of the library by hash. |
| `GET /assets?folder=&after=&limit=` | The library a page at a time (1 to 200, 100 by default), with the documents that use each file. |
| `GET`, `PUT`, `DELETE /assets/{folder}/{path}` | Hear or see an upload; keep a file (201 new, 200 replaced); take a path out of the library (409 with `usedBy` while a document names it). |
| `GET /releases?before=&limit=`, `GET /releases/{number}` | The releases newest first (1 to 100, 20 by default); one with its documents and files. |
| `POST /releases` with `{ note? }` | Publishes the draft as the next release (201 with `Location`); 400 with each problem; 409 when the draft equals the release served. |
| `POST /releases/{number}/restore` | Makes the draft that release's documents and files; publishing it adds a new release. A file in the library that none of its documents names is kept. |

```bash
curl -X PUT --data-binary @cat.wav -H "Authorization: Bearer $TOKEN" http://localhost:5183/api/v1/admin/assets/recordings/words/cat.wav
curl -X POST --json '{ "note": "New cat." }' -H "Authorization: Bearer $TOKEN" http://localhost:5183/api/v1/admin/releases
```

- **Uploads** are checked by their bytes, never their declared type: MP3, Ogg or WAV recordings
  of at most 1 MB under `/recordings`, WebP, JPEG or SVG pictures of at most 2 MB under
  `/pictures`, named for what they are. Anything else is 415, anything larger 413, and nothing
  past 2 MB is read. An SVG is kept sanitised: no script, style, `foreignObject`, animation, event
  handler or reference outside the drawing. A path is lowercase letters, digits, hyphens and
  underscores, and never leaves its folder.
- **Text** is 1 to 80 characters of letters, digits, spaces and
  `' ’ ‘ “ ” - – — ? ! . , : ; … + _ ♪ / ·`, never starting or ending with a space, wherever it is.
  A release's note follows the same rule, at most 200 characters, and may be empty.
- **Problems** are validation problem details: `errors` keyed `"{document}:{path}"`, and
  `problems: [{ document, path, code, message }]`. `savedBy`, `uploadedBy` and `publishedBy` are
  the token's `sub`.

## What it never does

- It accepts GET and HEAD only, except under `/api/v1/admin` with a staff token.
- It serves the published release only: no public path reads the draft or the library.
- It sets no cookie and reads none.
- Its log (Serilog, one line of JSON per event) holds a timestamp, method, route template,
  status, duration and trace id. It never holds a path, a query string, a header, a cookie, a
  token or an address: what ASP.NET Core's request scope would add is taken off, and a
  caller's trace id is not adopted.
- Its metrics are labelled by method, route template and status only.
- The rate limit counts by address in memory only.

## Layout

| Project | Holds | Depends on |
|---------|-------|------------|
| `Pibbo.Domain` | What makes content safe for a child: ids, text, asset paths and types, the kinds, the check, references and how they are filled in, and the content rules. It reads no file, database or clock. | nothing |
| `Pibbo.Application` | One MediatR request per use case (public reads, the draft, checks, previews, export, the library, releases, seeding), their validators, the pipeline, and the ports: `IKindSource`, `IDraftStore`, `IReleaseStore`, `IBlobStore`, `IPackFiles`, `IContentStoreReadiness`; `IPublishedContent` holds the served release in a cache of two. | `Pibbo.Domain` |
| `Pibbo.Infrastructure` | The EF Core context and migrations, the draft and release stores, the blob store, the kinds read from files, and the seeding of an empty store from the pack. | `Pibbo.Application` |
| `Pibbo.Api` | Endpoints, contracts, middleware, CORS, health and Serilog. | `Pibbo.Application`, `Pibbo.Infrastructure` |

An endpoint sends one MediatR request. Its validator runs first, so a malformed id never reaches
a handler or the database; then the store is made ready (seeded when empty); then the handler
answers with a result, never an exception, for anything expected. MediatR is pinned to 12.x, the last Apache-licensed line; 13 and
later need a commercial licence key.

## Deploy

[`deploy/compose.yaml`](deploy/compose.yaml) runs the service as a Docker Swarm stack, and
[`deploy/deploy.sh`](deploy/deploy.sh) deploys one image:

```bash
PIBBO_CONTENT_DIR=/srv/pibbo/content backend/deploy/deploy.sh registry.example/pibbo-api@sha256:<digest>
```

A release starts beside the one running and gets traffic only once its health check, the app's
own readiness probe (`dotnet Pibbo.Api.dll probe`), passes. If it never does, the update rolls
back on its own and the script exits 1; the release before it served throughout. Build the
image once and deploy the same digest to every environment.

| Variable | Meaning |
|----------|---------|
| `PIBBO_CONTENT_DIR` | The folder with the `pictures/` and `recordings/` the pack names, mounted read-only at `/app/content/assets` to seed an empty store. |
| `PIBBO_FRONTEND_ORIGIN` | `Cors:FrontendOrigin`, if the frontend is on another origin. |
| `PIBBO_ADMIN_ORIGIN` | `Cors:AdminOrigin`, the administration site's origin. |
| `PIBBO_PORT` | The published port (8080). TLS ends at the proxy in front. |
| `PIBBO_REPLICAS` | How many instances (1). They share the SQLite volume, so keep them on one node. |
| `PIBBO_STACK` | The stack name (`pibbo`). |

## Checks

CI builds the backend, checks its format, fails on a high or critical vulnerable package (NuGet
audit and [`tools/audit-packages.sh`](tools/audit-packages.sh)), runs one critical acceptance
path per feature (`--filter Category=Critical`), builds the image and checks it runs read-only,
non-root and ready. `node tools/verify/verify.mjs` at the repository root runs every test.

## Open

- Which content moves from the frontend to this service, and when.
- An OIDC provider for staff, and the production platform.
- When an unused blob (named by no release and no library entry) is collected; none is yet.
- A load test of the API (`L2-032` #4).
