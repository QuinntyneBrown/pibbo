# Content kinds and checks

## Overview

Everything a child is shown or hears in Pibbo is content, and content is data ([ADR 0036](../../../adr/0036-data-driven-content.md)). Content is held as documents. Each document has a kind, and the kind says which fields the document holds and what each field may contain. This feature is the part of the backend that reads the kinds and checks documents against them. It is the domain kernel of the content service: the draft, releases, seeding and serving all rely on it.

One check, built from the kinds, is the only way content enters the draft or a release (`L2-040`). Staff save a change; the check either passes it or names each problem by document, field path and code, and the draft is left as it was. A problem is therefore met by the person who made it, at once, and never by a child.

The same kinds let the whole frontend be data driven (ADR 0036 #9). A number is an entry of the `numbers` document with its word and recording, so no path of a recording is built in code. A line put together around a number or a word is a template with named slots and the recordings that speak its parts. The words on a screen that are no activity's own are the `interface` document (`L2-044`). The rules of play stay in `@pibbo/domain`: content supplies pools, lines and limits, never finished rounds.

- **document** — unit of content with an id, a kind and a body
- **body** — JSON object that holds a document's content, read only through its kind
- **kind** — reviewed definition of the fields a document holds and the content rules it turns on, kept in `backend/content/kinds/`
- **field** — named part of a body with a type, its options, and whether it is required
- **shared definition** — named field in `kinds/definitions.json` that any kind may use with `use`
- **reference** — field that holds the key of an entry in a document, such as a word in the `lexicon`
- **content rule** — small, named, unit-tested check that a kind turns on, such as "a word's sounds spell it"
- **asset library** — set of picture and recording paths the draft holds, each mapped to the hash of its bytes
- **problem** — one reason a document does not pass: the document, the field's path, a code and a message
- **template** — text with named slots in braces, filled by the frontend: `Yes! {answer} toys.`
- **composed line** — template together with the recordings that speak it, in order

## Description

The feature lives in `Pibbo.Domain`, with one port in `Pibbo.Application` and one adapter in `Pibbo.Infrastructure` ([ADR 0035](../../../adr/0035-content-backend.md), ADR 0036 #3 and #11). `Pibbo.Domain` depends on nothing but the .NET base library; `System.Text.Json` is its content value. The domain reads no file, database or clock.

### Pibbo.Domain.Kinds

- **`Field`** — abstract record for one field, with `Required`, `Title` and `Help`. `Title` and `Help` are for an editor's form and are never served to a child. One sealed record per field type derives from it (table below).
- **`RuleUse(Rule, Options)`** — one entry of a kind's `rules`: the rule's name and its options as written.
- **`ContentKind`** — one kind: `Name`, `Title`, `Description`, `IsActivity`, `Singleton`, `Body` (an `ObjectField`), `Rules` and `Source`. `Source` is the kind file with the shared definitions it uses merged in, as the administration API returns it.
- **`KindCatalog`** — every kind by name, with `Definitions` and `Find(name)`. `KindCatalog.Read(kindFiles, definitionsJson, rules)` returns a `KindCatalogResult`: a catalog, or a list of `KindProblem(Kind, Path, Message)`.

`KindCatalog.Read` refuses a kind that is not well formed:

- a `kind` that is not the file's name;
- an unknown type or option, or `use` of an unknown definition, or a cycle of `use`;
- a `text` or `template` whose `max` is above 80;
- a `ref` whose `to` is malformed, or a misused `by`, `keyAs` or `pick`;
- an unknown rule, or rule options that do not fit; each rule validates its own options with `IContentRule.ValidateOptions`.

After every kind is read, it checks each `ref.to` that names a singleton document: the path shall end at a `map` or a `list` of objects in that document's kind. A `ref.to` to any other document is checked when content is checked.

### Pibbo.Domain.Documents

- **`ContentDocument(Id, Kind, Body)`** — one document. Its `ETag` is strong: the first 32 hexadecimal digits of SHA-256 over `CanonicalJson.Write(kind, body)`.
- **`CanonicalJson`** — writes object keys in ordinal order, with no insignificant white space, numbers as written and arrays in order. Equal bodies have equal ETags.
- **`ContentSet`** — immutable set of documents by id, and `Assets`, the asset paths that exist. `With(save, remove)` and `WithAssets(...)` return the set a change would leave, so a change is checked before it is written.
- **`ContentProblem(Document, Path, Code, Message)`** — one problem. `Path` is a dotted path such as `words.cat.sounds[1]`, empty for the document itself. `Message` never repeats a value that was sent (`L2-040` #6).

### Pibbo.Domain.Checking

- **`ContentChecker(KindCatalog kinds, RuleLibrary rules)`** — `Check(set)` checks every document of a `ContentSet`; `Check(set, documentId)` checks one. Both return `IReadOnlyList<ContentProblem>`, ordered by document id, then path.
- **`IContentRule`** — one content rule: `Name`, `ValidateOptions(kind, options)`, `Check(context)` and `Numbers(context)`. `Numbers` reports the numbers a document can say, so their entries of the `numbers` document are served with it; it reports none by default.
- **`RuleContext(Set, Document, Kind, Options)`** — what a rule reads, with helpers that read a field by dotted path with `[*]` for each item of a list.
- **`RuleLibrary`** — `RuleLibrary.Standard` holds the nine rules; `Find(name)` returns one. Each rule is one class in `Checking/Rules/`.

### Pibbo.Domain.Serving

- **`ContentResolver`** — walks a body with its kind and fills in each `embed` reference. Its behaviour is in [Serve versioned content](../serve-content/README.md); this feature gives it the kinds and the rules it walks with.

### Ports, adapters and endpoints

- **`IKindSource`** — port in `Pibbo.Application`: `KindCatalogResult Kinds`, read once at start.
- **`FileKindSource`** — adapter in `Pibbo.Infrastructure`. It reads `{Content:Root}/kinds/*.json` and `definitions.json` once, calls `KindCatalog.Read` with `RuleLibrary.Standard`, keeps the result, and logs each `KindProblem`.
- **`ListKindsQuery`, `GetKindQuery(Kind)`** — MediatR requests behind `GET /api/v1/admin/kinds` and `GET /api/v1/admin/kinds/{kind}` (operation ids `listKinds`, `getKind`).
- **`CheckChangesQuery(Save, Remove, ReplaceAll)`** — MediatR request behind `POST /api/v1/admin/checks` (`checkChanges`). It reads the draft through `IDraftStore`, builds the `ContentSet` the change would leave, and checks it. Every draft write (`SaveDocumentCommand`, `RemoveDocumentCommand`, `ApplyChangesCommand`), publishing and seeding call `ContentChecker.Check` the same way.
- **Readiness check** — `GET /health/ready` answers 503 while `IKindSource.Kinds` holds problems (`L2-040` #1).

### Field types

Every field may carry `required` (default `true`), `title` and `help`. A field with `use` takes the shared definition of that name, and may set only `required`, `title` and `help` beside it. A kind's own definition of the same name wins over `definitions.json`.

| `type` | Record | Value | Options |
|--------|--------|-------|---------|
| `text` | `TextField(Min, Max, Pattern)` | Text a child is shown: 1 to 80 characters from the allow-list | `min` (1), `max` (80, never more), `pattern` |
| `template` | `TemplateField(Slots, Max)` | Text with named slots: `Yes! {answer} toys.` | `slots`, `max` (80) |
| `key` | `KeyField` | A short name: `^[a-z0-9][a-z0-9_-]{0,63}$` | |
| `id` | `IdField` | A content id: `^[a-z0-9-]{1,64}$` | |
| `integer` | `IntegerField(Min, Max)` | A whole number | `min` (0), `max` (1000) |
| `boolean` | `BooleanField` | `true` or `false` | |
| `choice` | `ChoiceField(Of)` | One of a closed set of words | `of` |
| `recording` | `RecordingField` | A path under `/recordings/` in the asset library | |
| `picture` | `PictureField` | A path under `/pictures/` in the asset library | |
| `list` | `ListField(Of, Min, Max, Unique, UniqueBy)` | An ordered list | `of`, `min` (0), `max` (200), `unique` (`true`, or the item field whose values do not repeat) |
| `object` | `ObjectField(Fields, ExactlyOne)` | Named fields | `fields`, `exactlyOne` |
| `map` | `MapField(Keys, Of, Min, Max, Complete)` | Entries by key | `keys`, `of`, `min` (0), `max` (200), `complete` |
| `ref` | `RefField(Document, Path, By, Embed, KeyAs, Pick)` | The key of an entry in a document | `to`, `by`, `embed`, `keyAs`, `pick` |
| `document` | `DocumentField(Activity, Kinds)` | The id of a document | `activity`, `kinds` |

A `map`'s `keys` is a `text`, `key`, `id`, `choice`, `integer` or `ref` field; an `integer` key is written as its decimal digits. `complete: true` with `ref` keys asks for an entry for every entry of the target. A `ref`'s `to` is `<document id>#<path>`, or `#<path>` for the same document (`RefField.Document` is then null). The path ends at a `map` or a `list` of objects; for a list, `by` names the item field whose value is the key.

### Text and templates

The allow-list is letters, digits, spaces and `' ’ ‘ “ ” - – — ? ! . , : ; … + _ ♪ / ·` and nothing else (`ContentText.AllowedMarks`). Nothing that markup, a template engine or a script needs is on it (`L2-031` #4). Text never begins or ends with a space (`ContentText.HasNoOuterSpace`) and is at most 80 characters.

A `template` passes the same check once each slot is set aside. A slot is `{name}`, where `name` matches `^[a-z][A-Za-z0-9]{0,31}$` and is one of the field's `slots`. A brace that does not open a declared slot is a `template-slot` problem (`L2-040` #9). The kind `count-the-toys` declares its composed lines this way:

```json
"right": {
  "type": "object",
  "fields": {
    "text": { "type": "template", "slots": ["answer"] },
    "say": { "use": "say" }
  }
}
```

### Problem codes

Each code is stable and kebab-case. A screen or an editor branches on the code; the message is for a person.

| Group | Codes |
|-------|-------|
| The document | `kind-unknown`, `id-malformed`, `singleton` |
| Fields | `field-unknown`, `field-missing`, `type`, `exactly-one` |
| Text | `text-length`, `text-characters`, `text-pattern`, `template-slot`, `key-malformed` |
| Numbers and choices | `number-range`, `choice` |
| Lists and maps | `list-size`, `list-unique`, `map-size`, `map-key`, `map-incomplete` |
| Pictures and recordings | `asset-path`, `asset-missing` |
| References | `reference-missing`, `reference-cycle`, `document-missing`, `document-kind` |
| Content rules | `rule-ordered`, `rule-numbers-recorded`, `rule-covers`, `rule-word-spelling`, `rule-words-have-sounds`, `rule-spellable-words`, `rule-story-holds-words`, `rule-rhyme-endings`, `rule-sentence-tiles` |

### How a document is checked

`ContentChecker.Check` takes each document of the set in id order and checks, in turn:

1. **The document** — the id matches `^[a-z0-9-]{1,64}$`, the kind is in the catalog, and a document of a singleton kind has that kind's one id.
2. **Fields** — the body is walked with the kind's `Body`. Each value has its field's type; each required field is present; no field the kind does not name is present; text, numbers, lists, maps and choices keep within their options (`L2-040` #2, #9).
3. **Pictures and recordings** — each `picture` or `recording` value is a well-formed path (`AssetPath`), in its folder, and in the set's `Assets` (`L2-040` #3).
4. **References** — each `ref` names an entry that exists, each `document` field names a document of a kind it allows, `complete` maps have every entry, and embedding does not go round in a circle (`L2-040` #4).
5. **Content rules** — when the fields pass, each `RuleUse` of the kind is applied through its `IContentRule` (`L2-040` #5).

A document's problems are reported together, ordered by path. The check finds problems by the field definitions, never by matching text: a value is a recording because its field is a `recording`.

### Content rules

A kind turns a rule on by name in `rules`. An unknown rule, or one whose options do not fit, makes the kind not well formed (`L2-040` #1).

| `rule` | Options | Checks |
|--------|---------|--------|
| `ordered` | `fields`: two integer fields; `orEqual` | The first is less than the second, or equal with `orEqual`. |
| `numbers-recorded` | `from`, `to` (an integer or `{ field, times?, plus? }`); or `steps` and `hops`; `beat` | Every number the activity can say is in the `numbers` document, with a `beat` recording when asked. |
| `covers` | `map`, `keys` | The map has an entry for each value of the list field `keys`. |
| `word-spelling` | none | In the `lexicon`: a word's sounds spell it; a longer word's syllables spell it; a silent-e word matches the word without its e. |
| `words-have-sounds` | `words` | Each referenced lexicon word has sounds. |
| `spellable-words` | `words`, `boxes` | Each word has at most `boxes` sounds of one letter each, and neither `withoutE` nor `syllables`. |
| `story-holds-words` | `story`, `words` | Each common word is in the story, and the number of times it is there is in the `numbers` document. |
| `rhyme-endings` | `sets` | A set's target and each rhyme end in its ending; no other word does; no word is in a set twice. |
| `sentence-tiles` | `sentences` | A sentence is its tiles joined by spaces, starts with a capital, ends with a full stop, and its extra word does not belong. |

`word-spelling`, `words-have-sounds` and `spellable-words` read the document `lexicon` (fields `sounds` and `words`). `numbers-recorded` and `story-holds-words` read the document `numbers`: a map keyed by decimal digits whose entries hold `recording` and, optionally, `beat`. A missing `lexicon` or `numbers` document is a problem of the rule that reads it.

### Limits that keep a hostile body cheap

A body comes from a staff token, but the check treats it as untrusted.

- **Depth** — the walk goes at most 16 levels into a body. Deeper nesting is one `type` problem, and the walk stops there.
- **Nodes** — the walk visits at most 5,000 values in one document. Beyond that is one `type` problem, and the walk stops.
- **Sizes** — text is at most 80 characters, and a kind whose `max` for a text is above 80 is not well formed. A list or a map holds at most 200 entries and an integer is at most 1000 unless the kind sets other limits.
- **Patterns** — a `text` field's `pattern` is compiled with `RegexOptions.NonBacktracking`, so its match time grows linearly with the text, which is at most 80 characters. The fixed patterns for ids, keys and slots are anchored and need no backtracking.
- **Messages** — a message never repeats a sent value, so a hostile value is never reflected back or logged.
- **Order** — problems are ordered by document id, then path, so the same body always gives the same answer.

The rate limit of `L2-030` #4 applies before the check runs.

### The kinds for an editor's form

`GET /api/v1/admin/kinds` answers 200 `{ definitions: {…}, kinds: [ kind file JSON … ] }`. `GET /api/v1/admin/kinds/{kind}` answers 200 with one kind's JSON, the shared definitions it uses merged into `definitions`, or 404 problem details. Both need a staff token with the `content-editor` role (policy `ContentEditor`): 401 without a token, 403 without the role (`L2-031`). An editor's form draws one control per field, by type, with its `title`, `help` and limits (`L2-040` #7).

The same kind files are the source of `content-kinds.ts` in `@pibbo/api`. `tools/content-api/generate-kinds.mjs` generates it, and the frontend build fails when it drifts from `backend/content/kinds/` (`L2-040` #8).

### How the kinds make the frontend data driven

ADR 0036 #9 moves out of code everything that is content in all but name. The kinds hold three shapes that do this:

- **Numbers** — the `numbers` kind is a singleton map from a numeral to its `word`, `recording` and optional `beat`. The pack's entry for 1 is `{ "word": "one", "recording": "/recordings/numbers/1.wav", "beat": "/recordings/dance/1.wav" }`. The rule `numbers-recorded` reports the numbers a document can say, so an activity is served with those entries and no path of a recording is built in code (`L2-044` #4).
- **Composed lines** — a line put together around a number or a word is an object of a `template` text and a `say` list (`definitions.json`). Each item of `say` is exactly one of a `recording` or a `slot`, in the order they are spoken. The `count-the-toys` document holds `"text": "There are {answer} toys."` with `"say": [{ "recording": "/recordings/count/there-are.wav" }, { "slot": "answer" }]`. The frontend fills `{answer}` with the numeral, plays the recordings in order, and plays the number's own recording for the slot. It decides nothing about the wording (`L2-044` #3).
- **Interface text** — the `interface` document holds the words on a screen that are no activity's own: titles, labels on controls, and what assistive technology announces, grouped by the screen or part that shows them. Its kind names every key the frontend's contract reads, each a required field, so a document without one is refused with `field-missing` at its path and the draft is unchanged (`L2-044` #1, #2). The kind is `backend/content/kinds/interface.json`, a singleton with the id `interface`. No field is optional. Its top-level groups are:
  - `app` — the shell on every screen: `pageTitle`, `skipLink`.
  - `home` — `heading`, `groups`.
  - `checkGame` — `title` and the templates of its questions: `picturesToCount`, `sumPictures`, `rhymesWith`, `theSound`, `bigLetter`, `findWord`, `theSentence`, `sentenceStart`.
  - `lesson` — `back`, `upNext` (a `text` template and its `say` list), `play`, `finished`.
  - `grownUp` — the grown-up area: `gateTask`, `back`, `title`, the volume (`volume`, `quiet`, `medium`, `loud`), the progress and its clearing (`progress`, `progressText`, `clear`, `confirmTitle`, `confirmText`, `keep`, `confirmClear`, `cleared`), and `about`, `aboutWhat`, `aboutPrivacy`.
  - `parts` — one object per part a screen is made of, each holding that part's words: `activityPicture`, `answerBar`, `checkQuestion`, `compare`, `countSet`, `countdown`, `dance`, `digitPad`, `earnedPictures`, `gate`, `grownUpEntry`, `lessonPath`, `numberLine`, `pairs`, `pibbo`, `picturePick`, `progressBar`, `roundShell`, `sentenceBuilder`, `spellBoxes`, `spot`, `tally`, `tenframes`, `turnSets`, `wordPictures`, `wordTiles` and `wordmark`.

  Each leaf is a `template` with its `slots`, or uses one of the kind's own definitions: `label` (text, at most 24 characters, on a button, a switch or above a part), `shown` (text, at most 40, shown on the screen), `announced` (text, at most 80, heard by assistive technology and not shown) or `paragraph` (a list of 1 to 4 texts, shown as one paragraph for a grown-up).

The rules of play stay in `@pibbo/domain`: how a round is built, what is right, three tries, brief praise. Content supplies pools and limits, and every random choice is made on the device.

Domain unit tests in `tests/Pibbo.Domain.Tests` cover the catalog, each field type, text, references, the resolver, each rule, `CanonicalJson` and `MediaType`, with small inline JSON. Acceptance tests call the API over HTTP against the fixture kinds in `backend/tests/Pibbo.Api.AcceptanceTests/Fixtures/content/kinds/`.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-040` | `L1-024` | Content kinds and checks. Every content document has a kind: a reviewed definition, kept with the backend, of the fields a document of that kind holds. One check, built from the kinds, is the only way content enters the draft or a release. |
| `L2-044` | `L1-024` | Interface text and composed lines. The words on a screen that are not an activity's own content (titles, labels on controls, what assistive technology announces, and lines put together around a number or a word) are content too, in documents of their own kinds. |

Acceptance criteria of `L2-040` (Content kinds and checks):

1. Given the kind definitions, when the backend starts, then each is read and checked; with one that is not well formed, `/health/ready` answers 503 and the reason is logged.
2. Given a document, when checked, then every field is checked against its kind: its type, whether it is required, text against the allow-list and its length, a whole number against its range, a list against its size and uniqueness, a choice against its values, and no field the kind does not name.
3. Given a field that names a picture or a recording, when checked, then the path is well formed, in the right folder and in the asset library.
4. Given a field that refers to an entry of a document (a sound, a word, a number, a thing, an activity), when checked, then that entry exists.
5. Given a kind with content rules, when a document is checked, then each rule is applied: a word's sounds spell it; a longer word's syllables spell it; a silent-e word matches the word without its e; a story holds each of its common words; a rhyme ends in its set's ending; a sentence starts with a capital, ends with a full stop and has one word that does not belong; every number an activity can say is recorded.
6. Given a problem, when reported, then it names the document, the field's path, a code and a message, and never repeats what was sent.
7. Given a staff token, when `GET /api/v1/admin/kinds` or `GET /api/v1/admin/kinds/{kind}` is called, then the kind definitions are returned, so an editor's form can be drawn from them.
8. Given the kind definitions, when the frontend builds, then the content types in `@pibbo/api` are generated from them and the build fails if they drift.
9. Given a text with slots (a composed line such as "Yes! {answer} toys."), when checked, then its text is on the allow-list and it names only the slots its kind declares.

Acceptance criteria of `L2-044` (Interface text and composed lines):

1. Given the published release, when `GET /api/v1/documents/interface` is called, then it holds a text for every key the frontend's contract names, grouped by the screen or part that shows it.
2. Given an interface document without a key its kind requires, when saved, then 400 names the key and the draft is unchanged.
3. Given a composed line, when served, then it is one text with named slots and the recordings that speak its parts, in order; the frontend fills the slots and decides nothing about the wording.
4. Given the numbers document, when served, then each number an activity can say has its numeral, its word and its recording, so no path of a recording is built in code.

## Diagrams

### System context

The child plays rounds built from checked content; a grown-up is nearby and is not needed for the feature to work. Staff edit documents in the planned administration site, which reads the kinds and sends documents to Pibbo to be checked.

![C4 system context for content kinds and checks](diagrams/c4-context.png)

### Containers

`Pibbo.Api` reads the kind definitions once at start and checks every document against them before it reaches the content store. The `pibbo` application's content types are generated from the same kind files at build.

![C4 container view for content kinds and checks](diagrams/c4-container.png)

### Components

`FileKindSource` reads the kind files into a `KindCatalog` behind the `IKindSource` port, and the readiness check and the kind queries read it from there. `CheckChangesQuery` builds the `ContentSet` a change would leave and has `ContentChecker` check it with the kinds and the `RuleLibrary`; `ContentResolver` walks bodies with the same kinds.

![C4 component view for content kinds and checks](diagrams/c4-component.png)

### Class structure

`KindCatalog` holds each `ContentKind`, whose body is an `ObjectField` of `Field` records, one record per field type. `ContentChecker` checks a `ContentSet` of `ContentDocument`s with the catalog and the `RuleLibrary`'s nine `IContentRule`s, and reports `ContentProblem`s.

![Class diagram for content kinds and checks](diagrams/class.png)

### Read the kinds at start

`FileKindSource` reads each kind file and `definitions.json` once and calls `KindCatalog.Read`, which checks every field and asks each named rule to validate its options. A kind that is not well formed leaves problems in the result: each is logged, and `/health/ready` answers 503 for as long as the process runs.

![Sequence for reading the kinds at start](diagrams/sequence-read-kinds.png)

### Check a document and report its problems

The handler reads the draft and builds the `ContentSet` a change would leave. `ContentChecker` checks each document in id order: the document, its fields within the depth and node limits, its pictures and recordings, its references, and then its kind's rules. The answer lists each problem by document, path, code and message, and nothing is saved.

![Sequence for checking a document and reporting its problems](diagrams/sequence-check-document.png)

### Get the kinds for an editor's form

A staff token with the `content-editor` role gets every kind and the shared definitions, then one kind with the definitions it uses merged in. The form draws one control per field from its type, title, help and limits; an unknown kind is 404.

![Sequence for getting the kinds for an editor's form](diagrams/sequence-get-kinds.png)
