#!/usr/bin/env node
// Verify the data-only migration, complete visual coverage and evidence-release boundaries.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),sharp=require('sharp');
const root=path.resolve(__dirname,'../..');
const read=file=>JSON.parse(fs.readFileSync(file,'utf8'));
const data=read(path.join(root,'Assets/Resources/ProductDesign/concept_test.json'));
const manifest=read(path.join(__dirname,'manifest.json'));
let checks=0;function assert(ok,message){checks++;if(!ok)throw Error(message);}
const groups=['objectiveOptions','methodOptions','metricOptions','passCriteriaOptions'];
function assessmentOnly(d){const c=JSON.parse(JSON.stringify(d));for(const prefix of ['failureIntroVisual','summaryVisual'])for(const suffix of ['ResourcePath','Title','Description'])delete c[prefix+suffix];for(const r of c.requirements){for(const key of ['illustrationResourcePath','illustrationTitle','illustrationDescription','resultMetrics'])delete r[key];for(const group of groups)for(const o of r[group])delete o.shortLabel;}for(const s of c.diagnosisSteps)for(const prefix of ['beforeSubmitVisual','afterSubmitVisual'])for(const suffix of ['ResourcePath','Title','Description'])delete s[prefix+suffix];return c;}
(async()=>{
  const hash=crypto.createHash('sha256').update(JSON.stringify(assessmentOnly(data))).digest('hex');
  assert(hash===fs.readFileSync(path.join(__dirname,'assessment-baseline.sha256'),'utf8').trim(),'Existing assessment fields / options / scoring IDs changed');
  assert(data.contentVersion===2,'Content version changed');assert(data.requirements.length===12,'Requirement count changed');assert(data.diagnosisSteps.length===6,'Diagnosis count changed');
  const byId=new Map(manifest.diagrams.map(d=>[d.id,d]));const allRefs=[data.failureIntroVisualResourcePath,data.summaryVisualResourcePath];let metrics=0,optionRefs=0;
  for(let i=0;i<12;i++){
    const r=data.requirements[i],d=byId.get('r'+String(i+1).padStart(2,'0'));
    assert(d.requirementId===r.requirementId,'Requirement art ID mismatch '+r.displayId);
    assert(r.illustrationResourcePath===d.resourcePath,'Requirement resource mismatch '+r.displayId);allRefs.push(r.illustrationResourcePath);
    assert(r.illustrationTitle===d.title&&r.illustrationDescription===d.description,'Visual text mismatch '+r.displayId);
    assert(r.resultMetrics.length>0&&r.resultMetrics.length<=3,'Unexpected metric card count '+r.displayId);
    assert(JSON.stringify(r.resultMetrics)===JSON.stringify(d.resultMetrics),'Exported metric facts differ from manifest');
    for(const m of r.resultMetrics){for(const f of ['label','targetText','observedText','scopeText'])assert(typeof m[f]==='string'&&m[f].trim(),'Missing metric '+f+' '+r.displayId);metrics++;}
    for(const group of groups){assert(r[group].length===4,'Choice count changed');for(const o of r[group]){assert(o.shortLabel&&o.shortLabel.length<=58,'Missing / oversized compact label '+o.optionId);optionRefs++;}}
    const labels=JSON.stringify(d.labels);assert(!/3,?150|99\.5%|99\.8%|\b62%|\b94%|\b22 seconds|\b32.hour|all 60|2,?000|Pass\b|Fail\b|correct answer/i.test(labels),'Result or answer leaked into planning art '+r.displayId);
  }
  const allowedStages=new Map([['intro',0],['D1-after',1],['D2-after',2],['D3-after',3],['D4-after',4],['D5-after',5],['D6-after',6],['summary',7]]);
  for(let i=0;i<6;i++){
    const s=data.diagnosisSteps[i],sequence=manifest.diagnosisSequence[i],before=byId.get(sequence.before),after=byId.get(sequence.after);
    assert(s.stepId===sequence.stepId,'Diagnosis step ID changed');assert(s.beforeSubmitVisualResourcePath===before.resourcePath&&s.afterSubmitVisualResourcePath===after.resourcePath,'Diagnosis binding mismatch '+s.stepId);
    assert(s.beforeSubmitVisualResourcePath!==s.afterSubmitVisualResourcePath,'Missing evidence state '+s.stepId);
    assert(allowedStages.get(before.stage)===i,'Before-submit image reveals future evidence '+s.stepId);assert(allowedStages.get(after.stage)===i+1,'After-submit image at wrong evidence stage '+s.stepId);
    for(const p of ['beforeSubmitVisual','afterSubmitVisual'])for(const k of ['Title','Description'])assert(s[p+k]&&s[p+k].trim(),'Missing accessible visual '+p+k);
    allRefs.push(s.beforeSubmitVisualResourcePath,s.afterSubmitVisualResourcePath);
  }
  assert(new Set(allRefs).size===20,'Expected 20 unique images covering all phases');assert(manifest.diagrams.length===20,'Expected 20 editable sources');
  const guids=new Set();
  for(const d of manifest.diagrams){assert(allRefs.includes(d.resourcePath),'Unbound artwork '+d.id);const png=path.join(root,'Assets/Resources',d.resourcePath+'.png'),meta=fs.readFileSync(png+'.meta','utf8');const info=await sharp(png).metadata();assert(info.width===1280&&info.height===720&&info.format==='png','Invalid image '+d.id);assert(fs.existsSync(path.join(__dirname,'svg',d.id+'.svg')),'Missing SVG '+d.id);assert(/textureType: 8\b/.test(meta)&&/spriteMode: 1\b/.test(meta)&&/enableMipMap: 0\b/.test(meta),'Invalid Sprite import '+d.id);const guid=/^guid: ([a-f\d]{32})$/m.exec(meta)?.[1];assert(guid&&!guids.has(guid),'Missing/duplicate asset GUID '+d.id);guids.add(guid);}
  assert(/95th.percentile/.test(data.requirements[11].resultMetrics[0].observedText),'R12 percentile qualifier lost');
  assert(/confirmed physical isolation; 95th percentile/.test(data.requirements[11].resultMetrics[0].scopeText),'R12 scope / percentile qualifier lost');
  assert(/maximum passenger update delay of 22 seconds/i.test(data.diagnosisSteps[5].afterSubmitVisualDescription),'D6 maximum-delay qualifier lost');
  assert(/99%/.test(data.requirements[2].resultMetrics[0].observedText),'R3 coverage qualifier lost');
  assert(data.requirements[7].resultMetrics.length===3,'R8 must separately show horizon, recall and false-alarm rate');
  const report={passed:true,checks,illustrations:20,requirementVisuals:12,diagnosisEvidenceVisuals:6,introAndSummary:2,resultMetricCards:metrics,planningOptionCompactLabels:optionRefs,assessmentContentPreserved:true,assessmentHash:hash,contentVersion:2,format:'1280 × 720 PNG; Unity Sprite Single; no mipmaps',evidenceGating:'Each before-submit image is the latest previously revealed stage. No future queue, priority or repaired-state evidence is used.',visualReview:'Both contact sheets inspected. Individual requirement and diagnostic images reviewed for overlap, image purpose and concrete objects. Event packet layouts and empty record fields are schematic, not extra observed samples.'};fs.writeFileSync(path.join(__dirname,'asset-validation.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report));
})().catch(e=>{console.error(e);process.exit(1)});
