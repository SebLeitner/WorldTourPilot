using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Net;

sealed class FlightAnalysis {
 public record Mark(double T,string Name);
 public readonly List<Mark> Marks=[];
 public readonly List<double[]> Rows;
 public double? Takeoff,Touchdown;
 public object? Landing;
 const double Rad=Math.PI/180;
 public FlightAnalysis(List<double[]> rows,string? airport){
  Rows=rows;
  if(rows.Count==0)return;
  void Event(double t,string name)=>Marks.Add(new(t,name));
  if(rows[0][43]!=0)Event(0,rows[0][51] is >=0 and <3?"Pushback":"Rollen");
  bool approach=false,cruise=false,descent=false;
  double level=0,down=0,minAlt=0;
  int td=-1;
  for(int i=1;i<rows.Count;i++){
   var v=rows[i];var prev=rows[i-1];double t=v[0];
   if(v[43]==0&&prev[43]!=0){
    if(Takeoff==null||t-rows[Math.Max(0,td)][0]>4000){
     Event(t,Takeoff==null?"Start":"Erneuter Start");Takeoff??=t;
    }
    td=-1;Touchdown=null;approach=false;
   }
   if(v[43]!=0&&prev[43]==0){
    td=i;Touchdown=t;Event(t,"Touchdown");approach=false;
   }
   if(v[43]!=0)continue;
   if(v[3]<5000||Math.Abs(v[46])>250)level=t;
   if(!cruise&&t-level>=60000){Event(level,"Reiseflug");cruise=true;}
   if(v[46]>-200)down=t;
   if(!descent&&t-down>=15000){Event(down,"Sinkflug");descent=true;}
   if(!approach&&v[45]<1800&&v[46]<-150&&v[44]>45){
    Event(t,"Endanflug");approach=true;minAlt=v[45];
   }
   if(approach){
    minAlt=Math.Min(minAlt,v[45]);
    if(v[45]>minAlt+250&&v[46]>300){Event(t,"Durchstarten");approach=false;}
   }
  }
  var last=rows[^1];
  if(td<1)return;
  if(last[43]!=0&&last[44]<1&&last[52]!=0)Event(last[0],"Parkposition");
  var p=rows[td];var before=rows[td-1];
  double peak=p[48],roll=0;
  bool rolling=true;
  double? distance=null;
  for(int i=td;i<rows.Count;i++){
   var v=rows[i];
   if(v[0]-p[0]<=1000)peak=Math.Max(peak,v[48]);
   if(i>td&&rolling)roll+=Geo.Nm(rows[i-1][1],rows[i-1][2],v[1],v[2])*1852;
   if(v[44]<30&&rolling){rolling=false;distance=roll;}
   if(!rolling&&v[0]-p[0]>1000)break;
  }
  var runway=FindRunway(airport,p);
  Landing=new{ias=p[47],vs=before[46],peak,pitch=-p[4],bank=Math.Abs(p[5]),roll=distance,
   runway=runway?.Name,threshold=runway?.Meters,
   wind=Math.Abs(p[49]*Math.Sin((p[50]-(runway?.Heading??p[6]))*Rad))};
 }
 static (string Name,double Meters,double Heading)? FindRunway(string? code,double[] v){
  string file=Path.Combine(AppContext.BaseDirectory,"runways.tsv");
  if(string.IsNullOrEmpty(code)||!File.Exists(file))return null;
  double best=double.MaxValue;
  (string,double,double)? result=null;
  foreach(string line in File.ReadLines(file)){
   if(!line.StartsWith(code+"\t",StringComparison.Ordinal))continue;
   var a=line.Split('\t');
   double Read(int i)=>double.Parse(a[i],CultureInfo.InvariantCulture);
   double h=Read(4),angle=h*Rad;
   if(Math.Abs(Math.IEEERemainder(h-v[6],360))>20)continue;
   double north=(v[1]-Read(2))*111195,east=Math.IEEERemainder(v[2]-Read(3),360)*111195*Math.Cos(v[1]*Rad);
   double along=north*Math.Cos(angle)+east*Math.Sin(angle);
   double cross=Math.Abs(east*Math.Cos(angle)-north*Math.Sin(angle));
   if(cross>Read(6)*.1524+12||cross>=best||along<0||along>Read(5)*.3048)continue;
   best=cross;result=(a[1],along-Read(7)*.3048,h);
  }
  return result;
 }
 public List<double[]> Clip(string part)=>part switch{
  "all"=>Rows,
  "start" when Takeoff is double t=>Rows.FindAll(v=>v[0]>=t-90000&&v[0]<=t+180000),
  "landing" when Touchdown is double t=>Rows.FindAll(v=>v[0]>=t-300000&&v[0]<=t+120000),
  _=>[]
 };
 public object Summary(long bytes){
  int step=Math.Max(1,Rows.Count/1400);
  var points=Rows.Where((v,i)=>i%step==0||i==Rows.Count-1)
   .Select(v=>new[]{v[0],v[3],v[47],v[46],-v[4],v[5],100*v[13],100*v[14]});
  return new{bytes,count=Rows.Count,marks=Marks,points,landing=Landing,start=Takeoff,end=Touchdown};
 }
}
static class RecordingApi {
 public static void Map(WebApplication app,Store s,Recorder r){
  var box=r.Box;
  bool Local(HttpContext c)=>IPAddress.IsLoopback(c.Connection.RemoteIpAddress!);
  FlightAnalysis? Load(string id,out long bytes){
   bytes=0;
   if(!Guid.TryParseExact(id,"N",out _))return null;
   string file=box.FileFor(id);
   string? code;
   lock(s){
    var f=s.Flights.Find(f=>f.Id==id);
    if(f==null||!File.Exists(file))return null;
    code=f.B?.Code;bytes=new FileInfo(file).Length;
   }
   try{return new(BlackBox.Read(file),code);}
   catch(IOException){return null;}
  }
  app.MapGet("/api/rec/{id}",(string id)=>{
   var a=Load(id,out long bytes);
   return Results.Json(a?.Summary(bytes)??new{count=0});
  });
  app.MapGet("/api/rec/{id}/{part}.csv",(string id,string part)=>{
   var rows=Load(id,out _)?.Clip(part);
   if(rows==null||rows.Count<2)return Results.NotFound();
   return Results.Stream(stream=>Export(stream,rows),"text/csv",$"WTP-{id[..8]}-{part}.csv");
  });
  app.MapPost("/api/rec/{id}/remove",(string id,HttpContext c)=>{
   if(!Local(c)||!Guid.TryParseExact(id,"N",out _))return Results.StatusCode(403);
   lock(s){
    if(box.Active==id||!s.Flights.Any(f=>f.Id==id))return Results.Conflict();
    File.Delete(box.FileFor(id));return Results.Ok();
   }
  });
  app.MapPost("/api/replay/{enabled}",(bool enabled,HttpContext c)=>{
   if(!Local(c))return Results.StatusCode(403);
   lock(s){
    if(enabled&&(r.Current?.Status=="Unterwegs"||box.Active!=null))return Results.Conflict();
    if(enabled!=box.Muted){r.Reset();box.Muted=enabled;}return Results.Ok();
   }
  });
  app.MapPost("/api/rec/{id}/launch/{part}",async (string id,string part,HttpContext c)=>{
   if(!Local(c))return Results.StatusCode(403);
   var rows=Load(id,out _)?.Clip(part);
   if(rows==null||rows.Count<2)return Results.NotFound();
   var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Tools","SkyDolly","SkyDolly.exe");
   if(!File.Exists(exe))return Results.NotFound();
   lock(s){
    if(r.Current?.Status=="Unterwegs"||box.Active!=null)return Results.Conflict();
    r.Reset();box.Muted=true;
   }
   var file=s.PathOf("Exports",$"WTP-{id[..8]}-{part}.csv");
   await using(var stream=File.Create(file))await Export(stream,rows);
   if(OperatingSystem.IsWindows()){
    Process.Start(new ProcessStartInfo("explorer.exe"){ArgumentList={"/select,"+file}});
    if(Process.GetProcessesByName("SkyDolly").Length==0)
     Process.Start(new ProcessStartInfo(exe){WorkingDirectory=Path.GetDirectoryName(exe)!});
   }
   return Results.Ok();
  });
 }
 static async Task Export(Stream stream,List<double[]> rows){
  await using var text=new StreamWriter(stream,new UTF8Encoding(false),65536,true);
  await text.WriteLineAsync(BlackBox.Header);
  foreach(var v in rows)await text.WriteLineAsync(BlackBox.Line(v,rows[0][0]));
 }
}
