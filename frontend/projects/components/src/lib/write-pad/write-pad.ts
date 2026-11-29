import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import type { PadPoint, Stroke, WritePadSpace } from '@pibbo/api';
import { Tap } from '../tap/tap';
import { PALM_SIZE_PX } from '../tap/tap-rule';

/** A point closer than this to the last one adds nothing to a stroke, in pad units. */
const MIN_STEP = 1.5;

/** A stroke as an SVG path: a dot when it has one point. */
function pathOf(stroke: Stroke): string {
  const [first, ...rest] = stroke;
  if (!first) return '';
  const start = `M${first.x.toFixed(1)} ${first.y.toFixed(1)}`;
  if (rest.length === 0) return `${start} l0 0`;
  return start + rest.map((p) => ` L${p.x.toFixed(1)} ${p.y.toFixed(1)}`).join('');
}

/**
 * The write pad (`.write-pad`, docs/mocks/pages/count-and-write): a baseline, the numeral
 * dotted and the child's strokes, in the pad's own 200 x 120 units (ADR 0045). It follows one
 * pointer at a time, so a second finger draws nothing, and a contact wider than a fingertip
 * (a palm) draws nothing either. The stroke being drawn is its own state; `stroked` hands it
 * over when the finger lifts. Below the pad: the number keys button and, once there are
 * strokes, the Clear pill. `idle` dims it while the child counts.
 */
@Component({
  selector: 'pb-write-pad',
  imports: [Tap],
  templateUrl: './write-pad.html',
  styleUrl: './write-pad.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WritePad {
  /** The pad's own space: strokes and the outline are in its units. */
  readonly space = input.required<WritePadSpace>();
  /** The numeral to write, for the pad's name. */
  readonly numeral = input.required<number>();
  /** The numeral's outline, drawn dotted. */
  readonly outline = input.required<readonly Stroke[]>();
  /** The strokes written so far. */
  readonly strokes = input<readonly Stroke[]>([]);
  /** Dimmed and still while the child counts. */
  readonly idle = input(false);
  /** Takes no strokes, once the round is done. */
  readonly locked = input(false);
  /** Pibbo's numeral drawn over the dots: the modelled answer. */
  readonly model = input(false);

  /** A finished stroke. */
  readonly stroked = output<Stroke>();
  readonly cleared = output<void>();
  /** The number keys were asked for. */
  readonly keys = output<void>();

  protected readonly guide = computed(() => this.outline().map(pathOf).join(' '));
  protected readonly inks = computed(() => this.strokes().map(pathOf));
  protected readonly label = computed(() => {
    if (this.model()) return `${this.numeral()}, written by Pibbo`;
    const n = this.strokes().length;
    const base = `Write ${this.numeral()} here`;
    return n === 0 ? base : `${base}, ${n} ${n === 1 ? 'stroke' : 'strokes'}`;
  });

  /** The stroke being drawn and the pointer drawing it. */
  protected readonly drawing = signal<readonly PadPoint[] | null>(null);
  protected readonly drawingPath = computed(() => {
    const points = this.drawing();
    return points ? pathOf(points) : '';
  });
  private pointer: number | null = null;

  protected down(event: PointerEvent): void {
    if (this.idle() || this.locked() || this.pointer !== null || this.isPalm(event)) return;
    const surface = event.currentTarget as SVGSVGElement;
    surface.setPointerCapture?.(event.pointerId);
    this.pointer = event.pointerId;
    this.drawing.set([this.at(event, surface)]);
    event.preventDefault();
  }

  protected move(event: PointerEvent): void {
    if (event.pointerId !== this.pointer) return;
    if (this.isPalm(event)) {
      this.end();
      return;
    }
    const points = this.drawing() ?? [];
    const point = this.at(event, event.currentTarget as SVGSVGElement);
    const last = points[points.length - 1];
    if (last && Math.hypot(point.x - last.x, point.y - last.y) < MIN_STEP) return;
    this.drawing.set([...points, point]);
  }

  protected up(event: PointerEvent): void {
    if (event.pointerId !== this.pointer) return;
    const stroke = this.drawing();
    this.end();
    if (stroke && stroke.length > 0) this.stroked.emit(stroke);
  }

  protected cancel(event: PointerEvent): void {
    if (event.pointerId === this.pointer) this.end();
  }

  private end(): void {
    this.pointer = null;
    this.drawing.set(null);
  }

  private isPalm(event: PointerEvent): boolean {
    return event.width > PALM_SIZE_PX || event.height > PALM_SIZE_PX;
  }

  /** Where the pointer is, in pad units: the surface stretches the pad to its box. */
  private at(event: PointerEvent, surface: SVGSVGElement): PadPoint {
    const box = surface.getBoundingClientRect();
    const { width, height } = this.space();
    const x = ((event.clientX - box.left) / box.width) * width;
    const y = ((event.clientY - box.top) / box.height) * height;
    return {
      x: Math.round(Math.min(width, Math.max(0, x)) * 10) / 10,
      y: Math.round(Math.min(height, Math.max(0, y)) * 10) / 10,
    };
  }
}
