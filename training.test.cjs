const pw=require('playwright')
const assert=require('node:assert')
;(async()=>{let b=await pw.chromium.launch({channel:'chrome',args:['--enable-unsafe-swiftshader']});try{
let p=await b.newPage({viewport:{width:1200,height:840}});p.on('pageerror',e=>{console.error(e);process.exitCode=1});p.on('console',m=>{if(m.type()==='error')console.log(m.text().slice(0,200))})
await p.goto(require('url').pathToFileURL(process.cwd()+'/Azimut.html').href)
await p.evaluate(async()=>{
$('edit').click();draft=[[250,450],[250,350]];$('save').click();$('bots').value='0'
$('openLibrary').click();$('titleInput').value='Контрольный спринт';$('storeCourse').requestSubmit()
})
await p.waitForFunction(()=>document.querySelector('.record'),null,{timeout:5000})
await p.reload()
await p.click('#openLibrary');await p.click('.record button')
for(let k=0;k<2;k++){
const result=await p.evaluate(async k=>{
$('bots').value='0';start();yaw=0;keys.KeyW=1
for(let n=0;n<1000&&state==='run';n++){if(next===2)yaw=Math.PI;run(.1);if(readyToPunch())punch()}
return [state,time,meters,boundaries.length,courseName]},k);assert.equal(result[0],'menu');assert.equal(result[3],3);assert.equal(result[4],'Контрольный спринт')
await p.waitForFunction(()=>document.querySelector('#archiveStatus').textContent.includes('сохранён'),null,{timeout:5000})
if(k)await p.waitForFunction(()=>document.querySelector('#comparison').textContent.includes('Оранжевый'),null,{timeout:5000})
await p.click('.leg:nth-child(2)');await p.click('#playback');await p.waitForTimeout(550);await p.click('#closeReport')
}
const saved=await p.evaluate(async()=>{
let ctx=canvas(256);ctx.fillStyle='yellow';ctx.fillRect(0,0,256,256);source=await createImageBitmap(ctx.canvas);marks=[[450,450],[450,350]];$('apply').click()
let c=getCourse();await archive('put',{id:Date.now(),course:c});let all=await archive('getAll');restore(all.at(-1).course);return [all.length,custom.img.width,N]});assert.deepEqual(saved,[4,256,800])
}finally{await b.close()}})()
