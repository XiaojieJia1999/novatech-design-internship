'use strict';
const $ = id => document.getElementById(id);
const state = {csrf:'', rooms:[], room:'', packs:[], pack:null, dirty:false, busy:false, jobs:[], generationAvailable:false, generationTimeoutSeconds:null};
const statusNames = {draft:'Draft · Review needed',published:'Published',withdrawn:'Withdrawn'};
const typeNames = {multiple_choice:'Multiple choice',hotspot:'Matching',sequence:'Sequence',assembly:'Assembly'};
const payloadNames = {multiple_choice:'choiceTask',hotspot:'hotspotTask',sequence:'sequenceTask',assembly:'assemblyTask'};
const typeDrafts = new Map();
const textNames = {instruction:'Instructions',explanation:'Mentor explanation (required)',question:'Question',label:'Display text',description:'Description',prompt:'Matching prompt',correctFeedback:'Correct-answer feedback',wrongFeedback:'Incorrect-answer feedback',feedback:'Feedback',wrongPosFeedback:'Wrong-position feedback',missingFeedback:'Missing-module feedback',missingModuleFeedback:'Missing-module feedback',extraModuleFeedback:'Extra-module feedback',portLabel:'Port label'};
const EXPLANATION_MAX_LENGTH=150;
const explanationHint=`Required, at most ${EXPLANATION_MAX_LENGTH} characters including spaces and punctuation (UTF-16 units); the mentor name is added separately. Write one or two complete sentences as you would say them to a learner. Explain the answer's main relationship and why it works, using contractions where they sound natural. Keep technical terms clear and avoid fragments or lists joined by semicolons. The same explanation follows a pass or three unsuccessful attempts, so leave out praise, blame, “Correct.” and guesses about the learner's mistakes.`;
const terminalExplanationRule='After passing or three unsuccessful attempts, the mentor reads the required question-level explanation below.';
const feedbackRules = {
 multiple_choice:['Correct answer: the game shows the question’s correct-answer feedback, not the option’s own feedback.','Wrong answer: the chosen option’s feedback is used first. If it is blank, the default wrong-answer feedback is used; if both are blank, the game uses a built-in hint.','After three wrong attempts, the game shows the last wrong-answer feedback, reveals the answer, and reuses the correct-answer explanation without its leading “Correct.”.'],
 sequence:['During retries, the game shows all hints for cards in the wrong position in a scrollable feedback area. Blank hints are skipped.',terminalExplanationRule],
 hotspot:['During retries, the game shows feedback for all incorrect or unanswered matches in a scrollable feedback area. A blank wrong-match hint falls back to revealing the correct match.','Individual correct-match feedback is not displayed.',terminalExplanationRule],
 assembly:['During retries, the game shows all hints for missing required modules, extra modules, missing required connections or forbidden connections in a scrollable feedback area.','A required module’s own hint takes priority over the default missing-module hint. Missing hints for optional modules are not used.','Connection hints are used directly: write a useful explanation for every required or forbidden connection.',terminalExplanationRule]
};
let noticeTimer, pollTimer;
function notice(message) { $('notice').textContent=message; $('notice').hidden=false; clearTimeout(noticeTimer); noticeTimer=setTimeout(()=>$('notice').hidden=true,9000); }
function element(tag,text,cls) {const el=document.createElement(tag); if(text!==undefined)el.textContent=text; if(cls)el.className=cls;return el;}
function durationText(seconds){
 if(typeof seconds!=='number'||!Number.isFinite(seconds)||seconds<0)return null;
 const rounded=Math.round(seconds*10)/10,minutes=Math.floor(rounded/60),remainder=Number((rounded-minutes*60).toFixed(1));
 const parts=[];if(minutes)parts.push(`${minutes} minute${minutes===1?'':'s'}`);if(remainder||!minutes)parts.push(`${remainder} second${remainder===1?'':'s'}`);return parts.join(' ');
}
async function api(path,method='GET',body) {
  const response=await fetch('/admin/api'+path,{method,headers:{'Content-Type':'application/json','X-CSRF-Token':state.csrf},body:body===undefined?undefined:JSON.stringify(body)});
  const result=await response.json();
  if(!response.ok){if(response.status===401){showLogin();}throw new Error(typeof result.detail==='string'?result.detail:JSON.stringify(result.detail));}
  return result;
}
function showLogin(){clearTimeout(pollTimer);$('loginPanel').hidden=false;$('workspace').hidden=true;$('logout').hidden=true;}
async function guard(action){if(state.busy)return;state.busy=true;try{await action();}catch(error){notice(error.message);}finally{state.busy=false;}}
function canLeave(){return !state.dirty||window.confirm('You have unsaved changes. Discard them?');}
function markDirty(){state.dirty=true;$('dirty').textContent='Unsaved changes';$('reviewed').checked=false;renderValidation();updatePublish();}
function renderValidation(){const p=state.pack;if(!p)return;const valid=$('validation');valid.className='validation'+(state.dirty||p.validationErrors.length?' error':'');valid.textContent=state.dirty?'Unsaved changes. Save and validate before reviewing this set.':p.validationErrors.length?'Validation failed:\n'+p.validationErrors.join('\n'):'Structure validated. Review the questions, answers and mentor explanations for accuracy and neutral wording before publishing.';}
function updatePublish(){const p=state.pack;$('publish').disabled=!p||p.status!=='draft'||state.dirty||!$('reviewed').checked||p.validationErrors.length>0;}
async function enter(){const catalog=await api('/catalog');state.rooms=catalog.rooms;state.generationAvailable=catalog.generationAvailable;state.generationTimeoutSeconds=catalog.generationTimeoutSeconds;state.room=state.room||state.rooms[0].roomId;$('model').textContent='AI · '+catalog.model;$('generate').disabled=!catalog.generationAvailable;const timeout=durationText(state.generationTimeoutSeconds);$('generationTiming').hidden=!timeout||state.generationTimeoutSeconds<=0;if(!$('generationTiming').hidden)$('generationTiming').textContent=`A complete set can take several minutes. The AI request timeout is ${timeout}. You can keep working on other drafts while it runs. Failed requests are not retried automatically.`;$('loginPanel').hidden=true;$('workspace').hidden=false;$('logout').hidden=false;renderRooms();await refresh();await pollJobs();}
function renderRooms(){const nav=$('rooms');nav.replaceChildren();state.rooms.forEach((room,index)=>{const b=element('button',`Level ${index+2} · ${room.name}`,room.roomId===state.room?'active':'');b.onclick=()=>guard(async()=>{if(!canLeave())return;state.room=room.roomId;state.pack=null;state.dirty=false;renderRooms();renderPacks();renderEditor();});nav.append(b);});const room=state.rooms.find(r=>r.roomId===state.room);$('roomSummary').textContent=`${room.name} · ${room.taskCount} questions per set, covering this room’s learning objectives.`;}
async function refresh(){state.packs=await api('/packs');renderPacks();renderJobs();}
function renderPacks(){const list=$('packList');list.replaceChildren();const packs=state.packs.filter(p=>p.roomId===state.room);if(!packs.length)list.append(element('p','No sets yet. Generate a draft or create one from a template.','hint'));packs.forEach(pack=>{const b=element('button',undefined,'pack'+(state.pack?.setId===pack.setId?' selected':''));b.append(element('strong',pack.title),element('small',statusNames[pack.status]+(pack.publishSequence?' · #'+pack.publishSequence:'')));b.onclick=()=>guard(async()=>{if(canLeave())await openPack(pack.setId);});list.append(b);});}
async function openPack(id){state.pack=await api('/packs/'+id);typeDrafts.clear();state.room=state.pack.roomId;state.dirty=false;renderRooms();renderPacks();renderEditor();}
function optionName(index){return 'Option '+String.fromCharCode(65+index);}
function questionsInTeachingOrder(pack){
 const taskIds=state.rooms.find(room=>room.roomId===pack.roomId)?.teachingTaskIds||[];
 const order=new Map(taskIds.map((id,index)=>[id,index]));
 const rank=entry=>order.get(entry.step[payloadNames[entry.step.type]]?.taskId)??(order.size+entry.index);
 return pack.steps.map((step,index)=>({step,index})).sort((a,b)=>rank(a)-rank(b));
}
function answerText(step){const p=step[payloadNames[step.type]];
 if(step.type==='multiple_choice'){const index=p.options.findIndex(o=>o.optionId===p.correctOptionId);return index<0?'Select a correct option.':'Correct answer: '+optionName(index)+' — '+p.options[index].label;}
 if(step.type==='sequence')return 'Correct order:\n'+[...p.cards].sort((a,b)=>a.correctIndex-b.correctIndex).map((c,i)=>`${i+1}. ${c.label}`).join('\n');
 if(step.type==='hotspot')return 'Correct matches:\n'+p.systemFunctions.map(f=>f.prompt+' → '+p.dataFunctions.find(d=>d.functionId===f.correctDataFunctionId)?.label).join('\n');
 return 'Required modules: '+p.modules.filter(m=>m.isRequired).map(m=>m.label).join(', ')+'\nRequired connections:\n'+p.requiredEdges.map(e=>`${e.fromModuleId}.${e.fromPortId} → ${e.toModuleId}.${e.toPortId}`).join('\n')+'\nForbidden connections:\n'+(p.forbiddenEdges||[]).map(e=>`${e.fromModuleId}.${e.fromPortId} → ${e.toModuleId}.${e.toPortId}`).join('\n');
}
function renderEditor(openIndex=0){const p=state.pack;$('emptyEditor').hidden=!!p;$('editor').hidden=!p;if(!p)return;const editable=p.status==='draft';$('status').textContent=statusNames[p.status];$('packMeta').textContent=`${p.steps.length} questions · Revision ${p.revision}`+(p.publishSequence?` · Publication #${p.publishSequence}`:'');$('editTitle').value=p.title;$('editTitle').disabled=!editable;$('export').href='/admin/api/packs/'+p.setId+'/export';$('export').download='quiz-'+p.setId+'.json';$('save').hidden=!editable;$('withdraw').hidden=p.status!=='published';$('publish').hidden=!editable;$('reviewLabel').hidden=!editable;$('reviewed').checked=false;$('dirty').textContent=state.dirty?'Unsaved changes':'';
 renderValidation();
 const questions=$('questions');questions.replaceChildren();questions.append(element('p','Questions follow the game’s teaching order.','hint'));questionsInTeachingOrder(p).forEach(({step,index},displayIndex)=>questions.append(renderQuestion(step,index,editable,index===openIndex,displayIndex)));updatePublish();}

function newId(items,key,prefix){let n=1;while(items.some(v=>v[key]===prefix+n))n++;return prefix+n;}
function newPayload(kind){
 const option=(id)=>({optionId:id,label:'',feedback:id==='A'?'correct option':''});
 if(kind==='multiple_choice')return {instruction:'Choose the best answer.',question:'',correctOptionId:'A',correctFeedback:'',wrongFeedback:'',options:['A','B','C','D'].map(option)};
 if(kind==='sequence')return {instruction:'Put the steps in the correct order.',explanation:'',cards:[0,1,2].map(i=>({cardId:'card'+(i+1),label:'',correctIndex:i,wrongPosFeedback:''}))};
 if(kind==='hotspot')return {instruction:'Match each description to the correct item.',explanation:'',dataFunctions:[1,2].map(i=>({functionId:'item'+i,label:'',description:'',spritePath:''})),systemFunctions:[1,2].map(i=>({functionId:'prompt'+i,prompt:'',correctDataFunctionId:'item'+i,correctFeedback:'',wrongFeedback:''}))};
 return {instruction:'Build the system and connect the required modules.',explanation:'',missingModuleFeedback:'',extraModuleFeedback:'',modules:[1,2].map(i=>({moduleId:'module'+i,label:'',description:'',isRequired:true,missingFeedback:'',outputPorts:i===1?[{portId:'out1',portLabel:''}]:[],inputPorts:i===2?[{portId:'in1',portLabel:''}]:[]})),requiredEdges:[{fromModuleId:'module1',fromPortId:'out1',toModuleId:'module2',toPortId:'in1',feedback:''}],forbiddenEdges:[]};
}

function renderQuestion(step,index,editable,open,displayIndex=index){
 const data=step[payloadNames[step.type]], details=element('details',undefined,'question');details.open=open;
 details.append(element('summary',`${String(displayIndex+1).padStart(2,'0')} · ${typeNames[step.type]} · ${data?.taskId||'Invalid question'}`));
 const body=element('div',undefined,'question-body');details.append(body);
 if(!data){body.append(element('p','This draft has invalid data. Create a new draft to repair it.'));return details;}
 const answer=element('div','','answer');
 const update=()=>{markDirty();try{answer.textContent=answerText(step);}catch{answer.textContent='Complete the question and answers, then save to validate.';}};
 const rebuild=()=>{markDirty();renderEditor(index);};
 const action=(parent,title,callback,disabled=false)=>{const b=element('button',title);b.type='button';b.disabled=!editable||disabled;b.onclick=()=>{callback();rebuild();};parent.append(b);return b;};
 function select(parent,title,value,options,onchange){const label=element('label',title),input=element('select');input.disabled=!editable;for(const o of options){const opt=element('option',o.label);opt.value=String(o.value);input.append(opt);}input.value=String(value);input.onchange=()=>onchange(input.value);label.append(input);parent.append(label);return input;}
 function fields(parent,owner,{names={},hints={},skip=[],readOnly=[]}={}){for(const [key,child] of Object.entries(owner)){if(!(key in textNames)||typeof child!=='string'||skip.includes(key))continue;const label=element('label',names[key]||textNames[key]),input=element('textarea');input.value=child;input.maxLength=key==='explanation'?EXPLANATION_MAX_LENGTH:1500;input.required=key==='explanation';input.rows=key==='explanation'?4:child.length>130?3:2;input.disabled=!editable||readOnly.includes(key);input.oninput=()=>{owner[key]=input.value;update();};label.append(input);const hint=hints[key]||(key==='explanation'?explanationHint:'');if(hint)label.append(element('span',hint,'hint'));parent.append(label);}}
 function group(parent,title){const box=element('section',undefined,'question-group');box.append(element('h3',title));parent.append(box);return box;}
 function rows(parent,title,list,min,max,make,draw,remove){const box=group(parent,title);list.forEach((item,i)=>{const row=group(box,`${title} ${i+1}`);draw(row,item,i);action(row,'Remove '+title.toLowerCase()+' '+(i+1),()=>{list.splice(i,1);if(remove)remove(item);},list.length<=min);});action(box,'Add '+title.toLowerCase(),()=>list.push(make()),list.length>=max);return box;}
 select(body,'Question type · '+String(displayIndex+1).padStart(2,'0'),step.type,Object.entries(typeNames).map(([value,label])=>({value,label})),kind=>{
   const cacheKey=state.pack.setId+':'+index+':';typeDrafts.set(cacheKey+step.type,structuredClone(data));
   const replacement=typeDrafts.has(cacheKey+kind)?structuredClone(typeDrafts.get(cacheKey+kind)):newPayload(kind);
   for(const key of ['taskId','pointValue','coachYarnNode'])replacement[key]=data[key]??'';
   for(const key of Object.values(payloadNames))delete step[key];step.type=kind;step[payloadNames[kind]]=replacement;
   rebuild();notice('Question type changed. Complete the content and review its answers before publishing. Switching back restores your earlier edits until you leave this draft.');
 });
 body.append(element('p','The learning objective and score stay the same. Switching type starts a new form; switching back restores your unsaved content.','hint'));
 const rules=group(body,'How feedback is used'),rulesList=element('ul',undefined,'hint');for(const rule of feedbackRules[step.type]||[])rulesList.append(element('li',rule));rules.append(rulesList);
 if(step.type==='assembly'){data.missingModuleFeedback??='';data.extraModuleFeedback??='';}
 if(step.type!=='multiple_choice')data.explanation??='';
 try{answer.textContent=answerText(step);}catch{answer.textContent='Complete the question and answers, then save to validate.';}body.append(answer);
 fields(body,data,step.type==='multiple_choice'?{
   names:{correctFeedback:'Correct-answer feedback (shown when correct)',wrongFeedback:'Default wrong-answer feedback'},
   hints:{correctFeedback:'Start with “Correct.”, then explain why the answer is right. Keep the explanation neutral so it also works when the answer is revealed after three wrong attempts.',wrongFeedback:'Fallback only: used when the selected wrong option has no feedback.'}
 }:step.type==='assembly'?{
   names:{missingModuleFeedback:'Default missing-module feedback',extraModuleFeedback:'Extra-module feedback'},
   hints:{missingModuleFeedback:'Used only when a missing required module has no individual hint.',extraModuleFeedback:'Used when the player places a module that is not required. Blank uses the game’s default message.'}
 }:{});
 if(step.type==='multiple_choice'){
   body.append(element('p','Option letters are for review only. The game shuffles options and hides letter prefixes.','hint'));
   select(body,'Correct option',data.correctOptionId,data.options.map((o,i)=>({value:o.optionId,label:optionName(i)+' · '+(o.label||'Empty option')})),v=>{
     if(v===data.correctOptionId)return;
     const previous=data.options.find(o=>o.optionId===data.correctOptionId);
     if(['correct option','Correct answer.'].includes(previous?.feedback?.trim()))previous.feedback='';
     data.correctOptionId=v;rebuild();notice('Correct option changed. Review the correct-answer explanation and every wrong-option hint before saving.');
   });
   data.options.forEach((o,i)=>{
     const correct=o.optionId===data.correctOptionId,box=group(body,optionName(i));
     if(correct)box.append(element('p','Correct answer','pill'));
     fields(box,o,correct?{
       names:{feedback:'Correct-option feedback (not displayed in the game)'},
       hints:{feedback:'Saved in the JSON but not displayed in the game. The game uses the question’s correct-answer feedback above. New AI drafts use “correct option” here; no explanation is needed.'}
     }:{names:{feedback:'Feedback when this wrong option is chosen'},hints:{feedback:'Explain why this option is wrong. Blank uses the default wrong-answer feedback. Do not refer to option letters or screen positions.'}});
   });
 }
 if(step.type==='sequence')rows(body,'Card',data.cards,2,8,()=>({cardId:newId(data.cards,'cardId','card'),label:'',correctIndex:data.cards.length,wrongPosFeedback:''}),(row,c)=>{
   fields(row,c,{hints:{wrongPosFeedback:'Shown during retries when this card is in the wrong position; all card hints appear in a scrollable feedback area.'}});select(row,'Correct position',c.correctIndex,data.cards.map((_,i)=>({value:i,label:'Position '+(i+1)})),v=>{c.correctIndex=Number(v);update();});
 },()=>{[...data.cards].sort((a,b)=>a.correctIndex-b.correctIndex).forEach((c,i)=>c.correctIndex=i);});
 if(step.type==='hotspot'){
   rows(body,'Matching item',data.dataFunctions,2,8,()=>({functionId:newId(data.dataFunctions,'functionId','item'),label:'',description:'',spritePath:''}),fields,
     removed=>{for(const f of data.systemFunctions)if(f.correctDataFunctionId===removed.functionId)f.correctDataFunctionId='';});
   rows(body,'Matching prompt',data.systemFunctions,2,8,()=>({functionId:newId(data.systemFunctions,'functionId','prompt'),prompt:'',correctDataFunctionId:'',correctFeedback:'',wrongFeedback:''}),(row,f)=>{
     fields(row,f,{names:{correctFeedback:'Correct-match feedback (not displayed)',wrongFeedback:'Wrong-match feedback'},hints:{correctFeedback:'Saved in the JSON but not displayed in the game. The mentor reads the question-level explanation after the task ends.',wrongFeedback:'Shown for an incorrect match while retries remain. Blank lets the game reveal the correct match.'}});select(row,'Correct match',f.correctDataFunctionId,[{value:'',label:'Select a matching item'},...data.dataFunctions.map(d=>({value:d.functionId,label:d.label||'Empty item ('+d.functionId+')'}))],v=>{f.correctDataFunctionId=v;update();});
   });
 }
 if(step.type==='assembly'){
   const clearEdges=(moduleId,portId,direction)=>{for(const key of ['requiredEdges','forbiddenEdges'])data[key]=data[key].filter(e=>{
     if(!portId)return e.fromModuleId!==moduleId&&e.toModuleId!==moduleId;
     return !(direction==='outputPorts'?e.fromModuleId===moduleId&&e.fromPortId===portId:e.toModuleId===moduleId&&e.toPortId===portId);
   });};
   rows(body,'Module',data.modules,2,8,()=>({moduleId:newId(data.modules,'moduleId','module'),label:'',description:'',isRequired:true,missingFeedback:'',outputPorts:[],inputPorts:[]}),(row,m)=>{
     fields(row,m,{names:{missingFeedback:'When this required module is missing'},hints:{missingFeedback:'Only used for required modules. Blank uses the default missing-module feedback.'}});const label=element('label','Required module','check'),check=element('input');check.type='checkbox';check.checked=m.isRequired;check.disabled=!editable;check.onchange=()=>{m.isRequired=check.checked;update();};label.prepend(check);row.append(label);
     for(const [key,title,prefix] of [['outputPorts','Output port','out'],['inputPorts','Input port','in']])rows(row,title,m[key],0,3,()=>({portId:newId(m[key],'portId',prefix),portLabel:''}),fields,p=>clearEdges(m.moduleId,p.portId,key));
   },m=>clearEdges(m.moduleId));
   for(const key of ['requiredEdges','forbiddenEdges']){
     const forbidden=key==='forbiddenEdges';
     rows(body,forbidden?'Forbidden connection':'Required connection',data[key],forbidden?0:1,18,()=>({fromModuleId:'',fromPortId:'',toModuleId:'',toPortId:'',feedback:''}),(row,e)=>{
       for(const [side,ports,title] of [['from','outputPorts','From output'],['to','inputPorts','To input']]){
         const moduleKey=side+'ModuleId',portKey=side+'PortId';
         select(row,title+' module',e[moduleKey],[{value:'',label:'Select a module'},...data.modules.map(m=>({value:m.moduleId,label:m.label||'Empty module ('+m.moduleId+')'}))],v=>{e[moduleKey]=v;e[portKey]='';rebuild();});
         const m=data.modules.find(m=>m.moduleId===e[moduleKey]);
         select(row,title+' port',e[portKey],[{value:'',label:forbidden?'Any port':'Select a port'},...(m?.[ports]||[]).map(p=>({value:p.portId,label:p.portLabel||'Empty port ('+p.portId+')'}))],v=>{e[portKey]=v;update();});
       }
       fields(row,e,{names:{feedback:forbidden?'When this forbidden connection is made':'When this required connection is missing'},hints:{feedback:'Write an actionable hint. The game has no fallback for a blank connection hint.'}});
     });
   }
 }
 return details;
}
function renderJobs(){
 const panel=$('jobs'),expanded=new Set([...panel.querySelectorAll('.job-diagnostics[open]')].map(details=>details.dataset.jobId));panel.replaceChildren();
 state.jobs.slice(0,3).forEach(job=>{
   const pack=state.packs.find(p=>p.setId===job.setId);
   let label=job.status==='running'?'Generating the complete set…':job.status==='failed'?(job.error||'Generation failed'):'Generation complete';
   if(job.setDeleted)label='Question set deleted';
   else if(job.status==='completed'&&pack)label=({draft:'Draft ready for review',published:'Published',withdrawn:'Withdrawn'})[pack.status]||label;
   const row=element('div',undefined,'job'+(job.status==='failed'?' failed':''));
   const content=element('div',undefined,'job-content');content.append(element('span',(pack?.title||job.title)+' · '+label));row.append(content);
   const timeout=durationText(job.timeoutSeconds);
   if(job.status==='running'&&timeout&&job.timeoutSeconds>0)content.append(element('p',`AI request timeout: ${timeout}. You can keep working while this set is generated.`,'hint'));
   const diagnostics=job.diagnostics;
   if((job.status==='completed'||job.status==='failed')&&diagnostics&&typeof diagnostics==='object'&&!Array.isArray(diagnostics)){
     const details=element('details',undefined,'job-diagnostics'),values=element('dl');details.dataset.jobId=job.jobId;details.open=expanded.has(job.jobId);details.append(element('summary','Diagnostics'),values);
     const entries=[['Elapsed time',durationText(diagnostics.elapsedSeconds)],['AI request timeout',durationText(diagnostics.timeoutSeconds)],['Error type',diagnostics.exceptionType],['HTTP status',diagnostics.httpStatus],['AI error code',diagnostics.errorCode],['OpenAI request ID',diagnostics.requestId||'Not returned by the AI service'],['Client request ID',diagnostics.clientRequestId],['Response status',diagnostics.responseStatus],['Incomplete reason',diagnostics.incompleteReason]];
     for(const [name,value] of entries)if(value!==undefined&&value!==null&&value!=='')values.append(element('dt',name),element('dd',String(value)));
     content.append(details);
   }
   if(pack&&!job.setDeleted){const b=element('button',pack.status==='draft'?'Open draft':pack.status==='published'?'View published set':'View withdrawn set');b.onclick=()=>guard(async()=>{if(canLeave())await openPack(pack.setId);});row.append(b);}
   panel.append(row);
 });
}
async function pollJobs(){clearTimeout(pollTimer);try{const jobs=await api('/jobs');const finished=jobs.some(j=>j.status==='completed'&&state.jobs.find(old=>old.jobId===j.jobId)?.status!=='completed');state.jobs=jobs;if(finished)await refresh();else renderJobs();const running=jobs.some(j=>j.status==='running');$('generate').disabled=running||!state.generationAvailable;if(running)pollTimer=setTimeout(pollJobs,3000);}catch(e){notice(e.message);}}
$('loginForm').onsubmit=e=>{e.preventDefault();guard(async()=>{const result=await api('/login','POST',{username:$('username').value,password:$('password').value});state.csrf=result.csrf;$('password').value='';await enter();});};
$('logout').onclick=()=>guard(async()=>{if(!canLeave())return;await api('/logout','POST',{});state.pack=null;state.dirty=false;showLogin();});
$('refresh').onclick=()=>guard(async()=>{if(!canLeave())return;await refresh();if(state.pack)await openPack(state.pack.setId);await pollJobs();});
$('generateForm').onsubmit=e=>{e.preventDefault();guard(async()=>{const job=await api('/generate','POST',{roomId:state.room,title:$('newTitle').value.trim(),guidance:$('guidance').value,requestId:crypto.randomUUID()});notice('Generation started. You can continue working on other drafts.');await pollJobs();});};
$('template').onclick=()=>guard(async()=>{if(!canLeave())return;const pack=await api('/packs','POST',{roomId:state.room,title:$('newTitle').value.trim()||'New question set'});await refresh();await openPack(pack.setId);});
$('editTitle').oninput=()=>{state.pack.title=$('editTitle').value;markDirty();};
$('save').onclick=()=>guard(async()=>{const p=state.pack;state.pack=await api('/packs/'+p.setId,'PUT',{revision:p.revision,title:p.title,steps:p.steps});state.dirty=false;renderEditor();await refresh();notice('Draft saved.');});
$('reviewed').onchange=updatePublish;
$('publish').onclick=()=>guard(async()=>{if($('publish').disabled)return;const p=state.pack;state.pack=await api('/packs/'+p.setId+'/publish','POST',{revision:p.revision,reviewed:true});renderEditor();await refresh();notice('The set is published and available to the game.');});
$('withdraw').onclick=()=>guard(async()=>{if(!window.confirm('Withdraw this set? New rounds will no longer download it. Rounds in progress are unaffected.'))return;const p=state.pack;state.pack=await api('/packs/'+p.setId+'/withdraw','POST',{revision:p.revision});renderEditor();await refresh();notice('Set withdrawn.');});
$('delete').onclick=()=>guard(async()=>{
 const p=state.pack;if(!p)return;
 const message='Permanently delete "'+p.title+'"?\n\nThis removes the entire question set and cannot be undone. Export JSON first if you want to keep a copy. New rounds will no longer download this set; rounds already in progress keep their saved questions.'+(state.dirty?'\n\nYour unsaved changes will also be discarded.':'');
 if(!window.confirm(message))return;
 await api('/packs/'+p.setId,'DELETE',{revision:p.revision});
 state.pack=null;state.dirty=false;renderEditor();await refresh();await pollJobs();notice('Question set deleted.');
});
$('clone').onclick=()=>guard(async()=>{if(!canLeave())return;const p=await api('/packs/'+state.pack.setId+'/clone','POST',{});await refresh();await openPack(p.setId);});
window.addEventListener('beforeunload',e=>{if(state.dirty){e.preventDefault();e.returnValue='';}});
guard(async()=>{try{const session=await api('/session');state.csrf=session.csrf;await enter();}catch(e){showLogin();}});
