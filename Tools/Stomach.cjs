// Original mono effect. Filtered turbulence, two moving cavity resonances and
// irregular liquid pops. No external audio, recordings or dependencies.
const fs=require('node:fs'),path=require('node:path')
const sr=24000,tau=2*Math.PI,N=Math.floor(sr*1.94)
let seed=76541
function rand(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296}
const wave=new Float32Array(N)
const env=(t,c,w)=>Math.exp(-(((t-c)/w)**2))
function chamber(){
 let a=0,b=0
 return (v,hz,r)=>{const p=(2*r*Math.cos(hz*tau/sr))*a-r*r*b+v*(1-r);b=a;a=p;return p}
}
const deep=chamber(),mid=chamber(),top=chamber()
let grain=0,rumble=0
for(let i=0;i<N;i++){
 const t=i/sr,swirl=Math.sin(16*t+2*Math.sin(7*t))+.6*Math.sin(t*41)
 const amp=.56*env(t,.3,.16)+.94*env(t,.76,.25)+.47*env(t,1.29,.19)+.31*env(t,1.6,.11)
 grain+=.026*(rand()*2-1-grain)
 rumble+=.011*(rand()*2-1-rumble)
 const f=103+22*swirl+60*rumble+14*env(t,.65,.2)
 const n=rand()-.5
 wave[i]=amp*(.46+Math.abs(grain)*2)*(.85*deep(n,f,.991)+1.18*mid(n,f*1.68+12,.985)+.67*top(n,311+76*swirl,.974))
}
for(let j=0;j<40;j++){
 const start=Math.floor((.19+1.44*rand())*sr),dur=.025+.07*rand(),f=88+rand()*187
 let ph=0
 const amp=.02+.091*rand()
 for(let i=0;i<sr*dur;i++){
  let x=i/(sr*dur)
  ph+=tau*f*(.76+.77*x)/sr
  wave[i+start]+=amp*Math.sin(ph)*Math.sin(Math.PI*x)*Math.exp(-x*3)
 }
}
const b=Buffer.alloc(44+2*N)
b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8)
b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22)
b.writeUInt32LE(sr,24);b.writeUInt32LE(sr*2,28);b.writeUInt16LE(2,32)
b.writeUInt16LE(16,34);b.write('data',36);b.writeUInt32LE(2*N,40)
const peak=wave.reduce((m,x)=>Math.max(m,Math.abs(x)),0)
for(let i=0;i<N;i++)b.writeInt16LE(Math.round(26100*Math.tanh(wave[i]/peak*1.6)),44+2*i)
fs.writeFileSync(path.join(__dirname,'../Assets/StreamingAssets/Host/web/stomach.wav'),b)
