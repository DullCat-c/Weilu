import * as T from './three.module.min.js'
const V=(...p)=>new T.Vector3(...p)
const up=V(0,1,0)
const shapes={
 prism:new T.CylinderGeometry(.68,1,1,7),cone:new T.ConeGeometry(1,1,8),gem:new T.IcosahedronGeometry(1),
 oval:new T.DodecahedronGeometry(1),box:new T.BoxGeometry(),blade:new T.ConeGeometry(1,1,3),pole:new T.CylinderGeometry(1,1,1,6)
}
const mat=new T.MeshStandardMaterial({flatShading:true,vertexColors:true,roughness:1})
export class Batch{
 constructor(){this.p=[];this.c=[];this.i=[]}
 add(type,x,y,z,w,h,d,color,rot=0,tilt=0,lean=0){
  let q=rot?.isQuaternion?rot:new T.Quaternion().setFromEuler(new T.Euler(tilt,rot,lean,'YXZ'))
  let geo=shapes[type],pos=geo.attributes.position,idx=geo.index,c=new T.Color(color),base=this.p.length/3
  let v=V()
  for(let i=0;i<pos.count;i++){
   v.fromBufferAttribute(pos,i);v.set(v.x*w,v.y*h,v.z*d).applyQuaternion(q)
   this.p.push(v.x+x,v.y+y,v.z+z);this.c.push(c.r,c.g,c.b)
  }
  for(let i=0;i<(idx?.count||pos.count);i++)this.i.push(base+(idx?idx.getX(i):i))
 }
 rod(a,b,w,color,type='prism'){
  let end=V(...b),start=V(...a),v=end.clone().sub(start),h=v.length(),p=end.lerp(start,.5)
  this.add(type,p.x,p.y,p.z,w,h,w,color,new T.Quaternion().setFromUnitVectors(up,v.normalize()))
 }
 mesh(material=mat){
  let g=new T.BufferGeometry()
  g.setAttribute('position',new T.Float32BufferAttribute(this.p,3))
  g.setAttribute('color',new T.Float32BufferAttribute(this.c,3))
  g.setIndex(this.i);g.computeVertexNormals()
  let m=new T.Mesh(g,material)
  m.castShadow=m.receiveShadow=true
  return m
 }
}
import {spirit} from './spirit.mjs'
import {makeDeer} from './herd.mjs'
const hoof=0x332323
function scout(){
 let b=new Batch(),n=new Batch(),l=new Batch()
 b.add('prism',0,1.1,0,.345,.777,.25,0x1d5652)
 b.add('prism',0,1.33,0,.386,.316,.276,0xca6126)
 b.add('box',0,1.14,.27,.483,.58,.264,0x703c2c)
 b.add('box',0,1.3,.31,.514,.202,.274,0xbf8143)
 for(let s of [-1,1]){
  b.rod([s*.292,1.38,0],[s*.35,1.04,-.18],.143,0xb75522)
  b.rod([s*.35,1.04,-.18],[s*.168,1.17,-.39],.112,0xef9f44)
 }
 n.add('oval',0,.192,0,.231,.29,.22,0xb17453)
 n.add('oval',0,.264,.051,.239,.23,.226,hoof)
 n.add('pole',0,.347,0,.39,.057,.375,0x774221)
 n.add('prism',0,.44,0,.261,.208,.261,0x9c6038)
 n.add('box',0,.239,-.196,.32,.075,.05,0x273338)
 l.rod([0,0,0],[0,-.78,0],.132,0x263238,'pole')
 l.add('box',0,-.773,-.042,.19,.164,.297,hoof)
 return [b.mesh(),n.mesh(),l.mesh()]
}
const templates={seer:scout()}
const shadow=new T.Mesh(new T.CircleGeometry(1,12),new T.MeshBasicMaterial({color:0x20191c,transparent:true,opacity:.28,depthWrite:false}))
export function animal(kind){
 if(kind==='spirit')return spirit()
 if(kind==='deer')return makeDeer(false)
 let root=new T.Group(),pivot=new T.Group(),[body,neck,leg]=templates[kind].map(m=>m.clone())
 let man=kind==='seer'
 root.add(pivot);pivot.add(body,neck)
 neck.position.set(0,man?1.451:1.25,man?0:-.522)
 const legs=[]
 for(let z of man?[0]:[-1,1])for(let s of [-1,1]){
  let p=leg.clone();p.position.set(s*(man?.142:.207),.85,z*.507)
  pivot.add(p);legs.push(p)
 }
 let shade=shadow.clone()
 shade.rotation.x=-Math.PI/2;shade.scale.set(.495,man?.44:.97,1);shade.position.y=.035;root.add(shade)
 let step=0
 root.userData.animate=(speed,eat,jump,time,id)=>{
  step+=speed*time*2.65
  let stride=Math.min(.77,speed*.153)
  let breath=Math.sin(performance.now()*.0028+id)
  pivot.position.y=jump+.013*breath+Math.abs(Math.sin(step))*.095*stride
  for(let i=0;i<legs.length;i++)legs[i].rotation.x=Math.sin(step+(i===1||i===2?Math.PI:0))*stride+(jump>0?(i<2?.52:-.58):0)
  neck.rotation.x+=((eat&&!man?-1.83:breath*.049)-neck.rotation.x)*Math.min(1,time*7)
  neck.rotation.y=breath*.155
 }
 return root
}
