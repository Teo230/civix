(() => {
    const system = matchMedia('(prefers-color-scheme: dark)');
    let preference = 'auto';
    try { preference = localStorage.getItem('theme') || preference; } catch {}
    function applyTheme() {
        document.documentElement.dataset.bsTheme =
            preference === 'auto' ? (system.matches ? 'dark' : 'light') : preference;
    }
    system.addEventListener('change', applyTheme);
    applyTheme();

    function wizard(form) {
        const pages = Array.from(form.querySelectorAll('fieldset'));
        const steps = document.querySelectorAll('#steps li');
        const submit = form.querySelector('[type=submit]');
        const back = document.querySelector('#back');
        const next = document.querySelector('#next');
        let index = 0;
        function update() {
            pages.forEach((page, i) => {
                page.hidden = index !== i;
                if (index === i) steps[i].setAttribute('aria-current', 'step');
                else steps[i].removeAttribute('aria-current');
            });
            back.hidden = index === 0;
            next.hidden = index === pages.length - 1;
            submit.hidden = !next.hidden;
        }
        function move(delta) {
            if (delta > 0) {
                for (const input of pages[index].elements) {
                    if (!input.reportValidity()) return;
                }
            }
            index += delta;
            update();
            pages[index].querySelector('input').focus();
        }
        back.onclick = () => move(-1);
        next.onclick = () => move(1);
        form.onkeydown = event => {
            if (event.key === 'Enter' && event.target.tagName === 'INPUT' && !next.hidden) {
                event.preventDefault();
                move(1);
            }
        };
        update();
    }

    function directory(panel) {
        const query = panel.querySelector('input[type=search]');
        const status = panel.querySelector('select');
        const reset = panel.querySelector('.records-toolbar button');
        const rows = Array.from(panel.querySelectorAll('tbody tr'));
        const texts = rows.map(row => row.textContent.toLocaleLowerCase('it-IT'));
        function filter() {
            const term = query.value.trim().toLocaleLowerCase('it-IT');
            let visible = 0;
            rows.forEach((row, i) => {
                row.hidden = !texts[i].includes(term) || !!status.value && row.dataset.status !== status.value;
                if (!row.hidden) visible++;
            });
            panel.querySelector('[data-count]').textContent = visible;
            panel.querySelector('[data-empty]').hidden = visible !== 0;
            reset.hidden = !term && !status.value;
        }
        query.addEventListener('input', filter);
        status.addEventListener('change', filter);
        reset.addEventListener('click', () => {
            query.value = status.value = '';
            filter();
            query.focus();
        });
        filter();
    }

    function configureRows(editor) {
        const body = editor.querySelector('tbody');
        const add = editor.querySelector('[data-add]');
        function update() {
            add.disabled = body.rows.length >= 40;
            for (const row of body.rows) {
                const up = row.querySelector('[data-up]');
                if (!up) continue;
                up.disabled = !row.previousElementSibling;
                row.querySelector('[data-down]').disabled = !row.nextElementSibling;
                row.querySelector('[data-remove]').disabled = body.rows.length === 1;
            }
        }
        editor.addEventListener('click', event => {
            const button = event.target.closest('button');
            if (!button) return;
            let row = button.closest('tr');
            if (button === add) {
                row = editor.querySelector('template').content.querySelector('tr').cloneNode(true);
                body.append(row);
            } else if (button.hasAttribute('data-remove')) {
                row.remove();
                row = null;
            } else if (button.hasAttribute('data-up')) {
                row.previousElementSibling.before(row);
            } else if (button.hasAttribute('data-down')) {
                row.nextElementSibling.after(row);
            }
            update();
            (row?.querySelector('input') ?? add).focus();
        });
        update();
    }

    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-rows]').forEach(configureRows);
        document.addEventListener('click', event => {
            const trigger = event.target.closest('[data-dialog]');
            if (!trigger) return;
            const dialog = document.getElementById(trigger.getAttribute('aria-controls'));
            const initial = dialog.querySelector('.dialog-body').cloneNode(true);
            dialog.addEventListener('close', () => {
                dialog.querySelector('.dialog-body').replaceWith(initial);
                initial.querySelectorAll('[data-rows]').forEach(configureRows);
            }, { once: true });
            dialog.querySelector('[data-close]').onclick = () => dialog.close();
            dialog.showModal();
            dialog.scrollTop = 0;
        });
        document.querySelectorAll('[data-options]').forEach(options => {
            const kind = options.form.querySelector('select[name=kind]');
            function update() {
                options.disabled = options.hidden = !['4', '5'].includes(kind.value);
            }
            kind.addEventListener('change', update);
            update();
        });
        const theme = document.querySelector('#theme');
        theme.value = preference;
        theme.onchange = () => {
            preference = theme.value;
            try { localStorage.setItem('theme', preference); } catch {}
            applyTheme();
        };
        const toggle = document.querySelector('#toggle');
        if (toggle) {
            const setMenu = open => toggle.setAttribute('aria-expanded', String(open));
            toggle.onclick = () => setMenu(toggle.getAttribute('aria-expanded') !== 'true');
            document.addEventListener('keydown', event => {
                if (event.key === 'Escape' && toggle.getAttribute('aria-expanded') === 'true') {
                    setMenu(false);
                    toggle.focus();
                }
            });
        }
        document.querySelectorAll('[data-directory]').forEach(directory);
        const form = document.querySelector('#wizard');
        if (form) wizard(form);
        const connection = () => document.querySelector('#offline').hidden = navigator.onLine;
        connection();
        window.addEventListener('offline', connection);
        window.addEventListener('online', connection);
        if ('serviceWorker' in navigator) navigator.serviceWorker.register('/sw.js');
    });
})();
