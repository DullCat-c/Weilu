import {forest,walk,delta,visible,ground,dist,bearing,clamp} from './web/forest.mjs'
const rand=Math.random, tau=2*Math.PI
const forageSeconds=24
const walkingDeer=1.95,hunterSpeed=4.35,spiritSpeed=6.55
const botNames=['阿松','小栗','白桦','青柏','冬青','榆木','秋枫','赤杉','银杏']
const round=n=>Math.round(n*100)/100
function spot(d){
 let a=rand()*tau
 return {x:d*Math.sin(a),z:d*Math.cos(a)}
}
export function options(o={}){
 return {map:[0,1,2].includes(o.map)?o.map:0,day:[60,120,180].includes(o.day)?o.day:120,
  decoys:Number.isInteger(o.decoys)?clamp(o.decoys,1,9):3,
  count:[18,32,48].includes(o.count)?o.count:32,role:['deer','seer','rotate','random'].includes(o.role)?o.role:'rotate'}
}
export class Match{
 constructor(members,opt,index,notify,play=()=>{}){
  this.play=play
  this.stride=.6;this.foot=0
  this.o=opt
  this.world=forest(opt.map)
  this.berries=this.world.fruit.map(()=>0)
  this.notify=notify
  this.phase='ready'
  this.time=5
  this.age=0
  this.focus=100
  this.spark=null;this.serial=0;this.history=[]
  this.health=100
  this.units=[]
  let people=members.slice()
  if(people.length===1)botNames.slice(0,options(opt).decoys).forEach((name,i)=>people.push({id:'bot'+(i+1),name,bot:true}))
  let k=opt.role==='random'?Math.floor(rand()*people.length):opt.role==='seer'?0:opt.role==='deer'?1:index%people.length
  this.players=people
  this.seer=people[k].id
  for(let i=0;i<people.length+opt.count;i++){
   let p=people[i],seer=i===k
   let u={...spot(seer?0:p?12+rand()*14:5+rand()*39),id:p?.id||'wild'+i,name:p?.name,
    ai:!p||p.bot,kind:seer?'seer':'deer',a:rand()*tau,yaw:0,pitch:0,
    food:75,energy:100,wait:0,call:0,noise:0,jump:0,speed:0,eat:false,chew:0,input:{},think:0,turn:0}
   walk(u,0,0,this.world.objects)
   for(let attempt=0;attempt<12&&!seer&&this.units.some(v=>dist(u,v)<2.4);attempt++){
    Object.assign(u,spot(p?12+rand()*14:5+rand()*39))
    walk(u,0,0,this.world.objects)
   }
   this.units.push(u)
   if(seer)this.lead=u
  }
  // Keep packet ordering independent of which deer are controlled by players.
  for(let i=this.units.length-1;i>0;i--){
   const j=Math.floor(rand()*(i+1)),tmp=this.units[i]
   this.units[i]=this.units[j];this.units[j]=tmp
  }
 }
 left(){return this.units.filter(u=>u.name&&u.kind==='deer')}
 end(win,why){this.phase='over';this.win=win;this.why=why;this.time=0}
 dark(){
  this.phase='night'
  this.spark=null;this.lead.hold=null
  this.time=35
  let l=this.lead, a=Math.atan2(l.x,l.z)+Math.PI+(rand()-.5)*1.7
  let d=clamp(58-Math.hypot(l.x,l.z),22,43)
  this.gate={x:Math.sin(a)*d,z:Math.cos(a)*d}
  walk(this.gate,0,0,this.world.objects,1.5)
  for(let u of this.left()){u.kind='spirit';u.energy=100;u.think=0;u.wait=u.call=u.burst=u.swing=0;u.eat=false;u.chew=0;u.starvingAt=u.noise=0}
  l.energy=100;l.wait=0;l.think=0
  this.notify('夜幕降临 · 林灵苏醒','night')
 }
 input(id,m){
  let u=this.units.find(v=>v.id===id)
  if(!u||u.kind==='out')return
  const num=(n,max)=>Number.isFinite(n)?clamp(n,-max,max):0
  u.input={x:num(m.x,1),z:num(m.z,1),eat:!!m.eat}
  u.yaw=delta(num(m.yaw,100000));u.pitch=num(m.pitch,1.25)
  u.last=this.age
  if(this.phase==='ready'||this.phase==='over')return
  // Preserve a quick E tap even when key-down and key-up land in the same tick.
  if(u.input.eat&&!u.input.x&&!u.input.z&&u.kind==='deer')u.tap=true
  if(m.jump&&u.jump<=0&&u.energy>=12){u.jump=.66;u.energy-=12}
  if(m.call&&u.kind==='spirit'&&u.call<=0&&!u.swing){
   u.burst=.32;u.call=5
  }
  if(m.call&&u.kind==='deer'&&u.call<=0){
   u.call=12;u.burst=.75;u.eat=false;u.chew=0
   this.notify('火箭喷射！','jet',u.id)
   this.play(u,{sound:'jet',unit:this.units.indexOf(u),range:40})
  }
  if(u===this.lead&&this.phase==='day'){
   if(m.cancel)u.hold=null
   if(m.hold&&u.wait<=0&&u.hold==null)u.hold=this.age
   if(m.release&&u.hold!=null){
    this.action(u,clamp((this.age-u.hold)/.82,0,1),m.aim)
    u.hold=null
   }
  }else if(m.use&&u.kind==='spirit'&&this.time<=32){
   u.attackUntil=this.age+.22
   this.action(u)
  }
 }
 action(u,power=1,aim){
  if(u.wait>0)return
  if(u.kind==='spirit'){
   if(this.phase!=='night'||this.time>32||u.swing)return
   // Lock on contact. The visual wind-up cannot undo a valid hit.
   if(dist(u,this.lead)>2.65||!visible(this.lead,u,this.world,this.o.map))return
   u.burst=0;u.wait=1.15;u.swing=.58;u.facing=bearing(u,this.lead);u.a=u.facing
   u.attackUntil=0;this.attacker=u
   return
  }
  if(u!==this.lead)return
  if(this.phase!=='day')return
  u.wait=.94
  this.light(u,power,aim)
 }
 strike(u){
  if(this.phase!=='night'||!u.swing)return
  this.health=0
  this.notify(u.name+' 击杀猎人','hurt')
  this.end('spirit',u.name+' 一击击杀猎人')
 }
 // A light mark resolves at release. The client samples the visible skinned
 // surface. Check its position against recent server poses and solid scenery.
 light(u,power,aim){
  const surface=(x,z)=>ground(x,z,this.o.map)
  let x=u.x,z=u.z,y=surface(x,z)+1.7+this.lift(u)
  const exact=Array.isArray(aim)&&aim.length===5&&aim.every(Number.isFinite)
  if(exact&&Math.hypot(aim[0]-x,aim[2]-z)<.6&&Math.abs(aim[1]-y)<.55)[x,y,z]=aim
  const dx=Math.sin(u.yaw)*Math.cos(u.pitch),dy=Math.sin(u.pitch),dz=-Math.cos(u.yaw)*Math.cos(u.pitch)
  const reach=26+32*power
  const point=t=>({x:x+dx*t,y:y+dy*t,z:z+dz*t})
  let distance=reach,target=null,blocked=false
  if(exact&&Number.isInteger(aim[3])&&aim[4]>0&&aim[4]<=reach){
   const i=aim[3],d=this.units[i],p=point(aim[4])
   if(d?.kind==='deer'){
    const fits=(a,b,h)=>{
     const height=p.y-surface(a,b)-h
     return height>=-.45&&height<3.55&&Math.hypot(p.x-a,p.z-b)<2.12
    }
    if(fits(d.x,d.z,this.lift(d))||this.history.some(f=>this.age-f.age<.24&&fits(...f.poses[i]))){
     distance=aim[4];target=d
    }
   }
  }
  // Computer players have no rendered mesh. Use a bounded body volume.
  if(!exact){
   for(const d of this.units){
    if(d.kind!=='deer')continue
    const h=surface(d.x,d.z)+this.lift(d)+1.15
    const t=(d.x-x)*dx+(h-y)*dy+(d.z-z)*dz
    if(t<=0||t>=distance)continue
    const p=point(t)
    if(Math.hypot(p.x-d.x,p.y-h,p.z-d.z)<.55){distance=t;target=d}
   }
  }
  for(const o of this.world.objects){
   const h=surface(o.x,o.z),r=o.r,flat=dx*dx+dz*dz
   const t=((o.x-x)*dx+(o.z-z)*dz)/flat
   const mid=point(t),off2=(mid.x-o.x)**2+(mid.z-o.z)**2
   if(off2>r*r)continue
   const span=Math.sqrt((r*r-off2)/flat),entry=Math.max(0,t-span)
   if(entry>distance||t+span<0)continue
   for(let v=entry;v<=Math.min(t+span,distance);v+=.065){
    const q=point(v),alt=q.y-h
    const width=o.rock?Math.sqrt(Math.max(0,1-((alt/o.s-.62)/.96)**2)):clamp(1.03-.07*alt/o.s,.52,1)
    if(alt<o.h&&Math.hypot(q.x-o.x,q.z-o.z)<=r*width+.001){distance=v;blocked=true;break}
   }
  }
  for(let t=.08;t<distance;t+=.12){
   const p=point(t)
   if(p.y<surface(p.x,p.z)){distance=t;blocked=true;break}
  }
  const type=blocked?'block':target?target.name?'catch':'wrong':'fade'
  this.spark={id:++this.serial,...point(distance),from:[x,y,z],type,ttl:.45}
  if(blocked)return this.notify('光箭被地形挡住了','miss',this.seer)
  if(!target)return this.notify(exact&&aim[4]>reach?'距离过远 · 延长蓄力':'光箭落空','miss',this.seer)
  target.kind='out';target.speed=0;target.eat=false;target.chew=0;target.noise=0
  if(!target.name){
   this.focus=Math.max(0,this.focus-27)
   this.notify('误杀野鹿 · 理智下降','wrong')
   if(!this.focus)this.dark()
  }else{
   this.focus=Math.min(100,this.focus+12)
   this.notify(target.name+' 中箭倒下','catch')
   if(!this.left().length)this.end('seer','所有伪鹿均已出局')
  }
 }
 lift(u){return u.jump>0?Math.sin(Math.PI*u.jump/.66)*.94:0}
 bot(u,dt){
  u.think-=dt
  const l=this.lead,d=dist(u,l)
  if(u.think<=0){
   u.think=1+rand()*3;u.turn=rand()*tau;u.goal=rand()<.56?0:1.95;u.grazing=rand()<.7
   if(Math.hypot(u.x,u.z)>41){u.turn=bearing(u,{x:0,z:0});u.goal=walkingDeer}
   if(u.name&&u!==l){
    if(d<9&&u.food>=40){u.turn=bearing(l,u);u.goal=walkingDeer}
    else if(u.food<56){
     let p=this.world.fruit.filter((v,i)=>!this.berries[i]).sort((a,b)=>dist(u,a)-dist(u,b))[0]
     if(p){u.turn=bearing(u,p);u.goal=dist(u,p)<2?0:walkingDeer;u.think=.55}
    }
   }
   if(u===l&&this.phase==='day'){
    let choices=this.units.filter(v=>v.kind==='deer'&&dist(u,v)<30&&visible(u,v,this.world,this.o.map))
    let target=choices.sort((a,b)=>((b.noise>0)*100+b.speed*3-dist(b,l))-((a.noise>0)*100+a.speed*3-dist(a,l)))[0]
    if(target&&this.age>11&&rand()<.53){
     u.yaw=bearing(u,target)
     u.pitch=Math.atan2(ground(target.x,target.z,this.o.map)-ground(u.x,u.z,this.o.map)-.55,dist(u,target))
     this.action(u)
    }
    u.turn=target?bearing(u,target):u.turn;u.goal=3.5
   }
  }
  if(this.phase==='night'&&u.name){
   u.turn=bearing(u,u===l?this.gate:l)
   u.goal=u===l?hunterSpeed:d<1.65?0:spiritSpeed
   if(u!==l&&d<=2.65)this.action(u)
  }
  if(u.avoid>0){u.avoid-=dt;u.turn+=1.22}
  if(!u.goal&&!u.name)u.turn=u.a
  u.a+=clamp(delta(u.turn-u.a),-dt*4,dt*4)
  const turnSlow=Math.abs(delta(u.turn-u.a))>1.1&&u.goal<3
  const desired=turnSlow?0:u.goal
  u.speed+=clamp(desired-u.speed,-dt*11,dt*12)
  if(u.kind==='deer')u.speed=Math.min(u.speed,walkingDeer)
  u.eat=!u.speed&&!turnSlow&&(!u.name?u.grazing:u.food<58)
  let x=u.x,z=u.z
  walk(u,Math.sin(u.a)*u.speed*dt,-Math.cos(u.a)*u.speed*dt,this.world.objects)
  if(u.speed&&Math.hypot(x-u.x,z-u.z)<.2*u.speed*dt){u.avoid=.42;u.think=0}
  if(u.avoid>0)u.turn=u.a
 }
 footfall(u,dx,dz,landed){
  if(u.jump>0){this.stride=0;return}
  const travelled=Math.hypot(dx,dz)
  // Preserve partial strides through brief stops so tapping a key cannot silence a walk.
  if(!landed&&travelled<.001){
   if(this.age-this.lastMoved>.42)this.stride=Math.max(.6,this.stride)
   return
  }
  this.lastMoved=this.age
  const run=u.speed>5,careful=u.speed<=2.5
  // World-space distance drives the cadence, including when sliding along an obstacle.
  this.stride+=travelled/(run?2.04:careful?1.27:1.72)
  if(!landed&&this.stride<1)return
  this.stride=landed?0:this.stride-1
  const range=landed?32:run?30:careful?13:22
  const slot=this.o.map*8+this.foot
  this.foot=(this.foot+1)%8
  this.play(u,{sound:'step',slot,range,run,landed})
 }
 tick(dt){
  if(this.phase==='over')return
  this.time-=dt;this.age+=dt
  if(this.phase==='ready'){
   if(this.time<=0){this.phase='day';this.time=this.o.day;this.notify('白昼开始 · 注意鹿群的动静','day')}
   return
  }
  if(this.time<=0&&this.attacker)this.time=0
  if(this.time<=0&&!this.attacker){
   if(this.phase==='day')this.dark()
   else return this.end('seer','天亮了，猎人存活至黎明')
  }
  if(this.spark&&(this.spark.ttl-=dt)<=0)this.spark=null
  if(this.phase==='day'){
   this.focus=Math.max(0,this.focus-dt*65/this.o.day)
   if(this.focus===0)this.dark()
   if(this.age-this.lead.last>.55)this.lead.hold=null
   this.history.push({age:this.age,poses:this.units.map(u=>[u.x,u.z,this.lift(u)])})
   if(this.history.length>8)this.history.shift()
   if(this.phase==='over')return
  }
  this.berries=this.berries.map(n=>Math.max(0,n-dt))
  for(let u of this.units){
   if(u.kind==='out')continue
   const ox=u.x,oz=u.z,airborne=u.jump>0
   for(let field of ['jump','wait','call','noise','burst'])u[field]=Math.max(0,(u[field]||0)-dt)
   if(u.ai)this.bot(u,dt)
   else{
    let i=this.age-u.last<.55?u.input:{}, x=i.x||0,z=i.z||0,d=Math.hypot(x,z)
    u.energy=clamp(u.energy+dt*13,0,100)
    u.speed=(u===this.lead?hunterSpeed:u.kind==='spirit'?spiritSpeed:walkingDeer)*Math.min(1,d)
    if(u.hold!=null)u.speed=Math.min(2.4,u.speed)
    u.eat=!!(i.eat||u.tap)&&!d&&u.kind==='deer';u.tap=false
    let ang=u.yaw+Math.atan2(x,z)
    if(u.burst>0){ang=u.yaw;u.speed=16;u.eat=false}
    if(u.swing>.23)u.a=u.facing
    else if(u===this.lead)u.a=u.yaw
    else if(u.speed)u.a+=delta(ang-u.a)*Math.min(1,dt*12)
    walk(u,Math.sin(ang)*dt*u.speed,-Math.cos(ang)*dt*u.speed,this.world.objects)
   }
   if(this.phase==='over')return
   if(u===this.lead)this.footfall(u,u.x-ox,u.z-oz,airborne&&!u.jump)
   if(u.name&&u.kind==='deer'){
    // A tap can be shorter than a snapshot. Chewing is visual only and must
    // never count as an input, spend a second berry or block movement.
    u.chew=u.speed||u.jump>0?0:Math.max(0,u.chew-dt)
    u.food=Math.max(0,u.food-dt*(u.speed>4?8.5:100/forageSeconds))
    if(u.eat){
     let k=this.world.fruit.findIndex((p,i)=>!this.berries[i]&&dist(p,u)<2.5)
     if(k!==-1){
      this.berries[k]=23;u.food=100;u.noise=u.starvingAt=0;u.chew=1.68
      // Only a consumed berry makes a sound. Grazing and pretending to eat look alike.
      this.notify('吃到浆果 · 饱腹度恢复','eat',u.id,{x:round(u.x),z:round(u.z)})
     }
    }
    // An instant bite wins a tie on the frame that hunger would reach zero.
    if(u.food<1e-7){
     u.food=0
     if(!u.starvingAt)u.starvingAt=this.age+10
     if(this.age+1e-7>=u.starvingAt){
      u.kind='out';u.eat=false;u.speed=u.noise=u.chew=u.starvingAt=0
      this.notify(u.name+' 没有及时进食，饿死了','starved')
      if(!this.left().length)return this.end('seer','最后一只伪鹿饿死了')
     }else if(u.noise<1e-7){
      u.noise=5
      this.play(u,{sound:'stomach',range:16})
     }
    }
   }
  }
  // Resolve swings after movement for all players, independent of unit order.
  if(this.phase==='night')for(const u of this.units){
   if(u.kind!=='spirit')continue
   if(u.attackUntil>=this.age)this.action(u)
   if(!u.swing)continue
   const before=u.swing
   u.swing=Math.max(0,before-dt)
   if(before>.39&&u.swing<=.39)this.strike(u)
   if(this.phase==='over')return
  }
  if(!this.attacker&&this.gate&&dist(this.lead,this.gate)<3)this.end('seer','猎人点亮灯塔，成功脱身')
 }
 frame(){
  return {t:'frame',phase:this.phase,time:round(this.time),left:this.left().length,gate:this.gate,win:this.win,why:this.why,
   focus:Math.ceil(this.focus),charge:this.lead.hold==null?0:round(clamp((this.age-this.lead.hold)/.82,0,1)),
   health:this.health,spark:this.spark,
   fruit:this.berries.map(n=>Number(!n)).join(''),
   units:this.units.map(u=>[round(u.x),round(u.z),round(u.a),u.kind,round(u.speed),+(!!u.eat||u.chew>0),round(this.lift(u)),+!!u.noise,round(u.swing||0)])}
 }
 stats(id){
  const u=this.units.find(v=>v.id===id)
  return [Math.ceil(u.food),Math.floor(u.energy),round(u.wait),round(u.call),u.starvingAt?Math.max(.01,round(u.starvingAt-this.age)):0]
 }
}
