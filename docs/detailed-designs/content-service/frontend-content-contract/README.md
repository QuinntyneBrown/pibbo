# Frontend content contract

## Overview

Pibbo's content is data ([ADR 0036](../../../adr/0036-data-driven-content.md)): documents of reviewed kinds, published by staff as numbered releases and served by the content service (see [Serve versioned content](../serve-content/README.md)). This feature is the frontend's side of that contract. It gives `@pibbo/api` the types of every document as it is served, and one way for a screen to ask for content: the `ContentSource` contract and its token `CONTENT_SOURCE`.

The feature holds contracts, types and tokens only, because `@pibbo/api` depends on nothing (`AGENTS.md`, "Frontend"). It fetches nothing. The adapter that fetches content, checks it before use and counts a damaged payload as absent belongs to the `pibbo` application and is a later journey. Moving each screen from its bundled constant to the source is also later, one journey per screen. Until then each screen reads the content bundled in `@pibbo/domain`, and the parity check of `L2-045` keeps that content equal to the reviewed pack.

Two files in `@pibbo/api` are generated and never edited by hand. `content-api.ts` follows the published OpenAPI document of the content API. `content-kinds.ts` follows the reviewed kind definitions. Every frontend build checks both, so a change to the API or to a kind that the frontend has not taken up fails the build before any code is compiled.

The contract answers with content or with a refusal code, and never throws. A screen branches on the code: it offers one large way back to Home, and a child never sees an error message (`AGENTS.md`, "A child never types and never sees an error message").

- **kind** — reviewed definition of the fields a document holds, kept in `backend/content/kinds/`
- **served shape** — form of a document's content as the API answers with it: each embedded reference replaced by the entry it names, with `keyAs` and `pick` applied
- **drift** — difference between a generated file in the repository and what its generator writes from the current source
- **refusal code** — one of `not-found`, `unavailable` or `damaged`: the reason a read gives no content
- **content source** — implementation of `ContentSource` that a screen reads content through
- **bundled content** — content the frontend holds in `@pibbo/domain` until its screen is moved

## Description

The feature has three files in `frontend/projects/api/src/lib/`, exported from `@pibbo/api`, and two generators in `tools/content-api/`. ESLint keeps `@pibbo/api` free of imports from any other `@pibbo/*` library.

### `content-api.ts`, generated from the OpenAPI document

`tools/content-api/generate-client.mjs` reads `backend/openapi/v1.json` and writes `content-api.ts`. It writes one read-only interface per schema, `contentApiPaths` and `ContentApiResponses`.

- **Schema interfaces** — one per schema of the contract, with the schema's descriptions as doc comments. A property the schema does not require is optional.
- **`contentApiPaths`** — the path of each operation by its operation id: `getManifest`, `getActivity`, `getLesson`, `getDocument`. A parameter is URL-encoded. A caller names an operation and never types a path.
- **`ContentApiResponses`** — what each operation answers with 200.

The contract is GET-only; the generator refuses any other method. It knows only the schema shapes the contract uses and stops on any other, so a change to the contract is never silently mistyped. `content` is a free-form object in the contract, described as matching the kind's definition. Its shape therefore comes from `content-kinds.ts`, not from `content-api.ts`.

### `content-kinds.ts`, generated from the kinds

`tools/content-api/generate-kinds.mjs` reads every `backend/content/kinds/*.json` and `definitions.json`, sorted by file name, and writes `content-kinds.ts`. Each type describes a document's content in its served shape, not as staff write it.

- **`<KindInPascalCase>Content`** — one interface per kind: `CatalogueContent`, `CountTheToysContent`, `LexiconContent`, `NumbersContent`, `ThingsContent` and so on. The kind's `title` and `description` become its doc comment, and each field's `title` and `help` the member's.
- **`ContentByKind`** — the map from a kind's name to its type: `'count-the-toys': CountTheToysContent`.
- **`ContentKind`** — `keyof ContentByKind`: the name of any kind.
- **`ActivityKind`** — the union of the kinds with `activity: true`: the kinds a child can open as an activity.
- **Shared and entry types** — a non-scalar shared definition becomes `Content<Name>` (`ContentInstruction`, `ContentLine`, `ContentSpoken`, `ContentSay`). An entry a reference embeds becomes `<Kind><Path>Entry` (`ThingsThingsEntry`, `LexiconWordsEntry`).

Each field type maps to one TypeScript type:

| Field type | TypeScript type |
|------------|-----------------|
| `text`, `template`, `key`, `id`, `recording`, `picture`, `document` | `string` |
| `integer` | `number` |
| `boolean` | `boolean` |
| `choice` | the union of its values: `'tap' \| 'ask'` |
| `list` | `readonly T[]` |
| `map` | `Readonly<Record<string, T>>` |
| `object` | an object type; a field with `required: false` is optional |
| `ref` without `embed` | `string`: the key is served as it is |
| `ref` with `embed` | the entry type; `pick` gives `Pick<Entry, …>`; `require` adds `Required<Pick<Entry, …>>`; `keyAs` adds the key as a `string` member |

The kind `count-the-toys` defines its toys as embedded references to the `things` document:

```json
"of": { "type": "ref", "to": "things#things", "embed": true, "keyAs": "kind", "pick": ["name", "picture"] }
```

The generated member is the shape the API serves and the shape the round rules read today:

```ts
readonly toys: readonly ({ readonly kind: string } & Pick<ThingsThingsEntry, 'name' | 'picture'>)[];
```

The generator stops on an unknown field type, a `use` that names no definition, or a reference whose `to` names no singleton document or ends at neither a map nor a list. A new field type is therefore never silently mistyped.

### The drift check (`L2-027` #5, `L2-040` #8, `L2-046` #1)

Each generator takes `--check`. With it, the generator builds the text it would write, formats it with the repository's Prettier configuration and compares it with the file. A difference exits 1 with a message that names the file, its source and the command that regenerates it. Without `--check`, the generator writes the file when it differs.

`npm run build` in `frontend/` runs, in this order and stopping at the first failure: `tools/content/check-content.mjs`, `generate-client.mjs --check`, `generate-kinds.mjs --check`, `ng build pibbo`, and `tools/service-worker/write-service-worker.mjs`. A drifted file therefore fails the build before Angular compiles anything. CI runs the build, so the check runs on every change.

### The bundled content compiles against the served shape (`L2-046` #3)

No module of `@pibbo/domain` declares a constant with a generated kind type: each keeps the hand-written types of `@pibbo/api` its rules read, such as `Word` and `ActivityCatalogue`, and `ng build` does not compare them with the kinds. The check is a step of `tools/content/parity.mjs`, which `tools/verify/verify.mjs` runs after the frontend build. It writes a temporary `__parity_types.ts` in `frontend/` that holds, for each constant paired with a whole document, `domain.<CONSTANT> satisfies Omit<ContentByKind['<kind>'], 'texts' | …>`, and compiles it with `tsc --noEmit`. `texts` is left out because it holds the lines a screen puts together, which no constant bundles; `skip-count` also leaves out `hopBy` and `countedBy`, which code computes today. A constant that does not fit its kind fails the run with the type error. The temporary files are removed whether the step passes or fails. This holds the frontend's rules to the shape the API serves: when a screen moves to the source, its rules read the same shape they read today.

### `content-source.ts`, the contract and its token (`L2-046` #2)

- **`ContentSource`** — the contract through which a screen reads content. It has three reads, and none of them rejects its promise:
  - `manifest()` answers with `ContentRead<ContentIndex>`.
  - `activity(id, kind)` answers with `ContentRead<ServedDocument<K>>` for `K extends ActivityKind`. A document of another kind is `damaged`.
  - `document(id, kind)` answers with `ContentRead<ServedDocument<K>>` for `K extends ContentKind`: the catalogue, the interface text, the lexicon, the numbers, the lessons and the check game.
- **`CONTENT_SOURCE`** — `InjectionToken<ContentSource>`. A screen injects it and never names an implementation.
- **`ContentRead<T>`** — `{ content: T }` or `{ refused: ContentRefusal }`, never both.
- **`ContentRefusal`** — `'not-found' | 'unavailable' | 'damaged'`:
  - `not-found` — the published release holds no document with that id.
  - `unavailable` — the content cannot be reached now: offline with nothing kept, or the service answers 503.
  - `damaged` — what came back is not what its kind says it is. It counts as absent.
- **`ServedDocument<K>`** — a document as served: `id`, `kind`, `content` typed `ContentByKind[K]`, the optional `numbers` it says, and `pictures` and `recordings` from `ContentAssets`.
- **`ContentAssets`** — the paths of the pictures and recordings to have ready before the first round.
- **`SpokenNumber`** — a number Pibbo can say: `word`, `recording` and the dance's optional `beat`.
- **`ContentIndex`** — what a screen needs from the manifest: `contentVersion`, each document with `id`, `kind` and `eTag`, and each file with `path`, `hash`, `size` and `type`.

The reads are typed by the kind the caller expects. A screen that asks for `activity('count-the-toys', 'count-the-toys')` receives `CountTheToysContent` and needs no cast. Passing the expected kind also lets an implementation refuse a payload of another kind as `damaged` rather than hand a screen content it cannot read.

A read never throws because a screen cannot show a child an error. Every failure becomes one of three codes, and a screen branches on the code with an `if`, not a `try`. On any refusal a screen offers one large way back to Home, and Home stays usable, as it does today when an activity's code fails to load.

### What this feature leaves to later journeys

- **The adapter.** A `ContentSource` implementation in the `pibbo` application, bound to `CONTENT_SOURCE` on the lazy routes that need it, not in `app.config.ts`. It sends GET requests to Pibbo's own origin with no query string and no body, names paths through `contentApiPaths`, checks the content type and the payload against its kind before use, and answers `damaged` for one that fails. It releases what it acquires, such as an `AbortController`, when its owner is destroyed. The code holds no adapter yet: nothing in `frontend/projects/` implements `ContentSource` or provides `CONTENT_SOURCE`. Its design is written with the journey that builds it.
- **Moving the screens.** Each screen moves from its bundled constant to the source in its own journey, starting with Home and one activity. The bundled constant is deleted when its screen moves.
- **Run time or build time.** The repository owner chooses how screens read content (ADR 0036, "Open for the repository owner"). The contract serves either way; this design does not choose.

| | Run time: the API on Pibbo's own origin | Build time: an exported pack of static files |
|---|---|---|
| Where the adapter reads | `GET /api/v1/…` through a same-origin route on the host | JSON files from `GET /api/v1/admin/export`, written into the build |
| A published change reaches a child | At once | At the next deploy |
| Offline play after first use (`L2-033`) | The service worker caches each document and file by release, in a second bounded cache; Home needs a bundled or precached catalogue to render with no network | Unchanged: the files are in the build's list and its version |
| Network guard and privacy check (`L2-029`) | Unchanged: GET to Pibbo's own origin only | Unchanged |
| Initial bundle budget (`L2-032` #1; about 1.8 kB of room under the 245 kB error budget) | A small fetch adapter on lazy routes; no `HttpClient` and no root content service | Unchanged |
| Service worker | Learns the API's paths and the manifest's files, and switches release only when no round is in progress | Unchanged: content changes the build's version |

In both ways the content is checked before use, and a damaged payload counts as absent.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier. Of `L2-027` it realises criterion 5 only, and of `L2-040` criterion 8 only; [Serve versioned content](../serve-content/README.md) and [Content kinds and checks](../content-kinds-and-checks/README.md) realise the others.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-046` | `L1-024` | Frontend content contract. `@pibbo/api` holds the contract through which the frontend reads content: the types of every document, and one source of content with its token. |
| `L2-027` | `L1-024` | Content API. An ASP.NET Core (.NET 10 LTS) API serves read-only, versioned content: `GET /api/v1/content/manifest`, `GET /api/v1/activities/{id}`, `GET /api/v1/lessons/{id}`, `GET /api/v1/documents/{id}`, plus recordings and pictures. It serves the published release and nothing else. |
| `L2-040` | `L1-024` | Content kinds and checks. Every content document has a kind: a reviewed definition, kept with the backend, of the fields a document of that kind holds. One check, built from the kinds, is the only way content enters the draft or a release. |

Acceptance criteria of `L2-046` (Frontend content contract):

1. Given the published OpenAPI document and the kind definitions, when the frontend builds, then `content-api.ts` and `content-kinds.ts` are generated from them and the build fails if either drifts.
2. Given the content source contract, when a document cannot be given, then it answers with a refusal code (`not-found`, `unavailable` or `damaged`) and never throws, so a screen can branch on the code and a child never sees an error message.
3. Given the generated content types, when the content the frontend bundles today is typed with them, then it compiles: the served shape is the shape the rules already read.

Acceptance criterion 5 of `L2-027` (Content API):

5. Given the OpenAPI document, when the build runs, then the Angular client types are generated from it and the build fails if they drift.

Acceptance criterion 8 of `L2-040` (Content kinds and checks):

8. Given the kind definitions, when the frontend builds, then the content types in `@pibbo/api` are generated from them and the build fails if they drift.

## Diagrams

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. Staff publish the release a screen will read through `ContentSource`. No third-party system takes part.

![C4 system context for the frontend content contract](diagrams/c4-context.png)

### Containers

`npm run build` reads the published contract and the kinds, checks the two generated files in `@pibbo/api`, and builds `pibbo`. `Pibbo.Api` is described by the same contract and reads the same kinds. `pibbo` reads from `Pibbo.Api` only once a screen is moved and only if the owner chooses run time.

![C4 container view for the frontend content contract](diagrams/c4-container.png)

### Components

The two generators each write or check one file of `@pibbo/api`. `content-source.ts` types its reads with `ContentByKind`, and `tools/content/parity.mjs` checks the bundled content in `@pibbo/domain` against the same kind types. In the application, screens inject `CONTENT_SOURCE`; the adapter that implements it is a later journey.

![C4 component view for the frontend content contract](diagrams/c4-component.png)

### Class structure

`ContentSource` answers every read with `ContentRead`, which holds either content or a `ContentRefusal`. A `ServedDocument<K>` carries content typed by `ContentByKind[K]`. `CountTheToysContent` stands for every generated kind type and shows how an embedded, picked reference becomes `ThingsThingsEntry` narrowed with `Pick`.

![Class diagram for the frontend content contract](diagrams/class.png)

### The build generates and checks the two files

`npm run build` runs `generate-client.mjs --check`, then `generate-kinds.mjs --check`, and stops at the first that finds drift, naming the command that regenerates the file. Only then does `ng build` compile. A bundled constant that does not fit its kind's served shape is found later, by the parity step of `tools/verify/verify.mjs`.

![Sequence for the build generating and checking content-api.ts and content-kinds.ts](diagrams/sequence-build-generates-and-checks.png)

### A screen reads its activity and branches on a refusal code

The activity page asks `CONTENT_SOURCE` for its activity and the kind it expects. The adapter, a later journey, turns a network failure or 503 into `unavailable`, a 404 into `not-found`, and a payload that fails its check into `damaged`. The page offers one large way back to Home on any refusal, and otherwise has every file ready before the first round.

![Sequence for a screen reading its activity and branching on a refusal code](diagrams/sequence-screen-reads-activity.png)
