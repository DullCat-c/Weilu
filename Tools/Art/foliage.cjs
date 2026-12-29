const fs=require("fs"),{Reader,dest}=require('./import.cjs')
let parts=[]
for(let [name,tex] of [['fern_02','Fern'],['tree_stump_01','Stump']]){
 let j=JSON.parse(fs.readFileSync(name+'.gltf')), r=Object.create(Reader.prototype)
 r.bin=fs.readFileSync(name+'.bin');r.j=j
 for(let m of j.meshes){
 let q=m.primitives[0],a=q.attributes,v=r.attr(a.POSITION),n=r.attr(a.NORMAL),uv=r.attr(a.TEXCOORD_0),i=r.attr(q.indices),p=[],tris=[],idx=[]
 let weld=new Map()
 for(let k=0;k<v.length;k++){
 let id=v[k].map(x=>Math.round(38*x)).join(' ')+uv[k].map(x=>Math.round(9*x)).join('_')
 if(tex==='Stump'&&weld.has(id)){idx.push(weld.get(id));continue}
 idx.push(p.length);weld.set(id,p.length)
 p.push([...v[k],...n[k],uv[k][0],1-uv[k][1],1,1,1])}
 for(let t=0;t<i.length;t+=3){
 let a=idx[i[t]],b=idx[i[t+1]],c=idx[i[t+2]];if(a!==b&&a!==c&&b!==c)tris.push(a,c,b)}
 parts.push({tex,p,tris})}
}
let p=[],tris=[]
for(let i=0;i<36;i++){
 let u=i/36,a=i*2.399,rad=.48*(1-u*.84),x=Math.cos(a),z=Math.sin(a),y=.1+u*1.22
 for(let j=0;j<2;j++){
 let d=p.length
 for(let t of [0,1])for(let w of [-1,1]){
 let k=(j===0?1:.45)*.23*w*rad
 p.push([t*rad*x-z*k,y+t*(.08+.22*u)+(j===0?0:.21*w*rad),t*rad*z+x*k,x*.4,.82,z*.4,.131+.106*w,.56+.412*t,.72+u*.38,.92+u*.28,.67+u*.25])}
 tris.push(d,d+1,d+3,d+3,d+2,d)
 }}
parts.push({tex:"Pine",p,tris})
let b=Buffer.alloc(9000000),o=0,f=x=>{b.writeFloatLE(x,o);o+=4},u=x=>{b.writeInt32LE(x,o);o+=4},str=x=>{u(x.length);o+=b.write(x,o)}
u(114);u(parts.length)
for(let {tex,p,tris} of parts){
 str(tex);str('Wild/'+tex+'.jpg');u(0);u(0);[0,0,0,0,0,0,1,1,1,1].forEach(f);u(0)
 u(p.length);u(tris.length);p.flat().forEach(f);tris.forEach(u);console.log(tex,p.length,tris.length/3)
}
fs.writeFileSync(dest+'Grove.bin',b.subarray(0,o))
for(let [src,out] of Object.entries({fern_02_Diffuse:'Fern',fern_02_Alpha:'FernAlpha',pine_sapling_medium_twig_diff:'Pine',pine_sapling_medium_twig_alpha:'PineAlpha',tree_stump_01_Diffuse:'Stump',forrest_ground_01_Diffuse:'Humus',forrest_ground_01_nor_gl:'HumusNormal'}))
 fs.copyFileSync(src+'.jpg',dest+out+'.jpg')
