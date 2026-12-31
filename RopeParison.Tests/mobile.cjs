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
    // The first part uses the cards, which every size has. The table is checked at the end.
    const cardLayout = () => localStorage.getItem('ropeparison.layout') ?? localStorage.setItem('ropeparison.layout', 'cards');
    await context.addInitScript(cardLayout);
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
    // Each category shows the rope end marks for its certified uses. On a phone the buttons show only
    // those, fit in one row, and keep their names for screen readers.
    const categories = page.getByRole('group', { name: 'Rope category' });
    for (const [label, uses] of [['Single', ['single']], ['Half', ['half']], ['Twin', ['twin']],
        ['Half and twin', ['half', 'twin']], ['Triple', ['single', 'half', 'twin']]]) {
        const chip = categories.getByRole('button', { name: label, exact: true });
        assert.deepEqual(await chip.locator('svg').evaluateAll(all => all.map(e => e.dataset.use)), uses);
        assert.equal((await chip.locator('.name').boundingBox()).width > 1, name === 'desktop');
        await chip.click();
        await until(cards, n => n > 0 && n < total, 'expected one category');
        const card = cards.first().getByRole('link');
        assert.ok((await card.innerText()).includes(label));
        assert.equal(await card.locator('svg').count(), uses.length);
        await chip.click();
        await until(cards, n => n === total, 'expected every rope');
    }
    assert.ok(await categories.evaluate(e => e.scrollWidth <= e.clientWidth), name + ': category buttons need scrolling');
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
    // Correct a limit one key at a time, because rewriting the field would move the cursor.
    const range = legend => sheet.getByRole('group', { name: legend });
    const limit = range(/^Diameter/).getByLabel('To', { exact: true });
    // The arrows start from the number shown in an empty box, by keyboard and by mouse.
    for (const [label, key, sign] of [['From', 'ArrowUp', 1], ['To', 'ArrowDown', -1], ['From', 'ArrowDown', -1], ['To', 'ArrowUp', 1]]) {
        const box = range(/^Diameter/).getByLabel(label, { exact: true });
        const shown = Number(await box.getAttribute('placeholder'));
        await box.focus();
        for (const presses of [1, 2]) {
            await page.keyboard.press(key);
            assert.equal(await box.inputValue(), String(Number((shown + sign * presses * 0.1).toFixed(1))));
            await page.waitForTimeout(60);
        }
        await box.fill('');
        await page.waitForTimeout(60);
        if (name === 'desktop') {
            const { x, y, width, height } = await box.boundingBox();
            await page.mouse.click(x + width - 21, y + height / 2 + (sign > 0 ? -5 : 5));
            assert.equal(await box.inputValue(), String(Number((shown + sign * 0.1).toFixed(1))));
            await box.fill('');
            await page.waitForTimeout(60);
        }
    }
    await limit.click();
    await page.keyboard.type('9.7', { delay: 60 });
    await page.keyboard.press('Backspace', { delay: 60 });
    await page.waitForTimeout(100);
    await page.keyboard.type('5', { delay: 60 });
    assert.equal(await limit.inputValue(), '9.5');
    await sheet.getByRole('button', { name: 'Thickest first' }).click();
    await screen('filters');
    await sheet.getByRole('button', { name: /^Show \d+ rope/ }).click();
    await until(cards, n => n > 0 && n < singles, 'expected thin single ropes');
    assert.match(await cards.first().innerText(), /9\.5 mm/);
    await screen('filtered');
    await page.getByRole('button', { name: 'Clear filters' }).click();

    // Any other measurement can be added. Ropes without that figure drop out, and cards show it.
    await until(cards, n => n === total, 'expected every rope');
    await page.getByRole('button', { name: /^Filters/ }).click();
    const more = sheet.getByLabel('Filter by another measurement');
    await more.selectOption('sheathPercentage');
    await range(/^Sheath share/).getByLabel('From', { exact: true }).fill('40');
    await range(/^Sheath share/).getByText(/\d+ of \d+ ropes have this figure/).waitFor();
    assert.equal(await more.locator('option[value=sheathPercentage]').count(), 0);
    await screen('ranges');
    await sheet.getByRole('button', { name: /^Show \d+ rope/ }).click();
    const sheathed = await until(cards, n => n > 0 && n < total, 'expected ropes with a thick sheath');
    await until(cards.filter({ hasText: 'Sheath share' }), n => n === sheathed, 'expected the figure on each card');
    await screen('ranged');
    // Emptying the range keeps its fields, and brings every rope back.
    await page.getByRole('button', { name: /^Filters/ }).click();
    await range(/^Sheath share/).getByLabel('From', { exact: true }).fill('');
    await until(cards, n => n === total, 'expected every rope');
    assert.ok(await range(/^Sheath share/).isVisible());
    await sheet.getByRole('button', { name: /^Show \d+ rope/ }).click();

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
    // Rope 1060 has an edit waiting in the imported dataset. Rope 1035 has none.
    assert.equal(await page.getByRole('heading', { name: 'Edits already waiting' }).count(), 0);
    await page.goto(base + '/rope/1060/edit');
    await page.getByRole('heading', { name: 'Edits already waiting' }).waitFor();
    assert.ok(await page.locator('.waiting dd').count() > 0);
    await screen('waiting');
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

    // A shared comparison, its address, and picking more ropes than fit side by side.
    await page.goto(base + '/compare?ropes=1192,1193,1035,1072');
    await page.locator('.compare thead th').nth(3).waitFor();
    // The names stay in view, and leave most of a small screen for the numbers.
    await page.getByText('Density').scrollIntoViewIfNeeded();
    const names = await page.locator('.compare thead th').first().boundingBox();
    assert.ok(Math.abs(names.y) < 2 && names.height < 100, `${name}: names at ${names.y}, ${names.height} high`);
    await screen('compare4');
    await tab('Ropes').click();
    await cards.first().waitFor();
    const fifth = page.getByRole('button', { name: /^Pick /, pressed: false }).first();
    const added = (await fifth.getAttribute('aria-label')).slice(5);
    await fifth.click();
    await tab('Compare').click();
    await page.getByText('Showing 4 of your 5 picks').click();
    await screen('compare-picks');
    await page.getByRole('button', { name: /^Show / }).click();
    await page.waitForFunction(text => document.querySelector('.compare thead th').innerText.replace(/\s+/g, ' ').trim() === text, added);
    await page.getByRole('button', { name: /^Remove/ }).first().click();
    await page.waitForURL(url => decodeURIComponent(url.search) === '?ropes=1192,1193,1035,1072');
    await page.getByRole('button', { name: /^Remove/ }).last().click();
    await page.waitForURL(url => decodeURIComponent(url.search) === '?ropes=1192,1193,1035');
    await page.getByRole('button', { name: /^Remove/ }).last().click();
    await page.waitForURL(url => decodeURIComponent(url.search) === '?ropes=1192,1193');
    await page.reload();
    await until(page.locator('.compare thead th'), n => n === 2, 'expected two ropes');
    await screen('compare');

    // Chart: every plotted rope, picking a point, and changing an axis.
    await tab('Chart').click();
    const points = page.locator('.plot .point');
    await points.first().waitFor();
    await until(points, n => n === total, 'expected a point for every rope');
    await page.waitForFunction(() => document.querySelector('.plot svg').clientWidth === document.querySelector('.plot').clientWidth);
    // Single, half and twin have a colour each. Half and twin combines two, and triple is a triangle.
    const legend = page.getByRole('list', { name: 'Colours' });
    assert.deepEqual((await legend.getByRole('listitem').allInnerTexts()).map(t => t.trim()),
        ['Single', 'Half', 'Twin', 'Half and twin', 'Triple', 'Your picks']);
    const fills = await page.evaluate(() => ['.single circle', '.half circle', '.twin circle', '.triple path', '.halfTwin circle', '.halfTwin path']
        .map(s => getComputedStyle(document.querySelector('.plot ' + s)).fill));
    assert.equal(new Set(fills.slice(0, 4)).size, 4);
    assert.deepEqual(fills.slice(4), fills.slice(1, 3));
    // The rope end marks in the legend use the same colours.
    const ends = await legend.locator('app-rope-symbols svg').evaluateAll(all => all.map(e => getComputedStyle(e).stroke));
    assert.deepEqual(ends, [0, 1, 2, 1, 2, 3, 3, 3].map(i => fills[i]));
    assert.equal(await page.locator('.plot .chosen').count(), 2);
    const box = await points.nth(40).boundingBox();
    await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2);
    await page.locator('.picked li').first().waitFor();
    await screen('chart');
    // Only the picked ropes, then all of them again.
    const only = page.getByRole('checkbox', { name: /^Only my picks/ });
    // It shares a line with the count.
    const [count, tick] = [await page.locator('.charthead .summary').boundingBox(), await only.boundingBox()];
    assert.ok(tick.x > count.x + count.width && tick.y < count.y + count.height && tick.y + tick.height > count.y);
    await only.check();
    await until(points, n => n === 2, 'expected only the picks');
    await page.waitForURL(url => decodeURIComponent(url.search) === '?ropes=1192,1193');
    await screen('chart-picks');
    await page.reload();
    await until(points, n => n === 2, 'expected the picks after a reload');
    await only.uncheck();
    await until(points, n => n === total, 'expected every rope again');
    await page.getByLabel('Up').selectOption('impactForce80kgOneStrandKn');
    await page.getByText(/without both values are left out/).waitFor();
    const plotted = await until(points, n => n > 0 && n < total, 'expected fewer points');
    // The sheet starts with the chosen axes.
    await page.getByRole('button', { name: /^Filters/ }).click();
    assert.match(await sheet.getByRole('group').nth(1).innerText(), /^Impact force, 80 kg, one strand \(kN\)/);
    await range(/^Impact force, 80 kg, one strand/).getByLabel('To', { exact: true }).fill('8.5');
    await screen('chart-filters');
    await sheet.getByRole('button', { name: /^Show \d+ rope/ }).click();
    await until(points, n => n > 0 && n < plotted, 'expected only soft catches');
    await screen('chart-ranged');
    // A range survives a change of axis, and stays in the sheet so it can be removed.
    await page.getByLabel('Up').selectOption('massPerMetreGrams');
    await page.getByRole('button', { name: /^Filters/ }).click();
    assert.equal(await range(/^Impact force, 80 kg, one strand/).getByLabel('To', { exact: true }).inputValue(), '8.5');
    await sheet.getByRole('button', { name: 'Clear all' }).click();
    await until(range(/^Impact force, 80 kg, one strand/).locator('input:placeholder-shown'), n => n === 2, 'expected empty limits');
    await sheet.getByRole('button', { name: /^Show \d+ rope/ }).click();
    await until(points, n => n === total, 'expected every point again');

    // The address follows the list and chart, so a copied link opens the same view for someone else.
    const query = () => decodeURIComponent(new URL(page.url()).search);
    async function address(expected) {
        for (const end = Date.now() + 8000; query() !== expected; await page.waitForTimeout(50))
            assert.ok(Date.now() < end, `${name}: expected ${expected}, found ${query()}`);
    }
    async function openShared(layout = 'cards') {
        await page.evaluate(() => {
            window.shared = null;
            const keep = url => { window.shared = url; };
            Object.defineProperty(navigator, 'share', { configurable: true, value: async data => keep(data.url) });
            Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText: async url => keep(url) } });
        });
        await page.getByRole('button', { name: 'Share', exact: true }).click();
        const link = await page.waitForFunction(() => window.shared).then(h => h.jsonValue());
        assert.equal(link, page.url());
        if (name === 'desktop') {
            await page.getByText('Link copied').waitFor();
            await screen('shared');
        }
        const other = await browser.newContext(options);
        if (layout === 'cards') await other.addInitScript(cardLayout);
        const visitor = await other.newPage();
        visitor.on('pageerror', e => issues.push(name + ' shared: ' + e.message));
        await visitor.goto(link);
        return { visitor, close: () => other.close() };
    }
    await tab('Ropes').click();
    await until(cards, n => n === total, 'expected every rope');
    await page.getByRole('button', { name: /^Filters/ }).click();
    await sheet.getByLabel('Sort by').selectOption('massPerMetreGrams');
    await sheet.getByRole('button', { name: 'Heaviest first' }).click();
    await range(/^Diameter/).getByLabel('To', { exact: true }).fill('9.5');
    await sheet.getByRole('button', { name: /^Show \d+ rope/ }).click();
    await page.getByRole('button', { name: 'Single', exact: true }).click();
    // Typing isn't disturbed while the address catches up, and stays on the same place in history.
    const visits = await page.evaluate(() => history.length);
    await search.click();
    await page.keyboard.type('pro dry ', { delay: 40 });
    await address('?q=pro dry&category=single&diameter=-9.5&sort=weight-desc');
    assert.equal(await search.inputValue(), 'pro dry ');
    await search.fill('');
    await address('?category=single&diameter=-9.5&sort=weight-desc');
    assert.equal(await page.evaluate(() => history.length), visits);
    // The ropes and their order. The pick buttons differ, because a link to the list doesn't carry those.
    const links = where => where.locator('.card a').allInnerTexts();
    const listed = await links(page);
    assert.ok(listed.length > 0 && listed.length < singles);
    let shared = await openShared();
    await shared.visitor.locator('.card').first().waitFor();
    assert.deepEqual(await links(shared.visitor), listed);
    await shared.close();
    // The chart takes the same filters and adds its axes.
    await tab('Chart').click();
    await page.getByLabel('Up').selectOption('impactForce80kgOneStrandKn');
    await address('?category=single&diameter=-9.5&y=impact-80');
    const drawn = await points.count();
    shared = await openShared();
    await shared.visitor.locator('.plot .point').first().waitFor();
    assert.equal(await shared.visitor.locator('.plot .point').count(), drawn);
    assert.equal(await shared.visitor.getByLabel('Up').inputValue(), 'impactForce80kgOneStrandKn');
    await shared.close();
    // Back returns to the list as it was, in its order.
    await page.goBack();
    await cards.first().waitFor();
    await address('?category=single&diameter=-9.5&sort=weight-desc');
    assert.deepEqual(await links(page), listed);

    // Wide screens can show the list as a table, which is what a new visitor gets.
    // Phones start with cards, whatever a wide screen chose, and have a link to the table below them.
    const layouts = page.getByRole('group', { name: 'Layout' });
    if (name !== 'desktop') {
        assert.equal(await layouts.count(), 0);
        await page.evaluate(() => localStorage.setItem('ropeparison.layout', 'table'));
        await page.goto(base + '/?columns=brand,area');
        await until(cards, n => n === total, 'expected cards on a phone');
        await page.evaluate(() => localStorage.setItem('ropeparison.layout', 'cards'));
        const rows = page.locator('.ropes tbody tr');
        await page.getByRole('button', { name: 'Show ropes as a table' }).click();
        await until(rows, n => n === total, 'expected the table on a phone');
        assert.equal(await page.evaluate(() => scrollY), 0);
        await screen('small-table');
        // Names leave room for the figures, and stay in view beside them.
        const table = page.getByRole('region', { name: 'Ropes table' });
        const first = page.locator('.ropes thead th').first();
        await table.evaluate(e => e.scrollTo(80, 400));
        const [edge, rope] = [await table.boundingBox(), await first.boundingBox()];
        assert.ok(Math.abs(rope.x - edge.x) < 2 && rope.width < edge.width * 0.65);
        await page.reload();
        await until(rows, n => n === total, 'expected the choice to be remembered');
        await page.getByRole('button', { name: 'Cards', exact: true }).click();
        await until(cards, n => n === total, 'expected cards again');
        await page.getByRole('button', { name: 'Show ropes as a table' }).click();
        await page.getByRole('button', { name: 'Show ropes as cards' }).click();
        await until(cards, n => n === total, 'expected cards from the link too');
    } else {
        await layouts.getByRole('button', { name: 'Table' }).click();
        await page.getByRole('button', { name: 'Clear filters' }).click();
        const rows = page.locator('.ropes tbody tr');
        const heading = title => page.locator('.ropes thead th').filter({ hasText: title });
        await until(rows, n => n === total, 'expected a row for every rope');
        assert.ok(await heading('Impact force').count() === 3);
        // Single ropes have one test each, so the other columns go.
        await page.getByRole('button', { name: 'Single', exact: true }).click();
        await until(rows, n => n === singles, 'expected single ropes');
        await until(heading('Impact force'), n => n === 1, 'expected one impact force test');
        const column = async title => {
            const at = await heading(title).evaluate(e => e.cellIndex);
            return rows.evaluateAll((all, i) => all.map(r => r.cells[i].innerText), at);
        };
        const isSorted = (values, sign) => {
            const known = values.filter(v => v !== '–').map(Number);
            assert.ok(known.length > 10 && known.every(Number.isFinite));
            assert.ok(known.every((v, i) => !i || (v - known[i - 1]) * sign >= 0));
            assert.ok(values.slice(known.length).every(v => v === '–'), 'unknown values should be last');
        };
        // Both layouts leave the same gap under the buttons.
        const gap = async below => {
            const [top, bottom] = [await page.locator('.layouts').boundingBox(), await page.locator(below).first().boundingBox()];
            return Math.round(bottom.y - top.y - top.height);
        };
        const tableGap = await gap('.tablebox');
        await page.getByRole('button', { name: 'Cards', exact: true }).click();
        await page.locator('.cards .card').first().waitFor();
        assert.equal(await gap('.cards'), tableGap);
        await page.getByRole('button', { name: 'Table', exact: true }).click();
        await rows.first().waitFor();
        await heading('Impact force').getByRole('button').click();
        await address('?category=single&sort=impact-80');
        isSorted(await column('Impact force'), 1);
        assert.equal(await heading('Impact force').getAttribute('aria-sort'), 'ascending');
        await heading('Impact force').getByRole('button').click();
        await address('?category=single&sort=impact-80-desc');
        isSorted(await column('Impact force'), -1);
        // A third choice removes the order, and one more starts again.
        await heading('Impact force').getByRole('button').click();
        await address('?category=single');
        assert.equal(await heading('Impact force').getAttribute('aria-sort'), null);
        assert.equal(await page.locator('.ropes thead th').first().getAttribute('aria-sort'), 'ascending');
        await heading('Impact force').getByRole('button').click();
        await address('?category=single&sort=impact-80');
        await heading('Impact force').getByRole('button').click();
        await address('?category=single&sort=impact-80-desc');
        // Choose columns. The one used to sort can't be removed.
        await page.getByRole('button', { name: 'Columns' }).click();
        const picker = page.getByRole('dialog', { name: 'Columns' });
        assert.ok(await picker.getByLabel('Impact force, 80 kg, one strand').isDisabled());
        await picker.getByLabel('Static elongation, 80 kg, one strand').uncheck();
        await picker.getByLabel('Cross-section').check();
        await screen('columns');
        await picker.getByRole('button', { name: 'Done' }).click();
        await until(heading('Static elongation'), n => n === 0, 'expected the column to go');
        await until(heading('Cross-section'), n => n === 1, 'expected the new column');
        await page.waitForURL(url => /columns=brand,category,diameter,weight,impact-80,drops-80,dynamic-80,.*area$/.test(decodeURIComponent(url.search)));
        // The names and headings stay in view while the numbers scroll.
        const table = page.getByRole('region', { name: 'Ropes table' });
        await page.setViewportSize({ width: 920, height: 700 });
        await table.evaluate(e => e.scrollTo(300, 1200));
        const edge = await table.boundingBox();
        const name1 = await page.locator('.ropes thead th').first().boundingBox();
        assert.ok(Math.abs(name1.x - edge.x) < 2 && Math.abs(name1.y - edge.y) < 2);
        await screen('table');
        // Back returns to the same place in the table.
        const place = await table.evaluate(e => [e.scrollLeft, e.scrollTop]);
        assert.ok(place[0] > 100 && place[1] > 1000);
        const middle = await rows.evaluateAll((all, y) => all.findIndex(r => r.getBoundingClientRect().top > y), edge.y + 200);
        await rows.nth(middle).getByRole('link').click();
        await page.getByRole('link', { name: 'Suggest an edit' }).waitFor();
        await page.goBack();
        await rows.first().waitFor();
        await page.waitForFunction(([x, y]) => {
            const e = document.querySelector('.tablebox');
            return Math.abs(e.scrollLeft - x) < 2 && Math.abs(e.scrollTop - y) < 2;
        }, place);
        await page.setViewportSize(options.viewport);
        // The tick boxes share the picks, and go past the four that fit side by side.
        const free = page.locator('.ropes tbody input:not(:checked)');
        const picked = page.locator('.tabs .count');
        for (let count = Number(await picked.innerText()); count < 6; count++) {
            await free.first().click();
            await until(picked.filter({ hasText: String(count + 1) }), n => n === 1, 'expected another pick');
        }
        assert.ok(await free.first().isEnabled());
        const shown = await page.locator('.ropes tbody').innerText();
        shared = await openShared('table');
        await shared.visitor.locator('.ropes tbody tr').first().waitFor();
        assert.equal(await shared.visitor.locator('.ropes tbody').innerText(), shown);
        await shared.close();
        // The layout is remembered.
        await page.reload();
        await rows.first().waitFor();
        await layouts.getByRole('button', { name: 'Cards' }).click();
        await until(cards, n => n === singles, 'expected cards again');
    }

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
