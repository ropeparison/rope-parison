import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import type { RopeResponse } from '@api/types';
import { PICK_LIMIT, RopeStore } from '../rope-store';

@Component({
  selector: 'app-pick-toggle',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      type="button"
      class="toggle"
      [attr.aria-pressed]="chosen()"
      [attr.aria-label]="'Pick ' + rope().brand.name + ' ' + rope().values.name"
      [disabled]="!chosen() && store.picksFull()"
      [title]="!chosen() && store.picksFull() ? full : ''"
      (click)="store.togglePick(rope().id)"
    >
      {{ chosen() ? '✓ Picked' : 'Pick' }}
    </button>
  `,
})
export class PickToggle {
  readonly rope = input.required<RopeResponse>();
  protected readonly store = inject(RopeStore);
  protected readonly full = `You can pick ${PICK_LIMIT} ropes. Remove one first.`;
  protected readonly chosen = computed(() => this.store.picks().includes(this.rope().id));
}
