// Coordinates are metres, north is negative Z. Geometry and map use the same curves.
const riverX=z=>545+68*sin((z-1060)/119+area*.71)+29*sin((z-1060)/47+area)
const waterY=z=>3.2-z*.006
const trailX=(t,z)=>t+29*sin(z/97+t*.09+area)+14*sin(z/53+area*.7)
const streamDistance=(x,z)=>abs(x-riverX(z))
const bridgeAt=(x,z)=>paths.some(t=>abs(t-z)<1.9&&abs(x-riverX(t))<6)
function trailDistance(x,z){
  let nearest=Infinity
  for(const t of paths)nearest=Math.min(nearest,abs(t-z),abs((forest?trailX(t,z):t)-x))
  return nearest
}
function height(x,z){
  if(custom||!forest)return 0
  const a=x+offset,b=z-offset*.45
  const relief=9*sin(a/78)*cos(b/92)+4*sin((a+b)/44)+1.4*cos(b/21)+1.4*sin(a/24)*cos(b/17)+.45*sin(a/11+b/8)
  const d=streamDistance(x,z),f=clamp((d-7)/82,0,1)
  const valley=waterY(z)+Math.min(.55,(d-2.3)*.21)+Math.max(0,d-7)*.055
  return valley+(relief-valley)*f*f*(3-2*f)
}
function footY(x,z){return forest&&!custom&&bridgeAt(x,z)?waterY(z)+.69:height(x,z)}
function thick(x,z){
  return [[288,354],[706,730],[920,460],[470,1000]].some(([u,v])=>{
    const a=x-u,b=z-v
    return ((a*.878+b*.479)/72)**2+((a*.479-b*.878)/48)**2<1
  })
}
function surfaceFactor(x,z){
  if(custom)return mask[Math.floor(z/N*256)*256+Math.floor(x/N*256)]===0?1:forest?.71:.88
  if(!forest)return trailDistance(x,z)<6?1:.88
  if(bridgeAt(x,z))return 1
  if(streamDistance(x,z)<2.5)return .39
  return trailDistance(x,z)<2?1:thick(x,z)?.49:.73
}
function river(g,m){
  const vertices=[],faces=[]
  for(let z=0;z<=N;z++){
    const x=riverX(z),y=waterY(z)
    vertices.push(x-3.1,y,z,x+3.1,y,z)
    const i=z*2
    if(z)faces.push(i-2,i,i-1,i-1,i,i+1)
  }
  const geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(vertices,3))
  geo.setIndex(faces);geo.computeVertexNormals()
  const water=new T.MeshPhongMaterial({color:0x398e95,specular:0x9be2fc,shininess:35,transparent:true,opacity:.88,side:T.DoubleSide})
  water.onBeforeCompile=s=>{
    s.uniforms.clock=flow
    s.vertexShader='varying vec3 streamPoint;\n'+s.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nstreamPoint=position;')
    s.fragmentShader='varying vec3 streamPoint; uniform float clock;\n'+s.fragmentShader.replace('#include <color_fragment>',`#include <color_fragment>
      vec2 p=streamPoint.xz;
      float wave=sin(p.y*18.-clock*4.+sin(p.x*3.+clock))*sin(p.x*6.+p.y*5.-clock);
      diffuseColor.rgb+=vec3(.32,.44,.47)*smoothstep(.72,.99,wave);`)
  }
  mesh(geo,water,0,0,0,world)
  for(const [ctx,width,color] of [[g,9,'#817855'],[g,5,'#52695e'],[m,4,'#068bcc']]){
    ctx.save();ctx.strokeStyle=color;ctx.lineWidth=width;ctx.beginPath()
    for(let z=0;z<=N;z+=2)ctx.lineTo(riverX(z),z)
    ctx.stroke();ctx.restore()
  }
  for(const z of paths){
    const x=riverX(z),y=waterY(z)
    box(x,y+.54,z,12,.3,3.8,0x775038,world)
    for(let i=0;i<24;i++)box(x-5.75+i*.5,y+.699,z,.47,.03,3.8,i%2?0xa57e55:0xb18a61,world)
    for(const s of [-1,1]){
      box(x,y+1.48,z+s*1.86,11,.095,.105,0x71412c,world)
      for(let j=-5;j<=5;j+=2.5)box(x+j,y+1.03,z+s*1.86,.13,.98,.13,0x573b29,world)
      m.fillStyle='#252525';m.fillRect(x-7,z+s*3,14,1.7)
    }
  }
}
const flow={value:0}
function batch(geo,material,items){
  if(!items.length)return
  const obj=new T.InstancedMesh(geo,material,items.length),d=new T.Object3D()
  items.forEach(([x,y,z,w,h,l,angle,color],i)=>{
    d.position.set(x,y,z);d.scale.set(w,h,l);d.rotation.y=angle||0;d.updateMatrix()
    obj.setMatrixAt(i,d.matrix);if(color)obj.setColorAt(i,new T.Color(color))
  })
  world.add(obj);return obj
}
function rocks(g,m,controls,override){
  const pieces=[]
  for(let i=0;i<148;i++){
    const x=i===0?580:rand()*N,z=i===0?1038:rand()*N,r=1.5+rand()*1.7
    if(trailDistance(x,z)<r+3||streamDistance(x,z)<r+7||controls.some(([u,v])=>hypot(x-u,z-v)<10)||blocked(x,z,7))continue
    if(override?.some(([u,v])=>hypot(x-u,z-v)<6)){for(let t=0;t<14;t++)rand();continue}
    blocks.push([x-r*.82,z-r*.82,r*1.64,r*1.64])
    const y=height(x,z)
    pieces.push([x,y+.32,z,r,r*(.58+rand()*.63),r*.9,rand()*PI,0x878580])
    for(let j=0;j<4;j++)pieces.push([x+(rand()-.5)*r*1.6,y+.13,z+(rand()-.5)*r*1.6,r*.57,r*.62,r*.51,rand()*PI,0x777772])
    g.fillStyle='#30372c88';g.beginPath();g.ellipse(x+1.5,z-1,r*1.6,r,-.5,0,PI*2);g.fill()
    m.fillStyle='#171916';m.beginPath();m.arc(x,z,3.7,0,PI*2);m.fill()
  }
  const stone=new T.IcosahedronGeometry(1,1),p=stone.attributes.position
  for(let i=0;i<p.count;i++){
    let a=p.getX(i),b=p.getY(i),c=p.getZ(i),k=1+.14*sin(7*a+4*b-9*c)
    p.setXYZ(i,a*k,b*k,c*k)
  }
  stone.computeVertexNormals()
  batch(stone,new T.MeshStandardMaterial({flatShading:true,roughness:1}),pieces)
}
function streets(g){
  let posts=[],heads=[],windows=[],doors=[],awnings=[],stripes=[]
  for(const [x,z,w,d] of blocks){
    const color=[0xb54231,0x335962,0x36554a,0x885438,0xcf9232][Math.floor(rand()*5)]
    for(let side of [-1,1]){
      let front=z+d/2+side*(d/2+.1)
      doors.push([x+w*.48,1.5,front,2.4,3,.18])
      awnings.push([x+w*.48,3.18,front+side*.65,4.7,.26,1.8,0,color])
      for(let j=0;j<4;j++)windows.push([x+w*[.11,.26,.7,.87][j],1.7,front,w*.125,2.4,.15])
      stripes.push([x+w/2,3.95,front,w,.24,.31])
    }
    g.fillStyle='#b9b3a5';g.fillRect(x-1.6,z-1.6,w+3.2,d+3.2)
  }
  for(let x of paths)for(let z of paths){
    g.fillStyle='#dfddcb'
    for(let k=-5;k<=5;k+=1.5){g.fillRect(x+k,z-10,.76,3);g.fillRect(x+7,z+k,3,.76)}
    for(let i of [-1,1]){
      posts.push([x+6.6*i,2.3,z+6.6*i,.085,4.6,.085])
      heads.push([x+6.6*i,4.65,z+6.6*i,.53,.26,.53])
    }
  }
  for(const [items,color] of [[posts,0x384546],[doors,0x344144],[windows,0x476675],[stripes,0xe5d6bd],[awnings,0xffffff],[heads,0xffe6be]]){
    const mat=new T.MeshStandardMaterial({color})
    if(items===heads)mat.emissive.setHex(0xf1ba6d)
    batch(new T.BoxGeometry(),mat,items)
  }
}
function treeTexture(kind){
  const c=canvas(768)
  function branch(x,y,u,v,size,color){
    c.strokeStyle=color;c.lineWidth=size;c.beginPath();c.moveTo(x,y);c.lineTo(u,v);c.stroke()
  }
  branch(384,768,384,100,kind?16:19,kind?'#ded6c2':'#4d3726')
  for(let i=0;i<180;i++){
    const y=rand()*768
    branch(375,y,375+rand()*18,y+rand()*4,rand()*3,kind?'#605545':'#946e50')
  }
  if(!kind){
    for(let i=0;i<115;i++){
      const y=604-i*5,x=384,s=i%2?1:-1,length=(.48+rand()*.52)*(y*.52+20)
      branch(x,y,x+s*length,y+12,3,'#493522')
      for(let j=0;j<30;j++){
        const f=rand(),u=x+s*f*length,v=y+f*35-18*f*f
        const hue=97+rand()*29,light=12+rand()*13+(s<0?5:0)
        for(let k=0;k<12;k++){
          let h=rand()*42+6
          branch(u,v,u+s*(rand()*27+5),v+h-18,2+rand()*5,'hsl('+hue+',30%,'+(light+rand()*7)+'%)')
        }
      }
    }
  }else{
    for(let j=0;j<65;j++){
      const angle=rand()*PI*2,r=rand()**.5,x=384+cos(angle)*r*291,y=305+sin(angle)*r*239
      branch(384,540-rand()*270,x,y,3+rand()*5,'#65563f')
      const a=20+rand()*10+(384-x)/29
      for(let i=0;i<650;i++){
        const t=rand()*PI*2,d=rand()**.62*75
        c.fillStyle='hsl('+(74+rand()*25)+',39%,'+(a+rand()*17-sin(t)*8)+'%)'
        c.fillRect(x+cos(t)*d,y+sin(t)*d,3+rand()*7,4+rand()*6)
      }
    }
  }
  return texture(c)
}
function understory(){
  const c=canvas(128),tufts=[]
  for(let j=0;j<95;j++){
    const x=rand()*128
    c.fillStyle=['#68733a','#96a056','#455528','#a2a568'][j%4]
    c.beginPath();c.moveTo(x,128);c.lineTo(x+rand()*46-23,rand()*90);c.lineTo(x+4,128);c.fill()
  }
  for(let j=0;j<21500;j++){
    const x=rand()*N,z=rand()*N
    if(trailDistance(x,z)<2.2||streamDistance(x,z)<3.5)continue
    let h=(thick(x,z)?1.05:.33)+rand()*.46
    tufts.push([x,height(x,z)+h*.4,z,h*1.6,h,1,rand()*PI])
  }
  batch(new T.PlaneGeometry(),new T.MeshLambertMaterial({map:texture(c),alphaTest:.47,side:T.DoubleSide,name:'grass'}),tufts)
}
function pose(model,phase,effort){
  for(const {a,s,arm} of limbs){
    const joint=model===runner?a:model.children[runner.children.indexOf(a)]
    const cycle=phase+(s<0?PI:0),swing=sin(cycle),recovery=Math.max(0,cos(cycle))
    joint.rotation.x=arm?-.36-effort*.63*swing:.04+effort*(.25+.71*swing)
    joint.rotation.z=arm?s*(.09+.035*cos(cycle)):0
    joint.children[0].rotation.x=arm?.45+.86*effort:-.09-effort*(.16+1.24*recovery**1.6)
  }
}

// Keep the bed and both banks on continuous vertex columns, including at bends.
function terrainGeometry(){
  const n=forest&&!custom?360:1
  const geo=new T.PlaneGeometry(N,N,n,n)
  geo.rotateX(-PI/2);geo.translate(N/2,0,N/2)
  if(n===1)return geo
  const p=geo.attributes.position,uv=geo.attributes.uv
  for(let row=0;row<=n;row++){
    const z=N*row/n,mid=riverX(z)
    for(let col=0;col<=n;col++){
      const i=row*(n+1)+col,k=col-164
      let x=mid+Math.sign(k)*[0,1.3,2.3,3.8,5.3,7][Math.abs(k)]
      if(k< -5)x=(mid-7)*col/159
      if(k>5)x=mid+7+(N-mid-7)*(k-5)/(n-169)
      p.setXYZ(i,x,height(x,z),z);uv.setXY(i,x/N,1-z/N)
    }
  }
  geo.computeVertexNormals()
  return geo
}
function contours(m){
  const step=2,n=N/step+1,rows=new Int8Array(n*n)
  m.fillStyle='#bd854e'
  for(let j=0;j<n;j++)for(let i=0;i<n;i++){
    const k=j*n+i,h=Math.floor(height(i*step,j*step)/3)
    rows[k]=h
    if((i&&rows[k-1]!==h)||(j&&rows[k-n]!==h))m.fillRect(i*step,j*step,1.55,1.55)
  }
}
