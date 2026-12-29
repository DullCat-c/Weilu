import * as T from './three.module.min.js'
import {ground,random,clamp} from './forest.mjs'
import {Batch} from './models.mjs'
const TAU=Math.PI*2,C=k=>new T.Color(k)
function surface(size,paint){
 let cv=document.createElement('canvas')
 cv.width=cv.height=size
 let g=cv.getContext('2d')
 paint(g,size,random(73465))
 const map=new T.CanvasTexture(cv)
 map.colorSpace=T.SRGBColorSpace
 map.anisotropy=4
 return map
}
function needles(g,N,r){
 function line(x,y,X,Y,w,c){
  g.strokeStyle=c;g.lineWidth=w;g.beginPath();g.moveTo(x,y);g.lineTo(X,Y);g.stroke()
 }
 let gray=b=>'rgb('+[b,b,b].join(',')+')'
 g.lineCap='round'
 line(256,515,256,49,6,gray(148))
 for(let k=0;k<22;k++){
  let t=k/22,cy=485-424*t
  for(let s of [-1,1]){
   const x=s*(.75+r()*.36)*(179-t*150),y=-(60+r()*80)*(1-t*.72)
   line(256,cy,256+x,cy+y,4,gray(165))
   for(let j=0;j<20;j++){
    let f=j/20,b=256+x*f,h=cy+y*f,xx=(.22+r()*.75)*s*45,yy=-(.6+r())*(54-30*t)
    if(j%2)yy*=.06
    let br=101+Math.floor(82*f+52*r())
    line(b,h,b+xx,h+yy,7,gray(br))
    for(let m=0;m<14;m++){
     let d=r()
     line(b+xx*d,h+yy*d,b+xx*d+s*(r()*25-5),h+yy*d-r()*28,1+r()*2.4,gray(br+Math.floor(28*r())))
    }
   }
  }
 }
}
function leaves(g,N,r){
 for(let i=0;i<2450;i++){
  const a=r()*TAU,d=Math.sqrt(r()),x=256+227*Math.cos(a)*d,y=260+226*Math.sin(a)*d
  g.fillStyle='hsl(0,0%,'+(41+r()*48+8*d)+'%)'
  g.beginPath();g.ellipse(x,y,6+r()*8,11+r()*14,a+r()*3,0,TAU);g.fill()
 }
}
function bark(g,N,r){
 g.fillStyle='#c7c7c7';g.fillRect(0,0,N,N)
 for(let i=0;i<10000;i++){
  let x=N*r(),y=N*r(),h=1+Math.pow(r(),3)*96
  g.strokeStyle='rgba(43,43,43,'+r()*.42+')'
  if(i%4===0)g.strokeStyle='#ffffff4f'
  g.lineWidth=1+Math.pow(r(),3)*6
  for(let Y of [y,y-N]){
   g.beginPath();g.moveTo(x,Y);g.lineTo(x+r()*7-3,Y+h*.62);g.lineTo(x+1,Y+h);g.stroke()
  }
 }
}
function soil(g,N,r){
 g.fillStyle='#cecece';g.fillRect(0,0,N,N)
 for(let i=0;i<23500;i++){
  let x=r()*N,y=r()*N,d=i<140?24:i<1400?5:1,l=r()*.65+.25
  g.fillStyle='rgba('+Array(3).fill(r()<.47?15:255).join(',')+','+(.055+.33*r()/Math.sqrt(d))+')'
  for(let X of x<d*3?[x,x+N]:x>N-d*3?[x,x-N]:[x])for(let Y of y<d*3?[y,y+N]:y>N-d*3?[y,y-N]:[y]){
   g.beginPath();g.ellipse(X,Y,d*l,d*2.7*l,7*r(),0,TAU);g.fill()
  }
 }
}
function frond(g,N,r){
 function sprout(x,y,a,h,w){
  const X=x+Math.sin(a)*h,Y=y-Math.cos(a)*h
  g.beginPath();g.moveTo(x,y);g.quadraticCurveTo((x+X)/2+w,(y+Y)/2,X,Y);g.quadraticCurveTo((x+X)/2-w,(y+Y)/2,x,y);g.fill()
 }
 for(let i=0;i<32;i++){
  g.fillStyle='hsl(0,0%,'+(60+r()*40)+'%)'
  sprout(256,460-i*13,0,55,6)
  for(let s of [-1,1])sprout(256,463-i*13,s*(1.1-i*.009),32+164*Math.sin((i+2)*.091)*(.79+.32*r()),23)
 }
}
class Cards{
 constructor(){this.p=[];this.c=[];this.uv=[];this.index=[]}
 add(x,y,z,a,w,h,reach,paint,roll=0){
  let i=this.p.length/3,s=Math.sin(a),c=Math.cos(a),xx=x+reach*s,zz=z+reach*c
  let dx=w*c*.5,dz=-w*s*.5,r=w*roll*.5
  this.p.push(x-dx,y-r,z-dz,x+dx,y+r,z+dz,xx+dx,y+h+r,zz+dz,xx-dx,y+h-r,zz-dz)
  this.uv.push(0,0,1,0,1,1,0,1)
  let tint=C(paint)
  for(let k=0;k<4;k++){let b=k<2?.66:1;this.c.push(tint.r*b,tint.g*b,tint.b*b)}
  this.index.push(i,i+1,i+2,i+2,i+3,i)
 }
 mesh(scene,texture,cast,visibleThrough=true,wind=0){
  if(!this.p.length)return
  let geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(this.p,3))
  geo.setAttribute('color',new T.Float32BufferAttribute(this.c,3))
  geo.setAttribute('uv',new T.Float32BufferAttribute(this.uv,2))
  geo.setIndex(this.index);geo.computeVertexNormals()
  let mat=new T.MeshLambertMaterial({vertexColors:true,map:texture,transparent:false,alphaTest:.42,side:T.DoubleSide})
  effect(scene,mat,visibleThrough,wind)
  let mesh=new T.Mesh(geo,mat);mesh.castShadow=cast;mesh.receiveShadow=true
  addTerrain(scene,mesh)
 }
}
function effect(scene,mat,cut,wind){
 mat.customProgramCacheKey=()=>String(cut)+'-'+wind
 mat.onBeforeCompile=shader=>{
  if(cut){
   shader.uniforms.followDistance=scene.userData.clip
   shader.fragmentShader='uniform float followDistance;\n'+shader.fragmentShader.replace('#include <clipping_planes_fragment>',`
   #include <clipping_planes_fragment>
   if(followDistance>0.0&&vViewPosition.z<followDistance-.22){
    float a=smoothstep(1.12,2.35,length(vViewPosition.xy));
    if(fract(dot(floor(gl_FragCoord.xy),vec2(.75488,.56984)))>=a)discard;
   }`)
  }
  if(wind){
   shader.uniforms.seconds=scene.userData.wind
   shader.vertexShader='uniform float seconds;\n'+shader.vertexShader.replace('#include <begin_vertex>',`
    #include <begin_vertex>
    transformed.x+=${wind.toFixed(3)}*uv.y*uv.y*(sin(position.x*.72+position.z*.4+seconds*1.55)+.48*sin(seconds*2.63+position.z));
   `)
  }
 }
}
// Split only the index lists. Tiles share vertex data and materials, so a
// camera turn can cull the forest behind it without changing the scenery.
function addTerrain(scene,source){
 const {geometry,material}=source
 const index=geometry.index.array,positions=geometry.attributes.position
 if(index.length<36000){scene.add(source);return}
 const tiles=new Map(),point=new T.Vector3()
 for(let i=0;i<index.length;i+=3){
  const x=Math.floor(positions.getX(index[i])/28)
  const z=Math.floor(positions.getZ(index[i])/28)
  const key=x+z*64
  let tile=tiles.get(key)
  if(!tile){
   tile={indices:[],bounds:new T.Box3()}
   tiles.set(key,tile)
  }
  for(let j=i;j<i+3;j++){
   tile.indices.push(index[j])
   tile.bounds.expandByPoint(point.fromBufferAttribute(positions,index[j]))
  }
 }
 for(const {indices,bounds} of tiles.values()){
  const geo=new T.BufferGeometry()
  for(const [name,attr] of Object.entries(geometry.attributes))geo.setAttribute(name,attr)
  geo.setIndex(indices)
  geo.boundingBox=bounds.expandByScalar(.25) // Include the maximum vertex wind displacement.
  geo.boundingSphere=bounds.getBoundingSphere(new T.Sphere())
  const piece=new T.Mesh(geo,material)
  piece.castShadow=source.castShadow;piece.receiveShadow=source.receiveShadow
  piece.matrixAutoUpdate=false
  scene.add(piece)
 }
}
export function grove(scene,m,world,simple){
 const r=random(7172+m),H=(x,z)=>ground(x,z,m),snow=m===1,red=m===2
 scene.userData.clip={value:0};scene.userData.wind={value:0}
 const texture=surface(512,soil)
 texture.wrapS=texture.wrapT=T.RepeatWrapping;texture.repeat.set(24,24)
 let groundGeo=new T.PlaneGeometry(154,154,simple?155:256,simple?155:256).rotateX(-Math.PI/2)
 const vertices=groundGeo.attributes.position,colors=[]
 const tint=[0x809549,0xe0eded,0xb78a45][m],moss=[0x3e6738,0xa7c3d5,0x7c5a30][m]
 const shade=world.objects.map(o=>[o.x,o.z,1/(2.4*o.s)**2])
 const path=(x,z)=>Math.min(Math.abs(x-6*Math.sin(z*.18))*.83,Math.abs(z+x*.48-4*Math.sin(x*.17)))
 for(let i=0;i<vertices.count;i++){
  let x=vertices.getX(i),z=vertices.getZ(i),y=H(x,z)
  vertices.setY(i,y-.008)
  let d=1
  for(let k=0;k<shade.length;k++){
   const a=shade[k],dx=x-a[0],dz=z-a[1]
   if(Math.abs(dx)<4&&Math.abs(dz)<4)d=Math.min(d,(dx*dx+dz*dz)*a[2])
  }
  let w=clamp(.39+.26*Math.sin(.47*x+z*.2)+.16*Math.sin(.78*z)+.23*Math.cos(.23*x-z*.53)+r()*.14,0,1)
  let c=C(tint).lerp(C(moss),w).lerp(C(snow?0xabc1cf:0xce9e68),clamp(2.08-path(x,z)+.57*r(),0,1))
  c.multiplyScalar((1.2+.17*r())*(.36+.64*Math.sqrt(d)))
  colors.push(c.r,c.g,c.b)
 }
 groundGeo.setAttribute('color',new T.Float32BufferAttribute(colors,3));groundGeo.computeVertexNormals()
 const floor=new T.Mesh(groundGeo,new T.MeshLambertMaterial({map:texture,vertexColors:true}))
 floor.receiveShadow=true;addTerrain(scene,floor)
 let b=new Batch(),log=new Batch(),spruce=new Cards(),broad=new Cards(),plants=new Cards(),barkUV=[]
 function tree(x,z,s,far=false){
  const y=H(x,z),hard=!far&&r()<(red?.72:.17),birch=hard&&r()<.61
  const h=s*(hard?7.6+r()*3.1:9.9+r()*4.2),base=(hard?.322:.411)*s,a0=r()*TAU
  let wood=birch?0xe1caa0:r()<.5?0x79503a:0x624132
  if(far){
   b.add('prism',x,y+h*.45,z,.39*s,h*1.1,.39*s,0x44382c)
  }else{
   const count=10,begin=log.p.length/3
   let rings=[[-.58,1.65],[.16,1.27],[.81,1.03],[2.7,.88],[h*.58,.59],[h,.06]]
   for(let j=0;j<rings.length;j++){
    let [yy,v]=rings[j]
    for(let i=0;i<=count;i++){
     let a=a0+i*TAU/count,q=begin+(count+1)*j+i,rad=base*v*(1+.079*Math.sin(a*4+.4))
     log.p.push(x+rad*Math.sin(a),y+yy,z+rad*Math.cos(a))
     let c=C(wood).multiplyScalar((.92+r()*.42)*(j<2?.65:1))
     log.c.push(c.r,c.g,c.b);barkUV.push(i/count,yy*.255)
     if(j&&i)log.i.push(q-count-2,q-count-1,q,q,q-1,q-count-2)
    }
   }
   for(let i=0;i<6;i++){
    let a=a0+i*1.04,l=(.65+r()*.77)*s
    b.rod([x,y+.68*s,z],[x+Math.sin(a)*l,y-.069,z+Math.cos(a)*l],.171*s,wood,'cone')
   }
   for(let j=0;j<7;j++){
    let a=r()*TAU,q=y+s*(1.66+r()*2.7)
    const L=(.49+.31*(j%4)/3)*s
    b.rod([x,q,z],[x+Math.sin(a)*L,q+.29*s,z+Math.cos(a)*L],.071*s,wood,'cone')
   }
  }
  if(hard){
   const tone=red?[0xf16b24,0xec9624,0xbf3c15,0xd75529][Math.floor(r()*4)]:r()<.48?0x98b442:0xdbac36
   for(let j=0;j<8;j++){
    let a=j*2.4+a0,t=(.37+.07*j)*h,L=(2.13-.115*j)*s,u=x+Math.sin(a)*L,v=z+Math.cos(a)*L
    b.rod([x,y+t*.72,z],[u,y+t,v],s*.137,wood)
    for(let k=0;k<(simple?5:9);k++){
     let q=a+k*2.4,size=s*(1.48+r()*1.26)
     broad.add(u+Math.sin(q)*s*.68,y+t-.47*s,v+Math.cos(q)*s*.68,q,size*1.2,size*(.3+r()*.73),size*(r()-.42),C(tone).multiplyScalar(.93+r()*.49),r()-.5)
    }
   }
   return
  }
  let first=s*(2.67+r()*2),num=far?16:simple?29:52
  let pine=C(r()<.55?0x2c6249:0x427852)
  for(let i=0;i<num;i++){
   let t=i/num,a=i*2.399+a0,q=first+(h-first)*t
   let len=(.34+2.56*(1-t)**.78)*s*(.8+r()*.45),w=(far?1.62:simple?1.09:.79)*len
   let rise=len*(t*.56-.31+r()*.47)
   let c=(snow&&i%4?C(0xe4f2fc):pine.clone()).multiplyScalar(.84+t*.74+r()*.45)
   spruce.add(x,y+q,z,a,w,rise,len,c,(r()-.5)*1.08)
   if(!far&&i%3===0&&!simple){
    b.rod([x,y+q-.03,z],[x+len*.78*Math.sin(a),y+q+rise*.8,z+len*.78*Math.cos(a)],.071*s,wood,'cone')
    spruce.add(x,y+q,z,a,.73*len,rise+.21*s,len*.91,c,.96)
   }
  }
  for(let j=0;j<3;j++)spruce.add(x,y+h-1.7*s,z,j*2.1,1.15*s,2.29*s,.19*s,snow?0xe7edea:0x467855)
 }
 for(let {x,z,s,r:radius,rock} of world.objects){
  let y=H(x,z)
  if(!rock)tree(x,z,s)
  else{
   b.add('oval',x,y+.445*s,z,radius,1.24*s,radius,0x797975,r()*6,.26)
   b.add('gem',x,y+1.27*s,z,radius*.795,.426*s,radius*.82,snow?0xf7ffff:0x688043,r(),.27)
   for(let j=0;j<6;j++){
    let a=j*1.11
    b.add('gem',x+Math.sin(a)*radius,y+.09*s,z+Math.cos(a)*radius,.47*s,.31*s,.59*s,j%2?0x666562:0x858677,a,.29)
   }
  }
  if(!snow)for(let i=0;i<4;i++){
   let a=i*1.58,u=x+Math.sin(a)*s,v=z+Math.cos(a)*s
   for(let j=0;j<7;j++)plants.add(u,H(u,v)-.04,v,j*.897,.3,.23+.49*r(),r()*.69+.29,r()<.4?0xb2b943:0x497b32,.21)
  }
 }
 let trunks=log.mesh(new T.MeshLambertMaterial({map:surface(512,bark),vertexColors:true}))
 trunks.material.map.wrapT=T.RepeatWrapping
 trunks.geometry.setAttribute('uv',new T.Float32BufferAttribute(barkUV,2))
 effect(scene,trunks.material,true,0);addTerrain(scene,trunks)
 for(let i=0;i<186;i++){
  let a=i*2.4,d=54+r()*15
  tree(Math.sin(a)*d,Math.cos(a)*d,.88+r()*1.25,true)
 }
 let solid=b.mesh(new T.MeshLambertMaterial({flatShading:true,vertexColors:true}))
 effect(scene,solid.material,true,0);addTerrain(scene,solid)
 spruce.mesh(scene,surface(512,needles),!simple,true,.07)
 broad.mesh(scene,surface(512,leaves),!simple,true,.14)
 plants.mesh(scene,surface(256,frond),false,false,.044)
 b=new Batch()
 for(let i=0;i<48;i++){
  let a=i*TAU/48,d=76+r()*13,h=12+r()*27
  b.add('gem',Math.sin(a)*d,-5,Math.cos(a)*d,18,h,21,snow?0x9eb1b8:0x456561,a,.38)
 }
 for(let i=0;i<88;i++){
  let a=i*TAU/88,x=49.6*Math.sin(a),z=49.6*Math.cos(a)
  b.add('prism',x,H(x,z)+.48,z,.12,1.3,.12,0x5c3c28)
  b.add('pole',x,H(x,z)+.96,z,.121,.16,.121,0xffc056)
  for(let h of [.39,.8]){
   let u=a+TAU/88,X=49.6*Math.sin(u),Z=49.6*Math.cos(u)
   b.rod([x,H(x,z)+h,z],[X,H(X,Z)+h,Z],.07,0x79533c,'pole')
  }
 }
 let outer=b.mesh();outer.castShadow=false;scene.add(outer)
 b=new Batch()
 const uv=[]
 for(let i=0;i<(simple?4300:12800);i++){
  let a=r()*TAU,d=Math.sqrt(r())*50,x=Math.sin(a)*d,z=Math.cos(a)*d,y=H(x,z)-.035
  if(path(x,z)<1.42+r()*.48)continue
  let h=(.11+r()*.28)*(.93+.33*Math.sin(x*.91+z*.52)),c=C(snow?0xa6b2ae:red?0xdb8532:r()<.61?0x7c9d39:0xb9c551)
  if(!snow||i%4===0)for(let j=0;j<(simple?6:10);j++){
   let u=x+r()*.59-.295,v=z+r()*.59-.295,l=h*(.5+.71*r()),q=b.p.length/3,w=.014+r()*.024
   let a=r()*TAU,dx=Math.cos(a)*w,dz=Math.sin(a)*w
   b.p.push(u-dx,y,v-dz,u+dx,y,v+dz,u-dz*4,y+l,v+dx*4)
   b.i.push(q,q+1,q+2);uv.push(0,0,1,0,.5,1)
   b.c.push(c.r*.31,c.g*.29,c.b*.24,c.r*.38,c.g*.36,c.b*.24,c.r*1.39,c.g*1.36,c.b*.97)
  }
  if(i%17===0&&!snow){
   let k=b.p.length/3
   b.add('gem',x,y+h*.8,z,.055,.046,.055,r()>.56?0xffc225:0xfff4bf)
   while(k++<b.p.length/3)uv.push(.5,1)
  }
  if(i%10===0){
   let k=b.p.length/3
   b.add('gem',x,y,z,.12,.12,.18,0x8d8062,a)
   while(k++<b.p.length/3)uv.push(.5,0)
  }
 }
 let grass=b.mesh(new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide}))
 grass.geometry.setAttribute('uv',new T.Float32BufferAttribute(uv,2))
 grass.castShadow=false;effect(scene,grass.material,false,.052);addTerrain(scene,grass)
 b=new Batch()
 for(let j=0;j<49;j++){
  let a=j*2.4,d=r()*.57
  b.add('oval',Math.sin(a)*d,.26+r()*.28,Math.cos(a)*d,.105,.066,.219,j%2?0x376b2a:0x70993b,a,.61)
 }
 for(let j=0;j<21;j++)b.add('oval',Math.sin(j*2.4)*.49,.54+Math.sin(j)*.152,Math.cos(j*2.4)*.49,.084,.09,.084,j%2?0xfa2613:0xd32014)
 let shrub=b.mesh()
 return world.fruit.map(({x,z})=>{let p=shrub.clone();p.position.set(x,H(x,z),z);scene.add(p);return p})
}
