const http=require('node:http'),fs=require('node:fs'),os=require('node:os'),crypto=require('node:crypto')
const token='?'+crypto.randomBytes(12).toString('hex'),players=new Map(),file=fs.readFileSync(__dirname+'/Azimut.html')
const local=process.argv.includes('--local')
const heats=new Map()
let server=http.createServer((req,res)=>{
res.setHeader('Cache-Control','no-store')
res.setHeader('Referrer-Policy','no-referrer')
function fail(){res.writeHead(400);res.end()}
if(req.method==='GET'&&req.url==='/'+token){res.setHeader('Content-Type','text/html; charset=utf-8');return res.end(file)}
if(req.method!=='POST'||(req.url!=='/race'+token&&req.url!=='/start'+token)||req.headers.origin!=='http://'+req.headers.host)return fail()
let s=''
req.on('data',d=>{s+=d;if(s.length>1024)req.destroy()})
req.on('end',()=>{try{
if(req.url==='/start'+token){
if(!/^\d(-\d{1,2}){6}-(0|6|8|12)-\d{1,4}-0$/.test(s))return fail()
let heat=heats.get(s),now=Date.now()
if(!heat||heat<=now){heat=now+15000;heats.set(s,heat)}
return res.end(JSON.stringify({heat,wait:heat-now}))}
let {id,room,x,z,yaw,person,next,time,done}=JSON.parse(s),now=Date.now()
if(typeof id!=='string'||!/^[a-z0-9]{1,20}$/.test(id)||typeof room!=='string'||!/^\d(-\d{1,2}){6}-(0|6|8|12)-\d{1,4}-\d{1,14}$/.test(room)||![x,z,yaw,time].every(Number.isFinite)||!Number.isInteger(person)||person<0||person>3||typeof done!=='boolean')return fail()
for(let [k,p] of players)if(now-p.now>(p.done?1800000:5000))players.delete(k)
if(players.size>=32&&!players.has(id))return fail()
players.set(id,{id,room,x,z,yaw,person,time,done,now})
res.setHeader('Content-Type','application/json')
res.end(JSON.stringify([...players.values()].filter(p=>p.room===room&&p.id!==id)))
}catch{fail()}})
})
server.listen(8765,local?'127.0.0.1':'0.0.0.0',()=>{
for(let a of Object.values(os.networkInterfaces()).flat())if(a.family==='IPv4'&&(!local||a.internal))console.log('http://'+a.address+':8765/'+token)
})
