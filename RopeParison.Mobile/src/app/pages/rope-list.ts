import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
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
import { CompareToggle } from '../parts/compare-toggle';
import { FilterBar } from '../parts/filter-bar';
import { RopeStore } from '../rope-store';

@Component({
  selector: 'app-rope-list',
  imports: [CompareToggle, FilterBar, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="sr">Ropes</h1>
    <app-filter-bar class="filterbar" />
    <p class="summary" role="status">
      {{ store.results().length }} {{ store.results().length === 1 ? 'rope' : 'ropes' }}
      @if (store.filtered()) {
        <button type="button" class="link" (click)="store.clearFilters()">Clear filters</button>
      }
    </p>
    <ul class="cards">
      @for (rope of store.results(); track rope.id) {
        <li class="card">
          <a [routerLink]="['/rope', rope.id]">
            <span class="quiet">{{ rope.brand.name }} · {{ category(rope.values.category) }}</span>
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
          <app-compare-toggle [rope]="rope" />
        </li>
      } @empty {
        <li class="message">No ropes match. Try removing a filter.</li>
      }
    </ul>
    <p class="summary">Missing a rope? <a href="/addRope">Add it on the classic site</a>.</p>
    <p class="summary"><a href="/about">About RopeParison</a></p>
  `,
})
export class RopeList {
  protected readonly store = inject(RopeStore);
  protected readonly category = categoryLabel;
  protected readonly testNote = shortTest;
  private readonly sorted = computed(() => MEASURE_BY_KEY.get(this.store.filters().sort));

  /** The headline figures, plus whatever the list is sorted by. */
  protected stats(rope: RopeResponse): Measure[] {
    const { impact, drops } = headline(rope.values.category);
    const shown = [measure('diameterMm'), measure('massPerMetreGrams'), impact, drops];
    const sorted = this.sorted();
    return sorted && !shown.includes(sorted) ? [...shown, sorted] : shown;
  }

  protected show(rope: RopeResponse, m: Measure): string {
    return format(m, read(rope, m));
  }
}
