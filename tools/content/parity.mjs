// Checks that the reviewed content pack (backend/content/pack) holds the content the frontend
// still bundles (L2-045 #1, ADR 0036 #13): each document, with its embedded references filled
// in as the content API serves them, equals the frontend's constant field for field. A field
// the document holds and the constant does not (the lines a screen puts together, under
// `texts`) is not compared. It also checks that each constant is typed by the type generated
// from its kind (L2-046 #3), so the served shape is the shape the rules read. Run from
// anywhere, after npm ci in frontend/:
//
//   node tools/content/parity.mjs
import { execFileSync } from "node:child_process";
import { mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const root = fileURLToPath(new URL("../../", import.meta.url));
const frontend = `${root}frontend/`;
const kindsDir = `${root}backend/content/kinds/`;
const documentsDir = `${root}backend/content/pack/documents/`;

// Which constant of @pibbo/domain each document stands for, and how to take it from the
// document. `fields` limits the comparison to the constant's own part of a document.
const PAIRS = [
  { id: "count-the-toys", constant: "COUNT_THE_TOYS" },
  { id: "count-and-write", constant: "COUNT_AND_WRITE" },
  { id: "which-is-bigger", constant: "WHICH_IS_BIGGER" },
  { id: "rocket-countdown", constant: "ROCKET_COUNTDOWN" },
  { id: "skip-count", constant: "SKIP_COUNT" },
  { id: "add-together", constant: "ADD_TOGETHER" },
  { id: "counting-dance", constant: "COUNTING_DANCE" },
  // Sound it out's constant also carries the blocks of the activities that share its file.
  {
    id: "sound-it-out",
    constant: "SOUND_OUT",
    fields: ["roundsPerPlay", "words", "instructions", "praise", "hint", "model", "firstTwo", "silentE", "syllables"],
  },
  { id: "letter-sounds", constant: "LETTER_SOUNDS" },
  { id: "big-and-small-letters", constant: "LETTER_FORMS" },
  { id: "spell-by-sound", constant: "SPELL" },
  { id: "words-and-pictures", constant: "WORD_PICTURES" },
  { id: "spot-the-word", constant: "SPOT" },
  { id: "rhyme-time", constant: "RHYMES" },
  { id: "build-a-sentence", constant: "SENTENCES" },
  { id: "check-game", constant: "CHECK_GAME" },
  { id: "catalogue", constant: "ACTIVITY_CATALOGUE", fields: ["groups", "activities"] },
  { id: "catalogue", constant: "CHECK_GAME_CARD", from: "checkGame" },
  { id: "lessons", constant: "LESSONS", from: "lessons" },
  { id: "lessons", constant: "LESSON_LINES", from: "lines" },
];

const problems = [];

// --- The frontend's constants, as its rules read them -----------------------------------------
const work = mkdtempSync(join(tmpdir(), "pibbo-parity-"));
let bundled;
try {
  const entry = join(frontend, "__parity_entry.ts");
  writeFileSync(
    entry,
    "import * as domain from './projects/domain/src/public-api';\n" +
      "export const constants = Object.fromEntries(Object.entries(domain).filter(([, v]) => typeof v !== 'function'));\n",
  );
  try {
    const esbuild = await import(pathToFileURL(`${frontend}node_modules/esbuild/lib/main.js`).href);
    await esbuild.build({
      entryPoints: [entry],
      bundle: true,
      platform: "node",
      format: "esm",
      outfile: join(work, "constants.mjs"),
      tsconfig: join(frontend, "tsconfig.json"),
      logLevel: "error",
    });
  } finally {
    rmSync(entry, { force: true });
  }
  bundled = (await import(pathToFileURL(join(work, "constants.mjs")).href)).constants;
} finally {
  rmSync(work, { recursive: true, force: true });
}

// --- The pack, resolved as the content API serves it (backend/content/README.md) --------------
const readJson = (path) => JSON.parse(readFileSync(path, "utf8"));
const shared = readJson(`${kindsDir}definitions.json`).definitions ?? {};
const kinds = new Map(
  readdirSync(kindsDir)
    .filter((file) => file.endsWith(".json") && file !== "definitions.json")
    .map((file) => readJson(`${kindsDir}${file}`))
    .map((kind) => [kind.kind, kind]),
);
const documents = new Map(
  readdirSync(documentsDir)
    .filter((file) => file.endsWith(".json"))
    .map((file) => readJson(`${documentsDir}${file}`))
    .map((document) => [document.id, document]),
);

const definition = (kind, field) => {
  if (!field.use) return field;
  const found = kind.definitions?.[field.use] ?? shared[field.use];
  if (!found) throw new Error(`kind ${kind.kind}: no definition "${field.use}"`);
  return definition(kind, found);
};

/** The entries a reference names, and the field of each, in the document it points into. */
const target = (kind, document, to) => {
  const [documentId, path] = to.split("#");
  const holder = documentId ? documents.get(documentId) : document;
  const holderKind = kinds.get(holder.kind);
  let field = { type: "object", fields: holderKind.fields };
  let value = holder.body;
  for (const segment of path.split(".")) {
    field = definition(holderKind, field.fields[segment]);
    value = value?.[segment];
  }
  return { kind: holderKind, document: holder, field: definition(holderKind, field.of), container: field, value };
};

const resolve = (kind, document, field, value, depth = 0) => {
  if (depth > 16 || value === undefined || value === null) return value;
  field = definition(kind, field);
  switch (field.type) {
    case "object":
      return Object.fromEntries(
        Object.entries(value).map(([name, member]) => [
          name,
          field.fields?.[name] ? resolve(kind, document, field.fields[name], member, depth + 1) : member,
        ]),
      );
    case "list":
      return value.map((item) => resolve(kind, document, field.of, item, depth + 1));
    case "map":
      return Object.fromEntries(
        Object.entries(value).map(([key, item]) => [key, resolve(kind, document, field.of, item, depth + 1)]),
      );
    case "ref": {
      if (!field.embed) return value;
      const found = target(kind, document, field.to);
      const entry =
        found.container.type === "list"
          ? found.value.find((item) => String(item[field.by]) === String(value))
          : found.value[String(value)];
      if (entry === undefined) {
        problems.push(`${document.id}: "${value}" is not in ${field.to}`);
        return value;
      }
      let resolved = resolve(found.kind, found.document, found.field, entry, depth + 1);
      if (field.pick) resolved = Object.fromEntries(field.pick.filter((name) => name in resolved).map((name) => [name, resolved[name]]));
      if (field.keyAs) resolved = { [field.keyAs]: value, ...resolved };
      return resolved;
    }
    default:
      return value;
  }
};

const served = (id) => {
  const document = documents.get(id);
  if (!document) return undefined;
  const kind = kinds.get(document.kind);
  return resolve(kind, document, { type: "object", fields: kind.fields }, document.body);
};

// --- Compare ------------------------------------------------------------------------------------
/** Compares the constant with the document, naming the first difference by its path. */
const compare = (where, constant, document) => {
  if (Array.isArray(constant)) {
    if (!Array.isArray(document)) return problems.push(`${where}: the pack holds no list`);
    if (constant.length !== document.length)
      return problems.push(`${where}: ${constant.length} in the frontend, ${document.length} in the pack`);
    constant.forEach((item, at) => compare(`${where}[${at}]`, item, document[at]));
    return;
  }
  if (constant !== null && typeof constant === "object") {
    if (document === null || typeof document !== "object" || Array.isArray(document))
      return problems.push(`${where}: the pack holds no object`);
    for (const [name, value] of Object.entries(constant)) {
      if (!(name in document)) problems.push(`${where}.${name}: missing from the pack`);
      else compare(`${where}.${name}`, value, document[name]);
    }
    return;
  }
  if (constant !== document) problems.push(`${where}: the frontend and the pack differ`);
};

let compared = 0;
for (const pair of PAIRS) {
  const constant = bundled[pair.constant];
  if (constant === undefined) {
    problems.push(`${pair.constant}: @pibbo/domain no longer exports it; update tools/content/parity.mjs`);
    continue;
  }
  let document = served(pair.id);
  if (document === undefined) {
    problems.push(`${pair.id}: not in backend/content/pack/documents`);
    continue;
  }
  if (pair.from) document = document[pair.from];
  const expected = pair.fields ? Object.fromEntries(pair.fields.map((name) => [name, constant[name]])) : constant;
  compare(`${pair.id} (${pair.constant})`, expected, document);
  compared++;
}

// --- Each constant is typed by its kind's generated type (L2-046 #3) -------------------------
// A field the constant does not have (the lines a screen puts together, and what code computes
// today) is left out of the type; every other field must be there with the served type.
const NOT_BUNDLED = { "skip-count": ["hopBy", "countedBy"] };
const typed = PAIRS.filter((pair) => !pair.from && !pair.fields);
const check = join(frontend, "__parity_types.ts");
const config = join(frontend, "__parity_types.tsconfig.json");
writeFileSync(
  check,
  "import type { ContentByKind } from '@pibbo/api';\nimport * as domain from '@pibbo/domain';\n" +
    typed
      .map((pair, at) => {
        const left = ["texts", ...(NOT_BUNDLED[pair.id] ?? [])].map((name) => `'${name}'`).join(" | ");
        return `export const check${at} = domain.${pair.constant} satisfies Omit<ContentByKind['${documents.get(pair.id).kind}'], ${left}>;`;
      })
      .join("\n") +
    "\n",
);
writeFileSync(
  config,
  JSON.stringify({ extends: "./tsconfig.json", compilerOptions: { noEmit: true, skipLibCheck: true }, files: ["__parity_types.ts"] }),
);
try {
  execFileSync(process.execPath, [`${frontend}node_modules/typescript/bin/tsc`, "-p", config], { cwd: frontend, stdio: "pipe" });
} catch (error) {
  problems.push(`a bundled constant does not have its kind's type:\n${String(error.stdout)}`);
} finally {
  rmSync(check, { force: true });
  rmSync(config, { force: true });
}

if (problems.length) {
  console.error(`content parity: ${problems.length} difference(s) between the pack and the bundle\n  ${problems.join("\n  ")}`);
  process.exit(1);
}
console.log(
  `content parity: ${compared} documents of the pack equal what the frontend bundles, and ${typed.length} constants have their kind's type.`,
);
