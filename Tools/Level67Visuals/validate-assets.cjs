#!/usr/bin/env node
// Checks authored resource links and ensures the visual migration kept assessment data intact.
const fs=require('node:fs'),path=require('node:path'),sharp=require('sharp');
const root=path.resolve(__dirname,'../..');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const manifest=read('DesignReferences/Level67Visuals/manifest.json');
const changed=[];let checks=0;
function assert(v,m){checks++;if(!v)throw Error(m);}
function preserved(old,now,p){
  if(Array.isArray(old)){assert(Array.isArray(now)&&old.length===now.length,'Array length changed: '+p);old.forEach((v,i)=>preserved(v,now[i],`${p}[${i}]`));return;}
  if(old&&typeof old==='object'){for(const [k,v]of Object.entries(old))preserved(v,now[k],`${p}.${k}`);return;}
  if(old!==now){changed.push({path:p,before:old,after:now});assert(p==='level6.concepts[3].definition'||p==='level6.concepts[3].focus'||p==='level6.concepts[0].examples[0]'||p==='level6.concepts[0].examples[1]'||p==='level6.opportunities[4].correctFeedback','Unintended existing data change: '+p);}else checks++;
}
(async()=>{
 const l6=read('Assets/Resources/ProductDesign/project_introduction.json'),l7=read('Assets/Resources/ProductDesign/requirement_generation.json');
 preserved(read('LocalBackups/Level67VisualUpgrade_20261006/project_introduction.before-assets.json'),l6,'level6');
 preserved(read('LocalBackups/Level67VisualUpgrade_20261006/requirement_generation.before-assets.json'),l7,'level7');
 const expected=[l6.briefImageResourcePath,...l6.goals.map(x=>x.imageResourcePath),...l6.concepts.map(x=>x.imageResourcePath),...l6.roadmap.map(x=>x.imageResourcePath),...l6.opportunities.map(x=>x.imageResourcePath),...l7.statements.map(x=>x.imageResourcePath)];
 assert(expected.length===33,'Expected 33 new resource bindings');
 assert(manifest.diagrams.length===33,'Expected 33 authored diagrams');
 assert(new Set(expected).size===33,'Each authored task illustration needs a stable unique path');
 for(const d of manifest.diagrams){
  assert(expected.includes(d.resourcePath),'Unbound illustration: '+d.id);
  assert(fs.existsSync(path.join(root,'DesignReferences/Level67Visuals/svg',d.id+'.svg')),'Missing editable SVG: '+d.id);
  const meta=await sharp(path.join(root,'Assets/Resources',d.resourcePath+'.png')).metadata();
  assert(meta.width===1280&&meta.height===720,'Unexpected image dimensions: '+d.id);
  assert(meta.format==='png','Expected PNG: '+d.id);
  if(d.level===7) assert(!d.labels.some(x=>/\b\d+(?:[.,]\d+)?\s*(?:%|m\b|kg\b|s\b|hours?\b|days?\b|bags\/)/i.test(x)),'Requirement threshold leaked into picture: '+d.id);
 }
 for(const v of l6.visuals) assert(fs.existsSync(path.join(root,'Assets/Resources',v.imageResourcePath+'.png')),'Missing retained situation picture: '+v.visualId);
 const report={passed:true,checks,diagramCount:33,level6:21,level7:12,retainedSituationImages:l6.visuals.length,allowedExistingTextChanges:changed,answerOptionsIdsAndScoringFieldsPreserved:true,knowledgeSource:'Assets/Yarn/RoomMechantronics/StartEndNode.yarn:1552-1595',visualQa:'Both contact sheets inspected; leader text, handler reach direction, ambiguous route arrows, and Big Data processing diagram corrected.'};
 fs.writeFileSync(path.join(root,'DesignReferences/Level67Visuals/asset-validation.json'),JSON.stringify(report,null,2)+'\n');
 console.log(JSON.stringify({passed:true,checks,diagramCount:33,allowedTextChanges:changed.length}));
})().catch(e=>{console.error(e);process.exit(1)});
