// A course code identifies the discipline, terrain, number of controls and variant.
let variant=null
function makeCode(f,index,count,number){
  return (f?'F':'S')+String(index+1).padStart(2,'0')+'-'+String(count).padStart(2,'0')+'-'+String(number).padStart(4,'0')
}
function parseCode(value){
  const m=/^([SF])(0[1-9]|1[0-2])-(06|08|12)-(\d{4})$/.exec(value.trim().toUpperCase())
  if(!m)return null
  return {forest:+(m[1]==='F'),area:+m[2]-1,count:+m[3],number:+m[4],code:m[0]}
}
function planVariant(v){
  let seedValue=1+v.number*137+v.area*317+v.count*197+v.forest*777
  const dice=()=> (seedValue=seedValue*16807%2147483647)/2147483647
  const start=points[0],pool=[]
  function candidate(x,z,type){
    x=Math.round(x);z=Math.round(z)
    if(Math.min(x,z,N-x,N-z)<N*.05||blocked(x,z,3.8))return
    if(forest&&streamDistance(x,z)<5)return
    pool.push({point:[x,z],type})
  }
  for(const [x,z,w,d] of blocks){
    if(forest){
      const theta=dice()*Math.PI*2
      candidate(x+w/2+11*Math.cos(theta),z+d/2+11*Math.sin(theta),'Валун')
    }else{
      for(const i of [-1,1])for(const j of [-1,1])
        candidate(x+w/2+i*(w/2+4.5),z+d/2+j*(d/2+4.5),'Угол здания')
    }
  }
  if(forest)for(const z of paths){
    for(const t of paths)candidate(trailX(t,z),z,'Пересечение троп')
    for(const side of [-1,1])candidate(riverX(z)+side*10,z,'У моста')
  }
  const distance=([x,z],[a,b])=>Math.hypot(x-a,z-b)
  const selected=[start],features=[]
  const clockwise=dice()<.5?1:-1
  const startAngle=Math.atan2(start[1]-N/2,start[0]-N/2)
  for(let i=1;i<=v.count;i++){
    const angle=startAngle+clockwise*(i+(dice()-.5)*.48)*Math.PI*2/(v.count+1)
    const radius=N*(.18+dice()*.28)
    const target=[N/2+Math.cos(angle)*radius,N/2+Math.sin(angle)*radius]
    let best=null,score=Infinity
    for(const p of pool){
      const gap=Math.min(...selected.map(a=>distance(a,p.point)))
      if(gap<N*.075)continue
      const leg=distance(selected.at(-1),p.point)
      const value=distance(p.point,target)+Math.max(0,N*.145-leg)*2+dice()*N*.043
      if(value<score){score=value;best=p}
    }
    if(!best)throw Error('Недостаточно свободных ориентиров')
    selected.push(best.point);features.push(best.type)
  }
  v.features=features
  return [...selected,start]
}
function selectVariant(v){
  custom=null;area=v.area
  choices('courses',choose,v.forest)
  $('area').replaceChildren(...titles[v.forest].map(name=>new Option(name)))
  $('area').selectedIndex=area
  build(v.forest,undefined,v)
}
$('randomRoute').onclick=()=>{
  const number=(Math.floor(Math.random()*9999)+(variant?.number||0)+1)%10000
  selectVariant(parseCode(makeCode(forest,area,+$('controlCount').value,number)))
}
$('loadRoute').onclick=()=>{
  const v=parseCode($('routeCode').value)
  if(!v){$('routeMessage').textContent='Пример кода — S01-08-1234 или F03-12-0456.';return}
  selectVariant(v)
}
$('normalRoute').onclick=()=>chooseOriginal()
function chooseOriginal(){
  if(!custom)build(forest)
}
function describeVariant(){
  $('randomRoute').disabled=!!custom
  $('normalRoute').disabled=!!custom
  $('routeCode').value=variant?.code||''
  $('routeMessage').textContent=custom?'Для генерации выберите встроенную местность.':variant?'Передайте код другим участникам. Для сетевого забега выберите одинаковые условия.':'Код выбирает местность, число КП и расстановку. Погода и помощь настраиваются отдельно.'
  if(variant){
    $('controlCount').value=String(variant.count)
    courseName=titles[forest][area]+' · '+variant.code
    $('info').prepend(variant.code+' · ')
  }
}
