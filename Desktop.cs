#if WINDOWS
using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using WinRT;
using System.Drawing.Imaging;

class Desktop : NativeWindow {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 readonly Recorder rec;
 readonly Store store;
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312)lock(store)rec.Photo("Favorit");
  base.WndProc(ref m);
 }
 public Desktop(Store s,Recorder r){store=s;rec=r;CreateHandle(new CreateParams());}
 static Icon LoadIcon(){
  try{return new Icon(Path.Combine(AppContext.BaseDirectory,"wwwroot","WorldTourPilot.ico"),SystemInformation.SmallIconSize);}
  catch(Exception ex){Startup.Write("Ersatzsymbol · "+ex.Message);return (Icon)SystemIcons.Application.Clone();}
 }
 public void Run(string url,EventWaitHandle show,bool background){
  using var icon=LoadIcon();
  using var tray=new NotifyIcon{Icon=icon,Text="WorldTourPilot",Visible=true};
  void Open(string target)=>Startup.Open(target);
  var menu=new ContextMenuStrip();
  tray.ContextMenuStrip=menu;
  tray.DoubleClick+=(_,_)=>Open(url);
  var next=menu.Items.Add("Nächste Etappe",null,(_,_)=>Open(url+"#tour"));
  menu.Opening+=(_,_)=>{lock(store){
   var t=store.Tours.First(x=>x.Id==store.Active);var match=store.Match(t);
   var leg=t.Legs.FirstOrDefault(l=>!match.ContainsKey(l.Id));
   next.Text=leg==null?"Reise abgeschlossen":$"Nächste Etappe   {leg.A.Code} → {leg.B.Code}";
  }};
  menu.Items.Add("Reisetagebuch",null,(_,_)=>Open(url));
  menu.Items.Add("SkyView · Passagieransicht",null,(_,_)=>Open(url+"passenger"));
  menu.Items.Add("Reisefilme",null,(_,_)=>Open(store.PathOf("Exports")));
  menu.Items.Add("Foto aufnehmen",null,(_,_)=>{lock(store)rec.Photo("Favorit");});
  menu.Items.Add("Datenordner",null,(_,_)=>Open(store.Root));
  menu.Items.Add("Einstellungen",null,(_,_)=>Open(url+"#settings"));
  menu.Items.Add("Beenden",null,(_,_)=>Application.Exit());
  var ui=new WindowsFormsSynchronizationContext();
  rec.Notify=msg=>ui.Post(_=>tray.ShowBalloonTip(5000,"WorldTourPilot",msg,ToolTipIcon.Info),null);
  var camera=new Camera(store,rec);
  rec.Capture=(f,p,label)=>_=Task.Run(()=>camera.Take(f,p,label));
  if(!RegisterHotKey(Handle,1,0x4003,0x7B))rec.PhotoStatus="Strg+Alt+F12 belegt";
  using var timer=new System.Windows.Forms.Timer{Interval=300};
  timer.Tick+=(_,_)=>{if(show.WaitOne(0))Open(url);};
  timer.Start();
  Startup.Step("Tray aktiv · "+url);
  if(!background)Open(url);
  try{tray.ShowBalloonTip(4000,"WorldTourPilot",url,ToolTipIcon.Info);}
  catch(Exception e){Startup.Write(e.ToString());}
  Application.Run(); UnregisterHotKey(Handle,1);DestroyHandle();
 }
}
class Camera(Store store,Recorder recorder){
 [ComImport,Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IWindowCapture { IntPtr CreateForWindow(IntPtr hwnd,ref Guid iid); }
 [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr a,int driver,IntPtr sw,uint flags,IntPtr levels,uint count,uint sdk,out IntPtr dev,out int level,out IntPtr ctx);
 [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr d,out IntPtr win);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
 static IDirect3DDevice Device(){
  Marshal.ThrowExceptionForHR(D3D11CreateDevice(0,1,0,32,0,0,7,out var d,out _,out var ctx));
  IntPtr dx=0,w=0;
  try{
   var id=new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
   Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d,in id,out dx));
   Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dx,out w));
   return MarshalInterface<IDirect3DDevice>.FromAbi(w);
  }finally{foreach(var p in new[]{d,ctx,dx,w})if(p!=0)Marshal.Release(p);}
 }
 readonly SemaphoreSlim busy=new(1);
 string previous="";
 public async Task Take(Flight f,Sample p,string label){
  if(!await busy.WaitAsync(300))return;
  try{
   var hwnd=Process.GetProcessesByName("FlightSimulator").Select(pr=>pr.MainWindowHandle).FirstOrDefault(h=>h!=0);
   if(hwnd==0||IsIconic(hwnd))throw new InvalidOperationException("MSFS-Fenster nicht sichtbar");
   var factory=GraphicsCaptureItem.As<IWindowCapture>();
   var iid=new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
   var ptr=factory.CreateForWindow(hwnd,ref iid);
   GraphicsCaptureItem item;
   try{item=GraphicsCaptureItem.FromAbi(ptr);}finally{Marshal.Release(ptr);}
   using var device=Device();
   using var pool=Direct3D11CaptureFramePool.CreateFreeThreaded(device,DirectXPixelFormat.B8G8R8A8UIntNormalized,2,item.Size);
   using var session=pool.CreateCaptureSession(item);
   var ready=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
   pool.FrameArrived+=(_,_)=>ready.TrySetResult(true);
   session.StartCapture();
   await ready.Task.WaitAsync(TimeSpan.FromSeconds(4));
   using var frame=pool.TryGetNextFrame();
   using var pixels=await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface);
   using var stream=new InMemoryRandomAccessStream();
   var enc=await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId,stream);
   enc.SetSoftwareBitmap(pixels);await enc.FlushAsync();stream.Seek(0);
   using var src=stream.AsStreamForRead();
   using var bitmap=new Bitmap(src);
   using var tiny=new Bitmap(bitmap,16,10);
   string signature=string.Concat(Enumerable.Range(0,160).Select(i=>(char)(tiny.GetPixel(i%16,i/16).GetBrightness()*32)));
   if(label!="Favorit"&&signature==previous)return;
   var time=DateTime.UtcNow;
   var file=$"{time:yyyyMMdd_HHmmss_fff}_{f.Id[..8]}_{label}.jpg";
   stream.Seek(0);
   using(var output=File.Create(store.PathOf("Photos",file)))await src.CopyToAsync(output);
   using var thumb=new Bitmap(bitmap,480,Math.Max(1,bitmap.Height*480/bitmap.Width));
   thumb.Save(store.PathOf("Thumbnails",file),ImageFormat.Jpeg);
   previous=signature;
   lock(store){
    f.Photos.Add(new(file,label,time,p.X,p.Y,(int)p.Alt,(int)p.Camera));
    if(label=="Favorit")f.Favorites.Add(file);
    if(f.Status!="In Vorbereitung")store.Save(f);
    recorder.PhotoStatus="Letztes Foto · "+label;
   }
  }catch(Exception e){recorder.PhotoStatus="Foto fehlgeschlagen · "+e.Message;store.Log(e.ToString());}
  finally{busy.Release();}
 }
}
#endif
