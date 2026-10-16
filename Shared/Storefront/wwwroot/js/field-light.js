// Delegation covers newly rendered controls, without changing Blazor-owned markup.
const fieldSelector = '.sf-select-trigger, .sf-select-option';
const excludedTypes = new Set(['checkbox','radio','range','color','file','hidden','submit','button','reset','image']);
const animations = new WeakMap();
let lastPointer;
function fieldFor(target) {
    let field = target?.closest?.(fieldSelector);
    if (field?.classList.contains('sf-select-option')) field = field.closest('.sf-select-control')?.querySelector('.sf-select-trigger') ?? field;
    if (!field || field.disabled || (field.tagName === 'INPUT' && excludedTypes.has(field.type))) return null;
    return field;
}
export function illuminateField(field, point) {
    animations.get(field)?.cancel();
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches || typeof field.animate !== 'function') return;
    const rect = field.getBoundingClientRect();
    if (!rect.width || !rect.height) return;
    const rtl = getComputedStyle(field).direction === 'rtl';
    const x = point ? Math.max(0,Math.min(rect.width,point.clientX-rect.left)) : rtl ? rect.width : 0;
    const y = point ? Math.max(0,Math.min(rect.height,point.clientY-rect.top)) : rect.height/2;
    const end = x <= rect.width/2 ? rect.width : 0;
    const radius = Math.max(70,Math.min(150,rect.width*.45));
    const animation = field.animate([
        { '--sf-field-light-x':`${x}px`, '--sf-field-light-y':`${y}px`, '--sf-field-light-radius':'18px', '--sf-field-light-alpha':0, offset:0 },
        { '--sf-field-light-x':`${x}px`, '--sf-field-light-y':`${y}px`, '--sf-field-light-radius':`${radius*.65}px`, '--sf-field-light-alpha':.32, offset:.16 },
        { '--sf-field-light-x':`${end}px`, '--sf-field-light-y':'50%', '--sf-field-light-radius':`${radius}px`, '--sf-field-light-alpha':.2, offset:.8 },
        { '--sf-field-light-x':`${end}px`, '--sf-field-light-y':'50%', '--sf-field-light-radius':`${radius*1.3}px`, '--sf-field-light-alpha':0, offset:1 }
    ],{duration:1300,easing:'cubic-bezier(.22,.61,.36,1)'});
    animations.set(field,animation);
    // Completed animations do not hold a painted layer or override future theme changes.
    animation.finished.then(() => { if (animations.get(field) === animation) { animation.cancel(); animations.delete(field); } }).catch(() => {});
}
document.addEventListener('pointerdown',event => {
    if (event.button !== 0) return;
    const field = fieldFor(event.target);
    if (!field) return;
    lastPointer = { field, time:Date.now() };
    illuminateField(field,event);
},true);
document.addEventListener('focusin',event => {
    const field = fieldFor(event.target);
    if (!field || (lastPointer?.field === field && Date.now()-lastPointer.time < 180)) return;
    illuminateField(field);
});
document.addEventListener('change',event => {
    const field = fieldFor(event.target);
    if (field) illuminateField(field);
});
document.addEventListener('focusout',event => {
    const field = fieldFor(event.target);
    if (field && fieldFor(event.relatedTarget) !== field) { animations.get(field)?.cancel(); animations.delete(field); }
});


