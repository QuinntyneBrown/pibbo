# Content administration security

## Overview

Content is data ([ADR 0036](../../../adr/0036-data-driven-content.md)): documents of reviewed kinds, kept in one draft and published as numbered releases. Staff change the draft and publish it through the administration API under `/api/v1/admin`. This feature is what guards that API: who may call it, from which origin a browser may call it, which files it accepts and which text it accepts.

Every administration endpoint sits behind one policy. A call needs a bearer token that `Pibbo.Api` trusts and that carries the `content-editor` role. Without a token the answer is 401; with a token but without the role it is 403. Nothing a child uses carries a token: the `pibbo` application only reads, with GET and HEAD, and the public endpoints answer any other method 405 (`L2-028` #1).

A browser on another origin may call the API only where CORS allows it. The configured frontend origin may read the public content. The configured administration origin, where staff's editor runs, may call `/api/v1/admin`. Any other origin is allowed nothing, and with no origin configured none is allowed.

Two checks protect what a child is shown and hears. An uploaded file is identified by its bytes, never by its declared type, and is capped in size. Text is checked against one character allow-list and a maximum of 80 characters, whichever document it is in: an activity's words and lines, the lexicon, the numbers or the interface text.

- **content editor** — member of staff whose token carries the `content-editor` role
- **administration origin** — the one origin, set as `Cors:AdminOrigin`, from which a browser may call `/api/v1/admin`
- **frontend origin** — the one other origin, set as `Cors:FrontendOrigin`, from which a browser may read the public content
- **preflight** — `OPTIONS` request a browser sends before a cross-origin call that is not a simple read, asking which method and headers the server allows
- **content sniffing** — identifying a file's type from its first bytes
- **allow-list** — the characters text may hold: letters, digits, spaces and `' ’ ‘ “ ” - – — ? ! . , : ; … + _ ♪ / ·`
- **template** — text with named slots, such as `Yes! {answer}.`, filled in by the frontend

## Description

The feature is a vertical slice through the backend in `backend/` ([ADR 0035](../../../adr/0035-content-backend.md), [ADR 0036](../../../adr/0036-data-driven-content.md)). `Pibbo.Api` holds the authentication, the policy, CORS and the routes. `Pibbo.Application` holds one MediatR request per use case. `Pibbo.Domain` holds the file types, the text rule and the content check. `Pibbo.Infrastructure` keeps the draft, the releases and the files.

### The administration endpoints

Each route below is under `/api/v1/admin`, is described in the OpenAPI document `admin` (`backend/openapi/admin.json`) and sits behind the `ContentEditor` policy. Each answers 401 without a trusted token and 403 without the role, before its body is read. The "Needs" column names what a content editor's call carries beyond the token.

| Request | Needs | Answers |
|---------|-------|---------|
| `GET /kinds` | — | 200 `{ definitions, kinds }` |
| `GET /kinds/{kind}` | — | 200 the kind with the shared definitions it uses; 404 |
| `GET /documents` | — | 200 `{ documents: [{ id, kind, eTag, savedBy, savedAt, changed }], removed }` |
| `GET /documents/{id}` | — | 200 `{ id, kind, body, eTag, savedBy, savedAt }` and `ETag`; 404 |
| `PUT /documents/{id}` | body `{ kind, body }`; `If-Match` | 201 new or 200 changed `{ id, kind, eTag, savedBy, savedAt }` and `ETag`; 400; 409; 412; 428 |
| `DELETE /documents/{id}` | `If-Match` | 204; 404; 409; 412; 428 |
| `POST /changes` | body `{ save: [{ id, kind, body, ifMatch? }], remove: [{ id, ifMatch? }], replaceAll? }` | 200 `{ saved: [{ id, kind, eTag }], removed }`; 400; 409; 412; 428 |
| `POST /checks` | the same body as `POST /changes` | 200 `{ passes, problems: [{ document, path, code, message }] }`; saves nothing |
| `GET /preview/manifest`, `/preview/activities/{id}`, `/preview/lessons/{id}`, `/preview/documents/{id}` | — | the public shapes, from the draft, with `contentVersion` `"draft"` |
| `GET /export` | — | 200 `{ documents: [{ id, kind, body }], assets: [{ path, hash, size, type }] }` |
| `GET /assets` | query `folder`, `after`, `limit` (1 to 200, default 100) | 200 `{ assets: [{ path, type, size, hash, uploadedBy, uploadedAt, usedBy }], next }` |
| `GET /assets/{folder}/{**path}` | — | the draft library's bytes; 404 |
| `PUT /assets/{folder}/{**path}` | body = the file | 201 new or 200 replaced `{ path, hash, type, size }`; 400; 413; 415 |
| `DELETE /assets/{folder}/{**path}` | — | 204; 404; 409 naming `usedBy` |
| `GET /releases` | query `before`, `limit` (1 to 100, default 20) | 200 `{ releases: [{ number, eTag, publishedBy, publishedAt, note, documents, assets }], next }`, newest first |
| `GET /releases/{number}` | — | 200 `{ number, eTag, publishedBy, publishedAt, note, documents, assets }`; 404 |
| `POST /releases` | body `{ note? }` | 201 and `Location`; 400; 409 when the draft equals the published release |
| `POST /releases/{number}/restore` | — | 200 `{ documents, assets }`; 404 |

`savedBy`, `uploadedBy` and `publishedBy` are the token's `sub`. Content problems are answered as validation problem details: `errors` keyed `"{document}:{path}"`, and an extension `problems: [{ document, path, code, message }]`. A message never repeats a value that was sent.

### Authentication and the policy (`L2-031` #1, #2)

- **`AdministrationServices`** — registers JWT bearer authentication and the `ContentEditor` policy: an authenticated user with the role `content-editor`. Tokens are trusted through `Authentication:Schemes:Bearer`: signing keys (`dotnet user-jwts` locally), or an OIDC provider set as `Authority`, with no code change. With nothing configured no token is trusted, so every admin call is 401. `IsAdministration(path)` tells whether a path is under `PathPrefix` (`/api/v1/admin`).
- **`AdministrationEndpoints`** — the minimal-API route group `/api/v1/admin`. `RequireAuthorization(ContentEditorPolicy)` is set once, on the group, so every route above, and any route added to the group later, sits behind the same policy. The group is the OpenAPI document `admin`, so the frontend's generated types never name an admin endpoint.
- **Order** — authentication and the policy run before any body is read and before any MediatR request is sent. A refused call reaches no validator, handler or store.

### CORS (`L2-030` #3)

CORS is two named policies, chosen per request path by `HardeningServices.UsePibboCors`. In code they are `Frontend` (`HardeningServices.FrontendPolicy`) and `Administration` (`HardeningServices.AdministrationPolicy`). Neither allows credentials.

- **Frontend policy** — for every path outside `/api/v1/admin`. `Cors:FrontendOrigin` may send GET and HEAD and read the answer, as in journey 27.
- **Administration policy** — for paths under `/api/v1/admin`. `Cors:AdminOrigin` may send GET, PUT, POST and DELETE with the headers `Authorization`, `Content-Type` and `If-Match`. The answer exposes `ETag` (for the next `If-Match`) and `Location` (of a new release) to the site's script.
- **Neither** — an origin that a path's policy does not name gets no `Access-Control-Allow-*` header, and the browser refuses the call. The frontend origin is not allowed on `/api/v1/admin`, and the administration origin is not allowed on public paths. An empty setting allows no origin.
- **Preflight** — `ReadOnlyMiddleware` lets `OPTIONS` through, and the CORS middleware answers a preflight before authentication, so a preflight needs no token. CORS only governs what a browser lets a page read: a call from outside a browser still needs the token and the role.

No cookie takes part. The token travels in the `Authorization` header, and `Pibbo.Api` sets no cookie (`L2-028` #3).

### Files (`L2-031` #3)

- **`MediaType`** — the six types a file may be, each with its content type, extension, folder and cap: `Mpeg` (`audio/mpeg`), `Ogg` (`audio/ogg`) and `Wav` (`audio/wav`) under `/recordings`, at most 1 MB; `Webp` (`image/webp`), `Jpeg` (`image/jpeg`, extension `jpg`) and `Svg` (`image/svg+xml`) under `/pictures`, at most 2 MB. `Sniff(bytes)` reads the first bytes only: `RIFF....WAVE` is WAV and `FF D8 FF` is JPEG. `ForExtension(extension)` finds the type a path's extension names. `MaxUploadBytes` is 2 MB; the API reads nothing past it.
- **`UploadAssetCommand(Path, Content, By)`** and **`UploadAssetCommandValidator`** — the validator sniffs the bytes and checks that the type fits the path's folder and extension. The declared `Content-Type` is never asked. A type that is not one of the six, or does not fit the path, is 415; a file over its type's cap is 413 (`UploadErrorCodes`); a malformed path is 400 (`asset-path`).
- **`SvgSanitiser`** — an SVG is stored sanitised: only SVG drawing elements are kept, and scripts, styles, `foreignObject`, animation, event handlers and references outside the drawing are dropped. A DTD is refused.
- **Storage** — the handler keeps the bytes under their hash through `IBlobStore` and records the path in the draft's library through `IDraftStore`. An upload is not public until a release names it (`L2-043`).

### Text (`L2-031` #4)

- **`ContentText`** — the text rule: `HasAllowedLength` (1 to `MaxLength`, 80 characters), `HasOnlyAllowedCharacters` (the allow-list, `AllowedMarks` for the marks) and `HasNoOuterSpace` (text never begins or ends with a space). The allow-list holds nothing that markup, a template engine or a script needs.
- **`TextField`, `TemplateField`** — the two field types of the kind language (`backend/content/README.md`) that hold text. A kind may lower `max`, never raise it: `KindCatalog.Read` refuses a `max` above 80. A `template` may also hold `{name}` slots; each name is `^[a-z][A-Za-z0-9]{0,31}$` and is one of the field's `slots`.
- **`ContentChecker`** — walks each body with its kind's fields and applies `ContentText` to every `text` and `template` value, whichever document it is in. The interface text, an activity's composed lines, the lexicon's words and the numbers' words are all checked by the same rule. A failure is a `ContentProblem` with the code `text-length`, `text-characters`, `text-pattern` or `template-slot`, and the draft is unchanged.
- **Where text enters** — `SaveDocumentCommand`, `ApplyChangesCommand` and `CheckChangesQuery` check the draft a change would leave, and the seeding of an empty store checks the reviewed pack. A release's note follows the same allow-list, at most 200 characters, and may be empty.
- **Rendering** — the frontend renders text as text. No component in `frontend/` bypasses Angular's sanitisation, so a value is never markup.

A line of the `count-and-write` kind is a template, and its saved text is ordinary text with one slot:

```json
"text": { "type": "template", "slots": ["answer"], "max": 40 }
```

```json
"text": "Yes! {answer}."
```

### Packages (`L2-031` #5)

CI fails on high or critical vulnerable packages, through NuGet audit in the build, `backend/tools/audit-packages.sh` (over `dotnet list package --vulnerable`) and `npm audit`.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-031` | `L1-026` | Content administration security. Staff edit content through authenticated endpoints under `/api/v1/admin`. |
| `L2-030` | `L1-026` | Transport and header hardening (criterion 3 only; the other criteria are in [transport and headers](../transport-and-headers/README.md)). |

Acceptance criteria of `L2-031` (Content administration security):

1. Given no token, when an admin endpoint is called, then 401 is returned.
2. Given a valid OIDC token without the `content-editor` role, when called, then 403 is returned.
3. Given an uploaded file, when received, then its type is checked by content sniffing (audio/mpeg, audio/ogg, audio/wav, image/webp, image/jpeg, sanitised image/svg+xml), its size is capped (audio 1 MB, image 2 MB), and anything else is rejected with 415 or 413.
4. Given text content (words, sentences, lines, interface text), when saved, then it is validated against a character allow-list and a maximum of 80 characters, and Angular renders it without bypassing sanitisation.
5. Given the CI pipeline, when it runs, then `dotnet list package --vulnerable` and `npm audit` fail the build on high or critical findings.

Acceptance criterion 3 of `L2-030` (Transport and header hardening):

3. Given a cross-origin request, when made, then CORS allows only the configured frontend origin to read, and only the configured administration origin to call `/api/v1/admin`; with none configured, none is allowed.

## Diagrams

### System context

The child and the grown-up use Pibbo with no token. Staff use the administration site, which calls `/api/v1/admin` with a bearer token from the token issuer: signing keys for now, or an OIDC provider.

![C4 system context for content administration security](diagrams/c4-context.png)

### Containers

The `pibbo` application only reads, with GET and HEAD. The administration site, on the administration origin, is the one browser caller allowed to write, and `Pibbo.Api` keeps what it accepts in the content store and the blob store. CI audits the packages of every build.

![C4 container view for content administration security](diagrams/c4-container.png)

### Components

A request passes CORS, then authentication and the `ContentEditor` policy, before `AdministrationEndpoints` sends any request. Uploads are sniffed and capped by `UploadAssetCommandValidator`; every draft change is checked by `ContentChecker`, which applies the text rule.

![C4 component view for content administration security](diagrams/c4-component.png)

### Class structure

The policy is set once on the route group. `MediaType` and `ContentText` hold the two rules this feature adds to; `KindCatalog` keeps every text field at 80 characters or fewer.

![Class diagram for content administration security](diagrams/class.png)

### An admin call without a token or without the role

Every route of the group is refused the same way: 401 when no trusted token is sent, 403 when the token lacks the `content-editor` role. Neither reads the body or reaches a handler or a store.

![Sequence for an admin call without a token or without the role](diagrams/sequence-unauthorised-call.png)

### A cross-origin call to `/api/v1/admin`

The browser sends a preflight first. From the administration origin it is answered with the allowed methods and headers, and the actual call's answer exposes `ETag` and `Location`; from any other origin it gets no CORS header, and the browser never sends the call.

![Sequence for a cross-origin call from the administration origin and from any other origin](diagrams/sequence-cross-origin-call.png)

### Upload a picture or a recording

The bytes are sniffed and the size is capped after the policy has passed. A type that is not allowed or does not fit the path is 415, an oversized file 413, and an SVG is sanitised before it is kept.

![Sequence for uploading a picture or a recording as a content editor](diagrams/sequence-upload-asset.png)

### Text checked when a document is saved

The handler checks the draft the save would leave. Every `text` and `template` value is checked by `ContentText`, and any problem is 400 with the document and path, leaving the draft unchanged.

![Sequence for the text check when a document is saved](diagrams/sequence-save-text.png)

## As first built (journey 27)

Journey 28 replaces the endpoints below with the administration API of [ADR 0036](../../../adr/0036-data-driven-content.md), adds WAV and JPEG to the sniffed types, widens the text allow-list and adds a CORS policy for the administration origin.

- **No OIDC provider for the MVP** (owner's decision). Endpoints need a JWT bearer token with the `content-editor` role, signed with keys configured under `Authentication:Schemes:Bearer` (`dotnet user-jwts` locally). Setting an `Authority` there trusts an OIDC provider instead, with no code change. With nothing configured every admin call is 401.
- `PUT /api/v1/admin/assets/{folder}/{**path}` takes the file as the body. `UploadAssetCommand` and its validator sniff the bytes (the declared type is never trusted), check the name and folder match, and cap recordings at 1 MB and pictures at 2 MB; the API reads nothing past 2 MB. 413 and 415 come from the validator's error codes. `SvgSanitiser` keeps only SVG elements and drops scripts, styles, `foreignObject`, animation, event handlers and any reference outside the drawing; a DTD is refused.
- `POST /api/v1/admin/content/versions` publishes a version after `ContentSetValidator`, the same check the content file passes: text 1 to 80 characters from an allow-list, ids, and files that exist. A published version is never rewritten (409).
- The admin contract is its own document, `backend/openapi/admin.json`, so the frontend's generated types never name an admin endpoint. No component in the frontend bypasses Angular's sanitisation (#4).
- CI fails on high or critical vulnerable packages, through NuGet audit in the build, `backend/tools/audit-packages.sh` (over `dotnet list package --vulnerable`) and `npm audit` (#5).
- Acceptance tests: `ContentAdministrationTests.cs`.
