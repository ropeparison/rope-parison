// Run against a local instance that serves the built mobile UI and the imported dataset. Reads only.
// Set SCREENSHOTS to a folder to keep an image of each screen.
const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const path = require('node:path');
const base = process.env.ROPEPARISON_URL || 'http://localhost:5169';
assert.match(base, /^http:\/\/(localhost|127\.0\.0\.1):\d+$/);
const issues = [];

async function check(browser, name, options) {
    const context = await browser.newContext(options);
    const page = await context.newPage();
    page.setDefaultTimeout(12000);
    page.on('pageerror', e => issues.push(name + ': ' + e.message));
    page.on('console', m => m.type() === 'error' && issues.push(name + ': ' + m.text()));
    const cards = page.locator('.card');
    const tab = title => page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: title });
    // Rendering follows each change shortly after, so wait for the expected count.
    async function until(locator, expected, message) {
        for (const end = Date.now() + 8000; ;) {
            const count = await locator.count();
            if (expected(count)) return count;
            assert.ok(Date.now() < end, `${name}: ${message}, found ${count}`);
            await page.waitForTimeout(50);
        }
    }
    async function screen(title) {
        const { scroll, client } = await page.evaluate(() => ({
            scroll: document.documentElement.scrollWidth, client: document.documentElement.clientWidth }));
        assert.ok(scroll <= client, `${name} ${title} scrolls sideways: ${scroll} > ${client}`);
        const small = await page.evaluate(() => [...document.querySelectorAll('button, select, input:not([type=checkbox]), .tabs a')]
            .filter(e => e.offsetParent && e.getBoundingClientRect().height < 43.5).map(e => e.outerHTML.slice(0, 80)));
        assert.deepEqual(small, [], `${name} ${title} has small touch targets`);
        if (process.env.SCREENSHOTS) await page.screenshot({ path: path.join(process.env.SCREENSHOTS, `${name}-${title}.png`) });
    }

    // List, search, category and sheet filters.
    await page.goto(base + '/');
    await cards.first().waitFor();
    const total = await cards.count();
    assert.ok(total > 100);
    if (name === 'phone') assert.ok((await cards.first().boundingBox()).height < 145, 'test notes should fit on one line');
    await screen('list');
    const search = page.getByRole('searchbox');
    await search.fill('core protect');
    await until(cards, n => n > 0 && n < 10, 'expected a few matches');
    assert.match(await cards.first().innerText(), /Core Protect/i);
    await page.getByRole('button', { name: 'Clear filters' }).click();
    await until(cards, n => n === total, 'expected every rope');
    await page.getByRole('button', { name: 'Single', exact: true }).click();
    const singles = await until(cards, n => n > 0 && n < total, 'expected only single ropes');
    await page.getByRole('button', { name: /^Filters/ }).click();
    const sheet = page.getByRole('dialog');
    await sheet.getByLabel('Sort by').selectOption('diameterMm');
    await sheet.getByLabel('To', { exact: true }).first().fill('9.5');
    await sheet.getByRole('button', { name: 'Thickest first' }).click();
    await screen('filters');
    await sheet.getByRole('button', { name: /^Show \d+ rope/ }).click();
    await until(cards, n => n > 0 && n < singles, 'expected thin single ropes');
    assert.match(await cards.first().innerText(), /9\.5 mm/);
    await screen('filtered');
    await page.getByRole('button', { name: 'Clear filters' }).click();

    // A rope's own page, then back to the same place in the list.
    await cards.nth(30).scrollIntoViewIfNeeded();
    const before = await page.evaluate(() => scrollY);
    await cards.nth(30).getByRole('link').click();
    await page.getByRole('link', { name: 'Suggest an edit' }).waitFor();
    await page.goBack();
    await cards.first().waitFor();
    await page.waitForFunction(y => Math.abs(scrollY - y) < 200, before);
    await page.goto(base + '/rope/1035');
    await page.getByText('0.88 mm').waitFor();
    await screen('rope');

    // The edit form starts from the rope's values. Sending it unchanged saves nothing.
    await page.getByRole('link', { name: 'Suggest an edit' }).click();
    await page.waitForURL(base + '/rope/1035/edit');
    const send = page.getByRole('button', { name: /^Send/ });
    await send.waitFor();
    assert.notEqual(await page.getByLabel('Diameter').inputValue(), '');
    await screen('edit');
    await send.click();
    await page.getByText('Nothing has changed').waitFor();
    // Correcting a rope that isn't there, then a new rope: the category decides which tests are asked for.
    await page.goto(base + '/rope/999999/edit');
    await page.getByRole('heading', { name: 'The form didn’t load' }).waitFor();
    issues.splice(0, issues.length, ...issues.filter(i => !/^\S+: Failed to load resource.*404/.test(i)));
    await page.goto(base + '/');
    await page.getByRole('link', { name: 'Add it' }).click();
    await page.waitForURL(base + '/add');
    await page.getByLabel('Category').selectOption('half');
    await until(page.getByRole('group', { name: 'Impact force' }).getByRole('textbox'), n => n === 1, 'expected one half rope test');
    await page.getByLabel('Category').selectOption('triple');
    await until(page.getByRole('group', { name: 'Impact force' }).getByRole('textbox'), n => n === 3, 'expected three triple rope tests');
    await send.click();
    await page.getByText('Enter a name.').waitFor();
    await page.waitForFunction(() => document.activeElement?.getAttribute('aria-describedby') === 'name-error');
    await screen('add');
    await page.goto(base + '/rope/999999');
    await page.getByRole('heading', { name: 'Rope not found' }).waitFor();

    // A shared comparison, its limit and its address.
    await page.goto(base + '/compare?ropes=1192,1193,1035,1072');
    await page.locator('.compare thead th').nth(3).waitFor();
    // The names stay in view, and leave most of a small screen for the numbers.
    await page.getByText('Density').scrollIntoViewIfNeeded();
    const names = await page.locator('.compare thead th').first().boundingBox();
    assert.ok(Math.abs(names.y) < 2 && names.height < 100, `${name}: names at ${names.y}, ${names.height} high`);
    await screen('compare4');
    await tab('Ropes').click();
    await cards.first().waitFor();
    assert.ok(await page.getByRole('button', { name: /^Compare/, pressed: false }).first().isDisabled());
    await tab('Compare').click();
    await page.getByRole('button', { name: /^Remove/ }).last().click();
    await page.waitForURL(url => decodeURIComponent(url.search) === '?ropes=1192,1193,1035');
    await page.getByRole('button', { name: /^Remove/ }).last().click();
    await page.waitForURL(url => decodeURIComponent(url.search) === '?ropes=1192,1193');
    await page.reload();
    await until(page.locator('.compare thead th'), n => n === 2, 'expected two ropes');
    await screen('compare');

    // Chart: every plotted rope, picking a point, and changing an axis.
    await tab('Chart').click();
    const points = page.locator('.plot circle:not(.chosen):not(.ring)');
    await points.first().waitFor();
    await until(points, n => n === total, 'expected a point for every rope');
    await page.waitForFunction(() => document.querySelector('.plot svg').clientWidth === document.querySelector('.plot').clientWidth);
    const box = await points.nth(40).boundingBox();
    await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2);
    await page.locator('.picked li').first().waitFor();
    await screen('chart');
    await page.getByLabel('Up').selectOption('impactForce80kgOneStrandKn');
    await page.getByText(/without both values are left out/).waitFor();
    await until(points, n => n > 0 && n < total, 'expected fewer points');

    // Each site links to the other. The chart has to return through a full page load.
    await page.getByRole('link', { name: 'Classic site' }).click();
    await page.waitForURL(base + '/ropes');
    await page.locator('.e-grid .e-row').first().waitFor();
    await page.getByRole('button', { name: 'Menu' }).click();
    await page.getByRole('link', { name: 'New site' }).click();
    await page.waitForURL(base + '/');
    await until(cards, n => n === total, 'expected the new site');
    await context.close();
}

(async () => {
    const browser = await chromium.launch({ channel: process.env.BROWSER_CHANNEL || 'msedge' });
    try {
        const phone = { hasTouch: true, isMobile: true };
        await Promise.all([
            check(browser, 'phone', { ...phone, viewport: { width: 390, height: 844 } }),
            check(browser, 'small-dark', { ...phone, viewport: { width: 320, height: 640 }, colorScheme: 'dark' }),
            check(browser, 'desktop', { viewport: { width: 1280, height: 800 } })
        ]);
        assert.deepEqual(issues, []);
        console.log('Mobile UI checks passed.');
    } finally {
        await browser.close();
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
