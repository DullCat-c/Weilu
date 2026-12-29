export const $=id=>document.getElementById(id)
const paths={
 plus:'M12 4v16M4 12h16',
 users:'M15 21v-2a5 5 0 0 0-5-5H7a5 5 0 0 0-5 5v2M8.5 3a4 4 0 1 0 0 8 4 4 0 1 0 0-8M16 3a4 4 0 0 1 0 8M22 21v-2q0-4-4-5',
 leaf:'M20 3C17 6 8 3 5 10a7 7 0 0 0 10 9c5-3 6-10 5-16ZM3 21l11-11',
 book:'M12 6Q7 3 2 5v14q5-2 10 1 5-3 10-1V5q-5-2-10 1v14',
 expand:'M4 9V4h5m6 0h5v5M4 15v5h5m6 0h5v-5',
 sound:'M11 4 5 9H2v6h3l6 5ZM15 8q4 4 0 8M18 5q7 7 0 14',
 mute:'M11 4 5 9H2v6h3l6 5ZM16 9l6 6m0-6-6 6',
 back:'M10 5 3 12l7 7M4 12h17',
 link:'M9 15l6-6M10 7l2-2a5 5 0 1 1 7 7l-2 2M14 17l-2 2a5 5 0 1 1-7-7l2-2',
 menu:'M4 6h16M4 12h16M4 18h16'
}
const icon=k=>'<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="'+paths[k]+'"/></svg>'
document.querySelectorAll('[data-i]').forEach(b=>b.insertAdjacentHTML('afterbegin',icon(b.dataset.i)))
for(let i=0;i<32;i++){
 let dot=document.createElement('i'),r=Math.random()*3+1
 dot.style.cssText='width:'+r+'px;height:'+r+'px;top:'+(Math.random()*79+27)+'%;left:'+Math.random()*100+'%;animation-duration:'+(6+Math.random()*11)+'s;animation-delay:-'+Math.random()*18+'s'
 $('motes').append(dot)
}
let timer
export function toast(text){
 clearTimeout(timer);$('toast').hidden=false;$('toast').textContent=text
 timer=setTimeout(()=>$('toast').hidden=true,2650)
}
let ac,enabled=localStorage.silent!=='1'
const clips={},loading=new Set(),voices=new Set()
export function silenceField(keepSteps=false){
 for(const v of voices){
  if(keepSteps&&v.sound==='step')continue
  v.source.stop();voices.delete(v)
 }
}
function spatial(v,ear,yaw,units){
 if(!v.self&&v.sound==='jet'&&units?.[v.unit]){
  v.x=units[v.unit][0];v.z=units[v.unit][1]
 }
 const x=v.self?0:v.x-ear.x,z=v.self?0:v.z-ear.z,d=Math.hypot(x,z)
 const near=1-Math.min(1,Math.max(0,(d-2)/(v.range-2)))
 const right=(x*Math.cos(yaw)+z*Math.sin(yaw))/Math.max(1,d)
 const rear=Math.max(0,z*Math.cos(yaw)-x*Math.sin(yaw))/Math.max(1,d)
 const time=ac.currentTime
 v.pan.pan.setTargetAtTime(v.offset+right*.9,time,.012)
 v.level.gain.setTargetAtTime(v.gain*near*near*(1-.16*rear),time,.006)
 v.filter.frequency.setTargetAtTime(1250+14900*near*near*(1-.57*rear),time,.012)
}
export function mixField(ear,yaw,units){
 for(const v of voices)spatial(v,ear,yaw,units)
}
export function playField(m,ear,yaw){
 const bite=m.t==='bite',step=m.sound==='step',jet=m.sound==='jet'
 const stomach=m.sound==='stomach'
 if(bite&&m.self)for(const v of voices)if(v.self&&v.sound==='stomach'){v.source.stop();voices.delete(v)}
 const clip=clips[bite?'bite':stomach?'stomach':'trail']
 if(!enabled||!clip||ac.state!=='running'||(!bite&&!step&&!jet&&!stomach))return
 if(step&&(!Number.isInteger(m.slot)||m.slot<0||m.slot>=24))return
 const source=ac.createBufferSource(),filter=ac.createBiquadFilter(),level=ac.createGain(),pan=ac.createStereoPanner()
 const v={...m,source,filter,level,pan,range:bite?30:m.range,offset:0}
 let rate=1
 if(step){
  const load=m.landed?1:m.run ? .89 : m.range<15 ? .39 : .68
  v.gain=load*(m.self ? .64 : 1)*(.93+Math.random()*.07)
  v.offset=m.self?(m.slot%2===0?-.075:.075):0
  rate=m.landed ? .86 : m.run?1.09:.985
 }else v.gain=jet?(m.self ? .48 : .67):(m.self ? .76 : .96)
 source.buffer=clip;source.playbackRate.value=rate*(.95+Math.random()*.095)
 level.gain.value=0;filter.type='lowpass';filter.Q.value=-3
 source.connect(filter).connect(pan).connect(level).connect(ac.destination)
 source.onended=()=>voices.delete(v)
 voices.add(v);spatial(v,ear,yaw)
 if(bite||stomach)source.start()
 else source.start(0,step?m.slot*.5:12,step?.5:1)
}
function unlock(){
 if(!enabled||!window.AudioContext)return
 ac??=new AudioContext()
 if(ac.state==='suspended')ac.resume()
 for(const id of ['bite','trail','stomach']){
  if(clips[id]||loading.has(id))continue
  loading.add(id)
  fetch(id+'.wav').then(r=>r.arrayBuffer()).then(b=>ac.decodeAudioData(b))
   .then(b=>{clips[id]=b}).catch(()=>loading.delete(id))
 }
}
export function beep(hz=480,sec=.13,vol=.055,end=hz,type='sine',delay=0){
 if(!ac||!enabled)return
 let o=ac.createOscillator(),g=ac.createGain(),t=ac.currentTime+delay
 o.type=type;o.frequency.setValueAtTime(hz,t);o.frequency.exponentialRampToValueAtTime(end,t+sec)
 g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(vol,t+.014);g.gain.exponentialRampToValueAtTime(.0001,t+sec)
 o.connect(g);g.connect(ac.destination);o.start(t);o.stop(t+sec+.02)
}
export function cue(type){
 if(type==='starved')return
 if(type==='hurt'){beep(125,.27,.16,37,'triangle');beep(80,.18,.12,43,'sine',.09)}
 else if(type==='night'||type==='wrong'){
  beep(175,1.65,.23,49,'triangle');beep(222,1,.1,85,'sine',.22)
 }else if(type==='call'){beep(272,.59,.13,550,'triangle');beep(560,.86,.08,227,'triangle',.33)}
 else if(type==='miss')beep(160,.14,.08,90)
 else [392,494,587,784].forEach((h,i)=>beep(h,.64,.08,h,'sine',i*.09))
}
$('sound').innerHTML=icon(enabled?'sound':'mute')
$('sound').onclick=()=>{
 enabled=!enabled;if(!enabled)silenceField();localStorage.silent=enabled?'0':'1';unlock()
 $('sound').innerHTML=icon(enabled?'sound':'mute');beep()
}
addEventListener('pointerdown',e=>{unlock();if(e.target.closest('button'))beep(384,.1,.05,590)},true)
$('expand').onclick=async()=>{try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen()}catch{toast('浏览器未开启全屏，可使用 F11')}}
$('quality').value=localStorage.quality||'auto'
$('sens').value=localStorage.sens||1
$('sens').oninput=()=>localStorage.sens=$('sens').value
