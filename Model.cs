using Microsoft.Data.Sqlite;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;

record Airport(string Code,string Name,double X,double Y,string Country);
record Leg(string Id,Airport A,Airport B,int Nm=0,int Minutes=0,string Tip="",string Poi="",double Lat=0,double Lon=0,string Month="",string Addon="",string Url="");
record Tour(string Id,string Name,List<Leg> Legs);
record Shot(string File,string Reason,DateTime Time,double X,double Y,int Alt,int Camera);
record Settings(string Pilot="",bool Photos=true,int Port=18766,bool Lan=true,bool Hints=true,bool DirectLan=false);
record Sample(double X,double Y,double Ground,double Speed,double Alt,double Height,double Camera,double Brake,double Rate=1,double Heading=0,double Temp=0,double Utc=0,double Day=1);
class Flight {
 public string Id {get;set;}=Guid.NewGuid().ToString("N");
 public Airport? A {get;set;}
 public Airport? B {get;set;}
 public string Status {get;set;}="In Vorbereitung";
 public DateTime Start {get;set;}=DateTime.UtcNow;
 public DateTime? End {get;set;}
 public int Seconds {get;set;}
 public double Nm {get;set;}
 public bool HasSky {get;set;}
 public int Peak {get;set;}
 public string Note {get;set;}="";
 public string Cover {get;set;}="";
 public bool Star {get;set;}
 public bool Plan {get;set;}
 public bool Gap {get;set;}
 public List<double[]> Track {get;set;}=[];
 public List<Shot> Photos {get;set;}=[];
 public List<string> Favorites {get;set;}=[];
 public List<string> Links {get;set;}=[];
 public List<string> Ignore {get;set;}=[];
}
class Store {
 public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
 public readonly string Root;
 readonly SqliteConnection db;
 public readonly List<Tour> Tours=[];
 public readonly List<Flight> Flights=[];
 public Settings Options=new();
 public string Active="world";
 public Dictionary<string,Airport> Airports=new();
 public string PathOf(string dir,string file="")=>Path.Combine(Root,dir,file);
 public Store(string root){
  Root=root;
  foreach(string dir in "Recordings Database Photos Thumbnails FlightPlans Tours Backups Exports Logs".Split())Directory.CreateDirectory(PathOf(dir));
  db=new(new SqliteConnectionStringBuilder{DataSource=PathOf("Database","journal.db"),Pooling=false}.ToString());
  db.Open();
  using var cmd=db.CreateCommand();
  cmd.CommandText="CREATE TABLE IF NOT EXISTS items(k TEXT PRIMARY KEY, v TEXT NOT NULL)";
  cmd.ExecuteNonQuery();
  cmd.CommandText="SELECT k,v FROM items";
  using(var r=cmd.ExecuteReader())while(r.Read()){
   var k=r.GetString(0);var v=r.GetString(1);
   if(k=="settings")Options=JsonSerializer.Deserialize<Settings>(v,Json)!;
   if(k=="active")Active=JsonSerializer.Deserialize<string>(v)!;
   if(k.StartsWith("tour/"))Tours.Add(JsonSerializer.Deserialize<Tour>(v,Json)!);
   if(k.StartsWith("flight/"))Flights.Add(JsonSerializer.Deserialize<Flight>(v,Json)!);
  }
  var seed=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Tour.json"));
  File.WriteAllText(PathOf("Tours","Original.json"),seed);
  if(Tours.Count==0)PutTour(JsonSerializer.Deserialize<Tour>(seed,Json)!);
  if(!Tours.Any(t=>t.Id==Active))Active=Tours[0].Id;
  foreach(var t in Tours)Index(t);
  foreach(var f in Flights.Where(f=>f.Status=="Unterwegs")){f.Status="Unterbrochen";Save(f);}
  if(!Options.DirectLan){
   Options=Options with{Lan=true,DirectLan=true};Write("settings",Options);
  }
  try{Backup();}catch(Exception e){Startup.Write("Tagesbackup fehlgeschlagen · "+e);}
 }
 public void Log(string msg){try{File.AppendAllText(PathOf("Logs","app.log"),$"{DateTime.Now:s} {msg}\n");}catch(IOException){}}
 public void Backup(){
  lock(this){
   var name=PathOf("Backups",$"journal-{DateTime.Now:yyyy-MM-dd}.db");
   if(!File.Exists(name)){
    using(var dest=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=name+".tmp",Pooling=false}.ToString())){
     dest.Open();db.BackupDatabase(dest);
    }
    File.Move(name+".tmp",name);
    foreach(var old in Directory.GetFiles(PathOf("Backups"),"journal-????-??-??.db").OrderDescending().Skip(30))File.Delete(old);
   }
  }
 }
 public void Write(string k,object v){
  using var c=db.CreateCommand();
  c.CommandText="INSERT OR REPLACE INTO items VALUES($k,$v)";
  c.Parameters.AddWithValue("$k",k);c.Parameters.AddWithValue("$v",JsonSerializer.Serialize(v,Json));c.ExecuteNonQuery();
 }
 public SkyLog? ReadSky(string id){
  using var cmd=db.CreateCommand();
  cmd.CommandText="SELECT v FROM items WHERE k=$id";
  cmd.Parameters.AddWithValue("$id","sky/"+id);
  return cmd.ExecuteScalar() is string json?JsonSerializer.Deserialize<SkyLog>(json,Json):null;
 }
 public void Save(Flight f){Write("flight/"+f.Id,f);if(!Flights.Contains(f))Flights.Add(f);}
 public void PutTour(Tour t){
  Write("tour/"+t.Id,t);Tours.RemoveAll(o=>o.Id==t.Id);Tours.Add(t);Index(t);
  File.WriteAllText(PathOf("Tours",t.Id+".json"),JsonSerializer.Serialize(t,Json));
 }
 void Index(Tour t){foreach(var l in t.Legs){Airports[l.A.Code]=l.A;Airports[l.B.Code]=l.B;}}
 public async Task LoadAirports(){
  var path=PathOf("Database","airports.csv");
  var included=Path.Combine(AppContext.BaseDirectory,"airports.csv");
  if(!File.Exists(path)&&File.Exists(included))File.Copy(included,path);
  if(!File.Exists(path)){
   using var h=new HttpClient{Timeout=TimeSpan.FromSeconds(90)};
   var bytes=await h.GetByteArrayAsync("https://davidmegginson.github.io/ourairports-data/airports.csv");
   File.WriteAllBytes(path+".tmp",bytes);File.Move(path+".tmp",path);
  }
  using var csv=new TextFieldParser(path);csv.SetDelimiters(",");
  var header=csv.ReadFields()!;int Col(string key)=>Array.IndexOf(header,key);
  var list=new Dictionary<string,Airport>();
  while(!csv.EndOfData){
   var row=csv.ReadFields()!;
   string Get(string k)=>row[Col(k)];
   if(!Get("type").EndsWith("_airport"))continue;
   var code=Get("icao_code");if(code=="")code=Get("ident");
   list[code]=new(code,Get("municipality")==""?Get("name"):Get("municipality"),double.Parse(Get("latitude_deg"),System.Globalization.CultureInfo.InvariantCulture),double.Parse(Get("longitude_deg"),System.Globalization.CultureInfo.InvariantCulture),Get("iso_country"));
  }
  lock(this){foreach(var a in Airports.Values)list[a.Code]=a;Airports=list;}
 }
 public Airport? Near(Sample p)=>Airports.Values.Where(a=>Math.Abs(a.X-p.X)<.11 && Geo.Nm(a.X,a.Y,p.X,p.Y)<6)
 .MinBy(a=>Geo.Nm(a.X,a.Y,p.X,p.Y));
 public Dictionary<string,string> Match(Tour tour){
  Dictionary<string,string> result=new();
  foreach(var f in Flights.OrderByDescending(f=>f.Links.Count).ThenBy(f=>f.Start)){
   var leg=tour.Legs.FirstOrDefault(l=>f.Links.Contains(l.Id)) ??
     (f.Status=="Gelandet" ? tour.Legs.FirstOrDefault(l=>l.A.Code==f.A?.Code&&l.B.Code==f.B?.Code&&!f.Ignore.Contains(l.Id)&&!result.ContainsKey(l.Id)):null);
   if(leg!=null)result.TryAdd(leg.Id,f.Id);
  }
  return result;
 }
}
static class Geo {
 public static double Nm(double x,double y,double a,double b){
  const double r=Math.PI/180;
  return 6880.13*Math.Asin(Math.Sqrt(Math.Clamp(Math.Pow(Math.Sin((x-a)*r/2),2)+Math.Cos(x*r)*Math.Cos(a*r)*Math.Pow(Math.Sin((y-b)*r/2),2),0,1)));
 }
}
