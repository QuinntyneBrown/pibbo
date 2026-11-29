# Content releases

## Overview

Content administration is the part of Pibbo's backend through which staff change content: everything a child is shown or hears. Content is data ([ADR 0036](../../../adr/0036-data-driven-content.md)): documents of reviewed kinds, changed in one draft and published together as numbered releases. This feature is the step from the draft to what a child is served. It publishes the draft as the next release, restores an earlier release into the draft, lists the releases, and seeds an empty store from the reviewed content pack.

A child is served the newest release and nothing else ([Serve versioned content](../../content-service/serve-content/README.md)). Staff may change the draft as often as they like; no child meets any of it until staff publish. Each save to the draft is checked already (`L2-041`), so the draft can always be published.

A release is fixed. It holds every document and the hash of every picture and recording those documents name, with who published it, when and their note. Nothing changes a release after it is added: not a later publish, a restore, a save or an upload. Going back is therefore a new release made from an earlier one, never a rewrite of what was served.

- **draft** — the one set of documents and asset library entries that staff change, always passing every check
- **release** — draft at one moment, with a number: every document and the hash of every picture and recording they name
- **current release** — release with the highest number; the one every public endpoint serves
- **asset library** — draft's map from a picture or recording path to the hash of its newest upload
- **blob** — bytes of one picture or recording, kept under the hash of those bytes
- **restore** — replacement of the draft by the documents and files of an earlier release
- **reviewed content pack** — documents under `backend/content/pack/`, reviewed like code, that seed an empty store as release 1
- **content store** — SQLite database that holds the draft and the releases
- **staff** — person with the `content-editor` role who changes and publishes content

## Description

The feature is a vertical slice through the backend in `backend/` ([ADR 0035](../../../adr/0035-content-backend.md), ADR 0036 #5, #7 and #11). `Pibbo.Api` maps HTTP to requests and results to contracts. `Pibbo.Application` holds one MediatR request per use case and the ports. `Pibbo.Domain` holds the check. `Pibbo.Infrastructure` implements the ports over EF Core, SQLite and the file system. Dependencies point inward.

Every route is under `/api/v1/admin`, behind the policy `ContentEditor`. A request without a token is 401 and one without the `content-editor` role is 403, as for the rest of the administration API (`L2-031`). `PublishedBy` is the token's `sub`. CORS admits only the origin configured as `Cors:AdminOrigin`, and exposes `ETag` and `Location` to it.

| Request | Operation id | Answers |
|---------|--------------|---------|
| `GET /releases?before=&limit=` | `listReleases` | 200 `{ releases: [{ number, eTag, publishedBy, publishedAt, note, documents, assets }], next }`, newest first; `limit` 1 to 100, default 20 |
| `GET /releases/{number}` | `getRelease` | 200 `{ number, eTag, publishedBy, publishedAt, note, documents: [{ id, kind, eTag }], assets: [{ path, hash, size, type }] }`; 404 |
| `POST /releases` body `{ note? }` | `publishRelease` | 201 with `Location`; 400 with each problem; 409 when the draft equals the current release |
| `POST /releases/{number}/restore` | `restoreRelease` | 200 `{ documents, assets }`; 404 |

Content problems are answered as validation problem details: `errors` keyed `"{document}:{path}"` with the messages, and an extension `problems: [{ document, path, code, message }]`. A malformed request, such as a note that breaks the text rule, is 400 problem details from the FluentValidation pipeline before any handler runs.

### Use cases (`Pibbo.Application`)

- **`PublishReleaseCommand(Note, By)`** — behind `POST /api/v1/admin/releases`. `Note` follows the text rule, is at most 200 characters, and may be empty. The handler checks the draft once more, refuses an unchanged draft with 409, and adds the release under the next number (below).
- **`RestoreReleaseCommand(Number, By)`** — behind `POST /api/v1/admin/releases/{number}/restore`. It replaces the draft with the documents and files of release `Number`. It publishes nothing.
- **`ListReleasesQuery(Before, Limit)`** — behind `GET /api/v1/admin/releases`. It calls `IReleaseStore.ListAsync(before, limit)` and answers one page, newest first. `next` is the `before` value for the following page, or absent on the last page.
- **`GetReleaseQuery(Number)`** — behind `GET /api/v1/admin/releases/{number}`. It calls `IReleaseStore.ReadAsync(number)` and lists the release's documents with their ETags and its files with their hashes. An unknown number is 404.
- **`SeedContentCommand(Pack)`** — in `Seeding/`. When no release exists, it checks the pack and publishes it as release 1 by `content-pack`; otherwise it does nothing.

Each handler answers with a result, not an exception: published, unchanged, problems, not found or conflict. The endpoint maps the result to a status code.

### Ports (`Pibbo.Application/Abstractions`)

- **`IDraftStore`** — `ReadAsync` returns the `Draft`: its `Version`, every `DraftDocument` and every `AssetEntry`. `TryWriteAsync(read, change)` writes a `DraftChange` and returns false when the draft changed since `read`.
- **`IReleaseStore`** — `CurrentAsync` returns the newest `ReleaseSummary`, or null, and is cheap. `ReadAsync(number)` returns one `Release`. `ListAsync(before, limit)` returns a page of summaries. `TryAddAsync(expectedNumber, release)` adds a release under `expectedNumber` and returns null when that number was taken.
- **`IBlobStore`** — `ExistsAsync(hash)`, `SaveAsync(hash, bytes)` (idempotent and atomic) and `OpenAsync(hash)`. It has no member that replaces or deletes a blob.
- **`TimeProvider`** — the clock, from the base library. `PublishedAt` comes from it, never from `DateTimeOffset.Now`.

The values these ports carry:

- **`ReleaseSummary(Number, ETag, PublishedBy, PublishedAt, Note, Documents, Assets)`** — one release without its content. `Documents` and `Assets` are counts.
- **`Release(Summary, Documents, Assets)`** — one release with its `ContentDocument`s and its `ReleaseAsset`s.
- **`ReleaseAsset(Path, Hash, ContentType, Size)`** — one file a release holds.
- **`Draft(Version, Documents, Assets)`**, **`DraftDocument(Document, SavedBy, SavedAt)`**, **`AssetEntry(Path, Hash, ContentType, Size, UploadedBy, UploadedAt)`** — the draft and its library.
- **`DraftChange`** — documents to save and ids to remove, assets to save and paths to remove, and `ReplaceAllDocuments` and `ReplaceAllAssets`.

### Domain (`Pibbo.Domain`)

- **`ContentSet`** — immutable set of documents by id, with `Assets`, the asset paths that exist. The draft is checked as a `ContentSet`.
- **`ContentChecker`** — `Check(set)` returns every `ContentProblem` of the set, ordered by document id, then path ([Content kinds and checks](../../content-service/content-kinds-and-checks/README.md)).
- **`ContentDocument`** — id, kind and body; its `ETag` is the first 32 hexadecimal digits of SHA-256 over `CanonicalJson.Write(kind, body)`, so equal documents have equal ETags.
- **`ContentResolver`** — lists the `Pictures` and `Recordings` a document names, found by walking its body with its kind.

### Infrastructure (`Pibbo.Infrastructure`)

- **`EfReleaseStore`** — implements `IReleaseStore` over `ContentDbContext`. It inserts and reads; it has no update and no delete.
- **`EfDraftStore`** — implements `IDraftStore`. `draft_state.Version` is its concurrency token.
- **`FileBlobStore`** — implements `IBlobStore`. It keeps each blob at `{Content:BlobsRoot}/{hash[..2]}/{hash}`, written beside that path and moved into place.
- **`ContentPackReader`** — reads `{Content:Root}/pack/documents/*.json` and the note in `pack/pack.json` into a `ContentPack`. A file that is not a document is a problem of the pack, never an exception.
- **`ContentSeeder`** — runs before the first read, under a `SemaphoreSlim`. It applies migrations, then sends `SeedContentCommand`.
- **`ContentDbContext`** — the EF Core context. Migration `ContentDocuments` creates the tables below.

### The tables

A release lives in three tables of the content store. Each write of a release is one `SaveChangesAsync`, so a release and all its rows are added together or not at all.

| Table | Key | Columns | Holds |
|-------|-----|---------|-------|
| `releases` | `Number`, not generated | `ETag`, `PublishedBy`, `PublishedAt`, `Note` | One row per release |
| `release_documents` | `ReleaseNumber` + `DocumentId` | `Kind`, `Body`, `ETag` | Every document of a release, as it was published |
| `release_assets` | `ReleaseNumber` + `Path` | `Hash`, `ContentType`, `Size` | Every picture and recording a release's documents name, by hash |

The draft lives in `draft_state` (one row: `Version`), `draft_documents` and `assets`. A release copies what it needs from these tables and never points back at them, so a later change to the draft cannot reach a release. `ReleaseSummary.Documents` and `ReleaseSummary.Assets` are counted from a release's rows.

`releases.Number` is not generated by the database. The handler chooses it, and the primary key refuses a second row with the same number. That refusal is how two publishes at the same moment are kept apart (below).

The release's `ETag` is a strong ETag, kept in `releases.ETag`, and is the `ETag` of the public manifest. It differs between any two releases, because the text it is taken over carries the release number. `Releases.TagOf` writes one line `release {number}`, then one line `document {id} {eTag}` per document in id order, then one line `asset {path} {hash}` per file in path order. The ETag is the first 32 hexadecimal digits of SHA-256 over that text in UTF-8, in quotes (`ContentHash.TagOfText`).

### Why a release is fixed

A release holds two things: each document's body, copied into `release_documents`, and each file's hash, copied into `release_assets`. Neither is a reference to the draft.

- **Documents** — a later save writes `draft_documents`, never `release_documents`.
- **Files** — an upload is kept under the hash of its bytes, and the asset library maps a path to the newest hash. A release keeps the hash it was published with. Replacing the file at a path adds a new blob and moves the library's entry; the old blob stays, and the release still names it (`L2-043` #6).
- **Blobs** — `IBlobStore` has no member that deletes or overwrites a blob. `SaveAsync` of a hash that exists does nothing, and bytes with the same hash are the same bytes.
- **Rows** — `EfReleaseStore` only inserts. No use case updates or deletes a release.

What a child heard in release 3 is therefore what release 3 serves for as long as the store exists (`L2-042` #2). An upload that is not published is not public, because a public path is served from the current release's `release_assets` only.

### Publish the draft as the next release

`PublishReleaseCommand` runs these steps:

1. **Read** — it reads the draft (`IDraftStore.ReadAsync`) and the current release (`IReleaseStore.CurrentAsync`). `EfDraftStore` reads the draft's version, documents and files inside one deferred SQLite read transaction, so the three reads see one draft even when a write lands between them.
2. **Check once more** — it builds the draft's `ContentSet` and calls `ContentChecker.Check`. Every save was checked already, but two things can change under a draft that passed: the kinds, which are read at start and may differ after a deploy, and the blobs, which may be missing from the blob store. A path whose blob `IBlobStore.ExistsAsync` does not find is left out of `ContentSet.Assets`, so the check reports it as `asset-missing`. Any problem answers 400 naming each problem, and the current release stays served (`L2-042` #4).
3. **Gather** — it takes every document of the draft, and the library entry of each picture and recording the documents name, as `ContentResolver` lists them. A file in the library that no document names is not part of the release.
4. **Compare** — the draft equals the current release when both hold the same document ids with the same ETags and the same paths with the same hashes. An equal draft answers 409 and adds no release (`L2-042` #3). An upload no document names does not make the draft differ.
5. **Add** — it builds the `Release` with `Number` set to the current number plus 1 (1 when there is none), `PublishedBy` set to `By`, `PublishedAt` from `TimeProvider` and the note. It calls `TryAddAsync(expectedNumber, release)`.
6. **Answer** — on success, 201 with `Location: /api/v1/admin/releases/{number}` (`L2-042` #1).

The new release is served from the next public request on, with no restart. `IPublishedContent` asks `IReleaseStore.CurrentAsync` on every request, and its cache is keyed by release number. A new number is a number it does not hold, so it reads the new release once.

### Two publishes at the same moment

Two staff may publish at the same moment, on one instance or on two. Both read release N as current and both choose N + 1. Both call `TryAddAsync(N + 1, …)`. The primary key of `releases` lets one insert succeed; the other `SaveChangesAsync` fails on the key and `TryAddAsync` returns null, with none of that release's rows written.

The handler that got null starts again from step 1. It now reads release N + 1 as current. When the draft has not changed since, it equals N + 1 and answers 409. When a save landed in between, the draft differs and it adds N + 2. Each release holds one whole draft, read at one `Version`, and the numbers have no gap and no repeat (`L2-042` #7). The handler starts again at most 3 times, as a draft write does, and then answers 409.

### Restore an earlier release

`RestoreReleaseCommand(Number, By)` reads release `Number` with `IReleaseStore.ReadAsync`. An unknown number is 404.

It then follows the shape of every draft change. It reads the draft and builds a `DraftChange` with `ReplaceAllDocuments` set: the release's documents, saved by `By` now, and one `AssetEntry` per `ReleaseAsset`, with the release's hash, uploaded by `By` now. `ReplaceAllAssets` is not set: a file in the library that none of the release's documents names (one uploaded and not yet used) is kept, so restoring loses no upload. Before it reads the draft, it checks the release's own documents and paths as one `ContentSet`. It then writes the change with `TryWriteAsync`. When the draft changed since it was read, it reads again and retries, at most 3 times, then answers 409. It answers 200 with the number of documents and files the draft now holds.

Restoring publishes nothing. Staff publish the restored draft as they would any other, and it becomes a new release with the next number (`L2-042` #5). The restored files are the blobs that release held, so the bytes it held are served again, even where the file at a path was replaced since (`L2-043` #6). Restoring the current release into a draft that has changed and then publishing it is 409, because the draft then equals the current release.

A restored release is checked against the kinds read at start. When it no longer passes, the draft is left unchanged and the answer is 409 validation problem details with each problem, titled "The change would leave other documents that do not pass the check. Change them together." While the kinds cannot be read, publish and restore answer 503.

Going back is a new release, never a rewrite, for two reasons. A client that holds the current release knows its number and ETags; a rewrite would change what that number means without a sign. A new number gives every client a new manifest ETag, so each fetches what changed and nothing else (`L2-027` #9).

### Seed an empty store from the reviewed pack

`ContentSeeder` runs before the first read, on the first request or the first readiness probe, under a `SemaphoreSlim` so that one seeding runs per process. It applies the migrations, then sends `SeedContentCommand(Pack)`.

- **A release exists** — the command does nothing. A deploy with a changed pack publishes nothing (`L2-042` #9).
- **The store is empty** — `ContentPackReader` reads every document in `pack/documents/`. Each picture and recording the documents name is read from `{Content:AssetsRoot}/pictures/` or `{Content:AssetsRoot}/recordings/`, hashed, saved with `IBlobStore.SaveAsync` and entered in the asset library. A named file that is missing is an `asset-missing` problem. The command checks the pack as one `ContentSet`.
- **The pack fails** — each problem is logged, nothing is written to the draft or the releases, and the store stays empty. With no release, `/health/ready` answers 503 and each public JSON endpoint answers 503 (`L2-042` #8).
- **The draft holds staff work** — a document or file in the draft that `content-pack` did not write (saved while a failing pack kept the store empty). The command writes nothing and logs that staff should publish the draft; their publish is release 1. The write below checks this again against the draft it writes over, so staff work saved meanwhile is never replaced.
- **The pack passes** — the command writes the pack into the draft, replacing all documents and assets, and adds it as release 1 with `TryAddAsync(1, …)`, published by `content-pack`. The draft then equals release 1. The note of release 1 is the `note` string of `pack/pack.json`, read by `ContentPackReader`; it is empty when the file is missing, is not JSON or holds no `note` string. The reviewed pack's note is "The content the frontend bundled when all content became data (ADR 0036)."

Two instances may start on an empty store at once. Each seeds the draft; `TryAddAsync(1, …)` lets one release 1 in, and the other finds the number taken and does nothing more. Before it reads the pack, `ContentSeeder` asks `IReleaseStore.CurrentAsync`: a release added since (by staff, or by another instance) makes it ready whatever its own pack holds.

### Why the store, not the pack, is where content lives

ADR 0036 #7 makes the content store the one place content is changed once it holds a release. Before ADR 0036, both a reviewed file and an editor added versions, and the newest won, so a deploy could silently replace what staff had published. Now one thing publishes: staff, through the API. The pack seeds an empty store and does nothing after that.

The pack stays useful as files. `GET /api/v1/admin/export` returns the draft in the pack's shape, and `POST /api/v1/admin/changes` accepts it, so content can be reviewed, moved between stores and backed up. Moving a changed pack into a store that holds a release is a change and a publish by staff, never a deploy.

### Every instance serves a new release at once

Every instance of `Pibbo.Api` reads the same content store: the instances share one SQLite volume on one node (`PIBBO_REPLICAS`). A release is added by one `SaveChangesAsync` and is visible to every instance from the next read. `IPublishedContent` on each instance asks `IReleaseStore.CurrentAsync` on every request. That call reads one row of `releases`, so it is cheap. No instance needs a restart, a message or a cache flush, and none serves an older release once the new one is committed.

Acceptance tests call the API over HTTP against the fixture content in `backend/tests/Pibbo.Api.AcceptanceTests/Fixtures/content/`, and against the reviewed pack only in the tests named for it.

## Requirements

The feature realises the following level-2 (L2) requirement. It refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-042` | `L1-032` | Content releases. A release is the draft at one moment, with a number: every document and the hash of every picture and recording they name. The newest release is the one served. |

Acceptance criteria of `L2-042` (Content releases):

1. Given a draft that differs from the published release, when `POST /api/v1/admin/releases` is called, then a release with the next number is added, with who published it, when and their note, and it is served from then on without a restart.
2. Given a release, when anything is published, restored, saved or uploaded afterwards, then that release still holds exactly what it held: its documents, and the bytes of its pictures and recordings.
3. Given a draft equal to the published release, when published, then 409 is returned and no release is added.
4. Given a draft that no longer passes every check (the kinds changed, or a file is gone), when published, then 400 names each problem and the release before it stays served.
5. Given an earlier release, when `POST /api/v1/admin/releases/{number}/restore` is called, then the draft becomes that release's documents and files; publishing it adds a new release.
6. Given the releases, when `GET /api/v1/admin/releases` is called, then they are listed newest first with number, who, when and note, a page at a time; `GET /api/v1/admin/releases/{number}` lists its documents and files.
7. Given two publishes at the same moment, when both finish, then each release holds one whole draft, and the numbers have no gap and no repeat.
8. Given an empty store, when the backend starts, then the reviewed content pack kept with the backend is checked and published as release 1; with a pack that fails, nothing is published and `/health/ready` answers 503.
9. Given a store that already holds a release, when the backend starts with a changed pack, then nothing is published: the store is where content is changed.

## Diagrams

The administration site in the diagrams is planned and not built (ADR 0036, open for the repository owner). Any HTTPS caller with a staff token, such as an acceptance test, stands in its place.

### System context

Staff publish and restore releases through the administration site, which calls Pibbo's administration API. The child is served the newest release only; a grown-up is beside or nearby and is not needed to make the feature work.

![C4 system context for content releases](diagrams/c4-context.png)

### Containers

Every instance of `Pibbo.Api` reads and writes one content store and one blob store. It reads the kinds and, for an empty store, the reviewed pack from `backend/content`.

![C4 container view for content releases](diagrams/c4-container.png)

### Components

The release endpoints send one request per call. The handlers read the draft through `IDraftStore`, check it with `ContentChecker`, and add or read releases through `IReleaseStore`. `ContentSeeder` sends `SeedContentCommand` with the pack `ContentPackReader` reads.

![C4 component view for content releases](diagrams/c4-component.png)

### Class structure

The four release requests and `SeedContentCommand` depend on the three ports. `EfReleaseStore` writes the tables `releases`, `release_documents` and `release_assets`; a release copies its documents and file hashes and holds no link back to the draft.

![Class diagram for content releases](diagrams/class.png)

### Publish the draft as the next release

The handler checks the draft once more and answers 400 with each problem, then answers 409 when the draft equals the current release. It adds the release under the next number; when another publish took that number first, it starts again and finds either an equal draft (409) or a changed one (the number after).

![Sequence for publish the draft as the next release](diagrams/sequence-publish-release.png)

### Restore an earlier release into the draft

The handler reads the release and checks it against the kinds read now; a release that no longer passes is 409 and the draft is unchanged. Otherwise it replaces every document of the draft with the release's, sets each of the release's files to the hash it held, keeps any other library entry, and publishes nothing. Publishing the restored draft adds a new release.

![Sequence for restore an earlier release into the draft](diagrams/sequence-restore-release.png)

### Seed an empty store at start

Before the first read, `ContentSeeder` applies the migrations and sends `SeedContentCommand`. A store that holds a release is left as it is; an empty one gets the pack as release 1 when it passes, and stays empty, with `/health/ready` at 503, when it fails.

![Sequence for seed an empty store from the reviewed content pack](diagrams/sequence-seed-content.png)
