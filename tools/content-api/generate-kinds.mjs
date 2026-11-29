// Generates the frontend's types for every kind of content document from the reviewed kind
// definitions (backend/content/kinds, L2-040 #8, L2-046 #1) into @pibbo/api. Run from anywhere:
//
//   node tools/content-api/generate-kinds.mjs          writes the file
//   node tools/content-api/generate-kinds.mjs --check  fails if the file has drifted (every build)
//
// A type describes a document as it is SERVED: each embedded reference is the entry it names,
// with `keyAs`, `pick` and `require` applied (backend/content/README.md). It knows only the
// field types the kind language has, and stops on any other, so a new field type is never
// silently mistyped.
import { readFileSync, readdirSync, writeFileSync, existsSync } from "node:fs";
import { fileURLToPath, pathToFileURL } from "node:url";

const root = fileURLToPath(new URL("../../", import.meta.url));
const kindsDir = `${root}backend/content/kinds/`;
const outputPath = `${root}frontend/projects/api/src/lib/content-kinds.ts`;
const check = process.argv.includes("--check");

const fail = (message) => {
  console.error(`content-kinds: ${message}`);
  process.exit(1);
};

const read = (file) => {
  try {
    return JSON.parse(readFileSync(`${kindsDir}${file}`, "utf8"));
  } catch (error) {
    return fail(`${file} could not be read: ${error.message}`);
  }
};

const shared = read("definitions.json").definitions ?? {};
const kinds = readdirSync(kindsDir)
  .filter((file) => file.endsWith(".json") && file !== "definitions.json")
  .sort()
  .map((file) => {
    const kind = read(file);
    if (`${kind.kind}.json` !== file) fail(`${file}: its kind is "${kind.kind}"`);
    return kind;
  });

const pascal = (name) =>
  name
    .split(/[^A-Za-z0-9]+/)
    .filter(Boolean)
    .map((part) => part[0].toUpperCase() + part.slice(1))
    .join("");

const kindType = (kind) => `${pascal(kind.kind)}Content`;
const bySingleton = new Map(kinds.filter((kind) => kind.singleton).map((kind) => [kind.singleton, kind]));

const doc = (field, indent = "") => {
  const text = [field?.title, field?.help].filter(Boolean).join(". ");
  return text ? `${indent}/** ${text.replace(/\*\//g, "*\\/")} */\n` : "";
};

/** Brackets a union or an intersection, so that `[]` after it applies to all of it. */
const wrap = (type) => {
  let depth = 0;
  for (let at = 0; at < type.length; at++) {
    const character = type[at];
    if ("{<([".includes(character)) depth++;
    else if ("}>)]".includes(character)) depth--;
    else if (depth === 0 && (character === "|" || character === "&")) return `(${type})`;
  }
  return type;
};
const isScalar = (field) => !["object", "list", "map"].includes(field.type);
const literal = (value) => `'${String(value).replace(/\\/g, "\\\\").replace(/'/g, "\\'")}'`;

// Named types still to write: definitions and the entries references embed.
const named = new Map();
const pending = [];
const declare = (name, describe, build) => {
  if (!named.has(name)) {
    named.set(name, null);
    pending.push({ name, describe, build });
  }
  return name;
};

/** The definition a `use` names: the kind's own first, then the shared ones. */
const definitionOf = (kind, name, where) => {
  if (kind.definitions?.[name]) return { field: kind.definitions[name], owner: kind };
  if (shared[name]) return { field: shared[name], owner: null };
  return fail(`${where}: uses "${name}", which is not defined`);
};

/** The field a reference's `to` ends at, and the kind that holds it. */
const targetOf = (kind, to, where) => {
  const [document, path] = to.split("#");
  const owner = document ? bySingleton.get(document) : kind;
  if (!owner) fail(`${where}: refers to "${document}", which is no kind's only document`);
  let field = { type: "object", fields: owner.fields };
  for (const segment of path.split(".")) {
    field = resolveUse(owner, field, where).fields?.[segment];
    if (!field) fail(`${where}: "${to}" names nothing`);
  }
  field = resolveUse(owner, field, where);
  if (field.type !== "map" && field.type !== "list") fail(`${where}: "${to}" is not a map or a list`);
  return { owner, entry: field.of, name: `${pascal(owner.kind)}${pascal(path)}Entry` };
};

const resolveUse = (kind, field, where) =>
  field.use ? definitionOf(kind, field.use, where).field : field;

const typeOf = (kind, field, where) => {
  if (field.use) {
    const { field: definition, owner } = definitionOf(kind, field.use, where);
    if (isScalar(definition)) return typeOf(owner ?? kind, definition, where);
    const name = owner ? `${pascal(owner.kind)}${pascal(field.use)}` : `Content${pascal(field.use)}`;
    return declare(name, definition, () => typeOf(owner ?? kind, definition, name));
  }
  switch (field.type) {
    case "text":
    case "template":
    case "key":
    case "id":
    case "recording":
    case "picture":
    case "document":
      return "string";
    case "integer":
      return "number";
    case "boolean":
      return "boolean";
    case "choice":
      if (!Array.isArray(field.of) || field.of.length === 0) fail(`${where}: a choice of nothing`);
      return field.of.map(literal).join(" | ");
    case "list":
      return `readonly ${wrap(typeOf(kind, field.of, `${where}[]`))}[]`;
    case "map":
      return `Readonly<Record<string, ${typeOf(kind, field.of, `${where}{}`)}>>`;
    case "object": {
      const members = Object.entries(field.fields ?? {}).map(([name, member]) => {
        // A member that only uses a definition is described where the definition is declared.
        const described = member.use && isScalar(definitionOf(kind, member.use, where).field)
          ? { ...definitionOf(kind, member.use, where).field, ...member }
          : member;
        const optional = member.required === false ? "?" : "";
        return `${doc(described)}readonly ${name}${optional}: ${typeOf(kind, member, `${where}.${name}`)};`;
      });
      return `{\n${members.join("\n")}\n}`;
    }
    case "ref": {
      if (!field.embed) return "string";
      const target = targetOf(kind, field.to, where);
      let type = declare(target.name, target.entry, () => typeOf(target.owner, target.entry, target.name));
      if (field.pick) type = `Pick<${type}, ${field.pick.map(literal).join(" | ")}>`;
      if (field.require) type = `${type} & Required<Pick<${target.name}, ${field.require.map(literal).join(" | ")}>>`;
      if (field.keyAs) type = `{ readonly ${field.keyAs}: string } & ${type}`;
      return type;
    }
    default:
      return fail(`${where}: unsupported field type ${JSON.stringify(field.type)}`);
  }
};

const declarations = [];
for (const kind of kinds) {
  const body = typeOf(kind, { type: "object", fields: kind.fields }, kind.kind);
  const about = [kind.title, kind.description].filter(Boolean).join(": ");
  declarations.push(`${doc({ title: about })}export interface ${kindType(kind)} ${body}`);
}
// Writing one named type may name another, so this runs until none is left.
const others = [];
while (pending.length > 0) {
  const { name, describe, build } = pending.shift();
  const type = build();
  others.push({
    name,
    text: type.startsWith("{")
      ? `${doc(describe)}export interface ${name} ${type}`
      : `${doc(describe)}export type ${name} = ${type};`,
  });
}
others.sort((a, b) => (a.name < b.name ? -1 : 1));

const activityKinds = kinds.filter((kind) => kind.activity === true);

const source = `// Generated from backend/content/kinds by tools/content-api/generate-kinds.mjs. Do not edit:
// change the kind, and run the generator. The build fails if this drifts.
//
// Each type is a content document as the content API serves it: every embedded reference is
// the entry it names.

${others.map((other) => other.text).join("\n\n")}

${declarations.join("\n\n")}

/** The content of a document of each kind, by the kind's name. */
export interface ContentByKind {
${kinds.map((kind) => `  readonly ${literal(kind.kind)}: ${kindType(kind)};`).join("\n")}
}

/** The name of a kind of content document. */
export type ContentKind = keyof ContentByKind;

/** The kinds whose documents are activities a child can open. */
export type ActivityKind = ${activityKinds.length ? activityKinds.map((kind) => literal(kind.kind)).join(" | ") : "never"};
`;

const prettierEntry = `${root}frontend/node_modules/prettier/index.mjs`;
if (!existsSync(prettierEntry)) fail("run npm ci in frontend/ first: prettier formats the generated file");
const prettier = await import(pathToFileURL(prettierEntry).href);
const formatted = await prettier.format(source, {
  ...(await prettier.resolveConfig(outputPath)),
  filepath: outputPath,
});

const current = existsSync(outputPath) ? readFileSync(outputPath, "utf8") : "";
if (check) {
  if (current !== formatted) {
    fail(
      "frontend/projects/api/src/lib/content-kinds.ts has drifted from backend/content/kinds. " +
        "Run: node tools/content-api/generate-kinds.mjs",
    );
  }
  console.log("content-kinds: the generated types match the kind definitions.");
} else if (current !== formatted) {
  writeFileSync(outputPath, formatted);
  console.log("content-kinds: wrote frontend/projects/api/src/lib/content-kinds.ts");
} else {
  console.log("content-kinds: already up to date.");
}
