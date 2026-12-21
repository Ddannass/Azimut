const {chromium}=require('playwright')
const assert=require('node:assert/strict')
;(async()=>{
 const b=await chromium.launch({channel:process.argv[2]||'chrome',args:['--enable-unsafe-swiftshader']})
 try{
 const p=await b.newPage({viewport:{width:1200,height:840}})
 p.setDefaultTimeout(15000)
 p.on('pageerror',e=>{console.error(e);process.exitCode=1})
 await p.goto(require('url').pathToFileURL(process.cwd()+'/Azimut.html').href)
 await p.click('#generator summary');await p.selectOption('#controlCount','12');await p.click('#randomRoute')
 const first=await p.evaluate(()=>getCourse())
 assert.equal(first.points.length,14)
 await p.click('#normalRoute')
 await p.fill('#routeCode',first.code);await p.click('#loadRoute')
 assert.deepEqual(await p.evaluate(()=>points),first.points)
 await p.fill('#routeCode','F03-12-0456');await p.click('#loadRoute')
 const forestCourse=await p.evaluate(()=>getCourse())
 await p.click('#openLibrary');await p.click('#storeCourse button');await p.waitForSelector('.record')
 await p.reload();await p.click('#openLibrary');await p.click('.record button')
 assert.deepEqual(await p.evaluate(()=>points),forestCourse.points)
 assert.equal(await p.evaluate(()=>variant.code),'F03-12-0456')
 console.log('Replay and restore PASS')
 if(process.argv[3]==='all'){
 for(let f=0;f<2;f++)for(let a=0;a<12;a++){
 const n=await p.evaluate(([f,a])=>{
  area=a;build(f)
  for(const count of [6,8,12]){
   for(const number of [0,1,1234,9999]){
    const v=parseCode(makeCode(f,a,count,number))
    points=planVariant(v)
    if(points.length!==count+2||points.some(([x,z])=>blocked(x,z,3)))throw Error(v.code)
   }
  }
  if(routes().some(leg=>!leg))throw Error('No path '+a)
  return [f,a]
 },[f,a])
 console.log('PASS',n)
 }}
 }finally{await b.close()}
})()
