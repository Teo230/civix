import assert from 'node:assert/strict';
import { readFile, writeFile } from 'node:fs/promises';
import { chromium } from 'playwright';

const stage = process.argv[2];
assert(['new', 'restart', 'restore', 'env'].includes(stage));
const url = process.env.TEST_URL || 'http://127.0.0.1:8080';
const archive = process.env.TEST_ARCHIVE;
const token = process.env.CIVIX_SETUP_TOKEN;
const email = 'admin@example.test';
const password = 'Test-only-020!';
const name = 'Gruppo Civix Test';
const logo = await readFile(new URL('../src/Civix.Web/wwwroot/civix-192.png', import.meta.url));

const context = await chromium.launchPersistentContext('', {
    channel: process.env.BROWSER_CHANNEL || 'chromium', baseURL: url, colorScheme: 'light'
});
try {
    const page = await context.newPage();
    page.on('pageerror', error => console.error(error.message));
    page.setDefaultTimeout(15000);
    const input = key => page.locator('[name="' + key + '"]');
    const click = text => page.getByRole('button', { name: text }).click();
    const visible = text => page.getByText(text, { exact: true }).waitFor();
    const submit = async path => {
        const response = page.waitForResponse(r => r.url().endsWith(path));
        await page.locator('form.sheet button[type=submit], form.sheet button:not([type])').click();
        assert.equal((await response).status(), 302);
    };
    async function setup(code, backup) {
        if (backup) {
            await input('mode').filter({ visible: true }).last().check();
            await input('backup').setInputFiles({ name: 'test.json', mimeType: 'application/json', buffer: backup });
        }
        await input('token').fill(code);
        await click('Continua');
        await input('email').fill(email);
        await input('password').fill(password);
        if (!backup) {
            await click('Continua');
            await input('name').fill(name);
            await click('Continua');
            await input('heading').fill('Unità di prova');
            for (const key of ['logo', 'icon'])
                await input(key).setInputFiles({ name: key + '.png', mimeType: 'image/png', buffer: logo });
        }
        await submit('/azioni/configura');
    }

    await page.goto('/');
    for (const path of ['/diagnostica', '/associazione', '/configurazione.json']) {
        const r = await context.request.get(path, { maxRedirects: 0 });
        assert([302, 401, 403].includes(r.status()), path + ' accessible without authentication');
    }
    const post = await context.request.post('/azioni/configura', { form: { token } });
    assert.equal(post.status(), 400);

    if (stage === 'new') {
        await setup('incorrect');
        await visible('Codice di installazione errato.');
        await setup(token);
    }
    if (stage === 'restore') {
        await setup(token, Buffer.from('{"Version":2}'));
        await page.getByRole('alert').waitFor();
        await setup(token, await readFile(archive));
    }
    await visible('Accedi a Civix');
    const csrf = await input('__RequestVerificationToken').inputValue();
    const replay = await context.request.post('/azioni/configura', {
        form: { token, __RequestVerificationToken: csrf }, maxRedirects: 0
    });
    assert.equal(replay.status(), 409);
    await input('email').fill(email);
    await input('password').fill(password);
    await submit('/azioni/accedi');
    await page.getByRole('heading', { name, exact: true }).waitFor();

    await page.locator('#theme').selectOption('dark');
    await page.reload();
    assert.equal(await page.locator('html').getAttribute('data-bs-theme'), 'dark');
    await page.locator('#theme').selectOption('auto');
    assert.equal(await page.locator('html').getAttribute('data-bs-theme'), 'light');
    await page.locator('#toggle').click();
    assert.equal(await page.locator('#sidebar').isVisible(), false);
    await page.locator('#toggle').click();
    await page.locator('#sidebar').getByText('Associazione').click();
    await visible('Volontario');
    if (stage === 'new') {
        await input('heading').fill('Nucleo di prova');
        await input('color').fill('#206040');
        await submit('/azioni/identita');
        await visible('Modifiche salvate.');
    }
    if (stage !== 'env') {
        await visible('Nucleo di prova');
        assert.equal(await input('color').inputValue(), '#206040');
    }
    await page.setViewportSize({ width: 375, height: 812 });
    await page.locator('#theme').selectOption('dark');
    await page.locator('.mobile-nav summary').click();
    await visible('Modifica identità');
    await page.locator('.mobile-nav summary').click();
    await page.locator('.mobile-nav').getByText('Stato').click();
    await visible('Connesso');
    assert.equal(await page.locator('html').getAttribute('data-bs-theme'), 'dark');
    await visible('Scrivibile');
    await page.getByText(/Schema PostgreSQL e archivio verificati/).waitFor();
    await page.locator('#refresh:enabled').waitFor();
    await click('Aggiorna');
    for (let attempt = 0; attempt < 12 && !await page.getByText(/Regolare/).isVisible(); attempt++) {
        await new Promise(resolve => setTimeout(resolve, 1000));
        await click('Aggiorna');
    }
    await page.getByText(/Regolare/).waitFor();
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    const manifest = await (await context.request.get('/manifest.webmanifest')).json();
    assert.equal(manifest.display, 'standalone');
    for (const icon of manifest.icons) assert((await context.request.get(icon.src)).ok());
    await page.evaluate(() => navigator.serviceWorker.ready.then(() => true));
    const cdp = await context.newCDPSession(page);
    const { installabilityErrors } = await cdp.send('Page.getInstallabilityErrors');
    assert.deepEqual(installabilityErrors, []);
    if (stage === 'new' && process.env.GITHUB_ACTIONS) {
        const manifestId = url + '/';
        await cdp.send('PWA.install', { manifestId, installUrlOrBundleUrl: manifestId });
        try {
            const app = await cdp.send('PWA.launch', { manifestId });
            assert(app.targetId);
        } finally {
            await cdp.send('PWA.uninstall', { manifestId });
        }
    }
    if (stage !== 'env') {
        const image = await context.request.get(await page.locator('.identity img').getAttribute('src'));
        assert.deepEqual(await image.body(), logo);
        const snapshot = await (await context.request.get('/configurazione.json')).json();
        assert.equal(snapshot.Brand.Name, name);
        assert.equal(snapshot.Brand.Logo, logo.toString('base64'));
        assert(!JSON.stringify(snapshot).includes(password));
        if (stage === 'new') {
            await writeFile(archive, JSON.stringify(snapshot));
        } else {
            const original = JSON.parse(await readFile(archive, 'utf8'));
            assert.deepEqual(snapshot.Brand, original.Brand);
            assert.deepEqual(snapshot.Roles.sort(), original.Roles.sort());
            assert.equal(snapshot.Schedule.IntervalMinutes, original.Schedule.IntervalMinutes);
            if (Date.parse(original.Schedule.NextRunUtc) > Date.now()) {
                assert.equal(snapshot.Schedule.NextRunUtc, original.Schedule.NextRunUtc);
            } else {
                assert(Date.parse(snapshot.Schedule.LastRunUtc) >= Date.parse(original.Schedule.NextRunUtc));
                assert.equal(snapshot.Schedule.Succeeded, true);
            }
        }
    }
    await page.locator('.mobile-nav').getByText('Moduli').click();
    await visible('Panoramica dei moduli');
    await click('Esci');
    await visible('Accedi a Civix');
    await context.setOffline(true);
    await page.reload();
    await page.getByText(/Civix richiede una connessione/).waitFor();
    console.log(stage + ' OK');
} finally {
    await context.close();
}
