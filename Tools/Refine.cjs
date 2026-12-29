// Refine connected surfaces without welding the eyelids, spots or antler tines.
const fs=require('fs'),path=require('path')
const b=fs.readFileSync(path.join(__dirname,'BaseStag.bin'))
let j=8
const i=()=>{j+=4;return b.readInt32LE(j-4)}
function skip(){const n=i();j+=n}
skip();skip();j+=48
const bones=i()
for(let k=0;k<bones;k++){skip();j+=16}
const nv=i(),nf=i(),header=b.subarray(0,j-8)
const v=Array.from({length:nv},(_,p)=>Array.from({length:15},(_,k)=>b.readFloatLE(j+4*(p*15+k))))
j+=60*nv
const index=Array.from({length:nf},(_,k)=>b.readInt32LE(j+4*k)),out=[],edges=new Map()
const mix=(a,b,t)=>a+(b-a)*t
function mid(k,l){
 const key=Math.min(k,l)*nv+Math.max(k,l)
 if(edges.has(key))return edges.get(key)
 const a=v[k],b=v[l],q=a.map((x,i)=>(x+b[i])*.5)
 const dot=r=>(b[0]-a[0])*r[3]+(b[1]-a[1])*r[4]+(b[2]-a[2])*r[5]
 const da=dot(a),db=dot(b),len=Math.hypot(...q.slice(3,6))
 for(let t=0;t<3;t++){
  q[t]+=Math.min(.006,Math.max(-.006,(db*b[t+3]-da*a[t+3])*.103))
  q[t+3]/=len||1
 }
 edges.set(key,v.length);return v.push(q)-1
}
for(let t=0;t<nf;t+=3){
 const a=index[t],b=index[t+1],c=index[t+2],joint=v[a][11]
 if((joint===0&&a<14*32&&b<14*32&&c<14*32)||[1,2,4,5,7,9,10,12,13,15,16,18,19].includes(joint)){
  const ab=mid(a,b),bc=mid(b,c),ca=mid(c,a)
  out.push(a,ab,ca,ab,b,bc,bc,c,ca,ab,bc,ca)
 }else out.push(a,b,c)
}
const falloff=(...v)=>Math.exp(-v.reduce((a,b)=>a+b*b,0))
for(const q of v){
 const [x,y,z]=q,bone=q[11],u=Math.abs(x)
 function paint(c,t){
  for(let k=0;k<3;k++)q[k+8]=mix(q[k+8],c[k]/255,t)
 }
 if(bone===2){
  const eye=falloff((z-1.166)/.076,(y-1.944)/.049,(u-.148)/.039)
  const brow=falloff((z-1.168)/.106,(y-2.008)/.047,(u-.13)/.055)
  q[0]*=1-.027*eye
  if(q[8]>.77&&y>1.96&&y<2.02&&u>.097){
    q[1]=mix(y,1.975,.28);q[0]*=.968;paint([181,116,72],.39)
  }
  if(q[8]>.36){
   paint([62,31,23],.94*eye)
   paint([234,183,127],.43*brow)
   paint([245,215,166],.65*falloff((z-1.226)/.126,(y-1.863)/.044,(u-.114)/.046))
   paint([74,45,36],.75*falloff(x/.072,(z-1.28)/.29,(y-1.98)/.155))
   paint([252,232,193],.77*falloff((y-1.79)/.048,(z-1.377)/.053))
  }
  if(y<1.87&&z>1.38)q[0]*=1.065
 }
 if(bone===5||bone===7){
  const t=(u-.087)/.384,h=y-(2.016+t*.22)
  const inner=falloff((t-.56)/.303,h/.049)
  if(z>.97-.115*t){q[2]-=.031*inner;paint([116,63,49],inner*.88)}
  paint([65,37,30],Math.max(0,t-.68)*2.4)
 }
 if(bone===1){
  const throat=falloff(x/.123,(z-.93)/.089,(y-1.49)/.24)
  paint([242,205,157],.76*throat)
  paint([118,62,35],.48*falloff((y-1.31)/.17,(z-.62)/.2))
 }
 if(bone>=9){
  const upper=(bone-9)%3===0
  const joint=falloff((y-.568)/.105)
  paint([134,77,49],.88*joint)
  if(!upper&&y>.45){
    const wt=Math.max(0,Math.min(.93,(y-.50)/.122))
    q[13]=1-wt;q[14]=wt
  }
  if(upper){
    q[0]*=1+.071*falloff((y-1.01)/.29)
    paint([160,85,42],.63*falloff((y-1.1)/.235))
  }
 }
 if(bone===6||bone===8){
  const ridge=Math.sin(110*y+12*x+9*z)
  paint([198,151,92],.12*(1+ridge)*falloff((y-2.2)/.24))
 }
}
const words=a=>Buffer.from(new Uint32Array(a).buffer)
fs.writeFileSync(path.join(__dirname,'../Assets/StreamingAssets/Stag.bin'),
 Buffer.concat([header,words([v.length,out.length]),Buffer.from(new Float32Array(v.flat()).buffer),words(out)]))
console.log('Vertices',v.length,'triangles',out.length/3)
