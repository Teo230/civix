// Always use the network. Never store association pages, files or credentials offline.
self.addEventListener('fetch', event => {
    if (event.request.method === 'GET' && event.request.mode === 'navigate') {
        event.respondWith(fetch(event.request).catch(() => new Response(
            'Civix richiede una connessione. Riconnettiti e ricarica la pagina.',
            { status: 503, headers: { 'Content-Type': 'text/plain; charset=utf-8' } }
        )));
    }
});
