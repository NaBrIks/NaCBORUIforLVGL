// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
import {spawn} from 'node:child_process';
import {readFile,writeFile,mkdtemp,rm,mkdir} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join,dirname,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {createInterface} from 'node:readline';
import assert from 'node:assert/strict';
import {encodeProject} from '../../packages/project-codec/index.js';
import {screenContract} from '../../packages/screen-codec/index.js';
import {exampleCapabilities} from './system-page.mjs';
const encodeExample=project=>{
  const capabilities=exampleCapabilities();
  // Deliberate native-resource rejection scenarios must reach the C++ loader.
  capabilities.resources.push({name:'missing_font',type:'const lv_font_t *'});
  return encodeProject(project,capabilities);
};
const here=dirname(fileURLToPath(import.meta.url)),root=resolve(here,'../..');
const executableArgs=process.argv[2]?['--exe',resolve(process.argv[2])]:[];
const dir=await mkdtemp(join(tmpdir(),'nacborui-window-test-'));
const json=join(dir,'проект with spaces.json'),cbor=join(dir,'project.cbor');
const original=JSON.parse(await readFile(join(here,'demo.json'),'utf8'));
// The shipped demo lands on System; legacy scenarios start on Overview.
original.screens.shell.root.children.find(node=>node.id==='content').view.initial='overview';
await writeFile(json,JSON.stringify(original));await writeFile(cbor,encodeExample(original));
const settings=join(dir,'player-settings.json');
const child=spawn(process.execPath,[join(here,'run.mjs'),json,'--control','--watch','--hidden','--settings',settings,...executableArgs],{cwd:root,stdio:['pipe','pipe','pipe'],windowsHide:true});
let stderr='',next=0,closed=false,lastRequest;
child.stderr.on('data',bytes=>stderr+=bytes);
const events=[],waiters=[];
function take(predicate,timeout=15000) {
  const index=events.findIndex(predicate);if(index>=0)return Promise.resolve(events.splice(index,1)[0]);
  return new Promise((yes,no)=>{
    const waiter={predicate,yes,timer:setTimeout(()=>{waiters.splice(waiters.indexOf(waiter),1);no(Error('Player wait timeout; last request: '+JSON.stringify(lastRequest)+'; recent events: '+JSON.stringify(events.slice(-4))+'; stderr: '+stderr));},timeout)};
    waiters.push(waiter);
  });
}
createInterface({input:child.stdout}).on('line',line=>{
  let event;try{event=JSON.parse(line);}catch{return;}
  const index=waiters.findIndex(w=>w.predicate(event));
  if(index>=0){const [w]=waiters.splice(index,1);clearTimeout(w.timer);w.yes(event);}else events.push(event);
});
const exit=new Promise(yes=>child.on('close',code=>{closed=true;yes(code);}));
async function command(request){const id=++next;lastRequest=request;child.stdin.write(JSON.stringify({...request,id})+'\n');return take(e=>e.event==='result'&&e.id===id);}
async function open(path){lastRequest={op:'open',path};child.stdin.write(JSON.stringify(lastRequest)+'\n');return take(e=>e.event==='loaded'&&e.path===path);}
const inspect=(instance,...ids)=>command({op:'inspect',nodes:ids.map(id=>({id,instance}))});
const source=(result,name)=>JSON.parse(result.dataJson).sources.find(item=>item.name===name).value;
const color=value=>parseInt(value.slice(1),16);
const checked=node=>Boolean(node.state&screenContract.states.CHECKED);
const event=(instance,node,event,key)=>command({op:'event',instance,node,event,...(key===undefined?{}:{key})});
async function toggle(instance,node) {
  assert.equal((await event(instance,node,'pressed')).ok,true);
  assert.equal((await event(instance,node,'released')).ok,true);
}
try {
 await take(e=>e.event==='loaded');
 let r=await command({op:'click',node:'go_formats'});assert.equal(r.ok,true,JSON.stringify(r));
 assert.equal(r.views[0].selected,"formats",JSON.stringify(r));
 let instance=r.views[0].pageInstance;
 const readings=()=>inspect(instance,...Array.from({length:10},(_,i)=>'reading_'+i));
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='2.35 bar | 21.5 °C | Норма'),JSON.stringify(r.nodes));
 await command({op:'click',instance,node:'sample_1'});
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='2.35 bar | 21.5 °C | Норма'));
 await command({op:'click',instance,node:'units_1'});
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='34.1 psi | 70.7 °F | Норма'));
 await command({op:'click',instance,node:'sample_2'});
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='45.0 psi | 70.7 °F | ТРЕВОГА'&&checked(n)),JSON.stringify(r.nodes));
 await command({op:'click',instance,node:'units_2'});
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='310 kPa | 21.5 °C | ТРЕВОГА'));
 await command({op:'click',instance,node:'sample_3'});
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='Нет данных'));
 await command({op:'click',instance,node:'sample_0'});
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='235 kPa | 21.5 °C | Норма'&&!checked(n)));
 await command({op:'click',instance,node:'refresh'});
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='235 kPa | 21.5 °C | Норма'));
 await command({op:'click',node:'go_overview'});
 await command({op:'invoke',action:'demo.sample',value:2});
 r=await command({op:'click',node:'go_formats'});instance=r.views[0].pageInstance;
 r=await readings();assert.ok(r.nodes.every(n=>n.text==='310 kPa | 21.5 °C | ТРЕВОГА'&&checked(n)));
 await command({op:'snapshot',path:join(root,'local/presentations.bmp')});
 child.stdin.write(JSON.stringify({op:'quit'})+'\n');await exit;
 console.log('PASS: 10 components / 3 arguments / 20 rules; project and screen formats, int/double, units, alarms, unknown, explicit refresh, hidden-page activation');
} finally {
 if(!closed){child.stdin.end();await Promise.race([exit,new Promise(yes=>setTimeout(()=>{child.kill();yes();},3000))]);}
 for(const waiter of waiters)clearTimeout(waiter.timer);
 await rm(dir,{recursive:true,force:true});
}
