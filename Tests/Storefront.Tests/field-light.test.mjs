import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import vm from 'node:vm';
const source = await readFile(new URL('../../Shared/Storefront/wwwroot/js/field-light.js',import.meta.url),'utf8');
function setup({rtl=false,reduced=false,type='button',tagName='BUTTON'}={}) {
 const handlers={}, calls=[];
 const field={tagName,type,disabled:false,classList:{contains(){return false;}},closest(){return this;},getBoundingClientRect(){return {left:100,top:30,width:300,height:48};},animate(frames,options){const animation={frames,options,cancelled:false,cancel(){this.cancelled=true;},finished:new Promise(()=>{})};calls.push(animation);return animation;}};
 vm.runInNewContext(source.replace('export function ','function '),{WeakMap,Set,Date,Math,getComputedStyle(){return {direction:rtl?'rtl':'ltr'};},window:{matchMedia(){return {matches:reduced};}},document:{addEventListener(name,handler){handlers[name]=handler;}}});
 return {handlers,calls,field};
}
test('select wave starts at the click, travels to the far edge and repeated clicks replace it',()=>{
 const s=setup();
 s.handlers.pointerdown({target:s.field,button:0,clientX:160,clientY:42});
 assert.equal(s.calls[0].frames[0]['--sf-field-light-x'],'60px');
 assert.equal(s.calls[0].frames[0]['--sf-field-light-y'],'12px');
 assert.equal(s.calls[0].frames.at(-1)['--sf-field-light-x'],'300px');
 assert.equal(s.calls[0].frames.at(-1)['--sf-field-light-alpha'],0);
 assert.equal(s.calls[0].options.duration,1300);
 s.handlers.focusin({target:s.field}); assert.equal(s.calls.length,1);
 s.handlers.pointerdown({target:s.field,button:0,clientX:380,clientY:50});
 assert.equal(s.calls.length,2);assert.equal(s.calls[0].cancelled,true);
 assert.equal(s.calls[1].frames.at(-1)['--sf-field-light-x'],'0px');
 s.handlers.focusout({target:s.field});assert.equal(s.calls[1].cancelled,true);
});
test('keyboard focus begins at the logical start in RTL and custom select buttons remain eligible',()=>{
 const s=setup({rtl:true,tagName:'BUTTON',type:'button'});
 s.handlers.focusin({target:s.field});
 assert.equal(s.calls[0].frames[0]['--sf-field-light-x'],'300px');
 assert.equal(s.calls[0].frames.at(-1)['--sf-field-light-x'],'0px');
});
test('reduced motion, disabled selects and excluded controls do not animate',()=>{
 const reduced=setup({reduced:true}); reduced.handlers.focusin({target:reduced.field});assert.equal(reduced.calls.length,0);
 const disabled=setup();disabled.field.disabled=true;disabled.handlers.focusin({target:disabled.field});assert.equal(disabled.calls.length,0);
 const checkbox=setup({type:'checkbox',tagName:'INPUT'});checkbox.handlers.focusin({target:checkbox.field});assert.equal(checkbox.calls.length,0);
});

test('ordinary text inputs are outside the select light selector',()=>{
 const s=setup({type:'text',tagName:'INPUT'});
 s.field.closest=()=>null;
 s.handlers.focusin({target:s.field});
 s.handlers.pointerdown({target:s.field,button:0,clientX:160,clientY:42});
 assert.equal(s.calls.length,0);
});
