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
            const restore = form.elements.mode.value === 'restore';
            document.querySelector('#backup').hidden = !restore;
            form.elements.backup.required = restore;
            form.elements.backup.disabled = !restore;
            pages.forEach((page, i) => {
                page.hidden = index !== i;
                page.disabled = restore && i > 1;
                steps[i].hidden = page.disabled;
                if (index === i) steps[i].setAttribute('aria-current', 'step');
                else steps[i].removeAttribute('aria-current');
            });
            back.hidden = index === 0;
            next.hidden = index === (restore ? 1 : 3);
            submit.hidden = !next.hidden;
            submit.textContent = restore ? 'Ripristina configurazione' : 'Completa configurazione';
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
        form.querySelectorAll('[name=mode]').forEach(radio => radio.onchange = update);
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

    document.addEventListener('DOMContentLoaded', () => {
        const theme = document.querySelector('#theme');
        theme.value = preference;
        theme.onchange = () => {
            preference = theme.value;
            try { localStorage.setItem('theme', preference); } catch {}
            applyTheme();
        };
        const toggle = document.querySelector('#toggle');
        if (toggle) toggle.onclick = () => {
            const closed = document.querySelector('.shell').classList.toggle('collapsed');
            toggle.setAttribute('aria-expanded', String(!closed));
        };
        const form = document.querySelector('#wizard');
        if (form) wizard(form);
        const connection = () => document.querySelector('#offline').hidden = navigator.onLine;
        connection();
        window.addEventListener('offline', connection);
        window.addEventListener('online', connection);
        if ('serviceWorker' in navigator) navigator.serviceWorker.register('/sw.js');
    });
})();
