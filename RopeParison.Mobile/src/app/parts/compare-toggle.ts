import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import type { RopeResponse } from '@api/types';
import { COMPARE_LIMIT, RopeStore } from '../rope-store';

@Component({
  selector: 'app-compare-toggle',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      type="button"
      class="toggle"
      [attr.aria-pressed]="chosen()"
      [attr.aria-label]="'Compare ' + rope().brand.name + ' ' + rope().values.name"
      [disabled]="!chosen() && store.compareFull()"
      [title]="!chosen() && store.compareFull() ? full : ''"
      (click)="store.toggleCompare(rope().id)"
    >
      {{ chosen() ? '✓ Comparing' : 'Compare' }}
    </button>
  `,
})
export class CompareToggle {
  readonly rope = input.required<RopeResponse>();
  protected readonly store = inject(RopeStore);
  protected readonly full = `You can compare ${COMPARE_LIMIT} ropes at once. Remove one first.`;
  protected readonly chosen = computed(() => this.store.compareIds().includes(this.rope().id));
}
