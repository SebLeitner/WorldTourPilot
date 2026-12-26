using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Threading.Channels;
using System.Globalization;
using System.Collections.Concurrent;

record SkyPoint(int T,double X,double Y,int Alt,int Speed,int Heading,int Temp,int Utc,int Day,string View,string Hint);
class SkyLog {
 public List<SkyPoint> Points {get;set;}=[];
 public Airport? Destination {get;set;}
 public List<double[]> Path {get;set;}=[];
 public void SetPlan(JsonElement root,Airport? destination){
  Destination=destination;Path.Clear();
  if(!root.TryGetProperty("navlog",out var nav)||!nav.TryGetProperty("fix",out var fixes)||fixes.ValueKind!=JsonValueKind.Array)return;
  foreach(var fix in fixes.EnumerateArray()){
   bool Read(string k,out double n){
    n=0;return fix.TryGetProperty(k,out var v)&&double.TryParse(v.ToString(),NumberStyles.Float,CultureInfo.InvariantCulture,out n);
   }
   if(Read("pos_lat",out var x)&&Read("pos_long",out var y)&&Math.Abs(x)<=90&&Math.Abs(y)<=180)Path.Add([x,y]);
  }
 }
 public void Add(Flight f,Sample p,string hint){
  string view=f.End!=null?"Ankunft":p.Ground>0?"Landung":p.Height<1600?(f.Seconds<100?"Start":"Anflug"):
   f.Seconds%90<30?"Route":f.Seconds%90<60?"Flugdaten":"Panorama";
  Points.Add(new(f.Seconds,Math.Round(p.X,5),Math.Round(p.Y,5),(int)p.Alt,(int)p.Speed,(int)p.Heading,(int)Math.Round(p.Temp),(int)p.Utc,(int)p.Day,view,hint));
 }
}

// One isolated, local renderer per film. A stopped app leaves pending jobs for next launch.
class Movies(Store store,string url){
 readonly Channel<string> queue=Channel.CreateUnbounded<string>();
 readonly ConcurrentDictionary<string,string> jobs=new();
 volatile string ticket="";
 volatile string rendering="";
 TaskCompletionSource<bool>? completion;
 string FileFor(Flight f)=>store.PathOf("Exports",$"{f.Start:yyyyMMdd-HHmmss}_{f.Id[..8]}_SkyView.mp4");
 public void Enqueue(Flight f){
  if(f.HasSky&&f.End!=null&&!File.Exists(FileFor(f))&&jobs.TryAdd(f.Id,"Vorgemerkt"))
   queue.Writer.TryWrite(f.Id);
 }
 public void Map(WebApplication app,Recorder rec){
  lock(store)foreach(var f in store.Flights)Enqueue(f);
  app.MapGet("/api/sky",(string? id)=>{
   lock(store){
    var current=rec.Current;
    bool recent=rec.Recent!=null&&DateTime.UtcNow-rec.RecentAt<TimeSpan.FromSeconds(75)&&current?.Status!="Unterwegs";
    var f=id!=null?store.Flights.Find(a=>a.Id==id):recent?rec.Recent:current;
    if(id!=null&&f==null)return Results.NotFound();
    var log=f==null?new SkyLog():f==current?rec.Sky:store.ReadSky(f.Id)??new SkyLog();
    var t=store.Tours.First(t=>t.Id==store.Active);
    var matches=store.Match(t);
    var next=t.Legs.FirstOrDefault(l=>!matches.ContainsKey(l.Id));
    var end=f?.B??log.Destination;
    var leg=f==null?null:t.Legs.Find(l=>l.A.Code==f.A?.Code&&l.B.Code==end?.Code);
    var job=f==null?null:File.Exists(FileFor(f))?"Bereit":jobs.GetValueOrDefault(f.Id);
    return Results.Text(JsonSerializer.Serialize(new{flight=f,log,end,leg,next,t.Name,done=matches.Count,total=t.Legs.Count,
     rec.Status,job,position=f==current?rec.Position:null},Store.Json),"application/json");
   }
  });
  app.MapGet("/api/film/{id}",(string id)=>{
   lock(store){
    var f=store.Flights.Find(a=>a.Id==id);
    if(f==null||!File.Exists(FileFor(f)))return Results.NotFound();
    return Results.File(FileFor(f),"video/mp4",enableRangeProcessing:true);
   }
  });
  app.MapPost("/api/render/{id}",async(HttpContext c,string id)=>{
   if(!IPAddress.IsLoopback(c.Connection.RemoteIpAddress!)||rendering!=id||ticket.Length==0||c.Request.Headers["X-Render"]!=ticket)return Results.StatusCode(403);
   var done=completion!;
   if(c.Request.ContentType?.StartsWith("text/plain")==true){
    var msg=await new StreamReader(c.Request.Body).ReadToEndAsync();
    done.TrySetException(new Exception(msg[..Math.Min(msg.Length,400)]));return Results.Ok();
   }
   var size=c.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
   if(size!=null)size.MaxRequestBodySize=100_000_000;
   Flight flight;
   lock(store)flight=store.Flights.First(x=>x.Id==id);
   var file=FileFor(flight);
   await using(var dst=File.Create(file+".part"))await c.Request.Body.CopyToAsync(dst);
   using(var input=File.OpenRead(file+".part")){
    var bytes=new byte[8];
    if(input.Length<1024||input.Read(bytes)!=8||System.Text.Encoding.ASCII.GetString(bytes,4,4)!="ftyp"){
     done.TrySetException(new Exception("MP4 unvollständig"));return Results.BadRequest();
    }
   }
   File.Move(file+".part",file,true);
   done.TrySetResult(true);return Results.Ok();
  });
 }
 public async Task Work(CancellationToken ct){
  await foreach(var id in queue.Reader.ReadAllAsync(ct)){
   try{
    Flight f;
    lock(store)f=store.Flights.First(a=>a.Id==id);
    while(f.End.HasValue&&DateTime.UtcNow-f.End.Value<TimeSpan.FromSeconds(90)){
     await Task.Delay(TimeSpan.FromSeconds(3),ct);
     lock(store)if(f.Photos.Any(p=>p.Reason=="Ankunft"))break;
    }
    await Render(id,ct);jobs[id]="Bereit";
   }catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}
   catch(Exception e){jobs[id]="Video ausstehend · "+e.Message;store.Log("SkyView "+id+" "+e);}
  }
 }
 async Task Render(string id,CancellationToken ct){
#if WINDOWS
  var browser=new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.LocalApplicationData}
   .SelectMany(d=>new[]{@"Microsoft\Edge\Application\msedge.exe",@"Google\Chrome\Application\chrome.exe"}.Select(p=>Path.Combine(Environment.GetFolderPath(d),p))).FirstOrDefault(File.Exists)
   ??throw new FileNotFoundException("Edge oder Chrome fehlt");
#else
  var browser=Environment.GetEnvironmentVariable("WTP_TEST_BROWSER")??throw new Exception("Testbrowser fehlt");
#endif
  jobs[id]="Video wird erstellt";
  var profile=Path.Combine(Path.GetTempPath(),"WorldTourPilot-"+Guid.NewGuid().ToString("N"));
  var start=new ProcessStartInfo(browser){UseShellExecute=false,CreateNoWindow=true};
  rendering=id;ticket=Guid.NewGuid().ToString("N");completion=new(TaskCreationOptions.RunContinuationsAsynchronously);
  foreach(var arg in new[]{"--headless=new","--no-first-run","--no-default-browser-check","--disable-extensions","--disable-background-networking","--disable-sync","--mute-audio","--user-data-dir="+profile,url+"passenger?id="+id+"#film="+ticket})start.ArgumentList.Add(arg);
  using var p=Process.Start(start)??throw new Exception("Browserstart fehlgeschlagen");
  try{
   try{p.PriorityClass=ProcessPriorityClass.BelowNormal;}catch(Exception){}
   await completion.Task.WaitAsync(TimeSpan.FromMinutes(8),ct);
  }finally{
   ticket="";rendering="";
   try{if(!p.HasExited){p.Kill(true);p.WaitForExit(3000);}}catch(Exception){}
   try{Directory.Delete(profile,true);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
}
