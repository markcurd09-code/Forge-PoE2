using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
class Reader{
 public static async Task<string[]> Read(Bitmap b,Dictionary<string,Rectangle> loc=null){
 var language=OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(l=>l.LanguageTag.StartsWith("en"));
 if(language==null)throw new Exception("Install English OCR in Windows language options.");
 var engine=OcrEngine.TryCreateFromLanguage(language);
 var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
 byte[] buf=new byte[b.Width*b.Height*4];
 try{Marshal.Copy(d.Scan0,buf,0,buf.Length);}finally{b.UnlockBits(d);}
 using(var writer=new Windows.Storage.Streams.DataWriter()){writer.WriteBytes(buf);using(var sb=SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(),BitmapPixelFormat.Bgra8,b.Width,b.Height,BitmapAlphaMode.Ignore)){
 var t=new TaskCompletionSource<OcrResult>();var op=engine.RecognizeAsync(sb);op.Completed=(sender,state)=>{try{t.SetResult(sender.GetResults());}catch(Exception e){t.SetException(e);}}; var result=await t.Task;
 if(loc!=null)foreach(var line in result.Lines){
 if(!Regex.IsMatch(line.Text,@"^(Fire|Cold|Lightning|Chaos)( Resistance)?$",RegexOptions.IgnoreCase))continue;
 var word=line.Words.Last();object rect=typeof(OcrWord).GetProperty("BoundingRect").GetValue(word);
 Func<string,int> get=k=>(int)Math.Round(Convert.ToDouble(rect.GetType().GetProperty(k).GetValue(rect)));
 loc[line.Text.Split(' ')[0].ToLowerInvariant()]=new Rectangle(get("X"),get("Y"),get("Width"),get("Height"));}
 return result.Lines.Select(l=>l.Text).ToArray();}}
 }
}

partial class Forge{
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr hwnd,out Rectangle rect);
 [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr hwnd,ref Point pnt);
 static readonly string[] names={"Fire","Cold","Lightning","Chaos"};
 const string scanHint="Open your character sheet in PoE 2 and tap F7 to save all four resistances.";bool mapping;Label scanState;NumericUpDown chaos;
 static int? Value(string line){
 string s=Regex.Replace(line.Replace('−','-').Replace('–','-').Replace('％','%'),@"\s+","").Replace("0/0","%").Replace("O/O","%").Replace("O%","0%").Replace("o%","0%");
 if(Regex.IsMatch(s,@"^\([+-]?\d{1,3}%\)$")){int only=int.Parse(s.Trim('(',')','%'));if(only< -200||only>500)return null;return only;}var m=Regex.Match(s,@"^([+-]?\d{1,3})%(?:\(([+-]?\d{1,3})%\))?$");
 if(!m.Success)return null;
 int v=int.Parse(m.Groups[1].Value),r=m.Groups[2].Success?int.Parse(m.Groups[2].Value):v;
 if(v>90||v< -200||r<v||r>500)return null;
 return r;
 }
 static int[] ParseSheet(string[] lines){
 var vals=new int?[4];
 for(int i=0;i<4;i++){
 foreach(var line in lines){
 var match=Regex.Match(line,@"^\W*"+names[i]+@"(?:\s+Resistances?)?\s*:?\s*([+\-−–\d(].*)$",RegexOptions.IgnoreCase);
 if(match.Success){var v=Value(match.Groups[1].Value);if(vals[i]!=null||!v.HasValue)return null;vals[i]=v;}
 }}
 return vals.All(x=>x.HasValue)?vals.Select(x=>x.Value).ToArray():null;
 }
 static Bitmap Contrast(Bitmap src,double scale){
 var b=new Bitmap((int)(src.Width*scale),(int)(src.Height*scale));
 using(var g=Graphics.FromImage(b))using(var attr=new System.Drawing.Imaging.ImageAttributes()){
 var m=new System.Drawing.Imaging.ColorMatrix();m.Matrix00=m.Matrix11=m.Matrix22=-1;m.Matrix40=m.Matrix41=m.Matrix42=1;
 attr.SetColorMatrix(m);g.DrawImage(src,new Rectangle(Point.Empty,b.Size),0,0,src.Width,src.Height,GraphicsUnit.Pixel,attr);}
 return b;
 }
 static async Task<int[]> Extract(Bitmap shot,int[] map){
 if(map==null||map.Length!=18||map[0]!=shot.Width||map[1]!=shot.Height){
 int w=Math.Min(shot.Width,2000);
 using(var scaled=new Bitmap(shot,w,Math.Min(3000,(int)(shot.Height*(double)w/shot.Width)))){
 var loc=new Dictionary<string,Rectangle>();var found=ParseSheet(await Reader.Read(scaled,loc));if(found!=null)return found;
 if(loc.Count==4){
 var bounds=new List<int>{scaled.Width,scaled.Height};
 foreach(var key in names){
 var box=loc[key.ToLowerInvariant()];int hh=box.Height;
 var zone=Rectangle.Intersect(new Rectangle(Point.Empty,scaled.Size),new Rectangle(box.Right+3,box.Y-hh/2,hh*16,hh*2));
 bounds.AddRange(new[]{zone.X,zone.Y,zone.Width,zone.Height});}
 found=await Extract(scaled,bounds.ToArray());if(found!=null)return found;}
 using(var neg=Contrast(scaled,1.25)){var rows=await Reader.Read(neg);return ParseSheet(rows);}}}
 var values=new int[4];
 for(int i=0;i<4;i++){
 int j=2+i*4;var rect=new Rectangle(map[j],map[j+1],map[j+2],map[j+3]);
 if(rect.Width<10||rect.Height<6||!new Rectangle(Point.Empty,shot.Size).Contains(rect))return null;
 int width=Math.Min(1400,(int)(rect.Width*64.0/rect.Height));
 using(var crop=new Bitmap(width+40,94)){
 using(var g=Graphics.FromImage(crop)){g.Clear(Color.Black);g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;g.DrawImage(shot,new Rectangle(20,15,width,64),rect,GraphicsUnit.Pixel);}
 var lines=await Reader.Read(crop);
 var v=Value(string.Join(" ",lines));if(!v.HasValue)foreach(var scale in new[]{0.8,1.2,0.6}){
 using(var neg=Contrast(crop,scale)){var text=string.Join(" ",await Reader.Read(neg));v=Value(text);if(v.HasValue)break;}}
 values[i]=v??-999;}
 }
 return values.Contains(-999)?null:values;
 }
 int[] SelectAreas(Bitmap frame){
 using(var d=new Form{Text="Forge  /  Resistance setup",WindowState=FormWindowState.Maximized,BackColor=bg,KeyPreview=true,TopMost=true}){
 var pic=new PictureBox{Dock=DockStyle.Fill,Image=frame,SizeMode=PictureBoxSizeMode.Zoom};
 var guide=new Label{Dock=DockStyle.Top,Height=55,ForeColor=gold,TextAlign=ContentAlignment.MiddleCenter,Font=Font};
 d.Controls.Add(pic);d.Controls.Add(guide);
 var list=new List<int>{frame.Width,frame.Height};int step=0;Point start=Point.Empty;Rectangle drag=Rectangle.Empty;bool held=false;
 Action prompt=()=>guide.Text="Drag around "+names[step]+" percentages only, including brackets.   "+(step+1)+" / 4     •     Esc cancels";
 prompt();d.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)d.Close();};
 pic.MouseDown+=(o,e)=>{start=e.Location;held=true;};
 pic.MouseMove+=(o,e)=>{if(!held)return;drag=new Rectangle(Math.Min(start.X,e.X),Math.Min(start.Y,e.Y),Math.Abs(start.X-e.X),Math.Abs(start.Y-e.Y));pic.Invalidate();};
 pic.Paint+=(o,e)=>{if(held)e.Graphics.DrawRectangle(Pens.Lime,drag);};
 pic.MouseUp+=(o,e)=>{
 held=false;double z=Math.Min(pic.Width/(double)frame.Width,pic.Height/(double)frame.Height);
 int x=(int)((drag.X-(pic.Width-frame.Width*z)/2)/z),y=(int)((drag.Y-(pic.Height-frame.Height*z)/2)/z);
 var r=Rectangle.Intersect(new Rectangle(Point.Empty,frame.Size),new Rectangle(x,y,(int)Math.Ceiling(drag.Width/z),(int)Math.Ceiling(drag.Height/z)));
 drag=Rectangle.Empty;pic.Invalidate();if(r.Width<10||r.Height<6)return;
 list.AddRange(new[]{r.X,r.Y,r.Width,r.Height});if(++step==4)d.DialogResult=DialogResult.OK;else prompt();};
 return d.ShowDialog()==DialogResult.OK?list.ToArray():null;
 }}
 static bool IsGame(IntPtr hwnd){int pid;GetWindowThreadProcessId(hwnd,out pid);using(var proc=System.Diagnostics.Process.GetProcessById(pid))return Regex.IsMatch(proc.ProcessName,@"^PathOfExile(?:2)?(?:_x64)?(?:Steam|_Steam|_KG|EGS)?(?:_x64)?$",RegexOptions.IgnoreCase);}
 class Snapshot{
  public int[] totals,areas;public bool known,hasChaos;
  public Dictionary<string,double> sheet;
  public Snapshot(Profile profile){sheet=profile.SheetTotals;totals=profile.Res.Concat(new[]{profile.Chaos}).ToArray();areas=profile.Areas;known=profile.Known;hasChaos=profile.ChaosKnown;}
  public void Apply(Profile profile){profile.SheetTotals=sheet;profile.Res=totals.Take(3).ToArray();profile.Chaos=totals[3];profile.Known=known;profile.ChaosKnown=hasChaos;profile.Areas=areas;}
 }
 Dictionary<Profile,Snapshot> undo=new Dictionary<Profile,Snapshot>();
 void Commit(Snapshot snap){
  var before=new Snapshot(p);
  try{snap.Apply(p);Save();}catch{before.Apply(p);throw;}
  loading=true;try{for(int i=0;i<3;i++)res[i].Value=p.Res[i];chaos.Value=p.Chaos;known.Checked=p.Known;}finally{loading=false;}
 }
 void UndoScan(){
  Snapshot snap;
  if(!undo.TryGetValue(p,out snap)){scanState.Text="No recent scan to undo for this character.";return;}
  generation++;Commit(snap);undo.Remove(p);pop.Hide();scanState.Text="Previous values restored. "+scanHint;ShowText("RESTORED\n"+Describe(snap.totals));RefreshBuild();Replan();
 }
 static string Describe(int[] v){return string.Join("\n",names.Select((n,i)=>n+"    "+v[i]+"%"));}
 void ApplyScan(int[] values,int[] areas,Dictionary<string,int> extras=null){
  if(values==null||values.Length!=4||values.Any(v=>v< -200||v>500))throw new ArgumentException("Incomplete scan");
  var before=new Snapshot(p);
  Commit(new Snapshot(p){sheet=extras==null?p.SheetTotals:Baselines(p,extras),totals=values,known=true,hasChaos=true,areas=areas});
  if(extras!=null||!before.known||!before.hasChaos||!values.SequenceEqual(before.totals)||!object.Equals(before.areas,areas))undo[p]=before;
  string summary="SAVED   /   "+profiles.Text+"\n"+Describe(values)+"\nUsing these totals for gear checks.";
  if(extras!=null)summary+="\n"+(extras.Count==0?"Extra stats unreadable. Check Effect rules.":"F7   "+string.Join("   ",extras.Select(x=>x.Key.Substring(1)+" "+x.Value)));
  if(values.Any(x=>x>=75&&x<=90))summary+="\nCheck bracketed totals. A displayed cap may hide extra resistance.";
  scanState.Text="Saved at "+DateTime.Now.ToString("HH:mm:ss")+"   /   F7 to refresh. Use Undo scan if a number is wrong.";
  ShowText(summary+"\n\n"+Report(p,true));Overlay(summary);RefreshBuild();
 }
 void Notice(string why){
  scanState.Text=why;string msg="NO CHANGE   /   F7\n"+why+"\nPrevious values kept.";ShowText(msg);Overlay(msg);
 }
 async void Scan(){
  busy=true;int version=generation;
  try{
   var hwnd=GetForegroundWindow();if(!IsGame(hwnd)){scanState.Text="Press F7 while your PoE 2 character sheet is in front.";return;}
   hide.Stop();pop.Hide();await Task.Delay(100);
   if(IsDisposed||version!=generation)return;
   Rectangle rect;Point pt=Point.Empty;
   if(GetForegroundWindow()!=hwnd||!GetClientRect(hwnd,out rect)||!ClientToScreen(hwnd,ref pt)||rect.Width<300||rect.Height<200){Notice("Keep the game in front and press F7 again.");return;}
   using(var shot=new Bitmap(rect.Width,rect.Height)){
    using(var g=Graphics.FromImage(shot))g.CopyFromScreen(pt,Point.Empty,shot.Size);
    var areas=p.Areas;bool fixing=mapping;mapping=false;
    if(fixing){areas=SelectAreas(shot);if(areas==null){Notice("Layout setup cancelled.");return;}}
    scanState.Text="Reading resistances from the F7 snapshot…";
    var answer=await Task.Run(()=>Detect(shot,areas,fixing));
    var extra=answer==null?null:await Task.Run(()=>ReadMore(shot));
    if(IsDisposed)return;
    if(version!=generation){pop.Hide();scanState.Text="Settings changed during scan. Press F7 again.";return;}
    if(answer==null){Notice("Could not read all four totals. Show the full sheet and tap F7. If needed, try Fix layout in Forge.");return;}
    ApplyScan(answer,areas,extra);Replan();
   }
  }catch(Exception e){if(!IsDisposed)Notice("Scan failed. "+e.Message);}finally{busy=false;}
 }

 // Left character panel, coordinates relative to the height of the game client.
 static Rectangle SheetBox(double scale,int x,int y,int w,int h){
  return new Rectangle((int)(x*scale),(int)(y*scale),(int)(w*scale),(int)(h*scale));
 }
 static int? Pair(string raw){
  string s=Regex.Replace(raw,@"\s","").Replace("0/0","%").Replace("O/O","%").Replace('−','-').Replace('–','-').Trim('_');
  var m=Regex.Match(s,@"^([+\-]?\d{1,3})%\(([+\-]?\d{1,3})%\)$");
  if(!m.Success)return null;
  int shown=int.Parse(m.Groups[1].Value),total=int.Parse(m.Groups[2].Value);
  if(shown!=total&&(shown<75||shown>90||total<shown))return null;
  return Value(s);
 }
 static async Task<int?> GridValue(Bitmap shot,double z,int col,int row){
  var votes=new Dictionary<int,int>();var watch=System.Diagnostics.Stopwatch.StartNew();
  foreach(int inset in new[]{0,14,22})foreach(int height in new[]{30,22,38,26,32}){
   var rect=SheetBox(z,218+302*col+inset,522+62*row-height/2,116-inset,height);
   using(var part=shot.Clone(rect,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
    foreach(double target in new[]{2.0,-2.0,2.5,-4.0,3.125,-3.0,-5.0,-1.6,-2.4,-3.2,-3.6,-2.8,-4.5,-5.5,-1.8}){
     if(watch.ElapsedMilliseconds>3500)return null;double f=Math.Abs(target)/z;
     using(var b=target<0?Contrast(part,f):new Bitmap(part,(int)(part.Width*f),(int)(part.Height*f))){
      var text=string.Join("",await Reader.Read(b));var v=Pair(text);
      if(!v.HasValue)continue;
      int n;votes.TryGetValue(v.Value,out n);votes[v.Value]=n+1;
      if(n>=1&&votes.Count==1)return v;
     }
    }
   }
  }
  return null;
 }
 static async Task<int[]> SheetGrid(Bitmap shot){
  if(shot.Height<600||shot.Width<shot.Height*.65)return null;
  double z=shot.Height/1149.0;
  using(var panel=shot.Clone(SheetBox(z,40,457,627,156),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
  using(var large=new Bitmap(panel,1254,312)){
   var labels=string.Join(" ",await Reader.Read(large)).ToUpperInvariant();
   if(!labels.Contains("RESISTANCES")||names.Count(n=>labels.Contains(n.ToUpperInvariant()))<3)return null;
  }
  var totals=new int[4];
  for(int i=0;i<4;i++){
   var v=await GridValue(shot,z,i%2,i/2);
   if(!v.HasValue)return new int[0];
   totals[i]=v.Value;
  }
  return totals;
 }
 static async Task<int[]> Detect(Bitmap shot,int[] map,bool fixing){
  if(!fixing){var grid=await SheetGrid(shot);if(grid!=null)return grid.Length==4?grid:null;}
  bool mapped=map!=null&&map.Length==18&&map[0]==shot.Width&&map[1]==shot.Height;
  if(mapped){
   var values=await Extract(shot,map);
   if(values!=null||fixing)return values;
  }
  var auto=await Extract(shot,null);
  if(auto!=null)return auto;
  return await FindRow(shot);
 }
 static void ScanTests(){
  using(var sample=new Bitmap(1920,1080)){
   using(var g=Graphics.FromImage(sample))using(var font=new Font("Segoe UI",22,GraphicsUnit.Pixel)){
    g.Clear(Color.Black);
    for(int i=0;i<4;i++){
     int x=120+i*150;
     g.FillEllipse(new[]{Brushes.Red,Brushes.DodgerBlue,Brushes.Gold,Brushes.MediumOrchid}[i],x-13,248,26,26);
     g.DrawString(new[]{"75% (113%)","64%","39%","12%"}[i],font,Brushes.White,new PointF(x,282),new StringFormat{Alignment=StringAlignment.Center});
    }}
   var row=Task.Run(()=>FindRow(sample)).GetAwaiter().GetResult();
   if(row==null||!row.SequenceEqual(new[]{113,64,39,12}))throw new Exception("icon row "+(row==null?"missing":Describe(row)));
   Console.WriteLine("Icon row PASS");
  }
  if(Pair("51% (52%)")!=null||Pair("75% (124%)")!=124||Pair("-10% (-10%)")!=-10||Pair("00/0 (0%)")!=0||Pair("45% (45%)")!=45)throw new Exception("grid pairs");
  var original=file;string folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid().ToString());
  file=System.IO.Path.Combine(folder,"test.json");
  try{using(var f=new Forge(true)){
   var data=new[]{113,-5,82,12};
   f.ApplyScan(data,null);
   f.pop.Frame.Save("saved.png");var saved=f.json.Deserialize<Dictionary<string,Profile>>(System.IO.File.ReadAllText(file))["New character"];
   if(!saved.Known||!saved.ChaosKnown||!new Snapshot(saved).totals.SequenceEqual(data)||!f.known.Checked||f.res[1].Value!=-5||f.chaos.Value!=12)throw new Exception("save");
   try{f.ApplyScan(new[]{1,2},null);throw new Exception("partial");}catch(ArgumentException){}
   if(f.p.Res[0]!=113)throw new Exception("partial overwrite");
   f.UndoScan();if(f.known.Checked||f.p.ChaosKnown||f.p.Res[0]!=0)throw new Exception("undo");
   f.pop.Dispose();Console.WriteLine("Save / restore PASS");
  }}finally{if(System.IO.File.Exists(file))System.IO.File.Delete(file);file=original;}
 }
 // Find an evenly spaced line of four coloured emblems. Reject ambiguous groups.
 static int HueId(int r,int g,int b){
  if(r>120&&r>g*1.32&&r>b*1.5)return 0;
  if(b>120&&b>r*1.4&&b>g*1.05)return 1;
  if(r>135&&g>110&&b<g*.65&&r<g*1.32)return 2;
  if(b>110&&r>85&&g<r*.8&&b<r*1.65&&b>r*.8)return 3;
  return -1;
 }
 static List<Point>[] FindIcons(Bitmap shot){
  int cell=Math.Max(5,shot.Height/120),sw=shot.Width,sh=shot.Height*3/4;
  int cols=sw/cell,rows=sh/cell;var count=new int[4,rows,cols];
  var data=shot.LockBits(new Rectangle(0,0,sw,sh),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
  byte[] px=new byte[sh*data.Stride];try{Marshal.Copy(data.Scan0,px,0,px.Length);}finally{shot.UnlockBits(data);}
  for(int y=0;y<rows*cell;y+=2)for(int x=0;x<cols*cell;x+=2){
   int at=y*data.Stride+4*x;
   int color=HueId(px[at+2],px[at+1],px[at]);if(color>=0)count[color,y/cell,x/cell]++;
  }
  var lists=new List<Point>[4];
  for(int k=0;k<4;k++){
   var spots=new List<Tuple<int,Point>>();lists[k]=new List<Point>();
   for(int y=1;y<rows-1;y++)for(int x=1;x<cols-1;x++){
    int n=0;for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)n+=count[k,y+j,x+i];
    if(n>cell*cell*.22)spots.Add(Tuple.Create(n,new Point(x*cell+cell/2,y*cell+cell/2)));
   }
   foreach(var pt in spots.OrderByDescending(t=>t.Item1).Select(t=>t.Item2)){
    if(!lists[k].Any(a=>Math.Abs(a.X-pt.X)<cell*3&&Math.Abs(a.Y-pt.Y)<cell*3))lists[k].Add(pt);
    if(lists[k].Count==100)break;
   }
  }
  return lists;
 }
 static async Task<int[]> FindRow(Bitmap shot){
  var spots=FindIcons(shot);int h=shot.Height;
  var options=new List<Tuple<int,Point,int>>();
  foreach(var fire in spots[0])foreach(var chaosIcon in spots[3]){
   int step=(chaosIcon.X-fire.X)/3;
   if(step<h*.055||step>h*.23||Math.Abs(fire.Y-chaosIcon.Y)>h*.015)continue;
   int err=Math.Abs(fire.Y-chaosIcon.Y);
   for(int i=1;i<3;i++)err+=spots[i].Select(p=>Math.Abs(p.X-fire.X-step*i)+Math.Abs(p.Y-fire.Y)).DefaultIfEmpty(h).Min();
   if(err<h*.031)options.Add(Tuple.Create(err,fire,step));
  }
  foreach(var opt in options.OrderBy(x=>x.Item1).Take(3)){
   var center=opt.Item2;int step=opt.Item3;
   foreach(bool below in new[]{true,false}){
    var zones=new List<int>{shot.Width,h};
    for(int i=0;i<4;i++){
     var r=below?new Rectangle(center.X+i*step-step*45/100,center.Y+h/72,step*90/100,h/21):new Rectangle(center.X+i*step+h/66,center.Y-h/58,step-h/35,h/29);
     zones.AddRange(new[]{r.X,r.Y,r.Width,r.Height});
    }
    var read=await Extract(shot,zones.ToArray());if(read!=null)return read;
   }
  }
  return null;
 }
}

