import { InjectionToken } from '@angular/core';
import type { ActivityKind, ContentByKind, ContentKind } from './content-kinds';

/**
 * Why a piece of content cannot be given. A screen branches on the code and never shows a
 * child an error message (L2-046 #2): it offers one large way back to Home.
 *
 * - `not-found`: the published release holds no document with that id.
 * - `unavailable`: the content cannot be reached just now (offline, or the service answers 503).
 * - `damaged`: what came back is not what its kind says it is, and counts as absent.
 */
export type ContentRefusal = 'not-found' | 'unavailable' | 'damaged';

/** Content, or the reason there is none. */
export type ContentRead<T> =
  | { readonly content: T; readonly refused?: never }
  | { readonly refused: ContentRefusal; readonly content?: never };

/** The pictures and recordings a document names, to have ready before its first round. */
export interface ContentAssets {
  readonly pictures: readonly string[];
  readonly recordings: readonly string[];
}

/** A number Pibbo can say: its word and its recording, and the dance's beat. */
export interface SpokenNumber {
  readonly word: string;
  readonly recording: string;
  readonly beat?: string;
}

/** A document as served: its content in its kind's shape, the numbers it says and its files. */
export interface ServedDocument<K extends ContentKind> extends ContentAssets {
  readonly id: string;
  readonly kind: K;
  readonly content: ContentByKind[K];
  /** Every number the document can say, by numeral. */
  readonly numbers?: Readonly<Record<string, SpokenNumber>>;
}

/** What the manifest lists: the release, and each document and file with its tag. */
export interface ContentIndex {
  readonly contentVersion: string;
  readonly documents: readonly {
    readonly id: string;
    readonly kind: string;
    readonly eTag: string;
  }[];
  readonly assets: readonly {
    readonly path: string;
    readonly hash: string;
    readonly size: number;
    readonly type: string;
  }[];
}

/**
 * Where the frontend reads its content (ADR 0036 #13). An adapter in the app fetches it from
 * Pibbo's own origin, checks it against its kind before use and counts a damaged one as absent.
 * Reads never reject: every failure is a refusal code.
 */
export interface ContentSource {
  /** The index of the published release. */
  manifest(): Promise<ContentRead<ContentIndex>>;
  /** One activity, expected to be of `kind`; anything else is `damaged`. */
  activity<K extends ActivityKind>(id: string, kind: K): Promise<ContentRead<ServedDocument<K>>>;
  /** Any other document (the catalogue, the interface text, the lexicon…), expected of `kind`. */
  document<K extends ContentKind>(id: string, kind: K): Promise<ContentRead<ServedDocument<K>>>;
}

export const CONTENT_SOURCE = new InjectionToken<ContentSource>('CONTENT_SOURCE');
