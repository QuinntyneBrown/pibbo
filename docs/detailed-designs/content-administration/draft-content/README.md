# Draft content

## Overview

Pibbo's content is data ([ADR 0036](../../../adr/0036-data-driven-content.md)): documents of reviewed kinds, published together as numbered releases. A child is served the newest release and nothing else ([Serve versioned content](../../content-service/serve-content/README.md)). This feature is where content changes before it is published. Staff change documents in one draft, one document at a time or several together, through authenticated endpoints under `/api/v1/admin`. An administration site is to be built on these endpoints; it does not exist yet.

The draft has one invariant: it passes every check at all times. Every change is checked as the draft it would leave, before anything is written. A change that fails is refused and the draft stays as it was. The draft can therefore always be published, and a problem is met by the person who made it, at the moment they make it.

A save carries the document's ETag in `If-Match`, so two editors cannot overwrite each other's work without seeing it. Under that, the draft has a version token, so two saves that arrive together are checked one after the other and never against a draft that has already moved.

Staff also preview the draft in the shape the public API serves and export it as a content pack. Publishing the draft as a release, the asset library and the kinds are other features of this subsystem (`L2-042`, `L2-043`, `L2-040`); this design names them only where draft content meets them.

- **draft** — one working set of documents, with the asset library they name, that staff change and that no child is served
- **document** — unit of content with an id, a kind and a body; in the draft it also carries who saved it and when
- **kind** — reviewed definition of the fields a document holds and the content rules it obeys, kept in `backend/content/kinds/`
- **check** — test of a set of documents against their kinds, their references, the files they name and the content rules, done by `ContentChecker`
- **problem** — one way content fails the check: the document, the field path, a stable code and a message
- **change** — documents to save and ids to remove, applied together or not at all
- **version token** — `draft_state.Version`, the number that every write to the draft compares and raises by one
- **content pack** — every document of a draft as `{ id, kind, body }`, the form the reviewed pack in `backend/content/pack/` uses
- **staff** — people with the `content-editor` role who change and publish content

## Description

The feature is a vertical slice through the backend in `backend/` ([ADR 0035](../../../adr/0035-content-backend.md), [ADR 0036](../../../adr/0036-data-driven-content.md)). `Pibbo.Api` maps HTTP to requests and results to contracts. `Pibbo.Application` holds one MediatR request per use case and the ports. `Pibbo.Domain` holds the check and how references are filled in. `Pibbo.Infrastructure` implements the ports over EF Core and SQLite. Dependencies point inward.

Every route is under `/api/v1/admin`, behind the `ContentEditor` policy: no token is 401, a token without the `content-editor` role 403 (`L2-031` #1, #2). JSON is camelCase. A malformed id is 400 problem details before any handler runs.

| Request | Answers |
|---------|---------|
| `GET /documents` | 200 `{ documents: [{ id, kind, eTag, savedBy, savedAt, changed }], removed: [ids] }` |
| `GET /documents/{id}` | 200 `{ id, kind, body, eTag, savedBy, savedAt }` with an `ETag` header; 404 |
| `PUT /documents/{id}` with `{ kind, body }` | 201 for a new document, 200 for a changed one: `{ id, kind, eTag, savedBy, savedAt }` with an `ETag` header; 400; 409; 412; 428 |
| `DELETE /documents/{id}` | 204; 404; 409; 412; 428 |
| `POST /changes` with `{ save: [{ id, kind, body, ifMatch? }], remove: [{ id, ifMatch? }], replaceAll?: bool }` | 200 `{ saved: [{ id, kind, eTag }], removed: [ids] }`; 400; 409; 412; 428 |
| `POST /checks` with the same body | 200 `{ passes, problems: [{ document, path, code, message }] }`; saves nothing |
| `GET /preview/manifest`, `/preview/activities/{id}`, `/preview/lessons/{id}`, `/preview/documents/{id}` | The public shapes of `L2-027`, made from the draft; `contentVersion` is `"draft"` |
| `GET /export` | 200 `{ documents: [{ id, kind, body }], assets: [{ path, hash, size, type }] }` |

- **Administration endpoints** — the routes above in `Pibbo.Api`. Each sends one MediatR request and maps its result to a contract record or to problem details. `savedBy` is the token's `sub`.
- **`SaveDocumentCommand(Id, Kind, Body, IfMatch, By)`, `RemoveDocumentCommand(Id, IfMatch, By)`** — save or remove one document.
- **`ApplyChangesCommand(Save[], Remove[], ReplaceAll, By)`** — save and remove several documents as one change.
- **`CheckChangesQuery(Save[], Remove[], ReplaceAll)`** — check the same change and save nothing.
- **`ListDraftDocumentsQuery`, `GetDraftDocumentQuery(Id)`** — list the draft against the published release; read one document.
- **`PreviewManifestQuery`, `PreviewActivityQuery(Id)`, `PreviewLessonQuery(Id)`, `PreviewDocumentQuery(Id)`** — the draft in the public shape.
- **`ExportDraftQuery`** — the draft as one content pack.
- **`IDraftStore`** — port over the draft. `ReadAsync` returns a `Draft`. `TryWriteAsync(read, change)` writes a `DraftChange` only if the draft is still the one read, and returns false otherwise. `EfDraftStore` implements it over the tables `draft_state`, `draft_documents` and `assets` of `ContentDbContext`.
- **`Draft(Version, Documents, Assets)`** — the draft as read: its version token, each `DraftDocument(Document, SavedBy, SavedAt)`, and each `AssetEntry(Path, Hash, ContentType, Size, UploadedBy, UploadedAt)` of the asset library.
- **`DraftChange`** — what one write does: the documents to save, the ids to remove, the assets to save, the asset paths to remove, and `ReplaceAllDocuments` and `ReplaceAllAssets`, which make the sent set the whole draft.
- **`IReleaseStore`** — port over the releases. `CurrentAsync` and `ReadAsync(number)` give the published release, against which the list marks what changed.
- **`ContentDocument(Id, Kind, Body)`** — a document. Its `ETag` is strong: the first 32 hexadecimal digits of SHA-256 over `CanonicalJson.Write(kind, body)`. Two equal bodies of one kind have one ETag, wherever and whenever they are saved.
- **`ContentSet`** — immutable set of documents by id, with the asset paths that exist. `With(save, remove)` gives the set a change would leave; `WithAssets(...)` sets the paths.
- **`ContentChecker`** — domain service. `Check(set)` returns every `ContentProblem` of a whole set, in order of document id and then path.
- **`ContentProblem(Document, Path, Code, Message)`** — one problem. `Path` is a dotted path from the body's root, such as `words.cat.sounds[1]`, and is empty for the document itself. `Code` is stable and kebab-case, such as `field-missing`, `text-characters`, `reference-missing` or `rule-word-spelling`. `Message` never repeats a value that was sent.
- **`ContentResolver`** — fills in embedded references and lists pictures, recordings and numbers, for the preview as for the public API.
- **`TimeProvider`** — the clock that stamps `savedAt`.

### The invariant: the draft always passes every check

Every request that changes the draft has one shape:

1. Read the draft with `IDraftStore.ReadAsync`.
2. Build the `ContentSet` the change would leave: the draft's documents and asset paths, `With` the documents to save and without the ids to remove.
3. Check the whole set with `ContentChecker.Check`.
4. Refuse with the problems, or write with `TryWriteAsync`.
5. When `TryWriteAsync` returns false, read again and repeat from step 2, at most 3 times; then answer 409.

The whole set is checked, not only the documents sent, because a change reaches beyond them. A document refers into another (`count-the-toys` names its toys by keys of the `things` document), and a rule such as `numbers-recorded` reads the `numbers` document. Saving `things` without `duck` leaves `count-the-toys` referring to an entry that is gone, though `count-the-toys` was not touched.

The removal of a picture or recording the draft names is refused in the same spirit (`L2-043` #4), and a restore replaces the draft with a release that passed when it was published. The draft can still stop passing from outside a request: a deploy can bring a kind with a new rule, or a file can be lost from the blob store. Publishing such a draft is refused with its problems (`L2-042` #4). While it lasts, a save that leaves those problems in place is refused by the rule below. Problems that were in the draft before the change are not left out: the whole set is checked and every problem it finds is in the answer. A save is therefore refused while the draft holds such a problem in any document: 409 when every problem is in a document it did not send, 400 when one is in a document it sent. The way out is a change that also fixes the documents with those problems.

### 400 and 409

When the check finds problems, nothing is written, and the answer is validation problem details. `errors` holds the messages keyed `"{document}:{path}"`, and the extension `problems` lists each `{ document, path, code, message }`. The status says whose problem it is:

- **400** — at least one problem is in a document the request sent. The sender fixes what was sent (`L2-041` #2).
- **409** — every problem is in a document the request did not send. What was sent is well formed, but the draft it would leave is not. The `document` of each problem names a document that uses what the change takes away (`L2-041` #4).

A 400 for a picture the asset library does not hold, sent in the `things` document:

```json
{ "status": 400, "errors": { "things:things.duck.picture": ["…"] },
  "problems": [{ "document": "things", "path": "things.duck.picture", "code": "asset-missing", "message": "…" }] }
```

A 409 for the same document saved without `duck`, which `count-the-toys` still names:

```json
{ "status": 409, "errors": { "count-the-toys:toys[1]": ["…"] },
  "problems": [{ "document": "count-the-toys", "path": "toys[1]", "code": "reference-missing", "message": "…" }] }
```

The way out of a 409 is to change both documents as one change through `POST /changes`. The title of a 400 is "The content does not pass the check." and of such a 409 "The change would leave other documents that do not pass the check. Change them together." (`AdministrationResults`). Each message is written by `ContentChecker` and never repeats a value that was sent: `asset-missing` is "No picture is in the library at this path." (or "No recording …"), and `reference-missing` is "There is no entry with this key in the document this refers to.", "The document this refers to is not there." or "The document this refers to has no entries at that path."

### `If-Match` and the version token

Two guards keep two editors from overwriting each other. They work at different scales.

- **`If-Match`, per document** — guards a person. An editor reads a document with its ETag, edits it for minutes, and sends the ETag back as `If-Match`. Before the check, the handler compares it strongly with the ETag of the document in the draft it read; `*` matches any. A document that exists and is saved or removed without `If-Match` is 428; with an ETag that is no longer current, 412 (`L2-041` #3). Either way the draft is unchanged. A new id needs no `If-Match`. An `If-Match` sent for an id the draft does not hold matches nothing, `*` included, and is 412 (`Preconditions.Check`). A weak ETag never matches. When one item of a change is 412 and another 428, the answer is 412.
- **Version token, per draft** — guards the check. Two saves of different documents can be checked against the same draft at the same moment, each passing alone and together leaving a draft that fails. `TryWriteAsync` writes only if `draft_state.Version` still equals `Draft.Version` as read, and raises it by one in the same write. The second save finds the version moved, gets false, reads the draft again and is checked against the first save's result. The comparison of `If-Match` is part of each repeat, so a save that lost the race to another save of the same document is 412, not a silent overwrite.

`draft_state.Version` is an EF Core concurrency token. Each write is one `SaveChangesAsync`, which SQLite applies as one transaction, so a change is all or nothing. After 3 repeats that each find the draft moved, the answer is 409; its problem details carry no `problems`, and its title is "The draft kept changing. Read it again and retry."

An ETag is a hash of the content, not a counter. Saving a body that equals the current one keeps the ETag, so an editor holding that ETag is not refused for a change that changed nothing.

### Save one document (`L2-041` #1 to #4)

`PUT /documents/{id}` sends `SaveDocumentCommand`. When the check passes and `TryWriteAsync` returns true, the draft holds the document as a `DraftDocument` with `SavedBy` from the token and `SavedAt` from `TimeProvider`. The answer is 201 when the draft held no document with that id and 200 when it replaced one, with `{ id, kind, eTag, savedBy, savedAt }` and the `ETag` header.

`DELETE /documents/{id}` sends `RemoveDocumentCommand` and follows the same shape: 404 for an id the draft does not hold, 428 and 412 as above, 409 when another document still refers into it, and 204 when it is gone. The removed document has no body, so it carries no problem, and a removal is never 400 for its content.

### Several documents as one change, and the dry run (`L2-041` #5)

`POST /changes` sends `ApplyChangesCommand`. Its `save` items are documents with an optional `ifMatch`, its `remove` items ids with an optional `ifMatch`. Each `ifMatch` is compared as `If-Match` is (`*` matches any); one that is not current makes the answer 412 and nothing is saved. An item for a document that exists needs an `ifMatch`, as `PUT` and `DELETE` need `If-Match` (`L2-041` #3): without one the answer is 428 and nothing is saved. An item for a document the draft does not hold needs none. A change with `replaceAll: true` (a whole pack applied on purpose) needs none either; an `ifMatch` it gives is still compared. With `replaceAll: true`, the sent documents become the whole draft: every document the request does not save is removed. The change is one `DraftChange` and one write, so all of it is saved or none of it is.

400 and 409 follow the rule above, with "sent" meaning the `save` items. The answer lists `saved` with each document's new ETag and `removed` with the ids that went. A `remove` item for an id the draft does not hold is already gone: it is skipped, is not listed in `removed`, and does not refuse the change. With an `ifMatch`, though, it is 412 like any `ifMatch` for an id the draft does not hold. A change names each id once and saves or removes at most 200 documents; otherwise it is 400 before any handler runs.

`POST /checks` sends `CheckChangesQuery` with the same body. It reads the draft, builds the set the change would leave and checks it, then answers 200 `{ passes, problems }` and writes nothing. `passes` is false when any problem is found. A site calls it as an editor types, or before a large change, and shows each problem against its field. `/checks` does not compare `ifMatch` at all: a stale or missing `ifMatch` is neither reported nor refused, and only `POST /changes` answers 412 or 428.

### List and read the draft (`L2-041` #6)

`ListDraftDocumentsQuery` reads the draft and the published release. A document is `changed` when the release holds no document with its id or holds one with another ETag. `removed` lists the ids the release holds and the draft does not. With no release published, every document is `changed`. `GetDraftDocumentQuery` returns one document with its body and its ETag in the header, for an editor to edit and send back with `If-Match`.

### Only the release is public (`L2-041` #7)

The public queries read through `IPublishedContent`, which reads `IReleaseStore` only. No public route reads `IDraftStore`, and the draft's tables are not the release's tables. A draft that differs from the release changes nothing a child is served until it is published as a release (`L2-042` #1).

### Preview in the public shape (`L2-041` #8)

The four preview queries read the draft, build its `ContentSet` with the asset library's paths, and resolve the document with `ContentResolver` as the public queries do. The answers use the public contracts of `L2-027`: an activity with its catalogue fields, filled-in references, numbers, pictures and recordings; the manifest with `contentVersion` `"draft"`. An unknown id is 404 and a malformed one 400, as on the public routes. The pictures and recordings a preview names are served to staff from the library by `GET /assets/{folder}/{**path}` (`L2-043` #2). Preview answers are not held in a cache: `DraftServing.BuildAsync` reads the draft and builds it with `ContentServing.Build` for each request. The manifest lists only the library files a draft document names, and its ETag is a hash of its own representation, not a release's. Nothing the preview reads is ever served to a child.

### Export as a content pack (`L2-041` #9)

`ExportDraftQuery` returns every document of the draft as `{ id, kind, body }`, in the form of the reviewed pack, and every file of the asset library as `{ path, hash, size, type }`. The bodies are returned as they are held, with no reference filled in.

Sent to `POST /changes` as `save` items on an empty draft, or with `replaceAll: true`, the pack gives the same ETags, because an ETag depends only on the kind and the canonical body. A change carries no files: the check needs every file a document names to be in the asset library. The `assets` list says which files, by hash, the library shall hold before the pack is applied; a file that is missing is a 400 `asset-missing` in the document that names it. No endpoint moves files between stores. A site reads each file from one store with `GET /api/v1/admin/assets/{folder}/{**path}` and uploads it to the other with `PUT` at the same path; the hash each upload answers with can be compared with the hash in the `assets` list.

### What an administration site can build on it

- **Document list** — `GET /documents`, with a mark on each `changed` document and a list of those `removed` since the release, so staff see what a publish would change.
- **Editor form** — the kind from `GET /kinds/{kind}` (`L2-040` #7) draws the form; `GET /documents/{id}` fills it; `PUT /documents/{id}` saves it with the ETag read.
- **Problems by field** — each problem's `document` and `path` place it on a field, and its `code` chooses what the site says. `POST /checks` gives the same problems before saving.
- **Conflicts** — 412 tells the editor that someone else saved the document since it was read; the site reads it again and shows both. 428 means the site forgot `If-Match`.
- **Linked edits** — a 409 names the documents that use what a save takes away; the site offers to edit them together through `POST /changes`.
- **Preview** — the screens of the app can be drawn from `/preview/…` exactly as they will be served.
- **Backup and review** — `GET /export` gives a pack that can be kept in files, reviewed and applied to another store.

CORS admits the configured `Cors:AdminOrigin` to `/api/v1/admin` with `GET`, `PUT`, `POST` and `DELETE` and the headers `Authorization`, `Content-Type` and `If-Match`, and exposes `ETag` and `Location` to it (`L2-030` #3). With no origin configured, a site on another origin cannot call the API.

Acceptance tests call the API over HTTP with a staff token against the fixture content in `backend/tests/Pibbo.Api.AcceptanceTests/Fixtures/content/`.

## Requirements

The feature realises the following level-2 (L2) requirement. It refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-041` | `L1-032` | Draft content. Staff change content in one draft, a document at a time or several together. The draft passes every check at all times; no child is served any of it. |

Acceptance criteria of `L2-041` (Draft content):

1. Given a document that passes every check, when `PUT /api/v1/admin/documents/{id}` is called, then the draft holds it with who saved it and when, and 201 is returned for a new document or 200 for a changed one, with its ETag.
2. Given a document that fails a check, when saved, then 400 names each field and why, and the draft is unchanged.
3. Given a document that exists, when saved or deleted without `If-Match`, then 428 is returned; with an ETag that is no longer current, 412; and the draft is unchanged.
4. Given a change that would leave another document referring to something that is no longer there, when saved or deleted, then 409 names the documents that use it, and the draft is unchanged.
5. Given several documents that must change together, when sent to `POST /api/v1/admin/changes`, then all are saved or none; `POST /api/v1/admin/checks` reports the problems of the same change and saves nothing.
6. Given the draft, when `GET /api/v1/admin/documents` is called, then each document is listed with its kind, ETag, who saved it and when, and whether it differs from the published release.
7. Given a draft that differs from the published release, when any public endpoint is called, then only the published release is served.
8. Given a staff token, when `GET /api/v1/admin/preview/…` is called for the manifest, an activity, a lesson or a document, then the draft is returned in the shape the public API serves.
9. Given the draft, when `GET /api/v1/admin/export` is called, then every document is returned as one content pack; sending that pack to `POST /api/v1/admin/changes` on an empty draft gives the same ETags.

## Diagrams

The administration site in the sequence diagrams stands for any caller with a staff token: the site once it is built, and the acceptance tests until then.

### System context

Staff change content through an administration site that calls Pibbo, and an identity provider vouches for their token. The child is served only what staff have published.

![C4 system context for draft content](diagrams/c4-context.png)

### Containers

`Pibbo.Api` holds the draft and the releases in the content store and reads the kinds once at start. The administration site calls `/api/v1/admin` from its configured origin; the `pibbo` application reads only the public routes.

![C4 container view for draft content](diagrams/c4-container.png)

### Components

The administration endpoints send one request per call. Each request that changes the draft reads it through `IDraftStore`, checks the set it would leave with `ContentChecker`, and writes with `TryWriteAsync`. The previews resolve the draft with `ContentResolver`; the public queries read only `IReleaseStore`.

![C4 component view for draft content](diagrams/c4-component.png)

### Class structure

The commands and queries depend on `IDraftStore`, `ContentChecker` and `TimeProvider`; the list also reads `IReleaseStore`. A `Draft` holds `DraftDocument`s and `AssetEntry`s, and a `DraftChange` is what one write applies.

![Class diagram for draft content](diagrams/class.png)

### Save one document

The handler reads the draft, compares `If-Match`, builds the set the save would leave and checks it. Problems in the sent document are 400 and problems only in others 409; otherwise `TryWriteAsync` writes, and a draft that moved since it was read sends the handler back to read it again, at most 3 times.

![Sequence for save one document](diagrams/sequence-save-document.png)

### Several documents as one change, and the dry run

`POST /checks` builds and checks the change and writes nothing. `POST /changes` does the same, compares each `ifMatch`, and writes the whole change in one `TryWriteAsync`, so all of it is saved or none of it is.

![Sequence for several documents as one change and the dry-run check](diagrams/sequence-apply-and-check-changes.png)

### Preview in the public shape

A preview reads the draft, not a release, and resolves the document as the public API does, so the answer has the public shape with `contentVersion` `"draft"`.

![Sequence for preview in the public shape](diagrams/sequence-preview.png)

### Export, and apply the pack to an empty draft

The export returns every document's id, kind and body and every file's hash. Applied to an empty draft through `POST /changes`, the same bodies give the same ETags.

![Sequence for export and apply the pack to an empty draft](diagrams/sequence-export.png)
