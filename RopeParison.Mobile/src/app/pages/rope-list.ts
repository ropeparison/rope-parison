import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { RopeResponse } from '@api/types';
import {
  MEASURE_BY_KEY,
  Measure,
  categoryLabel,
  format,
  headline,
  measure,
  read,
  shortTest,
} from '../measures';
import { syncAddress } from '../link';
import { ColumnPicker } from '../parts/column-picker';
import { PickToggle } from '../parts/pick-toggle';
import { FilterBar } from '../parts/filter-bar';
import { RopeSymbols } from '../parts/rope-symbols';
import { RopeTable } from '../parts/rope-table';
import { RopeStore } from '../rope-store';
import { rangeKeys } from '../selection';

/** Room for the names and several figures. Set in rope-list.ts only, so the two can't disagree. */
const WIDE = '(min-width: 900px)';

@Component({
  selector: 'app-rope-list',
  imports: [ColumnPicker, PickToggle, FilterBar, RopeSymbols, RopeTable, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="sr">Ropes</h1>
    <app-filter-bar class="filterbar" />
    <div class="listhead">
      <p class="summary" role="status">
        {{ store.results().length }} {{ store.results().length === 1 ? 'rope' : 'ropes' }}
        @if (store.filtered()) {
          <button type="button" class="link" (click)="store.clearFilters()">Clear filters</button>
        }
      </p>
      @if (table()) {
        <app-column-picker />
      }
      @if (wide()) {
        <div class="layouts" role="group" aria-label="Layout">
          <button
            type="button"
            [attr.aria-pressed]="store.layout() === 'table'"
            (click)="store.setLayout('table')"
          >
            Table
          </button>
          <button
            type="button"
            [attr.aria-pressed]="store.layout() === 'cards'"
            (click)="store.setLayout('cards')"
          >
            Cards
          </button>
        </div>
      } @else if (table()) {
        <button type="button" (click)="switchSmall()">Cards</button>
      }
    </div>
    @if (table()) {
      <app-rope-table [restore]="back" />
    } @else {
      <ul class="cards">
        @for (rope of store.results(); track rope.id) {
          <li class="card">
            <a [routerLink]="['/rope', rope.id]">
              <span class="quiet"
                >{{ rope.brand.name }} · <app-rope-symbols [category]="rope.values.category" />
                {{ category(rope.values.category) }}</span
              >
              <strong>{{ rope.values.name }}</strong>
            </a>
            <dl class="stats">
              @for (m of stats(rope); track m.key) {
                <div>
                  <dt>{{ m.label }}</dt>
                  <dd>{{ show(rope, m) }}</dd>
                  @if (m.test) {
                    <dd class="test">{{ testNote(m) }}</dd>
                  }
                </div>
              }
            </dl>
            <app-pick-toggle [rope]="rope" />
          </li>
        } @empty {
          <li class="message">No ropes match. Try removing a filter.</li>
        }
      </ul>
    }
    <p class="summary">Missing a rope? <a routerLink="/add">Add it</a>.</p>
    <p class="summary"><a href="/about">About RopeParison</a></p>
    @if (!wide()) {
      <button type="button" class="link layoutlink" (click)="switchSmall()">
        {{ table() ? 'Show ropes as cards' : 'Show ropes as a table' }}
      </button>
    }
  `,
})
export class RopeList {
  protected readonly store = inject(RopeStore);
  protected readonly category = categoryLabel;
  protected readonly testNote = shortTest;
  /** What the list is sorted or limited by. */
  private readonly relevant = computed(() => {
    const filters = this.store.filters();
    const sorted = MEASURE_BY_KEY.get(filters.sort);
    return [...(sorted ? [sorted] : []), ...rangeKeys(filters).map(measure)];
  });

  protected readonly wide = signal(false);
  protected readonly table = computed(
    () => (this.wide() ? this.store.layout() : this.store.smallLayout()) === 'table',
  );
  /** The router restores the page's own scrolling on Back, but not scrolling inside the table. */
  protected readonly back = inject(Router).currentNavigation()?.trigger === 'popstate';

  constructor() {
    syncAddress('list');
    const query = globalThis.matchMedia?.(WIDE);
    if (query) {
      const update = () => this.wide.set(query.matches);
      update();
      query.addEventListener('change', update);
      inject(DestroyRef).onDestroy(() => query.removeEventListener('change', update));
    }
  }

  /** The two layouts differ greatly in length, so start again from the top. */
  protected switchSmall(): void {
    this.store.setSmallLayout(this.table() ? 'cards' : 'table');
    globalThis.scrollTo(0, 0);
  }

  /** The headline figures, plus any others that explain why the rope is here. */
  protected stats(rope: RopeResponse): Measure[] {
    const { impact, drops } = headline(rope.values.category);
    const shown = [measure('diameterMm'), measure('massPerMetreGrams'), impact, drops];
    return [...new Set([...shown, ...this.relevant()])];
  }

  protected show(rope: RopeResponse, m: Measure): string {
    return format(m, read(rope, m));
  }
}
