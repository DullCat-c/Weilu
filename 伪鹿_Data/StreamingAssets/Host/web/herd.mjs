import * as T from './three.module.min.js'
import {ground,clamp,random} from './forest.mjs'
const v=(...a)=>new T.Vector3(...a),color=c=>new T.Color(c)
const TAU=Math.PI*2, mix=T.MathUtils.lerp
const cache=new Map()
// Layer fine guard hairs over a softer undercoat in bind-pose coordinates.
// A shared mipmapped swatch keeps the pattern stable as the animal moves.
let fur
function pelt(){
 if(fur)return fur
 const canvas=document.createElement('canvas'),r=random(845)
 canvas.width=canvas.height=512
 const ctx=canvas.getContext('2d')
 ctx.fillStyle='#ededed';ctx.fillRect(0,0,512,512)
 for(let i=0;i<36500;i++){
  const x=r()*512,y=r()*512,a=.65+Math.sin(y*.05)*.18+.49*(r()-.5)
  const length=3+r()*12
  ctx.lineWidth=.55+r()*.83
  ctx.strokeStyle=r()<.52?'rgba(77,48,37,.19)':'rgba(255,254,247,.58)'
  for(const dx of x>495?[0,-512]:[0])for(const dy of y>495?[0,-512]:[0]){
   ctx.beginPath();ctx.moveTo(x+dx,y+dy)
   ctx.lineTo(x+dx+length*Math.cos(a),y+dy+length*Math.sin(a));ctx.stroke()
  }
 }
 fur=new T.CanvasTexture(canvas);fur.wrapS=fur.wrapT=T.RepeatWrapping
 return fur
}
// Each section encircles a centreline. The local frame follows its tangent.
function sculpt(spirit,detail){
 const p=[],rgb=[],ids=[],weights=[],faces=[],joints=[],rng=random(30)
 const part=(name,parent,x,y,z)=>{
  const joint={name,parent,x,y,z,id:joints.length}
  joints.push(joint)
  return joint
 }
 const chest=part('body',null,0,1.14,0)
 const neck=part('neck',chest,0,1.24,-.48)
 const head=part('head',neck,0,1.91,-1.01)
 const tail=part('tail',chest,0,1.326,.717)
 function loft(j,sections,paint,count=12,blend){
  const axis=v(1,0,0),start=p.length/3
  count=detail?count:Math.max(4,Math.floor(count*.57))
  for(let i=0;i<sections.length;i++){
   const [x,y,z,w,h=w]=sections[i]
   const t=v(...sections[Math.min(i+1,sections.length-1)]).sub(v(...sections[Math.max(i-1,0)])).normalize()
   if(Math.abs(axis.dot(t))>.985)axis.set(0,0,1)
   let b=t.clone().cross(axis).normalize()
   axis.crossVectors(b,t).normalize()
   for(let k=0;k<count;k++){
    let a=k*TAU/count,u=Math.cos(a),l=Math.sin(a)
    let node=v(x,y,z).addScaledVector(axis,w*u).addScaledVector(b,h*l)
    p.push(node.x,node.y,node.z)
    let c=typeof paint==='function'?paint(i,l,u,node):color(paint)
    c.multiplyScalar(.966+.064*rng());rgb.push(c.r,c.g,c.b)
    const influence=blend?.(i)||0
    ids.push(j.id,j.parent?.id||0,0,0);weights.push(1-influence,influence,0,0)
    if(i>0){
     const s=start+(i-1)*count,q=s+k,r=s+(k+1)%count
     faces.push(q,r,r+count,q,r+count,q+count)
    }
   }
  }
 }
 function oval(j,x,y,z,w,h,d,c,num=10){
  loft(j,[-1,-.76,-.32,.32,.76,1].map(t=>{let f=Math.sqrt(1-t*t);return [x,y,z+d*t,w*f,h*f]}),c,num)
 }
 function pipe(j,points,c,sides=8){
  // Round the joints of the crown, keeping the tips slender.
  const path=new T.CatmullRomCurve3(points.map(a=>v(...a)))
  const steps=(points.length-1)*(detail?3:1)
  loft(j,Array.from({length:steps+1},(_,i)=>{
   let f=i/steps*(points.length-1),a=Math.floor(f)
   return [...path.getPoint(i/steps).toArray(),mix(points[a][3],points[Math.min(points.length-1,a+1)][3],f-a)]
  }),c,sides)
 }
 const coat=spirit?0x145169:0xa95528,back=spirit?0x08223a:0x412018
 const white=spirit?0x98fffa:0xffedcf, tan=spirit?0x338298:0xe2a35d
 const brown=spirit?0x0d2441:0x50281c,dark=spirit?0x131e36:0x2c1918
 const eye=spirit?0xdeffff:0x120e0b
 const horn=(i,l,u,node)=>color(spirit?0x48f9ff:0x54361f).lerp(color(spirit?0xeeffff:0xffe4b0),clamp((node.y-2.18)*1.31,0,1))
 const trunk=[[-.817,1.137,.01,.01],[-.78,1.135,.13,.19],[-.68,1.14,.226,.312],[-.54,1.16,.298,.416],[-.39,1.13,.312,.413],[-.23,1.118,.316,.394],[0,1.114,.303,.37],[.2,1.143,.269,.322],[.34,1.168,.283,.319],[.49,1.169,.321,.355],[.61,1.15,.284,.345],[.723,1.15,.191,.27],[.785,1.154,.109,.182],[.82,1.19,.001,.02]]
 const sections=trunk.map(([z,y,w,h])=>[0,y,z,w,h])
 loft(chest,sections,(i,l,u,node)=>{
  const c=color(coat).lerp(color(back),Math.pow(Math.max(0,l),5)*.98).lerp(color(tan),Math.max(0,-l)*.89)
  c.lerp(color(back),clamp((-node.z-.19)*1.55,0,.56))
  c.lerp(color(tan),.21*Math.exp(-((l-.19)**2)*9))
  return c.lerp(color(white),Math.max(clamp((-l-.56)*3.8,0,1),clamp((node.z-.61)*8,0,1)*clamp((1.41-node.y)*6,0,1)))
 },32)
 // Pale flank flecks follow the local flank contour.
 for(let s of [-1,1]){
  for(let row=0;row<3;row++)for(let i=0;i<11;i++){
   let z=-.41+i*.098+(rng()-.5)*.055
   if(z<-.26&&row===2||rng()<.32)continue
   let t=trunk.findIndex(a=>a[0]>z),a=trunk[t-1],b=trunk[t],q=(z-a[0])/(b[0]-a[0])
   let l=.64-row*.29+rng()*.125
   let x=mix(a[2],b[2],q)*Math.sqrt(1-l*l),y=mix(a[1],b[1],q)+mix(a[3],b[3],q)*l
   let r=.009+rng()*.016
   if(detail||row===0)oval(chest,s*(x-.005),y,z,.011,r*.73,r*1.48,0xffda9e,6)
  }
 }
 loft(tail,[[0,1.33,.703,.052,.045],[0,1.31,.807,.069,.054],[0,1.229,.865,.098,.053],[0,1.126,.89,.079,.034],[0,1.048,.922,.034,.021],[0,1.02,.929,.001]],(i,l)=>color(white).lerp(color(back),clamp((l-.24)*1.8,0,1)*clamp((4-i)*.6,0,1)))
 loft(neck,[[0,1.025,-.47,.246,.234],[0,1.205,-.512,.279,.294],[0,1.38,-.614,.254,.277],[0,1.53,-.747,.207,.235],[0,1.692,-.86,.155,.185],[0,1.854,-.975,.127,.149],[0,1.96,-1.027,.064,.081]],(i,l)=>color(brown).lerp(color(coat),clamp(.86-i*.073+l*.42,0,1)).lerp(color(i>=4?white:tan),clamp((l-.54)*2.5,0,1)*clamp((i-1)*.35,0,1)),24,i=>[.94,.62,.26][i])
 // Tapered winter ruff and pale throat, swept back along the chest.
 for(let k=-3;k<=3;k++){
  const x=k*.042,l=1-Math.abs(k)*.19
  loft(neck,[[x,1.64,-.9+.014*Math.abs(k),.047,.077],[x,1.49,-.948+.02*Math.abs(k),.054,.077],[x*1.12,1.32,-.921+.022*Math.abs(k),.038,.058],[x*1.19,1.27-l*.179,-.845+.011*Math.abs(k),.001,.001]],(i,a)=>color(Math.abs(k)>1?0x844325:0xf9d79d).lerp(color(coat),.14+i*.21),8,i=>[0,.08,.29,.65][i])
 }
 loft(head,[[0,1.945,-.875,.016,.025],[0,1.946,-.924,.116,.123],[0,1.934,-1.012,.161,.174],[0,1.917,-1.106,.161,.182],[0,1.887,-1.193,.135,.152],[0,1.839,-1.269,.108,.109],[0,1.785,-1.37,.088,.088],[0,1.768,-1.437,.072,.062],[0,1.77,-1.461,.013,.012]],(i,l)=>color(coat).lerp(color(brown),clamp(-l*.66+(i>4?.19:0),0,1)).lerp(color(white),clamp((l-.31)*2.5+(i>5?.48:0),0,1)),24)
 oval(head,0,1.793,-1.433,.077,.047,.057,0x211818,16)
 const chin=part('jaw',head,0,1.802,-1.146)
 oval(chin,0,1.755,-1.31,.077,.054,.137,white)
 for(let s of [-1,1]){
  const ear=part('ear'+s,head,s*.11,2.014,-.974)
  const shape=[[.087,2.012,-.977,.032],[.16,2.068,-.963,.056],[.247,2.119,-.927,.094],[.334,2.156,-.895,.081],[.427,2.193,-.864,.038],[.471,2.218,-.86,.001]]
  loft(ear,shape.map(([x,y,z,r])=>[s*x,y,z,r,r*.49]),(i,l,u,node)=>color(i>=4?brown:node.z<shape[i][2]-.014?0xe9ba8b:coat),16)
  // Dark almond eye, flush eyelid, warm iris and a small catchlight.
  oval(head,s*.14,1.942,-1.169,.018,.034,.057,0x4c271b,12)
  oval(head,s*.15,1.944,-1.171,.014,.025,.04,0x24140f,14)
  oval(head,s*.158,1.944,-1.179,.009,.02,.026,eye,12)
  oval(head,s*.167,1.953,-1.188,.0045,.006,.006,0xffffed,7)
  oval(head,s*.041,1.798,-1.475,.017,.01,.008,0x080709,7)
  pipe(head,[[s*.14,1.985,-1.119,.004],[s*.145,1.989,-1.156,.015],[s*.124,1.979,-1.207,.013],[s*.106,1.957,-1.233,.002]],0xe2af78,7)
  pipe(head,[[s*.145,1.927,-1.186,.012],[s*.126,1.898,-1.219,.015],[s*.091,1.819,-1.312,.002]],brown,7)
  pipe(head,[[s*.072,1.746,-1.44,.004],[s*.084,1.747,-1.383,.006],[s*.089,1.77,-1.327,.002]],brown,6)
  const crown=part('crown'+s,head,s*.088,2.032,-1.031)
  const branch=(...a)=>pipe(crown,a.map(([x,y,z,w])=>[s*x,y,z,w]),horn)
  branch([.088,2.033,-1.031,.049],[.127,2.18,-.982,.042],[.222,2.326,-.846,.036],[.388,2.428,-.723,.032],[.554,2.529,-.693,.027],[.631,2.674,-.787,.02],[.617,2.78,-.944,.012],[.541,2.833,-1.066,.001])
  branch([.125,2.176,-.982,.03],[.17,2.274,-1.12,.021],[.167,2.399,-1.24,.001])
  branch([.225,2.325,-.846,.031],[.269,2.463,-.862,.022],[.247,2.632,-.969,.001])
  branch([.395,2.43,-.717,.028],[.433,2.59,-.714,.022],[.415,2.737,-.786,.014],[.366,2.843,-.866,.001])
  branch([.548,2.525,-.697,.022],[.65,2.643,-.58,.017],[.692,2.79,-.54,.001])
  branch([.623,2.688,-.805,.017],[.676,2.82,-.767,.012],[.663,2.937,-.79,.001])
  if(spirit)branch([.236,2.392,-.882,.018],[.414,2.542,-.65,.009],[.576,2.72,-.531,.001])
 }
 // Hind hocks bend in the opposite direction to the forelegs.
 for(const fore of [true,false])for(const s of [-1,1]){
  const suffix=(fore?'F':'H')+s,x=s*(fore?.163:.176),z=fore?-.516:.5
  const upper=part('upper'+suffix,chest,x,1.12,z)
  const lower=part('lower'+suffix,upper,x,.562,z)
  const foot=part('hoof'+suffix,lower,x,.127,z)
  const a=fore?.014:.096
  loft(upper,[[x,1.411,z,.036,.064],[x,1.258,z,.091,.135],[x,1.083,z,fore?.119:.14,fore?.171:.212],[x,.894,z-a*.38,fore?.102:.128,fore?.125:.164],[x,.788,z-a*.72,fore?.078:.101,fore?.099:.134],[x,.62,z+(fore?-.012:.027),.053,.069],[x,.557,z+(fore?0:.046),.052,.056],[x,.51,z,.024,.018]],(i,l)=>color(fore?0x824226:coat).lerp(color(tan),clamp((i-1)*.104,0,1)).lerp(color(white),clamp((-l-.7)*1.5,0,1)),14,i=>[.99,.83,.41,.08][i])
  loft(lower,[[x,.613,z,.02],[x,.568,z+(fore?0:.042),.054,.061],[x,.492,z+(fore?0:.019),.041,.044],[x,.314,z,.033,.036],[x,.159,z,.035,.038],[x,.123,z,.044,.047],[x,.09,z,.015,.014]],(i,l)=>color(i>3?0x74432b:tan).lerp(color(brown),Math.max(0,l)*.72+i*.036),10)
  loft(foot,[[x,.155,z,.032],[x,.101,z-.017,.038,.044],[x,.06,z-.038,.048,.059],[x,.007,z-.051,.053,.077],[x,.001,z-.046,.003]],i=>color(i<2?brown:dark),10)
 }
 const geometry=new T.BufferGeometry()
 geometry.setAttribute('position',new T.Float32BufferAttribute(p,3))
 geometry.setAttribute('color',new T.Float32BufferAttribute(rgb,3))
 geometry.setAttribute('skinIndex',new T.Uint16BufferAttribute(ids,4))
 geometry.setAttribute('skinWeight',new T.Float32BufferAttribute(weights,4))
 if(detail){
  const uv=[]
  for(let i=0;i<p.length;i+=3)uv.push(1.35*p[i+2]+p[i]*.74,-p[i+1]*1.5+.19*p[i+2])
  geometry.setAttribute('uv',new T.Float32BufferAttribute(uv,2))
 }
 geometry.setIndex(faces);geometry.computeVertexNormals()
 geometry.boundingSphere=new T.Sphere(v(0,1.4,0),2.7)
 const material=new T.MeshStandardMaterial({map:detail?pelt():null,vertexColors:true,roughness:.87,emissive:spirit?0x043c47:0x060200})
 const coats=[material,...[0xf2e4d9,0xffecd4,0xe5ceba].map(tint=>{
  const copy=material.clone();copy.color.set(tint);return copy
 })]
 return {geometry,material,joints,coats}
}
function get(spirit,detail){
 let key=spirit*2+Number(detail)
 if(!cache.has(key))cache.set(key,sculpt(spirit,detail))
 return cache.get(key)
}
const shadowGeo=new T.PlaneGeometry(1.18,2.25).rotateX(-Math.PI/2)
let shadeMat
function shadow(){
 if(!shadeMat){
  const data=new Uint8Array(64*64*4)
  for(let i=0;i<4096;i++){
   const x=(i%64-31.5)/32,y=(Math.floor(i/64)-31.5)/32
   data.set([25,16,13,Math.round(144*Math.max(0,1-x*x-y*y)**2)],i*4)
  }
  const tex=new T.DataTexture(data,64,64)
  tex.needsUpdate=true;tex.magFilter=T.LinearFilter
  shadeMat=new T.MeshBasicMaterial({map:tex,transparent:true,depthWrite:false})
 }
 return new T.Mesh(shadowGeo,shadeMat)
}
export function makeDeer(spirit){
 const root=new T.Group(),j={},bones=[],inv=[],rig=get(spirit,true)
 const model=new T.SkinnedMesh(rig.geometry,rig.material),shade=shadow()
 root.add(model,shade)
 root.userData.skin=model
 const scale=spirit?1.22:1
 model.scale.setScalar(scale)
 for(let node of rig.joints){
  const bone=j[node.name]=new T.Bone(),par=node.parent
  bone.name=node.name
  bone.position.set(node.x-(par?.x||0),node.y-(par?.y||0),node.z-(par?.z||0))
  inv.push(new T.Matrix4().makeTranslation(-node.x,-node.y,-node.z))
  bones.push(bone);(par?bones[par.id]:model).add(bone)
 }
 model.bind(new T.Skeleton(bones,inv),new T.Matrix4())
 model.castShadow=model.receiveShadow=true
 model.boundingSphere=rig.geometry.boundingSphere
 root.userData.cleanup=()=>model.skeleton.dispose()
 let cycle=0,graze=0,pace=0,run=0,variant=-1
 root.userData.animate=(speed,eat,jump,dt,id,map,near)=>{
  const t=performance.now()*.001+id*21.5
  if(variant!==id){
   variant=id
   // Stable individual differences are tied to shuffled herd order, never to role.
   const r=random((id+5)*5591),size=.69+r()*.35,spread=.72+r()*.42
   for(const side of [-1,1]){
    const crown=j['crown'+side]
    crown.scale.set(spread,size*(.965+.07*r()),.83+r()*.27)
    crown.rotation.z=side*(r()-.5)*.11
    crown.rotation.x=-.07+r()*.12
   }
   cycle=r()*TAU
  }
  const quality=get(spirit,near)
  model.geometry=quality.geometry
  model.material=quality.coats[id%quality.coats.length]
  const blend=1-Math.exp(-dt*9),step=clamp(speed/1.5,0,1)
  pace=mix(pace,step,blend)
  run=mix(run,clamp((speed-2.7)/3.45,0,1),blend)
  graze=mix(graze,eat&&!speed&&!jump?1:0,1-Math.exp(-dt*5.1))
  const hop=clamp(jump*1.64,0,1)
  // A stride advances with distance. Preserve the contact phase as the gait changes.
  const stride=mix(1.48,3.25,run)
  cycle=(cycle+dt*TAU*Math.min(3.15,speed/stride))%TAU
  const breath=Math.sin(t*2.91),nod=Math.sin(cycle*2)*pace
  const yaw=root.rotation.y,ca=Math.cos(yaw),sa=Math.sin(yaw)
  const {x,y,z}=root.position
  const sample=(dx,dz)=>(ground(x+scale*(ca*dx+sa*dz),z+scale*(ca*dz-sa*dx),map)-y)/scale
  const slope=sample(0,-.5)-sample(0,.5)
  const flight=Math.max(0,Math.cos(cycle+.76))**2
  const bob=.007*breath-.061*pace-.014*nod+run*(.135*flight-.014)-graze*.022
  j.body.position.y=1.14+bob+jump/scale
  j.body.rotation.set(slope+run*.069*Math.sin(cycle+.18),.017*pace*Math.sin(cycle),.021*pace*Math.cos(cycle))
  shade.position.y=.062
  shade.scale.x=1-.38*hop;shade.rotation.x=slope
  const look=Math.sin(t*.83)*Math.sin(t*.53)*(1-pace*.79)
  let tilt=-.052-graze*1.838+.024*breath-.031*nod-.34*run+.11*hop-run*.075*Math.sin(cycle-.14)
  const chin=graze*1.14+.032*Math.sin(t*1.8)+run*.21-.34*j.body.rotation.x*(1-graze)
  if(graze>.75){
   const base=j.body.rotation.x
   for(let i=0;i<3;i++){
    const a=base+tilt,b=a+chin
    const z=-.48+.1*Math.sin(base)+.67*Math.sin(a)-.53*Math.cos(a)-.07*Math.sin(b)-.44*Math.cos(b)
    const nose=1.24+bob+.48*Math.sin(base)+.67*Math.cos(a)+.53*Math.sin(a)-.07*Math.cos(b)+.44*Math.sin(b)
    const change=clamp((sample(0,z)+.075-nose)*.87,-.17,.17)
    tilt+=change*clamp((graze-.75)*4,0,1)
   }
  }
  j.neck.rotation.set(tilt,look*.23*(1-graze*.8),.025*look)
  j.head.rotation.set(chin,look*.34*(1-graze*.69),look*.076)
  j.jaw.rotation.x=-.044*graze*(.5+.5*Math.sin(t*10))
  j.tail.rotation.set(-.16-.92*run-.056*breath-.49*hop+.19*run*Math.sin(cycle+.82),.21*Math.sin(t*3.4),.15*Math.sin(t*4.5)+.12*nod)
  for(let s of [-1,1]){
   const flick=Math.pow(Math.max(0,Math.sin(t*2.09+s*1.9)),22)*Math.sin(t*25)
   j['ear'+s].rotation.set(.26*run,s*(.19+.27*look+.68*run+.45*flick),s*(.13*Math.sin(t*1.27+s)+.29*flick))
  }
  for(let fore of [true,false])for(let s of [-1,1]){
   let k=(fore?'F':'H')+s
   // Four-beat walk to a split gallop. Hind feet push first, with a
   // stagger between the leading and trailing feet of each pair.
   const beat=(s<0?mix(.5,.112,run):0)+(fore?mix(.25,.39,run):0)
   const phase=(cycle/TAU-beat+2)%1
   const stance=mix(.53,.235,run)
   const swing=clamp((phase-stance)/(1-stance),0,1)
   const arc=Math.sin(Math.PI*swing)
   const reach=stride*stance
   const sweep=phase<stance?stride*(phase-stance*.5):
    reach*.5*Math.cos(Math.PI*swing)+mix(.035,.157,run)*Math.sin(TAU*swing)
   const lift=arc**1.65*pace*mix(.148,fore?.37:.297,run)*(1+run*(fore?.26:-.19)*Math.cos(Math.PI*swing))
   const x0=(fore?.163:.176)*s,z0=fore?-.516:.5
   const rest=(fore?-.044:.062)+s*.081
   const offset=mix(mix(rest,sweep,pace),fore?-.23:.27,hop)
   const dy=sample(x0,z0+offset)
   const height=clamp(.992+bob-dy-z0*Math.sin(j.body.rotation.x)+x0*j.body.rotation.z-lift-hop*.33,.36,.993)
   const len=clamp(Math.hypot(offset,height),.17,.992)
   const bend=(fore?-1:1)*Math.acos(clamp((len*len-.558**2-.435**2)/(2*.558*.435),-1,1))
   const angle=-Math.atan2(offset,height)-Math.atan2(.435*Math.sin(bend),.558+.435*Math.cos(bend))
   j['upper'+k].rotation.x=angle-j.body.rotation.x
   j['lower'+k].rotation.x=bend
   j['hoof'+k].rotation.x=-angle-bend-.76*hop-lift*(fore?2.68:1.32)*(1.45-swing)
  }
 }
 return root
}
