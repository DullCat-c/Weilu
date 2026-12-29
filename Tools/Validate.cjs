const fs=require('fs'),path=require('path'),assert=require('assert/strict')
const root=path.join(__dirname,'../Assets/StreamingAssets')
const read=file=>fs.readFileSync(path.join(root,file))
let rig
for(const file of fs.readdirSync(root).filter(f=>f.endsWith('.bin'))){
 const b=read(file)
 let j=0
 const u=()=>{j+=4;return b.readInt32LE(j-4)},num=()=>{j+=4;const f=b.readFloatLE(j-4);if(!Number.isFinite(f))throw Error(file+' invalid number '+j);return f}
 const str=()=>{const n=u();j+=n;return b.toString('utf8',j-n,j)}
 assert.equal(u(),114);const count=u()
 let verts=0,tris=0
 for(let k=0;k<count;k++){
  str()
  const texture=str()
  if(texture)assert.ok(fs.statSync(path.join(root,texture)).size>0)
  u();u();for(let t=0;t<10;t++)num()
  const bones=u(),names=[]
  for(let l=0;l<bones;l++){
   let name=str(),par=u()
   assert.ok(par>=-1&&par<l)
   names.push([name,par,num(),num(),num()])
  }
  if(bones){
   assert.equal(bones,21)
   if(rig)assert.deepEqual(rig,names);else rig=names
  }
  const n=u(),idx=u()
  assert.equal(idx%3,0);verts+=n;tris+=idx/3
  for(let t=0;t<n;t++){
   for(let q=0;q<11;q++)num()
   if(bones){
    const a=num(),b=num(),x=num(),y=num()
    assert.ok([a,b].every(k=>Number.isInteger(k)&&k>=0&&k<bones))
    assert.ok(x>=0&&y>=0&&Math.abs(1-x-y)<.0001)
   }
  }
  for(let t=0;t<idx;t++){let value=u();if(value<0||value>=n)throw Error(file+' bad index')}
 }
 assert.equal(j,b.length)
 console.log(file,count,'parts',verts,'vertices',tris,'triangles')
}
import('../Assets/StreamingAssets/Host/web/forest.mjs').then(({forest})=>{
 for(let map=0;map<3;map++){
  const fromDisk=JSON.parse(read('Map'+map+'.json')),live=forest(map)
  for(let key of ['fruit','objects']){
   assert.equal(live[key].length,fromDisk[key].length)
   live[key].forEach((item,i)=>{
    for(let [name,v] of Object.entries(item)){
     const stored=fromDisk[key][i][name]
     assert.ok(typeof v==='boolean'?v===stored:Math.abs(stored-v)<.00001)
    }
   })
  }
  console.log('Map',map,'matches host')
 }
})
for(const file of ['deer','seer','spirit']){
 const a=read('Wild/'+file+'.rig');let offset=0
 function u(){offset+=4;return a.readInt32LE(offset-4)}
 function f(){offset+=4;let v=a.readFloatLE(offset-4);assert.ok(Number.isFinite(v));return v}
 function str(){let bytes=u();offset+=bytes;return a.toString('utf8',offset-bytes,offset)}
 assert.equal(u(),220)
 let joints=u(),names=[]
 for(let k=0;k<joints;k++){names.push(str());f();f();f()}
 assert.ok(names.includes('Head'))
 let sizes=[]
 for(let lod=0;lod<2;lod++){
  let vertices=u(),indices=u()
  for(let i=0;i<vertices;i++){
   for(let n=0;n<6;n++)f()
   let total=0
   for(let n=0;n<4;n++){let j=u();assert.ok(j>=0&&j<joints);total+=f()}
   assert.ok(Math.abs(total-1)<.0001)
  }
  for(let i=0;i<indices;i++){let x=u();assert.ok(x>=0&&x<vertices)}
  sizes.push(indices/3)
 }
 let count=u(),tracks=[]
 for(let i=0;i<count;i++){
  tracks.push(str());let n=u();assert.ok(f()>0)
  for(let j=0;j<(n+1)*joints;j++){
   f();f();f()
   assert.ok(Math.abs(Math.hypot(f(),f(),f(),f())-1)<.001)
  }
 }
 assert.equal(offset,a.length)
 const shape=read('Wild/'+file+'.form')
 let pos=0
 const int=()=>{pos+=4;return shape.readInt32LE(pos-4)}
 const num=()=>{pos+=4;let v=shape.readFloatLE(pos-4);assert.ok(Number.isFinite(v));return v}
 assert.equal(int(),230);assert.equal(int(),joints)
 let visible=[]
 for(let lod=0;lod<2;lod++){
  let n=int(),nt=int()
  assert.ok(n>0&&n<65535&&nt>0&&nt%3===0)
  let surface=new Set()
  for(let i=0;i<n;i++){
   for(let v=0;v<6;v++)num()
   surface.add(num());let total=0
   for(let k=0;k<4;k++){
    let index=int(),w=num();assert.ok(w>=0&&index>=0&&index<joints);total+=w
   }
   assert.ok(Math.abs(total-1)<1e-4)
  }
  for(let j=0;j<nt;j++){let v=int();assert.ok(v>=0&&v<n)}
  assert.ok(surface.has(file==='deer'?1:file==='seer'?4:3))
  visible.push(nt/3)
 }
 assert.equal(pos,shape.length);assert.ok(visible[0]<visible[1])
 console.log(file,visible,'visible triangles, both LODs OK')
 console.log(file,joints,'joints',sizes,'tris',tracks.join(','))
}
