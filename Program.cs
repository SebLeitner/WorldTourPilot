using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;

class Program {
 internal static bool NetworkAllowed(IPAddress? addr,bool lan){
  if(addr==null)return false;
  if(addr.IsIPv4MappedToIPv6)addr=addr.MapToIPv4();
  if(IPAddress.IsLoopback(addr))return true;
  if(!lan)return false;
  var b=addr.GetAddressBytes();
  return b.Length==4&&(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31||b[0]==169&&b[1]==254);
 }
 [STAThread]
 static int Main(string[] args){
  try{
   Startup.Step("Start 0.7.1 · "+AppContext.BaseDirectory);
   AppDomain.CurrentDomain.UnhandledException+=(_,e)=>Startup.Write("Unbehandelter Fehler: "+e.ExceptionObject);
#if WINDOWS
   ApplicationConfiguration.Initialize();
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
   Application.ThreadException+=(_,e)=>Startup.Error(e.Exception,"Oberflächenfehler");
#endif
   Run(args);
   Startup.Write("Normal beendet");
   return 0;
  }catch(Exception e){
   Startup.Error(e,"Start oder Betrieb fehlgeschlagen");
   return 1;
  }
 }
 static void Run(string[] args){
  if(args.Contains("--test")){Replay.Test();return;}
  using var single=new Mutex(true,"WorldTourPilot-05"+(args.Contains("--demo")?Environment.ProcessId.ToString():""),out var first);
  if(!first){
   Startup.Write("Zweite Instanz");
#if WINDOWS
   if(!args.Contains("--tray"))Startup.Activate();
#endif
   return;
  }
#if WINDOWS
  using var show=new EventWaitHandle(false,EventResetMode.AutoReset,Startup.SignalName);
#endif
  var root=Environment.GetEnvironmentVariable("WORLDTOURPILOT_DATA");
  if(string.IsNullOrWhiteSpace(root))root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"WorldTourPilot");
  Startup.Step("Reisejournal laden · "+root);
  var store=new Store(root);
  Startup.Step("Weboberfläche laden");
  var rec=new Recorder(store);
  var home=AppContext.BaseDirectory;
  var statics=Directory.Exists(Path.Combine(home,"wwwroot"))?Path.Combine(home,"wwwroot"):Path.GetFullPath("wwwroot");
  foreach(string asset in new[]{"index.html","app.js","recorder.js","style.css"})
   if(!File.Exists(Path.Combine(statics,asset)))throw new FileNotFoundException($"wwwroot/{asset} fehlt. Bitte das gesamte ZIP in einen neuen Ordner entpacken.");
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=home,WebRootPath=statics});
  var ip=store.Options.Lan?IPAddress.Any:IPAddress.Loopback;
  int port=store.Options.Port is >=1024 and <=65535?store.Options.Port:18766;
  int attempts=0;
  while(true){
   try{using var test=new TcpListener(ip,port);test.Start();break;}
   catch(SocketException){if(++attempts>=1024)throw;port=port>=65535?18766:port+1;}
  }
  var url=$"http://127.0.0.1:{port}/";
  builder.WebHost.UseUrls($"http://{ip}:{port}");
  var app=builder.Build();
  var movies=new Movies(store,url);
  string[] lanUrls=[];
  try{lanUrls=System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
   .Where(n=>n.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up)
   .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(u=>u.Address)
   .Where(a=>!IPAddress.IsLoopback(a)&&NetworkAllowed(a,store.Options.Lan))
   .Select(a=>$"http://{a}:{port}/passenger").Distinct().ToArray();}
  catch(System.Net.NetworkInformation.NetworkInformationException e){store.Log("LAN-Adressliste: "+e.Message);}
  bool Local(HttpContext c)=>IPAddress.IsLoopback(c.Connection.RemoteIpAddress!);
  app.Use(async(c,next)=>{
   var host=c.Request.Host.Host;
   if(host!="localhost"&&!IPAddress.TryParse(host,out _)){c.Response.StatusCode=403;return;}
   if(c.Request.Method=="POST"&&c.Request.Headers["X-WTP"]!="1"){c.Response.StatusCode=403;return;}
   if(!NetworkAllowed(c.Connection.RemoteIpAddress,store.Options.Lan)){c.Response.StatusCode=403;return;}
   if(c.Request.Path=="/passenger")c.Request.Path="/sky.html";
   if(c.Request.Path.StartsWithSegments("/api"))c.Response.Headers.CacheControl="no-store";
   await next();
  });
  app.UseDefaultFiles();app.UseStaticFiles();
  movies.Map(app,rec);
  RecordingApi.Map(app,store,rec);
  app.MapGet("/api/state",(HttpContext c)=>{
   lock(store){
    var t=store.Tours.First(x=>x.Id==store.Active);
    var matches=store.Match(t);
    return Results.Text(JsonSerializer.Serialize(new{store.Tours,store.Active,store.Flights,matches,
     recording=rec.Box.Muted?"Replay-Modus":rec.Box.State,muted=rec.Box.Muted,live=rec.Current,rec.Position,rec.Status,rec.Hint,rec.PhotoStatus,rec.PlanStatus,rec.Refreshing,port,
     root=Local(c)?root:"",lanUrls=Local(c)?lanUrls:[],settings=Local(c)?store.Options:null,
     airports=store.Airports.Count},Store.Json),"application/json");
   }
  });
  app.MapGet("/api/photo/{kind}/{file}",(string kind,string file)=>{
   if(!Regex.IsMatch(file,@"^[a-zA-Z0-9_-]+\.jpg$"))return Results.BadRequest();
   var path=store.PathOf(kind=="thumb"?"Thumbnails":"Photos",file);
   return File.Exists(path)?Results.File(path,"image/jpeg"):Results.NotFound();
  });
  app.MapGet("/api/airport/{code}",(string code)=>{lock(store)return Results.Json(store.Airports.GetValueOrDefault(code));});
  app.MapPost("/api/settings",(Settings s,HttpContext c)=>{
   if(!Local(c)||s.Port is <1024 or >65535||!Regex.IsMatch(s.Pilot??"x","^[0-9]{0,15}$"))return Results.BadRequest();
   lock(store){s=s with{DirectLan=true};store.Write("settings",s);store.Options=s;}return Results.Ok();
  });
  app.MapPost("/api/active/{id}",(string id)=>{
   lock(store){
    if(!store.Tours.Any(t=>t.Id==id))return Results.BadRequest();
    store.Active=id;store.Write("active",id);return Results.Ok();
   }
  });
  app.MapPost("/api/tour",(Tour t)=>{
   lock(store){
    bool Valid(Airport a)=>a!=null&&Regex.IsMatch(a.Code??"","^[A-Z0-9-]{2,10}$")&&Math.Abs(a.X)<=90&&Math.Abs(a.Y)<=180;
    if(string.IsNullOrWhiteSpace(t.Name)||t.Legs==null||t.Legs.Count is 0 or >500||
     t.Legs.Any(l=>l==null||!Valid(l.A)||!Valid(l.B)||l.Tip==null||l.Poi==null||l.Url==null))return Results.BadRequest();
    var old=store.Tours.Find(x=>x.Id==t.Id);
    var id=old?.Id??Guid.NewGuid().ToString("N");
    var used=new HashSet<string>();
    var legs=t.Legs.Select(l=>l with{Id=old?.Legs.Any(a=>a.Id==l.Id&&a.A.Code==l.A.Code&&a.B.Code==l.B.Code)==true&&used.Add(l.Id)?l.Id:Guid.NewGuid().ToString("N")}).ToList();
    store.PutTour(new(id,t.Name,legs));store.Active=id;store.Write("active",id);
    return Results.Ok();
   }
  });
  app.MapPost("/api/edit/{id}",(string id,JsonElement edit)=>{
   lock(store){
    var f=store.Flights.Find(x=>x.Id==id);
    if(f==null)return Results.NotFound();
    string Field(string k)=>edit.TryGetProperty(k,out var v)?v.GetString()??"":"";
    if(edit.TryGetProperty("note",out _))f.Note=Field("note");
    if(edit.TryGetProperty("star",out var star))f.Star=star.GetBoolean();
    if(f.Photos.Any(p=>p.File==Field("cover")))f.Cover=Field("cover");
    string fav=Field("favorite");
    if(f.Photos.Any(p=>p.File==fav)&&!f.Favorites.Remove(fav))f.Favorites.Add(fav);
    if(edit.TryGetProperty("link",out _)){
     var t=store.Tours.First(x=>x.Id==store.Active);
     var leg=Field("link");
     if(leg!=""&&!t.Legs.Any(l=>l.Id==leg))return Results.BadRequest();
     foreach(var other in store.Flights)if(other.Links.Remove(leg))store.Save(other);
     foreach(var l in t.Legs){
      f.Links.Remove(l.Id);
      if(!f.Ignore.Contains(l.Id))f.Ignore.Add(l.Id);
     }
     if(leg!=""){f.Links.Add(leg);f.Ignore.Remove(leg);}
    }
    store.Save(f);return Results.Ok();
   }
  });
  app.MapPost("/api/simbrief/refresh",async ()=>{
   await rec.RefreshPlan();
   return Results.Ok();
  });
  app.MapPost("/api/photo",()=>{lock(store)rec.Photo("Favorit");return Results.Ok();});
  Startup.Step("Webserver starten · "+url);
  app.Start();
  Startup.Step("Dashboard bereit · "+url);
  rec.Finished=movies.Enqueue;
  using var stop=new CancellationTokenSource();
  _=Task.Run(()=>movies.Work(stop.Token));
  store.Log(url);
  _=Task.Run(async()=>{
   try{await store.LoadAirports();}catch(Exception ex){store.Log(ex.Message);}
   while(true){await Task.Delay(TimeSpan.FromMinutes(30));try{store.Backup();}catch(Exception ex){store.Log(ex.Message);}}
  });
#if WINDOWS
  Startup.Step("Tray starten");
  var desktop=new Desktop(store,rec);
  _=Task.Run(()=>Sim.Run(store,rec));
  desktop.Run(url,show,args.Contains("--tray"));
  lock(store)rec.Reset();
  stop.Cancel();
  app.StopAsync().GetAwaiter().GetResult();
#else
  if(args.Contains("--demo"))Replay.Demo(store);
  foreach(var f in store.Flights)movies.Enqueue(f);
  app.WaitForShutdown();
#endif
 }
}
