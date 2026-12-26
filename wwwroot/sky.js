'use strict'
const el=q=>document.querySelector(q),canvas=el('#screen'),msg=el('#msg')
let ctx=canvas.getContext('2d',{alpha:false})
const id=new URLSearchParams(location.search).get('id'),ticket=new URLSearchParams(location.hash.slice(1)).get('film')
const mint='#62efd4',cream='#f5fbff',muted='#a6c5d6',gold='#ffd298'
let polygons,cities,D,points=[],duration=0,seconds=0,paused=false,previous=0,rendering=false,photos=[],route=[]
const icon=new Image();icon.src='/WorldTourPilot.ico'
const rad=Math.PI/180,clamp=(n,a,b)=>Math.max(a,Math.min(n,b)),wrap=a=>((a+540)%360)-180
const num=n=>Math.round(n).toLocaleString('de-DE'),pad=n=>String(Math.floor(n)).padStart(2,'0')
function time(t){return pad(t/3600)+':'+pad((t/60)%60)+':'+pad(t%60)}
function distance(a,b){return 6880*Math.asin(Math.min(1,Math.hypot(Math.sin(rad*(a.x-b.x)/2),Math.sqrt(Math.max(0,Math.cos(rad*a.x)*Math.cos(rad*b.x)))*Math.sin(rad*(a.y-b.y)/2))))}
function text(value,x,y,size,color=cream,weight=500,align='left',max=1700){
 ctx.fillStyle=color;ctx.textAlign=align;ctx.font=weight+' '+size+'px "Segoe UI",Arial,sans-serif';ctx.fillText(String(value),x,y,max)
}
function line(x1,y1,x2,y2,color,width=2){
 ctx.strokeStyle=color;ctx.lineWidth=width;ctx.beginPath();ctx.moveTo(x1,y1);ctx.lineTo(x2,y2);ctx.stroke()
}
function dot(x,y,r,color){ctx.fillStyle=color;ctx.beginPath();ctx.arc(x,y,r,0,Math.PI*2);ctx.fill()}
function sun(p){
 if(!p.day)return ''
 const decl=-23.44*rad*Math.cos(2*Math.PI*(p.day+10)/365)
 const alt=Math.asin(Math.sin(p.x*rad)*Math.sin(decl)+Math.cos(p.x*rad)*Math.cos(decl)*Math.cos((p.utc/240+p.y-180)*rad))/rad
 return 'Sonnenhöhe '+Math.round(alt)+'°'
}
function interpolate(t){
 if(!points.length)return D.position||D.next?.a||{x:48,y:11}
 let i=points.findIndex(p=>p.t>t)
 if(i<1)return i===0?points[0]:points.at(-1)
 let a=points[i-1],b=points[i],f=(t-a.t)/(b.t-a.t)
 let p={...a,x:a.x+(b.x-a.x)*f,y:wrap(a.y+wrap(b.y-a.y)*f)}
 for(let k of ['alt','speed','temp'])p[k]+=f*(b[k]-a[k])
 p.heading+=f*wrap(b.heading-a.heading)
 p.utc=(p.utc+f*((b.utc-p.utc+86400)%86400)+86400)%86400
 return p
}
const base=document.createElement('canvas');base.width=1920;base.height=1080
let mapKey='',project
function map(p,a,b,near){
 let dx=wrap((b||p).y-a.y),dy=(b||p).x-a.x
 let cx=near?Math.round(p.x*2)/2:a.x+dy/2,cy=near?Math.round(p.y*2)/2:wrap(a.y+dx/2)
 const ratio=Math.max(.24,Math.cos(cx*rad))
 let scale=near?120:Math.min(170,1240/(Math.abs(dx)*ratio+1),430/(Math.abs(dy)+.8))
 if(!b&&!near){cx=p.x;cy=p.y;scale=28}
 const key=[cx,cy,scale].join()
 if(key!==mapKey){
  mapKey=key;project=(x,y)=>[960+wrap(y-cy)*ratio*scale,545-(x-cx)*scale]
  const g=base.getContext('2d'),bg=g.createLinearGradient(0,0,1400,950)
  bg.addColorStop(0,'#112e48');bg.addColorStop(1,'#072338');g.fillStyle=bg;g.fillRect(0,0,1920,1080)
  g.fillStyle='#19485a';g.strokeStyle='#386779';g.lineWidth=1.3
  for(const [bounds,coords] of polygons){
   const [lo,hi,left,right]=bounds
   if(lo>cx+600/scale||hi<cx-600/scale||Math.abs(wrap((left+right)/2-cy))>(right-left)/2+980/scale/ratio)continue
   const off=wrap((left+right)/2-cy)-(left+right)/2
   g.beginPath()
   for(let i=0;i<coords.length;i+=2)g.lineTo(960+(coords[i]+off)*ratio*scale,545-(coords[i+1]-cx)*scale)
   g.closePath();g.fill();g.stroke()
  }
  g.strokeStyle='#a1e5e815';g.lineWidth=1
  for(let i=0;i<1920;i+=120){g.beginPath();g.moveTo(i,0);g.lineTo(i,1080);g.moveTo(0,i);g.lineTo(1920,i);g.stroke()}
  const occupied=[]
  g.font='24px "Segoe UI",Arial';g.fillStyle='#8eb0c4'
  for(const [name,y,x] of cities){
   let [u,v]=project(x,y)
   if(u<60||v<260||u>1790||v>805||occupied.some(([j,k])=>Math.abs(u-j)<210&&Math.abs(v-k)<58))continue
   if([a,b].some(z=>z&&Math.hypot(u-project(z.x,z.y)[0],v-project(z.x,z.y)[1])<145))continue
   occupied.push([u,v]);g.fillText('· '+name,u,v,188)
  }
 }
 ctx.drawImage(base,0,0)
 ctx.save();ctx.beginPath();ctx.rect(0,225,1920,617);ctx.clip()
 function path(coords,col,dash){
  ctx.beginPath();ctx.strokeStyle=col;ctx.lineWidth=dash?3:6;ctx.setLineDash(dash?[13,12]:[])
  let prev
  for(const q of coords){let [x,y]=project(q.x,q.y);if(prev==null||Math.abs(x-prev)>ratio*scale*180)ctx.moveTo(x,y);else ctx.lineTo(x,y);prev=x}
  ctx.stroke();ctx.setLineDash([])
 }
 if(b)path([a,...D.log.path.map(([x,y])=>({x,y})),b],'#c1d5e6aa',true)
 if(route.length)path([a,...route,p],mint,false)
 else if(b)path([p,b],'#edf7ff99',true)
 for(const q of [a,b])if(q?.code){
  let [x,y]=project(q.x,q.y);dot(x,y,13,'#052539');dot(x,y,8,gold)
  text(q.code,x,y>730?y-24:y+44,27,cream,700,'center')
 }
 let [x,y]=project(p.x,p.y)
 if(D.flight){
  ctx.translate(x,y);ctx.rotate((p.heading??0)*rad)
  ctx.shadowBlur=15;ctx.shadowColor='#002036'
  ctx.fillStyle=cream;ctx.fill(new Path2D('M0 -46 Q6 -45 6 -33 L7 -10 41 13 41 20 6 10 5 31 16 40 16 44 0 40 -16 44 -16 40 -5 31 -6 10 -41 20 -41 13 -7 -10 -6 -33 Q-6 -45 0 -46'))
 }
 ctx.restore()
}
function draw(t,film=false){
 const f=D.flight,waiting=!f,old=f&&!f.hasSky&&!!id,p=interpolate(t)
 const a=f?.a||(!f?D.next?.a:null)||p,b=D.end||(!f?D.next?.b:null)
 let phase=p.view||(waiting?'Reiseplan':old?'Flugspur':'Am Boden')
 const pct=duration?clamp(t/duration,0,1):0
 let near=film?pct>.22&&pct<.45:phase==='Panorama'
 route=points.filter(v=>v.t<=t)
 map(p,a,b,near)
 let photo=null
 if(photos.length&&id){
  if(film){
   const slot=(pct-.16)*photos.length/.70
   if(slot>=0&&slot<photos.length&&slot%1<Math.min(.58,photos.length*.14))photo=photos[Math.floor(slot)]
  }else photo=photos.find(v=>Math.abs(v.t-t)<Math.min(50,duration/30))
 }
 if(photo?.img){
  const img=photo.img,k=Math.min(1920/img.width,618/img.height),w=k*img.width,h=k*img.height
  ctx.fillStyle='#051627ee';ctx.fillRect(0,224,1920,620);ctx.drawImage(img,(1920-w)/2,534-h/2,w,h)
  ctx.fillStyle='#061725dc';ctx.fillRect(38,756,380,62);text(photo.reason,60,797,28,cream,600,'left',335)
 }
 const shade=ctx.createLinearGradient(0,0,0,1080)
 shade.addColorStop(0,'#041728');shade.addColorStop(.21,'#041728f2');shade.addColorStop(.215,'#04172800');shade.addColorStop(.75,'#04172800');shade.addColorStop(.79,'#041728');shade.addColorStop(1,'#041728');ctx.fillStyle=shade;ctx.fillRect(0,0,1920,1080)
 if(icon.naturalWidth)ctx.drawImage(icon,68,31,64,64)
 text('SkyView',151,80,40,cream,700)
 text('WORLD TOUR PILOT    /    '+(film?'REISEFILM':id?'RÜCKBLICK':waiting?'NÄCHSTE ETAPPE':'LIVE'),376,75,24,mint,600)
 text(phase,1850,78,32,gold,600,'right')
 text((a.name||'Unterwegs')+'   →   '+(b?.name||'Freier Flug'),68,176,61,cream,600,'left',1290)
 text((a.code||'—')+'    /    '+(b?.code||'—'),1850,168,34,muted,600,'right')
 if(!photo){
  const title=waiting?D.status:old?'Archiv · keine Telemetrie':p.hint||((near||phase==='Flugdaten')?sun(p):'')
  if(title){ctx.fillStyle='#071e32eb';ctx.fillRect(56,745,710,64);text(title,80,788,30,cream,500,'left',650)}
 }
 let remain=b?distance(p,b):null
 let prog=id?pct:b?1-remain/Math.max(1,distance(a,b)):0
 line(70,851,1850,851,'#2c5061',7);line(70,851,70+1780*clamp(prog,0,1),851,mint,7)
 const eta=remain!=null&&p.speed>100?Math.round(remain/p.speed*60):null
 const data=waiting?[['REISE',D.name],['ETAPPEN',D.done+' / '+D.total],['DISTANZ',D.next?D.next.nm+' NM':'—'],['FLUGZEIT',D.next?D.next.minutes+' min':'—'],['STATUS','Bereit']]:
 [['HÖHE',old?'—':num(p.alt)+' ft'],['ÜBER GRUND',old?'—':num(p.speed*1.852)+' km/h'],['AUSSEN',p.temp==null||old?'—':num(p.temp)+' °C'],['SIM UTC',p.utc==null||old?'—':time(p.utc).slice(0,5)],['BIS ZUM ZIEL',remain==null?'—':num(remain*1.852)+' km']]
 data.forEach(([label,value],i)=>{let x=70+i*365;text(label,x,923,24,muted,600);text(value,x,990,44,cream,600,'left',322)})
 text(waiting?'Flugdaten erscheinen automatisch mit der Simulatorverbindung.':id?'Flugzeit   '+time(t)+'   /   '+time(duration):eta!=null?'Restzeit ca. '+eta+' min bei aktueller Geschwindigkeit und direktem Kurs':D.status,70,1051,24,mint)
 text('Natural Earth   ·   WorldTourPilot',1850,1051,21,muted,400,'right')
}
async function load(){
 const response=await fetch('/api/sky'+(id?'?id='+encodeURIComponent(id):''))
 if(!response.ok)throw Error('Flug nicht gefunden')
 D=await response.json()
 const f=D.flight
 points=D.log.points
 if(!points.length&&f?.track?.length){
  points=f.track.map(([x,y],i)=>({x,y,t:i*f.seconds/Math.max(1,f.track.length-1),view:'Flugspur',heading:0,alt:0,speed:0,temp:0,utc:0}))
 }
 duration=points.at(-1)?.t||0
 if(id){
  const selected=[...f.photos].sort((a,b)=>a.time.localeCompare(b.time))
  const picks=selected.length<=6?selected:Array.from({length:6},(_,i)=>selected[Math.round(i*(selected.length-1)/5)])
  if(f.cover&&selected.some(s=>s.file===f.cover)&&!picks.some(s=>s.file===f.cover))picks[2]=selected.find(s=>s.file===f.cover)
  const files=await Promise.all(picks.map(async shot=>{
   let img=new Image()
   img.src='/api/photo/full/'+encodeURIComponent(shot.file)
   try{await img.decode()}catch{return null}
   const nearest=points.reduce((best,p)=>distance(p,shot)<distance(best,shot)?p:best,points[0]||shot)
   return {...shot,img,t:nearest.t??0}
  }))
  photos=files.filter(Boolean).sort((a,b)=>a.t-b.t)
 }
 if(!id&&D.position&&f&&!f.end){
  const q=D.position
  points.push({...q,t:duration,view:points.at(-1)?.view||'Am Boden',hint:points.at(-1)?.hint})
 }
 msg.hidden=true
}
async function encode(scale=1){
 const w=1920*scale,h=1080*scale,fps=24,length=photos.length>3?48:30
 const config={codec:scale===1?'avc1.420028':'avc1.640033',width:w,height:h,bitrate:scale===1?4500000:13000000,framerate:fps,latencyMode:'realtime',avc:{format:'avc'}}
 if(!window.VideoEncoder||!(await VideoEncoder.isConfigSupported(config)).supported)throw Error('H.264 nicht verfügbar. Edge oder Chrome am Simulator-PC verwenden.')
 const mux=new Mp4Muxer.Muxer({target:new Mp4Muxer.ArrayBufferTarget(),video:{codec:'avc',width:w,height:h},fastStart:'in-memory'})
 let error
 const encoder=new VideoEncoder({output:(c,m)=>mux.addVideoChunk(c,m),error:e=>error=e})
 rendering=true
 try{
  canvas.width=w;canvas.height=h;ctx.setTransform(scale,0,0,scale,0,0)
  encoder.configure(config)
  for(let i=0;i<length*fps;i++){
   if(error)throw error
   if(encoder.encodeQueueSize>=6)await encoder.flush()
   const factor=i/(length*fps-1)
   draw(duration*factor,true)
   const frame=new VideoFrame(canvas,{timestamp:Math.round(i*1e6/fps),duration:Math.round(1e6/fps)})
   encoder.encode(frame,{keyFrame:i%(2*fps)===0});frame.close()
   if(i%24===0){el('#state').textContent='Export '+Math.round(100*factor)+' %';await new Promise(r=>setTimeout(r,8))}
  }
  await encoder.flush();if(error)throw error
  mux.finalize()
  return new Blob([mux.target.buffer],{type:'video/mp4'})
 }finally{
  if(encoder.state!=='closed')encoder.close()
  rendering=false;canvas.width=1920;canvas.height=1080;previous=0
 }
}
async function send(data){
 const r=await fetch('/api/render/'+id,{method:'POST',headers:{'X-WTP':'1','X-Render':ticket},body:data})
 if(!r.ok)throw Error('Speichern fehlgeschlagen: '+r.status)
}
async function start(){
 const [raw,towns]=await (await fetch('/atlas.json')).json()
 cities=towns
 polygons=raw.map(coords=>{
  let low=90,high=-90,left=180,right=-180
  for(let i=0;i<coords.length;i+=2){
   low=Math.min(low,coords[i+1]);high=Math.max(high,coords[i+1]);left=Math.min(left,coords[i]);right=Math.max(right,coords[i])
  }
  return [[low,high,left,right],coords]
 })
 await load()
 if(ticket){await send(await encode());return}
 el('#fs').onclick=()=>document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen?.()
 document.onfullscreenchange=()=>document.body.classList.toggle('hide',!!document.fullscreenElement)
 if(!id){
  const update=async()=>{
   try{await load();draw(duration)}
   catch{msg.hidden=false;msg.textContent='Verbindung unterbrochen · neuer Versuch …'}
   setTimeout(update,2000)
  }
  draw(duration);setTimeout(update,2000);return
 }
 el('main').hidden=false;el('#seek').max=duration
 el('#seek').oninput=e=>{seconds=Number(e.target.value);previous=0}
 el('#play').onclick=()=>{
  if(seconds>=duration)seconds=0
  paused=!paused;el('#play').textContent=paused?'Weiter':'Pause'
 }
 function tick(now){
  if(!rendering){
   if(!paused&&previous)seconds=Math.min(duration,seconds+(now-previous)/1000*Number(el('#speed').value))
   if(seconds>=duration){paused=true;el('#play').textContent='Neustart'}
   previous=now;el('#seek').value=seconds;el('#clock').textContent=time(seconds)
   draw(seconds)
  }
  requestAnimationFrame(tick)
 }
 requestAnimationFrame(tick)
 const check=async()=>{
  const data=await (await fetch('/api/sky?id='+id)).json()
  if(!rendering)el('#state').textContent=data.job||''
  if(data.job==='Bereit'){
   el('#download').href='/api/film/'+id;el('#download').hidden=false
  }else if(data.job&&!data.job.startsWith('Video ausstehend'))setTimeout(check,5000)
 }
 check()
 if(window.VideoEncoder){
  el('#manual').hidden=false;el('#manual').onclick=async()=>{
   if(rendering)return
   try{
    let blob=await encode(confirm('In 4K speichern? Abbrechen wählt Full HD.')?2:1)
    const a=document.createElement('a');a.href=URL.createObjectURL(blob);a.download='SkyView-'+id.slice(0,8)+'.mp4';a.click();setTimeout(()=>URL.revokeObjectURL(a.href),30000);el('#state').textContent='Gespeichert'
   }catch(e){el('#state').textContent=e.message}
  }
 }
}
start().catch(e=>{msg.hidden=false;msg.textContent=e.message;if(ticket)send(String(e))})
