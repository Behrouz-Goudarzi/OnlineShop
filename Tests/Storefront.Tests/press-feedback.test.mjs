import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import vm from 'node:vm';
const source=await readFile(new URL('../../Shared/Storefront/wwwroot/js/press-feedback.js',import.meta.url),'utf8');
function setup() {
 const handlers={},windowHandlers={};let clicks=0;
 const attributes={};
 const element={tagName:'BUTTON',disabled:false,isConnected:true,classList:{contains(){return false;}},getAttribute(k){return attributes[k];},setAttribute(k,v){attributes[k]=v;},removeAttribute(k){delete attributes[k];},querySelector(){return null;},closest(s){return s==='[inert]'?null:this;},getBoundingClientRect(){return {left:10,right:110,top:10,bottom:60};},click(){clicks++;}};
 const document={activeElement:element,hidden:false,addEventListener(n,f){handlers[n]=f;}};
 vm.runInNewContext(source,{Map,document,window:{addEventListener(n,f){windowHandlers[n]=f;}}});
 function fire(name,values={}) {const e={target:element,pointerId:1,button:0,isPrimary:true,preventDefault(){this.prevented=true;},stopPropagation(){this.stopped=true;},...values};handlers[name](e);return e;}
 return {element,attributes,document,windowHandlers,fire,clicks:()=>clicks};
}
test('pointer hold only presses visually; release/cancel never synthesize activation',()=>{
 const s=setup();s.fire('pointerdown');assert.equal(s.attributes['data-sf-pressed'],'true');assert.equal(s.clicks(),0);
 s.fire('pointerup');assert.equal(s.attributes['data-sf-pressed'],undefined);assert.equal(s.clicks(),0);
 s.fire('pointerdown');s.fire('pointercancel');assert.equal(s.attributes['data-sf-pressed'],undefined);assert.equal(s.clicks(),0);
});
test('keyboard Enter and Space activate once on release and ignore repeats',()=>{
 for(const key of ['Enter',' ']){
  const s=setup();assert.equal(s.fire('keydown',{key}).prevented,true);assert.equal(s.clicks(),0);
  s.fire('keydown',{key,repeat:true});assert.equal(s.clicks(),0);
  s.fire('keyup',{key});assert.equal(s.clicks(),1);assert.equal(s.attributes['data-sf-pressed'],undefined);
  s.fire('keyup',{key});assert.equal(s.clicks(),1);
 }
});
test('focus loss, window blur or disconnection cancels pending keyboard activation',()=>{
 const s=setup();s.fire('keydown',{key:'Enter'});s.fire('focusout');s.fire('keyup',{key:'Enter'});assert.equal(s.clicks(),0);
 s.fire('keydown',{key:'Enter'});s.windowHandlers.blur();s.fire('keyup',{key:'Enter'});assert.equal(s.clicks(),0);
 s.fire('keydown',{key:'Enter'});s.element.isConnected=false;s.fire('keyup',{key:'Enter'});assert.equal(s.clicks(),0);
});
test('disabled, secondary buttons, text input Enter and modified activation are preserved',()=>{
 const s=setup();s.element.disabled=true;s.fire('pointerdown');assert.equal(s.attributes['data-sf-pressed'],undefined);
 s.element.disabled=false;s.fire('pointerdown',{button:2});assert.equal(s.attributes['data-sf-pressed'],undefined);
 s.element.tagName='INPUT';assert.notEqual(s.fire('keydown',{key:'Enter'}).prevented,true);
 s.element.tagName='BUTTON';assert.notEqual(s.fire('keydown',{key:'Enter',ctrlKey:true}).prevented,true);
});
test('dragging outside releases visual pressure; hidden windows clean up a touch',()=>{
 const s=setup();s.fire('pointerdown');s.fire('pointermove',{clientX:200,clientY:200});assert.equal(s.attributes['data-sf-pressed'],undefined);
 s.fire('pointermove',{clientX:50,clientY:20});assert.equal(s.attributes['data-sf-pressed'],'true');
 s.document.hidden=true;s.fire('visibilitychange');assert.equal(s.attributes['data-sf-pressed'],undefined);
});
test('checkboxes, plain links and fields outside button targets keep native interaction',()=>{
 for(const tagName of ['INPUT','A','LABEL']) {
  const s=setup();s.element.tagName=tagName;s.element.closest=()=>null;
  s.fire('pointerdown');assert.equal(s.attributes['data-sf-pressed'],undefined);
  assert.notEqual(s.fire('keydown',{key:'Enter'}).prevented,true);
  s.fire('keyup',{key:'Enter'});assert.equal(s.clicks(),0);
 }
});
