import * as T from './three.module.min.js'
import {Batch} from './models.mjs'
const ash=0x122032,blue=0x244861,coal=0x081024,ice=0x9affff,pale=0xdbedd7
const mist=new T.MeshStandardMaterial({vertexColors:true,roughness:.83,emissive:0x040c17,flatShading:true})
const shine=new T.MeshBasicMaterial({vertexColors:true})
// Avoid filling a first-person view with the inside of a passing arm or crown.
function nearFade(material){
 material.onBeforeCompile=shader=>{
  shader.fragmentShader=shader.fragmentShader.replace('#include <clipping_planes_fragment>',`
   #include <clipping_planes_fragment>
   float coverage = smoothstep(.38, 1.06, 1.0/gl_FragCoord.w);
   if (coverage < fract(dot(floor(gl_FragCoord.xy),vec2(.75488,.56984)))) discard;
  `)
 }
 return material
}
nearFade(mist);nearFade(shine)
const translucent=[mist,shine].map(mat=>{
 const ghost=mat.clone()
 ghost.transparent=true;ghost.opacity=mat===shine?.69:.39
 return nearFade(ghost)
})
const bank=new Map()
function form(part,s){
 const key=part+s
 if(bank.has(key))return bank.get(key).clone()
 const group=new T.Group(),b=new Batch(),glow=new Batch()
 if(part==='chest'){
  b.add('oval',0,.23,0,.365,.505,.27,ash)
  b.add('prism',0,.545,.014,.496,.709,.39,blue,0,0,Math.PI)
  b.add('oval',0,.796,.015,.68,.456,.398,coal)
  b.add('oval',0,.902,.097,.421,.412,.383,ash)
  for(let a of [-1,1]){
   for(let i=0;i<6;i++){
    const y=1.07-i*.121,w=.45-i*.045
    b.rod([a*.088,y,.362],[a*(w+.08),y-.29,.292],.126,i%2?blue:ash,'cone')
    glow.rod([a*.054,y-.08,.391-i*.013],[a*w,y-.213,.323-i*.017],.017,0x5df1ff,'cone')
    b.rod([a*.05,y-.09,-.302],[a*w,y-.195,-.26],.056,0x84939c,'cone')
   }
   for(let i=0;i<7;i++){
    const x=a*(.266+i*.075),y=1.07-i*.023
    b.rod([x,y,.08],[x+a*(.113+i*.022),y-.37+i*.052,.44],.156,i%2?ash:blue,'cone')
    b.rod([x*.91,y-.02,.056],[x*1.29,y+.22+i*.015,.12+i*.038],.093,i%2?blue:coal,'cone')
   }
   b.rod([a*.17,.32,.126],[a*.44,-.51,.33],.18,ash,'cone')
  }
  for(let i=0;i<7;i++){
   glow.add('gem',0,1.18-i*.145,.444-i*.021,.051,.091,.033,i===0?0xf2ffff:0x6afcf6)
  }
 }
 if(part==='head'){
  b.add('oval',0,.133,.021,.326,.34,.342,ash)
  b.add('oval',0,.102,-.186,.256,.296,.219,pale)
  b.add('prism',0,-.095,-.302,.13,.36,.154,pale,0,-.49,Math.PI)
  b.add('oval',0,-.217,-.416,.091,.067,.102,coal)
  for(let a of [-1,1]){
   b.add('oval',a*.13,.117,-.355,.121,.102,.07,coal,0,0,a*.35)
   glow.add('gem',a*.13,.11,-.417,.069,.031,.024,0x8bffff,0,0,a*.36)
   b.rod([a*.167,.086,.043],[a*.515,.356,.344],.098,blue,'cone')
   b.rod([a*.145,-.052,-.222],[a*.122,-.365,-.38],.053,0xe9ffff,'cone')
   let stem=[a*.176,.31,-.055]
   for(let k=1;k<=7;k++){
    const x=.19+k*.125+.088*Math.sin(k*.74),y=.307+k*.082+.206*(k/7)**3,z=-.062+.043*k
    const tip=[a*x,y,z]
    b.rod(stem,tip,.087-k*.008,k<3?blue:0x77a8a8)
    if(k>1){
     const tine=[a*(x+.067),y+.23+.12*Math.cos(k*1.6),z+.065]
     b.rod(tip,tine,.047,0x75acbc)
     glow.rod(tine,[a*(x+.018),tine[1]+.185,z+.02],.031,ice,'cone')
    }
    stem=tip
   }
   glow.rod(stem,[a*1.24,1.34,.21],.034,ice,'cone')
  }
  glow.add('gem',0,.284,-.367,.042,.093,.04,0x0df9ff)
 }
 if(part==='arm'){
  b.add('oval',0,0,0,.228,.265,.249,blue)
  b.rod([0,.015,0],[s*.23,-.719,.176],.177,ash)
  b.rod([s*.021,-.117,.05],[s*.395,-.56,.427],.145,coal,'cone')
  glow.rod([s*.108,-.146,.168],[s*.327,-.635,.23],.029,ice,'cone')
 }
 if(part==='claw'){
  b.add('oval',0,0,0,.128,.174,.143,coal)
  b.rod([0,0,0],[s*.085,-.63,-.305],.143,blue)
  b.add('oval',s*.068,-.654,-.322,.147,.18,.149,ash)
  for(let i=0;i<4;i++){
   let x=s*(i*.061-.036)
   b.rod([x,-.699,-.342],[x,-.969,-.41],.045,0x97b1b7,'cone')
   glow.rod([x,-.57,-.203],[x,-.747,-.259],.012,0x60fff1)
  }
 }
 if(part==='thigh'){
  b.add('oval',0,-.209,-.06,.202,.364,.217,ash,0,.3)
  b.rod([0,-.07,0],[s*.045,-.617,-.192],.158,blue)
 }
 if(part==='shin'){
  b.rod([0,0,0],[0,-.346,.225],.121,ash)
  b.rod([0,-.346,.225],[0,-.592,.076],.092,coal)
  b.add('oval',0,-.599,-.014,.123,.094,.21,ash)
  glow.rod([s*.06,-.066,.11],[s*.05,-.34,.298],.019,0x79f2fa,'cone')
 }
 group.add(b.mesh(mist))
 if(glow.p.length){const m=glow.mesh(shine);m.castShadow=false;group.add(m)}
 bank.set(key,group);return group.clone()
}
export function spirit(){
 const root=new T.Group(),chest=form('chest',0),head=form('head',0)
 root.add(chest);chest.add(head);head.position.set(0,1.116,-.23)
 const limbs=[]
 for(let s of [-1,1]){
  const arm=form('arm',s),claw=form('claw',s),thigh=form('thigh',s),shin=form('shin',s)
  arm.position.set(s*.595,.847,.01);claw.position.set(s*.23,-.705,.176)
  thigh.position.set(s*.21,0,0);shin.position.set(s*.045,-.6,-.19)
  chest.add(arm,thigh);arm.add(claw);thigh.add(shin);limbs.push({arm,claw,thigh,shin,s})
 }
 const pieces=[]
 chest.traverse(o=>{if(o.isMesh)pieces.push([o,o.material,o.material===mist?translucent[0]:translucent[1]])})
 let fading=false
 root.userData.ghost=active=>{
  if(fading===active)return
  fading=active
  for(const [mesh,solid,ghost] of pieces)mesh.material=active?ghost:solid
 }
 let t=0,phase=0
 const wave=new T.Mesh(new T.RingGeometry(.92,1,44),new T.MeshBasicMaterial({side:T.DoubleSide,color:ice,transparent:true,depthWrite:false}))
 wave.rotation.x=-Math.PI/2;wave.position.y=.14;root.add(wave)
 const slashes=new T.Group()
 const slashMat=new T.MeshBasicMaterial({color:0xa1fffb,transparent:true,side:T.DoubleSide,depthWrite:false,blending:T.AdditiveBlending})
 nearFade(slashMat)
 const slashGeo=new T.RingGeometry(1.82,1.862,36,1,-2.2,1.32)
 for(let i=0;i<3;i++){
  const arc=new T.Mesh(slashGeo,slashMat)
  arc.position.y=1.35+i*.135;arc.rotation.x=Math.PI/2;slashes.add(arc)
 }
 root.add(slashes)
 root.userData.cleanup=()=>{wave.geometry.dispose();wave.material.dispose();slashGeo.dispose();slashMat.dispose()}
 root.userData.animate=(speed,eat,jump,dt,id,map,near,age=2,swing=0)=>{
  t+=dt;phase+=dt*(1.6+Math.min(speed,9)*1.84)
  const rising=1-T.MathUtils.smoothstep(age,0,.78)
  const stride=Math.min(speed/5,1),dash=speed>10?1:0
  const breath=Math.sin(2.5*t+id)
  const elapsed=.58-swing
  const wind=T.MathUtils.smoothstep(elapsed,0,.12)*(1-T.MathUtils.smoothstep(elapsed,.12,.20))
  const swipe=T.MathUtils.smoothstep(elapsed,.105,.22)*(1-T.MathUtils.smoothstep(elapsed,.25,.58))
  slashes.visible=elapsed>.105&&elapsed<.415
  if(slashes.visible){
   const k=(elapsed-.105)/.31
   slashes.rotation.set(.14,(k-.5)*1.88,-.28)
   slashes.position.y=.36-.54*k+jump
   slashMat.opacity=Math.sin(k*Math.PI)*.86
  }
  wave.visible=age<1
  if(wave.visible){wave.scale.setScalar(.29+age*3.7);wave.material.opacity=(1-age)*.94}
  chest.position.y=1.27+jump+.032*breath+Math.abs(Math.sin(phase))*.072*stride-rising*.43
  chest.rotation.set(-.165-.28*stride-.33*dash-.97*rising-.34*swipe,.58*wind-.71*swipe+.121*stride*Math.cos(phase),.055*stride*Math.sin(phase))
  head.rotation.set(.122+.25*stride+.075*breath+.65*rising,.18*Math.sin(t*1.75+id),.046*breath)
  for(let {arm,claw,thigh,shin,s} of limbs){
   const swing=s*Math.sin(phase)*stride
   arm.rotation.set(-.106-.69*swing-.91*dash+.78*rising,0,s*(.105+.046*breath+.99*rising+.36*dash))
   claw.rotation.x=.19+Math.max(0,swing)*.52
   if(s>0){
    arm.rotation.x+=.5*wind+1.38*swipe
    arm.rotation.z+=1.37*wind-.59*swipe
    arm.rotation.y+=.64*swipe
    claw.rotation.x+=.58*wind+.36*swipe
   }else arm.rotation.x-=.72*swipe
   thigh.rotation.x=.09+.81*swing+.24*stride+.8*rising+jump*.42
   shin.rotation.x=-.1-.69*Math.max(0,-s*Math.cos(phase))*stride-rising*.83-jump*.39
  }
 }
 return root
}
