import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  untracked,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MEASURE_GROUPS, categoryLabel, format, read } from '../measures';
import { RopeSymbols } from '../parts/rope-symbols';
import { COMPARE_LIMIT, PICK_LIMIT, RopeStore } from '../rope-store';
import { parseIds } from '../selection';

@Component({
  selector: 'app-compare',
  imports: [RopeSymbols, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Compare</h1>
    @if (missing()) {
      <p class="summary" role="status">
        {{ missing() === 1 ? 'One rope in this link is' : missing() + ' ropes in this link are' }}
        no longer available.
      </p>
    }
    @if (others().length) {
      <details class="others">
        <summary>Showing {{ limit }} of your {{ store.pickedRopes().length }} picks</summary>
        <ul>
          @for (rope of others(); track rope.id) {
            <li>
              <span
                ><span class="quiet">{{ rope.brand.name }}</span> {{ rope.values.name }}</span
              >
              <button
                type="button"
                [attr.aria-label]="'Show ' + rope.values.name"
                (click)="store.showPick(rope.id)"
              >
                Show
              </button>
            </li>
          }
        </ul>
      </details>
    }
    @if (ropes().length) {
      <table class="compare" [class.many]="ropes().length > 2">
        <caption class="sr">
          Measurements side by side. Bars show each value against the highest in its row.
        </caption>
        <thead>
          <tr>
            @for (rope of ropes(); track rope.id) {
              <th scope="col">
                <span class="quiet">{{ rope.brand.name }}</span>
                <a [routerLink]="['/rope', rope.id]">{{ rope.values.name }}</a>
              </th>
            }
          </tr>
        </thead>
        <tbody>
          <tr>
            @for (rope of ropes(); track rope.id) {
              <td class="actions">
                <app-rope-symbols [category]="rope.values.category" />
                <span class="quiet">{{ category(rope.values.category) }}</span>
                <button
                  type="button"
                  class="link"
                  [attr.aria-label]="'Remove ' + rope.values.name"
                  (click)="store.togglePick(rope.id)"
                >
                  Remove
                </button>
              </td>
            }
          </tr>
        </tbody>
        @for (group of groups(); track group.name) {
          <tbody>
            @for (row of group.rows; track row.key) {
              <tr class="rowlabel">
                <th scope="rowgroup" [attr.colspan]="ropes().length">
                  {{ row.label }}
                  @if (row.test) {
                    <span class="quiet">{{ row.test }}</span>
                  }
                </th>
              </tr>
              <tr>
                @for (cell of row.cells; track $index) {
                  <td>
                    {{ cell.text }}
                    <i class="bar" [style.width.%]="cell.share" aria-hidden="true"></i>
                  </td>
                }
              </tr>
            }
          </tbody>
        }
      </table>
      <p class="summary">
        – means not recorded, or not tested for that type of rope. Only compare results from the
        same test.
      </p>
      <p class="buttons">
        <a class="button" routerLink="/">Pick more ropes</a>
        <button type="button" (click)="store.setPicks([])">Clear picks</button>
      </p>
    } @else {
      <section class="message">
        <p>Pick ropes to see them side by side, up to {{ limit }} at a time.</p>
        <a class="button primary" routerLink="/">Pick ropes</a>
      </section>
    }
  `,
})
export class Compare {
  /** From the address, so a comparison can be shared or bookmarked. */
  readonly ropesParam = input<string | undefined>(undefined, { alias: 'ropes' });
  protected readonly store = inject(RopeStore);
  private readonly router = inject(Router);
  protected readonly limit = COMPARE_LIMIT;
  protected readonly category = categoryLabel;
  protected readonly ropes = this.store.compared;
  protected readonly missing = computed(
    () => this.store.picks().length - this.store.pickedRopes().length,
  );
  protected readonly others = computed(() => this.store.pickedRopes().slice(COMPARE_LIMIT));

  protected readonly groups = computed(() =>
    MEASURE_GROUPS.map((group) => ({
      name: group.name,
      rows: group.measures
        .map((m) => {
          const values = this.ropes().map((rope) => read(rope, m));
          const highest = Math.max(0, ...values.map((value) => value ?? 0));
          return {
            key: m.key,
            label: m.label,
            test: m.test,
            known: values.some((value) => value !== null),
            cells: values.map((value) => ({
              text: format(m, value),
              share: highest ? ((value ?? 0) / highest) * 100 : 0,
            })),
          };
        })
        .filter((row) => row.known),
    })).filter((group) => group.rows.length),
  );

  constructor() {
    // The address wins when it changes. Otherwise the address follows the selection.
    effect(() => {
      const ids = parseIds(this.ropesParam(), PICK_LIMIT);
      if (ids.length) untracked(() => this.store.setPicks(ids));
    });
    effect(() => {
      const ropes = this.store.picksParam();
      if (ropes !== (untracked(this.ropesParam) ?? null)) {
        void this.router.navigate(['/compare'], { queryParams: { ropes }, replaceUrl: true });
      }
    });
  }
}
