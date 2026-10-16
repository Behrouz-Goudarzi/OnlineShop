import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import vm from 'node:vm';
const source = await readFile(new URL('../../Presentations/BackOffice/wwwroot/service-worker.published.js', import.meta.url),'utf8');
function setup() {
 const listeners={}, deleted=[];
 const cache={ async match() { return new Response('admin shell'); } };
 vm.runInNewContext(source,{URL,Request,Response,self:{location:{href:'https://shop.test/admin/service-worker.js'},assetsManifest:{version:'v2',assets:[{url:'index.html',hash:'sha256-fixture'}]},importScripts(){},addEventListener(n,f){listeners[n]=f;}},caches:{async open(){return cache;},async keys(){return ['storefront-admin-shell-v1','storefront-admin-shell-v2','daily-green-shell-v1'];},async delete(k){deleted.push(k);}},fetch(){throw Error('unexpected network');}});
 return {listeners,deleted};
}
function request(s,path,overrides={}) {
 let response;
 s.listeners.fetch({request:{url:'https://shop.test/admin/'+path,method:'GET',mode:'navigate',headers:new Headers(),...overrides},respondWith(r){response=r;}});
 return response;
}
test('admin routes use the scoped shell, API and authenticated requests bypass it',async()=>{
 const s=setup();
 for(const path of ['', 'products','orders','inventory','customers','reports','settings','components']) assert.equal(await (await request(s,path)).text(),'admin shell');
 for(const path of ['api/orders','login','products/secret','../orders']) assert.equal(request(s,path),undefined);
 assert.equal(request(s,'orders',{method:'POST'}),undefined);
 assert.equal(request(s,'index.html',{headers:new Headers({Authorization:'Bearer fixture'})}),undefined);
});
test('admin activation preserves storefront caches',async()=>{
 const s=setup(); let pending;
 s.listeners.activate({waitUntil(p){pending=p;}}); await pending;
 assert.deepEqual(s.deleted,['storefront-admin-shell-v1']);
});
