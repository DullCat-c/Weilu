import {$,toast,cue,beep,playField,mixField,silenceField} from './ui.mjs'
import {maps,dist,bearing,clamp,delta,walk,visible} from './forest.mjs'
import {View} from './view.mjs'
let view,socket,room,frame,id,session,lan=[],mode='create',playing=false,port,lastMeta='',page='',retry
let ctrl={},keys=new Set(),stick={x:0,z:0},drag=null,moveID=null,lookID=null
let edgeX=0,lastMouse=null,awakeTimer=0,localMotion=null
let pendingYaw=0,pendingPitch=0
function resetLook(){
 edgeX=0;lastMouse=null;pendingYaw=pendingPitch=0
}
const coarse=matchMedia('(pointer:coarse)').matches
const host=()=>room?.people[0].id===id
const online=()=>socket?.readyState===1
const send=m=>{if(online())socket.send(JSON.stringify(m))}
const role=()=>frame?.units[frame.me]?.[3]
const txt=(el,t)=>{if($(el).textContent!==t)$(el).textContent=t}
function show(name){
 for(let child of $('front').children)child.hidden=child.id!==name
}
function clearControls(){
 resetLook()
 if(playing&&frame&&frame.phase!=='over'&&ctrl.yaw!=null){
  send({t:'input',x:0,z:0,yaw:ctrl.yaw,pitch:ctrl.pitch,cancel:true})
  ctrl.hold=null;ctrl.charge=0
 }else cancelDraw()
 keys.clear();stick={x:0,z:0};drag=null;moveID=lookID=null
 $('move').firstElementChild.style.transform=''
 ctrl.zoom=false;ctrl.claw=null
}
function stop(){
 silenceField()
 playing=false;room=null;frame=null;lastMeta='';page=''
 $('world').hidden=true
 $('modal').close();document.exitPointerLock?.();clearControls()
 document.body.classList.remove('playing');$('hud').hidden=true
}
function home(){
 network(false)
 session=null;sessionStorage.removeItem('wildSession');stop();show('home')
 history.replaceState({},'',location.pathname)
}
function modal(p){
 page=p;clearControls();document.exitPointerLock?.()
 for(let i of ['result','rules','pausePage'])$(i).hidden=i!==p
 $('preferences').hidden=p==='result'
 $('quit').hidden=p==='rules'
 $('lobby').hidden=p!=='result'||!host()||room.solo
 $('okay').hidden=p==='result'&&!host()
 $('okay').disabled=false
 txt('okay',p==='result'?'再来一局':p==='rules'?'知道了':'继续游戏')
 if(!$('modal').open)$('modal').showModal()
 if(!$('network').hidden)$('modal').append($('network'))
 $('modal').scrollTop=0
}
function closeModal(){
 document.body.append($('network'))
 $('modal').close();page=''
 if(playing&&!coarse)lock()
}
$('modal').oncancel=e=>{e.preventDefault();if(page!=='result')closeModal()}
$('help').onclick=()=>modal('rules')
$('pause').onclick=()=>modal('pausePage')
$('quality').onchange=()=>{
 localStorage.quality=$('quality').value
 if(playing)view.load(room.o.map,$('quality').value==='low',$('quality').value)
}
$('okay').onclick=()=>page==='result'?send({t:'start'}):closeModal()
$('lobby').onclick=()=>send({t:'lobby'})
$('go').onclick=()=>send({t:'start'})
$('exit').onclick=$('quit').onclick=()=>{send({t:'leave'});home()}
const def={map:0,day:120,count:32,decoys:3,role:'rotate'}
function settings(el,o,edit,solo){
 let box=$(el);box.replaceChildren()
 for(let [key,label,entries] of [
  ['map','地图',maps.map((v,i)=>[i,v])],
  ['role',solo?'练习身份':'房主身份',solo?[['seer','猎人'],['deer','伪鹿']]:[['rotate','轮流当猎人'],['random','随机分配'],['seer','猎人'],['deer','伪鹿']]],
  ['day','白昼时长',[60,120,180].map(n=>[n,n+' 秒'])],
  ['count','野鹿数量',[18,32,48].map(n=>[n,n+' 只'])],
  ...(solo?[[ 'decoys','伪鹿总数（含自己）',Array.from({length:9},(_,i)=>[i+1,(i+1)+' 只']) ]]:[])
 ]){
  let l=document.createElement('label'),sel=document.createElement('select')
  sel.dataset.key=key;sel.disabled=!edit
  l.textContent=label
  for(let [k,v] of entries)sel.add(new Option(v,k,false,o[key]===k))
  if(el==='config')sel.onchange=()=>send({t:'settings',o:readOpts(el)})
  l.append(sel);box.append(l)
 }
}
function readOpts(el){
 return Object.fromEntries([...$(el).querySelectorAll('select')].map(s=>[s.dataset.key,s.dataset.key==='role'?s.value:+s.value]))
}
function browse(){
 if(mode==='join'&&!$('form').hidden&&online()&&!session)send({t:'browse'})
}
setInterval(browse,1350)
let lastList
function showRooms(list){
 if(mode!=='join'||$('form').hidden)return
 const box=$('pin'),current=box.value||query
 const text=JSON.stringify(list)
 if(text===lastList)return
 lastList=text;box.replaceChildren()
 if(!list.length)box.add(new Option('等待房主创建房间…',''))
 for(const r of list)box.add(new Option(r.name+' · '+maps[r.map]+' · '+r.count+'/10 人',r.code,false,current===r.code))
}
function form(t){
 mode=t;show('form')
 $('nickname').value=localStorage.wildName||'林客'+Math.floor(Math.random()*900+100)
 $('codeLabel').hidden=t!=='join'
 $('opts').replaceChildren()
 if(t==='join'){lastList=null;browse()}
 else settings('opts',def,true,t==='solo')
 txt('formLabel',t==='solo'?'PRACTICE':'LOCAL NETWORK')
 txt('formHead',t==='solo'?'单人练习':t==='join'?'加入房间':'创建房间')
 txt('submit',t==='solo'?'开始练习':t==='join'?'加入房间':'创建并邀请')
}
$('host').onclick=()=>form('create');$('join').onclick=()=>form('join');$('practice').onclick=()=>form('solo')
$('cancel').onclick=home
$('submit').onclick=()=>{
 if(!online())return toast('服务未连接，请检查主机')
 if(!/^[0-9]{6}$/.test($('pin').value)&&mode==='join')return toast('请等待房主创建房间')
 localStorage.wildName=$('nickname').value.trim()
 send({t:mode,name:localStorage.wildName,code:$('pin').value,o:readOpts('opts')})
}
$('form').onkeydown=e=>{if(e.key==='Enter')$('submit').click()}
function invite(){
 let url='http://'+$('ip').value+':'+port+'/?room='+room.code
 txt('url',url)
 QR.toCanvas($('qr'),url,{width:180,margin:2,color:{dark:'#0b2625',light:'#fff5da'}})
}
$('ip').onchange=invite
$('copy').onclick=async()=>{
 let url=$('url').textContent
 try{await navigator.clipboard.writeText(url)}
 catch{
  const tmp=document.createElement('textarea');tmp.value=url;document.body.append(tmp);tmp.select()
  let success=document.execCommand('copy');tmp.remove()
  if(!success)return toast('请长按邀请地址复制')
 }
 toast('邀请链接已复制')
}
function people(el){
 $(el).replaceChildren()
 for(let [i,p] of room.people.entries()){
  let div=document.createElement('div'),b=document.createElement('b')
  div.className='player';div.textContent=p.name+(p.id===id?' (我)':'')
  b.textContent=!p.online?'重连中':el==='scores'?p.score+' 胜':i===0?'房主':''
  div.append(b);$(el).append(div)
 }
}
function updateRoom(m){
 network(false)
 if(m.playing){
  room=m
  let key=m.code+'-'+m.index
  if(key===lastMeta){
   if(page==='result'&&frame?.phase==='over')refreshResult(frame)
   return
  }
  silenceField();lastMeta=key;frame=null;playing=true;page=''
  $('modal').close();clearControls()
  localMotion=null;$('awaken').hidden=true
  ctrl={yaw:0,pitch:id===m.seer?-.04:-.22}
  try{
   view??=new View($('world'));view.load(m.o.map,$('quality').value==='low',$('quality').value);view.reset();view.resize()
  }catch(e){console.error(e);send({t:'leave'});home();toast('3D 初始化失败，请启用浏览器硬件加速和 WebGL 2');return}
  $('hud').hidden=false;$('world').hidden=false;document.body.classList.add('playing')
  $('toast').hidden=true
  return
 }
 stop();room=m;show('room')
 txt('round','第 '+(room.index+1)+' 局');txt('code',m.people[0].name);txt('n',m.people.length+' / 10')
 let prev=$('ip').value
 $('ip').replaceChildren()
 for(let addr of (lan.length?lan:[location.hostname]))$('ip').add(new Option(addr,addr,false,addr===prev))
 invite();people('people')
 settings('config',m.o,host(),false)
 $('go').disabled=!host()||m.people.length<2||m.people.some(p=>!p.online)
 txt('go',!host()?'等待房主开始':m.people.length<2?'等待伙伴加入':m.people.some(p=>!p.online)?'等待伙伴重连':'开始对局')
}
function network(lost){
 const banner=$('network')
 if(lost&&session){
  if($('modal').open)$('modal').append(banner)
  else document.body.append(banner)
  banner.hidden=false
  $('go').disabled=true
  if(page==='result')$('okay').disabled=true
  $('lobby').disabled=true
 }else{
  banner.hidden=true
  $('lobby').disabled=false
 }
}
function refreshResult(f){
 const owner=host(),waiting=room.people.some(p=>!p.online)
 const short=!room.solo&&room.people.length<2
 $('lobby').hidden=room.solo||!owner
 $('okay').hidden=!owner
 $('okay').disabled=!owner||short||waiting
 txt('okay',waiting?'等待重连':short?'等待伙伴':'再来一局')
 const hint=!owner?'等待房主安排下一局。':short?'你是房主，返回大厅可邀请新伙伴。':waiting?'伙伴正在重连，请稍候。':''
 txt('reason',[f.why,hint].filter(Boolean).join('。'))
 people('scores')
}
function finish(f){
 let myWin=(room.seer===id)===(f.win==='seer')
 txt('verdict',f.win==='draw'?'ROUND ENDED':myWin?'VICTORY · 你赢了':'DEFEAT · 再接再厉')
 txt('winner',f.win==='draw'?'本局结束':f.win==='seer'?'猎人获胜':'鹿群获胜')
 modal('result');refreshResult(f);cue(myWin?'catch':'wrong')
}
let lastFrame=0
function connect(){
 $('submit').disabled=true
 socket=new WebSocket('ws://'+location.host)
 socket.onclose=e=>{
  $('submit').disabled=true
  $('dot').className='';txt('connection','正在重连');clearControls()
  if(e.code===4001){
   home()
   toast('已在另一个页面恢复对局')
  }else network(true)
  clearTimeout(retry);retry=setTimeout(connect,1400)
 }
 socket.onmessage=ev=>{
  let m=JSON.parse(ev.data)
  switch(m.t){
   case 'hello':
    $('submit').disabled=!!session
    lan=m.lan;port=m.port
    if(lan.includes(location.hostname))lan=[location.hostname,...lan.filter(s=>s!==location.hostname)]
    $('dot').className='on';txt('connection',lan.length?'局域网已连接':'本机服务已连接')
    if(session)send({t:'resume',...session})
    else browse()
    break
   case 'rooms':showRooms(m.list)
    break
   case 'welcome':
    $('submit').disabled=false
    id=m.id;session={code:m.code,token:m.token};sessionStorage.wildSession=JSON.stringify(session)
    break
   case 'room':lastFrame=performance.now();updateRoom(m);break
   case 'frame':
    if(!playing)return
    lastFrame=performance.now()
    if(m.phase==='over')silenceField()
    if(m.phase==='night'&&frame?.phase!=='night')silenceField(true)
    if(m.phase==='over'&&frame?.phase!=='over'){
     const round=ctrl
     if(frame&&m.win!=='draw'){
      cancelDraw();ctrl.ending=true
      setTimeout(()=>{
       if(playing&&round===ctrl&&frame.phase==='over'){ctrl.ending=false;finish(frame)}
      },440)
     }else finish(m)
    }
    if(m.phase==='night'&&frame?.phase!=='night'){
     if(m.time>32.8){
      const transformed=m.units[m.me][3]==='spirit'
      $('awaken').innerHTML=transformed?'林灵觉醒<small>靠近猎人 · 主动挥爪击败他</small>':'夜幕降临<small>抵达灯塔或存活至天亮</small>'
      if(m.units[m.me][3]!=='out'){
       $('awaken').hidden=false
       clearTimeout(awakeTimer);awakeTimer=setTimeout(()=>$('awaken').hidden=true,2100)
       $('flash').animate([{background:'#52faff',opacity:0},{opacity:.28,offset:.24},{opacity:0}],{duration:860})
      }
     }
    }
    if(m.health<frame?.health&&m.units[m.me][3]==='seer'){
     $('flash').animate([{background:'radial-gradient(transparent 24%,#ff342dcc)',opacity:.96},{opacity:0}],{duration:520})
    }
    if(m.units[m.me][3]==='seer'&&m.spark&&m.spark.id!==frame?.spark?.id){
     const kind=m.spark.type
     if(kind==='catch'||kind==='wrong'){
      const mark=$('impact')
      mark.style.color=kind==='catch'?'#b5fff1':'#ff9966'
      mark.animate([{opacity:1,transform:'scale(1.34)'},{opacity:1,transform:'scale(.84)',offset:.4},{opacity:0,transform:'scale(1)'}],{duration:420})
     }
    }
    m.arrived=performance.now()
    frame=m;break
   case 'trail':
   case 'bite':
    if(playing&&frame&&role()!=='out'&&!(m.t==='bite'&&m.self))playField(m,ctrl.local??pos(frame.units[frame.me]),ctrl.yaw)
    break
   case 'event':
    if(m.sound==='miss'&&m.msg==='光箭被地形挡住了'&&ctrl.clearMiss)toast('光箭落空')
    else toast(m.sound==='wrong'?'误杀野鹿 · 理智下降':m.msg)
    if(m.sound==='eat'){
     if(playing&&frame)playField({t:'bite',self:true},ctrl.local??pos(frame.units[frame.me]),ctrl.yaw)
    }else if(m.sound!=='jet')cue(m.sound)
    break
   case 'error':if(session&&m.msg.includes('失效')){home();$('submit').disabled=false}toast(m.msg);break
  }
 }
}
const query=new URLSearchParams(location.search).get('room')
try{session=JSON.parse(sessionStorage.wildSession)}catch{}
if(query&&query!==session?.code){session=null;form('join')}
connect()
// A stalled Wi-Fi connection can remain OPEN for much longer than the seat's
// grace period. Reconnect when even the slow result frames no longer arrive.
setInterval(()=>{
 if(!playing||!session||!online()||performance.now()-lastFrame<6000)return
 let previous=socket
 previous.onclose=previous.onmessage=null
 previous.close()
 clearControls()
 network(true)
 lastFrame=performance.now()
 connect()
},1000)
function lock(){
 if(!playing||page||coarse||document.pointerLockElement)return
 try{$('world').requestPointerLock?.()?.catch(()=>{})}catch{}
}
function turn(dx,dy,touch=false){
 let k=(touch?.0053:.00255)*Number($('sens').value)*(ctrl.zoom?.48:1)
 if(touch||document.pointerLockElement){
  ctrl.yaw=delta(ctrl.yaw+dx*k);ctrl.pitch=clamp(ctrl.pitch-dy*k,-1.16,1.05)
  return
 }
 pendingYaw+=dx*k;pendingPitch-=dy*k
}
// Embedded views can deliver fewer mouse events than display frames. Keep the
// total delta, limiting any delayed rotation on fast swipes to a few degrees.
function applyLook(dt){
 if(!pendingYaw&&!pendingPitch)return
 const decay=Math.exp(-dt/.019)
 const tail=v=>Math.abs(v*decay)<.00008?0:clamp(v*decay,-.07,.07)
 const yaw=tail(pendingYaw),pitch=tail(pendingPitch)
 ctrl.yaw=delta(ctrl.yaw+pendingYaw-yaw)
 ctrl.pitch=clamp(ctrl.pitch+pendingPitch-pitch,-1.16,1.05)
 pendingYaw=yaw;pendingPitch=pitch
}
function input(extra={}){
 if(!playing||!online()||!frame||page)return
 let x=Number(keys.has('KeyD'))-Number(keys.has('KeyA'))+stick.x
 let z=Number(keys.has('KeyW'))-Number(keys.has('KeyS'))+stick.z
 send({t:'input',yaw:ctrl.yaw,pitch:ctrl.pitch,x,z,use:!!ctrl.claw,eat:keys.has('KeyE'),...extra})
}
setInterval(input,33)
function cancelDraw(){
 if(ctrl.hold)send({t:'input',cancel:true,yaw:ctrl.yaw,pitch:ctrl.pitch})
 ctrl.hold=null;ctrl.charge=0
}
function begin(source){
 if(!playing||page||!frame||frame.phase==='ready'||frame.phase==='over'||frame.stats[2]>0||ctrl.hold)return
 if(role()==='spirit'){ctrl.claw=source;input();return}
 if(role()!=='seer'||frame.phase!=='day')return
 $('toast').hidden=true
 ctrl.hold=source;ctrl.since=performance.now();ctrl.charge=.001
 input({hold:true})
 beep(160,.62,.054,460,'triangle')
}
function end(source){
 if(ctrl.claw===source){ctrl.claw=null;input();return}
 if(!ctrl.hold||ctrl.hold!==source)return
 if(frame?.phase!=='day'||role()!=='seer'||page)return cancelDraw()
 const aim=view.aim()
 ctrl.clearMiss=aim.aim[3]===-1
 input({release:true,...aim})
 ctrl.shot=performance.now()
 ctrl.hold=null;ctrl.charge=0
 beep(555,.24,.083,92,'triangle');beep(990,.11,.049,160,'sine',.018)
}
document.addEventListener('pointerlockchange',()=>{
 resetLook()
 if(!document.pointerLockElement){ctrl.zoom=false;ctrl.claw=null;if(ctrl.hold==='mouse')cancelDraw()}
})
const movementKeys=new Set(['KeyW','KeyS','KeyA','KeyD','KeyE'])
addEventListener('keydown',e=>{
 if(!playing||page)return
 if(e.code==='Escape'||e.code==='KeyP'){modal('pausePage');return}
 keys.add(e.code)
 if(e.repeat)return
 if(movementKeys.has(e.code))input()
 if(e.code==='Space')input({jump:true})
 if(e.code==='KeyQ')input({call:true})
 if(e.code==='KeyF')begin('key')
})
addEventListener('keyup',e=>{
 if(keys.delete(e.code)&&movementKeys.has(e.code))input()
 if(e.code==='KeyF')end('key')
})
addEventListener('blur',clearControls)
addEventListener('contextmenu',e=>{if(playing)e.preventDefault()})
$('world').onmousedown=e=>{
 if(!playing||page)return
 if(!document.pointerLockElement)lock()
 if(e.button===0)begin('mouse')
 if(e.button===2)ctrl.zoom=true
}
addEventListener('mouseup',e=>{
 if(e.button===0)end('mouse')
 if(e.button===2)ctrl.zoom=false
})
addEventListener('mousemove',e=>{
 if(!playing||page||coarse||frame?.phase==='over')return
 if(document.pointerLockElement){turn(e.movementX,e.movementY);return}
 // Embedded browsers can reject pointer lock. Track ordinary mouse movement too.
 if(e.target.closest?.('button')){resetLook();return}
 let dx=lastMouse?e.clientX-lastMouse.x:0
 let dy=lastMouse?e.clientY-lastMouse.y:0
 lastMouse={x:e.clientX,y:e.clientY}
 turn(clamp(dx,-250,250),clamp(dy,-200,200))
 const rim=Math.max(18,innerWidth*.034)
 edgeX=clamp((e.clientX-innerWidth+rim)/rim,0,1)-clamp(1-e.clientX/rim,0,1)
})
document.addEventListener('mouseleave',()=>{if(!document.pointerLockElement)resetLook()})
function track(e){
 let r=$('move').getBoundingClientRect(),x=e.clientX-r.left-r.width/2,z=r.top+r.height/2-e.clientY,d=Math.max(39,Math.hypot(x,z))
 stick={x:x/d,z:z/d}
 $('move').firstElementChild.style.transform='translate('+stick.x*39+'px,'+(-stick.z*39)+'px)'
}
$('move').onpointerdown=e=>{moveID=e.pointerId;$('move').setPointerCapture(moveID);track(e)}
$('move').onpointermove=e=>{if(e.pointerId===moveID)track(e)}
$('move').onlostpointercapture=()=>{moveID=null;stick={x:0,z:0};$('move').firstElementChild.style.transform=''}
$('look').onpointerdown=e=>{lookID=e.pointerId;$('look').setPointerCapture(lookID);drag=[e.clientX,e.clientY]}
$('look').onpointermove=e=>{if(e.pointerId===lookID&&drag){turn(e.clientX-drag[0],e.clientY-drag[1],true);drag=[e.clientX,e.clientY]}}
$('look').onlostpointercapture=()=>{lookID=null;drag=null}
$('act').onpointerdown=e=>{
 $('act').setPointerCapture(e.pointerId)
 if(role()==='deer'){keys.add('KeyE');input()}
 else begin('touch')
 dragAim=[e.clientX,e.clientY]
}
let dragAim=null
$('act').onpointermove=e=>{
 if(ctrl.hold==='touch'&&dragAim){
  turn(e.clientX-dragAim[0],e.clientY-dragAim[1],true)
  dragAim=[e.clientX,e.clientY]
 }
}
$('act').onpointerup=()=>end('touch')
$('act').onlostpointercapture=()=>{
 if(keys.delete('KeyE'))input()
 dragAim=null
 if(ctrl.claw==='touch')end('touch')
 if(ctrl.hold==='touch')cancelDraw()
}
$('leap').onpointerdown=()=>input({jump:true})
$('call').onpointerdown=()=>input({call:true})
addEventListener('resize',()=>view?.resize())
const names={seer:'猎人',deer:'伪鹿',spirit:'林灵',out:'观战中'}
const pos=u=>({x:u[0],z:u[1]})
function arrow(a,b){
 const d=delta(bearing(a,b)-ctrl.yaw)
 return ['↑','↗','→','↘','↓','↙','←','↖'][((Math.round(d*4/Math.PI)%8)+8)%8]+' '+(dist(a,b)<5?dist(a,b).toFixed(1):Math.round(dist(a,b)))+' 米'
}
function hud(f){
 const r=role(),me=pos(f.units[f.me]),night=!!f.gate,ready=f.phase==='ready',seer=r==='seer',deer=r==='deer'
 let [food,energy,wait,call]=f.stats,t=Math.max(0,Math.ceil(f.time))
 txt('role',names[r])
 txt('period',ready?'准备':night?'夜幕':'白昼')
 txt('timer','0'+Math.floor(t/60)+':'+String(t%60).padStart(2,'0'))
 txt('remain',night?(seer?'存活至天亮':'击败猎人'):'伪鹿 × '+f.left)
 if($('food').value!==food)$('food').value=food
 if($('energy').value!==energy)$('energy').value=energy
 $('foodBar').hidden=!deer;$('reticle').hidden=!seer||night;$('act').hidden=(seer&&night)||r==='out';$('call').hidden=!deer&&r!=='spirit'
 const focus=night?f.health??100:f.focus??100
 txt('barTitle',night?'猎人生命':'猎人理智')
 $('spiritBar').classList.toggle('life',night)
 $('spiritBar').classList.toggle('guard',night&&t>32)
 if($('focus').value!==focus)$('focus').value=focus
 $('spiritBar').classList.toggle('low',focus<=30)
 $('meter').hidden=!ctrl.hold
 $('power').style.transform='scaleX('+(ctrl.charge||0)+')'
 $('reticle').classList.toggle('charged',ctrl.charge>=1)
 $('intro').hidden=!ready
 if(ready){
  let s=names[r]+'　'+t+'<small>'+(seer?'野鹿只慢走，听咀嚼声和喷射声':'听脚步避开猎人，按 E 立即进食')+'</small>'
  if($('intro').innerHTML!==s)$('intro').innerHTML=s
 }
 let act=deer?'进食':seer?ctrl.hold?'松开发射':'蓄力':'挥爪'
 txt('act',r==='spirit'&&t>32?'保护中':wait>0?Math.ceil(wait)+' 秒':act)
 txt('call',call>0?Math.ceil(call)+' 秒':deer?'火箭喷射':'冲刺')
 let hints=deer?'E 低头 / 进食　 Q 火箭喷射'+(call?' '+Math.ceil(call)+'s':''):r==='out'?'已阵亡 · 观战猎人':seer&&night?'抵达灯塔或撑到天亮':seer?(wait?'光箭恢复　'+wait.toFixed(1)+'s':ctrl.hold?'松开发射　右键 聚焦':'按住左键 / F 蓄力　右键 聚焦'):'左键 / F '+act+(wait?' '+wait.toFixed(1)+'s':'')
 if(r==='spirit')hints+='　Q 冲刺'+(call?' '+Math.ceil(call)+'s':'')
 txt('keys',hints+(r==='out'?'':'\n空格 跳跃　P 菜单'))
 let msg='',guide=''
 if(r==='out')guide='你已阵亡，等待本局结束'
 else if(night){
  let target=seer?f.gate:pos(f.units.find(u=>u[3]==='seer'))
  guide=(seer?'抵达灯塔　':'猎人　')+arrow(me,target)+(seer?'':' · 灯塔 '+arrow(me,f.gate))
  if(t>32)msg='猎人保护中 · '+(t-32)
  else if(!seer&&!wait&&dist(me,target)<=2.65){
   if(!visible(target,me,view.world,view.m))msg='绕过障碍物'
   else msg=coarse?'按住挥爪':'按住左键 / F 一击击杀'
  }
 }else if(deer){
  let b,nearest=Infinity
  for(let i=0;i<view.world.fruit.length;i++){
   if(f.fruit[i]!=='1')continue
   const p=view.world.fruit[i],d2=(me.x-p.x)**2+(me.z-p.z)**2
   if(d2<nearest){b=p;nearest=d2}
  }
  if(b&&(food<55||nearest<9))guide=nearest<6.25?'停下按一次进食键':'浆果　'+arrow(me,b)
  if(food<=25)msg=(f.stats[4]>0?'还有 '+Math.ceil(f.stats[4])+' 秒饿死':'饱腹不足')+(coarse?' · 找浆果，停下进食':' · 找浆果，停下按 E 进食')
 }else{
  let v=f.units.find(u=>u[7]&&u[3]==='deer')
  if(v&&dist(me,pos(v))<16)guide='腹鸣　'+arrow(me,pos(v))
 }
 if(!coarse&&!document.pointerLockElement&&!page&&!msg&&ready)msg='移动鼠标转向 · 点击画面可锁定鼠标'
 if(coarse&&innerWidth<innerHeight)msg='建议横屏游玩'
 txt('guide',guide);txt('tips',msg)
}
// Apply the local input immediately, then reconcile against authoritative LAN positions.
function predict(f,dt){
 const u=f.units[f.me],kind=u[3]
 if(!localMotion||localMotion.kind!==kind){
  localMotion={x:u[0],z:u[1],kind}
 }
 const p=localMotion
 if(f.phase==='ready'||kind==='out'){p.x=u[0];p.z=u[1];return p}
 const age=clamp((performance.now()-f.arrived)*.001,0,.11)
 let x=Number(keys.has('KeyD'))-Number(keys.has('KeyA'))+stick.x
 let z=Number(keys.has('KeyW'))-Number(keys.has('KeyS'))+stick.z
 const size=Math.min(1,Math.hypot(x,z))
 const a=u[4]>10?ctrl.yaw:ctrl.yaw+Math.atan2(x,z)
 let speed=(kind==='seer'?4.35:kind==='spirit'?6.55:1.95)*size
 if(ctrl.hold)speed=Math.min(speed,2.4)
 if(u[4]>10)speed=u[4]
 if(page||!online()||performance.now()-f.arrived>300)speed=0
 const vx=Math.sin(a)*speed,vz=-Math.cos(a)*speed
 const step=Math.min(.05,dt)
 if(speed)walk(p,vx*step,vz*step,view.world.objects)
 const gapX=u[0]+vx*(age+.028)-p.x,gapZ=u[1]+vz*(age+.028)-p.z
 const error=Math.hypot(gapX,gapZ)
 // Ignore sub-frame packet jitter while walking. Settle exactly on release.
 const deadZone=speed?speed*.02:0
 let correction=error>2.8?1:(1-Math.exp(-step*(error>.68?19:6)))*Math.max(0,1-deadZone/Math.max(error,.001))
 if(!speed&&u[4]>0&&error<.5)correction=0
 if(error>.003&&correction>0)walk(p,gapX*correction,gapZ*correction,view.world.objects)
 p.angle=speed?a:u[2];p.speed=speed||u[4]
 return p
}
let last=performance.now(),foot=0,bird=0
function draw(now){
 requestAnimationFrame(draw)
 let dt=clamp((now-last)/1000,.001,.1);last=now
 if(!playing||!frame)return
 if(frame.phase==='over'){
  if(ctrl.ending){view.draw(frame,ctrl,dt);hud(frame)}
  return
 }
 applyLook(dt)
 if(edgeX&&!page&&!document.pointerLockElement)ctrl.yaw=delta(ctrl.yaw+edgeX*dt*2.55*Number($('sens').value))
 if(keys.has('ArrowLeft'))ctrl.yaw-=dt*2
 if(keys.has('ArrowRight'))ctrl.yaw+=dt*2
 if(keys.has('ArrowUp'))ctrl.pitch=Math.min(1,ctrl.pitch+dt)
 if(keys.has('ArrowDown'))ctrl.pitch=Math.max(-1,ctrl.pitch-dt)
 if(ctrl.hold&&frame.phase!=='day')cancelDraw()
 if(ctrl.hold)ctrl.charge=clamp((now-ctrl.since)/820,0,1)
 ctrl.local=predict(frame,dt)
 mixField(ctrl.local,ctrl.yaw,frame.units)
 view.draw(frame,ctrl,dt)
 if(ctrl.hold||ctrl.hud!==frame||ctrl.wasHeld){hud(frame);ctrl.hud=frame;ctrl.wasHeld=!!ctrl.hold}
 let speed=frame.units[frame.me][4]
 if(role()!=='seer'&&speed>0&&speed<10&&now>foot){beep(108,.15,.026,44,'triangle');foot=now+Math.max(210,800/speed)}
 if(now>bird&&frame.phase==='day'){
  bird=now+4500+Math.random()*7500
  beep(1150,.28,.021,1850);beep(1620,.19,.015,1100,'sine',.24)
 }
}
requestAnimationFrame(draw)
