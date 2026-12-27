using System.Diagnostics;

static class Startup {
 public static string Phase="Programmstart";
 static readonly object Sync=new();
 public static string Write(string message){
  lock(Sync){
   foreach(bool temp in new[]{false,true}){
    try{
     var root=temp?Path.GetTempPath():Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
     var folder=Path.Combine(root,"WorldTourPilot","Logs");
     Directory.CreateDirectory(folder);
     var file=Path.Combine(folder,"startup.log");
     if(new FileInfo(file) is {Exists:true,Length:>2_000_000})File.Move(file,file+".old",true);
     File.AppendAllText(file,$"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{Environment.ProcessId}] {message}{Environment.NewLine}");
     return file;
    }catch(Exception){}
   }
   return "Protokoll konnte nicht geschrieben werden.";
  }
 }
 public static void Step(string phase){Phase=phase;Write(phase);}
 public static void Error(Exception ex,string title){
  string path=Write(title+" · "+Phase+Environment.NewLine+ex);
  string message=$"{Phase}\n\n{ex.GetBaseException().Message}\n\n{path}";
#if WINDOWS
  try{MessageBox.Show(message,"WorldTourPilot · "+title,MessageBoxButtons.OK,MessageBoxIcon.Error);}catch(Exception){}
#else
  Console.Error.WriteLine(message);
#endif
 }
#if WINDOWS
 public static void Open(string target){
  try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
  catch(Exception e){Error(new InvalidOperationException(target+"\n"+e.Message),"Bitte manuell öffnen");}
 }
 public const string SignalName="WorldTourPilot.Show.071";
 public static void Activate(){
  try{
   using var signal=EventWaitHandle.OpenExisting(SignalName);
   signal.Set();
   Write("Dashboard bei laufender Instanz angefordert");
  }catch(WaitHandleCannotBeOpenedException){
   MessageBox.Show("WorldTourPilot läuft bereits. Öffne das Symbol im Infobereich neben der Uhr. Bei einem Update dort zuerst die ältere Version beenden.","WorldTourPilot");
  }
 }
#endif
}
