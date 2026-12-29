// Run from the project directory after building. The host only listens on loopback.
const {spawn}=require('node:child_process'),path=require('node:path')
const game=path.resolve(process.argv[2]||'../Weilu-2.8.0/伪鹿.exe')
const dir=path.resolve(path.dirname(game),'伪鹿_Data/StreamingAssets/Host')
const WebSocket=require(path.join(dir,'ws/index.js'))
const server=spawn(path.join(dir,'node.exe'),['server.mjs'],{cwd:dir,windowsHide:true,
 env:{...process.env,WILD_SOLO:'1',WILD_PORT:'18789',WILD_TEST_LAN:'1',WILD_PARENT:''+process.pid}})
let player
server.stdout.once('data',()=>{
 const w=new WebSocket('ws://127.0.0.1:18789/')
 w.on('open',()=>w.send(JSON.stringify({t:'create',name:'松谷营地',o:{map:2}})))
 w.on('message',data=>{
  if(JSON.parse(data).t!=='welcome'||player)return
  const log=path.resolve('Browse.log')
  player=spawn(game,['-screen-width','1600','-screen-height','900','-screen-fullscreen','0','-wildBrowse','-logFile',log],{cwd:path.dirname(game)})
  player.on('exit',code=>{
   console.log('Room browser exit',code,log)
   process.exitCode=code??1;w.close();server.kill()
  })
 })
})
server.on('exit',()=>{if(!player)process.exitCode=1})
setTimeout(()=>{if(!player){server.kill();process.exitCode=1}},9000).unref()
