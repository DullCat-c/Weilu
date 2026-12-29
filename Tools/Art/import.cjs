const fs=require('fs'),T=require('three'),{Vector3:V,Quaternion:Q,Matrix4:M}=T
const path=require('path')
const dest=path.resolve(process.env.WILD_ART_OUT||path.join(__dirname,'../../Assets/StreamingAssets/Wild'))+path.sep
process.chdir(path.join(__dirname,'source'))
fs.mkdirSync(dest,{recursive:true})
class Reader {
 constructor(name){
  const b=fs.readFileSync(name+'.glb'),n=b.readUInt32LE(12);this.j=JSON.parse(b.subarray(20,20+n));this.bin=b.subarray(28+n)
 }
 attr(a){let {accessors,bufferViews}=this.j,t=accessors[a],v=bufferViews[t.bufferView],d=this.bin, at=(t.byteOffset||0)+(v.byteOffset||0)
 let ctor=({5121:Uint8Array,5123:Uint16Array,5125:Uint32Array,5126:Float32Array})[t.componentType],width=({VEC2:2,VEC3:3,VEC4:4,MAT4:16,SCALAR:1})[t.type],x=new ctor(d.buffer,at+d.byteOffset,t.count*width)
 if(v.byteStride&&v.byteStride!==width*ctor.BYTES_PER_ELEMENT)throw Error('interleaved')
 return Array.from({length:t.count},(_,k)=>width===1?x[k]:Array.from(x.subarray(k*width,k*width+width)))
 }
}
function rig(name){
 let reader=new Reader(name),{j}=reader,attr=k=>reader.attr(k)
 const s=({stag:.461,rogue:1,zombie2:1.98})[name],world=new M().makeScale(s,s,s)
 const nodes=j.nodes.map((n,i)=>({name:n.name,p:new V().fromArray(n.translation||[0,0,0]),q:new Q().fromArray(n.rotation||[0,0,0,1]).normalize(),s:new V().fromArray(n.scale||[1,1,1]),w:new M()}))
 for(let [i,n] of j.nodes.entries())for(let k of n.children||[])nodes[k].parent=nodes[i]
 function update(){for(let n of nodes)n.w.compose(n.p,n.q,n.s).premultiply(n.parent?.w||world)}
 update()
 for(let n of nodes){n.rest=n.w.clone(); n.rest.decompose(n.p0=new V(),n.q0=new Q(),new V());n.q0.invert()}
 for(const k of j.nodes)if(k.skin!=null){
 let skin=j.skins[k.skin];let inv=attr(skin.inverseBindMatrices)
 for(let h=0;h<skin.joints.length;h++){
 let n=nodes[skin.joints[h]],inverse=new M().fromArray(inv[h]);let mat=nodes[j.nodes.indexOf(k)].w.clone().multiply(inverse.invert());let scale=new V()
 mat.decompose(n.p0,n.q0,scale);n.q0.invert();n.base=scale;
 }}let used=[...new Set(j.skins.flatMap(x=>x.joints))]
 let verts=[],tris=[],uniq=new Map()
 const species=name==='stag'?'deer':name==='rogue'?'seer':'spirit'
 let palette=species==='deer'?[0x504337,0xddc39b,0xaf6740,0x652e1c,0x37201b,0x0c0706]:
 [0x746958,0x584727,0x60615c,0x26342c,0x6e412e,0x293b30,0xc38154,0xe2b461,0xa3a495,0xf1cc8d,0x324839]
 const rgb=c=>[c>>16,(c>>8)&255,c&255].map(x=>x/255)
 const mix=(a,b,t)=>a.map((x,i)=>x+(b[i]-x)*t)
 for(let [i,k] of j.nodes.entries())if(k.skin!=null&&k.name!=='Eyelid'){
 let skin=j.skins[k.skin]
 for(let p of j.meshes[k.mesh].primitives){
 let a=p.attributes, v=attr(a.POSITION),b=attr(a.JOINTS_0),w=attr(a.WEIGHTS_0),idx=attr(p.indices)
 let vi=v.map((x,t)=>{
 let pos=new V(...x).applyMatrix4(nodes[i].rest)
 let weights=b[t].map((h,l)=>[used.indexOf(skin.joints[h]),w[t][l]]).sort((a,b)=>b[1]-a[1])
 let bone=nodes[used[weights[0][0]]].name
 if(species==='spirit'&&/Head|Tongue|Eyelid/.test(bone))return -1
 let key=pos.toArray().map(a=>Math.round(a*100000)).join('/')
 if(uniq.has(key))return uniq.get(key)
 let col=rgb(palette[p.material])
 if(species==='deer'&&p.material===2){
 let d=Math.max(0,Math.min(1,1.55-pos.y))
 col=mix(rgb(0x84452a),rgb(0xd29458),d)
 if(pos.y<.6)col=mix(col,rgb(0x3e231e),(.6-pos.y)*1.35)
 }
 if(species==='spirit'){
 col=mix(rgb(0x19151e),rgb(0x63494b),Math.max(0,Math.min(1,pos.y/2+.15*Math.sin(pos.x*30+pos.y*19))))
 if(/Arm|Thumb|Index|Middle/.test(bone)) col=mix(col,rgb(0x181521),.5)
 }
 uniq.set(key,verts.length);verts.push({pos,col,weights});return verts.length-1})
 for(let k=0;k<idx.length;k+=3){
 let [a,b,c]=idx.slice(k,k+3).map(i=>vi[i])
 if(a>=0&&b>=0&&c>=0)tris.push(a,b,c)}
 }}
 // Loop subdivision on the welded skin, preserving material boundaries by colour interpolation.
 function refine(smooth){
 let edges=new Map(),adj=verts.map(()=>new Set()),result=[],base=verts.length
 function divide(a,b,c){
 let k=Math.min(a,b)*base+Math.max(a,b)
 adj[a].add(b);adj[b].add(a)
 if(edges.has(k)){let e=edges.get(k);e.opp.push(c);return e.i}
 let u=verts[a],v=verts[b],w={}
 for(let [k,val] of [...u.weights,...v.weights])w[k]=(w[k]||0)+val/2
 let i=verts.length;edges.set(k,{i,opp:[c]})
 verts.push({pos:u.pos.clone().lerp(v.pos,.5),col:mix(u.col,v.col,.5),weights:Object.entries(w).map(([k,v])=>[+k,v]).sort((a,b)=>b[1]-a[1]).slice(0,4)})
 return i
 }
 for(let t=0;t<tris.length;t+=3){let [a,b,c]=tris.slice(t,t+3),ab=divide(a,b,c),bc=divide(b,c,a),ca=divide(c,a,b);result.push(a,ab,ca,ab,b,bc,ca,bc,c,ab,bc,ca)}
 let src=verts.map(v=>v.pos.clone())
 for(let {i,opp} of edges.values())if(opp.length===2)verts[i].pos.lerp(src[opp[0]].clone().lerp(src[opp[1]],.5),.25*smooth)
 for(let [i,r] of adj.entries())if(r.size){
 let mean=new V();for(let j of r)mean.add(src[j]);mean.multiplyScalar(1/r.size)
 verts[i].pos.lerp(mean,(r.size===3?.56:.375)*smooth)}
 tris=result
 }
 let buf=Buffer.alloc(24000000),off=0
 let f=x=>{if(!isFinite(x))throw Error('bad');buf.writeFloatLE(x,off);off+=4},u=x=>{buf.writeInt32LE(x,off);off+=4},str=x=>{u(Buffer.byteLength(x));off+=buf.write(x,off)}
 u(220);u(used.length)
 for(let i of used){str(nodes[i].name);nodes[i].p0.toArray().forEach(f)}
 function mesh(){
 u(verts.length);u(tris.length)
 for(let {pos,col,weights} of verts){
 pos.toArray().forEach(f);col.forEach(f)
 let total=weights.reduce((a,x)=>a+x[1],0)
 for(let j=0;j<4;j++){let x=weights[j]||[0,0];u(x[0]);f(x[1]/total)}
 }tris.forEach(u);console.log(species,verts.length,tris.length/3)}
 mesh();refine(species==='deer'?.84:.52);if(species==='deer')refine(.87);mesh()
 let wanted=species==='deer'?['Idle','Walk','Gallop','Eating','Death','Gallop_Jump']:species==='seer'?['Idle_Neutral','Walk','Run','Death']:['Idle','Walk','Run_Arms','Run_Attack','Crawl']
 u(wanted.length)
 for(let key of wanted){
 let clip=j.animations.find(a=>a.name.split('|').at(-1)===key)
 let tracks=clip.channels.map(c=>{
 let samp=clip.samplers[c.sampler],path=c.target.path
 return {o:nodes[c.target.node],path,times:attr(samp.input),vals:attr(samp.output)}})
 let duration=Math.max(...tracks.map(x=>x.times.at(-1))),frames=Math.ceil(30*duration)
 str(key);u(frames);f(duration)
 for(let h=0;h<=frames;h++){
 let t=duration*h/frames
 for(let [i,o] of nodes.entries()){
 let n=j.nodes[i];o.p.fromArray(n.translation||[0,0,0]);o.q.fromArray(n.rotation||[0,0,0,1]);o.s.fromArray(n.scale||[1,1,1])}
 for(let {o,path,times,vals} of tracks){
 let i=times.findIndex(x=>x>t);if(i<0)i=times.length-1;let l=Math.max(0,i-1)
 let t0=times[l],t1=times[i],mix=t0===t1?0:Math.min(1,Math.max(0,(t-t0)/(t1-t0)))
 if(path==='rotation')o.q.fromArray(vals[l]).slerp(new Q().fromArray(vals[i]),mix).normalize()
 else if(path==='translation')o.p.fromArray(vals[l]).lerp(new V(...vals[i]),mix)
 else if(path==='scale')o.s.fromArray(vals[l]).lerp(new V(...vals[i]),mix)}
 update()
 for(let i of used){
 let n=nodes[i],p=new V(),q=new Q(),s=new V();n.w.decompose(p,q,s)
 p.toArray().forEach(f);q.multiply(n.q0).normalize().toArray().forEach(f)
 }
 }
 }
 fs.writeFileSync(dest+species+'.rig',buf.subarray(0,off))

}
if(require.main===module)for(let name of ['stag','rogue','zombie2'])rig(name)
module.exports={Reader,dest}
