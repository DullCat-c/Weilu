import * as T from './three.module.min.js'
import {Batch,animal} from './models.mjs'
import {forest,random,ground,delta,dist,clamp} from './forest.mjs'
const TAU=2*Math.PI,C=n=>new T.Color(n)
import {Moonfall,crescent} from './moon.mjs'
import {grove} from './woods.mjs'
const fog=[0xf8dfb7,0xd3eef9,0xffd6a4]
function skylight(){
 const geometry=new T.SphereGeometry(132,32,20)
 const material=new T.ShaderMaterial({
  side:T.BackSide,depthWrite:false,
  uniforms:{dusk:{value:0},horizon:{value:C(0xffdeb2)}},
  vertexShader:`varying vec3 ray;
   void main(){ray=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
  fragmentShader:`varying vec3 ray;
   uniform float dusk;
   uniform vec3 horizon;
   void main(){
    vec3 v=normalize(ray);
    float elev=smoothstep(0.,.73,max(v.y,0.));
    vec3 sun=normalize(vec3(-.67,.59,-.8));
    float align=max(0.,dot(sun,v));
    vec3 c=mix(horizon,mix(vec3(.105,.395,.65),vec3(.004,.012,.043),dusk),elev);
    vec3 light=mix(vec3(1.,.73,.35),vec3(.48,.8,1.),dusk);
    c+=light*(pow(align,14.)*.20+pow(align,180.)*.66+smoothstep(.9984,.99865,align)*1.6);
    vec2 cell=floor(v.xz*390./max(.24,v.y));
    float r=fract(sin(dot(cell,vec2(23.52,64.04)))*379.85);
    c+=dusk*elev*step(.998,r)*.5;
    gl_FragColor=vec4(c,1.);
    #include <colorspace_fragment>
   }`
 })
 const sky=new T.Mesh(geometry,material)
 sky.renderOrder=-1
 return sky
}
function beacon(){
 let b=new Batch()
 for(let x of [-1,1])for(let z of [-1,1])b.rod([x*1.5,0,z*1.5],[x,6,z],.25,0x683d29)
 b.add('box',0,5.8,0,3.7,.45,3.7,0x874a25)
 b.add('cone',0,8.7,0,3.2,2.6,3.2,0xb84c25)
 let tower=b.mesh()
 let lamp=new T.Mesh(new T.CylinderGeometry(1,1,2,8),new T.MeshBasicMaterial({color:0xffdb73}))
 lamp.position.y=6.7;tower.add(lamp)
 let beam=new T.Mesh(new T.CylinderGeometry(.92,.47,52,12),new T.MeshBasicMaterial({color:0xffdc73,transparent:true,opacity:.55}))
 beam.position.y=32;tower.add(beam)
 let light=new T.PointLight(0xff9a3a,55,16);light.position.y=4;tower.add(light)
 return tower
}
export class View{
 constructor(canvas){
  this.canvas=canvas
  this.renderer=new T.WebGLRenderer({canvas,antialias:true,powerPreference:'high-performance'})
  this.renderer.shadowMap.type=T.PCFShadowMap
  this.cam=new T.PerspectiveCamera(68,1,.055,170)
  this.moon=new Moonfall()
  this.actors=[]
 }
 load(m,simple,mode){
  this.auto=mode==='auto'
  if(this.auto)simple=true
  this.renderWidth=this.auto?1344:simple?960:1680
  this.windowTime=0;this.samples=0;this.skip=24;this.healthy=0
  if(this.scene&&this.m===m&&this.simple===simple){this.resize();return}
  this.reset()
  this.sun?.shadow.dispose();this.dome?.material.dispose()
  this.moon.trail.removeFromParent();this.moon.burst.removeFromParent()
  this.scene?.traverse(o=>{if(o.material?.map){o.material.map.dispose();o.material.dispose()}})
  this.scene?.traverse(o=>{if(o.isMesh||o.isPoints)o.geometry.dispose()})
  this.dust?.material.dispose()
  this.m=m;this.simple=simple
  const scene=this.scene=new T.Scene()
  this.world=forest(m)
  this.renderer.shadowMap.enabled=!simple
  this.plants=grove(scene,m,this.world,simple)
  this.sky=new T.HemisphereLight(0xfff5e2,0xb2a178,1.6)
  this.sun=new T.DirectionalLight(0xffe0ad,2.24)
  this.sun.castShadow=!simple
  this.sun.shadow.mapSize.set(1536,1536)
  this.renderer.shadowMap.autoUpdate=false;this.renderer.shadowMap.needsUpdate=true;this.shadowClock=0
  Object.assign(this.sun.shadow.camera,{left:-38,right:38,bottom:-38,top:38,far:145})
  this.sun.shadow.normalBias=.055;this.sun.shadow.bias=-.00021
  this.aura=new T.PointLight(0x73faff,0,11)
  scene.add(this.sky,this.sun,this.sun.target,this.aura)
  scene.fog=new T.FogExp2(fog[m],.022)
  scene.background=C(fog[m])
  this.dome=skylight();this.tower=beacon();scene.add(this.tower,this.dome)
  let pollen=[],randomDust=random(649)
  for(let i=0;i<1250;i++){
   let x=randomDust()*104-52,z=randomDust()*104-52
   pollen.push(x,ground(x,z,m)+.65+randomDust()*6,z)
  }
  let specks=new T.BufferGeometry()
  specks.setAttribute('position',new T.Float32BufferAttribute(pollen,3))
  this.dust=new T.Points(specks,new T.PointsMaterial({color:0xffe798,size:.027,opacity:.72,transparent:true,depthWrite:false,blending:T.AdditiveBlending}))
  scene.add(this.dust)
  this.night=0
  this.resize()
 }
 reset(){
  for(let o of this.actors)if(o){o.userData.cleanup?.();this.scene.remove(o)}
  this.arch=null;this.actors=[];this.night=0;this.focus=null;this.moon.lastSpark=null
 }
 resize(){
  const ratio=Math.min(devicePixelRatio,1.25,this.renderWidth/innerWidth,this.renderWidth*.65/innerHeight)
  this.renderer.setDrawingBufferSize(innerWidth,innerHeight,ratio)
  this.cam.aspect=innerWidth/innerHeight;this.cam.updateProjectionMatrix()
 }
 // Pick the actual posed mesh, including a grazing head and moving limbs.
 // Use the last rendered camera even if more pointer events arrived since.
 aim(){
  const ray=new T.Raycaster()
  ray.setFromCamera({x:0,y:0},this.cam)
  ray.far=100
  let nearest=-1,depth=0
  const hits=[]
  this.actors.forEach((o,i)=>{
   if(!o?.visible||o.name!=='deer')return
   hits.length=0
   ray.intersectObject(o.userData.skin,false,hits)
   if(hits.length&&(!depth||hits[0].distance<depth)){
    depth=hits[0].distance;nearest=i;ray.far=depth
   }
  })
  return {yaw:-this.cam.rotation.y,pitch:this.cam.rotation.x,aim:[...this.cam.position.toArray(),nearest,depth]}
 }
 draw(f,ctrl,dt){
  let {scene,cam,world,m}=this
  // Adjust resolution gradually after shader warm-up. Scene and UI stay intact.
  if(this.auto&&this.skip--<=0){
   this.windowTime+=dt;this.samples++
   if(this.windowTime>=1.65){
    const fps=this.samples/this.windowTime
    let next=this.renderWidth
    this.healthy=fps>57?this.healthy+1:0
    if(fps<49)next=Math.max(744,Math.floor(next*.82))
    else if(this.healthy>=3&&next<1344){next=Math.min(1344,next+80);this.healthy=0}
    if(next!==this.renderWidth){this.renderWidth=next;this.resize()}
    this.samples=0;this.windowTime=0
   }
  }
  if(!this.simple){
   this.shadowClock-=dt
   if(this.shadowClock<=0){this.shadowClock=.08;this.renderer.shadowMap.needsUpdate=true}
  }
  let idx=f.units[f.me][3]==='out'?f.units.findIndex(u=>u[3]==='seer'):f.me
  let role=f.units[idx][3],fp=role==='seer'&&idx===f.me
  this.night+=clamp((f.gate?1:0)-this.night,-dt*.88,dt*.88)
  let k=this.night
  scene.background.copy(C(fog[m])).lerp(C(0x11213f),k)
  scene.fog.color.copy(scene.background);scene.fog.density=.021+k*.007
  const now=performance.now()*.001;scene.userData.wind.value=now
  this.dust.position.set(Math.sin(now*.42)*1.7,m===1?1-now%2:Math.sin(now*1.45)*.23,Math.sin(now*.31))
  this.dust.material.color.set(m===1?0xffffff:0xffdf80).lerp(C(0x7cffff),k)
  this.sky.color.copy(C(0xe2f3ff)).lerp(C(0x80b5ff),k)
  this.sky.groundColor.copy(C(0xb18b62)).lerp(C(0x493589),k)
  this.sun.color.copy(C(0xffdfad)).lerp(C(0x7aafff),k)
  this.sun.intensity=2.79-k*1.34
  this.tower.visible=!!f.gate
  if(f.gate)this.tower.position.set(f.gate.x,ground(f.gate.x,f.gate.z,m),f.gate.z)
  this.plants.forEach((o,i)=>o.visible=f.fruit[i]==='1')
  const smooth=1-Math.exp(-dt*19)
  const origin=(idx===f.me&&ctrl.local)||{x:f.units[idx][0],z:f.units[idx][1]}
  const forwardX=Math.sin(ctrl.yaw),forwardZ=-Math.cos(ctrl.yaw)
  const phaseAge=f.gate?Math.max(0,35-f.time):0
  f.units.forEach(([x,z,a,kind,speed,eat,jump,noise],i)=>{
   let o=this.actors[i]
   if(kind==='out'){if(o)o.visible=false;return}
   if(!o||o.name!==kind){
    if(o){o.userData.cleanup?.();scene.remove(o)}
    o=this.actors[i]=animal(kind);o.name=kind;scene.add(o);o.position.set(x,0,z);o.rotation.y=-a
   }
   if(kind==='seer'&&!fp){
    if(!this.arch){
     this.arch=crescent();this.arch.scale.setScalar(1.57);o.add(this.arch)
     this.arch.position.set(-.24,1.21,-.482)
    }
    this.arch.rotation.z=.56-(f.charge||0)*.48
    this.arch.userData.pose(f.charge||0,f.phase==='day')
   }
   const own=i===f.me&&ctrl.local
   if(own){
    o.position.x=own.x;o.position.z=own.z
    if(!f.units[i][8])a=own.angle??a
    if(speed<=10)speed=own.speed??speed
   }else{
    // Between snapshots interpolate moving actors instead of stepping every 66 ms.
    const record=o.userData
    if(record.packet!==f){
     record.x0=o.position.x;record.z0=o.position.z;record.packet=f
     record.elapsed=0
    }
    record.elapsed+=dt
    const a0=Math.min(1,record.elapsed*15)
    o.position.x=record.x0+(x-record.x0)*a0
    o.position.z=record.z0+(z-record.z0)*a0
   }
   let dx=x-origin.x,dz=z-origin.z,d2=dx*dx+dz*dz
   o.visible=!(fp&&i===idx)&&(idx===i||dx*forwardX+dz*forwardZ> -9)
   if(!o.visible&&idx!==i)return
   // The first-person body is hidden, but it still anchors the camera.
   o.position.y=ground(o.position.x,o.position.z,m)
   if(!o.visible)return
   if(fp&&kind==='spirit')o.userData.ghost(d2<1.7)
   o.rotation.y+=delta(-a-o.rotation.y)*smooth
   const step=(o.userData.deferred||0)+dt
   if(d2>625&&step<.063&&idx!==i&&kind==='deer'){o.userData.deferred=step;return}
   o.userData.deferred=0
   const swing=f.units[i][8]?Math.max(0,f.units[i][8]-(now-f.arrived*.001)):0
   o.userData.animate(speed,eat,jump,step,i,m,idx===i||d2<(this.simple?65:220),phaseAge,swing)
   if(kind==='deer'&&(speed>10||o.userData.plume)){
    if(!o.userData.plume){
     const plume=o.userData.plume=new T.Group()
     const bead=new T.DodecahedronGeometry(.104,0),brown=new T.MeshLambertMaterial({color:0x783a17}),spark=new T.MeshBasicMaterial({color:0xff9f31})
     for(let k=0;k<26;k++)plume.add(new T.Mesh(bead,k%3?brown:spark))
     o.add(plume)
    }
    const plume=o.userData.plume
    plume.visible=speed>10
    if(plume.visible)plume.children.forEach((p,k)=>{
     const t=(now*4+k*.618)%1
     p.position.set(t*.43*Math.sin(k*2.4),1.22+jump-t*t*.72+.13*Math.cos(k)*t,.67+t*3.47)
     p.scale.setScalar((k%3?1:.49)*(1-.46*t))
    })
   }
  })
  let p=this.actors[idx].position
  this.focus=p
  if(this.simple||this.renderer.shadowMap.needsUpdate){this.sun.position.set(p.x-34,40,p.z-31);this.sun.target.position.copy(p)}
  this.aura.position.copy(p);this.aura.position.y+=2
  this.aura.color.set(0x7effff)
  this.aura.intensity=k*6
  if(!fp)ctrl.pitch=Math.min(.11,ctrl.pitch)
  let cp=Math.cos(ctrl.pitch),ray=new T.Vector3(Math.sin(ctrl.yaw)*cp,Math.sin(ctrl.pitch),-Math.cos(ctrl.yaw)*cp)
  const anchor=this.actors[idx].userData
  const lift=f.units[idx][6]
  if(anchor.liftPacket!==f){
   anchor.liftStart=anchor.lift??lift;anchor.liftPacket=f
  }
  anchor.lift=anchor.liftStart+(lift-anchor.liftStart)*clamp((performance.now()-(f.arrived??0))*.015,0,1)
  cam.position.copy(p);cam.position.y+=(fp?1.7:role==='spirit'?1.89:1.49)+anchor.lift
  scene.userData.clip.value=0
  let offsetYaw=0
  if(!fp){
   const shoulder=role==='spirit'?this.night:0
   let d=role==='spirit'?5.65-1.67*shoulder:4.85
   scene.userData.clip.value=d
   cam.position.addScaledVector(ray,-d)
   if(shoulder){
    const side=Math.min(2.6,cam.aspect*1.78)*shoulder
    offsetYaw=Math.atan2(side,d+3)
    const hunter=f.units.find(u=>u[3]==='seer')
    const dx=hunter[0]-p.x,dz=hunter[1]-p.z
    const depth=dx*forwardX+dz*forwardZ
    const lateral=dx*Math.cos(ctrl.yaw)+dz*Math.sin(ctrl.yaw)
    // Keep the target visible when it passes behind the local avatar.
    this.actors[idx].userData.ghost(depth>-.4&&depth<10&&Math.abs(lateral+depth*side/d)<1.8+.28*depth)
    cam.position.x+=side*Math.cos(ctrl.yaw);cam.position.z+=side*Math.sin(ctrl.yaw)
    cam.position.y+=.17*shoulder
   }
   cam.position.y=Math.max(cam.position.y,ground(cam.position.x,cam.position.z,m)+.42)
  }
  cam.rotation.order='YXZ';cam.rotation.set(ctrl.pitch,-ctrl.yaw+offsetYaw,0)
  let fov=ctrl.zoom&&fp?42:68+(f.units[idx][3]==='spirit'&&f.units[idx][4]>4?4:0)-(ctrl.charge||0)*11
  cam.fov+=(fov-cam.fov)*smooth;cam.updateProjectionMatrix()
  this.moon.update(scene,f,ctrl,dt,f.units[idx],fp)
  this.dome.position.copy(cam.position)
  this.dome.material.uniforms.horizon.value.copy(scene.background)
  this.dome.material.uniforms.dusk.value=k
  this.renderer.render(scene,cam)
  this.moon.render(this.renderer,cam)
 }
}
