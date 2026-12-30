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
import { MeasureKey, axisLabel, measure, read, stepFrom, stepOf } from '../measures';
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
          [step]="step()"
          [placeholder]="known().low"
          (input)="change($event)"
        />
      </label>
      <label>
        To
        <input
          #to
          type="number"
          inputmode="decimal"
          min="0"
          [step]="step()"
          [placeholder]="known().high"
          (input)="change($event)"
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
  protected readonly step = computed(() => stepOf(measure(this.key())));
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

  protected change(event: Event): void {
    this.startFromShown(event);
    this.store.setRange(this.key(), {
      min: parse(this.from().nativeElement),
      max: parse(this.to().nativeElement),
    });
  }

  /**
   * Browsers step an empty field from zero. Step from the limit shown in it instead. There is no
   * event for a press of the arrows, but only typing sets these input types, and a first step from
   * zero can only give zero or one step.
   */
  private startFromShown(event: Event): void {
    const field = event.target as HTMLInputElement;
    const { min, max } = this.store.filters().ranges[this.key()] ?? ANY;
    const wasEmpty = (field === this.from().nativeElement ? min : max) === null;
    const type = (event as InputEvent).inputType;
    const typed = !!type && type !== 'insertReplacementText';
    const value = field.valueAsNumber;
    if (!wasEmpty || typed || !field.placeholder || (value !== 0 && value !== this.step())) return;
    const next = stepFrom(measure(this.key()), Number(field.placeholder), value !== 0);
    field.value = String(next);
  }
}
