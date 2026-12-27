
const $=q=>document.querySelector(q),esc=x=>String(x??'').replace(/[<>"'&]/g,c=>'&#'+c.charCodeAt(0)+';')
const num=n=>Math.round(n).toLocaleString('de-DE'),date=t=>new Date(t).toLocaleDateString('de-DE'),pad=n=>String(n).padStart(2,'0'),duration=m=>Math.floor(m/60)+' h '+pad(Math.floor(m%60))+' min'
const country=c=>/^[A-Z]{2}$/.test(c)?new Intl.DisplayNames(['de'],{type:'region'}).of(c):'Region unbekannt'
const route=l=>esc(l.a?.name||'Unbekannt')+' → '+esc(l.b?.name||'Offen'),codes=l=>esc(l.a?.code||'—')+' → '+esc(l.b?.code||'—')
let D,T,F,next,leaf,selected,mode='home',id='',notice
const pages={home:'Übersicht',tour:'Reisen',map:'Weltkarte',log:'Flugbuch',photos:'Galerie',pass:'Reisepass',book:'Fotobuch',settings:'Einstellungen'}
function toast(msg){$('#toast').textContent=msg;$('#toast').hidden=false;clearTimeout(notice);notice=setTimeout(()=>$('#toast').hidden=true,4500)}
async function api(path,body){
 const send=body!==undefined
 const res=await fetch('/api/'+path,{method:send?'POST':'GET',headers:{'X-WTP':'1','Content-Type':'application/json'},body:send?JSON.stringify(body):undefined})
 if(!res.ok)throw Error('Anfrage fehlgeschlagen · '+res.status)
 return send?true:res.json()
}
async function post(path,data={}){await api(path,data);await load()}
function edit(i,data){return post('edit/'+i,data)}
function dialog(html){$('#modal').innerHTML='<div class="row spread"><b>WorldTourPilot</b><button onclick="this.closest(\'dialog\').close()">Schließen ×</button></div><hr>'+html;$('#modal').showModal()}
function download(name,data,type='application/json'){
 const a=document.createElement('a');a.href=URL.createObjectURL(new Blob([data],{type}));a.download=name;a.click();setTimeout(()=>URL.revokeObjectURL(a.href),30000)
}
function tag(t){return '<div class="eyebrow">'+esc(t)+'</div>'}
function stats(items){return '<div class="stats">'+items.map(([a,b])=>`<div class="card"><small>${a}</small><strong>${b}</strong></div>`).join('')+'</div>'}
const byId=i=>F.find(f=>f.id===i),legId=i=>T.legs.find(l=>l.id===i)
const wt=l=>'WT'+String(T.legs.indexOf(l)+1).padStart(3,'0')
function link(l){
 const params=new URLSearchParams({
  // SimBrief public A20N variant "FlyByWire (MSFS) - All Versions".
  type:'337364_1631550522735',reg:'D-ASTI',
  units:'KGS',addedfuel_units:'wgt',addedfuel_label:'extra',addedfuel:'2.0'
 })
 if(l){
  params.set('orig',l.a.code)
  params.set('dest',l.b.code)
 }
 return 'https://dispatch.simbrief.com/options/custom?'+params
}
function freeFlight(){
 return `<section class="card row spread" aria-label="Freier Flug">
 <div><b class="code">FREIER FLUG</b><br><small>FBW A32NX · D-ASTI · Extra Fuel +2.000 kg</small></div>
 <a class="btn primary" href="${link()}" target="_blank" rel="noopener" aria-label="Freien Flug in SimBrief planen">In SimBrief planen ↗</a>
 </section><br>`
}
function buttons(l){return `<div class="buttons"><a class="btn primary" target="_blank" rel="noopener" href="${link(l)}">In SimBrief planen ↗</a><small>FBW A32NX · D-ASTI · Extra Fuel +2.000 kg</small><a class="btn" href="#leg/${l.id}">Reiseführer</a></div>`}
function entry(l){
 const done=D.matches[l.id]
 return `<a class="entry ${l===next?'active':''}" href="#leg/${l.id}"><span class="${done||l===next?'mint':'dim'}">${wt(l)}</span><div>${route(l)}<small>${codes(l)} · ${num(l.nm)} NM</small></div><small>${done?'✓ Geflogen':l===next?'Nächster Flug':duration(l.minutes)}</small></a>`
}
function line(f){return `<a class="entry" href="#flight/${f.id}"><div>${f.star?'♥ ':''}${route(f)}<small>${date(f.start)} · ${codes(f)} · ${f.photos.length} Fotos</small></div><small>${esc(f.status)}<br>${duration(f.seconds/60)}</small></a>`}
const empty='<p>Der erste Flug erscheint hier automatisch nach dem Abheben.</p>'
function pairs(l){return [[l.a.x,l.a.y],[l.b.x,l.b.y]]}
function path(points){
 let d='',prev
 for(const [x,y] of points){
  if(prev!==undefined&&Math.abs(prev-y)>180){
   let edge=y<0?180:-180
   d+=' L'+(edge+180)+' '+(90-x)+' M'+(180-edge)+' '+(90-x)
  }
  d+=(d?' L':'M')+(y+180)+' '+(90-x);prev=y
 }
 return d
}
function world(f=null,book=false){
 let lines=(f?[]:T.legs).map(l=>`<a href="#leg/${l.id}"><title>${route(l)}</title><path d="${path(pairs(l))}" stroke="${D.matches[l.id]?'#65efd5':l===next?'#ffbf6c':'#7096a5'}" stroke-width="${l===next?2.1:.7}"/><circle cx="${l.b.y+180}" cy="${90-l.b.x}" r=".85" fill="#c1dfdf"/></a>`).join('')
 for(const g of f?[f]:book?traveled():F)lines+=`<a href="#flight/${g.id}"><title>${route(g)}</title><path d="${path(g.track)}" stroke="#61ecd1" stroke-width="1.1"/></a>`
 const dot=f?.b||(!book&&D.position)||next?.a
 return `<div class="map"><svg viewBox="0 0 360 180"><image href="land.svg" width="360" height="180"/><g fill="none">${lines}</g>${dot?`<circle cx="${180+dot.y}" cy="${90-dot.x}" r="2" fill="#ffbf6c" stroke="#fff" stroke-width=".6"/>`:''}</svg>
 ${book?'':`<button onclick="location.hash='map'">Detailkarte ↗</button>`}
 <span class="label">● Flugspur in Türkis　 ·　 Reiseplan in Grau</span></div>`
}
function home(){
 let n=Object.keys(D.matches).length
 return `${tag('Reisejournal   /   '+T.name)}<div class="row spread"><h1>${next?'Dein nächster Flug':'Reise abgeschlossen'}</h1><a href="#tour">Alle Etappen →</a></div>
 <div class="pair">${world()}<div class="hero card">${next?`${tag(wt(next)+'   /   '+country(next.b.country))}<h2>${route(next)}</h2><p class="code">${codes(next)} · ${num(next.nm)} NM · ${duration(next.minutes)}</p><hr><b>${esc(next.poi)}</b><p>${esc(next.tip)}</p>${buttons(next)}`:'<h2>Willkommen zurück!</h2><a href="#book">Dein Fotobuch öffnen →</a>'}</div></div>
 <div class="row spread"><b>${n} von ${T.legs.length} Etappen</b><small>${Math.round(100*n/T.legs.length)} %</small></div><progress max="${T.legs.length}" value="${n}"></progress>
 ${summaryStats(F)}<div class="pair"><div class="card"><h3>Zuletzt geflogen</h3>${F.slice(0,4).map(line).join('')||empty}</div>
 <div class="card"><h3>Als Nächstes</h3>${T.legs.filter(l=>!D.matches[l.id]).slice(0,3).map(entry).join('')}</div></div>
 <h2>Letzte Erinnerungen</h2>${gallery(F,4)}`
}
function summaryStats(list){return stats([['Flüge',list.length],['Strecke',num(list.reduce((n,f)=>n+f.nm,0)*1.852)+' km'],['Flugzeit',duration(list.reduce((n,f)=>n+f.seconds,0)/60)],['Fotos',list.reduce((n,f)=>n+f.photos.length,0)]])}
function tour(){return `${tag('Reiseplan')}<h1>${esc(T.name)}</h1><div class="buttons"><select onchange="post('active/'+this.value)">${D.tours.map(t=>`<option value="${t.id}" ${t.id==T.id?'selected':''}>${esc(t.name)}</option>`).join('')}</select>
 <button onclick="editor(false)">Bearbeiten</button><button onclick="editor(true)">+ Neue Reise</button>
 <button onclick="download('Tour.json',JSON.stringify(T,null,2))">Export</button><button onclick="$('#file').click()">Import</button>
 <input id="file" type="file" accept=".json" hidden onchange="importTour(this.files[0])"></div><p>Direktstrecken und geschätzte Blockzeiten. Der erste offene Flug wird automatisch vorgeschlagen.</p>
 <div class="card">${T.legs.map(entry).join('')}</div>`}
async function importTour(file){
 let t=JSON.parse(await file.text());t.id='';await post('tour',t)
}
function editor(fresh){
 dialog(`<h2>${fresh?'Neue Reise':'Reise bearbeiten'}</h2><label>Name<input id="name" value="${fresh?'':esc(T.name)}"></label>
 <label>Je Zeile ein Flug mit zwei ICAO-Codes<textarea id="legs" rows="10" placeholder="EDDM LIPZ&#10;LIPZ LDDU">${fresh?'':T.legs.map(l=>esc(l.a.code+' '+l.b.code)).join('\n')}</textarea></label>
 <p>Zeilen hinzufügen, verschieben oder Ziele ersetzen. Für einen alternativen Weg die Reise zuvor als Kopie importieren. Bestehende Flüge bleiben im Flugbuch.</p>
 <button class="primary" onclick="saveTour(${fresh})">Speichern</button><p id="err"></p>`)
}
async function saveTour(fresh){
 try{
 const legs=[],pool=[...T.legs]
 for(const row of $('#legs').value.trim().toUpperCase().split(/\n+/)){
  let [x,y]=row.trim().split(/\s+/)
  if(![x,y].every(z=>z&&/^[0-9A-Z-]{2,10}$/.test(z)))throw Error('Bitte je Zeile zwei Flughafen-Codes eingeben.')
  const i=pool.findIndex(l=>l.a.code===x&&l.b.code===y)
  if(i>=0){legs.push(pool.splice(i,1)[0]);continue}
  let [a,b]=await Promise.all([x,y].map(k=>api('airport/'+k)))
  if(!a||!b)throw Error('Flughafen unbekannt · '+row)
  const r=Math.PI/180,nm=Math.round(3440.065*Math.acos(Math.min(1,Math.sin(a.x*r)*Math.sin(b.x*r)+Math.cos(a.x*r)*Math.cos(b.x*r)*Math.cos((a.y-b.y)*r))))
  legs.push({a,b,id:'',nm,minutes:Math.round(nm/440*60+32),tip:'',poi:'',url:''})
 }
 await post('tour',{id:fresh?'':T.id,name:$('#name').value,legs});$('#modal').close()
 }catch(e){$('#err').textContent=e.message}
}
function leg(l){
 if(!l)return tour()
 const y=(v)=>(v+540)%360-180
 const left=(y(l.b.y-l.a.y)*(l.lat-l.a.x)-(l.b.x-l.a.x)*y(l.lon-l.a.y))>0
 return `${tag(wt(l)+'  /  '+country(l.a.country)+'  →  '+country(l.b.country))}<h1>${route(l)}</h1><div class="row"><a href="#tour">← Reiseplan</a>${D.matches[l.id]?`<a href="#flight/${D.matches[l.id]}">Zum Reisebericht →</a>`:''}</div>
 ${stats([['Start',esc(l.a.code)],['Ziel',esc(l.b.code)],['Luftlinie',num(l.nm)+' NM'],['Blockzeit ≈',duration(l.minutes)]])}
 <div class="pair"><div class="card">${tag('Fotomotiv')}<h2>${esc(l.poi||l.b.name)}</h2><p>${esc(l.tip)}</p>${l.poi?`<b>${esc(l.month)} · eher ${left?'links':'rechts'}</b><p>Geschätzte Seite relativ zur direkten Verbindung. Die tatsächliche Flugroute, das Wetter und die Anflugrichtung entscheiden.</p><a target="_blank" rel="noopener" href="https://www.openstreetmap.org/?mlat=${l.lat}&mlon=${l.lon}">Motiv auf Karte ↗</a>`:''}</div>
 <div class="card">${tag('Vor dem Flug')}<h2>Szenerie & Planung</h2>${/^https:\/\/(www\.flightsimulator\.com|flightsim\.to|orbxdirect\.com)\//.test(l.url)?`<a href="${esc(l.url)}" target="_blank" rel="noopener">${esc(l.addon)} ↗</a>`:''}
 <p>Regionale Updates im Inhaltsmanager prüfen. Suchlinks führen zur Auswahl, die Kompatibilität mit MSFS 2020 vor dem Download prüfen.</p>
 <a class="btn primary" href="${link(l)}" target="_blank" rel="noopener">In SimBrief planen ↗</a><small>FBW A32NX · D-ASTI · Extra Fuel +2.000 kg</small></div></div>
 <button onclick="assign('${l.id}')">Flug nachträglich zuordnen</button>`
}
function assign(k){dialog('<h2>Flug auswählen</h2><p>Manuelle Auswahl hat Vorrang vor der automatischen Zuordnung.</p>'+F.filter(f=>f.status!='Unterwegs').map(f=>`<button class="entry" onclick="edit('${f.id}',{link:'${k}'});$('#modal').close()">${date(f.start)} · ${codes(f)} · ${esc(f.status)}</button>`).join(''))}


function gallery(list,limit=Infinity){
 let all=list.flatMap(f=>f.photos.map(p=>[p,f])).sort(([a],[b])=>b.time.localeCompare(a.time)).slice(0,limit)
 return '<div class="photos">'+(all.map(([p,f])=>`<div><img loading="lazy" src="/api/photo/thumb/${encodeURIComponent(p.file)}" onclick="showPhoto('${f.id}',${f.photos.indexOf(p)})"><small>${f.favorites.includes(p.file)?'♥ ':''}${esc(p.reason)} · ${codes(f)}</small></div>`).join('')||'<p>Hier erscheinen deine Aufnahmen aus dem Simulator.</p>')+'</div>'
}
function showPhoto(i,j){
 let f=byId(i),p=f.photos[j]
 dialog(`<img src="/api/photo/full/${p.file}"><p>${esc(p.reason)} · ${new Date(p.time).toLocaleString('de-DE')} · ${p.alt} ft · ${p.x.toFixed(3)}, ${p.y.toFixed(3)}</p>
 <div class="buttons"><button onclick="mark('favorite','${i}',${j})">${f.favorites.includes(p.file)?'♥ Favorit entfernen':'♡ Favorit'}</button>
 <button onclick="mark('cover','${i}',${j})">Als Titelbild</button><a class="btn" href="/api/photo/full/${p.file}" download>Original</a><button onclick="showPhoto('${i}',${(j+1)%f.photos.length})">Weiter →</button></div>`)
}
async function mark(key,i,j){await edit(i,{[key]:byId(i).photos[j].file});showPhoto(i,j)}
function report(f){
 const l=T.legs.find(x=>D.matches[x.id]===f.id)
 return `${tag((l?wt(l)+'   /   ':'')+date(f.start)+'   /   '+f.status)}<h2>${route(f)}</h2>
 <p>${codes(f)} · ${duration(f.seconds/60)} · ${num(f.nm)} NM · bis ${num(f.peak)} ft</p>
 <p>Am ${date(f.start)} um ${f.start.slice(11,16)} UTC begann ${f.a?'mein Flug in '+esc(f.a.name):'die Aufzeichnung in der Luft'}. ${f.end?'Um '+f.end.slice(11,16)+' UTC endete die Etappe '+(f.b?'in '+esc(f.b.name):'an einem unbekannten Platz')+'.':''} ${l?.poi?'Mein Fotomotiv für diese Strecke war '+esc(l.poi)+'.':''} ${f.photos.length?'Im Album liegen '+f.photos.length+' Aufnahmen von diesem Flug.':''}</p>
 <blockquote>${esc(f.note)}</blockquote>`
}
function flight(f){
 if(!f)return empty
 return `<a href="#log">← Flugbuch</a><div class="pair"><div class="card">${report(f)}
 <div class="buttons"><button onclick="edit('${f.id}',{star:${!f.star}})">${f.star?'♥ Lieblingsflug':'♡ Merken'}</button>
 <button onclick="edit('${f.id}',{link:''})">Von dieser Reise lösen</button></div>
 <div class="buttons"><a class="btn primary" href="/passenger?id=${f.id}">SkyView · Wiedergabe</a></div>
 <label>Eigene Erinnerungen<textarea rows="3" id="note">${esc(f.note)}</textarea></label><button onclick="edit('${f.id}',{note:$('#note').value}).then(()=>toast('Notiz gespeichert'))">Speichern</button>
 ${f.plan?'<p>SimBrief-Flugplan lokal archiviert</p>':''}</div>${world(f)}</div><section class="card" id="recording">Flugdaten laden …</section>${gallery([f])}`
}
function traveled(){return T.legs.map(l=>byId(D.matches[l.id])).filter(Boolean)}
function stamps(list){
 let visited=new Map()
 for(let f of [...list].sort((a,b)=>a.start.localeCompare(b.start)))if(f.status==='Gelandet')for(let a of [f.a,f.b])if(a?.country&&!visited.has(a.country))visited.set(a.country,[a,f])
 return '<div class="grid">'+[...visited.values()].map(([a,f])=>`<a href="#flight/${f.id}" class="stamp">${esc(country(a.country))}<strong>${esc(a.code)}</strong>${date(f.start)}<br>✦ WORLD TOUR ✦</a>`).join('')+'</div>'
}
function pass(){
 let landed=F.filter(f=>f.status=='Gelandet'),long=[...landed].sort((a,b)=>b.nm-a.nm)[0]
 return '<h1>Mein Reisepass</h1>'+summaryStats(landed)+(long?'<p>Längster Flug · '+route(long)+' · '+num(long.nm)+' NM</p>':'')+'<p>Erster Besuch je Land oder Gebiet nach einer bestätigten Landung.</p>'+stamps(landed)
}
function book(){
 let list=traveled()
 return `<div class="page"><div class="buttons"><button class="primary" onclick="archive()">Offline-HTML speichern</button><button onclick="print()">Drucken / als PDF speichern</button></div><br>${tag('Mein Fotobuch')}<h1>${esc(T.name)}</h1>${world(null,true)}${summaryStats(list)}${stamps(list)}</div>`+list.map(f=>{
  let sorted=[...f.photos].sort((a,b)=>score(b)-score(a))
  function score(p){return (p.file===f.cover?100:0)+(f.favorites.includes(p.file)?10:0)+([3,4,9,10,19].includes(p.camera)?2:0)}
  return `<article class="card page">${report(f)}${world(f,true)}<div class="photos">${sorted.slice(0,4).map(p=>`<figure style="margin:0"><img src="/api/photo/full/${p.file}"><small>${esc(p.reason)} · ${p.time.slice(11,16)} UTC</small></figure>`).join('')}</div></article>`
 }).join('')
}
async function archive(){
 toast('Fotobuch wird eingebettet …')
 const body=$('main').cloneNode(true)
 body.querySelectorAll('button,.buttons').forEach(e=>e.remove())
 body.querySelectorAll('a').forEach(e=>e.removeAttribute('href'))
 for(let el of body.querySelectorAll('img,image')){
  let key=el.tagName.toLowerCase()==='image'?'href':'src'
  let r=await fetch(el.getAttribute(key));if(!r.ok)throw Error('Bild fehlt')
  let blob=await r.blob()
  let url=await new Promise((ok,no)=>{let reader=new FileReader();reader.onload=()=>ok(reader.result);reader.onerror=no;reader.readAsDataURL(blob)})
  el.setAttribute(key,url)
 }
 let css=await (await fetch('style.css')).text()
 download('Reisebuch.html','<!doctype html><html lang="de"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Reisebuch</title><style>'+css+'</style><body>'+body.outerHTML+'</body></html>','text/html')
}
function settings(){
 const s=D.settings
 if(!s)return '<p>Einstellungen am Simulator-PC öffnen.</p>'
 return `<h1>Einstellungen</h1><div class="pair"><div class="card">
 <label>SimBrief Pilot ID · optional<input id="pilot" value="${esc(s.pilot)}" inputmode="numeric"></label>
 <label><input id="shots" type="checkbox" ${s.photos?'checked':''}> Automatische Fotos und Strg + Alt + F12</label>
 <label><input id="hints" type="checkbox" ${s.hints?'checked':''}> Ortsmeldungen während des Flugs</label>
 <label>Port · nach Neustart<input type="number" id="port" value="${s.port}"></label>
 <label><input type="checkbox" id="lan" ${s.lan?'checked':''}> Lokales Netzwerk nach Neustart freigeben</label>
 <p>Direkter Zugriff im privaten IPv4-Netz ohne Passwort. Geräte im LAN können das Journal lesen und ändern. HTTP ist unverschlüsselt.</p>
 <button class="primary" onclick="saveSettings()">Übernehmen</button></div>
 <div class="card"><h3>Verbindung</h3><p>${esc(D.status)} · Port ${D.port}<br>${D.airports} Flughäfen · ${esc(D.photoStatus)}</p>
 ${(D.lanUrls||[]).map(u=>`<p><a href="${esc(u)}" target="_blank" rel="noopener">${esc(u)}</a></p>`).join('')}
 <h3>Meine Daten</h3><p>${esc(D.root)}</p><p>Die letzten 30 täglichen Datenbankstände bleiben lokal erhalten. Für Fotos und Pläne den kompletten Datenordner sichern.</p>
 <button onclick="download('Flugbuch.json',JSON.stringify({flights:F,tours:D.tours},null,2))">Daten als JSON</button></div></div>`
}
async function saveSettings(){await post('settings',{pilot:$('#pilot').value.trim(),photos:$('#shots').checked,port:Number($('#port').value),lan:$('#lan').checked,hints:$('#hints').checked});toast('Einstellungen gesichert')}
function mapPage(){
 return '<h1>Weltkarte</h1><div id="atlas">'+world()+'</div><p>Übersicht · Natural Earth. Die Detailkarte lädt Kartenkacheln von OpenStreetMap.</p><button onclick="detail()">Interaktive Karte laden</button>'
}
async function detail(){
 if(!window.L){
  document.head.insertAdjacentHTML('beforeend','<link rel="stylesheet" href="leaflet.css">')
  await new Promise((ok,no)=>{let s=document.createElement('script');s.src='leaflet.js';s.onload=ok;s.onerror=()=>no(Error('Leaflet fehlt. Offline-Karte bleibt verfügbar.'));document.head.append(s)})
 }
 if(leaf)leaf.remove()
 $('#atlas').innerHTML='<div id="leaf"></div>'
 leaf=L.map('leaf').setView([25,20],2)
 L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:18,attribution:'© <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'}).addTo(leaf)
 function add(points,color,label,hash){
  let lines=[[]],prev
  for(let [x,y] of points){
   if(prev!=null&&Math.abs(prev-y)>180){let edge=y<0?180:-180;lines.at(-1).push([x,edge]);lines.push([[x,-edge]])}
   lines.at(-1).push([x,y]);prev=y
  }
  L.polyline(lines,{color,weight:3}).bindTooltip(label).on('click',()=>location.hash=hash).addTo(leaf)
 }
 for(let l of T.legs){
  add(pairs(l),next===l?'#ff8b23':'#527495',route(l),'leg/'+l.id)
  if(l.poi)L.circleMarker([l.lat,l.lon],{radius:4,color:'#a14c20'}).bindTooltip(esc(l.poi)).addTo(leaf)
 }
 for(let f of F){
  add(f.track,'#008875',route(f),'flight/'+f.id)
  f.photos.forEach((p,j)=>L.circleMarker([p.x,p.y],{radius:6,color:'#4b23a1'}).bindTooltip(esc(p.reason)).on('click',()=>showPhoto(f.id,j)).addTo(leaf))
 }
}
let refreshing=false
function simbriefPanel(){
 const busy=refreshing||D.refreshing
 return `<section class="card row spread" aria-label="SimBrief">
 <div><b>SimBrief</b><br><span role="status">${busy?'Flugplan wird abgerufen …':esc(D.planStatus||(D.live?'Noch kein Flugplan':'Vorschau vor dem Start möglich'))}</span></div>
 <button onclick="refreshSimbrief()" ${busy?'disabled':''}>↻ ${busy?'Aktualisiere …':'Jetzt aktualisieren'}</button>
 </section><br>`
}
async function refreshSimbrief(){
 if(refreshing)return
 refreshing=true;render()
 try{await api('simbrief/refresh',{})}
 finally{refreshing=false;if(mode==='home')await load()}
}
function render(){
 $('#nav').innerHTML='<a href="/passenger" target="_blank" rel="noopener">✈ SkyView</a>'+Object.entries(pages).map(([k,v])=>`<a class="${mode==k?'active':''}" href="#${k}">${v}</a>`).join('')
 $('#status').textContent=D.status;$('#status').className=D.position?'live':''
 const content=({home,tour,map:mapPage,pass,book,settings,log:()=>'<h1>Flugbuch</h1><div class="card">'+(F.map(line).join('')||empty)+'</div>',photos:()=>'<h1>Erinnerungen</h1>'+gallery(F),leg:()=>leg(legId(id)),flight:()=>flight(byId(id))}[mode]||home)()
 $('#main').innerHTML=(D.muted?`<div class="card row spread"><b>Replay-Modus · Flugerkennung pausiert</b>${D.settings?'<button onclick="switchReplay(false)">Flugerkennung fortsetzen</button>':''}</div>`:'')+(mode==='home'?freeFlight()+simbriefPanel():'')+(mode==='home'&&D.live?`<div class="card row spread"><b>${esc(D.status)}</b><span>${esc(D.recording)}</span>${esc(D.hint)}<button onclick="api('photo',{})">Foto aufnehmen</button></div><br>`:'')+content
 if(mode==='flight'&&byId(id))recordingPanel(id)
}
async function load(){
 D=await api('state');T=D.tours.find(t=>t.id===D.active);F=[...D.flights].reverse()
 next=T.legs.find(l=>!D.matches[l.id])
 render()
}
function go(){[mode,id]=(location.hash.slice(1)||'home').split('/');window.scrollTo(0,0);load()}
window.addEventListener('unhandledrejection',ev=>toast(ev.reason?.message||'Verbindung unterbrochen'))
window.onhashchange=go;go()
setInterval(()=>{if(mode==='home'&&!$('#modal').open&&!document.hidden)load()},8000)

