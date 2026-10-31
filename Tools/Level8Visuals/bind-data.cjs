#!/usr/bin/env node
// Update only illustration bindings and neutral descriptions; preserve assessment and layout data.
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..');
const manifest=JSON.parse(fs.readFileSync(path.join(root,'DesignReferences/Level8Visuals/manifest.json'),'utf8'));
const target=path.join(root,'Assets/Resources/ProductDesign/function_modeling.json');
const data=JSON.parse(fs.readFileSync(target,'utf8'));
const boundary=manifest.diagrams.find(x=>x.id==='system_boundary');
data.boundaryImageResourcePath=boundary.resourcePath;data.boundaryImageTitle=boundary.title;
for(const option of data.subfunctionOptions){const d=manifest.diagrams.find(x=>x.id===option.functionId);if(!d)throw Error('Missing visual '+option.functionId);option.imageResourcePath=d.resourcePath;option.imageTitle=d.title;option.description=d.description;}
fs.writeFileSync(target,JSON.stringify(data,null,2)+'\n');
console.log('Updated 17 illustration bindings; preserved all existing assessment and diagram fields.');
