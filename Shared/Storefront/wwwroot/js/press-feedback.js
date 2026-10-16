// Native pointer click remains responsible for activation: never activate on pointerdown.
const pressSelector = 'button:not(.sf-input):not(.sf-select-option),summary,[role=button],input[type=button],input[type=submit],input[type=reset],a.button,a.sf-button,a.icon-button,a.sf-icon-button';
const pointers = new Map();
let keyboard;
function pressTarget(target) {
    const element = target?.closest?.(pressSelector);
    if (!element || element.disabled || element.getAttribute('aria-disabled') === 'true' || element.querySelector('input:disabled') || element.closest('[inert]')) return null;
    return element;
}
function mark(element, pressed) {
    if (pressed) element.setAttribute('data-sf-pressed','true');
    else element.removeAttribute('data-sf-pressed');
}
function releaseAll() {
    pointers.forEach(element => mark(element,false)); pointers.clear();
    if (keyboard) mark(keyboard.element,false);
    keyboard = null;
}
document.addEventListener('pointerdown', event => {
    if (event.button !== 0 || event.isPrimary === false) return;
    const element = pressTarget(event.target);
    if (!element) return;
    pointers.set(event.pointerId,element); mark(element,true);
},true);
document.addEventListener('pointermove',event => {
    const element = pointers.get(event.pointerId);
    if (!element) return;
    const rect = element.getBoundingClientRect();
    mark(element,!element.disabled && event.clientX >= rect.left && event.clientX <= rect.right && event.clientY >= rect.top && event.clientY <= rect.bottom);
},true);
for (const name of ['pointerup','pointercancel']) document.addEventListener(name,event => {
    const element = pointers.get(event.pointerId);
    if (element) { mark(element,false); pointers.delete(event.pointerId); }
},true);
// Enter normally activates several native controls on keydown. Defer those keys to release,
// preserving text-input form submission, checkbox/radio behavior and arrow navigation.
document.addEventListener('keydown',event => {
    if (!['Enter',' '].includes(event.key) || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
    const element = pressTarget(event.target);
    if (!element || element.tagName === 'INPUT' || element.tagName === 'LABEL' || (element.tagName === 'A' && event.key === ' ')) return;
    event.preventDefault(); event.stopPropagation();
    if (event.repeat || keyboard) return;
    keyboard = {element,key:event.key}; mark(element,true);
},true);
document.addEventListener('keyup',event => {
    if (!keyboard || event.key !== keyboard.key) return;
    event.preventDefault(); event.stopPropagation();
    const element = keyboard.element;
    mark(element,false); keyboard = null;
    if (element.isConnected && document.activeElement === element && pressTarget(element)) element.click();
},true);
document.addEventListener('focusout',event => {
    if (keyboard?.element === event.target) { mark(keyboard.element,false); keyboard = null; }
});
window.addEventListener('blur',releaseAll);
document.addEventListener('visibilitychange',() => { if (document.hidden) releaseAll(); });


