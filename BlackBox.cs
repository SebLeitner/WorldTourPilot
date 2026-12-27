using System.IO.Compression;
using System.Globalization;

// The first 43 values match Sky Dolly's Flight Recorder CSV schema.
// All further fields are local, versioned data used by the report.
sealed class BlackBox(Store store) {
 internal const string Header="Milliseconds,Latitude,Longitude,Altitude,Pitch,Bank,TrueHeading,VelocityBodyX,VelocityBodyY,VelocityBodyZ,RotationVelocityBodyX,RotationVelocityBodyY,RotationVelocityBodyZ,ThrottleLeverPosition1,ThrottleLeverPosition2,ThrottleLeverPosition3,ThrottleLeverPosition4,PropellerLeverPosition1,PropellerLeverPosition2,PropellerLeverPosition3,PropellerLeverPosition4,RudderPosition,ElevatorPosition,AileronPosition,LeadingEdgeFlapsLeftPercent,LeadingEdgeFlapsRightPercent,TrailingEdgeFlapsLeftPercent,TrailingEdgeFlapsRightPercent,SpoilerHandlePosition,FlapsHandleIndex,BrakeLeftPosition,BrakeRightPosition,WaterRudderHandlePosition,GearHandlePosition,LightTaxi,LightLanding,LightStrobe,LightBeacon,LightNav,LightWing,LightLogo,LightRecognition,LightCabin";
 internal static readonly string[] Fields=[
  "ABSOLUTE TIME|seconds","PLANE LATITUDE|degrees","PLANE LONGITUDE|degrees","PLANE ALTITUDE|feet",
  "PLANE PITCH DEGREES|degrees","PLANE BANK DEGREES|degrees","PLANE HEADING DEGREES TRUE|degrees",
  ..Axes("VELOCITY BODY","feet per second"),..Axes("ROTATION VELOCITY BODY","radians per second"),
  ..Levers("THROTTLE"),..Levers("PROPELLER"),
  "RUDDER POSITION|position","ELEVATOR POSITION|position","AILERON POSITION|position",
  "LEADING EDGE FLAPS LEFT PERCENT|position","LEADING EDGE FLAPS RIGHT PERCENT|position",
  "TRAILING EDGE FLAPS LEFT PERCENT|position","TRAILING EDGE FLAPS RIGHT PERCENT|position",
  "SPOILERS HANDLE POSITION|percent","FLAPS HANDLE INDEX|number",
  "BRAKE LEFT POSITION|position","BRAKE RIGHT POSITION|position","WATER RUDDER HANDLE POSITION|percent over 100",
  "GEAR HANDLE POSITION|bool",
  .."TAXI LANDING STROBE BEACON NAV WING LOGO RECOGNITION CABIN".Split().Select(x=>"LIGHT "+x+"|bool"),
  "SIM ON GROUND|bool","GROUND VELOCITY|knots","PLANE ALT ABOVE GROUND|feet","VERTICAL SPEED|feet per minute",
  "AIRSPEED INDICATED|knots","G FORCE|GForce","AMBIENT WIND VELOCITY|knots","AMBIENT WIND DIRECTION|degrees",
  "PUSHBACK STATE|enum","BRAKE PARKING POSITION|bool"
 ];
 static IEnumerable<string> Axes(string name,string unit)=>"XYZ".Select(x=>$"{name} {x}|{unit}");
 static IEnumerable<string> Levers(string kind)=>Enumerable.Range(1,4).Select(n=>$"GENERAL ENG {kind} LEVER POSITION:{n}|position");
 public string? Active {get;private set;}
 public string State="Bereit";
 public bool Muted;
 FileStream? output;
 Flight? flight;
 readonly List<double[]> buffer=[];
 double clock=-1,elapsed,next,levelSince;
 bool ground,failed;
 int rate;
 public string FileFor(string id)=>store.PathOf("Recordings",id+".wtp1");
 public void Pause()=>clock=-1;
 public void Connected(){
  failed=false;
  State="Bereit";
 }
 public void Fail(string message){
  failed=true;State="Rekorder gestoppt · siehe Protokoll";store.Log(message);
 }
 public void Frame(Flight f,double[] v){
  if(Muted||failed||v.Any(x=>!double.IsFinite(x))||Math.Abs(v[1])>90||Math.Abs(v[2])>180||v[1]==0&&v[2]==0)return;
  bool on=v[43]!=0;
  if(flight!=null&&flight!=f)Close();
  if(flight==null){
   if(on&&v[44]<0.6)return;
   flight=f;Active=f.Id;ground=on;
  }
  double dt=clock<0?0:v[0]-clock;
  clock=v[0];
  if(dt>0&&dt<5)elapsed+=dt*1000;
  if(on||v[45]<5000||Math.Abs(v[46])>250)levelSince=elapsed;
  int hz=on?(v[44]>=40?20:5):v[45]<2500?20:elapsed-levelSince>=60000?1:5;
  if(rate==hz&&ground==on&&elapsed+0.01<next)return;
  next=rate!=hz||ground!=on||elapsed-next>1000d/hz?elapsed+1000d/hz:next+1000d/hz;
  rate=hz;ground=on;
  v[0]=Math.Round(elapsed);
  if(v[0]<=last)return;
  last=v[0];
  buffer.Add(v);
  State=$"REC · bis {hz} Hz";
  if(elapsed-buffer[0][0]>=4900)Flush();
 }
 double last=-1;
 // Independent blocks, so a torn final write cannot damage earlier samples.
 void Flush(){
  if(buffer.Count==0||failed)return;
  try{
   output??=new FileStream(FileFor(Active!),FileMode.CreateNew,FileAccess.Write,FileShare.Read);
   using var block=new MemoryStream();
   using(var zip=new GZipStream(block,CompressionLevel.Fastest,true))
   using(var w=new BinaryWriter(zip))
    foreach(var row in buffer)foreach(double x in row)w.Write(x);
   output.Write(BitConverter.GetBytes((int)block.Length));
   block.Position=0;block.CopyTo(output);output.Flush(true);
   buffer.Clear();
  }catch(Exception e){Fail(e.Message);}
 }
 public void Close(){
  if(flight!=null){
   try{
    Flush();output?.Dispose();
    if(flight.Status=="In Vorbereitung"&&output!=null)File.Delete(FileFor(flight.Id));
   }catch(Exception e){Fail(e.Message);}
  }
  buffer.Clear();output=null;flight=null;Active=null;clock=last=-1;elapsed=next=levelSince=rate=0;
  if(!failed)State="Bereit";
 }
 public static List<double[]> Read(string file){
  var rows=new List<double[]>();
  using var reader=new BinaryReader(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete));
  var stream=reader.BaseStream;
  long end=stream.Length;
  while(stream.Position+4<=end){
   int n=reader.ReadInt32();
   if(n<=0||n>4000000||stream.Position+n>end)break;
   using var bytes=new MemoryStream(reader.ReadBytes(n));
   using var zip=new GZipStream(bytes,CompressionMode.Decompress);
   using var ms=new MemoryStream();
   try{zip.CopyTo(ms);}catch(InvalidDataException){break;}
   if(ms.Length%(Fields.Length*8)!=0)break;
   ms.Position=0;
   using var data=new BinaryReader(ms);
   while(ms.Position<ms.Length){
    var row=new double[Fields.Length];
    for(int i=0;i<row.Length;i++)row[i]=data.ReadDouble();
    rows.Add(row);
   }
  }
  return rows;
 }
 public static string Line(double[] row,double start){
  var c=CultureInfo.InvariantCulture;
  return string.Join(",",Enumerable.Range(0,43).Select(i=>i==0?(row[0]-start).ToString("0",c):
   i==29||i>=33?Math.Round(row[i]).ToString("0",c):row[i].ToString("G15",c)));
 }
}
