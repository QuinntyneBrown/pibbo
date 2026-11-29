/** A group of activities of one kind, shown together on Home. */
export type GroupId = 'count' | 'read';

/** A group as Home shows it: a picture, a name and the recording that speaks it. */
export interface ActivityGroup {
  readonly id: GroupId;
  /** The name shown and spoken on its tab, e.g. "Counting". */
  readonly name: string;
  /** The picture: a short glyph drawn in the reading face. */
  readonly glyph: string;
  /** The recording of the name, a path on Pibbo's own origin. */
  readonly recording: string;
}

/**
 * A heading on Home: a named set of one group's activities, a picture and a name spoken when
 * touched. One heading's activities show at a time (L2-043 #5, ADR 0044). Content, not a rule.
 */
export interface ActivityHeading {
  readonly id: string;
  readonly group: GroupId;
  /** The name shown and spoken, e.g. "Sounds into words". */
  readonly name: string;
  /** The picture: a short glyph drawn in the reading face. */
  readonly glyph: string;
  readonly recording: string;
}

/** An activity a child can open from Home. */
export interface Activity {
  readonly id: string;
  readonly group: GroupId;
  /** The id of the heading it is listed under on Home (ADR 0044). */
  readonly heading: string;
  readonly name: string;
  readonly glyph: string;
  readonly recording: string;
  /** The lazy route the activity opens, e.g. "/count/toys". */
  readonly path: string;
}

/** Everything Home offers: its groups, their headings in order, and the activities that exist. */
export interface ActivityCatalogue {
  readonly groups: readonly ActivityGroup[];
  readonly headings: readonly ActivityHeading[];
  readonly activities: readonly Activity[];
}
