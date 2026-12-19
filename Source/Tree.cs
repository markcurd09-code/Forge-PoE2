using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
class TreeTile:IDisposable{
 public Dictionary<int,string> choices=new Dictionary<int,string>();public int[] ids;public Bitmap image; public Point origin;public List<Point> nodes=new List<Point>();
 public bool weak;public int[] before,after;public string[] oldPicks,newPicks;
 public int w,h;byte[] gray;
 class Feature{public Point p;public int rank;public byte[] desc;}
 List<Feature> features=new List<Feature>();
 public void Dispose(){image.Dispose();}
 public TreeTile(Bitmap b,bool calibrated=false){
 image=b;w=b.Width;h=b.Height;if(calibrated)return;
 var bits=b.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
 var bytes=new byte[bits.Stride*h];try{Marshal.Copy(bits.Scan0,bytes,0,bytes.Length);}finally{b.UnlockBits(bits);}
 gray=new byte[w*h];for(int i=0;i<gray.Length;i++)gray[i]=(byte)((bytes[i*4]+2*bytes[i*4+1]+bytes[i*4+2])/4);
 var candidates=new List<Feature>();
 for(int y=18;y<h-18;y++)for(int x=18;x<w-18;x++){
 int at=y*w+x,v=gray[at];
 if(v<55||v<=gray[at-1]||v<gray[at+1]||v<=gray[at-w]||v<gray[at+w])continue;
 int contrast=4*v-gray[at-6]-gray[at+6]-gray[at-w*6]-gray[at+w*6];
 if(contrast>92)candidates.Add(new Feature{p=new Point(x,y),rank=contrast});}
 var cells=new HashSet<int>();
 foreach(var f in candidates.OrderByDescending(x=>x.rank)){
 if(!cells.Add(f.p.Y/20*10000+f.p.X/20))continue;
 int at=f.p.Y*w+f.p.X,j=0;f.desc=new byte[49];
 for(int y=-12;y<=12;y+=4)for(int x=-12;x<=12;x+=4){
 int k=at+y*w+x;f.desc[j++]=(byte)((gray[k]+gray[k+1]+gray[k+w]+gray[k+w+1])/4);}
 features.Add(f);if(features.Count>=420)break;
 }
 // Candidate nodes require a bright circular rim, not just a bright centre.
 var rings=new List<Feature>();
 foreach(int radius in new[]{5,7,9,12,16,21,27}){
 var offsets=new int[16];for(int i=0;i<16;i++){double t=i*Math.PI/8;offsets[i]=(int)Math.Round(radius*Math.Sin(t))*w+(int)Math.Round(radius*Math.Cos(t));}
 for(int y=radius+2;y<h-radius-2;y+=2)for(int x=radius+2;x<w-radius-2;x+=2){
 int at=y*w+x,total=0,miss=0;
 foreach(int o in offsets){int k=at+o;int v=Math.Max(gray[k],Math.Max(Math.Max(gray[k-1],gray[k+1]),Math.Max(gray[k-w],gray[k+w])));total+=v;if(v<138&&++miss>4)break;}
 if(miss<=4&&total>2600)rings.Add(new Feature{p=new Point(x,y),rank=total-4*gray[at]});
 }}
 foreach(var f in rings.OrderByDescending(t=>t.rank)){
 if(!nodes.Any(q=>Close(q,f.p,15)))nodes.Add(f.p);if(nodes.Count>=350)break;}
 }
 public static bool Close(Point a,Point b,int d){return Math.Abs(a.X-b.X)<=d&&Math.Abs(a.Y-b.Y)<=d;}
 public int Align(TreeTile old,out Point pos){
 pos=Point.Empty;if(old.w!=w||old.h!=h)return 0;
 var votes=new List<Point>();
 foreach(var f in features){
 int best=2000,runner=int.MaxValue;Point shift=Point.Empty;
 foreach(var b in old.features){
 int dist=0;for(int k=0;k<49&&dist<runner;k++)dist+=Math.Abs(f.desc[k]-b.desc[k]);
 if(dist<best){runner=best;best=dist;shift=new Point(b.p.X-f.p.X,b.p.Y-f.p.Y);}else if(dist<runner)runner=dist;
 }
 if(best<1350&&best*10<runner*9)votes.Add(shift);}
 int high=0;
 foreach(var v in votes){
 var cluster=votes.Where(x=>Close(x,v,2)).ToArray();if(cluster.Length<=high||cluster.Length<6)continue;
 int dx=cluster.Select(x=>x.X).OrderBy(x=>x).ElementAt(cluster.Length/2),dy=cluster.Select(x=>x.Y).OrderBy(x=>x).ElementAt(cluster.Length/2);
 int hits=0,count=0;
 for(int y=Math.Max(0,-dy);y<Math.Min(h,h-dy);y+=4)for(int x=Math.Max(0,-dx);x<Math.Min(w,w-dx);x+=4){
 int a=gray[y*w+x],b=old.gray[(y+dy)*w+x+dx];if(Math.Max(a,b)<60)continue;count++;if(Math.Abs(a-b)<35)hits++;}
 if(count<40||hits*100<count*45)continue;
 high=cluster.Length;pos=new Point(old.origin.X+dx,old.origin.Y+dy);}
 return high;
 }
}
class TreeMap:IDisposable{
 public int zone;public bool review;
 public List<TreeTile> tiles=new List<TreeTile>();
 public void Dispose(){foreach(var t in tiles)t.Dispose();tiles.Clear();}
 public bool AutoApply(Profile p,Action persist){
  if(review||tiles.Count==0||zone!=Skills.Zone(p)||tiles.Any(t=>t.weak))return false;
  var matched=Connected();if(matched.Length==0||!p.Passives.All(matched.Contains))return false;
  var t1=tiles.Last();t1.before=p.Passives;t1.oldPicks=p.Picks;
  t1.after=p.Passives=matched;
  var seen=Picks().Where(v=>matched.Any(id=>v.StartsWith(id+"="))).ToArray();
  t1.newPicks=p.Picks=seen.Concat(t1.oldPicks.Where(v=>!seen.Any(a=>a.Split('=')[0]==v.Split('=')[0]))).ToArray();
  try{persist();}catch{p.Passives=t1.before;p.Picks=t1.oldPicks;t1.after=null;throw;}
  return true;
 }
 public bool Undo(Profile p,Action persist){
  if(tiles.Count==0)return false;
  var t=tiles.Last();bool applied=t.after!=null&&p.Passives==t.after&&p.Picks==t.newPicks&&zone==Skills.Zone(p);
  if(applied){
   p.Passives=t.before;p.Picks=t.oldPicks;
   try{persist();}catch{p.Passives=t.after;p.Picks=t.newPicks;throw;}
  }
  tiles.RemoveAt(tiles.Count-1);t.Dispose();return applied;
 }
 public string Add(TreeTile next){
 if(next.ids!=null&&next.ids.Length==0){next.Dispose();return "No bright nodes. Previous scan kept. Try 1920 x 1080 or higher.";}
 if(next.ids!=null&&tiles.Any(t=>t.ids!=null&&TreeTile.Close(t.origin,next.origin,6)&&(!t.ids.All(next.ids.Contains)||!t.weak&&next.weak))){
 next.Dispose();return "Weaker scan. Previous view kept. Clear views first after a respec.";}
 if(tiles.Count>=18){next.Dispose();return "Map full. Export and clear to start again.";}
 if(next.ids!=null&&tiles.Any(t=>t.ids!=null&&TreeTile.Close(t.origin,next.origin,6))){var prev=tiles.First(t=>t.ids!=null&&TreeTile.Close(t.origin,next.origin,6));tiles.Remove(prev);prev.Dispose();}
 if(tiles.Count>0&&next.ids==null){
 int best=0;Point pos=Point.Empty;
 foreach(var t in tiles.AsEnumerable().Reverse()){
 Point loc;int confidence=next.Align(t,out loc);if(confidence>best){best=confidence;pos=loc;}if(best>36)break;}
 if(best==0){next.Dispose();return "No match. Pan back to about 60% overlap and keep zoom fixed.";}
 if(tiles.Any(t=>TreeTile.Close(pos,t.origin,6))){next.Dispose();return "Already on map. Pan to a different area.";}
 next.origin=pos;}
 tiles.Add(next);return null;
 }
 public string[] Picks(){return tiles.SelectMany(t=>t.choices).GroupBy(x=>x.Key).Select(g=>g.Key+"="+g.Last().Value).ToArray();}
 public int[] Connected(){return Node.Connected(tiles.Where(t=>t.ids!=null).SelectMany(t=>t.ids),zone);}
 public List<Point> Marks(){
 if(tiles.Any(t=>t.ids!=null))return Connected().Select(i=>new Point(Node.index[i].x,Node.index[i].y)).ToList();
 var pts=new List<Point>();foreach(var t in tiles)foreach(var p in t.nodes){
 var q=new Point(p.X+t.origin.X,p.Y+t.origin.Y);if(!pts.Any(a=>TreeTile.Close(a,q,12)))pts.Add(q);}
 return pts;
 }
 public Bitmap Render(bool mark){
 if(tiles.Count==0)return new Bitmap(1,1);
 int left=tiles.Min(t=>t.origin.X),top=tiles.Min(t=>t.origin.Y),w=tiles.Max(t=>t.origin.X+t.w)-left,h=tiles.Max(t=>t.origin.Y+t.h)-top;
 float z=Math.Min(1,Math.Min(6500f/Math.Max(w,h),(float)Math.Sqrt(16000000.0/w/h)));
 var b=new Bitmap((int)Math.Ceiling(w*z),(int)Math.Ceiling(h*z));
 using(var g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(12,16,23));g.ScaleTransform(z,z);g.TranslateTransform(-left,-top);
 foreach(var t in tiles)g.DrawImage(t.image,t.origin.X,t.origin.Y,t.w,t.h);
 if(mark)using(var pen=new Pen(Color.Aquamarine,2))foreach(var n in Marks())g.DrawEllipse(pen,n.X-12,n.Y-12,24,24);}
 return b;}
}
partial class Forge{
 Dictionary<Tuple<Profile,int>,TreeMap> trees=new Dictionary<Tuple<Profile,int>,TreeMap>();
 TreeMap CurrentMap(){var key=Tuple.Create(p,Skills.Zone(p));if(!trees.ContainsKey(key))trees[key]=new TreeMap{zone=key.Item2};return trees[key];}
 static TreeTile BuildTile(Bitmap shot){
 var match=MatchTree.From(shot);
 if(match.score<105)return null;
 
 var img=new Bitmap(2560,1440);using(var g=Graphics.FromImage(img)){
 g.Clear(Color.Transparent);
 if(shot.Width>=2540&&shot.Width<=2570&&shot.Height<=1450)g.DrawImageUnscaled(shot,0,0);
 else g.DrawImage(shot,0,0,2560,Math.Min(1440,(int)(shot.Height*2560.0/shot.Width)));
 using(var brush=new SolidBrush(Color.Transparent)){
 g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;g.FillRectangle(brush,2210,0,350,360);g.FillRectangle(brush,0,990,755,450);g.FillRectangle(brush,1790,1010,770,430);}
 }
 using(img){
 var tile=new TreeTile(img.Clone(new Rectangle(12,78,2530,1300),System.Drawing.Imaging.PixelFormat.Format32bppArgb),true);
 tile.origin=new Point(12-match.origin.X,78-match.origin.Y);tile.weak=shot.Width<1920||shot.Height<1060||Math.Abs(shot.Width/(double)shot.Height-16.0/9)>.04;tile.ids=match.found.ToArray();tile.choices=match.choices;return tile;}
 }
 void BeginRescan(){
  if(busy){status.Text="Wait for the current capture to finish.";return;}
  if(collecting){MessageBox.Show(this,"Finish collection with F11 before rescanning.");return;}
  var map=CurrentMap();
  if(MessageBox.Show(this,"Start a fresh scan for "+profiles.Text+"? This clears captured views only. Saved points and paths stay in place.\n\n1. Open the passive tree in PoE2 and zoom fully out at 16:9.\n2. Press F5 at the class start. Pan along each branch, pressing F5 with overlap until all allocated points are covered.\n3. Return here and click Re-check scan to compare before applying.","Rescan tree",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
  map.Dispose();map.review=true;Replan();
  status.Text="Rescan ready. Capture the centre and branches with F5. Re-check scan before applying.";
 }
 void CheckRescan(){
  if(busy){status.Text="Wait for the current capture to finish.";return;}
  var map=CurrentMap();
  if(map.tiles.Count==0){
   if(!map.review){BeginRescan();return;}
   MessageBox.Show(this,"No views yet. Zoom fully out and press F5 at your class start, then along your branches.");return;
  }
  ReviewNodes(map,true);
 }
 void DisposeTrees(){foreach(var map in trees.Values)map.Dispose();}
 async void CaptureTree(){
 if(busy)return;busy=true;int version=generation;
 try{
 IntPtr win=GetForegroundWindow();if(!IsGame(win))return;
 hide.Stop();pop.Hide();await Task.Delay(110);if(IsDisposed||version!=generation||win!=GetForegroundWindow())return;
 Rectangle rc;Point pt=Point.Empty;if(!GetClientRect(win,out rc)||!ClientToScreen(win,ref pt)||rc.Width<400||rc.Height<240)return;
 int x=0,y=0;var map=CurrentMap();
 using(var shot=new Bitmap(rc.Width-x*2,rc.Height-y*2)){
 using(var g=Graphics.FromImage(shot))g.CopyFromScreen(pt.X+x,pt.Y+y,0,0,shot.Size);
 var tile=await Task.Run(()=>BuildTile(shot));if(IsDisposed){if(tile!=null)tile.Dispose();return;}if(tile==null){Overlay("NO CHANGE   /   F5\nNo 1.0 tree match. Use the fully zoomed-out tree at 16:9.");return;}
 if(IsDisposed||version!=generation||map!=CurrentMap()){tile.Dispose();return;}
 var issue=map.Add(tile);
 if(issue!=null){Overlay("NO CHANGE   /   F5\n"+issue);return;}
 int[] matched=map.Connected();
 bool applied=map.AutoApply(p,()=>Save());
 if(applied){if(planPage.Visible)Replan();if(!guiding)LiveBuild(true);}
 string info=map.tiles.Count+" views   /   "+matched.Length+" connected nodes"+(applied?" applied":map.tiles.Any(v=>v.weak)?" preview only. Use 1920 x 1080+ at 16:9.":matched.Length==0?" preview. Check class and scan centre.":" in preview");
 if(map.review){
  status.Text=info+"   /   Re-check scan to review. Saved points unchanged.";
  Overlay("RESCAN   /   "+map.tiles.Count+" views   /   "+matched.Length+" connected\nF5 on next branch or Re-check scan in Passive routes.\nSaved points unchanged.");return;
 }
 status.Text=info+"   •   Open Passive tree in Forge to review.";
 Overlay("TREE VIEW ADDED   /   F5\n"+info+"\nStart at the centre and follow your allocated branches.");
 }}catch(Exception ex){if(!IsDisposed)Overlay("NO CHANGE   /   F5\n"+ex.Message);}finally{busy=false;}
 }
 void TreeWindow(){
 if(busy)return;busy=true;try{
 var map=CurrentMap();
 using(var d=new Form{Text="Forge    /    Passive tree    •    "+profiles.Text,BackColor=bg,ForeColor=ink,ClientSize=new Size(1080,660),StartPosition=FormStartPosition.CenterParent,Font=Font}){
 var bar=new FlowLayoutPanel{Dock=DockStyle.Right,Width=296,Padding=new Padding(12),BackColor=panel,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};
 var view=new Panel{Dock=DockStyle.Fill,AutoScroll=true};var pic=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom};view.Controls.Add(pic);d.Controls.Add(view);d.Controls.Add(bar);
 Func<string,int,Label> label=(s,h)=>{var l=new Label{Text=s,ForeColor=ink,Width=255,Height=h};bar.Controls.Add(l);return l;};
 var title=label("",36);title.ForeColor=gold;
 label("Zoom fully out at 16:9, 1080p+. Close this panel. F5 at centre, then along your route.",80);
 var marks=new CheckBox{Text="Mark connected nodes",Checked=true,Width=255};bar.Controls.Add(marks);
 var zoom=new CheckBox{Text="View full size and scroll",Width=255};bar.Controls.Add(zoom);
 Action refresh=()=>{var old=pic.Image;pic.Image=map.Render(marks.Checked);if(old!=null)old.Dispose();pic.Size=zoom.Checked?pic.Image.Size:view.ClientSize;title.Text=map.tiles.Count+" views   /   "+map.Marks().Count+" candidates";};
 view.Resize+=(o,e)=>{if(!zoom.Checked)pic.Size=view.ClientSize;};marks.CheckedChanged+=(o,e)=>refresh();zoom.CheckedChanged+=(o,e)=>refresh();
 Action<string,Action> button=(s,a)=>{var b=new Button{Text=s,Width=255,Height=32,FlatStyle=FlatStyle.Flat};bar.Controls.Add(b);b.Click+=(o,e)=>Safe(a);};
 button("Re-check scanned points",()=>{if(ReviewNodes(map,true))d.Close();});
 button("Undo last view",()=>{if(map.Undo(p,()=>Save())){LiveBuild(true);if(planPage.Visible)Replan();}refresh();});
 button("Export displayed map as PNG",()=>{if(map.tiles.Count==0)return;using(var save=new SaveFileDialog{Filter="PNG image|*.png",FileName="Passive-tree.png"})if(save.ShowDialog()==DialogResult.OK)pic.Image.Save(save.FileName,System.Drawing.Imaging.ImageFormat.Png);});
 button("Discard scans / keep points",()=>{if(MessageBox.Show("Clear this character’s captured views?","Forge",MessageBoxButtons.YesNo)==DialogResult.Yes){map.Dispose();map.review=false;refresh();if(planPage.Visible)Replan();}});
 label("Views last until exit. Saved bonuses stay until replaced or disabled.",64);
 label("Manual priorities   /   +25% weight\nOnly when tree bonuses are off.",54).ForeColor=gold;
 var list=new CheckedListBox{Width=252,Height=156,CheckOnClick=true,BackColor=bg,ForeColor=ink,BorderStyle=BorderStyle.None};
 foreach(var name in Item.themes.Keys)list.Items.Add(name,p.Priorities.Contains(name));bar.Controls.Add(list);
 button("Save priorities",()=>{p.Priorities=list.CheckedItems.Cast<string>().ToList();Save();d.Close();});
 d.Shown+=(o,e)=>refresh();d.ShowDialog(this);if(pic.Image!=null)pic.Image.Dispose();
 }}finally{busy=false;}
 }
 static void TreeTests(){
 using(var stage=new TreeMap{zone=0,review=true}){
  var state=new Profile{Passives=Node.initial.ToArray(),StartZone=0,LockedNext=new[]{123,456}};
  var original=state.Passives;
  var snap=new TreeTile(new Bitmap(800,500)){ids=original};
  stage.tiles.Add(snap);
  if(stage.AutoApply(state,()=>{throw new Exception("Rescan auto save");})||state.Passives!=original)throw new Exception("Review mutated saved tree");
  snap.ids=new[]{59779};
  if(!ScanDiff(state,stage.Connected(),new string[0]).Contains("Missing points")||state.Passives!=original||state.LockedNext[0]!=123)throw new Exception("Scan missing");
  Console.WriteLine("Review blocks automatic apply and flags missing branches PASS");
 }
 using(var source=new Bitmap(1400,850))using(var map=new TreeMap()){
 var rng=new Random(42);
 using(var g=Graphics.FromImage(source)){g.Clear(Color.Black);using(var pen=new Pen(Color.Gold,3))for(int i=0;i<190;i++){int x=rng.Next(1380),y=rng.Next(830);
 g.DrawEllipse(pen,x,y,18,18);g.FillRectangle(Brushes.White,x+rng.Next(12),y+rng.Next(12),5,5);}}
 Func<int,int,TreeTile> tile=(x,y)=>new TreeTile(source.Clone(new Rectangle(x,y,800,500),source.PixelFormat));
 foreach(var a in new[]{new Point(0,0),new Point(354,43),new Point(402,284)}){
 string error=map.Add(tile(a.X,a.Y));if(error!=null||!TreeTile.Close(a,map.tiles.Last().origin,2))throw new Exception("alignment "+error);}
 if(map.Add(tile(0,0))==null||map.Add(new TreeTile(new Bitmap(800,500)))==null||map.Marks().Count==0)throw new Exception("tree gate");
 using(var b=map.Render(true))if(b.Width!=1202)throw new Exception("render");
 Console.WriteLine("Tree PASS");}}
}
