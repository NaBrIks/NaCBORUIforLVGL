// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
import {encode} from 'cborg';
import {decodePacket} from '@lvgl-cbor/style-codec';
import {object as only, text, integerRange} from '@lvgl-cbor/style-codec/values';
import {bindingContract} from './binding-contract.js';
import {inspectExpression, evaluateExpression, UNKNOWN} from './binding-expression.js';
import {formatBindingValue} from './bindings.js';

export const presentationLimits = {formats:32, parts:32, arguments:8, bytes:16384, textBytes:4096};
const operators = Object.keys(bindingContract.operators);
const plain = value => value instanceof Map ? Object.fromEntries([...value].map(([k,v])=>[k,plain(v)])) : Array.isArray(value) ? value.map(plain) : value;
export function compileExpression(e) {
 if(Array.isArray(e)) return [2,...e.map(compileExpression)];
 if(Object.hasOwn(e,'literal')) return [0,e.literal];
 if(e.source) return [1,e.source,e.path??[]];
 if(e.event) return [4];
 if(e.object) return [3,...Object.entries(e.object).map(([k,v])=>[k,compileExpression(v)])];
 const op=operators.indexOf(e.op);
 if(op<0) throw Error('Unknown presentation operator');
 return [10+op,...e.args.map(compileExpression)];
}
export function decodeExpression(p,depth=0) {
 if(depth>bindingContract.limits.expressionDepth+2||!Array.isArray(p)||!Number.isInteger(p[0])) throw Error('Presentation program');
 const child=p=>decodeExpression(p,depth+1);
 if(p[0]===0&&p.length===2) return {literal:plain(p[1])};
 if(p[0]===1&&p.length===3&&typeof p[1]==='string'&&Array.isArray(p[2])) return {source:p[1],...(p[2].length?{path:p[2]}:{})};
 if(p[0]===2) return p.slice(1).map(child);
 if(p[0]===3) {
  const result=Object.create(null);
  for(const pair of p.slice(1)) {
   if(!Array.isArray(pair)||pair.length!==2||typeof pair[0]!=='string'||Object.hasOwn(result,pair[0]))throw Error('Presentation object field');
   result[pair[0]]=child(pair[1]);
  }
  return {object:result};
 }
 const name=operators[p[0]-10],arity=bindingContract.operators[name];
 if(!arity||p.length-1<arity[0]||p.length-1>arity[1])throw Error('Presentation opcode/arity');
 return {op:name,args:p.slice(1).map(child)};
}
export function compileFormat(definition) {
 only(definition,['parts','unknown'],'Format definition');
 if(!Array.isArray(definition.parts)||!definition.parts.length||definition.parts.length>presentationLimits.parts) throw Error('Format parts limit');
 const unknown=definition.unknown??'--'; text(unknown,128,'Unknown text',true);
 const commands=definition.parts.map(part=>{
  if(typeof part==='string') {text(part,presentationLimits.textBytes,'Format text',true);return [0,part];}
  only(part,['arg','kind','scale','offset','step','clamp','decimals','trim'],'Format part');
  if(!integerRange(part.arg,0,presentationLimits.arguments-1)) throw Error('Format argument');
  if(part.kind==='text') {
   only(part,['arg','kind'],'Text format part'); return [2,part.arg];
  }
  if(part.kind!=='number') throw Error('Format kind');
  const scale=part.scale??1,offset=part.offset??0,step=part.step??0,decimals=part.decimals??-1,trim=part.trim??false;
  if(part.decimals!==undefined&&!integerRange(part.decimals,0,6))throw Error('Format decimals');
  if(![scale,offset,step].every(Number.isFinite)||step<0||!integerRange(decimals,-1,6)||typeof trim!=='boolean') throw Error('Numeric format parameters');
  const clamp=part.clamp??[null,null];
  if(!Array.isArray(clamp)||clamp.length!==2||(part.clamp!==undefined&&(!clamp.every(Number.isFinite)||clamp[0]>clamp[1]))) throw Error('Format clamp');
  return [1,part.arg,scale,offset,step,...clamp,decimals,trim];
 });
 if(commands.filter(c=>c[0]===0).reduce((n,c)=>n+new TextEncoder().encode(c[1]).length,0)>presentationLimits.textBytes)throw Error('Format output limit');
 const bytes=encode([unknown,commands]);
 if(bytes.length>presentationLimits.bytes) throw Error('Format byte limit');
 return bytes;
}
export function decodeFormat(bytes) {
 const header=plain(decodePacket(bytes,presentationLimits.bytes));
 if(!Array.isArray(header)||header.length!==2||!Array.isArray(header[1]))throw Error('Format header');
 const [unknown,commands]=header;
 if(typeof unknown!=='string')throw Error('Format unknown text');
 const parts=commands.map(c=>{
  if(!Array.isArray(c))throw Error('Format command');
  if(c[0]===0&&c.length===2) return c[1];
  if(c[0]===2&&c.length===2) return {arg:c[1],kind:'text'};
  if(c[0]!==1||c.length!==9||typeof c[8]!=='boolean'||!integerRange(c[7],-1,6)||![c[2],c[3],c[4]].every(Number.isFinite)||
   (c[5]===null?c[6]!==null:![c[5],c[6]].every(Number.isFinite))) throw Error('Format command');
  return {arg:c[1],kind:'number',...(c[2]!==1?{scale:c[2]}:{}),...(c[3]!==0?{offset:c[3]}:{}),...(c[4]!==0?{step:c[4]}:{}),...(c[5]!==null?{clamp:[c[5],c[6]]}:{}),...(c[7]!==-1?{decimals:c[7]}:{}),...(c[8]?{trim:true}:{})};
 });
 const result={parts,unknown}; compileFormat(result); return result;
}
export function compileFormats(formats={}) {
 only(formats,Object.keys(formats),'Formats');
 if(Object.keys(formats).length>presentationLimits.formats) throw Error('Format count limit');
 const result=new Map(); let bytes=0;
 for(const [name,definition] of Object.entries(formats)) {
  text(name,63,'Format name'); const program=compileFormat(definition); bytes+=program.length;
  if(bytes>presentationLimits.bytes) throw Error('Formats byte limit'); result.set(name,program);
 }
 return result;
}
export function decodeFormats(formats) {
 if(!(formats instanceof Map)) throw Error('Formats map');
 return Object.fromEntries([...formats].map(([name,bytes])=>[name,decodeFormat(bytes)]));
}
export function formatReferences(selector,formats,projectFormats) {
 const refs=[];
 function visit(e) {
  if(e&&typeof e.literal==='string') {
   const ref=e.literal,match=/^(screen|project):(.+)$/.exec(ref);
   if(!match) throw Error('Qualified format reference required');
   const definitions=match[1]==='screen'?formats:projectFormats;
   if(definitions!==undefined&&!Object.hasOwn(definitions,match[2])) throw Error('Unknown format '+ref);
   refs.push(ref); return;
  }
  if(e?.op!=='select'||e.args.length!==3) throw Error('Format selector requires literal references or select');
  visit(e.args[1]); visit(e.args[2]);
 }
 visit(selector); return refs;
}
export function compilePresentation(rule,formats,projectFormats,capabilities) {
 only(rule,['scope','method','value','format'],'Presentation');
 inspectExpression(rule.value,{capabilities});
 let program=compileExpression(rule.value);
 if(rule.format!==undefined) {
  if(!Array.isArray(rule.value)||rule.value.length>presentationLimits.arguments) throw Error('Presentation arguments');
  const selector=typeof rule.format==='string'?{literal:rule.format}:rule.format;
  inspectExpression(selector,{capabilities});
  const refs=formatReferences(selector,formats,projectFormats);
  const argumentSchemas=rule.value.map(e=>inspectExpression(e,{capabilities}).schema);
  for(const ref of refs) {
   const index=ref.indexOf(':'),scope=ref.slice(0,index),name=ref.slice(index+1); const definition=(scope==='screen'?formats:projectFormats)?.[name];
   for(const part of definition?.parts??[]) {
    if(typeof part==='string') continue;
    if(part.arg>=rule.value.length) throw Error('Missing format argument');
    const schema=argumentSchemas[part.arg];
    if(schema&&part.kind==='number'&&!['integer','number'].includes(schema.type)) throw Error('Numeric format argument type');
    if(schema&&part.kind==='text'&&['object','array','tuple'].includes(schema.type)) throw Error('Scalar format argument required');
   }
  }
  program=[5,compileExpression(selector),program];
 }
 return program;
}
export function evaluatePresentation(rule,{sources={},formats={},projectFormats={}}={}) {
 const values=evaluateExpression(rule.value,{sources});
 if(rule.format===undefined) return values;
 const selector=typeof rule.format==='string'?{literal:rule.format}:rule.format;
 const ref=evaluateExpression(selector,{sources});
 if(ref===UNKNOWN) return '--';
 const index=ref.indexOf(':'),scope=ref.slice(0,index),name=ref.slice(index+1); const definition=(scope==='screen'?formats:projectFormats)[name];
 if(!definition) throw Error('Unknown format '+ref);
 if(values===UNKNOWN) return definition.unknown??'--';
 let output='';
 for(const part of definition.parts) {
  if(typeof part==='string') output+=part;
  else {
   let value=values[part.arg];
   if(part.kind==='number') {
    if(typeof value!=='number'||!Number.isFinite(value)) throw Error('Numeric format argument');
    value=value*(part.scale??1)+(part.offset??0);
    if(part.step) value=Math.sign(value)*Math.floor(Math.abs(value/part.step)+.5)*part.step;
    if(part.clamp) value=Math.max(part.clamp[0],Math.min(part.clamp[1],value));
    if(!Number.isFinite(value)) throw Error('Format nonfinite');
   }
   let rendered=formatBindingValue(value,part.decimals===undefined?{}:{precision:part.decimals});
   if(part.trim&&rendered.includes('.')&&!/[eE]/.test(rendered)) rendered=rendered.replace(/0+$/,'').replace(/\.$/,'');
   output+=rendered;
  }
  if(new TextEncoder().encode(output).length>presentationLimits.textBytes) throw Error('Format output limit');
 }
 return output;
}
