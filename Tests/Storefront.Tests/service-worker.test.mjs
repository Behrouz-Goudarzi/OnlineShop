import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import vm from 'node:vm';

const source = await readFile(new URL('../../Presentations/WebApp/wwwroot/service-worker.published.js', import.meta.url), 'utf8');
function setup({ shell = true } = {}) {
    const listeners = {};
    const deleted = [], installed = [], network = [];
    const assets = [{ url: 'index.html', hash: 'sha256-test' }, { url: '_framework/app.wasm', hash: 'sha256-code' }, { url: 'offline.html', hash: 'sha256-offline' }, { url: 'service-worker.js', hash: 'sha256-worker' }];
    const cache = {
        async addAll(requests) { installed.push(...requests); },
        async match(request) {
            const url = typeof request === 'string' ? request : (request.href || request.url);
            if (url.endsWith('/index.html')) return shell ? new Response('versioned shell') : undefined;
            if (url.endsWith('/offline.html')) return new Response('offline fallback');
            if (url.endsWith('.wasm')) return new Response('cached wasm');
        }
    };
    const context = { URL, Request, Response, self: {
        location: { href: 'https://store.test/shop/service-worker.js' },
        assetsManifest: { version: 'v2', assets }, importScripts() {},
        addEventListener(name, callback) { listeners[name] = callback; }
    }, caches: { async open() { return cache; }, async keys() { return ['daily-green-shell-v1', 'daily-green-shell-v2', 'other-app']; }, async delete(key) { deleted.push(key); } },
    async fetch(request) { network.push(request); throw new TypeError('Offline'); } };
    vm.runInNewContext(source, context);
    return { listeners, installed, deleted, network };
}
function dispatchFetch(state, path, overrides = {}) {
    let response;
    state.listeners.fetch({ request: { url: 'https://store.test/shop/' + path, method: 'GET', mode: 'cors', headers: new Headers(), ...overrides }, respondWith(value) { response = value; } });
    return response;
}
test('install includes integrity checked shell assets and excludes the worker', async () => {
    const state = setup(); let done;
    state.listeners.install({ waitUntil(promise) { done = promise; } }); await done;
    assert.equal(state.installed.length, 3);
    assert.ok(state.installed.every(request => request.integrity.startsWith('sha256-')));
    assert.ok(state.installed.every(request => request.url.startsWith('https://store.test/shop/')));
});
test('API, authentication, checkout writes and unrelated navigations bypass caching', () => {
    const state = setup();
    assert.equal(dispatchFetch(state, 'api/cart'), undefined);
    assert.equal(dispatchFetch(state, 'api/products'), undefined);
    assert.equal(dispatchFetch(state, 'checkout', { method: 'POST', mode: 'navigate' }), undefined);
    assert.equal(dispatchFetch(state, 'index.html', { headers: new Headers({ Authorization: 'Bearer fixture' }) }), undefined);
    assert.equal(dispatchFetch(state, 'admin', { mode: 'navigate' }), undefined);
    assert.equal(dispatchFetch(state, 'anything', { url: 'https://another.test/index.html' }), undefined);
});
test('deep navigation uses a matching versioned shell under a subpath', async () => {
    const response = await dispatchFetch(setup(), 'products/avocado', { mode: 'navigate' });
    assert.equal(await response.text(), 'versioned shell');
});
test('navigation provides the offline fallback if shell and network are unavailable', async () => {
    const response = await dispatchFetch(setup({ shell: false }), 'cart', { mode: 'navigate' });
    assert.equal(await response.text(), 'offline fallback');
});
test('static framework assets are cache first', async () => {
    const state = setup();
    assert.equal(await (await dispatchFetch(state, '_framework/app.wasm')).text(), 'cached wasm');
    assert.equal(state.network.length, 0);
});
test('activation deletes only old application shell caches', async () => {
    const state = setup(); let done;
    state.listeners.activate({ waitUntil(promise) { done = promise; } }); await done;
    assert.deepEqual(state.deleted, ['daily-green-shell-v1']);
});
