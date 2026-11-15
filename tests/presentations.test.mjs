// SPDX-License-Identifier: MIT
import test from 'node:test';
import assert from 'node:assert/strict';
import {encode,decode} from 'cborg';
import {readFileSync} from 'node:fs';
import {compileExpression,compileFormat,compileFormats,decodeFormat,decodeExpression,evaluatePresentation} from '../packages/screen-codec/presentation.js';
import {encodeProject,decodeProject} from '../packages/project-codec/index.js';
import {exampleCapabilities} from '../examples/windows_player/system-page.mjs';
const project=JSON.parse(readFileSync(new URL('../examples/windows_player/demo.json',import.meta.url)));
const screen=project.screens.formats,rule=screen.root.children.find(n=>n.id==='reading_0').presentations[0];
const context=(choice=0,pressure=235000,alarm=false)=>({projectFormats:project.formats,formats:screen.formats,sources:{'demo.choice':choice,'demo.measurement':{pressure,temperature:21.5,alarm}}});
test('shared project/screen formats select all units and format three raw values',()=>{
 assert.equal(evaluatePresentation(rule,context()),'2.35 bar | 21.5 °C | Норма');
 assert.equal(evaluatePresentation(rule,context(1)),'34.1 psi | 70.7 °F | Норма');
 assert.equal(evaluatePresentation(rule,context(2)),'235 kPa | 21.5 °C | Норма');
 assert.equal(evaluatePresentation(rule,context(0,310000,true)),'3.10 bar | 21.5 °C | ТРЕВОГА');
 const c=context();delete c.sources['demo.measurement'];assert.equal(evaluatePresentation(rule,c),'Нет данных');
});
test('CBOR project roundtrip preserves shared programs, conditions and method scopes',()=>{
 const caps=exampleCapabilities(),bytes=encodeProject(project,caps),decoded=decodeProject(bytes,caps);
 assert.deepEqual(encodeProject(decoded,caps),bytes);
 assert.equal(decoded.screens.formats.root.children.find(n=>n.id==='reading_0').presentations[1].scope,'common');
});
test('bounded commands reject malformed formats and opcodes',()=>{
 for(const parts of [[{arg:0,kind:'number',decimals:-1}],[{arg:8,kind:'number'}],[{arg:0,kind:'number',step:-1}],[{arg:0,kind:'number',clamp:[2,1]}],[{arg:0,kind:'number',scale:Infinity}],['x'.repeat(4096),'y']])assert.throws(()=>compileFormat({parts}));
 for(const wire of [[0,'a','ignored'],[1,'a'],[100],[10],[3,['key',[0,1]],['key',[0,2]]]])assert.throws(()=>decodeExpression(wire));
 for(const wire of [[null,[[0,'x']]],['--',[[1,0,1,0,0,null,1,2,false]]],['--',[[1,0,1,0,0,null,null,2,1]]],['--',[[0,'x','extra']]],['--',[[1,0,1,0,0,null,null,9,false]]]])assert.throws(()=>decodeFormat(encode(wire)));
 assert.throws(()=>compileFormats(Object.fromEntries(Array.from({length:33},(_,i)=>['f'+i,{parts:['x']}]))));
});
test('unknown format references and missing arguments are compile errors',()=>{
 for(const mutation of [r=>r.format='project:missing',r=>r.value=[],r=>r.value[0]={literal:'text'}]){
  const p=structuredClone(project);mutation(p.screens.formats.root.children.find(n=>n.id==='reading_0').presentations[0]);assert.throws(()=>encodeProject(p,exampleCapabilities()));
 }
});
test('numeric transform order is scale, offset, step, clamp, decimals, trim',()=>{
 const r={value:[{literal:2.26}],format:'screen:f'};
 assert.equal(evaluatePresentation(r,{formats:{f:{parts:[{arg:0,kind:'number',scale:2,offset:1,step:.5,clamp:[0,5],decimals:2,trim:true}]}}}),'5');
});

test('published opcode assignments remain stable',()=>{
 const contract=JSON.parse(readFileSync(new URL('../contracts/presentation-api-v1.json',import.meta.url),'utf8').replace(/^\uFEFF/,''));
 for(const [name,code] of Object.entries(contract.expressionOpcodes)) {
  if(code>=10)assert.equal(compileExpression({op:name,args:[]})[0],code);
 }
});
