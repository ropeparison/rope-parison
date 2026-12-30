import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  input,
  viewChild,
} from '@angular/core';
import type { ApiCategory } from '@api/types';
import { CATEGORIES, MEASURE_GROUPS, fullLabel, orderLabels } from '../measures';
import { RopeStore } from '../rope-store';
import { Filters } from '../selection';

type Bound = 'diameterMin' | 'diameterMax' | 'weightMin' | 'weightMax';

@Component({
  selector: 'app-filter-bar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="searchrow">
      <input
        type="search"
        aria-label="Search by name or brand"
        placeholder="Search name or brand"
        autocomplete="off"
        [value]="store.filters().search"
        (input)="store.setFilters({ search: text($event) })"
      />
      <button type="button" (click)="open()">
        Filters
        @if (store.sheetFilters(); as count) {
          <b class="count">{{ count }}</b>
        }
      </button>
    </div>
    <div class="chips" role="group" aria-label="Rope category">
      @for (category of categories; track category.code) {
        <button
          type="button"
          class="chip"
          [attr.aria-pressed]="store.filters().categories.includes(category.code)"
          (click)="toggleCategory(category.code)"
        >
          {{ category.label }}
        </button>
      }
    </div>

    <dialog #sheet class="sheet" aria-labelledby="sheet-title" (click)="closeOutside($event)">
      <div class="sheetbody">
        <div class="sheethead">
          <h2 id="sheet-title">Filters</h2>
          <button type="button" (click)="store.clearFilters()">Clear all</button>
        </div>
        @if (sortable()) {
          <label class="field">
            Sort by
            <select (change)="store.setFilters({ sort: text($event) })">
              @for (option of basics; track option.key) {
                <option [value]="option.key" [selected]="option.key === store.filters().sort">
                  {{ option.label }}
                </option>
              }
              @for (group of groups; track group.name) {
                <optgroup [label]="group.name">
                  @for (m of group.measures; track m.key) {
                    <option [value]="m.key" [selected]="m.key === store.filters().sort">
                      {{ label(m) }}
                    </option>
                  }
                </optgroup>
              }
            </select>
          </label>
          <div class="order" role="group" aria-label="Order">
            @for (name of orders(); track $index) {
              <button
                type="button"
                [attr.aria-pressed]="store.filters().descending === ($index === 1)"
                (click)="store.setFilters({ descending: $index === 1 })"
              >
                {{ name }}
              </button>
            }
          </div>
        }
        @for (range of ranges; track range.name) {
          <fieldset class="range">
            <legend>{{ range.name }}</legend>
            <label>
              From
              <input
                type="number"
                inputmode="decimal"
                min="0"
                step="any"
                [value]="store.filters()[range.min]"
                (input)="setBound(range.min, $event)"
              />
            </label>
            <label>
              To
              <input
                type="number"
                inputmode="decimal"
                min="0"
                step="any"
                [value]="store.filters()[range.max]"
                (input)="setBound(range.max, $event)"
              />
            </label>
          </fieldset>
        }
        <fieldset class="brands">
          <legend>Brand</legend>
          @for (brand of store.brands(); track brand.id) {
            <label class="check">
              <input
                type="checkbox"
                [checked]="store.filters().brandIds.includes(brand.id)"
                (change)="toggleBrand(brand.id)"
              />
              {{ brand.name }} <span class="quiet">{{ brand.count }}</span>
            </label>
          }
        </fieldset>
      </div>
      <button class="primary done" type="button" (click)="sheet.close()">
        Show {{ store.results().length }} {{ store.results().length === 1 ? 'rope' : 'ropes' }}
      </button>
    </dialog>
  `,
})
export class FilterBar {
  readonly sortable = input(true);
  protected readonly store = inject(RopeStore);
  protected readonly categories = CATEGORIES;
  protected readonly groups = MEASURE_GROUPS;
  protected readonly label = fullLabel;
  protected readonly orders = computed(() => orderLabels(this.store.filters().sort));
  protected readonly basics = [
    { key: 'name', label: 'Name' },
    { key: 'brand', label: 'Brand' },
  ];
  protected readonly ranges: { name: string; min: Bound; max: Bound }[] = [
    { name: 'Diameter (mm)', min: 'diameterMin', max: 'diameterMax' },
    { name: 'Weight (g/m)', min: 'weightMin', max: 'weightMax' },
  ];
  private readonly sheet = viewChild.required<ElementRef<HTMLDialogElement>>('sheet');

  protected open(): void {
    this.sheet().nativeElement.showModal();
  }

  // The dialog has no padding, so only a click on its backdrop targets the dialog itself.
  protected closeOutside(event: Event): void {
    if (event.target === event.currentTarget) this.sheet().nativeElement.close();
  }

  protected text(event: Event): string {
    return (event.target as HTMLInputElement | HTMLSelectElement).value;
  }

  protected setBound(bound: Bound, event: Event): void {
    const value = (event.target as HTMLInputElement).valueAsNumber;
    this.store.setFilters({ [bound]: Number.isFinite(value) ? value : null } as Partial<Filters>);
  }

  protected toggleCategory(code: ApiCategory): void {
    const current = this.store.filters().categories;
    this.store.setFilters({
      categories: current.includes(code) ? current.filter((c) => c !== code) : [...current, code],
    });
  }

  protected toggleBrand(id: number): void {
    const current = this.store.filters().brandIds;
    this.store.setFilters({
      brandIds: current.includes(id) ? current.filter((b) => b !== id) : [...current, id],
    });
  }
}
