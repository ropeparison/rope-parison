import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MEASURE_GROUPS, categoryLabel, format, read } from '../measures';
import { CompareToggle } from '../parts/compare-toggle';
import { RopeSymbols } from '../parts/rope-symbols';
import { RopeStore } from '../rope-store';

@Component({
  selector: 'app-rope-detail',
  imports: [CompareToggle, RopeSymbols, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p class="back"><a routerLink="/">‹ All ropes</a></p>
    @if (rope(); as rope) {
      <div class="title">
        <div>
          <p class="quiet">
            {{ rope.brand.name }} · <app-rope-symbols [category]="rope.values.category" />
            {{ category(rope.values.category) }}
          </p>
          <h1>{{ rope.values.name }}</h1>
        </div>
        <app-compare-toggle [rope]="rope" />
      </div>
      <div class="groups">
        @for (group of groups(); track group.name) {
          <section>
            <h2>{{ group.name }}</h2>
            <dl class="rows">
              @for (row of group.rows; track row.key) {
                <div>
                  <dt>{{ row.label }}</dt>
                  <dd>{{ row.value }}</dd>
                </div>
              }
            </dl>
          </section>
        }
      </div>
      <p class="summary">
        Something wrong? <a [routerLink]="['/rope', rope.id, 'edit']">Suggest an edit</a>.
      </p>
    } @else {
      <section class="message">
        <h1>Rope not found</h1>
        <p>It may have been removed, or is still waiting to be checked.</p>
      </section>
    }
  `,
})
export class RopeDetail {
  readonly id = input('');
  private readonly store = inject(RopeStore);
  protected readonly category = categoryLabel;
  protected readonly rope = computed(() => this.store.byId().get(Number(this.id())));

  // Tests that don't apply to a category have no value, so leave them out.
  protected readonly groups = computed(() => {
    const rope = this.rope();
    if (!rope) return [];
    return MEASURE_GROUPS.map((group) => ({
      name: group.name,
      rows: group.measures
        .map((m) => ({ m, value: read(rope, m) }))
        .filter(({ value }) => value !== null)
        .map(({ m, value }) => ({
          key: m.key,
          // Under a heading such as "Impact force", the test is what tells rows apart.
          label: m.test ?? m.label,
          value: format(m, value),
        })),
    })).filter((group) => group.rows.length);
  });
}
