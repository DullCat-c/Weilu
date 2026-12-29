import dgram from 'node:dgram'
import http from 'node:http'
import {spawn} from 'node:child_process'
import {networkInterfaces} from 'node:os'
import {readFile} from 'node:fs'
import {randomUUID,randomInt} from 'node:crypto'
import {WebSocketServer} from './ws/wrapper.mjs'
import {Match,options} from './match.mjs'
const port=Number(process.env.WILD_PORT)||8733
const lan=Object.values(networkInterfaces()).flat().filter(n=>n.family==='IPv4'&&!n.internal&&!n.address.startsWith('169.254.')).map(n=>n.address).sort((a,b)=>Number(b.startsWith('192.168.'))-Number(a.startsWith('192.168.')))
const rooms=new Map()
// The UDP packet carries only the public lobby listing. The receiver uses
// the datagram source as the host and joins through the existing WebSocket.
function listings(){
 const list=[]
 for(const r of rooms.values()){
  if(r.solo||r.game||!r.people[0]?.s||r.people.length>=10)continue
  list.push({t:'weilu-lan-27',name:r.people[0].name,code:r.code,port,map:r.o.map,count:r.people.length})
 }
 return list
}
function advertise(){
 const local=process.env.WILD_SOLO==='1'
 if(local&&process.env.WILD_TEST_LAN!=='1')return
 const socket=dgram.createSocket('udp4')
 socket.on('error',err=>console.warn('LAN discovery:',err.message))
 socket.bind(0,local?'127.0.0.1':'0.0.0.0',()=>{
  if(!local)try{socket.setBroadcast(true)}catch(err){console.warn(err.message)}
  setInterval(()=>{
   const list=listings()
   if(!list.length)return
   const hosts=new Set(['127.0.0.1'])
   if(!local)for(const n of Object.values(networkInterfaces()).flat()){
    if(n.family!=='IPv4'||n.internal||n.netmask==='255.255.255.255')continue
    const mask=n.netmask.split('.')
    hosts.add(n.address.split('.').map((x,i)=>Number(x)|(255^Number(mask[i]))).join('.'))
   }
   for(const r of list){
    const bytes=Buffer.from(JSON.stringify(r))
    for(const host of hosts)socket.send(bytes,48742,host,()=>{})
   }
  },850).unref()
 })
 socket.unref()
}
const app=http.createServer((req,res)=>{
 let file=req.url.split('?')[0].slice(1)||'index.html'
 let type={html:'text/html',css:'text/css',mjs:'text/javascript',js:'text/javascript',png:'image/png',wav:'audio/wav',svg:'image/svg'}[file.split('.').pop()]
 if(!type||!/^[-.\w]+$/.test(file))return res.writeHead(404).end()
 readFile(new URL('./web/'+file,import.meta.url),(err,bytes)=>{
  if(err)return res.writeHead(404).end()
  res.writeHead(200,{'Content-Type':type.startsWith('text/')?type+'; charset=utf-8':type,'Cache-Control':file.includes('.min.')||file.endsWith('.png')?'public, max-age=86400':'no-cache','X-Content-Type-Options':'nosniff'})
  res.end(bytes)
 })
})
const wss=new WebSocketServer({server:app,maxPayload:2048,verifyClient:({origin,req})=>!origin||origin==='http://'+req.headers.host})
// ws also forwards the HTTP server's listen errors. The HTTP handler below
// deals with a second launch by opening the existing lobby.
wss.on('error',err=>{if(err.code!=='EADDRINUSE')console.error(err.message)})
const send=(s,m)=>{if(s?.readyState===1&&s.bufferedAmount<128000)s.send(JSON.stringify(m))}
const tell=(r,m)=>r.people.forEach(p=>send(p.s,m))
const meta=r=>({t:'room',code:r.code,solo:r.solo,people:r.people.map(({id,name,s,score})=>({id,name,online:!!s,score})),o:r.o,index:r.index,playing:!!r.game,seer:r.game?.seer})
function leave(p){
 const r=p.r
 if(!r)return
 if(p.s)p.s.p=null
 p.r=null
 if(r.game&&r.game.phase!=='over')r.game.end('draw',p.name+' 已退出，对局中止')
 r.people=r.people.filter(v=>v!==p)
 if(!r.people.length)rooms.delete(r.code)
 else tell(r,meta(r))
}
function start(r){
 if(r.people.some(p=>!p.s)||r.people.length<2&&!r.solo)return send(r.people[0].s,{t:'error',msg:'请等待其他玩家加入或重连'})
 if(r.game&&r.game.phase!=='over')return
 r.game=new Match(r.people,r.o,r.index++,(msg,sound,id,bite)=>{
  if(sound==='eat'&&bite){
   for(const p of r.people){
    const ear=r.game.units.find(u=>u.id===p.id)
    if(!ear||ear.kind==='out'||Math.hypot(ear.x-bite.x,ear.z-bite.z)>=30)continue
    send(p.s,{t:'bite',...bite,self:id===p.id})
   }
  }
  for(const p of r.people)if(!id||p.id===id)send(p.s,{t:'event',msg,sound})
 },(source,cue)=>{
  // The jet travels up to twelve metres after ignition. Clients follow that
  // unit and apply the audible range throughout the burst.
  const reach=cue.range+(cue.sound==='jet'?12:0)
  for(const p of r.people){
   const ear=r.game.units.find(u=>u.id===p.id)
   if(!ear||ear.kind==='out'||Math.hypot(ear.x-source.x,ear.z-source.z)>=reach)continue
   send(p.s,{t:'trail',...cue,x:source.x,z:source.z,self:p.id===source.id})
  }
 })
 r.finished=false;tell(r,meta(r))
}
function receive(s,m){
 let p=s.p,r=p?.r
 const error=msg=>send(s,{t:'error',msg})
 if(!r){
  if(m.t==='browse')return send(s,{t:'rooms',list:listings()})
  if(m.t==='resume'){
   r=rooms.get(m.code)
   p=r?.people.find(v=>v.token===m.token)
   if(!p)return error('房间已失效或已在其他窗口登录')
   // The browser may reconnect before the old TCP connection times out.
   // Transfer the seat once and prevent the previous socket from removing it.
   if(p.s){
    const old=p.s
    old.p=null
    old.close(4001,'Session transferred')
    p.token=randomUUID()
   }
  }else{
   if(!['create','join','solo'].includes(m.t))return
   if(m.t==='join'){
    r=rooms.get(m.code)
    if(!r||r.solo)return error('房间已关闭，请刷新列表')
    if(r.game)return error('对局进行中，请等房主返回大厅')
    if(r.people.length>=10)return error('房间已满')
   }else{
    let code
    do{code=String(randomInt(100000,1000000))}while(rooms.has(code))
    r={code,people:[],solo:m.t==='solo',o:options(m.o),index:0}
    rooms.set(code,r)
   }
   let name=String(m.name||'').replace(/[^\p{L}\p{N}_ -]/gu,'').trim().slice(0,12)||'访客'+randomInt(100,1000)
   if(r.people.some(v=>v.name===name))name+='#'+(r.people.length+1)
   p={id:randomUUID(),token:randomUUID(),name,score:0,r}
   r.people.push(p)
  }
  s.p=p;p.s=s
  send(s,{t:'welcome',id:p.id,token:p.token,code:r.code})
  tell(r,meta(r))
  if(m.t==='solo')start(r)
  return
 }
 if(m.t==='leave'){leave(p);send(s,{t:'bye'});return}
 if(m.t==='input'){r.game?.input(p.id,m);return}
 if(p!==r.people[0])return
 if(m.t==='settings'&&!r.game){r.o=options(m.o);tell(r,meta(r))}
 if(m.t==='start')start(r)
 if(m.t==='lobby'&&r.game?.phase==='over'){r.game=null;tell(r,meta(r))}
}
wss.on('connection',s=>{
 s.live=true
 s.on('pong',()=>s.live=true)
 send(s,{t:'hello',lan,port})
 s.on('message',data=>{
  try{let m=JSON.parse(data);if(m&&typeof m.t==='string')receive(s,m)}catch(e){if(!(e instanceof SyntaxError))console.error(e)}
 })
 s.on('error',()=>s.terminate())
 s.on('close',()=>{if(s.p){s.p.s=null;s.p.until=Date.now()+30000;tell(s.p.r,meta(s.p.r))}})
})
setInterval(()=>{for(let s of wss.clients){if(!s.live)s.terminate();else{s.live=false;s.ping()}}},8000)
let tick=0,last=performance.now(),carry=0
// Keep physics on fixed steps even when Windows coalesces timer callbacks.
setInterval(()=>{
 const now=performance.now()
 carry+=Math.min(.5,(now-last)/1000)
 last=now
 let steps=Math.floor(carry*30)
 if(!steps)return
 carry-=steps/30
 const before=tick
 tick+=steps
 for(let r of rooms.values()){
  for(let p of r.people.slice())if(!p.s&&Date.now()>p.until)leave(p)
  if(!r.game||!r.people.length)continue
  let g=r.game
  for(let i=0;i<steps;i++)g.tick(1/30)
  const ended=g.phase==='over'&&!r.finished
  if(ended){
   r.finished=true
   for(let p of r.people)if(g.win!=='draw'&&((p.id===g.seer)===(g.win==='seer')))p.score++
   tell(r,meta(r))
  }
  const interval=r.finished?15:2
  if(ended||Math.floor(before/interval)!==Math.floor(tick/interval)){
   let frame=g.frame()
   r.people.forEach(p=>send(p.s,{...frame,me:g.units.findIndex(u=>u.id===p.id),stats:g.stats(p.id)}))
  }
 }
},12)
function openMenu(){
 if(process.argv.includes('--open')&&process.platform==='win32'){
  const opener=spawn('explorer.exe',['http://127.0.0.1:'+port+'/'],{windowsHide:true,stdio:'ignore'})
  opener.on('error',()=>console.log('Open the local link above in your browser.'))
  opener.unref()
 }
}
app.on('error',async e=>{
 if(e.code==='EADDRINUSE'){
  try{
   let page=await fetch('http://127.0.0.1:'+port+'/',{signal:AbortSignal.timeout(2000)})
   if((await page.text()).includes('伪鹿 · FALSE STAG')){
    console.log('Weilu already running.');openMenu();process.exit(0)
   }
  }catch{}
 }
 console.error(e.message);process.exit(1)
})
const parent=Number(process.env.WILD_PARENT)
if(parent>0)setInterval(()=>{
 try{process.kill(parent,0)}catch(e){if(e.code==='ESRCH')process.exit(0)}
},3000).unref()
app.listen(port,process.env.WILD_SOLO==='1'?'127.0.0.1':'0.0.0.0',()=>{
 console.log('伪鹿 | http://localhost:'+port)
 lan.forEach(ip=>console.log('LAN      | http://'+ip+':'+port))
 advertise();openMenu()
})
