// Generated from backend/openapi/v1.json by tools/content-api/generate-client.mjs. Do not edit:
// change the API, publish its contract, and run the generator. The build fails if this drifts.

/** An activity: its catalogue entry, its kind and all of its content, and every file it names. */
export interface ActivityResponse {
  readonly id: string;
  /** The activity's kind, which says what its content holds and which screen plays it. */
  readonly kind: string;
  /** The id of the group Home shows it in. */
  readonly group?: null | string;
  /** The name, shown and given as the text alternative. */
  readonly name?: null | string;
  /** The short picture-like text drawn on its card. */
  readonly glyph?: null | string;
  /** The path of the recording that speaks the name. Home plays it, so the catalogue document lists it, not `recordings`. */
  readonly recording?: null | string;
  /** The screen it opens. */
  readonly path?: null | string;
  /** The activity's content: every word, sound, number, line and limit its rounds use. Matches the kind's definition. */
  readonly content: Readonly<Record<string, unknown>>;
  /** Every number the activity can say, by numeral. */
  readonly numbers?: null | Readonly<Record<string, SpokenNumberResponse>>;
  /** The paths of the pictures to have ready before its first round. */
  readonly pictures: readonly string[];
  /** The paths of the recordings to have ready before its first round: every recording its content and numbers name. */
  readonly recordings: readonly string[];
}

/** A picture or recording: its path, the hash of its bytes (also its ETag), its size and type. */
export interface AssetSummaryResponse {
  readonly path: string;
  /** SHA-256 of the bytes, in hex. The file is served with it as its ETag. */
  readonly hash: string;
  /** Size in bytes. */
  readonly size: number | string;
  /** The content type. */
  readonly type: string;
}

/** A document: its kind and its content with every embedded reference filled in, and every file it names. */
export interface DocumentResponse {
  readonly id: string;
  /** The document's kind, which says what its content holds. */
  readonly kind: string;
  /** The document's content. Matches the kind's definition. */
  readonly content: Readonly<Record<string, unknown>>;
  /** Every number the document can say, by numeral. */
  readonly numbers?: null | Readonly<Record<string, SpokenNumberResponse>>;
  /** The paths of the pictures to have ready before its first round. */
  readonly pictures: readonly string[];
  /** The paths of the recordings to have ready before its first round. */
  readonly recordings: readonly string[];
}

export interface HttpValidationProblemDetails {
  readonly type?: null | string;
  readonly title?: null | string;
  readonly status?: null | number | string;
  readonly detail?: null | string;
  readonly instance?: null | string;
  readonly errors?: Readonly<Record<string, readonly string[]>>;
}

/** A lesson: the activities a child meets in it, in order. */
export interface LessonResponse {
  readonly id: string;
  /** The small line above the title. */
  readonly kicker: string;
  readonly title: string;
  /** The path of the recording that speaks the title. */
  readonly recording: string;
  /** The ids of its activities, in order. */
  readonly activities: readonly string[];
}

/** An activity as the manifest lists it. */
export interface ManifestActivityResponse {
  /** The activity's id: GET /api/v1/activities/{id} returns it. */
  readonly id: string;
  /** The activity's kind. */
  readonly kind: string;
  /** The id of the group Home shows it in, from the catalogue. */
  readonly group?: null | string;
  /** The name, shown and given as the text alternative, from the catalogue. */
  readonly name?: null | string;
  /** The ETag GET /api/v1/activities/{id} answers with. */
  readonly eTag: string;
}

/** A document as the manifest lists it. */
export interface ManifestDocumentResponse {
  /** The document's id: GET /api/v1/documents/{id} returns it. */
  readonly id: string;
  readonly kind: string;
  /** The ETag GET /api/v1/documents/{id} answers with. */
  readonly eTag: string;
}

/** A lesson as the manifest lists it. */
export interface ManifestLessonResponse {
  /** The lesson's id: GET /api/v1/lessons/{id} returns it. */
  readonly id: string;
  readonly title: string;
}

/** The index of the release now served: every activity, lesson, document and file, each with what tells a client it changed. */
export interface ManifestResponse {
  /** The release number, as text ("3"); "draft" in a preview. */
  readonly contentVersion: string;
  /** When the release was published. Absent in a preview. */
  readonly publishedAt?: null | string;
  /** The activities, in the order Home offers them. */
  readonly activities: readonly ManifestActivityResponse[];
  /** The lessons, in order. */
  readonly lessons: readonly ManifestLessonResponse[];
  /** Every document, by id. */
  readonly documents: readonly ManifestDocumentResponse[];
  /** Every picture and recording, by path. */
  readonly assets: readonly AssetSummaryResponse[];
}

export interface ProblemDetails {
  readonly type?: null | string;
  readonly title?: null | string;
  readonly status?: null | number | string;
  readonly detail?: null | string;
  readonly instance?: null | string;
}

/** A number a document can say, so no path of a recording is built in code. */
export interface SpokenNumberResponse {
  /** The number in words. */
  readonly word: string;
  /** The path of the recording that says it. */
  readonly recording: string;
  /** The path of the recording that says it over one beat of the dance, when there is one. */
  readonly beat?: null | string;
}

/** The path of each operation of the content API, version v1. */
export const contentApiPaths = {
  /** The index of the release now served. */
  getManifest: (): string => `/api/v1/content/manifest`,
  /** One activity, with all of its content and every file it names. */
  getActivity: (id: string): string => `/api/v1/activities/${encodeURIComponent(id)}`,
  /** One lesson. */
  getLesson: (id: string): string => `/api/v1/lessons/${encodeURIComponent(id)}`,
  /** Any published document: the catalogue, the interface text, the lessons, the numbers, the words and sounds. */
  getDocument: (id: string): string => `/api/v1/documents/${encodeURIComponent(id)}`,
} as const;

/** What each operation answers with 200. */
export interface ContentApiResponses {
  readonly getManifest: ManifestResponse;
  readonly getActivity: ActivityResponse;
  readonly getLesson: LessonResponse;
  readonly getDocument: DocumentResponse;
}
