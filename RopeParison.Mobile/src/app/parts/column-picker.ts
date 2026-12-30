import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  viewChild,
} from '@angular/core';
import { COLUMNS, ColumnKey, neededColumns } from '../columns';
import { MEASURE_GROUPS, fullLabel } from '../measures';
import { RopeStore } from '../rope-store';

@Component({
  selector: 'app-column-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button type="button" (click)="sheet.showModal()">Columns</button>
    <dialog
      #sheet
      class="sheet columns"
      aria-labelledby="columns-title"
      (click)="closeOutside($event)"
    >
      <div class="sheetbody">
        <div class="sheethead">
          <h2 id="columns-title">Columns</h2>
          <button type="button" [disabled]="!store.columns()" (click)="store.columns.set(null)">
            Reset
          </button>
        </div>
        <p class="quiet">
          @if (store.columns()) {
            Columns used to sort or filter always show.
          } @else {
            Showing every recorded figure for these categories. Columns used to sort or filter
            always show.
          }
        </p>
        <div class="groups">
          @for (group of groups; track group.name) {
            <fieldset>
              <legend>{{ group.name }}</legend>
              @for (column of group.columns; track column.key) {
                <label class="check">
                  <input
                    type="checkbox"
                    [checked]="store.shownColumns().includes(column.key)"
                    [disabled]="needed().includes(column.key)"
                    (change)="toggle(column.key)"
                  />
                  {{ column.label }}
                </label>
              }
            </fieldset>
          }
        </div>
      </div>
      <button class="primary done" type="button" (click)="sheet.close()">Done</button>
    </dialog>
  `,
})
export class ColumnPicker {
  protected readonly store = inject(RopeStore);
  protected readonly needed = computed(() => neededColumns(this.store.filters()));
  protected readonly groups: readonly {
    name: string;
    columns: readonly { key: ColumnKey; label: string }[];
  }[] = [
    {
      name: 'Rope',
      columns: [
        { key: 'brand', label: 'Brand' },
        { key: 'category', label: 'Category' },
      ],
    },
    ...MEASURE_GROUPS.map(({ name, measures }) => ({
      name,
      columns: measures.map((m) => ({ key: m.key, label: fullLabel(m) })),
    })),
  ];
  private readonly sheet = viewChild.required<ElementRef<HTMLDialogElement>>('sheet');

  protected closeOutside(event: Event): void {
    if (event.target === event.currentTarget) this.sheet().nativeElement.close();
  }

  protected toggle(key: ColumnKey): void {
    const shown = this.store.shownColumns();
    this.store.columns.set(
      COLUMNS.filter((column) => (column === key ? !shown.includes(key) : shown.includes(column))),
    );
  }
}
