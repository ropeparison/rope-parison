// Run against a local development instance with the imported comparison dataset.
const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const base = process.env.ROPEPARISON_URL || 'http://localhost:5169';
assert.match(base, /^http:\/\/(localhost|127\.0\.0\.1):\d+$/);
const pair = '/ropes?v=1&ropes=1192,1193';
const sorted = pair + '&sort=name-desc';
const issues = [];

async function run(browser) {
    const context = await browser.newContext({ permissions: ['clipboard-read', 'clipboard-write'] });
    const page = await context.newPage();
    page.setDefaultTimeout(12000);
    page.on('pageerror', e => issues.push(e.message));
    const nav = page.getByRole('navigation', { name: 'Comparison views' });
    const pick = page.getByRole('button', { name: 'Pick ropes', exact: true });
    const filters = page.getByRole('button', { name: 'Filters', exact: true });
    const rows = page.locator('.e-grid .e-row');
    const copy = page.getByRole('button', {name:'Copy link'});
    const alert = page.locator('.comparison-share [role=alert]');
    async function open(path) {
        await page.goto(base + path, { waitUntil: 'domcontentloaded' });
        await copy.waitFor();
    }
    async function table(count) {
        // Wait through the grid's second bind after column UIDs become available.
        await page.waitForFunction(expected => {
            const grid = document.querySelector('.e-grid');
            return grid && grid.querySelectorAll('.e-row').length === expected &&
                !grid.querySelector('.e-spin-show') &&
                (!location.search.includes('where=') || grid.querySelector('.e-filtered') !== null);
        }, count);
    }
    async function chartFits() {
        await page.waitForFunction(() => {
            const host = document.querySelector('comparison-chart');
            const svg = host?.querySelector('svg[id$="_svg"]');
            return svg && Math.abs(svg.getBoundingClientRect().width - host.clientWidth) <= 1;
        });
    }

    async function chart(title) {
        await nav.getByText(title, { exact: true }).click();
        await page.waitForURL(base + '/' + title.toLowerCase() + '?v=1&ropes=1192,1193');
        await page.locator('svg[id$="_svg"]').first().waitFor();
        await page.locator('.sidebar-row-multiselect .e-chips').nth(1).waitFor();
    }

    await open(sorted);
    await table(2);
    assert.match(await rows.first().innerText(), /Core Protect/);
    await filters.waitFor();
    assert.ok(await filters.evaluate(el => el.parentElement.offsetHeight <= 32));
    await filters.click();
    await page.waitForURL(url => !url.searchParams.has('ropes'));
    await pick.waitFor();
    assert.ok(await pick.evaluate(el => el.parentElement.offsetHeight <= 32));
    const sheath = page.locator('label[for="ToggleSheathPercentageFilter"]').first();
    await sheath.click();
    await page.waitForURL(url => url.searchParams.get('sheath') === '25-60');
    await sheath.click();
    await page.waitForURL(url => !url.searchParams.has('sheath'));
    await pick.press('Enter');
    await page.waitForURL(base + sorted);
    await filters.waitFor();
    await table(2);
    await chart('Scatter');
    await page.waitForFunction(() => document.querySelector('.maincontent').clientWidth - document.querySelector('comparison-chart').clientWidth >= 279);
    await chartFits();
    for (const name of ['Hide Options', 'Show Options']) {
        await page.getByRole('button', {name, exact:true}).click();
        await page.waitForFunction(hide => {
            const available = document.querySelector('.maincontent').clientWidth;
            const chart = document.querySelector('comparison-chart').clientWidth;
            return hide ? chart === available : available - chart >= 279;
        }, name === 'Hide Options');
        await chartFits();
    }
    await page.getByText('Display Data Label', { exact: true }).click();
    await page.waitForURL(/labels=0/);
    await chart('Bubble');
    await chart('Line');
    await nav.getByText('Table').click();
    await page.waitForURL(base + sorted);
    await table(2);
    await page.goBack();
    await page.waitForURL(/\/line\?/);
    await page.locator('svg[id$="_svg"]').first().waitFor();
    await page.goForward();
    await table(2);
    assert.match(await rows.first().innerText(), /Core Protect/);
    await nav.getByText('Scatter').click();
    await page.waitForURL(/labels=0/);
    await page.locator('svg[id$="_svg"]').first().waitFor();
    await nav.getByText('Table').click();
    await page.waitForURL(base + sorted);
    await table(2);
    console.log('PASS view switches, saved labels and history');

    // Both charts draw each category in its shared colour, with half and twin split between two.
    for (const view of ['scatter', 'bubble']) {
        await open('/' + view + '?v=1&x=diameter&y=weight&labels=0&category=all');
        const series = i => page.locator(`comparison-chart [id*="_Series_${i}_Point_"]`);
        await series(4).first().waitFor();
        const marks = await page.evaluate(() => [0, 1, 2, 3, 4].map(i => {
            const mark = document.querySelector(`comparison-chart [id*="_Series_${i}_Point_"]`);
            return { tag: mark.tagName, fill: mark.getAttribute('fill'), painted: getComputedStyle(mark).fill };
        }));
        assert.deepEqual(marks.map(m => m.fill), ['var(--rope-single)', 'url(#rope-half-twin)', 'var(--rope-triple)', 'var(--rope-half)', 'var(--rope-twin)']);
        assert.equal(new Set(marks.map(m => m.painted)).size, 5);
        assert.equal(marks[2].tag, view === 'scatter' ? 'path' : 'ellipse');
        const stops = await page.locator('#rope-half-twin stop').evaluateAll(all => all.map(s => getComputedStyle(s).stopColor));
        assert.deepEqual(stops, [marks[3].painted, marks[4].painted]);
        // Tooltips still name the rope for a dot, a split dot and a triangle. Let the chart
        // settle first, because its library can throw if the mouse moves over it while it loads.
        await page.waitForTimeout(2000);
        const title = page.locator('[id*=tooltip] th');
        let previous = '';
        for (const i of [0, 1, 2]) {
            for (const end = Date.now() + 12000; ;) {
                // No box while the chart redraws.
                const box = await series(i).first().boundingBox();
                if (box) {
                    await page.mouse.move(box.x - 60, box.y - 60);
                    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2, { steps: 4 });
                }
                await page.waitForTimeout(300);
                const text = await title.count() ? await title.first().innerText() : '';
                if (text && text !== previous) { previous = text; break; }
                assert.ok(Date.now() < end, `no tooltip for series ${i} on ${view}`);
            }
        }
        // The chart library throws if the mouse moves over a chart that is being removed.
        await page.mouse.move(5, 5);
        await page.waitForTimeout(300);
    }
    await open(sorted);
    await table(2);
    console.log('PASS category colours and tooltips');

    await copy.click();
    await page.getByText('Link copied.').waitFor();
    const copied = await page.evaluate(() => navigator.clipboard.readText());
    assert.equal(copied, base + sorted);
    const fresh = await browser.newPage();
    await fresh.goto(copied, { waitUntil: 'domcontentloaded' });
    await fresh.locator('.e-grid .e-row').nth(1).waitFor();
    assert.match(await fresh.locator('.e-grid .e-row').first().innerText(), /Core Protect/);
    await fresh.close();
    await context.clearPermissions();
    await page.reload({ waitUntil: 'domcontentloaded' });
    await table(2);
    await page.evaluate(() => Object.defineProperty(navigator, 'clipboard', {
        value: { writeText: async () => { throw new Error('Clipboard blocked'); } }
    }));
    await copy.click();
    const fallback = page.getByLabel('Comparison link', { exact: true });
    await fallback.waitFor();
    assert.equal(await fallback.inputValue(), copied);
    await page.getByRole('button', {name:'Reset comparison'}).click();
    await fallback.waitFor({ state: 'detached' });
    await page.waitForURL(base + '/ropes');
    await rows.nth(2).waitFor();
    assert.equal(await page.getByText('Link copied.').count(), 0);
    console.log('PASS clipboard, manual fallback, fresh browser and reset');

    const where = [{ Field: 'name', Operator: 'Contains', Value: 'Core', Predicate: 'and', MatchCase: false }];
    await open(pair + '&where=' + encodeURIComponent(JSON.stringify(where)) + '&advanced=1');
    await table(1);
    assert.match(await rows.first().innerText(), /Core Protect/);
    await page.locator('.e-grid .e-filtered').first().click();
    await page.getByText(/Clear Filter/i).first().click();
    await page.waitForURL(url => !url.searchParams.has('where'));
    await table(2);
    await page.goBack();
    await page.waitForURL(/where=/);
    await table(1);
    console.log('PASS table filter clear and restoration');

    await open('/ropes?v=1&ropes=1035&columns=name,sheath-thickness&sort=sheath-thickness-desc');
    await table(1);
    assert.match(await rows.first().innerText(), /0[.,]88/);
    const sample = await (await context.request.get(base + '/api/v1/ropes/1035')).json();
    assert.ok(Math.abs(sample.calculated.radialSheathThicknessMm - 0.8768943743823403) < 1e-9);
    console.log('PASS calculated thickness in shared grid and API');

    for (const query of ['filter={}', 'v=9', 'v=1&ropes=' + '1'.repeat(6000)]) {
        await open('/ropes?' + query);
        await alert.waitFor();
        assert.match(await alert.innerText(), /invalid or unsupported/);
        await rows.nth(2).waitFor();
    }
    await open(pair + ',999999');
    await table(2);
    assert.match(await alert.innerText(), /missing or unavailable/);
    await open('/ropes?v=1&ropes=none');
    await page.locator('.e-emptyrow').waitFor();
    assert.equal(await rows.count(), 0);
    const options = async all => (await context.request.get(base + '/api/v1/ropes/options?includeUnverified=' + all)).json();
    const published = new Set((await options(false)).map(r => r.id));
    const hidden = (await options(true)).find(r => !published.has(r.id));
    assert.ok(hidden, 'Need an unverified local fixture');
    await open(pair + ',' + hidden.id);
    await table(2);
    await alert.waitFor();
    await open(pair + ',' + hidden.id + '&unverified=1');
    await table(3);
    console.log('PASS invalid, oversized, missing, empty and unpublished selections');

    await page.setViewportSize({ width: 390, height: 844 });
    await open(pair);
    await table(2);
    assert.ok(await page.locator('.e-gridheader').evaluate(el => el.offsetHeight < 160));
    const content = page.locator('.e-gridcontent .e-content');
    assert.ok(await content.evaluate(el => el.scrollWidth > el.clientWidth));
    await page.getByRole('button', {name: 'Cards'}).click();
    await page.locator('.e-row-responsive .e-rowcell:visible').first().waitFor();
    assert.equal(await page.locator('.e-row-responsive .e-rowcell:visible').first().evaluate(el => getComputedStyle(el, '::before').whiteSpace), 'normal');
    await page.locator('.comparison-title').getByRole('button', {name: 'Table', exact: true}).click();
    await page.locator('.e-row-responsive').waitFor({state:'detached'});
    await table(2);
    for (const control of await page.locator('header a:visible,header button:visible').all()) {
        const box = await control.boundingBox();
        assert.ok(box && box.x >= 0 && box.x + box.width <= 390, await control.innerText());
    }
    await page.locator('.mobile-view').click();
    await page.getByRole('navigation',{name:'Switch view'}).getByText('Line').click();
    await page.waitForURL(/\/line\?v=1&ropes=1192,1193/);
    await page.locator('svg[id$="_svg"]').first().waitFor();
    await page.getByRole('button', { name: 'Menu', exact: true }).click();
    await page.getByRole('button', { name: 'Show Options' }).click();
    await filters.waitFor();
    assert.ok(await filters.evaluate(el => el.parentElement.offsetHeight <= 32));
    await filters.click();
    await page.waitForURL(url => !url.searchParams.has('ropes'));
    await pick.waitFor();
    assert.ok(await pick.evaluate(el => el.parentElement.offsetHeight <= 32));
    await pick.click();
    await page.waitForURL(/ropes=1192,1193/);
    await page.getByRole('button', { name: 'Close options' }).click();
    await page.getByRole('button', { name: 'Menu', exact: true }).click();
    await page.getByRole('button', { name: 'Show Options' }).waitFor();
    await page.getByRole('link', { name: 'About', exact: true }).click();
    await page.waitForURL(base + '/about');
    await copy.waitFor({ state: 'detached' });
    await page.getByRole('link', { name: 'RopeParison', exact: true }).click();
    await rows.nth(2).waitFor();
    await page.setViewportSize({width: 320, height: 740});
    assert.ok(await page.locator('header').evaluate(el => el.scrollWidth <= 320 && el.offsetHeight < 65));
    assert.deepEqual(issues, []);
    console.log('PASS mobile navigation');

    await page.setViewportSize({ width: 1280, height: 800 });
    await page.goto(base + '/ropeList', { waitUntil: 'domcontentloaded' });
    await page.locator('tbody tr').nth(5).waitFor();
    assert.equal(await page.locator('script[src*="jquery"], script[src*="popper"], script[src*="bootstrap"]').count(), 0);
    await page.getByRole('button', { name: 'Next', exact: true }).click();
    await page.getByText(/Page 2/).waitFor();
    const columns = page.locator('summary').filter({ hasText: 'Column Visibility' });
    await columns.press('Enter');
    await page.locator('input[id="RopeId"]').check();
    await page.locator('th').filter({ hasText: 'Rope ID' }).waitFor();
    await columns.click();
    assert.equal(await page.locator('input[id="RopeId"]').isVisible(), false);
    await page.goto(base + '/testAdd', { waitUntil: 'domcontentloaded' });
    await page.getByText(/nothing at this address/).waitFor();
    assert.deepEqual(issues, []);
    console.log('PASS legacy list paging, keyboard column control and demo removal');
}

(async () => {
    const browser = await chromium.launch({ channel: process.env.BROWSER_CHANNEL || 'msedge' });
    try { await run(browser); }
    finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
