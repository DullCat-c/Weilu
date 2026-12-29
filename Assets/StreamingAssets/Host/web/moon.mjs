import * as T from './three.module.min.js'
const V=(...a)=>new T.Vector3(...a)
const TAU=Math.PI*2
const basic=c=>new T.MeshBasicMaterial({color:c})
const tone=c=>new T.MeshStandardMaterial({color:c,roughness:.72})
const moon=basic(0xffed9e),white=basic(0xffffef),gold=tone(0xe9a84f),copper=tone(0x9e5429)
const cedar=tone(0x53291a),teal=tone(0x1d4c45),hide=tone(0x40241c),ink=tone(0x211817)
function put(g,geo,mat,x=0,y=0,z=0){
 const o=new T.Mesh(geo,mat);o.position.set(x,y,z);g.add(o);return o
}
function ribbon(g,a,b,w,mat){
 const dir=b.clone().sub(a),mid=a.clone().lerp(b,.5)
 let m=put(g,new T.CylinderGeometry(w,w,dir.length(),8),mat,...mid.toArray())
 m.quaternion.setFromUnitVectors(V(0,1,0),dir.normalize())
 return m
}
function ribbonCurve(g,p,w,mat){
 return put(g,new T.TubeGeometry(new T.CatmullRomCurve3(p),24,w,7,false),mat)
}
function unite(g,m,x,y,z,w,h,d){
 const o=put(g,new T.SphereGeometry(1,12,9),m,x,y,z)
 o.scale.set(w,h,d);return o
}
function halo(){
 const s=64,data=new Uint8Array(s*s*4)
 for(let i=0;i<s*s;i++){
  const radius=Math.hypot(i%s-32,Math.floor(i/s)-32)/32
  data.set([255,229,147,Math.round(234*Math.max(0,1-radius)**2.9)],4*i)
 }
 const map=new T.DataTexture(data,s,s);map.needsUpdate=true;map.magFilter=T.LinearFilter
 return new T.Sprite(new T.SpriteMaterial({map,transparent:true,blending:T.AdditiveBlending,depthWrite:false}))
}
export function crescent(first=false){
 const rig=new T.Group(),horns=[],threads=[]
 for(let s of [-1,1]){
  const arc=new T.Group();rig.add(arc)
  arc.position.y=s*.078;horns.push(arc)
  const line=[[0,0],[.023,.018],[.072,.032],[.145,.027],[.242,.065],[.322,.124],[.366,.117],[.387,.095]]
  const curve=(d,from=0)=>line.slice(from).map(([y,z])=>V(0,s*y,z+d))
  ribbonCurve(arc,curve(0),.015,cedar)
  ribbonCurve(arc,curve(.012),.006,copper)
  ribbonCurve(arc,curve(-.011),.004,gold)
  ribbonCurve(arc,curve(.017),.0019,moon)
  for(let j of [1,2,4,6]){
   let [y,z]=line[j]
   const band=put(arc,new T.CylinderGeometry(.018,.019,j===2?.035:.016,9),j===2?teal:gold,0,s*y,z)
   band.rotation.x=s*.32
  }
  const thorn=[V(0,s*.021,.017),V(-.008,s*.056,-.021),V(-.013,s*.107,-.039),V(-.015,s*.139,-.059)]
  ribbonCurve(arc,thorn,.0052,gold)
  put(arc,new T.OctahedronGeometry(.015),moon,-.008,s*.085,.003).scale.y=1.72
  ribbonCurve(arc,[V(0,s*.223,.058),V(.012,s*.252,.108),V(.02,s*.29,.13)],.0038,copper)
  let lineObj=put(rig,new T.CylinderGeometry(.0013,.0013,1,5),moon)
  threads.push(lineObj)
 }
 put(rig,new T.CylinderGeometry(.017,.02,.18,10),hide)
 for(let k=-4;k<=4;k++)put(rig,new T.CylinderGeometry(.021,.021,.005,12),Math.abs(k)===4?gold:copper,0,k*.019,0).rotation.x=.2
 let glint=new T.Group();rig.add(glint)
 const core=ribbon(glint,V(0,0,-.38),V(0,0,.33),.0036,moon)
 let tip=put(glint,new T.OctahedronGeometry(.016),white,0,0,-.38)
 tip.scale.z=2.9
 let flare=halo();flare.position.set(.021,.061,-.02);rig.add(flare)
 if(first){
  const sleeve=ribbon(rig,V(-.033,-.045,.058),V(-.225,-.218,.447),.063,teal)
  for(let i=0;i<4;i++){
   let x=-.048-.024*i,y=-.055-.021*i,z=.094+.046*i
   const b=put(rig,new T.CylinderGeometry(.067,.062,i===0?.065:.023,12),i===1?gold:hide,x,y,z)
   b.quaternion.copy(sleeve.quaternion)
  }
  unite(rig,hide,-.026,-.012,.011,.041,.062,.052)
  for(let i=0;i<4;i++){
   let y=.018-i*.022
   unite(rig,i%2?hide:ink,.003,y,.007,.034,.014,.036)
   unite(rig,hide,.023,y,-.01,.015,.013,.025)
  }
  unite(rig,hide,-.004,.024,.035,.044,.019,.02).rotation.z=-.53
 }
 rig.userData.pose=(charge,active=true)=>{
  for(let i=0;i<2;i++){
   const s=i===0?-1:1,arc=horns[i],thread=threads[i]
   arc.rotation.x=s*charge*.19
   const tip=V(0,s*.387,.095).applyQuaternion(arc.quaternion).add(arc.position)
   let base=V(.019,.061,.098+.285*charge)
   let d=tip.clone().sub(base)
   thread.scale.y=d.length()
   thread.position.copy(base).lerp(tip,.5)
   thread.quaternion.setFromUnitVectors(V(0,1,0),d.normalize())
  }
  glint.position.set(.021,.061,-.228+.285*charge)
  glint.visible=active
  core.scale.x=core.scale.z=.74+charge*.53
  flare.scale.setScalar(.048+charge*.132)
  flare.visible=active
 }
 rig.userData.pose(0)
 return rig
}
export class Moonfall{
 constructor(){
  this.scene=new T.Scene()
  this.cam=new T.PerspectiveCamera(58,1,.01,4)
  this.sun=new T.DirectionalLight(0xffe4b0,3.2);this.sun.position.set(-2,4,2)
  this.rig=crescent(true)
  this.scene.add(this.sun,new T.HemisphereLight(0xfff6e1,0x8a7e74,1.62),this.rig)
  this.trail=new T.Group()
  ribbon(this.trail,V(0,0,-1.52),V(0,0,0),.026,moon)
  const tip=put(this.trail,new T.OctahedronGeometry(.084),white)
  tip.scale.z=3.1
  const star=halo();star.scale.setScalar(.86);this.trail.add(star)
  this.burst=new T.Group()
  for(let i=0;i<18;i++)put(this.burst,new T.OctahedronGeometry(.048),i%2?white:moon)
  this.ease=0;this.kick=0
 }
 update(scene,f,ctrl,dt,me,fp){
  if(this.trail.parent!==scene)scene.add(this.trail,this.burst)
  const b=f.spark
  if(b&&this.lastSpark!==b.id){
   this.lastSpark=b.id
   this.started=performance.now()
   this.from=V(...b.from)
   this.path=V(b.x,b.y,b.z).sub(this.from)
   this.trail.quaternion.setFromUnitVectors(V(0,0,1),this.path.clone().normalize())
   this.burst.position.set(b.x,b.y,b.z)
  }
  const elapsed=(performance.now()-this.started)/1000
  this.trail.visible=!!b&&elapsed<.15
  if(this.trail.visible){
   const k=Math.min(1,elapsed/.115)
   this.trail.position.copy(this.from).addScaledVector(this.path,k)
   this.trail.scale.z=Math.min(1,k*this.path.length*.43)
  }
  this.burst.visible=!!b&&elapsed>=.115&&elapsed<.42
  if(this.burst.visible){
   const d=(elapsed-.115)/.305
   this.burst.children.forEach((spark,i)=>{
    const a=i*2.4
    spark.position.set(Math.sin(a)*d,Math.sin(i*3.8)*d-.26*d*d,Math.cos(a)*d)
    spark.scale.setScalar(1.48*(1-d))
   })
  }
  this.visible=fp&&!f.gate
  if(!this.visible)return
  const t=performance.now()*.001
  let power=ctrl.charge||0
  this.ease+=(power-this.ease)*(1-Math.exp(-dt*14))
  const hold=this.ease
  let walk=Math.min(1,me[4]*.22)*(1-hold)
  let kick=(ctrl.shot?Math.exp(-(performance.now()-ctrl.shot)/170):0)
  const aspect=Math.min(1,this.cam.aspect/1.36)
  this.rig.position.set((-.267+.161*hold)*aspect+.008*Math.sin(t*1.32),-.182+.112*hold+walk*.014*Math.sin(t*12)+.006*Math.sin(t*2)-kick*.037,-.795+hold*.06+kick*.085)
  this.rig.rotation.set(.1-.092*hold+.052*kick,.32-.246*hold,.58-.39*hold+.024*Math.sin(t*1.65)+walk*.044*Math.sin(t*6))
  // Keep the near-field decoration below the actual centre mark.
  const aim=hold*hold
  this.rig.position.lerp(V(-.058*aspect,-.107,-.74),aim)
  this.rig.rotation.y*=1-aim
  this.rig.rotation.x*=1-aim
  this.rig.userData.pose(hold,f.stats[2]<.35)
 }
 render(renderer,camera){
  if(!this.visible)return
  this.cam.aspect=camera.aspect;this.cam.updateProjectionMatrix()
  renderer.autoClear=false;renderer.clearDepth();renderer.render(this.scene,this.cam);renderer.autoClear=true
 }
}
