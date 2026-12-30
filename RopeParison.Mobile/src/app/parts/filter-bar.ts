import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import type { ApiCategory } from '@api/types';
import { CATEGORIES, MEASURE_GROUPS, MeasureKey, fullLabel, orderLabels } from '../measures';
import { RopeStore } from '../rope-store';
import { rangeKeys } from '../selection';
import { RangeField } from './range-field';
import { RopeSymbols } from './rope-symbols';

@Component({
  selector: 'app-filter-bar',
  imports: [RangeField, RopeSymbols],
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
          <app-rope-symbols [category]="category.code" />
          <span class="name">{{ category.label }}</span>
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
        @for (key of rangeKeys(); track key) {
          <app-range-field [key]="key" />
        }
        <label class="field">
          Filter by another measurement
          <select #more (change)="addRange(more)">
            <option value="">Choose a measurement</option>
            @for (group of otherGroups(); track group.name) {
              <optgroup [label]="group.name">
                @for (m of group.measures; track m.key) {
                  <option [value]="m.key">{{ label(m) }}</option>
                }
              </optgroup>
            }
          </select>
        </label>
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
  /** The ranges always offered. Others are added when wanted, which keeps the sheet short. */
  readonly mainRanges = input<readonly MeasureKey[]>(['diameterMm', 'massPerMetreGrams']);
  protected readonly store = inject(RopeStore);
  protected readonly categories = CATEGORIES;
  protected readonly groups = MEASURE_GROUPS;
  protected readonly label = fullLabel;
  protected readonly orders = computed(() => orderLabels(this.store.filters().sort));
  protected readonly basics = [
    { key: 'name', label: 'Name' },
    { key: 'brand', label: 'Brand' },
    { key: 'category', label: 'Category' },
  ];
  /** Kept until the sheet is next opened, so that emptying a range doesn't remove its fields. */
  private readonly extraRanges = signal<readonly MeasureKey[]>([]);
  protected readonly rangeKeys = computed(() => [
    ...new Set([...this.mainRanges(), ...this.extraRanges()]),
  ]);
  protected readonly otherGroups = computed(() =>
    MEASURE_GROUPS.map(({ name, measures }) => ({
      name,
      measures: measures.filter((m) => !this.rangeKeys().includes(m.key)),
    })).filter((group) => group.measures.length),
  );
  private readonly sheet = viewChild.required<ElementRef<HTMLDialogElement>>('sheet');

  protected open(): void {
    this.extraRanges.set(rangeKeys(this.store.filters()));
    this.sheet().nativeElement.showModal();
  }

  // The dialog has no padding, so only a click on its backdrop targets the dialog itself.
  protected closeOutside(event: Event): void {
    if (event.target === event.currentTarget) this.sheet().nativeElement.close();
  }

  protected text(event: Event): string {
    return (event.target as HTMLInputElement | HTMLSelectElement).value;
  }

  protected addRange(select: HTMLSelectElement): void {
    if (select.value) this.extraRanges.update((keys) => [...keys, select.value as MeasureKey]);
    select.value = '';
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
