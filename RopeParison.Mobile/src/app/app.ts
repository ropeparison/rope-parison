import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { IsActiveMatchOptions, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { toParams } from './link';
import { ShareButton } from './parts/share-button';
import { RopeStore } from './rope-store';

@Component({
  selector: 'app-root',
  imports: [ShareButton, RouterLink, RouterLinkActive, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="top">
      <a class="brand" routerLink="/">RopeParison</a>
      <app-share-button />
      <a class="quiet" href="/ropes">Classic site</a>
    </header>
    <nav class="tabs" aria-label="Main">
      <a
        routerLink="/"
        [queryParams]="listParams()"
        routerLinkActive="on"
        ariaCurrentWhenActive="page"
        [routerLinkActiveOptions]="thisPage"
      >
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 6h16M4 12h16M4 18h16" /></svg>
        Ropes
      </a>
      <a
        routerLink="/compare"
        [queryParams]="{ ropes: store.compareParam() }"
        routerLinkActive="on"
        ariaCurrentWhenActive="page"
        [routerLinkActiveOptions]="thisPage"
      >
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path d="M4 5h6v14H4zM14 5h6v14h-6z" />
        </svg>
        <span
          >Compare
          @if (store.compareIds().length; as count) {
            <b class="count">{{ count }}</b>
          }
        </span>
      </a>
      <a
        routerLink="/chart"
        [queryParams]="chartParams()"
        routerLinkActive="on"
        ariaCurrentWhenActive="page"
        [routerLinkActiveOptions]="thisPage"
      >
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path d="M4 4v16h16M9 15h.01M12 10h.01M16 13h.01M18 6h.01" />
        </svg>
        Chart
      </a>
    </nav>
    <main>
      @switch (store.status()) {
        @case ('ready') {
          <router-outlet />
        }
        @case ('failed') {
          <section class="message" role="alert">
            <h1>Ropes didn’t load</h1>
            <p>{{ store.error() }}</p>
            <button class="primary" type="button" (click)="store.load()">Try again</button>
          </section>
        }
        @default {
          <p class="message" role="status">Loading ropes…</p>
        }
      }
    </main>
  `,
})
export class App {
  protected readonly store = inject(RopeStore);
  protected readonly listParams = computed(() => toParams(this.store.view(), 'list'));
  protected readonly chartParams = computed(() => toParams(this.store.view(), 'chart'));
  /** Whatever settings the address carries. */
  protected readonly thisPage: IsActiveMatchOptions = {
    paths: 'exact',
    queryParams: 'ignored',
    fragment: 'ignored',
    matrixParams: 'ignored',
  };

  constructor() {
    void this.store.load();
  }
}
