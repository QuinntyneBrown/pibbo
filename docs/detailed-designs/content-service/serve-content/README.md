# Serve versioned content

## Overview

The content service is the read-only API that gives a client Pibbo's content: everything a child is shown or hears. Content is data ([ADR 0036](../../../adr/0036-data-driven-content.md)): documents of reviewed kinds, published together as numbered releases. This feature serves the newest release and nothing else: the manifest, each activity, each lesson, any other document, and the pictures and recordings the release holds. Staff change content in a draft and publish it; no child is served any of the draft.

An activity is one request. The answer carries the activity's kind, all of its content with each reference to a shared word, sound, number or thing filled in, and the path of every picture and recording that content names. A screen needs one request and can have every file ready before its first round.

Each answer carries an ETag. A client sends it back as `If-None-Match` and gets 304 while what it holds is still current. A document that did not change keeps its ETag across releases, and a file's ETag is the hash of its bytes, so a client fetches only what changed.

The frontend does not read from the service yet. It bundles its content in `@pibbo/domain` until its screens are moved, one journey each. Until then the same content is kept in two places, and a parity check fails the run when they differ (`L2-045`).

- **document** — unit of content with an id, a kind and a body
- **kind** — reviewed definition of the fields a document holds, kept in `backend/content/kinds/`
- **release** — draft at one moment, with a number: every document and the hash of every picture and recording they name
- **manifest** — index of one release: its documents with their ETags, its pictures and recordings with their hashes
- **reference** — field that holds the key of an entry in a document; with `embed`, the entry is served in place of the key
- **reviewed content pack** — documents under `backend/content/pack/` that seed an empty store as release 1
- **bundled content** — content the frontend holds in `@pibbo/domain`, with the pictures and recordings in its `public` folder

## Description

The feature is a vertical slice through the backend in `backend/` ([ADR 0035](../../../adr/0035-content-backend.md), [ADR 0036](../../../adr/0036-data-driven-content.md)). `Pibbo.Api` maps HTTP to requests and results to contracts. `Pibbo.Application` holds one MediatR request per use case and the ports. `Pibbo.Domain` holds the kinds and how references are filled in. `Pibbo.Infrastructure` implements the ports over EF Core, SQLite and the file system. Dependencies point inward, and a body is read only through its kind.

| Request | 200 body |
|---------|----------|
| `GET /api/v1/content/manifest` | `{ contentVersion, publishedAt, activities: [{ id, kind, group, name, eTag }], lessons: [{ id, title }], documents: [{ id, kind, eTag }], assets: [{ path, hash, size, type }] }` |
| `GET /api/v1/activities/{id}` | `{ id, kind, group?, name?, glyph?, recording?, path?, content, numbers?, pictures, recordings }` |
| `GET /api/v1/lessons/{id}` | `{ id, kicker, title, recording, activities }` |
| `GET /api/v1/documents/{id}` | `{ id, kind, content, numbers?, pictures, recordings }` |
| `GET /pictures/{**path}`, `GET /recordings/{**path}` | The bytes the current release holds at that path |

The manifest lists `activities` in catalogue order, `documents` in id order and `assets` in path order. `contentVersion` is the release number as text (`"3"`). JSON is camelCase. An id that does not match `^[a-z0-9-]{1,64}$` is answered 400 with no lookup, an unknown id 404, and a JSON request with no release to serve 503; each is RFC 9457 problem details. The middleware and privacy of `L2-028` and `L2-030` apply unchanged.

- **Content endpoints** — minimal-API routes in `Pibbo.Api`. Each sends one MediatR request and maps the result to a contract record or to problem details. The `Respond` helper sets `ETag` and `Cache-Control: no-cache` and answers 304 when `If-None-Match` matches.
- **`GetManifestQuery`, `GetActivityQuery(Id)`, `GetLessonQuery(Id)`, `GetDocumentQuery(Id)`, `GetAssetQuery(Path)`** — one MediatR request per use case, in `Pibbo.Application`. A FluentValidation validator in the MediatR pipeline checks an id (`ContentId`) before the handler runs, so a malformed id reaches no handler and no store. A handler answers with a result, not an exception: found with its ETag, not found, or unavailable.
- **`IPublishedContent`** — application service through which the five queries read the current release. It has one member, `CurrentAsync`, which returns the newest release as `ServedContent`, or null when there is no release or the kinds cannot be read. `PublishedContent` implements it over `IReleaseStore`, `ContentModel` and `ReleaseCache`.
- **`ServedContent`** — one release made ready to serve by `ContentServing.Build`: the `ServedManifest`, and each `ServedDocument`, `ServedActivity`, `ServedLesson` and `ServedAsset`, looked up by id or path.
- **`IReleaseStore`** — port over the releases. `CurrentAsync` returns the newest release's `ReleaseSummary`, or null; `ReadAsync(number)` returns one `Release`. `EfReleaseStore` implements it over the tables `releases`, `release_documents` and `release_assets` of `ContentDbContext`.
- **`ReleaseSummary`, `Release`, `ReleaseAsset`** — a release's number, ETag, who published it, when and their note; its documents; and each file's `Path`, `Hash`, `ContentType` and `Size`.
- **`ContentDocument`** — id, kind and body. Its `ETag` is strong: the first 32 hexadecimal digits of SHA-256 over `CanonicalJson.Write(kind, body)`. `CanonicalJson` writes object keys in ordinal order with no insignificant white space, so equal bodies have equal ETags.
- **`ContentSet`** — immutable set of documents by id, with the asset paths that exist.
- **`KindCatalog`, `ContentKind`** — the kinds, read once at start through `IKindSource` (`FileKindSource`, from `{Content:Root}/kinds/*.json` and `definitions.json`). `ContentKind.IsActivity` decides whether `/api/v1/activities/{id}` serves a document.
- **`ContentResolver`** — domain service that fills in a document's content. `Resolve(set, documentId)` returns a `ResolvedDocument`.
- **`ResolvedDocument`** — `Id`, `Kind`, `Content`, `Pictures`, `Recordings` and `Numbers`: what an activity or a document answer is made from.
- **`RuleLibrary`, `IContentRule`** — the nine content rules. `IContentRule.Numbers` reports the numbers a document can say.
- **`IBlobStore`** — port over the files. `OpenAsync(hash)` opens the bytes kept under a hash. `FileBlobStore` keeps each file at `{Content:BlobsRoot}/{hash[..2]}/{hash}`.
- **OpenAPI document** — `backend/openapi/v1.json`, with the operation ids `getManifest`, `getActivity`, `getLesson` and `getDocument`. `content` is a free-form object there, described as matching the kind's definition. `tools/content-api/generate-client.mjs` generates `content-api.ts` in `@pibbo/api` from it, and the frontend build fails when they drift (`L2-027` #5). `PublishedContractTests` fails when the API drifts from the published document (`L2-027` #1).

Acceptance tests call the API over HTTP against the fixture content in `backend/tests/Pibbo.Api.AcceptanceTests/Fixtures/content/`, and against the reviewed pack only in the tests named for it.

### How an activity's content is filled in

`ContentResolver.Resolve` walks the document's body with the field definitions of its kind. It leaves each value as it is, except a `ref` field with `embed: true` (`RefField.Embed`). There it replaces the key with the entry the key names:

1. It finds the entry. `to` names a document and a path that ends at a map or a list of objects. The value is a key of that map, or the value of the item field named by `by`.
2. It resolves the entry with the target's field definition, so the entry's own embed references are filled in the same way. The content check refuses embedding that goes round in a circle (`reference-cycle`), so the walk ends.
3. It applies `keyAs`, then `pick`. `keyAs` adds the key to the entry under that name. `pick` keeps only the named fields and the `keyAs` one.

A reference without `embed` is served as the key. The kind `count-the-toys` defines its toys as embedded references:

```json
"of": { "type": "ref", "to": "things#things", "embed": true, "keyAs": "kind", "pick": ["name", "picture"] }
```

The document holds `"toys": ["teddy", "duck", "ball"]`, and the `things` document holds `"teddy": { "name": "teddy", "plural": "teddies", "picture": "/pictures/count/teddy.jpg" }`. The activity is served with:

```json
"toys": [{ "kind": "teddy", "name": "teddy", "picture": "/pictures/count/teddy.jpg" }, …]
```

`plural` is not picked and is not served. The result is the shape the frontend's rules read today (`L2-027` #6), which the parity check relies on.

### Where pictures, recordings and numbers come from

- **`Pictures`, `Recordings`** — each value of a `picture` or `recording` field in the resolved content. The resolver finds them by the field definitions, not by matching text. In `count-the-toys`, `count.recording` is a `recording` and is listed; `count.picture` holds `tap`, a `choice`, and is not. An embedded entry is part of the resolved content, so `/pictures/count/teddy.jpg` is listed although the activity's own body does not name it.
- **`Numbers`** — the entry of the `numbers` document for each number the kind's rules report through `IContentRule.Numbers`. `count-the-toys` turns on `numbers-recorded` from 1 to the largest of its `numbers` plus 1. With `numbers` `[5, 7]` the rule reports 1 to 8, and the answer carries `numbers` `"1"` to `"8"`, each with its `word` and `recording`. No path of a recording is built in code.
- **Recordings of the numbers** — the `recording` of each of those entries joins `Recordings`. Its `beat` joins only when the rule asks for the beat (`beat: true`). Both lists are distinct and in ordinal order.
- **Catalogue fields of an activity** — `group`, `name`, `glyph`, `recording` and `path` come from the `catalogue` document's `activities` entry with that id, when there is one.
- **Lesson** — the entry with that id in the `lessons` list of the `lessons` document.

### The current release and its cache

`IPublishedContent` asks `IReleaseStore.CurrentAsync` on every request. The call is cheap and returns the newest `ReleaseSummary`, so a new release is served at once, without a restart, and on every instance.

`PublishedContent` holds each release's `ServedContent` in `ReleaseCache`, an in-memory cache keyed by release number. For a number it does not hold, it reads the release with `ReadAsync(number)`, builds the `ContentSet` and passes it to `ContentServing.Build`, which resolves every document with `ContentResolver` and tags every answer. One release is built at a time, so a burst of first requests builds it once. A release is fixed, so what is held under a number is never refreshed. `ReleaseCache` holds at most 2 releases (`ReleaseCache.Capacity`): the current release and the one before it, which requests already under way may still read. Adding a third removes the lowest number.

With no release, each JSON endpoint answers 503. `ContentSeeder` seeds an empty store before the first read (`SeedContentCommand`) and publishes the reviewed pack as release 1 (`L2-042` #8). A store therefore has no release only when it is empty and the pack failed its check.

### ETags

- **Manifest** — its `ETag` header is the release's (`ReleaseSummary.ETag`). A matching `If-None-Match` gets 304 (`L2-027` #4).
- **Activity, lesson, document** — each JSON answer carries a strong `ETag` of its own representation. Each `eTag` in the manifest equals the `ETag` header that activity's or document's endpoint answers with, so a client compares the manifest with what it holds and fetches only what changed (`L2-027` #8).
- **Across releases** — a representation depends on the document's body, the entries it embeds, its numbers and, for an activity, its catalogue entry. When none of these changed in a new release, the ETag is the same and the ETag the client had before gets 304 (`L2-027` #9).
- **Picture, recording** — the `ETag` is `"<hash>"`, the hash the release holds for that path.
- **Every answer** — `Cache-Control: no-cache`: a client may keep what it has and asks each time whether it is still current.

### Pictures and recordings

`GET /pictures/{**path}` and `GET /recordings/{**path}` send `GetAssetQuery(Path)`. The handler finds the `ReleaseAsset` the current release holds at that path and opens its bytes with `IBlobStore.OpenAsync(hash)`. The answer carries the file's content type. A path the release does not hold is 404 problem details. A file that is uploaded and not published is therefore not public, and replacing the file at a path does not change what a release serves. The path carries no query string, which the frontend's privacy check forbids. The request is logged with the route template `/pictures/{asset}` or `/recordings/{asset}`.

### The parity check (`L2-045`)

`node tools/verify/verify.mjs` runs each check in order and stops at the first step that exits non-zero. The parity check is one of its steps. It compares two sides:

- **Bundled side** — the content `@pibbo/domain` exports, and each file under `pictures/` and `recordings/` in `frontend/projects/pibbo/public`.
- **Served side** — the documents in `backend/content/pack/documents/`, read with the kinds in `backend/content/kinds/`. The step resolves each document itself, filling in each embedded reference with `keyAs` and `pick` as `ContentResolver` does; it starts no API and no store.

The step is `tools/content/parity.mjs`, run by `tools/verify/verify.mjs` as its `content parity` step, after the frontend build. It bundles the constants `@pibbo/domain` exports with esbuild and pairs each with a document of the pack: each activity, the catalogue, the lessons and the check game. It compares each pair field by field. A field the document holds and the constant does not, such as the lines under `texts`, is not compared. A difference fails the run and names the document, the constant and the field (`L2-045` #1). The step also type-checks each whole constant with `tsc` against its kind's generated type in `ContentByKind`, less `texts`, and a constant that does not fit fails the run.

That each bundled picture and recording is in the release under the same path (`L2-045` #2) is checked by the acceptance test `ReviewedContentPackTests`, which seeds the reviewed pack into an empty store, reads the manifest over HTTP and looks for each file under `pictures/` and `recordings/` in `frontend/projects/pibbo/public`. Seeding takes into the release only the files the pack's documents name, so a bundled file that no document names fails the test. It runs in the `backend acceptance tests` step of `tools/verify/verify.mjs`.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-027` | `L1-024` | Content API. An ASP.NET Core (.NET 10 LTS) API serves read-only, versioned content: `GET /api/v1/content/manifest`, `GET /api/v1/activities/{id}`, `GET /api/v1/lessons/{id}`, `GET /api/v1/documents/{id}`, plus recordings and pictures. It serves the published release and nothing else. |
| `L2-045` | `L1-024` | Bundled content matches published content. Until the frontend reads its content from the backend, the same content is kept in two places. |

Acceptance criteria of `L2-027` (Content API):

1. Given a valid activity id, when `GET /api/v1/activities/{id}` is called, then 200 is returned with JSON matching the published OpenAPI schema.
2. Given an unknown id, when called, then 404 with an RFC 9457 problem-details body is returned.
3. Given an id not matching `^[a-z0-9-]{1,64}$`, when called, then 400 problem details is returned and no lookup is made.
4. Given the manifest, when returned, then it carries a content version and an ETag; a request with a matching If-None-Match gets 304.
5. Given the OpenAPI document, when the build runs, then the Angular client types are generated from it and the build fails if they drift.
6. Given an activity, when returned, then it carries its kind and all of its content (every word, sound, number, line and limit its rounds use), with each reference to a shared word, sound, number or thing filled in, and the path of every picture and recording that content names.
7. Given the id of any other published document (the catalogue, the interface text, the lessons, the check game, the numbers, the words and sounds), when `GET /api/v1/documents/{id}` is called, then 200 is returned with its kind and its content; an unknown id is 404 and a malformed one 400.
8. Given the manifest, when returned, then it lists every document with its kind and ETag, and every picture and recording with its hash, size and type, so a client can fetch and keep exactly what changed.
9. Given a new release in which a document did not change, when that document is asked for with the ETag it had before, then 304 is returned.

Acceptance criteria of `L2-045` (Bundled content matches published content):

1. Given the content the frontend still bundles in `@pibbo/domain`, when every check is run (`node tools/verify/verify.mjs`), then each activity, the catalogue, the lessons and the check game served from the reviewed content pack equal the bundled ones, and a difference fails the run naming the document and the field.
2. Given every picture and recording the frontend bundles, when the reviewed content pack is published, then each is in the release under the same path.

## Diagrams

The client in the sequence diagrams stands for any caller typed by the generated `content-api.ts`: the frontend once a screen is moved, and the acceptance tests until then.

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. Staff publish the release that is served. No third-party system takes part.

![C4 system context for serve versioned content](diagrams/c4-context.png)

### Containers

`Pibbo.Api` serves the newest release from the content store and the blob store, and reads the kinds once at start. The `pibbo` application bundles its content until its screens are moved, and `tools/content/parity.mjs`, run by `tools/verify`, compares the bundled content with the reviewed pack resolved as it is served.

![C4 container view for serve versioned content](diagrams/c4-container.png)

### Components

The content endpoints send one request per call. The five queries read the current release through `IPublishedContent`, which asks `IReleaseStore` for the current release and resolves documents with `ContentResolver`; `GetAssetQuery` also opens bytes through `IBlobStore`.

![C4 component view for serve versioned content](diagrams/c4-component.png)

### Class structure

The queries depend on `IPublishedContent`, whose `PublishedContent` holds the `ServedContent` of at most 2 release numbers in `ReleaseCache`. `EfReleaseStore` and `FileBlobStore` implement the two ports; the diagram shows only the members of each port that this feature calls.

![Class diagram for serve versioned content](diagrams/class.png)

### Get an activity

A malformed id is answered 400 before any lookup, and a request with no release to serve 503. Otherwise the document is resolved from the newest release, an id that is no activity is 404, and a matching `If-None-Match` gets 304 in place of the 200 body.

![Sequence for get an activity](diagrams/sequence-get-activity.png)

### Get the manifest and a document that did not change

A client that holds release 3 asks for the manifest after staff publish release 4, and gets 200 with the new release's ETag. The `lessons` document did not change, so the ETag the client had before gets 304.

![Sequence for get the manifest and a document that did not change across a release](diagrams/sequence-get-manifest-and-document.png)

### Serve a picture or a recording

The handler finds the hash the current release holds at the path and opens the bytes kept under that hash. The hash is the ETag, so a matching `If-None-Match` gets 304, and a path the release does not hold is 404.

![Sequence for serve a picture or a recording by the hash the release holds](diagrams/sequence-serve-asset.png)

## As first built (journey 27)

Journey 28 replaces the catalogue-only model described below with documents and releases ([ADR 0036](../../../adr/0036-data-driven-content.md)).

- The endpoints are minimal APIs (`Pibbo.Api/Endpoints/ContentEndpoints.cs`), not a controller; each sends one MediatR query (`GetManifestQuery`, `GetActivityQuery`, `GetLessonQuery`). The id is checked by a FluentValidation validator in a pipeline behaviour, so a malformed id reaches no handler and no database.
- `IContentStore` is EF Core over SQLite, with migrations. The reviewed `backend/content/content.json` is published into it as a new version when it changes; the newest version is served. The ETag is a hash of the content itself.
- The contract is `backend/openapi/v1.json`, with descriptions from the code's doc comments. `tools/content-api/generate-client.mjs` generates `@pibbo/api`'s `content-api.ts` from it, and every frontend build fails if they drift (#5). The frontend does not call the API yet.
- Acceptance tests: `backend/tests/Pibbo.Api.AcceptanceTests/ContentApiTests.cs`, `ContentDatabaseTests.cs`, `PublishedContractTests.cs`.
