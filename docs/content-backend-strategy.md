# Content backend: evaluation and strategy

The repository owner asked for "a comprehensive backend strategy for managing the content for
the frontend", built on what PR 256 (journey 27) did, "using Clean Architecture to support
updating the questions, spelling, all the content, entirely data driven", and then that it
"allow the ENTIRE frontend to be data driven", with an administration site to come. This
document evaluates what was built, records the strategy ([ADR 0036](adr/0036-data-driven-content.md))
and gives the roadmap. The requirements are `L1-024`, `L1-032` and `L2-027`, `L2-040` to `L2-046`
in [`docs/specs`](specs/).

## 1. What journey 27 built, and what it is worth keeping

PR 256 added a .NET 10 service in `backend/`: four projects with dependencies pointing inward,
MediatR queries and commands with a FluentValidation pipeline, EF Core on SQLite with
migrations, Serilog, OpenTelemetry, a hardened HTTP pipeline, 183 acceptance tests over HTTP and
a container with a readiness-gated rollout. Its acceptance tests pass on the branch (183 of 183).

**Kept as built**, because they are sound and pinned by tests:

| Area | What |
|------|------|
| Privacy (`L2-028`) | Writes outside `/api/v1/admin` are 405; no cookie is set; no path, query, header, address or caller's trace id reaches a log, metric or table. |
| Hardening (`L2-030`) | HTTPS redirect, HSTS, CSP, `nosniff`, `no-referrer`, a per-client rate limit counted in memory, CORS for one origin. |
| Staff access (`L2-031`) | Bearer tokens with the `content-editor` role; 401 and 403; uploads sniffed by their bytes and capped; SVG sanitised; XXE closed. |
| Observability (`L2-038`) | Live and ready probes, one line of JSON per request, Prometheus metrics by route template, 500 with a trace id and no stack. |
| Delivery (`L2-039`) | Chiseled non-root image pinned by digest, read-only container, readiness-gated Swarm rollout with automatic rollback, NuGet audit in CI. |
| Contract (`L2-027` #5) | Committed OpenAPI files with drift tests; TypeScript generated from them; the frontend build fails on drift. |
| Shape | Domain with no packages; one MediatR request per use case; validation before any handler; results, not exceptions, for not-found and unavailable. |

## 2. Evaluation against "all content, entirely data driven"

Each finding below was read in the code of PR 256 (frozen at `dbc899e`) and the frontend it
serves. Severity: **critical** blocks the goal or can take reads down; **major** must change for
an administration site; **minor** is a defect to fix on the way.

### The model cannot hold content (critical)

`Activity` is `(Id, Group, Name, Glyph, Recording, Pictures, Recordings)` and `Lesson` is
`(Id, Name, Recording, Activities)`. That is a Home card and two lists of paths, which are empty
in `content.json`. None of the frontend's content fits: no word, sound, syllable, number, line,
instruction, sentence, rhyme set, story, theme or check-game question. Four of Home's fifteen
activities are missing from `content.json`, and the generated client is imported by nothing.

A new field would mean a domain record, a row, a migration, a request contract, a response
contract, a validator rule, the file reader, two OpenAPI files and the generated TypeScript:
nine changes for one field, times the ~40 shapes the frontend reads today.

### The rules refuse content Pibbo already ships (major)

- **Text.** The allow-list (`' ’ - ? ! . , + _ ♪`) refuses 28 strings a child sees today:
  `Up next:`, `Listen:`, `Hop, hop, hop — all the way to`, `Listen to the ends of the words:
  c-at…`, `they all end in “at”`, and every sound as written (`/m/`, `/ā/`).
- **Files.** Uploads accept MP3, Ogg, WebP and SVG. All 198 recordings Pibbo ships are WAV and
  all 15 pictures JPEG.
- **Lessons.** The frontend's check requires 3 to 6 activities; the backend's requires one.

### A release is not fixed (major)

A published version is immutable, but the files it names are not: an upload to a path replaces
the file in place (`File.Move(…, overwrite: true)`) and is public at once. What a published
version sounds like can change with no version, no check and no way back, and a file meant for
review is served to children the moment it lands.

### Two writers, and publishing inside every read (critical)

Every public read first calls `ContentPublisher.SyncAsync`: it takes a process-wide semaphore,
migrates the database on first use, checks the file's time and length and, if they changed,
loads, validates and inserts `content.json`. Staff publishing through the API is a second
writer; the newest row wins. So:

- A deploy that changes `content.json` silently replaces what staff published.
- Four inputs throw outside the `DbException` that is caught, and turn every content read into
  500 while a good version sits in the database: an activity with no recording (the asset rule
  runs `ExistsAsync` after the path check failed), a `null` in a list, a trailing separator on
  `Content:AssetsRoot`, and a write failure while publishing.
- A file that fails the check is not looked at again until it changes; the time-and-length
  stamp can miss a same-length edit.
- Migrations run under the cancellation token of whichever request came first, usually the
  readiness probe's.

### Publishing is all or nothing (major)

The only write is "replace everything with this version". There is no draft, no single-document
edit, no check of what a change breaks elsewhere, no preview, no concurrency control between two
editors, no history to show and no way back. An administration site cannot be built on it.

### Smaller defects (minor)

- `ValidationBehavior` shares one `ValidationContext` across validators.
- `MediaType.Sniff` takes a UTF-16 byte-order mark (`FF FE`) for MP3.
- The SVG sanitiser is a deny-list and misses `url(` written with a CSS escape.
- The ETag hashes the default JSON of a CLR record; one tag covers the whole version, so a change
  to one activity invalidates every cached response.
- The manifest cannot draw Home: no groups, glyphs or recordings.
- "Newest" is the highest row id; a version has no publish time.
- The domain and application have no unit tests; every rule is reached only through HTTP.

## 3. The strategy

Decided in [ADR 0036](adr/0036-data-driven-content.md). In one paragraph: **content is
documents of reviewed kinds**. A kind is a small JSON definition, kept with the backend and
reviewed like code, of the fields a document holds, their limits and references, and the
content rules that apply. One domain check, built from the kinds, is the only way content enters
the draft. Staff edit one draft that passes every check at all times, and publish it as a
release that is fixed forever: every document and the hash of every file. The newest release is
served; going back publishes an earlier one again. Files are kept by their hash. The reviewed
pack in `backend/content/pack/` seeds an empty store and nothing else writes.

### Why a kind language, not a class per shape

| Option | A new field | A new activity | An editor's form | Risk |
|--------|-------------|----------------|------------------|------|
| A C# record, row and contract per shape (journey 27) | 9 changes and a migration | ~10 files | Hand-built per shape | Low; slow |
| Free JSON with no schema | None | None | None possible | Anything reaches a child |
| JSON Schema | One schema edit | One schema | Generated | References, rules and limits on text are outside the standard; a second validator would hold them |
| **Kinds: a small typed language with references and named rules** | One kind edit | One kind file | Generated from the kind | One small language to keep small |

The kind language has fourteen field types and nine rules (`backend/content/README.md`). It
knows what Pibbo needs and nothing else: text on an allow-list, a template with named slots, a
recording and a picture that must exist, a reference to an entry of another document that can
be served embedded. That is enough to hold every content object the frontend reads today, which
the migration in `backend/content/pack/` proves field for field.

### The documents

| Document | Kind | Holds | Used by |
|----------|------|-------|---------|
| `catalogue` | `catalogue` | Groups and activities in Home's order; the check game's and More's pictures | Home |
| `interface` | `interface` | Titles, labels, what assistive technology announces | Every screen |
| `lexicon` | `lexicon` | 18 sounds and 12 words with pictures, recordings, syllables and silent e | Every reading activity, the check game |
| `numbers` | `numbers` | 32 numbers: word, recording, dance beat | Every counting activity, Spot the word, the check game |
| `things` | `things` | Teddy, duck, ball | Count the toys, Count and write, Add together, the check game |
| `lessons` | `lessons` | Two lessons and their lines | Guided lesson |
| `check-game` | `check-game` | Its lines, hints and limits | The check game |
| one per activity | its own kind | Its pools, limits and lines, and the lines its screen puts together | That activity |

What used to be code becomes data: `numberRecording(n)` becomes the `numbers` document; Skip-
count's `hopByLine(step)` becomes a map by step; Spell by sound's filter over Sound it out's
words becomes a list; `Yes! ${answer} toys.` becomes a template with an `answer` slot and the
recordings that say it, in order. The rules of a round stay in `@pibbo/domain`: content gives
pools and limits, never finished rounds, and every random choice is still made on the device.

### Architecture

```
Pibbo.Api             HTTP: endpoints, contracts, problem details, privacy and hardening middleware
   │  sends one MediatR request per use case
Pibbo.Application     use cases; ports: IKindSource, IDraftStore, IReleaseStore, IBlobStore, TimeProvider
   │
Pibbo.Domain          the check: kinds, field types, references, rules, the resolver; ids, text, files
   ▲
Pibbo.Infrastructure  EF Core (SQLite): draft, releases, asset library; file blob store; kind files; the pack
```

- **Domain** is pure and has unit tests: `KindCatalog` reads kinds; `ContentChecker` checks a set
  of documents (fields, files, references, rules) and returns problems by document, path and
  code; `ContentResolver` fills in embedded references for serving; one class per rule.
- **Application** has one request per use case. Every change to the draft has one shape: read
  the draft, build the set it would leave, check it, write it if the draft has not moved since,
  retry if it has. Expected outcomes are results; only a malformed request is an exception.
- **Infrastructure** keeps six tables (`draft_state`, `draft_documents`, `assets`, `releases`,
  `release_documents`, `release_assets`) and files under their hash. A body is stored as JSON
  and only ever read through its kind.
- **Api** keeps journey 27's pipeline unchanged and adds the endpoints below.

### The API an administration site builds on

| Need of the site | Endpoint |
|------------------|----------|
| Draw a form for any document | `GET /api/v1/admin/kinds`, `GET /api/v1/admin/kinds/{kind}` |
| List what there is and what changed | `GET /api/v1/admin/documents` (`changed`, `removed`) |
| Edit one document safely beside another editor | `GET`, `PUT`, `DELETE /api/v1/admin/documents/{id}` with `ETag`/`If-Match` (412, 428) |
| Show problems beside the field | 400 with `problems: [{ document, path, code, message }]` |
| Change several documents together, or ask first | `POST /api/v1/admin/changes`, `POST /api/v1/admin/checks` |
| Preview as a child will get it | `GET /api/v1/admin/preview/…` |
| Manage pictures and recordings, and see what uses each | `GET`, `PUT`, `DELETE /api/v1/admin/assets/…` |
| Publish, show history, go back | `POST /api/v1/admin/releases`, `GET /api/v1/admin/releases`, `POST /api/v1/admin/releases/{n}/restore` |
| Back up or move content | `GET /api/v1/admin/export`; `POST /api/v1/admin/changes` with `replaceAll` |

CORS admits one configured administration origin to `/api/v1/admin` only.

### The frontend's side

`@pibbo/api` gains two generated files and a contract (`L2-046`):

- `content-api.ts`, generated from `backend/openapi/v1.json` (as before);
- `content-kinds.ts`, generated from `backend/content/kinds` by
  `tools/content-api/generate-kinds.mjs`: one type per kind in its served shape;
- `content-source.ts`: `ContentSource` and `CONTENT_SOURCE`, whose reads answer with content or
  a refusal code (`not-found`, `unavailable`, `damaged`) and never throw.

The frontend build fails if either generated file drifts. Until screens read from the
`ContentSource`, `node tools/verify/verify.mjs` fails if the pack and the bundled content differ
(`L2-045`).

## 4. Roadmap

| Step | What | Who decides | State |
|------|------|-------------|-------|
| 1 | Requirements, ADR 0036, the kind language | Owner (asked) | Done |
| 2 | Kinds and documents for all content; parity with the bundle | — | Done (journey 28) |
| 3 | Domain kernel: kinds, check, references, rules, resolver, with unit tests | — | Done (journey 28) |
| 4 | Draft, releases, asset library, seeding; the public and administration APIs; OpenAPI | — | Done (journey 28) |
| 5 | `@pibbo/api`: generated kinds, regenerated client, `ContentSource` | — | Done (journey 28) |
| 6 | Choose how screens read content: **at run time** from the API on Pibbo's own origin (needs a same-origin route on the host, a content-aware service worker and a bundled fallback for Home), or **at build time** from an exported pack (Pibbo stays a static site; a content change is a deploy) | Owner | Open |
| 7 | Move screens to `ContentSource`, one journey each, starting with Home and one activity; delete the bundled constant when its screen moves | — | After 6 |
| 8 | Mocks for the administration site, then the site | Owner | Open |
| 9 | Sign-in for staff (an OIDC `Authority` is configuration) and a second role that alone may publish | Owner | Open |
| 10 | More than one node: move the draft and releases to a server database and files to object storage behind `IBlobStore` | When needed | Open |
| 11 | Languages and accents: a second set of documents per language | Owner | Open |

### Run time or build time (step 6)

| | Run time (API on Pibbo's origin) | Build time (exported pack) |
|---|----------------------------------|---------------------------|
| A content change reaches a child | At once after publishing | At the next deploy |
| Hosting | Static host plus the API on one origin (a proxy route) | Static host only |
| Offline after first use | The service worker caches documents and files by release | Unchanged |
| Initial bundle (`L2-032` #1, ~1.8 kB of room) | A small fetch adapter; Home needs a bundled or precached catalogue | Unchanged |
| Network guard and privacy check | Unchanged: GET to Pibbo's own origin only | Unchanged |
| Risk | A bad release reaches children at once (mitigated: every release passes every check, and going back is one call) | A bad release waits for a deploy |

Both keep every rule of `AGENTS.md`. The backend serves both: the API for the first, `export`
for the second.

## 5. How it is checked

- **Domain unit tests** for every field type, option, reference and rule, and the resolver.
- **Acceptance tests over HTTP** for every criterion of `L2-027`, `L2-040` to `L2-044`, with
  journey 27's privacy, hardening, observability and security tests kept as they were.
- **Parity** (`L2-045`): the pack, resolved as served, equals what the frontend bundles.
- **Drift**: the OpenAPI files against the API; the generated TypeScript against the OpenAPI
  file and the kinds.
- **CI** keeps one critical path per feature; `verify.mjs` runs everything locally.
