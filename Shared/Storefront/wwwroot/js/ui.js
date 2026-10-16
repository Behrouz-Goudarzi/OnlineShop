const instances = new Map();
let nextId = 0;
const focusables = root => [...root.querySelectorAll('a[href],button,input,select,textarea,summary,[tabindex]:not([tabindex="-1"])')].filter(e => !e.disabled && !e.hidden && e.getClientRects().length);
export function attach(root, behavior, settings, dotnet) {
    const state = { root, behavior, settings, dotnet, cleanup: [], previousOpen: false };
    const id = ++nextId;
    instances.set(id, state);
    const on = (target, name, handler, options) => {
        target.addEventListener(name, handler, options);
        state.cleanup.push(() => target.removeEventListener(name, handler, options));
    };
    const emit = value => dotnet.invokeMethodAsync('HandleBrowserEvent', String(value)).catch(() => {});
    if (behavior === 'dialog') {
        on(root, 'cancel', e => { e.preventDefault(); emit('close'); });
        on(root, 'click', e => { if (e.target === root) { const r = root.getBoundingClientRect(); if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) emit('close'); } });
    } else if (behavior === 'focus') {
        on(root, 'keydown', e => {
            if (!state.settings.active || !root.getClientRects().length || e.key !== 'Tab') return;
            const list = focusables(root);
            if (!list.length) { e.preventDefault(); root.focus(); return; }
            if (e.shiftKey && (document.activeElement === list[0] || document.activeElement === root)) { e.preventDefault(); list.at(-1).focus(); }
            else if (!e.shiftKey && document.activeElement === list.at(-1)) { e.preventDefault(); list[0].focus(); }
        });
        on(document, 'focusin', e => { if (state.settings.active && root.getClientRects().length && !root.contains(e.target)) (focusables(root)[0] || root).focus(); });
    } else if (behavior === 'popover') {
        const close = () => { root.open = false; root.querySelector('summary')?.focus(); };
        on(root, 'keydown', e => { if (e.key === 'Escape' && root.open) { e.stopPropagation(); close(); } });
        on(document, 'click', e => { if (root.open && !root.contains(e.target)) root.open = false; });
        on(root, 'click', e => { if (e.target.closest('[data-sf-menu-item]')) close(); });
    } else if (behavior === 'tree') {
        on(root, 'focusin', e => { if (e.target.matches('[role=treeitem]')) for (const row of root.querySelectorAll('[role=treeitem]')) row.tabIndex = row === e.target ? 0 : -1; });
        on(root, 'keydown', e => {
            const rows = [...root.querySelectorAll('[role=treeitem]')];
            const i = rows.indexOf(e.target);
            if (i < 0) return;
            let next = i;
            if (e.key === 'ArrowDown') next = Math.min(rows.length - 1, i + 1);
            else if (e.key === 'ArrowUp') next = Math.max(0, i - 1);
            else if (e.key === 'Home') next = 0;
            else if (e.key === 'End') next = rows.length - 1;
            else if (e.key === 'ArrowLeft' && e.target.getAttribute('aria-expanded') !== 'true') {
                for (let j = i - 1; j >= 0; j--) if (+rows[j].getAttribute('aria-level') < +e.target.getAttribute('aria-level')) { next = j; break; }
            } else if (e.key === 'ArrowRight' && e.target.getAttribute('aria-expanded') === 'true' && i + 1 < rows.length && +rows[i + 1].getAttribute('aria-level') > +e.target.getAttribute('aria-level')) next = i + 1;
            else if (!['ArrowLeft','ArrowRight'].includes(e.key)) return;
            e.preventDefault(); rows[next]?.focus();
        });
    } else if (behavior === 'breakpoint') {
        let frame;
        const measure = () => { cancelAnimationFrame(frame); frame = requestAnimationFrame(() => { if (state.width !== innerWidth) { state.width = innerWidth; emit(innerWidth); } }); };
        on(window, 'resize', measure);
        state.cleanup.push(() => cancelAnimationFrame(frame));
        measure();
    } else if (behavior === 'hotkey') {
        on(document, 'keydown', e => {
            const s = state.settings;
            if (!s.enabled || e.repeat || e.isComposing || e.target?.closest?.('input,textarea,select,[contenteditable="true"]')) return;
            if (e.key.toLowerCase() === s.key.toLowerCase() && (e.ctrlKey || e.metaKey) === s.ctrl && e.altKey === s.alt && e.shiftKey === s.shift) { e.preventDefault(); emit(e.key); }
        });
    } else if (behavior === 'scroll') {
        const check = () => { root.hidden = scrollY < state.settings.threshold; };
        on(window, 'scroll', check, { passive: true });
        on(root, 'click', () => window.scrollTo({ top: 0, behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth' }));
        check();
    } else if (behavior === 'swipe') {
        let start;
        on(root, 'pointerdown', e => { if (e.isPrimary && !e.target.closest('button,input,a,select,textarea')) start = { x:e.clientX, y:e.clientY }; });
        on(root, 'pointercancel', () => { start = null; });
        on(root, 'pointerup', e => {
            if (!start) return;
            const dx = e.clientX - start.x, dy = e.clientY - start.y; start = null;
            if (Math.abs(dx) > state.settings.threshold && Math.abs(dx) > Math.abs(dy)) emit(dx > 0 ? 'right' : 'left');
        });
    } else if (behavior === 'drop') {
        on(root, 'dragover', e => { e.preventDefault(); root.classList.add('sf-drag-over'); });
        on(root, 'dragleave', () => root.classList.remove('sf-drag-over'));
        on(root, 'drop', e => {
            e.preventDefault(); root.classList.remove('sf-drag-over');
            const input = root.querySelector('input[type=file]');
            if (!input || input.disabled || !e.dataTransfer?.files.length) return;
            const transfer = new DataTransfer();
            for (const file of e.dataTransfer.files) { transfer.items.add(file); if (!input.multiple) break; }
            input.files = transfer.files; input.dispatchEvent(new Event('change', { bubbles:true }));
        });
    } else if (behavior === 'split') {
        const handle = root.querySelector('[role=separator]');
        let dragging = false;
        const set = value => {
            const v = Math.max(15, Math.min(85, value));
            state.value = v; root.style.setProperty('--sf-split', v + '%'); handle.setAttribute('aria-valuenow', String(Math.round(v)));
        };
        on(handle, 'pointerdown', e => { dragging = true; handle.setPointerCapture(e.pointerId); });
        on(handle, 'pointermove', e => {
            if (!dragging) return;
            const r = root.getBoundingClientRect();
            const percent = (e.clientX - r.left) / r.width * 100;
            set(getComputedStyle(root).direction === 'rtl' ? 100 - percent : percent);
        });
        on(handle, 'pointerup', () => { if (dragging) { dragging = false; emit(state.value); } });
        on(handle, 'pointercancel', () => { dragging = false; });
        on(handle, 'keydown', e => {
            const direction = getComputedStyle(root).direction === 'rtl' ? -1 : 1;
            if (['ArrowLeft','ArrowRight','Home','End'].includes(e.key)) {
                e.preventDefault(); set(e.key === 'Home' ? 15 : e.key === 'End' ? 85 : (state.value ?? state.settings.value) + (e.key === 'ArrowRight' ? 2 : -2) * direction); emit(state.value);
            }
        });
    }
    update(id, settings);
    return id;
}
export function update(id, settings) {
    const s = instances.get(id);
    if (!s) return;
    s.settings = settings;
    if (s.behavior === 'dialog') {
        if (settings.open && !s.root.open) { s.returnFocus = document.activeElement; s.root.showModal(); }
        else if (!settings.open && s.root.open) { s.root.close(); if (s.returnFocus?.isConnected) s.returnFocus.focus(); }
    }
    if (s.behavior === 'snackbar') {
        if (settings.open && !s.previousOpen && settings.duration > 0) s.timer = setTimeout(() => s.dotnet.invokeMethodAsync('HandleBrowserEvent', 'close').catch(() => {}), settings.duration);
        if (!settings.open) clearTimeout(s.timer);
        s.previousOpen = settings.open;
    }
    if (s.behavior === 'focus' && settings.active && !s.previousActive && s.root.getClientRects().length) { s.returnFocus = document.activeElement; (focusables(s.root)[0] || s.root).focus(); }
    if (s.behavior === 'focus' && !settings.active && s.previousActive) s.returnFocus?.focus();
    s.previousActive = settings.active;
}
export function detach(id) {
    const s = instances.get(id);
    if (!s) return;
    for (const clean of s.cleanup) clean();
    clearTimeout(s.timer);
    if (s.behavior === 'dialog' && s.root.open) s.root.close();
    if (s.returnFocus?.isConnected) s.returnFocus.focus();
    instances.delete(id);
}

