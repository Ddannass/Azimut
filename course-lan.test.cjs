const {spawn}=require('node:child_process')
const assert=require('node:assert/strict')
const server=spawn(process.execPath,['server.cjs','--local'])
server.stdout.once('data',async data=>{
 try{
  const address=new URL(data.toString().trim().split(/\s/)[0])
  async function send(path,body){
   const response=await fetch(address.origin+'/'+path+address.search,{method:'POST',headers:{Origin:address.origin},body})
   assert.equal(response.status,200)
   return response.json()
  }
  const route='1-2-0-0-0-0-1-12-456-'
  const first=await send('start',route+'0')
  const second=await send('start',route+'0')
  assert.equal(first.heat,second.heat)
  const room=route+first.heat
  const runner=(id,room)=>send('race',JSON.stringify({id,room,x:400,z:800,yaw:0,person:0,time:0,done:false}))
  assert.equal((await runner('alice',room)).length,0)
  assert.equal((await runner('bob',room))[0].id,'alice')
  assert.equal((await runner('carl',room.replace('-456-','-457-'))).length,0)
  assert.equal((await runner('dana',room.replace('-12-','-6-'))).length,0)
  console.log('LAN PASS')
 }finally{server.kill()}
})
