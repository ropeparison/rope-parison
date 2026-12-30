import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  viewChild,
} from '@angular/core';
import { MeasureKey, axisLabel, measure, read } from '../measures';
import { RopeStore } from '../rope-store';
import { ANY } from '../selection';

const parse = (field: HTMLInputElement) =>
  Number.isFinite(field.valueAsNumber) ? field.valueAsNumber : null;

@Component({
  selector: 'app-range-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fieldset class="range">
      <legend>{{ label() }}</legend>
      <label>
        From
        <input
          #from
          type="number"
          inputmode="decimal"
          min="0"
          step="any"
          [placeholder]="known().low"
          (input)="change()"
        />
      </label>
      <label>
        To
        <input
          #to
          type="number"
          inputmode="decimal"
          min="0"
          step="any"
          [placeholder]="known().high"
          (input)="change()"
        />
      </label>
      @if (known().count < store.ropes().length) {
        <p class="quiet">
          {{ known().count }} of {{ store.ropes().length }} ropes have this figure. A range hides
          the rest.
        </p>
      }
    </fieldset>
  `,
})
export class RangeField {
  readonly key = input.required<MeasureKey>();
  protected readonly store = inject(RopeStore);
  protected readonly label = computed(() => axisLabel(measure(this.key())));
  protected readonly known = computed(() => {
    const m = measure(this.key());
    const values = this.store
      .ropes()
      .map((rope) => read(rope, m))
      .filter((value) => value !== null);
    // Rounded outwards, so the suggested limits include every rope.
    const step = 10 ** m.decimals;
    const limit = (value: number) => (values.length ? String(value) : '');
    return {
      count: values.length,
      low: limit(Math.floor(Math.min(...values) * step + 1e-9) / step),
      high: limit(Math.ceil(Math.max(...values) * step - 1e-9) / step),
    };
  });
  private readonly from = viewChild.required<ElementRef<HTMLInputElement>>('from');
  private readonly to = viewChild.required<ElementRef<HTMLInputElement>>('to');

  constructor() {
    // Writing to a field while someone types moves the cursor and drops a trailing decimal point.
    // So only write when the filter was changed elsewhere, such as by "Clear all".
    effect(() => {
      const { min, max } = this.store.filters().ranges[this.key()] ?? ANY;
      const from = this.from().nativeElement;
      const to = this.to().nativeElement;
      if (parse(from) !== min) from.value = min === null ? '' : String(min);
      if (parse(to) !== max) to.value = max === null ? '' : String(max);
    });
  }

  protected change(): void {
    this.store.setRange(this.key(), {
      min: parse(this.from().nativeElement),
      max: parse(this.to().nativeElement),
    });
  }
}
