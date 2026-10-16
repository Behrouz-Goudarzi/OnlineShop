import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import vm from 'node:vm';

const source = await readFile(new URL('../../Shared/Storefront/wwwroot/js/theme.js', import.meta.url), 'utf8');
const hostHtml = await readFile(new URL('../../Presentations/WebApp/wwwroot/index.html', import.meta.url), 'utf8');
function setup({ saved = null, dark = false, blocked = false } = {}) {
    const dataset = {};
    const writes = [];
    const meta = {};
    let change;
    const media = { matches: dark, addEventListener(name, callback) { assert.equal(name, 'change'); change = callback; } };
    const storage = {
        getItem(key) { assert.equal(key, 'storefront-theme'); if (blocked) throw Error('Storage disabled'); return saved; },
        setItem(key, value) { if (blocked) throw Error('Storage disabled'); writes.push([key, value]); }
    };
    const context = vm.createContext({ window: { localStorage: storage, matchMedia() { return media; } }, document: { documentElement: { dataset }, querySelector() { return { setAttribute(key, value) { meta[key] = value; } }; } }, localStorage: storage, matchMedia() { return media; } });
    vm.runInContext(source.replaceAll('export function ', 'function '), context);
    return { dataset, writes, meta, context, set: value => context.setThemePreference(value), preference: () => context.getThemePreference(), system(dark) { media.matches = dark; change(); } };
}

test('uses the system appearance by default and reacts to OS changes', () => {
    const theme = setup({ dark: true });
    assert.equal(theme.preference(), 'system');
    assert.equal(theme.dataset.theme, 'dark');
    theme.system(false);
    assert.equal(theme.dataset.theme, 'light');
    assert.equal(theme.meta.content, '#eaf0ed');
});
test('explicit appearance survives a reload and overrides the OS setting', () => {
    const first = setup({ dark: true });
    first.set('light');
    assert.deepEqual(first.writes, [['storefront-theme', 'light']]);
    const reload = setup({ saved: first.writes[0][1], dark: true });
    assert.equal(reload.dataset.theme, 'light');
    reload.system(true);
    assert.equal(reload.dataset.theme, 'light');
    reload.set('dark');
    assert.equal(reload.meta.content, '#101b23');
});
test('switching back to system restores automatic OS synchronization', () => {
    const theme = setup({ saved: 'light', dark: true });
    theme.set('system');
    assert.equal(theme.dataset.theme, 'dark');
    theme.system(false);
    assert.equal(theme.dataset.theme, 'light');
});
test('blocked storage does not break appearance controls', () => {
    const theme = setup({ blocked: true });
    theme.set('dark');
    assert.equal(theme.dataset.theme, 'dark');
    assert.equal(theme.preference(), 'dark');
});
test('invalid stored values fall back safely and unsupported commands are rejected', () => {
    const theme = setup({ saved: 'unexpected', dark: true });
    assert.equal(theme.preference(), 'system');
    assert.equal(theme.dataset.theme, 'dark');
    assert.throws(() => theme.set('unexpected'), /Unsupported theme/);
    assert.equal(theme.preference(), 'system');
});
test('host bootstrap restores the chosen theme before the stylesheet', () => {
    const bootstrap = hostHtml.match(/<script>\s*\/\/ Apply the saved appearance[\s\S]*?<\/script>/)?.[0];
    assert.ok(bootstrap);
    assert.ok(hostHtml.indexOf(bootstrap) < hostHtml.indexOf('rel="stylesheet"'));
    const theme = setup({ saved: 'dark', dark: false });
    theme.dataset.theme = 'light';
    vm.runInContext(bootstrap.replace('<script>', '').replace('</script>', ''), theme.context);
    assert.equal(theme.dataset.theme, 'dark');
});
