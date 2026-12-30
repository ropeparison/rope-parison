import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { RopeResponse } from '@api/types';
import {
  MEASURE_GROUPS,
  MeasureKey,
  axisLabel,
  format,
  fullLabel,
  measure,
  read,
} from '../measures';
import { CompareToggle } from '../parts/compare-toggle';
import { FilterBar } from '../parts/filter-bar';
import { RopeStore } from '../rope-store';
import { niceScale } from '../scale';

const PAD = { top: 12, right: 16, bottom: 28, left: 40 };

@Component({
  selector: 'app-chart',
  imports: [CompareToggle, FilterBar, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="sr">Chart</h1>
    <app-filter-bar class="filterbar" [sortable]="false" [mainRanges]="axisKeys()" />
    <div class="axes">
      @for (axis of axes; track axis.name) {
        <label class="field">
          {{ axis.name }}
          <select (change)="axis.key.set(value($event))">
            @for (group of measureGroups; track group.name) {
              <optgroup [label]="group.name">
                @for (m of group.measures; track m.key) {
                  <option [value]="m.key" [selected]="m.key === axis.key()">{{ label(m) }}</option>
                }
              </optgroup>
            }
          </select>
        </label>
      }
    </div>
    <p class="summary" role="status">
      {{ points().length }} {{ points().length === 1 ? 'rope' : 'ropes' }} shown.
      @if (store.results().length - points().length; as hidden) {
        {{ hidden }} without both values {{ hidden === 1 ? 'is' : 'are' }} left out.
      }
    </p>
    <div class="chartarea">
      <div>
        <p class="axisname">{{ axisLabel(y()) }}</p>
        <div class="plot" #plot>
          <svg
            role="img"
            [attr.aria-label]="
              label(y()) + ' against ' + label(x()) + '. The values are listed below.'
            "
            [attr.width]="width()"
            [attr.height]="height()"
            (click)="pick($event)"
            (pointermove)="hover($event)"
          >
            @for (tick of yTicks(); track tick.value) {
              <line
                class="grid"
                [attr.x1]="pad.left"
                [attr.x2]="width() - pad.right"
                [attr.y1]="tick.at"
                [attr.y2]="tick.at"
              />
              <text [attr.x]="pad.left - 6" [attr.y]="tick.at + 4" text-anchor="end">
                {{ tick.value }}
              </text>
            }
            @for (tick of xTicks(); track tick.value) {
              <text [attr.x]="tick.at" [attr.y]="height() - 8" text-anchor="middle">
                {{ tick.value }}
              </text>
            }
            @for (point of points(); track point.rope.id) {
              <circle [attr.cx]="point.cx" [attr.cy]="point.cy" r="5" />
            }
            @for (point of comparedPoints(); track point.rope.id) {
              <circle class="chosen" [attr.cx]="point.cx" [attr.cy]="point.cy" r="7" />
            }
            @if (active(); as spot) {
              <circle class="ring" [attr.cx]="spot.cx" [attr.cy]="spot.cy" r="11" />
            }
          </svg>
        </div>
        <p class="axisname end">{{ axisLabel(x()) }}</p>
        @if (comparedPoints().length) {
          <p class="summary legend">
            <span class="dot"></span> Rope <span class="dot chosen"></span> In your comparison
          </p>
        }
      </div>
      <section class="picked" aria-live="polite">
        @if (active(); as spot) {
          <p class="summary">{{ show(x(), spot.x) }} and {{ show(y(), spot.y) }}</p>
          <ul>
            @for (rope of spot.ropes; track rope.id) {
              <li>
                <a [routerLink]="['/rope', rope.id]">
                  <span class="quiet">{{ rope.brand.name }}</span> {{ rope.values.name }}
                </a>
                <app-compare-toggle [rope]="rope" />
              </li>
            }
          </ul>
        } @else if (points().length) {
          <p class="summary">Choose a point to see the rope.</p>
        } @else {
          <p class="summary">No ropes have both values. Try other measurements or fewer filters.</p>
        }
      </section>
    </div>
    <details>
      <summary>Show values as a table</summary>
      <table class="values">
        <thead>
          <tr>
            <th scope="col">Rope</th>
            <th scope="col">{{ axisLabel(x()) }}</th>
            <th scope="col">{{ axisLabel(y()) }}</th>
          </tr>
        </thead>
        <tbody>
          @for (point of points(); track point.rope.id) {
            <tr>
              <th scope="row">{{ point.rope.brand.name }} {{ point.rope.values.name }}</th>
              <td>{{ show(x(), point.x) }}</td>
              <td>{{ show(y(), point.y) }}</td>
            </tr>
          }
        </tbody>
      </table>
    </details>
  `,
})
export class Chart {
  protected readonly store = inject(RopeStore);
  protected readonly measureGroups = MEASURE_GROUPS;
  protected readonly label = fullLabel;
  protected readonly show = format;
  protected readonly axisLabel = axisLabel;
  protected readonly pad = PAD;
  protected readonly axes = [
    { name: 'Across', key: this.store.chartX },
    { name: 'Up', key: this.store.chartY },
  ];
  protected readonly axisKeys = computed(() => [this.store.chartX(), this.store.chartY()]);
  protected readonly x = computed(() => measure(this.store.chartX()));
  protected readonly y = computed(() => measure(this.store.chartY()));
  protected readonly width = signal(340);
  protected readonly height = computed(() => Math.round(Math.min(460, this.width() * 0.85)));
  private readonly pickedId = signal<number | null>(null);
  private readonly plot = viewChild.required<ElementRef<HTMLElement>>('plot');

  private readonly data = computed(() =>
    this.store.results().flatMap((rope) => {
      const x = read(rope, this.x());
      const y = read(rope, this.y());
      return x === null || y === null ? [] : [{ rope, x, y }];
    }),
  );
  private readonly xScale = computed(() =>
    niceScale(
      this.data().map((d) => d.x),
      5,
    ),
  );
  private readonly yScale = computed(() =>
    niceScale(
      this.data().map((d) => d.y),
      5,
    ),
  );
  protected readonly xTicks = computed(() =>
    this.xScale().ticks.map((value) => ({ value, at: this.across(value) })),
  );
  protected readonly yTicks = computed(() =>
    this.yScale().ticks.map((value) => ({ value, at: this.up(value) })),
  );
  protected readonly points = computed(() =>
    this.data().map((d) => ({ ...d, cx: this.across(d.x), cy: this.up(d.y) })),
  );
  protected readonly comparedPoints = computed(() =>
    this.points().filter((point) => this.store.compareIds().includes(point.rope.id)),
  );
  /** Many ropes share the same rounded values, so one spot can hold several. */
  protected readonly active = computed(() => {
    const points = this.points();
    const picked = points.find((point) => point.rope.id === this.pickedId());
    if (!picked) return null;
    const ropes: RopeResponse[] = points
      .filter((point) => point.x === picked.x && point.y === picked.y)
      .map((point) => point.rope);
    return { ...picked, ropes };
  });

  constructor() {
    const destroy = inject(DestroyRef);
    afterNextRender(() => {
      const element = this.plot().nativeElement;
      const observer = new ResizeObserver(() => this.width.set(element.clientWidth));
      observer.observe(element);
      destroy.onDestroy(() => observer.disconnect());
    });
  }

  protected value(event: Event): MeasureKey {
    return (event.target as HTMLSelectElement).value as MeasureKey;
  }

  protected hover(event: PointerEvent): void {
    if (event.pointerType === 'mouse') this.pick(event, 16);
  }

  protected pick(event: MouseEvent, reach = 32): void {
    const box = (event.currentTarget as Element).getBoundingClientRect();
    let best = reach;
    for (const point of this.points()) {
      const distance = Math.hypot(
        point.cx - (event.clientX - box.left),
        point.cy - (event.clientY - box.top),
      );
      if (distance < best) {
        best = distance;
        this.pickedId.set(point.rope.id);
      }
    }
  }

  private across(value: number): number {
    const { min, max } = this.xScale();
    return PAD.left + ((value - min) / (max - min)) * (this.width() - PAD.left - PAD.right);
  }

  private up(value: number): number {
    const { min, max } = this.yScale();
    const span = this.height() - PAD.top - PAD.bottom;
    return PAD.top + (1 - (value - min) / (max - min)) * span;
  }
}
