import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

@Component({
  selector: 'app-share-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button type="button" class="link" (click)="share()">Share</button>
    <span class="copied" role="status">{{ copied() ? 'Link copied' : '' }}</span>
  `,
})
export class ShareButton {
  protected readonly copied = signal(false);

  /** Phones and tablets open their share menu. Computers copy the link, which is quicker there. */
  protected async share(): Promise<void> {
    const url = location.href;
    if ('share' in navigator && matchMedia('(pointer: coarse)').matches) {
      try {
        await navigator.share({ title: document.title, url });
        return;
      } catch (error) {
        // Closing the menu isn't a failure.
        if (error instanceof DOMException && error.name === 'AbortError') return;
      }
    }
    try {
      await navigator.clipboard.writeText(url);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2500);
    } catch {
      prompt('Copy this link', url);
    }
  }
}
