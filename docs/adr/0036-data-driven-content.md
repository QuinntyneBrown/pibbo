# 0036: All content is data: documents of reviewed kinds, published as releases

**Status:** Accepted (journey 28). The repository owner asked on 2026-11-29 for "a maintainable
backend using Clean Architecture to support updating the questions, spelling, all the content,
entirely data driven", then that it "allow the ENTIRE frontend to be data driven", and said an
administration site is coming. This decides what ADR 0035 #10 left to the owner: all content
moves to the backend.

## Context

The backend of ADR 0035 holds a catalogue: each activity's id, group, name, glyph and
recording, and two lists of paths that are empty. It holds no word, sound, number, line,
sentence, rhyme or question. Those are in `@pibbo/domain`: TypeScript constants for the seven
counting activities, four JSON files for the reading ones, and more in code that is content in
all but name:

- paths built from a number (`/recordings/numbers/${n}.wav`, the dance beats, the skip-count
  lines), against a set of recordings that has gaps;
- lines put together in a page from fragments, numbers and punctuation (`Yes! ${answer} toys.`);
- titles, labels on controls and what assistive technology announces, in templates;
- which words an activity uses, decided by a filter in code.

Evaluated against "all content, entirely data driven", the backend as built has six limits:

1. **Its model cannot hold content.** `Activity` is six strings and two lists. A new field
   needs a domain record, a row, a migration, a contract, a validator and a file format.
2. **Its text rule refuses content Pibbo already ships.** `:`, `—`, `…`, `“ ”` and `/` are in
   lines a child sees today and are not on its allow-list.
3. **It cannot accept the files Pibbo ships.** Every recording is WAV and every picture JPEG;
   uploads accept neither.
4. **A release is not fixed.** Uploading to a path replaces the file in place, so what a
   published version sounds like changes with no version, no check and no way back, and a file
   is public the moment it is uploaded.
5. **Two things publish.** The reviewed file and an editor both add versions, and the newest
   wins. With an administration site, a deploy could silently replace what staff published.
6. **It publishes whole versions only.** One call replaces everything. There is no draft, no
   single-document edit, no check of what else a change breaks, no preview and no history a
   site could show.

Its privacy, hardening, observability and deployment (`L2-028`, `L2-030`, `L2-038`, `L2-039`)
are sound and are kept as they are.

## Decision

1. **Content is documents.** A document has an id, a kind and a body. There is one for each
   activity and one each for what activities share: the catalogue, the interface text, the
   words and sounds (`lexicon`), the numbers, the things to count, the lessons and the check
   game. `backend/content/README.md` is the reference.
2. **A kind is a reviewed contract; content is data.** A kind names a document's fields and
   their types, limits and references, and turns on the content rules that apply. Kinds are
   files in `backend/content/kinds/`, reviewed like code, shipped with the backend and never
   edited at run time: a kind is what a screen's rules read, so it changes with them. Adding a
   field to an activity is a change to one kind file, with no new class, table, migration or
   endpoint. Adding content is never a change to a kind.
3. **The domain is the check.** `Pibbo.Domain` holds what makes content safe for a child and
   nothing else: ids, text and its allow-list, asset paths and types, the field types, the
   check of a body against its kind, references and how they are filled in, and the content
   rules (a word's sounds spell it, every number said is recorded). The rules are small, named,
   unit-tested classes; which kind uses which rule is data. The domain reads no file, database
   or clock.
4. **One draft, always valid.** Staff change documents in one draft. Every save is checked as
   the draft it would leave: the document against its kind, every reference in and out, every
   file named. A save that fails changes nothing (`L2-041`). So the draft can always be
   published, and a problem is met by the person who made it, at once.
5. **A release is the draft at one moment, and is fixed.** Publishing adds a release with the
   next number: every document, and the hash of every picture and recording they name, with
   who, when and a note. The newest is served. Going back restores an earlier release into the
   draft and publishes it as a new one; nothing is ever rewritten (`L2-042`).
6. **Files are kept by their hash.** An upload is stored under the hash of its bytes; the
   library maps a path to the newest. A release keeps the hash it was published with, so its
   recordings never change under it and an unpublished upload is not public (`L2-043`). A
   file's hash is its ETag; its path carries no query string, which the frontend's privacy
   check forbids. WAV and JPEG are accepted, sniffed and capped like the rest (`L2-031` #3):
   they are what Pibbo ships.
7. **The store is where content lives.** The reviewed pack in `backend/content/pack/` seeds an
   empty store as release 1 and does nothing after that (`L2-042` #8, #9). One thing publishes:
   staff, through the API. The pack is also what `export` returns and `changes` accepts, so
   content can be reviewed, moved and backed up as files.
8. **What is served is ready to use.** An activity is one request: its body with each embedded
   reference filled in (a word with its sounds), in the shape the frontend's rules read today,
   and every picture and recording it names. A document that did not change keeps its ETag
   across releases (`L2-027` #6 to #9).
9. **The whole frontend can be driven by it.** Numbers are a document (word, recording, beat),
   so no path is built in code. A composed line is a `template` with named slots and the
   recordings that speak its parts. The words on a screen that are no activity's own are the
   `interface` document (`L2-044`). The rules stay in `@pibbo/domain`: how a round is built,
   what is right, three tries, brief praise. Content supplies pools and limits, never finished
   rounds, and every random choice is still made on the device.
10. **The administration API is made for a site.** Under `/api/v1/admin`, with the
    `content-editor` role as before: the kinds (to draw a form from), documents with `If-Match`,
    several documents as one change, a dry-run check, preview in the public shape, the asset
    library with what uses each file, releases with history and restore, and export. Problems
    come back by document and field path with a code. CORS admits one configured
    administration origin to it (`L2-030` #3).
11. **Clean Architecture, as ADR 0035 #8, with ports per concern.** `Pibbo.Application` holds
    one MediatR request per use case and the ports: the draft, the releases, the asset library,
    the blob store, the kinds, the clock. `Pibbo.Infrastructure` implements them over EF Core
    and SQLite and the file system. `Pibbo.Api` maps HTTP to requests and results to contracts.
    Dependencies point inward; a body is JSON from the edge to the store and is only ever read
    through its kind.
12. **`/api/v1` is settled here.** It has not been released and no client calls it, so its
    shapes change once, now: the manifest lists documents and files with hashes, an activity
    carries `kind`, `content` and `assets`, and a lesson carries what the frontend's lesson
    holds. `POST /api/v1/admin/content/versions` and the watched `content.json` are removed.
    From the first release `/api/v1` and every kind only gain optional fields.
13. **The frontend's contract is generated.** `@pibbo/api` gains `content-kinds.ts`, generated
    from the kinds, beside `content-api.ts`, generated from the OpenAPI document; the frontend
    build fails if either drifts. It also gains the `ContentSource` contract and its token,
    whose reads answer with content or a refusal code (`L2-046`). The frontend still bundles
    its content until its screens are moved, one journey each; until then
    `node tools/verify/verify.mjs` fails if the bundled content and the pack differ (`L2-045`).
14. **Tests.** Every criterion has an acceptance test over HTTP, as before. The check, the
    references and the rules have many cases, so `Pibbo.Domain` also has unit tests. They run
    locally and in `verify.mjs`; CI keeps one critical path per feature (ADR 0005, ADR 0016).

## Open for the repository owner

- **When each screen reads from the backend**, and whether it does so at run time, from the
  API on Pibbo's own origin, or at build time, from an exported pack. Both keep the network
  guard and offline play as they are; the second keeps Pibbo a static site. The plan is in
  `docs/content-backend-strategy.md`.
- **Who reviews before publishing.** One role edits and publishes today. A second role that
  alone may publish is a setting and one policy.
- **Languages and accents** are not decided (`AGENTS.md`). A document is not keyed by locale.
  A second language is a second set of documents; where that is chosen is open.
- **Which content rules move from code to data next.** Which words Spell by sound uses is now
  a list, not a filter. How the wrong numerals are chosen stays a rule.
- **The administration site** itself: its origin, its sign-in (an OIDC provider is still a
  setting, ADR 0035 #5) and its mocks.
- **`AGENTS.md`** still says "Words, sounds and numbers are data in `domain`, checked at
  build". That stays true until the screens are moved; then it is the owner's to reword.

## Consequences

The backend can hold, check and publish everything Pibbo shows and says, and an editor's form
can be drawn from the kinds. A change to content is a save and a publish, with a number to go
back to. The price is a small language of field types to keep small, and a kind to review
whenever a screen's rules read something new. Content now has two homes until the screens are
moved, and a check that keeps them equal. `content.json`, its watcher and the three content
tables of ADR 0035 are gone; a store made by the earlier migrations is migrated forward.
