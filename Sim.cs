using System.Runtime.InteropServices;

// Native x64 SimConnect C API. One polling thread owns the handle.
static class Sim {
 const string Dll="SimConnect.dll";
 [DllImport(Dll)] static extern int SimConnect_Open(out IntPtr h,string name,IntPtr window,uint msg,IntPtr ev,uint config);
 [DllImport(Dll)] static extern int SimConnect_Close(IntPtr h);
 [DllImport(Dll)] static extern int SimConnect_SubscribeToSystemEvent(IntPtr h,uint id,string name);
 [DllImport(Dll)] static extern int SimConnect_AddToDataDefinition(IntPtr h,uint id,string name,string units,uint type,float epsilon,uint datum);
 [DllImport(Dll)] static extern int SimConnect_RequestDataOnSimObject(IntPtr h,uint req,uint def,uint obj,uint period,uint flags,uint origin,uint interval,uint limit);
 [DllImport(Dll)] static extern int SimConnect_GetNextDispatch(IntPtr h,out IntPtr data,out uint len);
 [DllImport(Dll)] static extern int SimConnect_GetLastSentPacketID(IntPtr h,out uint id);
 static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
 public static void Run(Store s,Recorder r){
  if(!File.Exists(Path.Combine(AppContext.BaseDirectory,Dll))){
   // Reuse an existing installation when running a freshly extracted portable package.
   string[] candidates=[
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WorldTourPilot",Dll),
    Path.Combine(Environment.GetEnvironmentVariable("MSFS_SDK")??@"C:\MSFS SDK","SimConnect SDK","lib",Dll)
   ];
   var lib=candidates.FirstOrDefault(x=>Path.IsPathFullyQualified(x)&&File.Exists(x));
   if(lib!=null)NativeLibrary.SetDllImportResolver(typeof(Sim).Assembly,(name,asm,flags)=>
    name==Dll&&NativeLibrary.TryLoad(lib,out var handle)?handle:0);
  }
  while(true){
   IntPtr h=IntPtr.Zero;
   try{
    Check(SimConnect_Open(out h,"WorldTourPilot",0,0,0,0));
    string[] events=["SimStart","SimStop","Pause_EX1","FlightLoaded","Crashed","CrashReset"];
    for(int i=0;i<events.Length;i++)Check(SimConnect_SubscribeToSystemEvent(h,(uint)(10+i),events[i]));
    foreach(var item in new[]{"PLANE LATITUDE:degrees","PLANE LONGITUDE:degrees","SIM ON GROUND:Bool","GROUND VELOCITY:knots","PLANE ALTITUDE:feet","PLANE ALT ABOVE GROUND:feet","CAMERA STATE:Enum","BRAKE PARKING POSITION:Bool","SIMULATION RATE:number","PLANE HEADING DEGREES TRUE:degrees","AMBIENT TEMPERATURE:celsius","ZULU TIME:seconds","ZULU DAY OF YEAR:number"}){
     var v=item.Split(':');Check(SimConnect_AddToDataDefinition(h,1,v[0],v[1],4,0,uint.MaxValue));
    }
    Check(SimConnect_RequestDataOnSimObject(h,1,1,0,4,0,0,0,0));
    lock(s)r.Box.Connected();
    var packets=new Dictionary<int,string>();
    try{
     foreach(var field in BlackBox.Fields){
      var pair=field.Split('|');
      Check(SimConnect_AddToDataDefinition(h,2,pair[0],pair[1],4,0,uint.MaxValue));
      Check(SimConnect_GetLastSentPacketID(h,out uint packet));packets[(int)packet]=field;
     }
     Check(SimConnect_RequestDataOnSimObject(h,2,2,0,3,0,0,0,0));
     Check(SimConnect_GetLastSentPacketID(h,out uint request));packets[(int)request]="Frame request";
    }catch(Exception e){r.Box.Fail(e.Message);}
    bool running=true,paused=false,inFlight=false;long time=0;
    lock(s)r.Status="MSFS verbunden";
    while(true){
     if(SimConnect_GetNextDispatch(h,out var ptr,out var size)<0||ptr==0){Thread.Sleep(8);continue;}
     int Read(int offset)=>Marshal.ReadInt32(ptr,offset);
     var type=Read(8);
     if(type==0){Thread.Sleep(8);continue;}
     if(type==3)break;
     if(type==1&&packets.TryGetValue(Read(16),out var fieldName)){
      lock(s)r.Box.Fail($"Flight Recorder {fieldName} · SimConnect {Read(12)}");
      continue;
     }
     if(type==1)throw new IOException($"SimConnect Fehler {Read(12)} Paket {Read(16)}");
     lock(s){
      if(type is 4 or 6){
       r.Box.Pause();
       int ev=Read(16);
       if(ev==10)running=true;
       if(ev==11)running=false;
       if(ev==12)paused=(Read(20)&13)!=0;
       if(ev is 13 or 14 or 15){r.Reset();inFlight=false;}
       time=0;
      }
      if(r.Box.Muted)continue;
      if(type==8&&Read(12)==2&&size>=40+BlackBox.Fields.Length*8&&running&&!paused&&inFlight&&r.Current is {} f){
       var frame=new double[BlackBox.Fields.Length];
       Marshal.Copy(ptr+40,frame,0,frame.Length);
       r.Box.Frame(f,frame);
      }
      if(type==8&&size>=144&&Read(12)==1&&running&&!paused){
       double[] v=new double[13];Marshal.Copy(ptr+40,v,0,v.Length);
       if(v[6]<2||v[6]>19){r.Box.Pause();inFlight=false;continue;}
       inFlight=true;
       long now=Environment.TickCount64;
       r.Tick(new(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7],v[8],v[9],v[10],v[11],v[12]),time==0?1:(now-time)/1000d);
       time=now;
      }
     }
    }
   }catch(Exception ex){
    lock(s)r.Status=ex is DllNotFoundException?"SimConnect.dll fehlt":"Warte auf MSFS";
    if(ex is IOException||h!=0)s.Log(ex.Message);
   }finally{
    if(h!=0)SimConnect_Close(h);
    lock(s){r.Reset();if(!r.Status.Contains("dll"))r.Status="Warte auf MSFS";}
   }
   Thread.Sleep(5000);
  }
 }
}
