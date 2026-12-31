import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  input,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { RopeResponse } from '@api/types';
import { ColumnKey } from '../columns';
import { MEASURE_BY_KEY, Measure, categoryLabel, read, rounded, shortTest } from '../measures';
import { PICK_LIMIT, RopeStore } from '../rope-store';
import { NO_FILTERS } from '../selection';
import { RopeSymbols } from './rope-symbols';

interface Column {
  readonly key: ColumnKey | 'name';
  readonly label: string;
  /** The unit and test, one part to a line. */
  readonly notes: readonly string[];
  readonly measure?: Measure;
  /** The same number of decimals all the way down, so that the digits line up. */
  readonly digits: Intl.NumberFormatOptions;
}

/** Every rope in one table, for screens wide enough to scan it. */
@Component({
  selector: 'app-rope-table',
  imports: [RopeSymbols, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="tablebox" #box role="region" aria-label="Ropes table" tabindex="0">
      <table class="ropes">
        <thead>
          <tr>
            @for (column of columns(); track column.key) {
              <th scope="col" [class.number]="column.measure" [attr.aria-sort]="order(column.key)">
                <button type="button" (click)="sort(column.key)">
                  <span>
                    {{ column.label }}
                    <i aria-hidden="true">{{ arrow(column.key) }}</i>
                  </span>
                  @for (note of column.notes; track $index) {
                    <span class="quiet">{{ note }}</span>
                  }
                </button>
              </th>
            }
          </tr>
        </thead>
        <tbody>
          @for (rope of store.results(); track rope.id) {
            <tr [class.chosen]="chosen(rope)">
              @for (column of columns(); track column.key) {
                @switch (column.key) {
                  @case ('name') {
                    <th scope="row">
                      <span class="ropename">
                        <label [title]="blocked(rope) ? full : 'Pick'">
                          <input
                            type="checkbox"
                            [attr.aria-label]="'Pick ' + rope.brand.name + ' ' + rope.values.name"
                            [checked]="chosen(rope)"
                            [disabled]="blocked(rope)"
                            (change)="store.togglePick(rope.id)"
                          />
                        </label>
                        <a [routerLink]="['/rope', rope.id]">{{ rope.values.name }}</a>
                      </span>
                    </th>
                  }
                  @case ('brand') {
                    <td>{{ rope.brand.name }}</td>
                  }
                  @case ('category') {
                    <td class="category">
                      <app-rope-symbols [category]="rope.values.category" />
                      {{ category(rope.values.category) }}
                    </td>
                  }
                  @default {
                    <td class="number">{{ show(rope, column) }}</td>
                  }
                }
              }
            </tr>
          } @empty {
            <tr>
              <td class="message" [attr.colspan]="columns().length">
                No ropes match. Try removing a filter.
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class RopeTable {
  protected readonly store = inject(RopeStore);
  protected readonly category = categoryLabel;
  protected readonly full = `You can pick ${PICK_LIMIT} ropes. Remove one first.`;
  /** Whether to return to where the table was last scrolled. */
  readonly restore = input(false);
  private readonly box = viewChild.required<ElementRef<HTMLElement>>('box');

  protected readonly columns = computed<Column[]>(() => [
    { key: 'name', label: 'Rope', notes: [], digits: {} },
    ...this.store.shownColumns().map((key) => this.describe(key)),
  ]);

  constructor() {
    const saved = this.store.tableScroll;
    afterNextRender(() => {
      if (this.restore()) this.box().nativeElement.scrollTo(saved);
      this.box().nativeElement.addEventListener('scroll', remember, { passive: true });
    });
    const remember = () => {
      const { scrollLeft: left, scrollTop: top } = this.box().nativeElement;
      this.store.tableScroll = { left, top };
    };
    inject(DestroyRef).onDestroy(() =>
      this.box().nativeElement.removeEventListener('scroll', remember),
    );
  }

  private describe(key: ColumnKey): Column {
    const m = MEASURE_BY_KEY.get(key);
    if (!m) return { key, label: key === 'brand' ? 'Brand' : 'Category', notes: [], digits: {} };
    const decimals = Math.max(
      0,
      ...this.store.ropes().map((rope) => {
        const value = read(rope, m);
        return value === null ? 0 : (String(rounded(m, value)).split('.')[1]?.length ?? 0);
      }),
    );
    const [load, strands] = shortTest(m).split(', ');
    return {
      key,
      label: m.label,
      notes: [[m.unit, load].filter(Boolean).join(' · '), strands ?? ''].filter(Boolean),
      measure: m,
      digits: { minimumFractionDigits: decimals, maximumFractionDigits: decimals },
    };
  }

  protected show(rope: RopeResponse, { measure, digits }: Column): string {
    const value = read(rope, measure!);
    return value === null ? '–' : value.toLocaleString('en-GB', digits);
  }

  protected chosen = (rope: RopeResponse) => this.store.picks().includes(rope.id);
  protected blocked = (rope: RopeResponse) => !this.chosen(rope) && this.store.picksFull();

  protected order(key: string): 'ascending' | 'descending' | null {
    const { sort, descending } = this.store.filters();
    return sort !== key ? null : descending ? 'descending' : 'ascending';
  }

  protected arrow(key: string): string {
    const order = this.order(key);
    return order ? (order === 'ascending' ? '▲' : '▼') : '';
  }

  /** Ascending, then descending, then back to the usual order. */
  protected sort(key: string): void {
    const { sort, descending } = this.store.filters();
    const cleared = sort === key && descending;
    this.store.setFilters({
      sort: cleared ? NO_FILTERS.sort : key,
      descending: sort === key && !descending,
    });
  }
}
