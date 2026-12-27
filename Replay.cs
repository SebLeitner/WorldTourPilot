using System.Text.Json;
static class Replay {
 static void Check(bool ok,string label){
  if(!ok)throw new Exception(label);
  Console.WriteLine("OK "+label);
 }
 static void Fly(Recorder r,Leg l,bool jump=false){
  Sample At(double t,bool ground)=>new(l.A.X+(l.B.X-l.A.X)*t,l.A.Y+(l.B.Y-l.A.Y)*t,ground?1:0,ground?15:400,ground?100:23000,ground?1:22000,2,0,1,160,-33,36000+t*1800,145);
  r.Tick(At(0,true));
  for(int i=0;i<1800;i++)r.Tick(At(jump&&i==200?.8:i/1800d,false));
  for(int i=0;i<10;i++)r.Tick(At(1,true));
 }
 public static void Test(){
  var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  var s=new Store(path);var r=new Recorder(s);var t=s.Tours.Single();
  Check(t.Legs.Count==57&&t.Legs.Sum(x=>x.Nm)==43872&&t.Legs.Zip(t.Legs.Skip(1)).All(p=>p.First.B.Code==p.Second.A.Code),"57 zusammenhängende Etappen");
  Check(Program.NetworkAllowed(System.Net.IPAddress.Parse("192.168.1.40"),true)&&!Program.NetworkAllowed(System.Net.IPAddress.Parse("192.168.1.40"),false)&&!Program.NetworkAllowed(System.Net.IPAddress.Parse("1.1.1.1"),true),"Privates LAN");
  Check(Geo.Nm(0,179,0,-179) is >119 and <121,"Datumsgrenze");
  var manual=new Recorder(s);
  manual.RefreshPlan().GetAwaiter().GetResult();
  Check(manual.PlanStatus.Contains("Pilot ID"),"Hinweis bei fehlender Pilot ID");
  s.Options=s.Options with{Pilot="123"};
  var reply=new TaskCompletionSource<string>();
  int requests=0;
  manual.Download=_=>{requests++;return reply.Task;};
  string Plan(string a,string b)=>JsonSerializer.Serialize(new{origin=new{icao_code=a},destination=new{icao_code=b}});
  var start=t.Legs[0].A;
  manual.Tick(new(start.X,start.Y,1,0,0,0,2,1));
  var click=manual.RefreshPlan();
  Check(requests==1&&manual.Refreshing,"Laufenden Abruf teilen");
  reply.SetResult(Plan("EDDM","LIPZ"));click.GetAwaiter().GetResult();
  manual.Download=_=>Task.FromResult(Plan("EDDM","LDDU"));
  manual.RefreshPlan().GetAwaiter().GetResult();
  Check(manual.Sky.Destination?.Code=="LDDU","Sofortiger manueller Zielwechsel");
  manual.Download=_=>Task.FromResult(Plan("LIPZ","EDDM"));
  manual.RefreshPlan().GetAwaiter().GetResult();
  Check(manual.Sky.Destination?.Code=="LDDU"&&manual.PlanStatus.Contains("Anderer Start"),"Abweichender Plan überschreibt Ziel nicht");
  manual.Reset();manual.RefreshPlan().GetAwaiter().GetResult();
  Check(manual.PlanStatus.Contains("Vorschau")&&manual.Sky.Destination==null,"Vorschau vor MSFS-Start");
  manual.Download=_=>Task.FromResult(Plan("EDDM","LIPZ"));
  var gate=new Sample(start.X,start.Y,1,0,0,0,2,1);
  manual.Tick(gate with{Ground=0});
  Check(manual.Current?.A==null&&manual.Sky.Destination?.Code=="LIPZ"&&manual.PlanStatus.Contains("EDDM → LIPZ"),"Plan vor der ersten Bodenposition sichtbar");
  manual.Tick(gate);
  Check(manual.Current?.A?.Code=="EDDM"&&!manual.Current.Gap&&manual.PlanStatus.Contains("bestätigt"),"Start automatisch bestätigt");
  manual.Reset();
  manual.Tick(gate with{Ground=0});
  manual.Tick(gate with{X=t.Legs[0].B.X,Y=t.Legs[0].B.Y});
  Check(manual.Sky.Destination==null&&manual.PlanStatus.Contains("Anderer Start"),"Falsche Vorschau verworfen");
  manual.Reset();
  manual.Download=_=>Task.FromResult(Plan("ZZZZ","LIPZ"));
  manual.Tick(gate with{X=12,Y=34});
  Check(manual.Current?.A==null,"Keine Zuordnung allein anhand des Flugplans");
  s.Airports["ZZZZ"]=new("ZZZZ","Test",12,34,"");
  manual.Tick(gate with{X=12,Y=34});
  Check(manual.Current?.A?.Code=="ZZZZ"&&manual.PlanStatus.Contains("bestätigt"),"Verspätet geladener Flughafenindex");
  manual.Reset();s.Airports.Remove("ZZZZ");
  manual.Download=_=>Task.FromResult(JsonSerializer.Serialize(new{origin=new{icao_code="ZZZZ",pos_lat="12.01",pos_long=34},destination=new{icao_code="LIPZ"}}));
  manual.Tick(gate with{X=12,Y=34});
  Check(manual.Current?.A?.Code=="ZZZZ","SimBrief-Koordinaten am Boden bestätigt");
  manual.Reset();
  s.Options=s.Options with{Pilot=""};
  var a=t.Legs[0];var b=t.Legs[1];
  r.Tick(new(a.A.X,a.A.Y,1,1,0,0,2,1));r.Reset();
  Check(s.Flights.Count==0,"Kein Log am Gate");
  Fly(r,a);Check(s.Match(t).Count==1&&s.Flights[0].Nm is >170 and <175,"Tour erkannt");
  Fly(r,b);Check(s.Match(t).Count==2,"Turnaround");
  r.Reset();Fly(r,a);Check(s.Match(t).Count==2,"Wiederholung");
  r.Reset();Fly(r,a with{B=b.B});Check(s.Match(t).Count==2&&s.Flights.Count==4,"Freier Flug");
  r.Reset();Fly(r,t.Legs[2],true);Check(s.Flights.Last().Status=="Prüfen"&&s.Match(t).Count==2,"Positionssprung");
  r.Reset();for(int i=0;i<5;i++)r.Tick(new(48,11,0,100,500,500,2,0));
  r.Reset();Check(s.Flights.Last().Status=="Unterbrochen","Abbruch");
  var second=new Store(Path.Combine(path,"second"));
  var leg=second.Tours.First().Legs[0];var trial=new Recorder(second);
  trial.Tick(new(leg.A.X,leg.A.Y,1,1,0,0,2,1));
  for(int n=0;n<40;n++)trial.Tick(new(leg.A.X,leg.A.Y,0,200,300,300,2,0));
  for(int n=0;n<3;n++)trial.Tick(new(leg.A.X,leg.A.Y,1,100,0,0,2,0));
  Check(second.Flights.Single().Status=="Unterwegs","Touch-and-Go");
  for(int n=0;n<20;n++)trial.Tick(new(leg.A.X,leg.A.Y,0,200,300,300,2,0));
  Check(second.Flights.Single().Seconds==60,"Pause ohne zusätzliche Zeit");
  var reload=new Store(path);Check(reload.Match(reload.Tours.First()).Count==2,"Neustart");
  var points=reload.ReadSky(s.Flights[0].Id)!.Points;Check(points.Count>350&&points.Last().View=="Ankunft"&&points[5].Temp==-33,"SkyView dauerhaft gespeichert");
  RecorderTests.Test(s,s.Flights[0]);
 }
 public static void Demo(Store s){
  lock(s){
   if(s.Flights.Count>0)return;
   var r=new Recorder(s);foreach(var l in s.Tours.First().Legs.Take(2)){Fly(r,l);r.Reset();}
   foreach(var f in s.Flights){f.Start=f.Start.AddMinutes(-30);f.Note="Simulierter Testflug";s.Save(f);}
   RecorderTests.Generate(s,s.Flights.First());
  }
 }
}
