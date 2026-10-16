import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import vm from 'node:vm';

const source = await readFile(new URL('../../Shared/Storefront/wwwroot/js/ui.js', import.meta.url), 'utf8');
function target() {
    const listeners = new Map();
    return {
        listeners,
        addEventListener(name, fn) { if (!listeners.has(name)) listeners.set(name, new Set()); listeners.get(name).add(fn); },
        removeEventListener(name, fn) { listeners.get(name)?.delete(fn); },
        emit(name, event = {}) { for (const fn of [...(listeners.get(name) || [])]) fn(event); },
        count() { return [...listeners.values()].reduce((n, v) => n + v.size, 0); }
    };
}
function setup() {
    const document = Object.assign(target(), { activeElement: null });
    const window = target(), timers = new Map(), calls = [];
    let timerId = 0;
    const context = vm.createContext({
        document, window, innerWidth: 1024, scrollY: 0,
        requestAnimationFrame(fn) { fn(); return 1; }, cancelAnimationFrame() {},
        setTimeout(fn) { timers.set(++timerId, fn); return timerId; }, clearTimeout(id) { timers.delete(id); },
        matchMedia() { return { matches: false }; }, getComputedStyle(el) { return { direction: el.direction || 'ltr' }; }
    });
    vm.runInContext(source.replaceAll('export function ', 'function '), context);
    const element = () => Object.assign(target(), {
        isConnected: true, hidden: false, disabled: false, visible: true, children: [], props: {},
        style: { setProperty(k, v) { this[k] = v; } },
        classList: { add() {}, remove() {} },
        focus() { document.activeElement = this; },
        getClientRects() { return this.visible ? [{}] : []; },
        querySelectorAll() { return this.children; },
        querySelector() { return this.children[0]; },
        contains(el) { return el === this || this.children.includes(el); },
        setAttribute(k, v) { this.props[k] = v; }, getAttribute(k) { return this.props[k]; },
        getBoundingClientRect() { return { left: 0, right: 100, top: 0, bottom: 100, width: 100 }; }
    });
    const dotnet = { invokeMethodAsync(method, value) { calls.push([method, value]); return Promise.resolve(); } };
    return { ...context, context, document, window, element, dotnet, calls, timers };
}

test('dialog Escape notifies owner, closes, restores focus and removes listeners', () => {
    const s = setup(), root = s.element(), opener = s.element();
    opener.focus(); root.open = false;
    root.showModal = () => { root.open = true; };
    root.close = () => { root.open = false; };
    const id = s.context.attach(root, 'dialog', { open: true }, s.dotnet);
    assert.equal(root.open, true);
    let prevented = false;
    root.emit('cancel', { preventDefault() { prevented = true; } });
    assert.equal(prevented, true);
    assert.deepEqual(s.calls[0], ['HandleBrowserEvent', 'close']);
    s.context.update(id, { open: false });
    assert.equal(root.open, false);
    assert.equal(s.document.activeElement, opener);
    s.context.detach(id);
    assert.equal(root.count(), 0);
});

test('hidden focus trap does not steal focus; active visible trap wraps Tab', () => {
    const s = setup(), root = s.element(), first = s.element(), last = s.element(), outside = s.element();
    root.children = [first, last]; root.visible = false; outside.focus();
    const id = s.context.attach(root, 'focus', { active: true }, s.dotnet);
    s.document.emit('focusin', { target: outside });
    assert.equal(s.document.activeElement, outside);
    root.visible = true;
    s.context.update(id, { active: false });
    s.context.update(id, { active: true });
    assert.equal(s.document.activeElement, first);
    last.focus();
    let prevented = false;
    root.emit('keydown', { key: 'Tab', shiftKey: false, preventDefault() { prevented = true; } });
    assert.equal(prevented, true);
    assert.equal(s.document.activeElement, first);
    s.context.detach(id);
    assert.equal(s.document.count(), 0);
    assert.equal(s.document.activeElement, outside);
});

test('hotkeys ignore editable targets and repeats, respect settings, clean up', () => {
    const s = setup(), root = s.element();
    const settings = { enabled: true, key: 'k', ctrl: true, alt: false, shift: true };
    const id = s.context.attach(root, 'hotkey', settings, s.dotnet);
    const event = { key:'K', ctrlKey:true, metaKey:false, altKey:false, shiftKey:true, target:{ closest:() => null }, preventDefault() {} };
    s.document.emit('keydown', { ...event, target:{ closest:() => ({}) } });
    s.document.emit('keydown', { ...event, repeat:true });
    assert.equal(s.calls.length, 0);
    s.document.emit('keydown', event);
    assert.equal(s.calls.length, 1);
    s.context.update(id, { ...settings, enabled:false });
    s.document.emit('keydown', event);
    assert.equal(s.calls.length, 1);
    s.context.detach(id); assert.equal(s.document.count(), 0);
});

test('snackbar dismiss timer is not restarted by rerenders and is cleared on disposal', () => {
    const s = setup(), root = s.element(), settings = { open:true, duration:6000 };
    const id = s.context.attach(root, 'snackbar', settings, s.dotnet);
    s.context.update(id, settings);
    assert.equal(s.timers.size, 1);
    [...s.timers.values()][0]();
    assert.deepEqual(s.calls[0], ['HandleBrowserEvent', 'close']);
    s.context.update(id, { open:false, duration:6000 });
    assert.equal(s.timers.size, 0);
    s.context.update(id, settings); assert.equal(s.timers.size, 1);
    s.context.detach(id); assert.equal(s.timers.size, 0);
});

test('split panel keyboard follows RTL, clamps percentage, reports value', () => {
    const s = setup(), root = s.element(), handle = s.element();
    root.children = [handle]; root.direction = 'rtl';
    const id = s.context.attach(root, 'split', { value:50 }, s.dotnet);
    const key = value => handle.emit('keydown', { key:value, preventDefault() {} });
    key('ArrowRight');
    assert.equal(root.style['--sf-split'], '48%');
    assert.deepEqual(s.calls.at(-1), ['HandleBrowserEvent', '48']);
    key('Home'); key('ArrowRight');
    assert.equal(root.style['--sf-split'], '15%');
    key('End'); assert.equal(root.style['--sf-split'], '85%');
    s.context.detach(id); assert.equal(handle.count(), 0);
});

test('breakpoint provider measures width and removes resize listener', () => {
    const s = setup(), root = s.element();
    const id = s.context.attach(root, 'breakpoint', {}, s.dotnet);
    assert.deepEqual(s.calls[0], ['HandleBrowserEvent', '1024']);
    s.context.innerWidth = 360; s.window.emit('resize');
    assert.deepEqual(s.calls.at(-1), ['HandleBrowserEvent', '360']);
    s.context.detach(id); assert.equal(s.window.count(), 0);
});

test('swipe ignores vertical scrolling and reports horizontal intent', () => {
    const s = setup(), root = s.element();
    const id = s.context.attach(root, 'swipe', { threshold:60 }, s.dotnet);
    const start = { isPrimary:true, clientX:100, clientY:100, target:{ closest:() => null } };
    root.emit('pointerdown', start); root.emit('pointerup', { clientX:110, clientY:210 });
    assert.equal(s.calls.length, 0);
    root.emit('pointerdown', start); root.emit('pointerup', { clientX:10, clientY:105 });
    assert.deepEqual(s.calls[0], ['HandleBrowserEvent', 'left']);
    s.context.detach(id); assert.equal(root.count(), 0);
});
