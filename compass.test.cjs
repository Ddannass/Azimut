const {chromium}=require('playwright')
const assert=require('node:assert/strict')
;(async()=>{
 const b=await chromium.launch({channel:process.argv[2]||'chrome',args:['--enable-unsafe-swiftshader']})
 try{
 const p=await b.newPage({viewport:{width:1100,height:740}})
 p.on('pageerror',e=>{console.error(e);process.exitCode=1})
 await p.goto(require('url').pathToFileURL(process.cwd()+'/Azimut.html').href)
 await p.click('#go')
 const checks=await p.evaluate(()=>{
   let count=0
   function vector(id){
     const m=new DOMMatrix(getComputedStyle($(id)).transform),s=Math.hypot(m.c,m.d)
     return [-m.c/s,-m.d/s]
   }
   function near(a,b){if(Math.hypot(a[0]-b[0],a[1]-b[1])>.0001)throw Error([a,b].join())}
   for(third of [false,true])for(const i of [0,1,2,3,4,5,6,7]){
     yaw=i*PI/4;pitch=.25;paperAngle=0;rotateMap();run(0)
     near(vector('compassNorth'),[-Math.sin(yaw),-Math.cos(yaw)])
     near(vector('map'),[0,-1])
     turnPaper(-yaw)
     near(vector('map'),vector('compassNorth'))
     near(vector('paperNorth'),vector('map'))
     yaw+=.5;run(0)
     near(vector('map'),vector('paperNorth'))
     if(Math.abs(Math.cos(paperAngle+yaw)-1)<.01)throw Error('automatic rotation')
     count++
   }
   yaw=PI/2;pitch=0;paperAngle=-PI/2;rotateMap();run(0)
   return count
 })
 assert.equal(checks,16)
 if(process.env.PREVIEW)await p.screenshot({path:process.env.PREVIEW})
 console.log(process.argv[2],checks,'PASS')
 }finally{await b.close()}
})()
