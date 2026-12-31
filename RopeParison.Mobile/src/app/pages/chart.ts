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
import type { ApiCategory, RopeResponse } from '@api/types';
import {
  CATEGORIES,
  MEASURE_GROUPS,
  MeasureKey,
  axisLabel,
  categoryLabel,
  format,
  fullLabel,
  measure,
  read,
} from '../measures';
import { syncAddress } from '../link';
import { PickToggle } from '../parts/pick-toggle';
import { FilterBar } from '../parts/filter-bar';
import { RopeSymbols } from '../parts/rope-symbols';
import { RopeStore } from '../rope-store';
import { niceScale } from '../scale';

/** Common categories first, so that the rarer ones are drawn on top of them. */
const DRAW_ORDER: readonly ApiCategory[] = ['single', 'halfTwin', 'triple', 'half', 'twin'];
const PAD = { top: 12, right: 16, bottom: 28, left: 40 };

@Component({
  selector: 'app-chart',
  imports: [PickToggle, FilterBar, RopeSymbols, RouterLink],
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
    <div class="charthead">
      <p class="summary" role="status">
        {{ points().length }} {{ points().length === 1 ? 'rope' : 'ropes' }} shown.
        @if (shown().length - points().length; as hidden) {
          {{ hidden }} without both values {{ hidden === 1 ? 'is' : 'are' }} left out.
        }
        @if (filteredOut(); as hidden) {
          The filters hide {{ hidden }} of your picks.
          <button type="button" class="link" (click)="store.clearFilters()">Clear filters</button>
        }
      </p>
      <label
        class="check"
        [title]="store.picks().length ? '' : 'Pick ropes in the list or on the chart first'"
      >
        <input
          type="checkbox"
          [checked]="store.onlyPicks()"
          [disabled]="!store.picks().length"
          (change)="store.onlyPicks.set(!store.onlyPicks())"
        />
        <span>
          Only my picks <span class="quiet">({{ store.picks().length }})</span>
        </span>
      </label>
    </div>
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
            @for (point of drawn(); track point.rope.id) {
              <g
                [class]="'point ' + point.rope.values.category"
                [class.chosen]="point.mine"
                [attr.transform]="
                  'translate(' +
                  point.cx +
                  ' ' +
                  point.cy +
                  ')' +
                  (point.mine ? ' scale(1.25)' : '')
                "
              >
                @if (point.rope.values.category === 'triple') {
                  <path
                    class="edge"
                    [attr.d]="point.mine ? 'M0-9L7.8 4.5H-7.8Z' : 'M0-8L6.9 4H-6.9Z'"
                  />
                } @else {
                  <circle class="edge" [attr.r]="point.mine ? 6 : 5.5" />
                  @if (point.rope.values.category === 'halfTwin') {
                    <path class="oftwin" d="M0-5A5 5 0 0 1 0 5Z" />
                  }
                }
              </g>
            }
            @if (active(); as spot) {
              <circle class="ring" [attr.cx]="spot.cx" [attr.cy]="spot.cy" r="12" />
            }
          </svg>
        </div>
        <p class="axisname end">{{ axisLabel(x()) }}</p>
        <ul class="summary legend" aria-label="Colours">
          @for (category of shownCategories(); track category.code) {
            <li>
              <span [class]="'dot ' + category.code"></span>
              <app-rope-symbols [category]="category.code" /> {{ category.label }}
            </li>
          }
          @if (outlines()) {
            <li><span class="dot chosen"></span> Your picks</li>
          }
        </ul>
      </div>
      <section class="picked" aria-live="polite">
        @if (active(); as spot) {
          <p class="summary">{{ show(x(), spot.x) }} and {{ show(y(), spot.y) }}</p>
          <ul>
            @for (rope of spot.ropes; track rope.id) {
              <li>
                <a [routerLink]="['/rope', rope.id]">
                  <span class="quiet">
                    {{ rope.brand.name }} ·
                    <span [class]="'dot ' + rope.values.category"></span>
                    {{ categoryLabel(rope.values.category) }}
                  </span>
                  {{ rope.values.name }}
                </a>
                <app-pick-toggle [rope]="rope" />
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
              <th scope="row">
                {{ point.rope.brand.name }} {{ point.rope.values.name }}
                <span class="quiet">{{ categoryLabel(point.rope.values.category) }}</span>
              </th>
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
  protected readonly categoryLabel = categoryLabel;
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

  protected readonly shown = computed(() => {
    const ropes = this.store.results();
    const picks = this.store.picks();
    return this.store.onlyPicks() ? ropes.filter((rope) => picks.includes(rope.id)) : ropes;
  });
  protected readonly filteredOut = computed(() =>
    this.store.onlyPicks() ? this.store.pickedRopes().length - this.shown().length : 0,
  );
  private readonly data = computed(() =>
    this.shown().flatMap((rope) => {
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
  protected readonly outlines = computed(() =>
    this.points().some((point) => this.outlined(point.rope)),
  );
  protected readonly drawn = computed(() => {
    const layer = (point: { mine: boolean; rope: RopeResponse }) =>
      (point.mine ? 10 : 0) + DRAW_ORDER.indexOf(point.rope.values.category);
    return this.points()
      .map((point) => ({ ...point, mine: this.outlined(point.rope) }))
      .sort((a, b) => layer(a) - layer(b));
  });
  protected readonly shownCategories = computed(() =>
    CATEGORIES.filter(({ code }) => this.points().some((p) => p.rope.values.category === code)),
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
    syncAddress('chart');
    const destroy = inject(DestroyRef);
    afterNextRender(() => {
      const element = this.plot().nativeElement;
      const observer = new ResizeObserver(() => this.width.set(element.clientWidth));
      observer.observe(element);
      destroy.onDestroy(() => observer.disconnect());
    });
  }

  /** Picks stand out from the rest, so there is no need when only picks are shown. */
  private outlined(rope: RopeResponse): boolean {
    return !this.store.onlyPicks() && this.store.picks().includes(rope.id);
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
