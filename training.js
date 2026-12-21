const libraryHTML=`
<dialog id="library">
<div class="bar"><h2>Мои дистанции</h2><button id="leave">Закрыть</button></div>
<p id="selection"></p>
<form id="storeCourse" class="row"><input id="titleInput" maxlength="60" required placeholder="Название дистанции"><button class="active">Сохранить текущую</button></form>
<p id="savedInfo">Дистанции и результаты хранятся в этом браузере.</p>
<div id="items"></div>
</dialog>
<dialog id="report">
<div class="bar"><h2 id="reportTitle"></h2><button id="closeReport">Закрыть</button></div>
<div class="reportGrid"><section><canvas id="trail" width="1200" height="1200"></canvas>
<div class="bar"><button id="playback">▶ Повтор</button><input id="progressTime" type="range" min="0" step=".1" aria-label="Время забега"><b id="timer"></b></div></section>
<section><div id="summary"></div><p id="conditions"></p><div id="comparison"></div><p id="metric"></p>
<div id="legs"></div><p id="archiveStatus"></p></section></div></dialog>`
document.body.insertAdjacentHTML('beforeend',libraryHTML)
const raceTime=t=>{const n=Math.round(t*10);return fmt(Math.floor(n/10))+','+n%10}
let boundaries=[],previous=null,current=null,legIndex=-1,playing=false,stamp=0,courseName='',customKey=''
const archive=(()=>{
  let connection
  function open(){
    if(!connection)connection=new Promise((resolve,reject)=>{
      const req=indexedDB.open('azimut-training',1)
      req.onupgradeneeded=()=>req.result.createObjectStore('records',{keyPath:'id'})
      req.onsuccess=()=>resolve(req.result)
      req.onerror=()=>reject(req.error)
    })
    return connection
  }
  return async(method,arg)=>{
    const db=await open()
    return new Promise((resolve,reject)=>{
      const tx=db.transaction('records',method==='getAll'?'readonly':'readwrite')
      const req=tx.objectStore('records')[method](arg)
      tx.oncomplete=()=>resolve(req.result)
      tx.onabort=()=>reject(tx.error)
    })
  }
})()
function getCourse(){
  return {forest,area,N,points,edited,code:variant?.code,terrain:forest&&!custom?5:4,name:courseName||(custom?'Своя карта':titles[forest][area])+(edited&&!courseName?' · тренировка':''),
    customKey,original:custom?.points,img:custom?.img}
}
function key(c){return JSON.stringify([c.terrain||4,c.forest,c.customKey||c.area,c.N,c.points])}
function button(label,fn){
  const b=document.createElement('button');b.textContent=label;b.onclick=fn;return b
}
async function refresh(){
  $('items').replaceChildren()
  try{
    const rows=await archive('getAll')
    rows.sort((a,b)=>b.id-a.id)
    if(!rows.length)$('items').textContent='Здесь появятся сохранённые дистанции и финиши.'
    for(const entry of rows){
      const row=document.createElement('div'),c=entry.course,title=document.createElement('div')
      row.className='record'
      title.textContent=c.name+' · '+(c.points.length-2)+' КП'
      const sub=document.createElement('p')
      sub.textContent=(entry.run?raceTime(entry.run.time)+' · '+Math.round(entry.run.meters)+' м':'Дистанция')+' · '+new Date(entry.id).toLocaleString('ru-RU')
      title.append(sub)
      row.append(title,button('Выбрать',()=>{$('library').close();restore(c)}))
      if(entry.run)row.append(button('Разбор',()=>{restore(c);showReport(entry)}))
      row.append(button('Удалить',async()=>{
        if(confirm('Удалить эту запись из браузера?')){await archive('delete',entry.id);refresh()}
      }))
      $('items').append(row)
    }
  }catch{$('savedInfo').textContent='Браузер не разрешил доступ к локальному хранилищу.'}
}
function restore(c){
  custom=c.img?{img:c.img,n:c.N,points:c.original}:null
  area=c.area
  choices('courses',choose,c.forest)
  $('area').replaceChildren(...titles[c.forest].map(name=>new Option(name)))
  $('area').selectedIndex=custom?-1:area
  online=false;$('join').textContent='Участвовать'
  build(c.forest,c.edited?c.points:undefined,c.code?parseCode(c.code):null)
  customKey=c.customKey;courseName=c.name
  $('info').prepend(c.name+' · ')
  $('results').replaceChildren()
  $('selection').textContent=c.name
  $('titleInput').value=c.name
}
$('openLibrary').onclick=()=>{
  $('selection').textContent=$('info').textContent
  $('titleInput').value=getCourse().name
  $('library').showModal();refresh()
}
$('leave').onclick=()=>$('library').close()
$('storeCourse').onsubmit=async e=>{
  e.preventDefault()
  const course=getCourse()
  course.name=$('titleInput').value.trim()||course.name
  try{
    await archive('put',{id:Date.now(),course})
    courseName=course.name
    $('savedInfo').textContent='Сохранено в этом браузере.'
    refresh()
  }catch{$('savedInfo').textContent='Не удалось сохранить. Проверьте свободное место и доступ к хранилищу.'}
}
async function finishReport(){
  const entry={id:Date.now(),course:getCourse(),run:{track,boundaries,time,meters,splits,gps,
    conditions:['weather','season','light','mode'].map(k=>$(k).selectedOptions[0].text).join(' · ')}}
  const link=button('Разобрать забег',()=>{restore(entry.course);showReport(entry)})
  $('results').prepend(link)
  showReport(entry)
  try{await archive('put',entry);if(current===entry)$('archiveStatus').textContent='Забег сохранён в «Моих дистанциях».'}
  catch{if(current===entry)$('archiveStatus').textContent='Не удалось сохранить забег в браузере.'}
}
function showReport(entry){
  current=entry;previous=null;playing=false
  const r=entry.run
  $('reportTitle').textContent=entry.course.name
  $('summary').textContent=raceTime(r.time)+'  ·  '+Math.round(r.meters)+' м  ·  '+(r.meters?fmt(r.time*1000/r.meters)+' / км':'—')
  $('conditions').textContent=r.conditions+' · '+(r.gps?'GPS':'Без GPS')
  $('archiveStatus').textContent=''
  $('comparison').textContent='Бирюзовый — ваш путь'
  $('progressTime').max=r.time
  if(!$('report').open)$('report').showModal()
  selectLeg(-1)
  archive('getAll').then(rows=>{
    if(current!==entry||!$('report').open)return
    previous=rows.filter(a=>a.run&&a.id<entry.id&&key(a.course)===key(entry.course)&&a.run.gps===r.gps&&a.run.conditions===r.conditions).sort((a,b)=>a.run.time-b.run.time)[0]?.run
    if(!previous)return
    const diff=r.time-previous.time
    $('comparison').textContent='Бирюзовый — ваш путь · Оранжевый — лучший прошлый забег ('+raceTime(previous.time)+'). Разница '+(diff>0?'+':'')+diff.toFixed(1)+' с'
    const pos=$('progressTime').value;selectLeg(legIndex);$('progressTime').value=pos;renderTrack()
  }).catch(()=>{})
}
function selectLeg(i){
  legIndex=i;playing=false;$('playback').textContent='▶ Повтор'
  const r=current.run,b=r.boundaries
  const first=i<0?0:i,last=i<0?b.length-1:i+1
  const distance=b[last].meters-b[first].meters
  let direct=0
  for(let j=first;j<last;j++){
    const [x,z]=points[j],[a,d]=points[j+1]
    direct+=hypot(x-a,z-d)
  }
  $('metric').textContent=Math.round(distance)+' м по треку · '+Math.round(direct)+' м между центрами КП по прямой'
  const list=$('legs')
  const scroll=list.scrollTop
  list.replaceChildren()
  for(let j=-1;j<b.length-1;j++){
    const u=j<0?0:j,v=j<0?b.length-1:j+1
    const elapsed=b[v].t-b[u].t
    const diff=previous?elapsed-(previous.boundaries[v].t-previous.boundaries[u].t):null
    const row=button('',()=>selectLeg(j))
    row.className='leg'+(j===i?' active':'')
    const values=[j<0?'Весь путь':j===b.length-2?'Финиш':'КП '+(31+j),raceTime(elapsed),Math.round(b[v].meters-b[u].meters)+' м',diff===null?'':(diff>0?'+':'')+diff.toFixed(1)+' с']
    for(const val of values){const el=document.createElement('span');el.textContent=val;row.append(el)}
    list.append(row)
  }
  list.scrollTop=scroll
  const slider=$('progressTime')
  slider.min=b[first].t;slider.max=b[last].t;slider.step='any';slider.value=b[last].t
  renderTrack()
}
function renderTrack(){
  const r=current.run,i=legIndex,c=$('trail').getContext('2d'),t=+$('progressTime').value
  const segment=run=>i<0?run.track:run.track.slice(run.boundaries[i].index,run.boundaries[i+1].index+1)
  const data=segment(r),old=previous?segment(previous):[]
  let x0=0,z0=0,size=N
  if(i>=0){
    let l=N,h=0,u=N,d=0
    for(const [x,z] of [...data,...old,points[i],points[i+1]]){l=Math.min(l,x);h=Math.max(h,x);u=Math.min(u,z);d=Math.max(d,z)}
    size=Math.min(N,Math.max(h-l,d-u)+N*.13)
    x0=clamp((l+h-size)/2,0,N-size);z0=clamp((u+d-size)/2,0,N-size)
  }
  c.save();c.scale(1200/size,1200/size);c.translate(-x0,-z0);c.drawImage(base,0,0,N,N)
  c.lineCap=c.lineJoin='round'
  function line(path,color,limit){
    c.beginPath();c.strokeStyle=color;c.lineWidth=size*.006
    let a=path[0]
    c.moveTo(a[0],a[1])
    for(const p of path){
      if(p[2]>limit){
        const f=clamp((limit-a[2])/(p[2]-a[2]),0,1)
        a=[a[0]+(p[0]-a[0])*f,a[1]+(p[1]-a[1])*f];c.lineTo(...a);break
      }
      c.lineTo(p[0],p[1]);a=p
    }
    c.stroke();return a
  }
  if(old.length)line(old,'#ed7717',Infinity)
  const [x,z]=line(data,'#007b84',t)
  c.beginPath();c.arc(x,z,size*.011,0,Math.PI*2);c.fillStyle='#063c48';c.fill();c.strokeStyle='white';c.lineWidth=size*.003;c.stroke()
  c.restore();$('timer').textContent=raceTime(t)
}
$('progressTime').oninput=()=>{playing=false;$('playback').textContent='▶ Повтор';renderTrack()}
$('playback').onclick=()=>{
  if(playing){playing=false;$('playback').textContent='▶ Повтор';return}
  const slider=$('progressTime')
  if(+slider.value>=+slider.max)slider.value=slider.min
  playing=true;stamp=performance.now();$('playback').textContent='Ⅱ Пауза'
}
function tickReport(now){
  if(!playing)return
  const slider=$('progressTime')
  slider.value=+slider.value+Math.max(0,now-stamp)*.012;stamp=now;renderTrack()
  if(+slider.value>=+slider.max){playing=false;$('playback').textContent='▶ Повтор'}
}
$('closeReport').onclick=()=>$('report').close()
$('report').onclose=()=>playing=false

