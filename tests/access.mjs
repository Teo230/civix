import assert from 'node:assert/strict';
import { chromium } from 'playwright';

const baseURL = process.env.TEST_URL || 'http://127.0.0.1:8080';
const browser = await chromium.launch({ channel: process.env.BROWSER_CHANNEL || 'chromium' });
const admin = await browser.newPage({ baseURL });
const user = await browser.newPage({ baseURL });
const email = 'test-volontario@example.test';
const password = 'Test-only-030!';
const post = async (page, path, form) => page.request.post('/azioni/' + path, {
    form: { ...form, __RequestVerificationToken: await page.locator('[name=__RequestVerificationToken]').first().inputValue() },
    maxRedirects: 0
});
async function login(page, email, password) {
    await page.goto('/');
    await page.locator('[name=email]').fill(email);
    await page.locator('[name=password]').fill(password);
    await page.getByRole('button', { name: 'Accedi', exact: true }).click();
}
async function activate(code, password) {
    await user.goto('/attiva');
    const responses = await Promise.all([post(user, 'attiva', { code, password }), post(user, 'attiva', { code, password })]);
    assert.deepEqual(responses.map(r => r.headers().location).sort(), ['/?esito=attivato', '/attiva?errore=true']);
    assert.equal((await post(user, 'attiva', { code, password })).headers().location, '/attiva?errore=true');
}
try {
    if (process.env.TEST_RECOVERY) {
        await activate(process.env.TEST_RECOVERY, password);
        await login(user, 'admin@example.test', password);
        await user.goto('/accessi');
        await user.getByRole('heading', { name: 'Volontari e accessi', exact: true }).waitFor();
        console.log('recovery OK');
    } else {
        await login(admin, 'admin@example.test', 'Test-only-020!');
        await admin.goto('/accessi');
        const managementRow = name => admin.locator('.management-table > tbody > tr').filter({ has: admin.getByText(name, { exact: true }) });
        for (const [name, team] of [['Ada', 'Nord'], ['Bruno', 'Nord'], ['Carla', 'Sud']]) {
            await admin.locator('[name=name]').fill(name);
            await admin.locator('[name=team]').fill(team);
            await admin.getByText('Crea scheda').click();
            await managementRow(name).waitFor();
        }
        const navigate = async path => {
            const link = admin.locator('#sidebar a[href="' + path + '"]');
            await link.click();
        };
        await navigate('/ruoli');
        const policy = async (name, read, write, canExport = false) => {
            const row = managementRow(name);
            await row.locator('[data-dialog]').click();
            await row.locator('[name=read]').selectOption(read);
            await row.locator('[name=write]').selectOption(write);
            await row.getByLabel('Esportazione').setChecked(canExport);
            await row.getByText('Salva permessi').click();
            await admin.getByText('Ruoli salvati.').waitFor();
        };
        await policy('Volontario', '1', '1');
        await policy('Caposquadra', '2', '0');
        await navigate('/accessi');
        const ada = managementRow('Ada');
        const id = row => row.locator('[name=id]').inputValue();
        const own = await id(ada);
        const peer = await id(managementRow('Bruno'));
        const other = await id(managementRow('Carla'));
        assert.equal((await post(admin, 'telefono', { member: peer, phone: '0000008765' })).status(), 302);
        const invalidSettings = await post(admin, 'accessi', { action: 'settings', minimum: 8, minutes: 500 });
        assert.equal(invalidSettings.headers().location, '/autenticazione?esito=errore');
        const settings = await post(admin, 'accessi', { action: 'settings', minimum: 14, minutes: 60 });
        assert.equal(settings.headers().location, '/autenticazione?esito=ok');
        await ada.locator('[data-dialog]').click();
        await ada.locator('[name=email]').fill(email);
        for (const role of ['Volontario', 'Caposquadra']) await ada.getByLabel(role).check();
        await ada.getByText('Genera invito').click();
        const invitation = await admin.locator('code').innerText();
        await user.goto('/attiva');
        assert.equal(await user.locator('[name=password]').getAttribute('minlength'), '14');
        assert.equal((await post(user, 'attiva', { code: invitation, password: 'Test-only-12' })).headers().location, '/attiva?errore=true');
        await activate(invitation, password);
        await login(user, email, password);
        await user.getByRole('link', { name: 'Il mio profilo' }).click();
        await user.getByText('Ada', { exact: true }).waitFor();
        assert.equal(await user.getByText('Bruno').count(), 0);
        assert.equal(await user.locator('#sidebar [href="/ruoli"]').count(), 0);
        for (const path of ['/ruoli', '/autenticazione', '/archivio', '/accessi', '/associazione', '/anagrafica/nuova', '/anagrafica/campi', '/anagrafica/' + own, '/struttura', '/sistema', '/sedi', '/direttivo', '/azioni/tessera/' + own]) {
            assert([302, 401, 403].includes((await user.request.get(path, { maxRedirects: 0 })).status()));
        }
        await user.locator('[name=displayName]').fill('Ada N.');
        await user.getByText('Salva profilo').click();
        await user.getByText('Profilo aggiornato.').waitFor();
        const personalPhone = user.locator('[name="v.telefono"]');
        const requestPhone = async () => {
            await personalPhone.fill('0000001234');
            await user.getByText('Richiedi modifica', { exact: true }).click();
            await user.getByText('Richiesta inviata alla segreteria.').waitFor();
            assert.equal(await personalPhone.inputValue(), '');
            await admin.goto('/anagrafica/' + own);
            await admin.getByText('Richiesta da esaminare').waitFor();
        };
        await requestPhone();
        assert([302, 401, 403].includes((await post(user, 'registro', { action: 'approve', id: own })).status()));
        await admin.getByText('Respingi').click();
        await admin.getByText(/UTC · Rifiuto/).waitFor();
        await user.reload();
        assert.equal(await personalPhone.inputValue(), '');
        await requestPhone();
        await admin.getByText('Approva', { exact: true }).click();
        await admin.getByText(/UTC · Approvazione/).waitFor();
        await user.reload();
        assert.equal(await personalPhone.inputValue(), '0000001234');
        await user.locator('#sidebar [href="/anagrafica"]').click();
        await user.getByText('Bruno').waitFor();
        assert.equal(await user.getByText('Carla').count(), 0);
        await user.getByText('••••765').waitFor();
        assert(!(await user.content()).includes('0000008765'));
        const phone = '0000001234';
        assert.equal((await post(user, 'telefono', { member: peer, phone })).status(), 403);
        assert.equal((await post(user, 'profilo', { displayName: 'Ada', phone })).status(), 403);
        assert.equal((await post(user, 'telefono', { member: other, phone })).status(), 403);
        assert.equal((await post(user, 'esporta', { field: 'email' })).status(), 403);
        assert([302, 401, 403].includes((await post(user, 'accessi', { action: 'register', name: 'X' })).status()));
        const data = await (await user.request.get('/azioni/personale.json?id=' + other)).json();
        assert.equal(data.Name, 'Ada');
        assert.equal(data.DisplayName, 'Ada N.');
        assert.equal(data.Phone, phone);
        assert.deepEqual(data.Roles.sort(), ['Caposquadra', 'Volontario']);
        await admin.goto('/accessi');
        assert.equal((await post(admin, 'esporta', { field: 'nome' })).status(), 403);
        await navigate('/ruoli');
        await policy('Volontario', '1', '1', true);
        const ownExport = await post(user, 'esporta', { field: 'nome' });
        assert.deepEqual(await ownExport.json(), [{ nome: 'Ada' }]);
        assert.equal((await post(user, 'tabella', { field: 'iscrizione', format: 'xlsx' })).status(), 403);
        const csv = await post(user, 'tabella', { field: 'nome', format: 'csv' });
        assert.equal((await csv.text()).trim(), '"Nome"\r\n"Ada"');
        await policy('Volontario', '1', '1');
        assert.equal((await post(user, 'esporta', { field: 'nome' })).status(), 403);
        const role = managementRow('Amministratore');
        await role.locator('[data-dialog]').click();
        await role.getByLabel('Esportazione').check();
        await role.getByText('Salva permessi').click();
        const rows = await (await post(admin, 'esporta', { field: 'nome' })).json();
        assert.deepEqual(rows.map(r => r.nome).sort(), ['Ada', 'Bruno', 'Carla']);
        assert(rows.every(r => Object.keys(r).length === 1));
        assert.equal((await post(admin, 'esporta', { field: 'PasswordHash' })).status(), 400);
        assert.equal((await post(admin, 'esporta', {})).status(), 400);
        // Volontario is the second role in the invitation. It must survive edits and restore.
        const secondaryId = await managementRow('Volontario').locator('[name=roleId]').inputValue();
        assert.equal((await post(admin, 'ruoli', { action: 'delete', roleId: secondaryId })).headers().location,
            '/ruoli?esito=errore');
        await policy('Volontario', '1', '0');
        await user.locator('.profile-button').click();
        assert.equal(await personalPhone.count(), 0);
        assert.equal((await post(user, 'profilo', { displayName: 'X', phone: '123' })).status(), 403);
        await navigate('/accessi');
        await ada.locator('[data-dialog]').click();
        await ada.getByText('Nuovo codice password').click();
        const revoked = async () => assert([302, 401, 403].includes(
            (await user.request.get('/profilo', { maxRedirects: 0 })).status()));
        await revoked();
        await login(user, email, password);
        await user.getByText('Email o password errata.').waitFor();
        const firstReset = await admin.locator('code').innerText();
        await admin.goto('/accessi');
        await ada.locator('[data-dialog]').click();
        await ada.getByText('Nuovo codice password').click();
        await user.goto('/attiva');
        assert.equal((await post(user, 'attiva', { code: firstReset, password })).headers().location, '/attiva?errore=true');
        await activate(await admin.locator('code').innerText(), password + '2');
        await login(user, email, password + '2');
        assert.equal((await user.request.get('/profilo', { maxRedirects: 0 })).status(), 200);
        await admin.goto('/accessi');
        await ada.locator('[data-dialog]').click();
        const provider = await post(admin, 'accessi', {
            action: 'provider', authority: 'https://issuer.example.test', client: 'demo', secret: 'test-secret-030'
        });
        assert.equal(provider.headers().location, '/autenticazione?esito=ok');
        const snapshot = await (await admin.request.get('/configurazione.json')).text();
        for (const value of ['test-secret-030', 'issuer.example.test', '0000001234', email]) assert(!snapshot.includes(value));
        await ada.getByText('Disattiva').click();
        await ada.getByText(/Disattivato/).waitFor();
        await revoked();
        await login(user, email, password + '2');
        await user.getByText('Email o password errata.').waitFor();
        await admin.goto('/anagrafica/importa');
        await admin.locator('input[type=file]').setInputFiles({
            name: 'prova.csv', mimeType: 'text/csv',
            buffer: Buffer.from('Persona;Squadra\nDario;Centro\nDARIO;Sud\nAda;Nord\n;Est')
        });
        await admin.getByText('Associa colonne').click();
        await admin.locator('[name=column]').first().selectOption('nome');
        await admin.getByText('Mostra anteprima').click();
        await admin.getByText('Anteprima · 1 su 4 importabili').waitFor();
        assert.equal(await admin.getByText(/Possibile duplicato/).count(), 2);
        await admin.locator('[name=confirm]').check();
        await admin.getByText('Importa 1 schede').click();
        await admin.getByText('Importazione completata.').waitFor();
        await admin.getByRole('searchbox').fill('dario');
        const rowsShown = admin.locator('.records-table tbody tr:visible');
        assert.equal(await rowsShown.count(), 1);
        await admin.getByRole('combobox', { name: 'Stato operativo' }).selectOption('Non operativo');
        assert.equal(await rowsShown.count(), 0);
        await admin.getByText('Azzera filtri').click();
        assert.equal(await rowsShown.count(), 4);
        await admin.getByText('Dario', { exact: true }).click();
        const number = admin.locator('[name="v.matricola"]');
        const original = await number.inputValue();
        assert.match(original, /^V-\d{5}$/);
        await admin.getByText('Modifica anagrafica', { exact: true }).click();
        await admin.locator('[name="v.operativo"]').selectOption('Non operativo');
        await admin.getByText('Salva scheda').click();
        await admin.getByText(/UTC · Modifica · Socio · Non operativo/).waitFor();
        assert.equal(await number.inputValue(), original);
        const card = await admin.request.get(await admin.getByText('Scarica tessera PDF').getAttribute('href'));
        assert.equal((await card.body()).subarray(0, 5).toString(), '%PDF-');
        await navigate('/direttivo');
        await admin.locator('select[name=id]').selectOption(own);
        await admin.locator('[name=title]').fill('Presidente');
        await admin.locator('[name=start]').fill('2020-01-01');
        await admin.locator('[name=end]').fill('2021-01-01');
        await admin.locator('[name=document]').setInputFiles({
            name: 'prova.pdf', mimeType: 'application/pdf', buffer: await card.body()
        });
        await admin.getByText('Registra mandato').click();
        await admin.getByText(/Scaduto/).waitFor();
        const document = await admin.getByText('Scarica documento').getAttribute('href');
        assert.deepEqual(await (await admin.request.get(document)).body(), await card.body());
        const excel = await post(admin, 'tabella', { field: 'nome', format: 'xlsx' });
        assert.equal(excel.status(), 200);
        await admin.goto('/anagrafica/importa');
        await admin.locator('input[type=file]').setInputFiles({
            name: 'prova.xlsx', mimeType: excel.headers()['content-type'], buffer: await excel.body()
        });
        await admin.getByText('Associa colonne').click();
        await admin.getByText('Mostra anteprima').click();
        await admin.getByText('Anteprima · 0 su 4 importabili').waitFor();
        await admin.goto('/anagrafica/campi');
        await admin.locator('[name=section]').fill('Organizzazione');
        await admin.locator('[name=label]').fill('Zone');
        await admin.locator('select[name=kind]').selectOption('5');
        for (const option of ['Est', 'Ovest']) {
            await admin.getByText('Aggiungi opzione').click();
            await admin.locator('[name=options]').last().fill(option);
        }
        await admin.getByText('Aggiungi campo').click();
        await admin.getByText('Zone', { exact: true }).waitFor();
        await admin.goto('/anagrafica/nuova');
        await admin.locator('[name="v.nome"]').fill('Èlia D’Este');
        await admin.locator('[name="v.matricola"]').fill('PC-55');
        await admin.getByLabel('Zone').selectOption(['Est', 'Ovest']);
        await admin.getByText('Salva scheda').click();
        await admin.getByText('Èlia D’Este', { exact: true }).click();
        assert.equal(await number.inputValue(), 'PC-55');
        assert.equal(await admin.locator('select[multiple] option:checked').count(), 2);
        assert.equal((await admin.request.get(await admin.getByText('Scarica tessera PDF').getAttribute('href'))).status(), 200);
        await admin.goto('/accessi');
        await admin.locator('.link-account select').selectOption(peer);
        await admin.getByText('Associa al mio account').click();
        await admin.getByText('Modifiche salvate.').waitFor();
        assert.equal(await admin.locator('.link-account').count(), 0);
        await admin.goto('/profilo');
        await admin.getByText('Bruno', { exact: true }).waitFor();
        await admin.setViewportSize({ width: 375, height: 812 });
        for (const path of ['/ruoli', '/accessi', '/struttura', '/sedi', '/direttivo', '/sistema', '/anagrafica', '/anagrafica/nuova', '/anagrafica/campi', '/anagrafica/importa']) {
            assert.equal((await admin.goto(path)).status(), 200);
            assert(await admin.evaluate(() => document.documentElement.scrollWidth <= innerWidth), path);
        }
        console.log('access and registry OK');
    }
} finally {
    await browser.close();
}
