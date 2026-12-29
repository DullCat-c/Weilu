export const maps=['暮金松谷','霜白山麓','红枫密林']
export function random(seed) {
 return ()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
}
export const dist=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z)
export const clamp=(v,a,b)=>Math.min(b,Math.max(a,v))
export const bearing=(a,b)=>Math.atan2(b.x-a.x,a.z-b.z)
export const delta=a=>Math.atan2(Math.sin(a),Math.cos(a))
export const radius=49
export function ground(x,z,m){
 return (1+.28*m)*(Math.sin(x*.13)*Math.cos(z*.11)*1.12+Math.sin(z*.21+x*.09)*.39+Math.sin(.27*x-.15*z)*.18)
}
export function forest(m){
 const rand=random(71492+m*3296), objects=[],fruit=[]
 const point=r=>{let a=rand()*Math.PI*2,d=Math.sqrt(rand())*r;return {x:Math.cos(a)*d,z:Math.sin(a)*d}}
 for(let i=0;i<245+55*m;i++){
  let p=point(49),rock=rand()<.24,s=.75+rand()*.8
  let r=rock?1.24*s:.41*s
  if(Math.hypot(p.x,p.z)<7||objects.some(o=>dist(o,p)<o.r+r+1.3)) continue
  objects.push({...p,r,s,rock,h:rock?1.6*s:9*s})
 }
 for(let i=0;i<320&&fruit.length<36;i++){
  let p=point(46)
  if(!objects.some(o=>dist(p,o)<o.r+1)&&!fruit.some(o=>dist(p,o)<6))fruit.push(p)
 }
 return {objects,fruit}
}
export function walk(p,dx,dz,objects,padding=.46){
 let x=p.x+dx,z=p.z+dz
 for(let o of objects){
  let r=o.r+padding
  if(Math.abs(x-o.x)>r||Math.abs(z-o.z)>r)continue
  let d=Math.hypot(x-o.x,z-o.z)||.00001
  if(d<r){x=o.x+(x-o.x)*r/d;z=o.z+(z-o.z)*r/d}
 }
 let f=Math.min(1,radius/(Math.hypot(x,z)||1))
 p.x=x*f;p.z=z*f
}
export function visible(a,b,world,m){
 let d=dist(a,b),dx=(b.x-a.x)/d,dz=(b.z-a.z)/d
 let h=ground(a.x,a.z,m)+1.7,g=ground(b.x,b.z,m)+1.18
 for(let o of world.objects){
  let t=(o.x-a.x)*dx+(o.z-a.z)*dz
  if(t>0&&t<d&&Math.abs((o.x-a.x)*dz-(o.z-a.z)*dx)<o.r&&ground(o.x,o.z,m)+o.h>h+(g-h)*t/d)return false
 }
 for(let i=2;i<d;i+=2)if(ground(a.x+i*dx,a.z+i*dz,m)>h+(g-h)*i/d)return false
 return true
}
