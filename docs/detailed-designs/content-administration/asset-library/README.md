# Asset library

## Overview

Pibbo's content is data ([ADR 0036](../../../adr/0036-data-driven-content.md)): documents of reviewed kinds, published together as numbered releases. Documents name pictures and recordings by path, such as `/pictures/count/teddy.jpg` or `/recordings/words/cat.wav`. This feature is where those files live: how staff upload them, list them and remove them, and how a child is served the file a release was published with.

Every file is kept by the hash of its bytes. The asset library maps a path to the hash of the newest file uploaded to it, and the draft names files through the library. A release copies the hash it was published with. Uploading new bytes to a path adds a new file and moves the library's entry; it changes nothing a release holds. So a release's recordings can never change under it, and an upload is not public until a release names it.

Upload checks are the ones of `L2-031` #3, extended to the files Pibbo ships: WAV recordings and JPEG pictures. This design realises only criterion 3 of `L2-031`. Tokens and roles (#1, #2), text (#4) and package audits (#5) are realised by [Content administration security](../../security/admin-content-security/README.md). Publishing and restoring a release are [Content releases](../content-releases/README.md); the draft and its invariant are [Draft content](../draft-content/README.md). This design names them only where files meet them.

- **asset library** — draft's map from a picture or recording path to the hash of its newest upload, with type, size, who uploaded it and when
- **asset path** — path of a picture under `/pictures/` or a recording under `/recordings/`, in lowercase segments, at most 256 characters
- **blob** — bytes of one picture or recording, kept under the hash of those bytes
- **content addressing** — keeping each file under a name made from its bytes, so a name always means the same bytes
- **sniffing** — deciding a file's type from its first bytes alone, never from the type the sender declares
- **usedBy** — ids of the draft documents whose `picture` or `recording` fields name a path
- **staff** — people with the `content-editor` role who change and publish content

## Description

The feature is a vertical slice through the backend in `backend/` ([ADR 0035](../../../adr/0035-content-backend.md), [ADR 0036](../../../adr/0036-data-driven-content.md)). `Pibbo.Api` maps HTTP to requests and results to contracts. `Pibbo.Application` holds one MediatR request per use case and the ports. `Pibbo.Domain` holds the media types, the path rules, the SVG sanitiser and the check. `Pibbo.Infrastructure` implements the ports over EF Core, SQLite and the file system. Dependencies point inward.

The administration routes are under `/api/v1/admin`, behind the `ContentEditor` policy: no token is 401, a token without the `content-editor` role 403 (`L2-031` #1, #2). They belong to the OpenAPI document `admin`. JSON is camelCase.

| Request | Operation | Answers |
|---------|-----------|---------|
| `PUT /api/v1/admin/assets/{folder}/{**path}`, body: the file's bytes | `uploadAsset` | 201 for a new path, 200 for a replaced one: `{ path, hash, type, size }`; 400; 413; 415 |
| `GET /api/v1/admin/assets?folder=&after=&limit=` | `listAssets` | 200 `{ assets: [{ path, type, size, hash, uploadedBy, uploadedAt, usedBy: [ids] }], next }` |
| `GET /api/v1/admin/assets/{folder}/{**path}` | `getDraftAsset` | 200 the bytes the library holds at that path; 404 |
| `DELETE /api/v1/admin/assets/{folder}/{**path}` | `removeAsset` | 204; 404; 409 naming `usedBy` |
| `GET /pictures/{**path}`, `GET /recordings/{**path}` | public | 200 the bytes the current release holds at that path, `ETag: "<hash>"`, `Cache-Control: no-cache`; 304; 404 |

- **Administration endpoints** — the four `/assets` routes in `Pibbo.Api`. Each sends one MediatR request and maps its result to a contract record or to problem details. The upload route reads at most `MediaType.MaxUploadBytes` + 1 byte of the body, so nothing past 2 MB is read. It joins `folder` and `path` into `/{folder}/{path}`. `uploadedBy` is the token's `sub`.
- **Content endpoints** — the public `/pictures` and `/recordings` routes. They send `GetAssetQuery(Path)` and set `ETag` and `Cache-Control`. A request is logged with the route template `/pictures/{asset}` or `/recordings/{asset}`, never the path itself.
- **`UploadAssetCommand(Path, Content, By)`** — keeps a file in the library. Its FluentValidation validator checks the path, the size and the sniffed type before the handler runs. The handler sanitises an SVG, hashes the bytes, saves the blob and writes the library entry.
- **`RemoveAssetCommand(Path, By)`** — removes a path from the library, or answers 409 with the documents that still name it.
- **`ListAssetsQuery(Folder, After, Limit)`** — one page of the library, by folder, with `usedBy` for each file.
- **`GetDraftAssetQuery(Path)`** — the bytes the library holds at a path, for staff.
- **`GetAssetQuery(Path)`** — the bytes the current release holds at a path, for anyone. It reads through `IPublishedContent`.
- **`MediaType`** — a type that may be uploaded: `ContentType`, `Extension`, `Folder` and `MaxBytes`. `Sniff(bytes)` decides the type from the first bytes. `FitsPath(path)` holds when the path is in the type's folder with the type's extension. `ForExtension(extension)` gives the type an extension names.
- **`AssetPath`** — `IsWellFormed`: `/pictures/` or `/recordings/`, then lowercase segments of letters, digits, hyphens and underscores, the last with an optional extension, at most 256 characters. No segment can be empty, hidden, `.` or `..`, so a path never leaves its folder.
- **`SvgSanitiser`** — `Sanitise(bytes)` keeps the drawing and drops scripts, styles, `foreignObject`, animation, event handlers and any reference outside the drawing. It returns null for a file that is not a well-formed SVG or that declares a DTD.
- **`IBlobStore`** — port over the blobs: `ExistsAsync(hash)`, `SaveAsync(hash, bytes)` (idempotent and atomic) and `OpenAsync(hash)`. It has no member that replaces or deletes a blob.
- **`FileBlobStore`** — implements `IBlobStore` on the file system.
- **`IDraftStore`** — port over the draft. `ReadAsync` returns a `Draft`; `TryWriteAsync(read, change)` writes a `DraftChange` only if the draft is still the one read. `EfDraftStore` implements it.
- **`Draft(Version, Documents, Assets)`**, **`AssetEntry(Path, Hash, ContentType, Size, UploadedBy, UploadedAt)`** — the draft as read, and one entry of its library.
- **`DraftChange`** — what one write does; this feature uses its assets to save and its asset paths to remove.
- **`IReleaseStore`**, **`ReleaseAsset(Path, Hash, ContentType, Size)`** — the releases, and one file a release holds.
- **`ContentSet`**, **`ContentChecker`**, **`ContentProblem`** — the set of documents with the asset paths that exist, the check of that set, and one problem it finds. A path that a document names and the set does not hold is an `asset-missing` problem.
- **`UsedBy`**, **`DocumentAssets`** — which draft documents name each path, read from each document's own body through its kind's fields.
- **`TimeProvider`** — the clock that stamps `uploadedAt`.

### Allowed files (`L2-031` #3)

The type of a file is decided by `MediaType.Sniff` from its first bytes. The `Content-Type` the sender declares is never read.

| `ContentType` | Extension | Folder | Cap | First bytes |
|---------------|-----------|--------|-----|-------------|
| `audio/mpeg` | `mp3` | `recordings` | 1 MB | `ID3`, or an MPEG frame sync |
| `audio/ogg` | `ogg` | `recordings` | 1 MB | `OggS` |
| `audio/wav` | `wav` | `recordings` | 1 MB | `RIFF`, four bytes, `WAVE` |
| `image/webp` | `webp` | `pictures` | 2 MB | `RIFF`, four bytes, `WEBP` |
| `image/jpeg` | `jpg` | `pictures` | 2 MB | `FF D8 FF` |
| `image/svg+xml` | `svg` | `pictures` | 2 MB | Text that starts `<svg`, `<?xml`, `<!--` or `<!DOCTYPE svg`, and that `SvgSanitiser` accepts |

WAV and WebP both start with `RIFF`; bytes 8 to 11 tell them apart. 1 MB is 1,048,576 bytes.

The validator stops at the first rule that fails, in this order:

1. **Path** — a path `AssetPath.IsWellFormed` refuses is 400 with code `asset-path`.
2. **Upload cap** — more than `MediaType.MaxUploadBytes` (2 MB) is 413 with code `payload-too-large`. The endpoint read one byte past the cap, so it knows the body was longer without reading the rest.
3. **Type** — no allowed type sniffed, a type whose folder or extension does not fit the path (`FitsPath`), or an SVG that `SvgSanitiser` refuses is 415 with code `unsupported-media-type`. A JPEG sent to `/pictures/count/teddy.webp`, or a WAV sent under `/pictures/`, is 415.
4. **Type cap** — more than the type's `MaxBytes` is 413 with code `payload-too-large`. A recording of 1.5 MB is 413.

Each refusal is problem details, and nothing is written. The codes are the ones `UploadErrorCodes` names today; the endpoint maps them to the status.

### Keep a file: hash, blob, library entry (`L2-043` #1)

When the validator passes, the handler of `UploadAssetCommand` runs these steps:

1. **Sanitise** — an SVG is replaced by what `SvgSanitiser.Sanitise` keeps. Every other type is kept byte for byte.
2. **Hash** — it hashes the bytes that are kept, not the bytes that were sent. The hash is SHA-256, written as 64 lowercase hexadecimal digits (`ContentHash.OfBytes`).
3. **Save the blob** — `IBlobStore.SaveAsync(hash, bytes)`. A hash that is already kept is left as it is.
4. **Write the library entry** — it writes through `DraftWrites`, as every draft change does ([Draft content](../draft-content/README.md)): read the draft, then `TryWriteAsync` with a `DraftChange` that saves `AssetEntry(Path, Hash, ContentType, Size, By, now)`. It runs no check of the draft, because an upload never takes away what a document names. When the draft moved since it was read, it reads again and repeats, at most 3 times, then answers 409.
5. **Answer** — 201 with `Location: /api/v1/admin/assets/{folder}/{path}` when the library held no entry at the path, 200 when it replaced one, with `{ path, hash, type, size }`.

An upload adds a path or keeps one, so it takes nothing away that a document names and adds no problem of its own. The handler does not check the draft, so an upload is never refused for problems the draft holds from outside a request (a new rule after a deploy, a lost blob). It neither adds them nor clears them; the publish check still finds them.

The blob is saved before the entry. The library therefore never names a hash with no blob. When the entry is not written (409, or a crash), the blob stays with nothing naming it; it is harmless, and a later upload of the same bytes finds it.

Uploading bytes equal to what the library already holds at the path gives the same hash and answers 200; the entry is written again with who uploaded it and when.

### Content addressing (ADR 0036 #6)

A blob's name is the hash of its bytes, so a hash always means the same bytes. Three facts follow:

- **A release cannot change under its children.** A release copies each file's hash into `release_assets` when it is published. Later uploads to that path add new blobs and move only the library's entry. The blob the release names is never overwritten or deleted, so release 3 sounds the same for as long as the store exists.
- **An upload is private until it is published.** The public routes read the current release's `release_assets`, never the library (`assets`). A file uploaded and not published is served to staff only, through `GET /api/v1/admin/assets/{folder}/{**path}` (`L2-043` #2).
- **Going back gives back the bytes.** Restoring a release writes its hashes into the library ([Content releases](../content-releases/README.md)). Publishing that draft adds a release that names the earlier blobs again, so the bytes that release held are served again even where the file at the path was replaced since (`L2-043` #6).

Equal bytes are kept once, wherever they are uploaded: two paths with the same bytes share one blob.

### The `assets` table and the blob folder

The library is the table `assets` of `ContentDbContext`. Each release's files are the table `release_assets`.

| Table | Key | Columns | Holds |
|-------|-----|---------|-------|
| `assets` | `Path` | `Hash`, `ContentType`, `Size`, `UploadedBy`, `UploadedAt` | The library: the newest file at each path the draft holds |
| `release_assets` | `ReleaseNumber` + `Path` | `Hash`, `ContentType`, `Size` | Each picture and recording a release's documents name, by hash |

A write to `assets` is part of one draft write. It sets `draft_state.Version` to the next number where it is still the number read, in the same `SaveChangesAsync`. Two uploads, or an upload and a save, that arrive together are therefore written one after the other, never against a draft that has already moved.

`FileBlobStore` keeps each blob at `{Content:BlobsRoot}/{hash[..2]}/{hash}`. The first two characters of the hash name a folder, so no folder holds every blob. `SaveAsync` writes the bytes beside that path and moves them into place, so a reader never opens a half-written blob. `Content:BlobsRoot` defaults to a folder `blobs` beside the database file, and is `/data/blobs` in the container image.

No use case deletes a blob. A blob that no release and no library entry names stays on disk. Nothing in the code collects such blobs: `IBlobStore` has no member that deletes one, and no job or command removes files under `Content:BlobsRoot`.

### Serve a published file (`L2-043` #2, #3)

`GET /pictures/{**path}` and `GET /recordings/{**path}` send `GetAssetQuery(Path)`. The handler asks `IPublishedContent` for the `ReleaseAsset` the current release holds at the path, then opens its blob with `IBlobStore.OpenAsync(hash)`.

- **Found** — 200 with the bytes and the release's `ContentType`, `ETag: "<hash>"` and `Cache-Control: no-cache`.
- **Still current** — a request whose `If-None-Match` equals `"<hash>"` gets 304 with no body. A client keeps what it holds and asks each time whether it is still current.
- **Not in the release** — a path the current release does not hold is 404 problem details, even when the library holds a file at it.

The hash is a strong ETag of the bytes, so a client that compares the manifest's `assets` hashes with what it holds fetches only the files that changed.

### Why a public path never carries a query string

A cache is often told that a file changed by adding a version to its address (`/recordings/words/cat.wav?v=4`). Pibbo does not do this, for two reasons:

- **Privacy** — the frontend's network check refuses any request with a query string, and the backend logs no query string (`L2-028` #2). A child's device sends only plain paths.
- **No need** — the path stays the same, and the ETag says which bytes it holds. With `Cache-Control: no-cache` and the hash as ETag, a client revalidates and gets 304 or the new bytes. A new release changes the hash at a path, and the manifest lists it.

The administration list takes `folder`, `after` and `limit` as a query string. It is called by staff, never by a child's device.

### Read the draft's file (`L2-043` #2)

`GET /api/v1/admin/assets/{folder}/{**path}` sends `GetDraftAssetQuery(Path)`. The handler reads the draft, finds the library's entry at the path and opens its blob. The answer is 200 with the bytes and the entry's `ContentType`, or 404 when the library holds nothing there. Staff hear a new recording here before it is published, and the previews of [Draft content](../draft-content/README.md) name these paths. The answer is made by the same `RespondFile` as the public routes, so it carries `ETag: "<hash>"` of the entry and `Cache-Control: no-cache`, and a matching `If-None-Match` gets 304 with no body.

### Remove a file (`L2-043` #4)

`DELETE /api/v1/admin/assets/{folder}/{**path}` sends `RemoveAssetCommand`. The handler reads the draft; a path the library does not hold is 404. It finds the documents whose own body names the path with `UsedBy.Of`, as the list does; it does not run `ContentChecker`.

- **Named** — the answer is 409 problem details titled "Documents still use it. Change them first.", with the extension `usedBy`: the distinct ids of those documents, in id order. The library keeps the file.
- **Not named** — `TryWriteAsync` writes a `DraftChange` that removes the path, with the same retry as an upload, and the answer is 204.

Removing a path removes the library's entry only. The blob stays, because a release may name its hash.

`usedBy` counts the documents whose own body names the path. `things` names `/pictures/count/teddy.jpg`:

```json
"teddy": { "name": "teddy", "plural": "teddies", "picture": "/pictures/count/teddy.jpg" }
```

`count-the-toys` embeds `teddy` from `things` and names no path itself, so removing the picture answers 409 with `usedBy: ["things"]`. The way out is to change `things` first, which [Draft content](../draft-content/README.md) checks in turn.

### List the library by folder (`L2-043` #5)

`GET /api/v1/admin/assets` sends `ListAssetsQuery(Folder, After, Limit)`. It reads the draft and returns one page of the library in ordinal order of path. Each item is `{ path, type, size, hash, uploadedBy, uploadedAt, usedBy }`.

- **`folder`** — keeps only the paths in that folder. It names a top folder (`pictures`, `recordings`) or any folder below one, such as `pictures/count`, and keeps the paths that start with `/{folder}/`. A folder that does not make a well-formed path is 400 problem details; with no `folder`, every path is listed.
- **`after`** — the page starts after this path. It is absent for the first page.
- **`limit`** — 1 to 200, 100 when absent. A value outside that range is 400 problem details.
- **`next`** — the value to send as `after` for the following page, or null on the last page.

A page keyed by path, not by position, stays correct while staff upload or remove files between two pages.

`usedBy` holds the ids of the draft documents that name the path in a `picture` or `recording` field, in id order. They are found by reading each document through its kind's field definitions, as `ContentChecker` and `ContentResolver` do, never by matching text. `UsedBy.Of(kinds, draft)` in `Pibbo.Application/Assets/LibraryQueries.cs` finds them: for each draft document it calls `DocumentAssets.Of(kind, body)`, which walks the document's own body with its kind's fields and does not follow references. A file with an empty `usedBy` can be removed; a file in the library that no document names is not part of the next release.

### What an administration site can build on it

- **Library page** — `GET /assets` by folder, a page at a time, with type, size, who and when, and the documents that use each file.
- **Upload** — `PUT` the file at the path a document will name; 413 and 415 say what was wrong with the file.
- **Listen before publishing** — `GET /api/v1/admin/assets/…` plays the new bytes; the public path still plays the published ones.
- **Remove** — `DELETE` is refused with the documents to change first.

CORS admits the configured `Cors:AdminOrigin` to `/api/v1/admin` with `GET`, `PUT`, `POST` and `DELETE` (`L2-030` #3).

Acceptance tests call the API over HTTP with a staff token against the fixture content in `backend/tests/Pibbo.Api.AcceptanceTests/Fixtures/content/`, whose `assets/pictures` and `assets/recordings` hold small files.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. Of `L2-031` it realises criterion 3 only.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-043` | `L1-032` | Asset library. Pictures and recordings are kept by the hash of their bytes and named by a path. The draft names the newest file at a path; a release keeps the hash it was published with. |
| `L2-031` | `L1-026` | Content administration security. Staff edit content through authenticated endpoints under `/api/v1/admin`. |

Acceptance criteria of `L2-043` (Asset library):

1. Given an allowed file (L2-031 #3), when `PUT /api/v1/admin/assets/{folder}/{path}` is called, then it is kept under its path with its hash, type, size, who uploaded it and when; 201 is returned for a new path and 200 for a replaced one.
2. Given a file that has been uploaded and not published, when its public path is called, then what the published release holds at that path is served, or 404 when it holds nothing; `GET /api/v1/admin/assets/{folder}/{path}` serves the uploaded file to staff.
3. Given a published picture or recording, when its public path is called, then its bytes are served with its content type and its hash as ETag, and a matching If-None-Match gets 304; the path carries no query string.
4. Given a file the draft names, when `DELETE /api/v1/admin/assets/{folder}/{path}` is called, then 409 names the documents that use it and it is kept.
5. Given the library, when `GET /api/v1/admin/assets` is called, then each file is listed with path, type, size, hash, who, when and the documents that use it, by folder, a page at a time.
6. Given a path whose file is replaced after a release, when an earlier release is restored and published, then the bytes that release held are served again.

Acceptance criterion of `L2-031` (Content administration security) that this design realises:

3. Given an uploaded file, when received, then its type is checked by content sniffing (audio/mpeg, audio/ogg, audio/wav, image/webp, image/jpeg, sanitised image/svg+xml), its size is capped (audio 1 MB, image 2 MB), and anything else is rejected with 415 or 413.

## Diagrams

The administration site in the sequence diagrams stands for any caller with a staff token: the site once it is built, and the acceptance tests until then.

### System context

Staff upload, list and remove files through an administration site that calls Pibbo, and an identity provider vouches for their token. The child is served only the files of the published release.

![C4 system context for the asset library](diagrams/c4-context.png)

### Containers

`Pibbo.Api` keeps the library and each release's file hashes in the content store, and the bytes in the blob store under their hash. The `pibbo` application asks for files by plain path; the administration site calls `/api/v1/admin/assets` from its configured origin.

![C4 container view for the asset library](diagrams/c4-container.png)

### Components

The upload and removal read the draft through `IDraftStore` and write with `TryWriteAsync`; the upload checks the file with `MediaType`, `AssetPath` and `SvgSanitiser` and saves its blob first. The removal asks `UsedBy.Of`, which reads each document through `DocumentAssets`, which documents name the file. The public `GetAssetQuery` reads the current release through `IPublishedContent`, never the library.

![C4 component view for the asset library](diagrams/c4-component.png)

### Class structure

The five requests depend on the three ports: `IDraftStore` for the library, `IBlobStore` for the bytes and, through `IPublishedContent`, `IReleaseStore` for what a release holds. A `Draft` holds `AssetEntry`s; a release holds `ReleaseAsset`s with the same path and hash fields, and nothing links one to the other.

![Class diagram for the asset library](diagrams/class.png)

### Upload a picture or a recording

The validator refuses a malformed path with 400, a file over 2 MB or over its type's cap with 413, and a type that is not allowed or does not fit the path with 415. An allowed file is sanitised when it is an SVG, hashed, saved as a blob, and entered in the library in one draft write; the answer is 201 for a new path and 200 for a replaced one.

![Sequence for upload a picture or a recording](diagrams/sequence-upload-asset.png)

### Serve a published file while a newer upload stays private

Release 3 holds a recording at hash A, and staff have since uploaded new bytes, hash B, to the same path. The public path serves hash A with `ETag: "A"` and 304 on a match; the administration path serves hash B to staff only.

![Sequence for serve a published file by the hash its release holds](diagrams/sequence-serve-published-asset.png)

### Remove a file, refused while the draft names it

The handler checks the draft as it would be without the path. The `things` document names `/pictures/count/teddy.jpg`, so the check reports `asset-missing` there and the answer is 409 with `usedBy: ["things"]`; a path no document names is removed with 204, and its blob stays.

![Sequence for remove a file from the library](diagrams/sequence-remove-asset.png)
