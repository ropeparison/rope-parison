import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  OnInit,
  afterNextRender,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiError } from '@api/client';
import type {
  ApiCategory,
  BrandResponse,
  FieldMetadataResponse,
  RopeResponse,
  RopeValues,
  SubmissionResponse,
} from '@api/types';
import { CATEGORIES, MEASURES, MEASURE_BY_KEY, MEASURE_GROUPS, Measure } from '../measures';
import { ROPE_API, describe } from '../rope-store';

type Texts = Readonly<Record<string, string | undefined>>;

/** Adds a rope, or suggests an edit when the address has a rope's id. A moderator checks both. */
@Component({
  selector: 'app-rope-form',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p class="back">
      @if (id(); as id) {
        <a [routerLink]="['/rope', id]">‹ Back to the rope</a>
      } @else {
        <a routerLink="/">‹ All ropes</a>
      }
    </p>
    @switch (status()) {
      @case ('loading') {
        <p class="message" role="status">Loading…</p>
      }
      @case ('failed') {
        <section class="message" role="alert">
          <h1>The form didn’t load</h1>
          <p>{{ notice() }}</p>
          <button class="primary" type="button" (click)="load()">Try again</button>
        </section>
      }
      @case ('sent') {
        <section class="message">
          <h1 tabindex="-1">{{ id() ? 'Edit sent' : 'Rope sent' }}</h1>
          <p>
            Thank you. A moderator will check it before
            {{ id() ? 'the rope changes' : 'it appears on the site' }}.
          </p>
          @if (!id()) {
            <button type="button" (click)="load()">Add another rope</button>
          }
        </section>
      }
      @default {
        <form class="ropeform" novalidate (submit)="$event.preventDefault(); send()">
          <h1>{{ id() ? 'Suggest an edit' : 'Add a rope' }}</h1>
          <p class="quiet">
            Use the manufacturer’s figures where you can. A moderator checks every
            {{ id() ? 'edit' : 'rope' }}.
          </p>
          @if (waiting().length) {
            <section class="waiting">
              <h2>Edits already waiting</h2>
              <p class="quiet">
                These are waiting for a moderator, so there’s no need to send them again.
              </p>
              <ul>
                @for (edit of waiting(); track edit.id) {
                  <li>
                    <dl>
                      @for (change of edit.changes; track change.field) {
                        <dt>{{ change.label }}</dt>
                        <dd>
                          {{ change.current }}<span aria-hidden="true"> → </span
                          ><span class="sr"> changes to </span
                          ><strong>{{ change.proposed }}</strong>
                        </dd>
                      }
                    </dl>
                  </li>
                }
              </ul>
            </section>
          }
          <section>
            <label class="field">
              Name
              <input
                maxlength="150"
                autocomplete="off"
                [value]="texts()['name'] ?? ''"
                [attr.aria-invalid]="!!errors()['name']"
                aria-describedby="name-error"
                (input)="set('name', $event)"
              />
            </label>
            <p class="error" id="name-error">{{ errors()['name'] }}</p>
            <label class="field">
              Brand
              <select
                [attr.aria-invalid]="!!errors()['brandId']"
                aria-describedby="brandId-error"
                (change)="set('brandId', $event)"
              >
                <option value="" [selected]="!texts()['brandId']">Choose a brand</option>
                @for (brand of brands(); track brand.id) {
                  <option [value]="brand.id" [selected]="texts()['brandId'] === '' + brand.id">
                    {{ brand.name }}
                  </option>
                }
              </select>
            </label>
            <p class="error" id="brandId-error">{{ errors()['brandId'] }}</p>
            <label class="field">
              Category
              <select
                [attr.aria-invalid]="!!errors()['category']"
                aria-describedby="category-error"
                (change)="set('category', $event)"
              >
                <option value="" [selected]="!texts()['category']">Choose a category</option>
                @for (category of categories; track category.code) {
                  <option
                    [value]="category.code"
                    [selected]="texts()['category'] === category.code"
                  >
                    {{ category.label }}
                  </option>
                }
              </select>
            </label>
            <p class="error" id="category-error">{{ errors()['category'] }}</p>
            @if (!texts()['category']) {
              <p class="quiet">The test results to fill in depend on the category.</p>
            } @else if (texts()['category'] === 'half' || texts()['category'] === 'twin') {
              <p class="quiet">
                Many ropes are rated as both half and twin. If this one is, choose “Half and twin”.
              </p>
            }
          </section>
          @for (group of groups(); track group.name) {
            <section>
              <fieldset>
                <legend>{{ group.name }}</legend>
                @for (m of group.measures; track m.key) {
                  <label class="field">
                    <span>
                      {{ m.test ?? m.label }}
                      <span class="quiet">
                        {{ m.unit }}{{ required(m) ? '' : m.unit ? ', optional' : 'optional' }}
                      </span>
                    </span>
                    <input
                      [attr.inputmode]="m.decimals ? 'decimal' : 'numeric'"
                      autocomplete="off"
                      [value]="texts()[m.key] ?? ''"
                      [attr.aria-invalid]="!!errors()[m.key]"
                      [attr.aria-describedby]="m.key + '-error'"
                      (input)="set(m.key, $event)"
                    />
                  </label>
                  <p class="error" [id]="m.key + '-error'">{{ errors()[m.key] }}</p>
                }
              </fieldset>
            </section>
          }
          <p class="error" role="alert">{{ notice() }}</p>
          @if (stale()) {
            <button type="button" (click)="load()">Load the latest values</button>
          }
          <button class="primary" type="submit" [disabled]="busy()">
            {{ busy() ? 'Sending…' : id() ? 'Send edit' : 'Send rope' }}
          </button>
        </form>
      }
    }
  `,
})
export class RopeForm implements OnInit {
  readonly id = input<string>();
  private readonly api = inject(ROPE_API);
  private readonly injector = inject(Injector);
  private readonly host: HTMLElement = inject(ElementRef).nativeElement;

  protected readonly categories = CATEGORIES;
  protected readonly status = signal<'loading' | 'failed' | 'ready' | 'sent'>('loading');
  protected readonly busy = signal(false);
  protected readonly stale = signal(false);
  protected readonly notice = signal('');
  protected readonly brands = signal<readonly BrandResponse[]>([]);
  /** What has been typed, by API field name. */
  protected readonly texts = signal<Texts>({});
  protected readonly errors = signal<Texts>({});
  private readonly fields = signal<ReadonlyMap<string, FieldMetadataResponse>>(new Map());
  private readonly submissions = signal<readonly SubmissionResponse[]>([]);
  private rope?: RopeResponse;

  /** Edits other people have sent for this rope, in words. */
  protected readonly waiting = computed(() =>
    this.submissions().map(({ id, changes }) => ({
      id,
      changes: changes.map(({ field, current, proposed }) => ({
        field,
        label: this.label(field),
        current: this.words(field, current),
        proposed: this.words(field, proposed),
      })),
    })),
  );

  protected readonly groups = computed(() =>
    MEASURE_GROUPS.map((group) => ({
      name: group.name,
      measures: group.measures.filter((m) => this.applies(m)),
    })).filter((group) => group.measures.length),
  );

  ngOnInit(): void {
    void this.load();
  }

  protected async load(): Promise<void> {
    this.status.set('loading');
    this.notice.set('');
    this.errors.set({});
    this.stale.set(false);
    try {
      // The list may have been open for a while, so an edit starts from the rope as it is now.
      const [metadata, brands, rope, submissions] = await Promise.all([
        this.api.getMetadata(),
        this.api.getBrands(),
        this.id() ? this.api.getRope(Number(this.id())) : undefined,
        this.id() ? this.api.getRopeSubmissions(Number(this.id())) : [],
      ]);
      this.submissions.set(submissions);
      this.fields.set(new Map(metadata.fields.map((field) => [field.field, field])));
      this.brands.set([...brands].sort((a, b) => a.name.localeCompare(b.name, 'en')));
      this.rope = rope;
      const values = rope ? { ...rope.values, brandId: rope.brand.id } : {};
      this.texts.set(
        Object.fromEntries(
          Object.entries(values).map(([key, v]) => [key, v === null ? '' : `${v}`]),
        ),
      );
      this.status.set('ready');
    } catch (error) {
      this.notice.set(describe(error));
      this.status.set('failed');
    }
  }

  protected set(field: string, event: Event): void {
    const { value } = event.target as HTMLInputElement | HTMLSelectElement;
    this.texts.update((texts) => ({ ...texts, [field]: value }));
    this.errors.update((errors) => ({ ...errors, [field]: '' }));
  }

  protected required(m: Measure): boolean {
    const field = this.fields().get(m.key);
    return !!field && (field.required || field.requiredFor.length > 0);
  }

  protected async send(): Promise<void> {
    if (this.busy()) return;
    this.notice.set('');
    this.stale.set(false);
    const values = this.read();
    if (!values) return this.focus('[aria-invalid=true]');
    this.busy.set(true);
    try {
      const { changed } = this.rope
        ? await this.api.editRopeSubmission(this.rope.id, {
            expectedVersion: this.rope.version,
            values,
          })
        : await this.api.createRopeSubmission({ values });
      if (changed) {
        this.status.set('sent');
        this.focus('h1');
      } else {
        this.notice.set('Nothing has changed. Edit at least one value before sending.');
      }
    } catch (error) {
      this.explain(error);
    } finally {
      this.busy.set(false);
    }
  }

  private label(field: string): string {
    const m = MEASURE_BY_KEY.get(field);
    if (m) return m.test ? `${m.label}, ${m.test}` : m.label;
    return field === 'brandId' ? 'Brand' : field === 'category' ? 'Category' : 'Name';
  }

  /** Numbers are shown as sent, because rounding could hide a small correction. */
  private words(field: string, value: unknown): string {
    if (value === null) return 'not given';
    if (field === 'brandId') {
      return this.brands().find((brand) => brand.id === value)?.name ?? 'another brand';
    }
    if (field === 'category') {
      return this.categories.find((category) => category.code === value)?.label ?? `${value}`;
    }
    const unit = MEASURE_BY_KEY.get(field)?.unit;
    return unit === '%' ? `${value}%` : unit ? `${value} ${unit}` : `${value}`;
  }

  private applies(m: Measure): boolean {
    const field = this.fields().get(m.key);
    if (!field || field.readOnly) return false;
    const category = this.texts()['category'] as ApiCategory;
    return !field.requiredFor.length || field.requiredFor.includes(category);
  }

  /** The values to send, or null after marking what needs correcting. */
  private read(): RopeValues | null {
    const texts = this.texts();
    const errors: Record<string, string> = {};
    const name = (texts['name'] ?? '').trim();
    if (!name) errors['name'] = 'Enter a name.';
    if (!texts['brandId']) errors['brandId'] = 'Choose a brand.';
    if (!texts['category']) errors['category'] = 'Choose a category.';
    const numbers: Record<string, number | null> = {};
    for (const m of MEASURES.filter((m) => this.applies(m))) {
      const text = (texts[m.key] ?? '').trim();
      const valid = (m.decimals ? /^(\d+\.?\d*|\.\d+)$/ : /^\d+$/).test(text);
      numbers[m.key] = text ? Number(text) : null;
      if (text ? !valid : this.required(m)) {
        errors[m.key] = m.decimals ? 'Enter a number, such as 9.5.' : 'Enter a whole number.';
      } else if (this.required(m) && !numbers[m.key]) {
        errors[m.key] = 'Enter a number above 0.';
      }
    }
    this.errors.set(errors);
    if (Object.keys(errors).length) return null;
    // Tests that don't apply to the category are left out, which clears them.
    return {
      ...numbers,
      name,
      brandId: Number(texts['brandId']),
      category: texts['category'] as ApiCategory,
    } as RopeValues;
  }

  private explain(error: unknown): void {
    if (!(error instanceof ApiError)) {
      this.notice.set('This may not have been sent. Check your connection and try again.');
      return;
    }
    const { code, errors } = error.problem;
    if (code === 'stale_version') {
      this.stale.set(true);
      this.notice.set(
        'This rope has changed since you opened it. Load the latest values, then make your edit again.',
      );
      return;
    }
    const marked = Object.entries(errors ?? {}).map(
      ([field, messages]) => [field.replace(/^values\./, ''), messages.join(' ')] as const,
    );
    if (!marked.length) return this.notice.set(describe(error));
    this.errors.set(Object.fromEntries(marked));
    this.notice.set('Some values need correcting.');
    this.focus('[aria-invalid=true]');
  }

  private focus(selector: string): void {
    afterNextRender(() => this.host.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}
