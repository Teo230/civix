import assert from 'node:assert/strict';
import { readFile, writeFile } from 'node:fs/promises';
import { chromium } from 'playwright';

const stage = process.argv[2];
assert(['new', 'restart', 'restore'].includes(stage));
const url = process.env.TEST_URL || 'http://127.0.0.1:8080';
const archive = process.env.TEST_ARCHIVE;
const token = process.env.TEST_SETUP_CODE ?? '';
const email = stage === 'restore' ? 'other@example.test' : 'admin@example.test';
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
    async function setup(code) {
        assert.equal(await input('backup').count(), 0);
        await input('token').fill(code);
        await click('Continua');
        await input('email').fill(email);
        await input('password').fill(password);
        await click('Continua');
        await input('name').fill(name);
        assert.equal(await input('roles').count(), 0);
        await click('Continua');
        if (stage === 'new') {
            await input('heading').fill('Unità di prova');
            for (const key of ['logo', 'icon'])
                await input(key).setInputFiles({ name: key + '.png', mimeType: 'image/png', buffer: logo });
        }
        await submit('/azioni/configura');
    }

    await page.goto('/');
    for (const path of ['/diagnostica', '/associazione', '/configurazione.json', '/accessi', '/ruoli', '/archivio',
        '/struttura', '/anagrafica', '/anagrafica/nuova', '/anagrafica/importa', '/anagrafica/campi',
        '/autenticazione', '/sistema', '/sedi', '/direttivo', '/profilo', '/azioni/personale.json']) {
        const r = await context.request.get(path, { maxRedirects: 0 });
        assert([302, 401, 403].includes(r.status()), path + ' accessible without authentication');
    }
    const post = await context.request.post('/azioni/configura', { form: { token } });
    assert.equal(post.status(), 400);

    const anonymous = await context.request.post('/azioni/ripristina', { maxRedirects: 0 });
    assert([302, 401, 403].includes(anonymous.status()));
    if (stage !== 'restart') {
        assert.equal(token.length, 64);
        await setup('incorrect');
        await visible('Codice di installazione errato.');
        await setup(token);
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
    await page.getByRole('heading', { name: 'Azioni rapide' }).waitFor();
    const auth = (await context.cookies()).find(c => c.name === '.AspNetCore.Cookies');
    assert.equal(auth?.secure, url.startsWith('https:'));

    await page.waitForFunction(() => document.querySelector('#theme')?.onchange != null);
    await page.locator('#theme').selectOption('dark');
    await page.reload();
    await page.waitForFunction(() => document.querySelector('#theme')?.onchange != null);
    assert.equal(await page.locator('html').getAttribute('data-bs-theme'), 'dark');
    await page.locator('#theme').selectOption('auto');
    assert.equal(await page.locator('html').getAttribute('data-bs-theme'), 'light');
    assert(await page.locator('#sidebar').isVisible());
    assert(!await page.locator('#toggle').isVisible());
    assert.equal(await page.locator('.desk-metric').count(), 2);
    assert.equal(await page.locator('.desk-panels section').count(), 2);
    assert(await page.locator('a[href=sorgenti]').isVisible());
    const navigate = async path => {
        const link = page.locator('#sidebar a[href="' + path + '"]');
        await link.hover();
        assert.equal(await link.evaluate(a => getComputedStyle(a).textDecorationLine), 'none');
        await link.click();
        await page.locator('#sidebar a.active[href="' + path + '"]').waitFor();
    };
    await navigate('/sistema');
    await navigate('/autenticazione');
    await input('minutes').waitFor();
    assert.equal(await input('roleName').count(), 0);
    await navigate('/anagrafica');
    await page.getByRole('link', { name: 'Nuova scheda' }).waitFor();
    await navigate('/struttura');
    await navigate('/sedi');
    if (stage === 'new') {
        await page.getByText('Aggiungi sede').click();
        await input('name').fill('Centro');
        await input('kind').fill('Operativa');
        await input('address').fill('Via di prova 1');
        for (const depot of ['Radio', 'Tende']) {
            await click('Aggiungi deposito');
            await input('depots').last().fill(depot);
        }
        await click('Salva sede');
    }
    if (stage !== 'restore') await visible('Radio · Tende');
    await navigate('/accessi');
    await input('team').waitFor();
    assert.equal(await input('minutes').count(), 0);
    await page.getByRole('link', { name: 'Il mio profilo' }).click();
    await input('displayName').fill('Admin prova');
    await click('Salva profilo');
    await visible('Profilo aggiornato.');
    assert.equal(await page.locator('.profile-button .text-truncate').innerText(), 'Admin prova');
    assert.equal(await input('phone').count(), 0);
    await navigate('/ruoli');
    const roleEditor = label => page.locator('#ruoli tbody tr').filter({ has: page.getByText(label, { exact: true }) });
    const volunteer = roleEditor('Volontario');
    await volunteer.locator('[data-dialog]').click();
    const modal = page.getByRole('dialog');
    await modal.getByLabel('Nome del ruolo').fill('Modifica da annullare');
    await page.keyboard.press('Escape');
    await modal.waitFor({ state: 'hidden' });
    await volunteer.locator('[data-dialog]').click();
    assert.equal(await modal.getByLabel('Nome del ruolo').inputValue(), 'Volontario');
    await modal.getByText('Chiudi').click();
    const rename = async (before, after) => {
        const editor = roleEditor(before);
        await editor.locator('[data-dialog]').click();
        const id = await editor.locator('[name=roleId]').inputValue();
        await editor.locator('[name=roleName]').fill(after);
        await editor.getByText('Rinomina').click();
        await visible('Ruoli salvati.');
        assert.equal(await roleEditor(after).locator('[name=roleId]').inputValue(), id);
    };
    if (stage === 'restart' && process.env.TEST_ASSIGNED_ROLE) {
        await rename('Volontario', 'Socio');
        await roleEditor('Socio').locator('[data-dialog]').click();
        await roleEditor('Socio').getByText('Elimina').click();
        await page.getByText(/Operazione annullata/).waitFor();
        await rename('Socio', 'Volontario');
    }
    if (stage === 'restore') {
        const missingCsrf = await context.request.post('/azioni/ripristina', { form: { confirm: 'yes' } });
        assert.equal(missingCsrf.status(), 400);
        const restore = async buffer => {
            await navigate('/archivio');
            await input('backup').setInputFiles({ name: 'test.json', mimeType: 'application/json', buffer });
            await input('confirm').check();
            await click('Ripristina configurazione');
        };
        assert.equal((await context.request.post('/azioni/ruoli', { form: { action: 'save', roleName: 'Test' } })).status(), 400);
        await rename('Volontario', 'Provvisorio');
        const temporaryRole = page.locator('#ruoli td').getByText('Provvisorio', { exact: true });
        await temporaryRole.waitFor();
        await restore(Buffer.from('{"Version":2}'));
        await page.getByText(/Ripristino annullato/).waitFor();
        await navigate('/ruoli');
        await temporaryRole.waitFor();
        await restore(await readFile(archive));
        await visible('Configurazione ripristinata.');
        await navigate('/ruoli');
        assert.equal(await page.getByText('Provvisorio').count(), 0);
    }
    await roleEditor('Volontario').waitFor();
    await navigate('/associazione');
    assert.equal(await input('backup').count(), 0);
    assert.equal(await input('roleName').count(), 0);
    if (stage === 'new') {
        await input('heading').fill('Nucleo di prova');
        await input('color').fill('#206040');
        await submit('/azioni/identita');
        await visible('Modifiche salvate.');
    }
    await visible('Nucleo di prova');
    assert.equal(await input('color').inputValue(), '#206040');
    await page.setViewportSize({ width: 375, height: 812 });
    const menu = async () => {
        await page.locator('#toggle').click();
        await page.locator('#sidebar').waitFor();
    };
    assert(!await page.locator('#sidebar').isVisible());
    await menu();
    await page.keyboard.press('Escape');
    assert(!await page.locator('#sidebar').isVisible());
    await menu();
    await page.locator('#theme').selectOption('dark');
    await page.getByRole('link', { name: 'Il mio profilo' }).click();
    await input('displayName').waitFor();
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    await menu();
    await page.locator('#sidebar a[href="/anagrafica"]').click();
    await page.getByRole('heading', { name: 'Volontari', exact: true }).waitFor();
    await menu();
    await page.locator('#sidebar a[href="/associazione"]').waitFor();
    await page.locator('#sidebar a[href="/diagnostica"]').click();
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
    const image = await context.request.get(await page.locator('.identity img').getAttribute('src'));
    assert.deepEqual(await image.body(), logo);
    const snapshot = await (await context.request.get('/configurazione.json')).json();
    assert.equal(snapshot.Brand.Name, name);
    assert.deepEqual([...snapshot.Roles].sort(),
        ['Amministratore', 'Caposquadra', 'Consigliere', 'Contabile', 'Coordinatore', 'Volontario']);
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
    await menu();
    await page.locator('#sidebar a[href="/sistema"]').click();
    await page.getByRole('heading', { name: 'Sistema', exact: true }).waitFor();
    await menu();
    await click('Esci');
    await visible('Accedi a Civix');
    if (stage === 'restore') {
        await input('email').fill(email);
        await input('password').fill(password);
        await submit('/azioni/accedi');
        await page.getByRole('heading', { name: 'Azioni rapide' }).waitFor();
        await menu();
        await click('Esci');
        await visible('Accedi a Civix');
    }
    await context.setOffline(true);
    await page.reload();
    await page.getByText(/Civix richiede una connessione/).waitFor();
    console.log(stage + ' OK');
} finally {
    await context.close();
}
