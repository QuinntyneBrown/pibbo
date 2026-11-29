import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  DOCUMENT,
  inject,
  input,
  linkedSignal,
  type OnInit,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { BrowserChildNameStore } from '../../browser/browser-child-name-store';
import {
  AUDIO_PLAYER,
  CHILD_NAME_STORE,
  PROGRESS_STORE,
  type Activity,
  type ActivityGroup,
  type ActivityHeading,
  type Lesson,
} from '@pibbo/api';
import {
  ActivityGrid,
  CheckCard,
  ChildPill,
  GroupSwitch,
  GrownUpEntry,
  HeadingSwitch,
  LessonCard,
  StarPill,
  Wordmark,
} from '@pibbo/components';
import {
  ACTIVITY_CATALOGUE,
  activitiesUnder,
  addActivities,
  CHECK_GAME_CARD,
  earnGameStar,
  groupById,
  headingById,
  headingOf,
  headingsFor,
  LESSON_LINES,
  LESSONS,
  lessonById,
  lessonKey,
  lessonProgress,
  lessonSteps,
  nameInitial,
  PRACTISED_KEY,
  readStars,
  starTotal,
  STARS_KEY,
} from '@pibbo/domain';

/**
 * Home (docs/mocks/pages/home, L2-024, L2-043): the child chooses a group, Counting or Reading,
 * then a heading and an activity, or the group's lesson. Each touch speaks its choice; the first
 * touch is what unlocks sound in the browser. The chosen group and heading are kept in the URL
 * (`?group=&heading=`); coming back from an activity presses the heading that holds it.
 */
@Component({
  selector: 'pb-home',
  imports: [
    Wordmark,
    ChildPill,
    StarPill,
    CheckCard,
    GroupSwitch,
    LessonCard,
    HeadingSwitch,
    ActivityGrid,
    GrownUpEntry,
  ],
  templateUrl: './home.html',
  styleUrl: './home.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // The child's name is read here only, so its store is not in the initial bundle (ADR 0041).
  providers: [{ provide: CHILD_NAME_STORE, useClass: BrowserChildNameStore }],
})
export class Home implements OnInit {
  private readonly audio = inject(AUDIO_PLAYER);
  private readonly router = inject(Router);
  private readonly progress = inject(PROGRESS_STORE);

  /** The `group` query parameter; anything that is not a group means none is chosen. */
  readonly group = input<unknown>();
  /** The `heading` query parameter; anything that is not one of the group's means its first. */
  readonly heading = input<unknown>();
  /** `?finished=<path>`: the activity at that path has just ended its last round (L2-042 #1). */
  readonly finished = input<unknown>();

  /** The name a grown-up set, checked; none means no child pill (L2-041 #4, #6). */
  protected readonly child = childPill(inject(CHILD_NAME_STORE).read());
  protected readonly catalogue = ACTIVITY_CATALOGUE;
  protected readonly checkGame = CHECK_GAME_CARD;
  /** The ids stars are kept for: every game, and every lesson. */
  private readonly starIds = {
    games: this.catalogue.activities.map((a) => a.id),
    lessons: LESSONS.map((l) => l.id),
  };
  /** The stars kept on this device, checked: a damaged value is none (L2-042 #7). */
  protected readonly stars = signal(this.readStars());
  protected readonly starTotal = computed(() => starTotal(this.stars()));
  /** The chosen group's guided lesson, shown as its lesson card (L2-043, ADR 0044). */
  protected readonly lesson = computed(() => lessonById(LESSONS, this.chosen()?.id));
  /** What the lesson card shows: its greeting, steps done and Start or Keep going. */
  protected readonly lessonCard = computed(() => {
    const lesson = this.lesson();
    if (!lesson) return null;
    const { steps } = lessonSteps(lesson, this.catalogue);
    const { done, total } = lessonProgress(this.progress.read(lessonKey(lesson)), steps);
    const today = LESSON_LINES.today.text;
    return {
      lesson,
      greeting: this.child ? `Hi ${this.child.name}! ${today}` : today,
      done,
      total,
      action: done === 0 ? LESSON_LINES.start : LESSON_LINES.keepGoing,
    };
  });
  protected readonly chosen = linkedSignal(() => groupById(this.catalogue, this.group()));
  protected readonly headings = computed(() =>
    headingsFor(this.catalogue, this.chosen()?.id ?? null),
  );
  /**
   * The pressed heading (L2-043 #5, #6): the one named in the address, else the one holding the
   * activity the child has just come back from, else the group's first.
   */
  protected readonly chosenHeading = linkedSignal<ActivityHeading | null>(() => {
    const group = this.chosen()?.id ?? null;
    const back = headingOf(this.catalogue, this.finished() ?? this.cameFrom);
    return (
      headingById(this.catalogue, group, this.heading()) ??
      (back?.group === group ? back : null) ??
      this.headings()[0] ??
      null
    );
  });
  protected readonly shown = computed(() => activitiesUnder(this.catalogue, this.chosenHeading()));

  /**
   * Activities whose code could not load (offline, never opened): greyed until the device is
   * online again (L2-033, ADR 0032). Nothing about them is kept.
   */
  protected readonly unavailable = signal<ReadonlySet<string>>(new Set());

  /** Once an activity is opening, every further touch is ignored (L2-035). */
  private opening = false;

  /**
   * Where the router was before Home: the activity the child has just left, if any. Home is made
   * while its own navigation is under way, so the last one that succeeded is the one before.
   */
  private readonly cameFrom = this.router.lastSuccessfulNavigation()?.finalUrl?.toString();

  constructor() {
    const window = inject(DOCUMENT).defaultView;
    const online = () => this.unavailable.set(new Set());
    window?.addEventListener('online', online);
    inject(DestroyRef).onDestroy(() => window?.removeEventListener('online', online));
  }

  ngOnInit(): void {
    this.earnStar();
  }

  /**
   * Back from an activity's last round: it earns one star, up to three (ADR 0043). The address
   * is then replaced without `finished`, so a reload never earns it twice.
   */
  private earnStar(): void {
    const finished = this.finished();
    if (finished === undefined) return;
    const activity = this.catalogue.activities.find((a) => a.path === finished);
    if (activity) {
      const { games, lessons } = this.starIds;
      const kept = earnGameStar(this.progress.read(STARS_KEY), activity.id, games, lessons);
      this.progress.write(STARS_KEY, kept);
      this.stars.set(this.readStars());
    }
    void this.router.navigate([], {
      queryParams: { finished: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  private readStars() {
    const { games, lessons } = this.starIds;
    return readStars(this.progress.read(STARS_KEY), games, lessons);
  }

  protected chooseGroup(group: ActivityGroup): void {
    if (this.opening) return;
    void this.audio.play(group.recording);
    this.chosen.set(group);
    this.chosenHeading.set(this.headings()[0] ?? null);
    void this.router.navigate([], { queryParams: { group: group.id }, replaceUrl: true });
  }

  /** A heading: its name is spoken and its games shown (L2-043 #5). */
  protected chooseHeading(heading: ActivityHeading): void {
    if (this.opening) return;
    void this.audio.play(heading.recording);
    this.chosenHeading.set(heading);
    void this.router.navigate([], {
      queryParams: { group: heading.group, heading: heading.id },
      replaceUrl: true,
    });
  }

  protected openActivity(activity: Activity): void {
    if (this.opening || this.unavailable().has(activity.id)) return;
    this.practise(activity.id);
    this.open(activity, () => this.unavailable.update((ids) => new Set([...ids, activity.id])));
  }

  /** The greeting and title: "Today's lesson", then the title; the name is never said. */
  protected async hearLesson(lesson: Lesson): Promise<void> {
    if (this.opening) return;
    if ((await this.audio.play(LESSON_LINES.today.recording)) === 'stopped') return;
    if (!this.opening) void this.audio.play(lesson.recording);
  }

  /** Start or Keep going: its word is spoken and the lesson opens where the child left off. */
  protected openLesson(lesson: Lesson, line: { recording: string }): void {
    if (this.opening) return;
    this.opening = true;
    void this.audio.play(line.recording);
    void this.router.navigate(['/lesson', lesson.id]).then(
      (opened) => (this.opening = opened),
      () => (this.opening = false),
    );
  }

  /** The grown-up entry: the grown-up screen opens at its gate, remembering Home's address. */
  protected openGate(): void {
    if (this.opening) return;
    void this.router.navigate(['/grown-up'], { state: { from: this.router.url } });
  }

  protected openCheckGame(): void {
    this.open(this.checkGame);
  }

  /** An activity opened from Home is practised: its id, and nothing else, is kept (ADR 0027). */
  private practise(activity: string): void {
    const known = this.catalogue.activities.map((a) => a.id);
    const kept = this.progress.read(PRACTISED_KEY);
    this.progress.write(PRACTISED_KEY, addActivities(kept, [activity], known));
  }

  /** `failed` runs when the activity's code cannot load, as when offline and never opened. */
  private open(
    { recording, path }: Pick<Activity, 'recording' | 'path'>,
    failed: () => void = () => undefined,
  ): void {
    if (this.opening) return;
    this.opening = true;
    void this.audio.play(recording);
    void this.router.navigateByUrl(path).then(
      (opened) => (this.opening = opened),
      () => {
        this.opening = false;
        failed();
      },
    );
  }
}

/** The child pill's name and initial, or none. */
function childPill(name: string | null): { name: string; initial: string } | null {
  return name === null ? null : { name, initial: nameInitial(name) };
}
