const field=R.domElement
field.tabIndex=0
field.style.cssText='outline:none;touch-action:none'
let cruising=false,drag=null
const padKeys=new Map()
function inputCode(e){
  const k=e.key.toLowerCase()
  return ({ц:'KeyW',ф:'KeyA',ы:'KeyS',в:'KeyD',w:'KeyW',a:'KeyA',s:'KeyS',d:'KeyD'})[k]||e.code||e.key
}
function setCruise(value){
  cruising=value
  $('cruise').classList.toggle('active',value)
  $('cruise').textContent=value?'■ Стоп':'▶ Автобег'
}
function clearInput(){
  keys={};drag=null;padKeys.clear();setCruise(false)
  document.querySelectorAll('#pad [data-key]').forEach(b=>b.classList.remove('active'))
}
function focusGame(){field.focus({preventScroll:true})}
function exitLook(){if(document.pointerLockElement===field)document.exitPointerLock?.()}
function turn(dx,dy){
  yaw+=dx*.0023;pitch=clamp(pitch-dy*.002,-1,1)
}
function handleKey(e){
  if(state!=='run'||e.ctrlKey||e.altKey||e.metaKey)return
  const code=inputCode(e)
  if(['ArrowUp','ArrowDown','ArrowRight','ArrowLeft','Space','Tab','KeyW','KeyS','KeyA','KeyD'].includes(code))e.preventDefault()
  if(e.repeat&&keys[code])return
  keys[code]=1
  if(['ArrowDown','KeyS','Space'].includes(code))setCruise(false)
  if(e.repeat)return
  if(code==='KeyR')setCruise(!cruising)
  if(code==='KeyV')third=!third
  if(code==='KeyM'){$('map').classList.toggle('big');mapMode()}
  if(code==='KeyH'){$('display').selectedIndex=($('display').selectedIndex+1)%3;mapMode()}
  if(code==='Tab')exitLook()
  if(code==='KeyP'||code==='Escape')stop(false)
}
window.addEventListener('keydown',handleKey,true)
window.addEventListener('keyup',e=>{delete keys[inputCode(e)]},true)
window.addEventListener('blur',()=>{if(state==='run')stop(false)})
document.addEventListener('visibilitychange',()=>{if(document.hidden&&state==='run')stop(false)})
document.addEventListener('pointerlockchange',()=>{
  const locked=document.pointerLockElement===field
  $('pad').hidden=locked
  $('tip').textContent=locked?'W или ↑ — бег　 R — автобег　 Tab — курсор　 P — пауза':'Удерживайте W или ↑ для бега · ← → поворот · R автобег'
})
document.addEventListener('mousemove',e=>{if(state==='run'&&document.pointerLockElement===field)turn(e.movementX,e.movementY)})
field.onpointerdown=e=>{
  if(state!=='run'||document.pointerLockElement)return
  focusGame();drag={id:e.pointerId,x:e.clientX,y:e.clientY,moved:false}
  field.setPointerCapture(e.pointerId)
}
field.onpointermove=e=>{
  if(state!=='run'||drag?.id!==e.pointerId||document.pointerLockElement)return
  const dx=e.clientX-drag.x,dy=e.clientY-drag.y
  if(Math.abs(dx)+Math.abs(dy)>0){drag.moved=true;turn(dx*2,dy*2);drag.x=e.clientX;drag.y=e.clientY}
}
field.onpointerup=e=>{
  if(drag?.id!==e.pointerId)return
  if(!drag.moved&&e.pointerType==='mouse'&&state==='run'){
    try{field.requestPointerLock?.()?.catch(()=>{})}catch{}
  }
  drag=null
}
field.onpointercancel=()=>{drag=null}
$('cruise').onclick=()=>{focusGame();setCruise(!cruising)}
$('pauseBtn').onclick=()=>stop(false)
for(const button of document.querySelectorAll('#pad [data-key]')){
  button.onpointerdown=e=>{
    e.preventDefault();focusGame();button.setPointerCapture(e.pointerId)
    if(button.dataset.key==='ArrowDown')setCruise(false)
    padKeys.set(e.pointerId,button.dataset.key);button.classList.add('active')
  }
  button.onlostpointercapture=button.onpointerup=button.onpointercancel=e=>{
    padKeys.delete(e.pointerId);button.classList.remove('active')
  }
}
function down(code){return keys[code]||Array.from(padKeys.values()).includes(code)?1:0}
