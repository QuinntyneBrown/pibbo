# Pibbo content: kinds, documents and the content pack

Everything a child is shown or hears is content, and content is data: documents of a known
kind, checked before they are saved and published together as a release
([ADR 0036](../../docs/adr/0036-data-driven-content.md)). This folder holds what ships with the
backend:

| Folder | Holds |
|--------|-------|
| `kinds/` | One reviewed definition per kind of document (`<kind>.json`), and `definitions.json`, the definitions every kind may use. |
| `pack/` | The reviewed content pack: `pack.json` and one file per document under `documents/`. It seeds an empty store as release 1 (`L2-042` #8). |

A kind changes with the code that reads it: it is the contract between a screen's rules and its
content, reviewed like code and never edited at run time. Content changes without code: staff
edit documents through `/api/v1/admin`, and the store, not this folder, is where content lives
once it holds a release.

## Documents

```json
{ "id": "count-the-toys", "kind": "count-the-toys", "body": { "numbers": [5, 7], "roundsPerPlay": 5 } }
```

- `id` matches `^[a-z0-9-]{1,64}$` and is kept for good: what a device remembers is keyed by it.
- `kind` names a kind in `kinds/`.
- `body` is a JSON object checked against the kind's `fields`. Its lists keep their order: order
  is content.

In `pack/documents/` the file is `<id>.json` and holds exactly that object.

## A kind

```json
{
  "kind": "which-is-bigger",
  "title": "Which is bigger?",
  "description": "Two numerals; the child touches the bigger.",
  "activity": true,
  "fields": {
    "smallest": { "type": "integer", "min": 0, "max": 20 },
    "largest": { "type": "integer", "min": 1, "max": 20 },
    "roundsPerPlay": { "use": "roundsPerPlay" },
    "ask": { "use": "instruction" },
    "biggerThan": { "use": "line" }
  },
  "rules": [
    { "rule": "ordered", "fields": ["smallest", "largest"] },
    { "rule": "numbers-recorded", "from": { "field": "smallest" }, "to": { "field": "largest" } }
  ]
}
```

| Property | Meaning |
|----------|---------|
| `kind` | The name, the same as the file's: `^[a-z0-9-]{1,64}$`. |
| `title`, `description` | For an editor. Never served to a child. |
| `activity` | `true` when a document of this kind is an activity a child can open. Only such a document is served by `/api/v1/activities/{id}` and may be listed in the catalogue. Default `false`. |
| `singleton` | The only id a document of this kind may have (`"lexicon"`). Absent: any id. |
| `definitions` | Named fields this kind uses more than once. |
| `fields` | The fields of the body: name to field. A body with a field not named here is refused. |
| `rules` | The content rules applied after the fields pass (below). |

`kinds/definitions.json` is `{ "definitions": { … } }`. A kind's own definition of the same name
wins.

## Fields

Every field may carry `required` (default `true`), `title` and `help` (both for an editor's
form).

| `type` | Value | Options |
|--------|-------|---------|
| `text` | Text a child is shown: 1 to 80 characters from the allow-list. | `min` (1), `max` (80, never more), `pattern` (a regular expression the whole text matches). |
| `template` | Text with named slots: `Yes! {answer} toys.` | `slots` (the names it may use), `max` (80). |
| `key` | A short name: `^[a-z0-9][a-z0-9_-]{0,63}$`. | |
| `id` | A content id: `^[a-z0-9-]{1,64}$`. | |
| `integer` | A whole number. | `min` (0), `max` (1000). |
| `boolean` | `true` or `false`. | |
| `choice` | One of a closed set of words. | `of` (the values). |
| `recording` | The path of a recording, under `/recordings/`, in the asset library. | |
| `picture` | The path of a picture, under `/pictures/`, in the asset library. | |
| `list` | An ordered list. | `of` (the field of each item), `min` (0), `max` (200), `unique` (`true`, or the name of the item field that must not repeat). |
| `object` | Named fields. | `fields`, `exactlyOne` (names of which exactly one is present). |
| `map` | Entries by key. | `keys` (a `text`, `key`, `id`, `choice`, `integer` or `ref` field the key must pass; an `integer` key is its decimal digits), `of` (the field of each value), `min` (0), `max` (200), `complete` (`true`: with `ref` keys, an entry for every entry of the target). |
| `ref` | The key of an entry in a document. | `to`, `by`, `embed`, `keyAs`, `pick` (below). |
| `document` | The id of a document. | `activity` (`true`: its kind is an activity kind), `kinds` (the kinds it may be). |
| (none) with `use` | The definition of that name. | Only `required`, `title` and `help` may be set beside `use`. |

### Text

The allow-list is letters, digits, spaces and `' ’ ‘ “ ” - – — ? ! . , : ; … + _ ♪ / ·` and
nothing else: nothing markup, a template or a script needs (`L2-031` #4). Text is in Unicode
normal form C, so a letter with an accent is one character (`ā`), and a combining mark, an
invisible character or half of a surrogate pair is refused. A `template` may also
hold `{name}` slots; each name is `^[a-z][A-Za-z0-9]{0,31}$` and must be in `slots`. Text never
begins or ends with a space.

### References

```json
{ "type": "ref", "to": "lexicon#words", "embed": true, "keyAs": "word", "pick": ["picture", "recording"] }
```

- `to` is `<document id>#<path>`, or `#<path>` for the same document. The path is field names
  joined by dots and ends at a `map` or a `list` of objects.
- The value is a key of that map, or, for a list, the value of the item field named by `by`.
- `embed: true` serves the entry in place of the key, its own references filled in the same
  way. `keyAs` adds the key to it under that name; `pick` keeps only the named fields (and the
  `keyAs` one). Without `embed` the key is served as it is.
- A reference is checked when it is saved: the entry exists. An entry another document refers
  to cannot be removed (`L2-041` #4). Embedding may not go round in a circle.

## Content rules

A rule is a small, tested piece of the domain that a kind turns on by name. A kind may turn the
same rule on more than once (Count and write needs two ranges of numbers recorded).

A rule's options name fields by path: field names joined by dots, from the body. A path steps
into every item of a list and every value of a map it meets, so `themes.words` is every word of
every theme. Where a rule reads a word, the value is the word itself, or an object whose `word`
or `text` is the word: `sentence-tiles` reads a sentence's `text`, `words` and `extra`, and
`rhyme-endings` a set's `target`, `end`, `rhymes` and `others`. An unknown rule, or
one whose options do not fit, makes the kind not well formed (`L2-040` #1).

| `rule` | Options | Checks |
|--------|---------|--------|
| `ordered` | `fields`: the paths of two integer fields; `orEqual`: `true` to allow them equal | The first is less than the second. |
| `numbers-recorded` | `from`, `to`: an integer or `{ "field", "times"?, "plus"? }` (a list field stands for its smallest value in `from` and its largest in `to`); or `steps` and `hops`: fields; `beat`: `true` when the dance beat is needed | Every whole number from `from` to `to` (or `0` and each multiple of each step up to `hops` of them) is in the `numbers` document, with a `beat` recording when asked. |
| `covers` | `map`, `keys`: fields | The map has an entry for each value of the list field `keys`. |
| `word-spelling` | none | In the `lexicon`: the letters of a word's sounds spell it (with a final `e` when it has `withoutE`); its syllables' letters spell it and each syllable's sounds spell the syllable, and together they are the word's sounds; `withoutE` is the word less its `e`, with as many sounds. |
| `words-have-sounds` | `words`: a path to references to lexicon words | Each word has sounds. |
| `spellable-words` | `words`, `boxes`: an integer | Each word has at most `boxes` sounds, each one letter, and neither `withoutE` nor `syllables`. |
| `story-holds-words` | `story`, `words` | Each common word is in the story (ignoring capitals and `. , ! ? ; :`), and the number of times it is there is in the `numbers` document. |
| `rhyme-endings` | `sets` | A set's target and each rhyme end in its ending; no other word does; no word is in a set twice. |
| `sentence-tiles` | `sentences` | A sentence's text is its tiles joined by spaces; the first begins with a capital and the last ends with a full stop; the tiles and the extra word are all different; the extra word is not in the sentence. |

## The documents

| Id | Kind | Holds |
|----|------|-------|
| `catalogue` | `catalogue` | The groups and activities Home offers, in order, and the check game's and More's pictures. |
| `interface` | `interface` | The words on a screen that are no activity's own: titles, labels, what assistive technology announces. |
| `lexicon` | `lexicon` | Every sound (letters, how it is written, recording) and every word (picture, recording, sounds, syllables). |
| `numbers` | `numbers` | Every number Pibbo can say: its word and its recording, and the dance's beat. |
| `things` | `things` | The things a child counts: name and picture. |
| `lessons` | `lessons` | The guided lessons and their lines. |
| `check-game` | `check-game` | The check game's lines and limits. |
| one per activity | the activity's kind | Everything one activity's rounds use: its numbers or words, its lines, its limits. |

## Limits on any document

A body is at most 16 levels deep and 5,000 values; with its embedded references filled in, at
most 100,000. A `pattern` is at most 200 characters and runs without backtracking. Past a limit
the document is refused with a problem; the service never stops or slows for it.

## What is served

`GET /api/v1/activities/{id}` and `GET /api/v1/documents/{id}` serve a document's body with every
embedded reference filled in, and the path of every picture and recording in the result, so a
screen needs one request and can have every file ready before its first round. An activity also
carries its catalogue entry. The body's own shape is the kind's; the frontend's types for each
kind are generated from `kinds/` into `@pibbo/api` (`content-kinds.ts`) and the frontend build
fails if they drift (`L2-040` #8).

## Changing a kind

A kind only gains optional fields, like the API it is served through. Anything else (a field
removed or renamed, a rule tightened) is a new kind, or an ADR and a change to every document of
that kind in the same change.
