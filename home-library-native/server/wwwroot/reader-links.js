// Private reader links for Family Command Center. The one-time code is shown
// once; the linked token never reaches this page. This panel changes the
// current reading entry's page, not the reader's encrypted notes or history.
const section=document.getElementById('reader-link-settings');
const root=document.getElementById('reader-link-panel');
let focusCopy='';

function node(tag,text,className){const element=document.createElement(tag);if(text!==undefined)element.textContent=text;if(className)element.className=className;return element;}
function button(label,onClick,secondary=true){const element=node('button',label,secondary?'secondary':undefined);element.type='button';element.onclick=onClick;return element;}
function announce(text){const status=document.getElementById('reader-link-status');if(status)status.textContent=text;}
function showError(message,host=root,atEnd=false){host.querySelectorAll('[data-reader-error]').forEach(old=>old.remove());const line=node('p',message,'help');line.dataset.readerError='true';line.setAttribute('role','alert');if(atEnd)host.append(line);else host.prepend(line);return line;}
async function request(path,options={}){const response=await fetch(path,{...options,credentials:'same-origin',headers:{...(options.body?{'content-type':'application/json'}:{}),...(options.headers||{})}});let data={};try{data=await response.json();}catch{}if(!response.ok)throw new Error(data.error||`Request failed (HTTP ${response.status}).`);return data;}
function when(value){if(!value)return '';const date=new Date(value);return Number.isNaN(date.getTime())?'':date.toLocaleDateString(undefined,{month:'short',day:'numeric',year:'numeric'});}

async function load(force=false){
 if(!force && root.querySelector('input[data-dirty="true"]')){
  return true;
 }
 try{await request('/account/me');}catch{return false;}
 section.hidden=false;
 try{render(await request('/account/reader-links'));}catch(error){showError(error.message);}
 if(focusCopy){
  const target=[...root.querySelectorAll('input[data-copy]')].find(input=>input.dataset.copy===focusCopy);
  if(target)target.focus();
  focusCopy='';
 }
 return true;
}

function render(data){
 root.replaceChildren();
 const actions=node('div','','row');
 const make=button('Create a one-time code',async()=>{
  make.disabled=true;
  try{const code=await request('/account/reader-link/code',{method:'POST',body:'{}'});renderCode(code);}catch(error){showError(error.message);}finally{make.disabled=false;}
 });
 actions.append(make);
 root.append(node('p','Open Family Command Center → Settings → Connections → Carribrary reading, enter this server address and the code, then confirm the named reader and FCC profile.','help'),actions);

 if(data.links?.length){
  const list=node('div');
  const connected=node('h3','Connected apps','setting-row__title');connected.style.margin='0 0 6px';
  list.append(connected);
  for(const link of data.links.filter(item=>!item.revoked)){
   const row=node('div','','connector');
   const info=node('div');
   info.append(node('div',link.label,'setting-row__title'),node('div',`Connected ${when(link.createdAt)}${link.lastUsedAt?` · last used ${when(link.lastUsedAt)}`:''}. One reader profile only.`,'setting-row__desc'));
   const revoke=button('Revoke',async()=>{
    if(!confirm(`Revoke ${link.label}? Family Command Center will lose access to this reader. Your Carribrary reading is not deleted.`))return;
    try{await request('/account/reader-links/revoke',{method:'POST',body:JSON.stringify({linkId:link.id})});await load(true);root.querySelector('button')?.focus();announce('Connected app revoked. Your Carribrary reading is not deleted.');}catch(error){showError(error.message);}
   });
   row.append(info,revoke);list.append(row);
  }
  root.append(list);
  if(data.entries?.length){
   const pages=node('h3','Current page shared with connected apps','setting-row__title');pages.style.margin='10px 0 6px';
   const help=node('p','This updates the same current reading entry as My reading. Notes and full reading history stay in your encrypted private list.','help');
   help.id='reader-link-help';
   root.append(pages,help);
   for(const entry of data.entries)root.append(entryRow(entry));
  }else{
   root.append(node('p','No current pages are linked yet. A current loan appears here after the linked app loads. Open My reading or a current loan in Family Command Center to set the page.','help'));
  }
 }
}

function renderCode(code){
 root.querySelectorAll('[data-code-panel]').forEach(old=>old.remove());
 const panel=node('div','','banner');
 panel.dataset.codePanel='true';
 panel.tabIndex=-1;
 panel.setAttribute('role','group');
 panel.setAttribute('aria-label','One-time code');
 panel.append(node('div',`Code for ${code.serverUrl}`,'setting-row__title'));
 const value=node('div',code.code,'setting-row__title');value.style.fontSize='24px';value.style.letterSpacing='2px';
 panel.append(value,node('div',`Expires ${new Date(code.expiresAt).toLocaleTimeString()}. Single use. Only give it to the FCC profile you are linking.`,'setting-row__desc'));
 const copy=button('Copy code',async()=>{try{await navigator.clipboard.writeText(code.code);copy.textContent='Copied';announce('Code copied.');}catch{copy.textContent='Select and copy the code';announce('Select and copy the code.');}});
 panel.append(copy);
 root.prepend(panel);
 panel.focus();
 announce(`One-time code ${code.code} for ${code.serverUrl}. It expires at ${new Date(code.expiresAt).toLocaleTimeString()}.`);
}

function numberField(labelText,value,ariaLabel){
 const label=node('label');label.style.display='grid';label.style.gap='2px';label.style.minWidth='0';
 label.append(node('span',labelText,'help'));
 const input=node('input');input.type='number';input.min='0';input.max='100000';input.step='1';input.value=String(value??'');input.setAttribute('aria-label',ariaLabel);input.setAttribute('aria-describedby','reader-link-help');input.style.maxWidth='90px';input.style.borderColor='var(--ink)';
 label.append(input);
 return {label,input};
}

function entryRow(entry){
 const row=node('div','','connector');
 row.style.flexWrap='wrap';
 row.setAttribute('role','group');row.setAttribute('aria-label',`Reading entry ${entry.title||entry.copyId}`);
 const info=node('div');
 const title=node('h4',entry.title||entry.copyId,'setting-row__title');title.style.margin='0';
 info.append(title,node('div',`Page ${entry.currentPage}${entry.totalPages?` of ${entry.totalPages}`:''}${entry.dueDate?` · due ${when(entry.dueDate)}`:''}`,'setting-row__desc'));
 const currentField=numberField('Current page',entry.currentPage,`Current page for ${entry.title||entry.copyId}`);
 const totalField=numberField('Total pages',entry.totalPages?entry.totalPages:'',`Total pages for ${entry.title||entry.copyId}`);
 const current=currentField.input,total=totalField.input;
 current.required=true;current.dataset.copy=entry.copyId;
 const clearInvalid=()=>{current.removeAttribute('aria-invalid');total.removeAttribute('aria-invalid');current.dataset.dirty='true';total.dataset.dirty='true';};
 current.addEventListener('input',clearInvalid);total.addEventListener('input',clearInvalid);
 const save=button('Save page',async()=>{
  save.disabled=true;row.setAttribute('aria-busy','true');
  try{
   const nextPage=current.value.trim(),nextTotal=total.value.trim();
   if(!nextPage){current.setAttribute('aria-invalid','true');current.focus();throw new Error('Enter the current page.');}
   const pageNumber=Number(nextPage),totalNumber=nextTotal===''?0:Number(nextTotal);
   if(!Number.isInteger(pageNumber)||pageNumber<0||pageNumber>100000){current.setAttribute('aria-invalid','true');current.focus();throw new Error('Enter a whole current page from 0 to 100000.');}
   if(!Number.isInteger(totalNumber)||totalNumber<0||totalNumber>100000){total.setAttribute('aria-invalid','true');total.focus();throw new Error('Enter a whole total page count from 0 to 100000, or leave it blank.');}
   if(totalNumber>0&&pageNumber>totalNumber){current.setAttribute('aria-invalid','true');current.focus();throw new Error('The current page cannot be after the last page.');}
   await request('/account/reader-link/progress',{method:'POST',body:JSON.stringify({entryId:entry.entryId,currentPage:pageNumber,totalPages:totalNumber,expectedRevision:entry.revision})});
   focusCopy=entry.copyId;await load(true);announce(`Page saved for ${entry.title||entry.copyId}.`);
  }
  catch(error){const line=showError(error.message,row,true);line.style.flexBasis='100%';}
  finally{save.disabled=false;row.removeAttribute('aria-busy');}
 });
 row.append(info,currentField.label,totalField.label,save);
 return row;
}

load().then(signedIn=>{if(!signedIn){const timer=setInterval(()=>{load().then(ok=>{if(ok)clearInterval(timer);});},2000);setTimeout(()=>clearInterval(timer),60000);}});
document.addEventListener('visibilitychange',()=>{if(document.visibilityState==='visible')load();});
