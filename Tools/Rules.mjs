import {Match,options} from '../Assets/StreamingAssets/Host/match.mjs'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
const setup=()=>{
 const g=new Match([{id:'h',name:'hunter'},{id:'d',name:'doe'}],options({role:'seer'}),0,()=>{})
 g.units=g.units.filter(x=>x.name)
 g.world.objects=[]
 g.phase='day';g.time=90
 const d=g.left()[0],l=g.lead
 Object.assign(d,{x:0,z:1.8,a:0})
 const tick=n=>{for(let i=0;i<n;i++)g.tick(1/30)}
 const hit=()=>{g.input('d',{use:true,yaw:0});tick(7)}
 return {g,l,d,tick,hit}
}
{
 const {g,d,tick,hit}=setup()
 g.dark()
 assert.equal(d.kind,'spirit')
 hit();tick(100);assert.equal(g.health,100)
 tick(60);assert.equal(g.phase,'night')
 d.z=2.64;g.input('d',{use:true,yaw:Math.PI});g.input('h',{z:1});tick(7)
 assert.ok(Math.abs(d.z-g.lead.z)>2.65);assert.equal(g.health,0);assert.equal(g.win,'spirit');assert.equal(g.phase,'over')
 console.log("protection, automatic turn, moving target, lethal first swing OK")
}
for(const mode of ['time','gate','tree','range','dash']){
 const {g,l,d,tick,hit}=setup()
 g.dark();g.time=28
 if(mode==='time')g.time=.01
 if(mode==='gate')Object.assign(l,g.gate)
 if(mode==='tree')g.world.objects=[{x:0,z:.9,r:.3,h:6}]
 if(mode==='range')d.z=4
 if(mode==='dash')g.input('d',{call:true})
 if(mode==='dash'||mode==='time')tick(7);else hit()
 assert.equal(d.wait,0)
 assert.equal(g.health,100)
 assert.equal(g.win,['gate','time'].includes(mode)?'seer':undefined)
 console.log(mode,'OK')
}
for(const type of ['body','tree','motion','distance','empty','invalid']){
 const {g,l,d,tick}=setup()
 d.z=-6;tick(3)
 if(type==='tree')g.world.objects=[{x:0,z:-3,r:.4,s:1,h:7}]
 if(type==='motion')d.x=2.25
 const aim=[0,1.7,0,g.units.indexOf(d),6]
 if(type==='invalid')aim[3]=999
 if(type==='empty')aim[3]=-1
 if(type==='distance'){d.z=-32;aim[4]=32}
 g.input('h',{hold:true});g.input('h',{release:true,aim})
 assert.equal(g.spark.type,['body','motion'].includes(type)?'catch':type==='tree'?'block':'fade')
 console.log(type,g.spark.type)
}
{
 const {g,d,tick}=setup()
 const messages=[]
 g.notify=(msg,sound)=>messages.push({msg,sound})
 const wild={...d,name:undefined,z:-5,id:'wild'}
 g.units.push(wild)
 g.input('h',{hold:true});g.input('h',{release:true,aim:[0,1.7,0,2,5]})
 assert.equal(messages[0].sound,'wrong');assert.doesNotMatch(messages[0].msg,/\d/)
 assert.equal(wild.kind,'out');assert.equal(g.focus,73);assert.equal(g.phase,'day')
 assert.equal(g.left().length,1);tick(34);assert.equal(g.frame().units[2][3],'out')
 g.input('h',{hold:true});g.input('h',{release:true,aim:[0,1.7,0,2,5]})
 assert.equal(g.spark.type,'fade')
 console.log("wild deer dies, no second hit, focus penalty retained")
}
{
 const {g,d}=setup()
 const second={...d,name:'other',id:'other',z:7}
 g.units.push(second);d.z=-5
 g.input('h',{hold:true});g.input('h',{release:true,aim:[0,1.7,0,g.units.indexOf(d),5]})
 assert.equal(d.kind,'out');assert.equal(g.left().length,1);assert.equal(g.phase,'day')
 g.dark();assert.equal(d.kind,'out');assert.equal(second.kind,'spirit')
 console.log("eliminated deer stays out at night")
}
{
 const {g,d,tick}=setup()
 const wild={x:d.x+2,z:d.z,a:1,turn:1,goal:0,think:4}
 g.units.push(wild)
 g.input('d',{call:true,yaw:Math.PI/2,eat:true})
 assert.deepEqual([wild.turn,wild.goal,wild.think],[1,0,4])
 g.units.pop()
 tick(8)
 assert.equal(d.speed,16); assert.equal(d.eat,false); assert.equal(d.noise,0)
 const remaining=d.burst
 g.input('d',{call:true,yaw:Math.PI/2})
 assert.equal(d.burst,remaining)
 tick(20);assert.ok(d.x>11&&d.x<12.2);assert.equal(d.speed,0)
 g.dark();assert.equal(d.call,0);assert.equal(d.burst,0)
 console.log('day jet speed, direction, cooldown, no herd panic, night reset OK')
}
{
 const {g,d,tick}=setup()
 const bites=[]
 g.notify=(msg,sound,id,point)=>{if(sound==='eat')bites.push({id,point})}
 const eat=()=>g.input('d',{eat:true})
 g.world.fruit=[{x:8,z:0}];g.berries=[0]
 const wild={...d,x:8,z:0,name:undefined,id:'wild',ai:true,grazing:true,goal:0,think:20}
 g.units.push(wild)
 eat();tick(4)
 assert.ok(d.eat&&wild.eat);assert.equal(bites.length,0)
 assert.equal(g.frame().fruit,'1')
 d.x=8;d.z=0
 g.input('d',{eat:true,z:1});tick(2)
 assert.equal(bites.length,0)
 for(let i=0;i<21;i++){eat();tick(3)}
 assert.equal(bites.length,1);assert.equal(bites[0].id,'d')
 assert.deepEqual(bites[0].point,{x:8,z:-.13})
 assert.equal(g.frame().fruit,'0')
 tick(700);assert.equal(g.frame().fruit,'1')
 eat();tick(2);assert.equal(bites.length,2)
 g.dark();g.berries[0]=0;eat();tick(2);assert.equal(bites.length,2)
 console.log("silent grazing, empty bush, movement, held E, respawn and night OK")
}
{
 const wav=readFileSync(new URL('../Assets/StreamingAssets/Host/web/bite.wav',import.meta.url))
 assert.equal(wav.toString('ascii',0,4),'RIFF')
 assert.equal(wav.toString('ascii',8,16),'WAVEfmt ')
 assert.equal(wav.toString('ascii',36,40),'data')
 assert.equal(wav.readUInt32LE(40),wav.length-44)
 assert.deepEqual([20,22,34].map(i=>wav.readUInt16LE(i)),[1,1,16])
 assert.equal(wav.readUInt32LE(24),44100)
 assert.ok(wav.length>88244&&wav.length<264644)
 console.log("berry sound PCM16, 44.1 kHz, mono OK")
}
{
 // A tap shorter than a 30 Hz tick still consumes once, even at the hunger boundary.
 const {g,d,tick}=setup(),events=[]
 g.notify=(_,sound)=>events.push(sound)
 g.world.fruit=[{x:d.x,z:d.z}];g.berries=[0]
 tick(539);assert.equal(events.length,0)
 g.input('d',{eat:true});g.input('d',{eat:false});tick(1)
 assert.deepEqual(events,['eat']);assert.equal(d.food,100);assert.equal(g.frame().fruit,'0')
 tick(719);assert.equal(d.noise,0);tick(1);assert.ok(d.noise>0)
 assert.deepEqual(events,['eat'])
 console.log("E tap succeeds in one tick and beats hunger, full belly lasts 24s")
}
for(const sprint of [false,true]){
 const {g,d,tick}=setup()
 let times=[]
 g.play=(_,cue)=>{if(cue.sound==='stomach'){times.push(g.age);assert.equal(cue.range,16)}}
 for(let i=0;i<35*30;i++){g.input('d',{run:sprint,z:sprint?1:0,yaw:Math.PI*Math.floor(i/60)});tick(1)}
 assert.equal(times.length,2);assert.ok(Math.abs(times[0]-18)<.001);assert.ok(Math.abs(times[1]-23)<.05)
 assert.equal(d.kind,'out');assert.equal(g.win,'seer');assert.ok(Math.abs(g.age-28)<.001)
 console.log("first hunger",sprint?"shift":"idle",times[0].toFixed(2),"seconds")
}
{
 const {g,l,tick}=setup(),sounds=[]
 g.play=(u,c)=>sounds.push(c)
 g.input('d',{call:true});g.input('d',{call:true})
 assert.equal(sounds.length,1);assert.equal(sounds.pop().sound,'jet')
 for(let i=0;i<3;i++){g.input('h',{z:1});tick(10)}
 assert.ok(sounds.length>=2);assert.ok(sounds.every(v=>v.sound==='step'&&v.range===22))
 sounds.length=0
 g.input('h',{jump:true,z:1,run:true});tick(14);assert.equal(sounds.length,0)
 g.input('h',{z:1,run:true});tick(6);assert.equal(sounds.length,1);assert.ok(sounds[0].landed)
 g.input('h',{z:1,run:true});tick(12);assert.equal(sounds.at(-1).range,22)
 l.x=0;l.z=-49;sounds.length=0
 g.input('h',{z:1,run:true});tick(12);assert.equal(sounds.length,0)
 l.z=0;g.input('h',{hold:true,z:1});tick(15);g.input('h',{z:1});tick(9)
 assert.ok(sounds.length>=1);assert.equal(sounds[0].range,13)
 console.log("one jet per use, walking, drawing, Shift ignored, jump, landing, blocked movement OK")
}
{
 const g=new Match([{id:'h',name:'hunter'},{id:'d',name:'doe'}],options({role:'seer',count:48,day:120}),0,()=>{})
 g.phase='day';g.time=90
 for(let i=0;i<1200;i++){
   g.left()[0].food=100
   g.tick(1/30)
   for(const u of g.units)if(!u.name)assert.ok(u.speed<=1.95&&!u.burst)
 }
 g.input('d',{run:true,z:1});g.tick(1/30);assert.equal(g.left()[0].speed,1.95)
 console.log("48 ordinary deer capped at a walk for 40s, disguised deer capped too")
}
{
 const wav=readFileSync(new URL('../Assets/StreamingAssets/Host/web/trail.wav',import.meta.url))
 assert.equal(wav.readUInt32LE(24),24000);assert.equal(wav.length,44+24000*2*13)
 const ids=new Set()
 for(let i=0;i<25;i++){
  const a=wav.subarray(44+i*24000,44+(i+1)*24000)
  assert.ok(a.some(v=>v));ids.add(a.toString('base64'))
 }
 assert.equal(ids.size,25)
 console.log("24 unique boot samples and jet OK")
}
{
 const {g,d,l,tick,hit}=setup()
 const events=[]
 g.notify=(_,sound)=>events.push(sound)
 g.dark();g.time=28
 const z=d.z
 g.input('h',{use:true});tick(3)
 assert.equal(d.z,z);assert.equal(l.wait,0)
 assert.equal('flare' in g.frame(),false)
 assert.deepEqual(events,['night'])
 hit();assert.equal(g.win,'spirit');assert.equal(g.health,0)
 console.log('hunter secondary input has no effect on spirit or lethal strike')
}
for(const walkAway of [false,true]){
 const {g,d,tick}=setup()
 const events=[]
 g.notify=(_,sound)=>events.push(sound)
 g.world.fruit=[{x:d.x,z:d.z}];g.berries=[0]
 g.input('d',{eat:true});g.input('d',{eat:false})
 tick(1);assert.equal(d.food,100)
 const eating=()=>g.frame().units[g.units.indexOf(d)][5]
 assert.equal(eating(),1)
 // The visual tail must not be treated as an input, even if fruit reappears.
 g.berries[0]=0
 if(walkAway)g.input('d',{z:1})
 for(let n=0;n<42;n++){tick(1);assert.equal(eating(),walkAway?0:1)}
 if(walkAway)assert.ok(d.z<1.7)
 tick(20);assert.equal(eating(),0)
 assert.deepEqual(events,['eat']);assert.equal(g.frame().fruit,'1')
 console.log('single tap',walkAway?'walk immediately':'animation spans snapshots','one bite only')
}
for(const role of ['seer','deer'])for(const count of [1,3,6,9]){
 const g=new Match([{id:'me',name:'Test'}],options({role,decoys:count}),0,()=>{})
 assert.equal(g.left().length,count);assert.equal(g.players.length,count+1)
 assert.equal(g.seer==='me',role==='seer')
}
assert.equal(options({decoys:0}).decoys,1)
assert.equal(options({decoys:100}).decoys,9)
assert.equal(options({decoys:1.3}).decoys,3)
console.log('solo hunter or deer, decoys 1 to 9, invalid settings OK')
for(const mode of ['death','eat','night']){
 const {g,d,tick}=setup()
 g.world.fruit=[{x:d.x,z:d.z}];g.berries=[0]
 tick(540);assert.equal(g.stats('d')[4],10)
 tick(299);assert.equal(d.kind,'deer');assert.ok(g.stats('d')[4]>0)
 if(mode==='eat')g.input('d',{eat:true})
 if(mode==='night')g.dark()
 tick(1)
 assert.equal(g.stats('d')[4],0)
 assert.equal(d.kind,mode==='death'?'out':mode==='night'?'spirit':'deer')
 if(mode==='eat'){assert.equal(d.food,100);assert.ok(d.chew);assert.equal(d.noise,0)}
}
{
 const g=new Match(['h','a','b'].map(id=>({id,name:id})),options({role:'seer'}),0,()=>{})
 g.phase='day';g.time=90
 const [a,b]=g.left()
 a.food=0
 for(let i=0;i<301;i++)g.tick(1/30)
 assert.equal(a.kind,'out');assert.equal(g.left().length,1);assert.equal(g.phase,'day')
 g.dark();assert.equal(a.kind,'out');assert.equal(b.kind,'spirit')
}
console.log("starve at 10s, last-tick bite, transformation and surviving teammates OK")
for(const run of [true,false]){
 const {g,d,l,tick}=setup()
 for(const night of [false,true]){
  if(night)g.dark()
  for(const id of ['h','d'])g.input(id,{run,z:1})
  tick(2);assert.equal(l.speed,4.35);assert.equal(d.speed,night?6.55:1.95)
 }
}
{
 const {g,d,tick}=setup()
 g.dark();g.time=30;d.z=3.15
 g.input('d',{z:1,use:true});tick(1);assert.equal(d.wait,0)
 tick(11);assert.equal(g.win,'spirit')
}
console.log("Shift has no effect on either side, faster spirits and approach buffer OK")


