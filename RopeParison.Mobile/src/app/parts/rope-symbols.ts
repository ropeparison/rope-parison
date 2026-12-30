import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { ApiCategory } from '@api/types';
import { certifiedUses } from '../measures';

/**
 * The marks printed on rope ends under EN 892: a circled 1 for single, a circled ½ for half and two
 * linked rings for twin. A rope certified for several uses carries each of them. Drawn as shapes so
 * that they don't depend on a font. Always show or hide a name alongside, because they are decorative
 * to a screen reader.
 */
@Component({
  selector: 'app-rope-symbols',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (use of uses(); track use) {
      <svg
        viewBox="0 0 24 24"
        aria-hidden="true"
        [attr.data-use]="use"
        [class]="category() === 'triple' ? 'triple' : use"
      >
        <circle cx="12" cy="12" r="10.8" />
        @switch (use) {
          @case ('single') {
            <path class="bold" d="M9 8.8L12.7 6V18" />
          }
          @case ('half') {
            <path d="M7.6 17.4L16.4 6.6M6 7.6L8.3 6V12.2" />
            <path d="M13 14.2A2 2 0 0 1 17 14.3C17 15.9 13.2 16.5 13 18.6H17.2" />
          }
          @case ('twin') {
            <circle cx="9.4" cy="12" r="4.3" />
            <circle cx="14.6" cy="12" r="4.3" />
          }
        }
      </svg>
    }
  `,
})
export class RopeSymbols {
  readonly category = input.required<ApiCategory>();
  protected readonly uses = computed(() => certifiedUses(this.category()));
}
