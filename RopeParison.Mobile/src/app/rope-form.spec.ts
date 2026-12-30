import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ApiError } from '@api/client';
import type { FieldMetadataResponse, SubmissionResponse } from '@api/types';
import { routes } from './app.routes';
import { ROPE_API } from './rope-store';
import { rope } from './testing';

const field = (
  name: string,
  extra: Partial<FieldMetadataResponse> = {},
): FieldMetadataResponse => ({
  field: name,
  label: name,
  unit: null,
  valueType: 'number',
  nullable: true,
  readOnly: false,
  required: false,
  requiredFor: [],
  ...extra,
});
const fields = [
  field('diameterMm', { required: true }),
  field('massPerMetreGrams', { required: true }),
  field('sheathPercentage'),
  field('dropsBeforeBreak55kgOneStrand', { requiredFor: ['half'] }),
  field('dropsBeforeBreak80kgOneStrand', { requiredFor: ['single'] }),
  field('areaMm2', { readOnly: true }),
];
const current = rope(7, 'B', 'Old name', { dropsBeforeBreak80kgOneStrand: 6 });

const problem = (code: string, errors: Record<string, string[]> | null = null) =>
  new ApiError({ type: '', title: '', status: 409, code, detail: 'Detail.', traceId: '', errors });

async function open(
  path: string,
  send: (...args: unknown[]) => Promise<{ changed: boolean }>,
  waiting: readonly SubmissionResponse[] = [],
) {
  const api = {
    getMetadata: async () => ({ fields }),
    getBrands: async () => [current.brand, { id: 2, name: 'A' }],
    getRope: async () => current,
    getRopeSubmissions: async () => waiting,
    editRopeSubmission: send,
    createRopeSubmission: send,
  };
  TestBed.configureTestingModule({
    providers: [
      { provide: ROPE_API, useValue: api },
      provideRouter(routes, withComponentInputBinding()),
    ],
  });
  const harness = await RouterTestingHarness.create(path);
  const settle = async () => {
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
  };
  await settle();
  const page = harness.routeNativeElement!;
  const control = (label: string) =>
    [...page.querySelectorAll('label')]
      .find((l) => l.textContent!.includes(label))
      ?.querySelector<HTMLInputElement>('input, select');
  return {
    page,
    control,
    async fill(label: string, value: string) {
      const target = control(label)!;
      target.value = value;
      target.dispatchEvent(new Event(target.tagName === 'SELECT' ? 'change' : 'input'));
      await settle();
    },
    async submit() {
      page.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
      await settle();
    },
  };
}

describe('RopeForm', () => {
  it('asks only for the tests of the chosen category and marks what is missing', async () => {
    const send = vi.fn();
    const form = await open('/add', send);
    expect(form.control('80 kg, one strand')).toBeUndefined();
    await form.fill('Category', 'single');
    expect(form.control('80 kg, one strand')).toBeDefined();
    expect(form.control('55 kg, one strand')).toBeUndefined();
    await form.fill('Name', '  ');
    await form.fill('Diameter', '9,5');
    await form.fill('80 kg, one strand', '6.5');
    await form.submit();
    expect(send).not.toHaveBeenCalled();
    expect(form.page.querySelector('#name-error')!.textContent).toBe('Enter a name.');
    expect(form.page.querySelector('#diameterMm-error')!.textContent).toContain('such as 9.5');
    expect(form.page.querySelector('#massPerMetreGrams-error')!.textContent).toContain('Enter');
    expect(form.page.querySelector('#sheathPercentage-error')!.textContent).toBe('');
    expect(form.page.querySelector('#dropsBeforeBreak80kgOneStrand-error')!.textContent).toBe(
      'Enter a whole number.',
    );
  });

  it('sends a new rope without the tests of another category', async () => {
    const send = vi.fn(async () => ({ changed: true }));
    const form = await open('/add', send);
    await form.fill('Name', ' New rope ');
    await form.fill('Brand', '2');
    await form.fill('Category', 'half');
    await form.fill('55 kg, one strand', '7');
    await form.fill('Category', 'single');
    await form.fill('80 kg, one strand', '8');
    await form.fill('Diameter', '9.5');
    await form.fill('Weight', '60');
    await form.submit();
    expect(send).toHaveBeenCalledExactlyOnceWith({
      values: {
        name: 'New rope',
        brandId: 2,
        category: 'single',
        diameterMm: 9.5,
        massPerMetreGrams: 60,
        sheathPercentage: null,
        dropsBeforeBreak80kgOneStrand: 8,
      },
    });
    expect(form.page.textContent).toContain('A moderator will check it');
  });

  it('starts an edit from the current values and keeps them when nothing changed', async () => {
    const send = vi.fn(async () => ({ changed: false }));
    const form = await open('/rope/7/edit', send);
    expect(form.control('Name')!.value).toBe('Old name');
    expect(form.control('Brand')!.value).toBe(`${current.brand.id}`);
    await form.submit();
    expect(send).toHaveBeenCalledWith(7, {
      expectedVersion: current.version,
      values: expect.objectContaining({ name: 'Old name', dropsBeforeBreak80kgOneStrand: 6 }),
    });
    expect(form.page.textContent).toContain('Nothing has changed');
    expect(form.control('Name')!.value).toBe('Old name');
  });

  it('lists the edits already waiting for the rope', async () => {
    const edit = (id: number, field: string, now: unknown, proposed: unknown) => ({
      id,
      groupId: null,
      ropeId: 7,
      expectedVersion: current.version,
      changes: [{ field, current: now, proposed }],
    });
    const form = await open('/rope/7/edit', vi.fn(), [
      edit(1, 'diameterMm', 9.5, 9.54),
      edit(2, 'brandId', current.brand.id, 2),
      edit(3, 'dropsBeforeBreak80kgOneStrand', 6, null),
    ]);
    const items = [...form.page.querySelectorAll('.waiting li')].map((li) =>
      li.textContent!.replace(/\s+/g, ' ').trim(),
    );
    expect(items).toEqual([
      'Diameter 9.5 mm → changes to 9.54 mm',
      'Brand B → changes to A',
      'Drops, 80 kg, one strand 6 → changes to not given',
    ]);
  });

  it('shows no waiting list when there are none', async () => {
    const form = await open('/rope/7/edit', vi.fn());
    expect(form.page.querySelector('.waiting')).toBeNull();
  });

  it('keeps the edit and explains when the server refuses it', async () => {
    const send = vi
      .fn()
      .mockRejectedValueOnce(
        problem('validation_failed', { 'values.name': ['Name must be unique.'] }),
      )
      .mockRejectedValueOnce(problem('pending_edit_limit'))
      .mockRejectedValueOnce(problem('stale_version'))
      .mockRejectedValueOnce(new TypeError('offline'));
    const form = await open('/rope/7/edit', send);
    await form.fill('Name', 'Taken');
    await form.submit();
    expect(form.page.querySelector('#name-error')!.textContent).toBe('Name must be unique.');
    await form.submit();
    expect(form.page.querySelector('[role=alert]')!.textContent).toBe('Detail.');
    await form.submit();
    expect(form.page.textContent).toContain('Load the latest values');
    await form.submit();
    expect(form.page.textContent).toContain('may not have been sent');
    expect(form.control('Name')!.value).toBe('Taken');
  });
});
