const clockLabel=ms=>[Math.floor(ms/3600000),Math.floor(ms/60000)%60,Math.floor(ms/1000)%60].map(pad).join(':')
async function switchReplay(enabled){
 if(enabled&&!confirm('Flugerkennung und Aufnahme bis zum Ende des Replay-Modus pausieren?'))return
 try{await post('replay/'+enabled)}catch{toast('Flugerkennung konnte nicht umgeschaltet werden. Eine laufende Aufnahme erst abschließen.')}
}
async function removeRecording(i){
 if(confirm('Aufzeichnung und Messwerte endgültig löschen? Reiseeintrag und Fotos bleiben erhalten.'))await post('rec/'+i+'/remove')
}
async function launchDolly(i){
 const part=$('#clip').value
 const response=await fetch('/api/rec/'+i+'/launch/'+part,{method:'POST',headers:{'X-WTP':'1'}})
 if(response.ok){await load();toast('In Sky Dolly die markierte CSV als Flight Recorder importieren.')}
 else if(response.status===404)toast('SkyDolly.exe fehlt unter %USERPROFILE%\\Tools\\SkyDolly. Alternativ CSV herunterladen.')
 else if(response.status===409)toast('Erst die laufende Aufnahme am Gate abschließen.')
 else {await load();toast('Start fehlgeschlagen. Bitte Replay-Modus prüfen.')}
}
async function recordingPanel(i){
 const node=$('#recording')
 if(!node)return
 const d=await api('rec/'+i)
 if(!node.isConnected)return
 if(d.count<2){node.innerHTML='<small>Keine auswertbare Aufnahme. Neue Aufzeichnungen beginnen beim Rollen.</small>';return}
 const p=d.points, end=p.at(-1)[0],l=d.landing
 const m=x=>x==null?'–':num(x)+' m'
 const parts=[['all','Gesamter Flug'],...(d.start!=null?[['start','Start']]:[]),...(d.end!=null?[['landing','Landung']]:[])]
 const prefix='/api/rec/'+i+'/'
 const metrics=['Höhe · ft','IAS · kt','Vertikalgeschwindigkeit · ft/min','Pitch · °','Bank · °','Schubhebel 1 · %','Schubhebel 2 · %']
 node.innerHTML=`<div class="row spread">${tag('Flight Recorder')}<small>${clockLabel(end)} · ${num(d.count)} Messpunkte · ${(d.bytes/1048576).toFixed(2)} MB</small></div>
 ${l?`<h2>Landung ${l.runway?'· RWY '+esc(l.runway):''}</h2>
 ${stats([['IAS',num(l.ias)+' kt'],['Sinkrate',num(l.vs)+' ft/min'],['Spitze · 1 s',l.peak.toFixed(2)+' g'],['Pitch',l.pitch.toFixed(1)+'°'],['Bank absolut',l.bank.toFixed(1)+'°'],['Seitenwind',num(l.wind)+' kt'],['Ab Schwelle',m(l.threshold)],['Bis 30 kt',m(l.roll)]])}
 <small>Näherungswerte aus Simulatordaten. Seitenwind bezogen auf ${l.runway?'die Pistenrichtung':'den Flugzeugkurs'}. Bahndaten von OurAirports können von der Szenerie abweichen.</small>`:''}
 <div class="row spread"><h2>Flugverlauf</h2><select id="measure" aria-label="Messreihe">${metrics.map((v,k)=>`<option value="${k+1}">${v}</option>`).join('')}</select></div>
 <output id="readout"></output><canvas id="profile" style="display:block;width:100%;height:155px;cursor:crosshair;touch-action:pan-y"></canvas>
 <input id="seek" aria-label="Zeit im Flug" style="width:100%;accent-color:var(--accent)" type="range" min="0" max="${end}" value="0">
 <div class="buttons" id="moments">${d.marks.map(v=>`<button data-ms="${v.t}">${esc(v.name)} · ${clockLabel(v.t)}</button>`).join('')}</div>
 <h2>Sky Dolly</h2><div class="buttons"><select aria-label="Flugabschnitt" id="clip">${parts.map(([k,v])=>`<option value="${k}">${v}</option>`).join('')}</select>
 <a class="btn primary" download id="csv" href="${prefix}all.csv">CSV herunterladen</a>
 ${D.settings?`<button onclick="launchDolly('${i}')">Exportieren & Sky Dolly starten</button>`:''}</div>
 <small>CSV in Sky Dolly als „Flight Recorder“ importieren. Beim lokalen Start pausiert die Flugerkennung automatisch. Bei manuellem Import den Replay-Modus am PC einschalten.</small>
 ${D.settings?`<div class="buttons">${D.muted?'':'<button onclick="switchReplay(true)">Replay-Modus einschalten</button>'}<button onclick="removeRecording(\'${i}\')">Aufzeichnung löschen</button></div>`:''}`
 $('#clip').onchange=e=>$('#csv').href=prefix+e.target.value+'.csv'
 const canvas=$('#profile'),seek=$('#seek'),measure=$('#measure')
 function draw(){
  const k=+measure.value,vals=p.map(r=>r[k]),lo=Math.min(...vals),hi=Math.max(...vals),w=canvas.width=Math.max(300,canvas.clientWidth*2),h=canvas.height=310
  const ctx=canvas.getContext('2d'),t=+seek.value
  const x=r=>r[0]*w/end,y=r=>h-18-(h-36)*(r[k]-lo)/(hi-lo||1)
  const at=p.reduce((a,b)=>Math.abs(a[0]-t)<Math.abs(b[0]-t)?a:b)
  ctx.strokeStyle='#294955';ctx.lineWidth=2
  for(let n=1;n<5;n++)ctx.fillStyle='#294955',ctx.fillRect(0,h*n/5,w,1)
  ctx.beginPath();p.forEach(r=>ctx.lineTo(x(r),y(r)));ctx.strokeStyle='#69e4cd';ctx.lineWidth=4;ctx.stroke()
  ctx.fillStyle='#ffcb85';ctx.fillRect(x(at),0,3,h);ctx.beginPath();ctx.arc(x(at),y(at),8,0,Math.PI*2);ctx.fill()
  $('#readout').textContent=clockLabel(t)+'  ·  '+at[k].toLocaleString('de-DE',{maximumFractionDigits:2})+' '+metrics[k-1].split(' · ')[1]
 }
 seek.oninput=measure.onchange=draw
 canvas.onpointerdown=e=>{seek.value=end*e.offsetX/canvas.clientWidth;draw()}
 $('#moments').onclick=e=>{if(e.target.dataset.ms){seek.value=e.target.dataset.ms;draw()}}
 draw()
}
