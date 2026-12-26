using System.Text.Json;

class Recorder(Store store) {
 public Flight? Current;
 public Flight? Recent;
 public SkyLog Sky=new();
 public DateTime RecentAt;
 public Action<Flight>? Finished=null;
 void Save(Flight f){
  f.HasSky=Sky.Points.Count>0;
  if(f.HasSky)store.Write("sky/"+f.Id,Sky);
  store.Save(f);
 }
 public Sample? Position;
 public string Status="Warte auf MSFS",Hint="",PhotoStatus="",PlanStatus="";
 public Action<Flight,Sample,string>? Capture=null;
 public Action<string>? Notify=null;
 int air,ground,frames,cameraDelay,still;
 bool approach,arrived,parked,cruise;
 double previousAltitude;
 int level;
 Sample? last;
 string? plan;
 string dest="";
 DateTime nextFetch;
 readonly HashSet<string> hints=[];
 public void Photo(string label){
  if(Current!=null&&Position!=null&&store.Options.Photos)Capture?.Invoke(Current,Position,label);
 }
 public void Reset(){
  if(Current is {Status:"Unterwegs"} f){f.Status="Unterbrochen";Save(f);}
  Current=null;Sky=new();Position=last=null;Hint="";plan=null;dest="";PlanStatus="";
  air=ground=frames=cameraDelay=still=level=0;approach=arrived=cruise=false;hints.Clear();nextFetch=default;
 }
 async Task Fetch(Flight f,string pilot){
  try{
   using var h=new HttpClient{Timeout=TimeSpan.FromSeconds(12)};
   string data=await h.GetStringAsync("https://www.simbrief.com/api/xml.fetcher.php?userid="+Uri.EscapeDataString(pilot)+"&json=1");
   using var doc=JsonDocument.Parse(data);
   var root=doc.RootElement;
   string Icao(string k)=>root.GetProperty(k).GetProperty("icao_code").GetString()!;
   lock(store){
    if(f!=Current||arrived)return;
    if(root.TryGetProperty("params",out var meta)&&meta.TryGetProperty("time_generated",out var utc)&&long.TryParse(utc.ToString(),out var stamp)&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()-stamp>86400){PlanStatus="SimBrief · älter als 24 Stunden";return;}
    if(Icao("origin")!=f.A?.Code){PlanStatus="SimBrief · anderer Start";return;}
    dest=Icao("destination");plan=data;
    Sky.SetPlan(root,store.Airports.GetValueOrDefault(dest));PlanStatus="SimBrief → "+dest;
   }
  }catch(Exception ex){lock(store)if(Current==f)PlanStatus="Kein passender Flugplan";store.Log("SimBrief "+ex.GetType().Name);}
 }
 // Samples arrive at roughly 1 Hz. Never integrate over pauses or missed frames.
 public void Tick(Sample p,double dt=1){
  if(!double.IsFinite(p.X+p.Y+p.Alt+p.Speed+p.Height+p.Rate)||Math.Abs(p.X)>90||Math.Abs(p.Y)>180||p.X==0&&p.Y==0)return;
  bool on=p.Ground>.5;
  if(Current==null){
   Current=new(){A=on?store.Near(p):null,Gap=!on};
   Position=p;
   if(on&&!parked)Photo("Abflug");
   parked=false;
  }
  var f=Current;
  var prev=last??p;Position=last=p;
  frames++;
  if(!arrived&&store.Options.Pilot!=""&&DateTime.UtcNow>=nextFetch&&(on&&air==0&&f.Status=="In Vorbereitung"||plan==null&&frames<300)){
   nextFetch=DateTime.UtcNow.AddMinutes(2);
   _=Fetch(f,store.Options.Pilot);
  }
  if(p.Camera!=prev.Camera)cameraDelay=p.Camera is 3 or 4 or 9 or 10 or 19?3:0;
  if(cameraDelay>0&&--cameraDelay==0)Photo("Aussenansicht");
  var dist=Geo.Nm(prev.X,prev.Y,p.X,p.Y);
  bool jump=dist>Math.Max(.9,(p.Speed+prev.Speed)*Math.Max(1,p.Rate)*Math.Min(10,dt)/1800);
  if(arrived){
   if(!on||p.Speed>45||jump){Reset(); Tick(!on?prev:p);return;}
   if(p.Speed>=1)still=0;
   if(p.Speed<1&&(p.Brake>.5||++still>=30)){Photo("Ankunft");Reset();parked=true;}
   return;
  }
  if(on){ground++;air=0;}else{ground=0;air++;}
  if(f.Status=="In Vorbereitung"){
   Status="Bereit · "+(f.A?.Code??"Start unbekannt");
   if(on&&(jump||frames%20==0))f.A=store.Near(p);
   if(air<3||p.Height<15)return;
   f.Nm=f.A==null?0:Geo.Nm(f.A.X,f.A.Y,prev.X,prev.Y);
   if(f.Nm>8)f.Gap=true;
   f.Status="Unterwegs";f.Start=DateTime.UtcNow.AddSeconds(-air);f.Seconds=air-1;
   if(f.A!=null)f.Track.Add([f.A.X,f.A.Y]);
   store.Save(f);Photo("Start");
  }
  Status="Unterwegs";
  if(jump||dt>30)f.Gap=true;
  if(!jump)f.Nm+=dist;
  f.Peak=Math.Max(f.Peak,(int)p.Alt);
  if(!on)f.Seconds+=(int)Math.Clamp(Math.Round(dt),1,10);
  if(frames%5==0||f.Track.Count<2||ground==1)f.Track.Add([Math.Round(p.X,5),Math.Round(p.Y,5)]);
  if(Math.Abs(p.Alt-previousAltitude)<4&&p.Height>5000)level++;else level=0;
  previousAltitude=p.Alt;
  if(!cruise&&level>=60){cruise=true;Photo("Reiseflug");}
  else if(!on&&air>0&&air%600==0)Photo("Strecke");
  if(p.Height>3000)approach=true;
  if(approach&&p.Height<1200){approach=false;Photo("Anflug");}
  if(ground==1)Photo("Landung");
  if(frames%5==0){
   if(store.Options.Hints&&!on){
    var tour=store.Tours.First(t=>t.Id==store.Active);
    var near=tour.Legs.Where(l=>!string.IsNullOrEmpty(l.Poi))
     .Select(l=>(l,d:Geo.Nm(p.X,p.Y,l.Lat,l.Lon))).MinBy(x=>x.d);
    Hint=near.l!=null&&near.d<=35?$"{near.l.Poi} · {near.d:F0} NM":"";
    if(Hint!=""&&hints.Add(near.l!.Id)){Notify?.Invoke(Hint);Photo("Panorama");}
   }
  }
  if(Sky.Points.Count==0||frames%5==0||ground==1){
   Sky.Add(f,p,Hint);
   Save(f);
  }
  if(ground<8||p.Speed>=30)return;
  f.B=store.Near(p);f.End=DateTime.UtcNow;
  f.Status=f.Gap||f.A==null||f.B==null||f.Seconds<15?"Prüfen":"Gelandet";
  if(plan!=null&&dest==f.B?.Code){
   File.WriteAllText(store.PathOf("FlightPlans",f.Id+".json"),plan);f.Plan=true;
  }
  arrived=true;Status=f.Status;Hint="";
  Sky.Add(f,p,Hint);Save(f);Recent=f;RecentAt=DateTime.UtcNow;Finished?.Invoke(f);Notify?.Invoke($"{f.A?.Code} → {f.B?.Code} · {f.Status}");
 }
}
