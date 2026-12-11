import assert from 'node:assert/strict';
import {readFile,writeFile} from 'node:fs/promises';
import {authenticateLocalAdmin} from './local-admin-fixture.mjs';
const {chromium}=await import(process.env.PLAYWRIGHT_MODULE||'playwright');
const axeSource=process.env.AXE_SOURCE||'/tmp/carribrary-a11y-tools/node_modules/axe-core/axe.min.js';
const browser=await chromium.launch({executablePath:'/usr/bin/google-chrome',headless:true,args:['--no-sandbox']});
const reports=[];const admin=process.env.LIBRARY_TEST_URL,pub=process.env.PUBLIC_TEST_URL;
try{
 const context=await browser.newContext({ignoreHTTPSErrors:true}),page=await context.newPage();
 for(const base of [admin,pub])for(const path of ['/local-auth/status','/api/state','/account/','/kiosk/']){
  const res=await context.request.get(base+path);const h=res.headers();assert.equal(h['x-frame-options'],'DENY');assert(h['content-security-policy'].includes("frame-ancestors 'none'"));assert.equal(h['x-content-type-options'],'nosniff');
 }
 assert.equal((await context.request.get(admin+'/api/state')).status(),401);
 assert.equal((await context.request.get(pub+'/api/state')).status(),404);
 assert.equal((await context.request.post(admin+'/local-auth/login',{headers:{Origin:'https://attacker.example'},data:{username:'x',password:'x'}})).status(),403);
 async function scan(name,url){await page.goto(url);await page.waitForLoadState('networkidle');await page.evaluate(await readFile(axeSource,'utf8'));const result=await page.evaluate(async()=>axe.run(document,{runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21a','wcag21aa','wcag22aa']}}));reports.push({name,url,violations:result.violations.map(v=>({id:v.id,impact:v.impact,help:v.help,nodes:v.nodes.map(n=>({html:n.html,summary:n.failureSummary}))})),incomplete:result.incomplete.map(v=>v.id)});console.log(name,reports.at(-1).violations.map(v=>v.id));}
 await scan('Local sign-in',admin+'/login');await scan('Welcome',pub+'/');await scan('Borrower account sign-in',pub+'/account/');await scan('Companion pairing',pub+'/companion/');await scan('Kiosk sign-in',pub+'/kiosk/');
 await authenticateLocalAdmin(page);await scan('Administrator dashboard',admin+'/');
 await page.getByRole('button',{name:'Settings & Tools',exact:true}).click();await scan('Settings home',admin+'/#settings');
 const share=await page.evaluate(async()=> (await(await fetch('/api/sharing',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({action:'enable'})})).json()).url);
 await scan('Shared catalog',share);
 const login=await context.request.post(pub+'/account/login',{headers:{Origin:pub},data:{username:'live.reader.one',password:'A long testing passphrase!'}});assert.equal(login.status(),200);
 await scan('Signed-in borrower catalog',pub+'/account/');
 for(const tab of ['reading','loans','account']){await page.locator('[data-tab='+tab+']:visible').first().click();await page.evaluate(await readFile(axeSource,'utf8'));const r=await page.evaluate(async()=>axe.run(document,{runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21aa','wcag22aa']}}));reports.push({name:'Borrower '+tab,violations:r.violations.map(v=>({id:v.id,nodes:v.nodes.map(n=>({html:n.html,summary:n.failureSummary}))}))});console.log('Borrower '+tab,reports.at(-1).violations.map(v=>v.id));if(await page.locator('dialog:modal').count())await page.keyboard.press('Escape');}
 await page.goto(admin+'/');

 for(const width of [320,390,768,844,1440]){await page.setViewportSize({width,height:844});await scan('Dashboard width '+width,admin+'/');assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'Dashboard must reflow at '+width);}
 for(const theme of ['classic','purple-blue','forest','rose','ocean']){
 await page.evaluate(theme=>document.documentElement.dataset.theme=theme,theme);
 await page.evaluate(await readFile(axeSource,'utf8'));
 const r=await page.evaluate(async()=>axe.run(document,{runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21aa','wcag22aa']}}));
 reports.push({name:'Dashboard theme '+theme,violations:r.violations.map(v=>({id:v.id,nodes:v.nodes.map(n=>({html:n.html,summary:n.failureSummary}))}))});console.log('Dashboard theme '+theme,reports.at(-1).violations.map(v=>v.id));
 }
 await page.evaluate(()=>document.documentElement.style.fontSize='200%');assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'Dashboard must reflow with doubled text');assert.equal(await page.locator('.dashboard-upper').evaluate(x=>getComputedStyle(x).gridTemplateColumns.trim().split(/\s+/).length),1,'Doubled text must switch dashboard cards to one column');
 if(process.env.A11Y_SCREENSHOT_DIR)await page.screenshot({path:process.env.A11Y_SCREENSHOT_DIR+'/dashboard-desktop.png',fullPage:true});
 await page.setViewportSize({width:390,height:844});await page.goto(admin+'/');await page.locator('[data-shell-toggle]').click();assert.equal(await page.locator('.admin-sidebar').getAttribute('aria-modal'),'true');if(process.env.A11Y_SCREENSHOT_DIR)await page.screenshot({path:process.env.A11Y_SCREENSHOT_DIR+'/drawer-mobile.png',fullPage:true});assert(await page.locator('main').evaluate(x=>x.inert));assert(await page.locator('body > nav').evaluateAll(xs=>xs.every(x=>x.inert)),'Mobile navigation behind the drawer must be inert');await page.keyboard.press('Escape');assert.equal(await page.locator('main').evaluate(x=>x.inert),false);assert(await page.locator('[data-shell-toggle]').evaluate(x=>x===document.activeElement));
 console.log('PASS security headers, private API boundaries, cross-site login rejection and mobile drawer focus');
}finally{await writeFile('/tmp/carribrary-axe-report.json',JSON.stringify(reports,null,2));await browser.close();}
assert.equal(reports.reduce((n,r)=>n+r.violations.length,0),0,'WCAG A/AA violations remain; inspect the report');

