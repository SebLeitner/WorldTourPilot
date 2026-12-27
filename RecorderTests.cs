static class RecorderTests {
 public static void Generate(Store store,Flight flight){
  var box=new BlackBox(store);
  for(int n=0;n<=380*40;n++){
   double t=n/40d;
   var v=new double[BlackBox.Fields.Length];
   v[0]=63800000000d+t;
   var d=(t-350)*65;
   v[1]=45.4961+d*.743/111195;
   v[2]=12.3403+d*.669/78000;
   v[3]=v[45]=Math.Max(0,Math.Min(8000,Math.Min(t-30,350-t)*80));
   v[4]=-3.2;v[5]=.5;v[6]=42;v[13]=v[14]=.6;
   v[43]=t<=30||t>=350?1:0;
   v[44]=t<10?2:t<30?(t-10)*7:t<350?145:Math.Max(0,140-(t-350)*6);
   v[46]=t>250&&t<350?-210:t>30&&t<130?700:0;
   v[47]=v[44];v[48]=t>=350&&t<351?1.18:1;v[49]=8;v[50]=132;
   v[51]=t<10?0:3;v[52]=t>375?1:0;
   box.Frame(flight,v);
  }
  box.Close();
 }
 public static void Test(Store s,Flight f){
  void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
  Generate(s,f);
  var file=new BlackBox(s).FileFor(f.Id);
  var rows=BlackBox.Read(file);
  Check(rows.Count>1500&&rows.Zip(rows.Skip(1)).All(x=>x.First[0]<x.Second[0]),"Monotone Simulationszeit");
  int Rate(int t)=>rows.Count(x=>x[0]>=t*1000&&x[0]<(t+1)*1000);
  Check(Rate(5)==5&&Rate(27)==20&&Rate(100)==5&&Rate(210)==1&&Rate(349)==20,"5 / 20 / 5 / 1 / 20 Hz");
  var analysis=new FlightAnalysis(rows,"LIPZ");
  Check(analysis.Takeoff is >30000 and <30100&&analysis.Touchdown==350000&&analysis.Landing!=null,"Start, Landung und Bericht");
  Check(analysis.Marks.Any(x=>x.Name=="Parkposition")&&analysis.Marks.Any(x=>x.Name=="Reiseflug"),"Parkposition und Reiseflug");
  Check(BlackBox.Header.Split(',').Length==43,"43 Pflichtfelder");
  foreach(string part in new[]{"all","start","landing"}){
   var clip=analysis.Clip(part);
   Check(clip.Count>0&&BlackBox.Line(clip[0],clip[0][0]).StartsWith("0,")&&clip.All(x=>BlackBox.Line(x,clip[0][0]).Split(',').Length==43),"CSV "+part);
  }
  using(var a=File.Open(file,FileMode.Append))a.Write([100,0,0,0,12,23]);
  Check(BlackBox.Read(file).Count==rows.Count,"Defekten letzten Block übersprungen");
  File.Delete(file);
  var box=new BlackBox(s);
  var p=new double[BlackBox.Fields.Length];p[1]=48;p[2]=11;p[43]=1;
  box.Frame(f,p);Check(box.Active==null,"Stillstand am Gate");
  p[44]=4;box.Frame(f,p);box.Pause();
  var q=(double[])p.Clone();q[0]=500;box.Frame(f,q);q=(double[])p.Clone();q[0]=500.25;box.Frame(f,q);box.Close();
  Check(BlackBox.Read(file)[^1][0]==250,"Pause entfernt");
  var go=new FlightAnalysis(rows.Select(v=>{var r=(double[])v.Clone();if(v[0]>340000){r[43]=0;r[46]=600;r[45]=1600;}return r;}).ToList(),null);
  Check(go.Touchdown==null&&go.Marks.Any(m=>m.Name=="Durchstarten"),"Go-around ohne falschen Touchdown");
 }
}
