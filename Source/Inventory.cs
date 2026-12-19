using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Globalization;

class Stored {
 public string raw;
 public int cell=-1;
}
class Bag {
 public int cols=12,rows=5;
 public bool currency;
 static Rectangle[] Template(){
  var cells=new List<Rectangle>();
  Action<int,int> slot=(a,b)=>cells.Add(new Rectangle(a-31,b-31,62,62));
  foreach(int b in new[]{191,264,336,408,480})foreach(int a in new[]{68,133,198})slot(a,b);
  foreach(int b in new[]{191,264})foreach(int a in new[]{284,356,428})slot(a,b);
  slot(320,336);slot(392,336);
  foreach(int a in new[]{514,579,644})slot(a,191);
  slot(644,264);
  foreach(int a in new[]{500,572,644})slot(a,357);
  slot(572,430);slot(644,430);slot(644,523);
  foreach(int a in new[]{248,320,392,464})slot(a,617);
  foreach(int b in new[]{696,761})for(int i=0;i<7;i++)slot(161+i*65,b);
  cells.Add(new Rectangle(310,388,92,178));
  return cells.ToArray();
 }
 public static readonly Rectangle[] slots=Template();
 public int Layout(){return currency?3:rows==5?0:rows==12?1:2;}
 public static Rectangle Icon(int i){
  var a=slots[i];
  return new Rectangle((a.X-31)*3/5+5,(a.Y-151)*3/5+5,a.Width*3/5,a.Height*3/5);
 }
 public static int Count(string raw){
  var m=Regex.Match(raw,@"(?im)^Stack Size:\s*([\d,. ]+)");
  int n;return m.Success&&int.TryParse(Regex.Replace(m.Groups[1].Value,@"\D",""),out n)?n:0;
 }
 public static bool Money(string raw){return Regex.IsMatch(raw,@"(?im)^(?:Item Class: .*Currenc|Rarity: Currency|Stack Size:)");}
 public static string Group(int i){return i==51?"Crafting item":i>=37?"Flex "+(i-36):i>=33?"Lower "+(i-32):i>=23?"Right "+(i-22):i>=15?"Middle "+(i-14):"Left "+(i+1);}

 public List<Stored> items=new List<Stored>();
 public double x,y,w,h;
 public int width,height;
 public string likely="";
 public bool Mapped{get{return w>0&&h>0;}}
 public int Cell(Point pt){
  if(!Mapped)return -1;
  if(currency){
   double u=(pt.X-x)/w,v=(pt.Y-y)/h;
   return Array.FindIndex(slots,r=>u>=r.Left&&u<r.Right&&v>=r.Top&&v<r.Bottom);
  }
  int a=(int)Math.Floor((pt.X-x)/w),b=(int)Math.Floor((pt.Y-y)/h);
  return a>=0&&a<cols&&b>=0&&b<rows?a+b*cols:-1;
 }
 public string Location(int i){return i<0?"List":currency?Group(i):(i%cols+1)+","+(i/cols+1);}
 public bool Put(string raw,int cell){
  GemInfo.Title(raw);
  if(items.Any(t=>t.raw==raw&&(t.cell==cell||cell<0)))return false;
  if(currency&&cell>=0){
   if(cell>=slots.Length||cell!=51&&!Money(raw))throw new Exception("Check the currency tab and slot alignment.");
   items.RemoveAll(t=>t.cell==cell);
  }
  else if(cell>=0)foreach(var old in items.Where(t=>t.cell==cell))old.cell=-1;
  items.Add(new Stored{cell=cell,raw=raw});return true;
 }
 public void Calibrate(Point a,Point b,int wide,int high){
  if(currency){
   double sx=(b.X-a.X)/483.0,sy=(b.Y-a.Y)/570.0;
   if(sx<.32||sy<.32||Math.Abs(sx/sy-1)>.12)throw new Exception("F6 on the top-left currency slot, then the last bottom-row flex slot.");
   x=a.X-68*sx;y=a.Y-191*sy;w=sx;h=sy;width=wide;height=high;return;
  }
  double dx=(b.X-a.X)/(double)(cols-1),dy=(b.Y-a.Y)/(double)(rows-1);
  if(dx<6||dy<6||Math.Abs(dx/dy-1)>.16)throw new Exception("Check the grid size. Repeat F6 on the first and last cell centres.");
  x=a.X-dx/2;y=a.Y-dy/2;w=dx;h=dy;width=wide;height=high;likely="";
 }
 // Search the expected inventory or stash side for a repeating edge pattern.
 public void Locate(Bitmap shot){
  if(Mapped&&(width!=shot.Width||height!=shot.Height)){w=h=0;likely="";}
  if(currency){
   if(!Mapped){w=h=shot.Height/1152.0;x=y=0;width=shot.Width;height=shot.Height;}
   return;
  }
  if(!Mapped){
   int s=720,wide=(int)(s*shot.Width/(double)shot.Height);
   if(wide<720||wide>3200)return;
   using(var small=new Bitmap(shot,wide,s)){
    var lum=new int[wide,s];
    int left=rows==5?wide-500:0,right=left+500;
    for(int i=left;i<right;i++)for(int j=0;j<s;j++){var c=small.GetPixel(i,j);lum[i,j]=(c.R+c.G+c.B)/3;}
    int bestX=0,bestY=0;double best=0,pitch=0;
    for(double px=315.0/cols;px<452.0/cols;px+=.125){
     Func<bool,int,double> merit=(vertical,start)=>{
      double total=0;int lines=vertical?cols:rows;
      for(int j=0;j<=lines;j++){
       int pos=start+(int)Math.Round(j*px);
       double line=0;
       for(int k=0;k<25;k++){
        int q=vertical?(rows==5?405:155)+k*(rows==5?5:10):left+92+k*13;
        int c=vertical?lum[pos,q]:lum[q,pos];
        int u=vertical?lum[pos-2,q]:lum[q,pos-2],v=vertical?lum[pos+2,q]:lum[q,pos+2];
        line+=Math.Min(50,Math.Abs(c-(u+v)/2));
       }
       total+=line/25;
      }return total/(lines+1);
     };
     double a=0,b=0;int ax=0,by=0;
     for(int i=left+3;i<right-3-cols*px;i++){double v=merit(true,i);if(v>a){a=v;ax=i;}}
     for(int j=rows==5?315:46;j<Math.Min(rows==5?510:245,716-rows*px);j++){double v=merit(false,j);if(v>b){b=v;by=j;}}
     if(Math.Min(a,b)>10&&a*b>best){best=a*b;bestX=ax;bestY=by;pitch=px;}
    }
    if(best==0)return;
    double scale=shot.Height/(double)s;x=bestX*scale;y=bestY*scale;w=h=pitch*scale;width=shot.Width;height=shot.Height;
   }
  }
  var list=new List<char>();
  for(int i=0;i<cols*rows;i++){
   var bright=new List<int>();
   for(int a=1;a<=5;a++)for(int b=1;b<=5;b++){
    int u=(int)(x+(i%cols+a/6.0)*w),v=(int)(y+(i/cols+b/6.0)*h);
    if(u>=0&&v>=0&&u<width&&v<height){var c=shot.GetPixel(u,v);bright.Add(Math.Max(c.R,Math.Max(c.G,c.B)));}
   }
   list.Add(bright.Count>0&&bright.Max()-bright.Min()>38?'?':'.');
  }
  likely=new string(list.ToArray());
 }
}
partial class Forge {
 bool collecting,bagKey,calKey,thumbHeld;
 Point? firstCorner;
 long collectorReady;
 Timer thumbTimer=new Timer{Interval=25};
 Bag CurrentBag(){
  if(!p.Bags.ContainsKey(p.BagName))p.Bags[p.BagName]=new Bag();
  return p.Bags[p.BagName];
 }
 void StopBag(){
  collecting=false;firstCorner=null;thumbTimer.Stop();collectorReady=0;
  if(!testing&&IsHandleCreated)UnregisterHotKey(Handle,20);
 }
 void BindBag(){
  StopBag();UnregisterHotKey(Handle,19);bagKey=key.Text!="Off"&&RegisterHotKey(Handle,19,0x4000,(uint)Keys.F11);
 }
 bool BagPoint(IntPtr win,out Point point,out Rectangle rect){
  var origin=Point.Empty;point=Cursor.Position;rect=Rectangle.Empty;
  if(!GetClientRect(win,out rect)||!ClientToScreen(win,ref origin))return false;
  point.Offset(-origin.X,-origin.Y);return rect.Contains(point);
 }
 void BagNote(string line){
  status.Text=p.BagName+"   /   "+line.Replace("\n"," ");
  Overlay("INVENTORY   /   "+p.BagName+"\n"+line,false,"F11");
  hide.Interval=2600;
 }
 async void ToggleBag(){
  var win=GetForegroundWindow();if(!IsGame(win))return;
  CancelOffer(true);var bag=CurrentBag();
  if(collecting){StopBag();BagNote("Finished. "+bag.items.Count+" saved. Open Bags / Stash in Forge.");return;}
  busy=true;int version=generation;
  try{
   pop.Hide();await Task.Delay(100);Point point;Rectangle rect;
   if(IsDisposed||version!=generation||win!=GetForegroundWindow()||!BagPoint(win,out point,out rect))return;
   using(var image=new Bitmap(rect.Width,rect.Height)){
    using(var g=Graphics.FromImage(image)){Point origin=Point.Empty;if(!ClientToScreen(win,ref origin))return;g.CopyFromScreen(origin,Point.Empty,image.Size);}
    await Task.Run(()=>bag.Locate(image));
   }
   if(IsDisposed||version!=generation||win!=GetForegroundWindow())return;
   Save();collecting=true;calKey=RegisterHotKey(Handle,20,0x4000,(uint)Keys.F6);
   if(p.Thumb==5||p.Thumb==6){thumbHeld=Down(p.Thumb);thumbTimer.Start();}
   if(bag.currency){BagNote("Currency   /   Hover each stack and tap "+key.Text+". F11 ends.\n"+(calKey?"Align with F6 on top left, then last bottom slot.":"F6 unavailable."));return;}
   BagNote((bag.Mapped?"Grid estimate ready. ":"List mode. ")+(calKey?"F6 on first and last cell centres to align.\n":"\n")+"Hover and tap "+key.Text+(p.Thumb==0?"":" or Mouse "+(p.Thumb-1))+". F11 ends.");
  }catch(Exception e){StopBag();if(!IsDisposed)BagNote(e.Message);}finally{busy=false;}
 }
 void Corners(){
  Point pt;Rectangle r;var w=GetForegroundWindow();if(!IsGame(w)||!BagPoint(w,out pt,out r))return;
  if(!firstCorner.HasValue){firstCorner=pt;BagNote(CurrentBag().currency?"F6 on the last slot of the bottom row of seven.":"Move to the bottom-right cell centre. Tap F6 again.");return;}
  var first=firstCorner.Value;firstCorner=null;
  try{CurrentBag().Calibrate(first,pt,r.Width,r.Height);Save();BagNote("Grid aligned. Hover and tap "+key.Text+".");}catch(Exception ex){BagNote(ex.Message);}
 }
 void ThumbTick(){
  if(!collecting||p==null||p.Thumb==0)return;
  bool now=Down(p.Thumb);bool press=now&&!thumbHeld;thumbHeld=now;
  if(press&&!busy&&!guideOpen&&!skillsPage.Visible&&!Modified()&&IsGame(GetForegroundWindow()))Collect();
 }
 async void Collect(){
  if(!collecting||busy||clock.ElapsedMilliseconds<collectorReady||firstCorner.HasValue)return;
  var win=GetForegroundWindow();Point pt;Rectangle rect;
  if(!IsGame(win)||Modified()||!BagPoint(win,out pt,out rect))return;
  busy=true;int version=generation;var bag=CurrentBag();collectorReady=clock.ElapsedMilliseconds+280;
  try{
   int cell=bag.width==rect.Width&&bag.height==rect.Height?bag.Cell(pt):-1;
   if(bag.currency&&cell<0)throw new Exception("Outside currency slots. Check your cursor or align with F6.");
   uint seq=GetClipboardSequenceNumber();
   if(win!=GetForegroundWindow())return;
   SendKeys.SendWait("^c");await Task.Delay(225);
   if(IsDisposed||!collecting||version!=generation||win!=GetForegroundWindow())return;
   if(seq==GetClipboardSequenceNumber())throw new Exception("No new copy. Hover an item and retry.");
   var raw=CleanCopy(Clipboard.GetText());
   if(bag.currency&&(!BagPoint(win,out pt,out rect)||bag.Cell(pt)!=cell))throw new Exception("Stay on that stack until copied.");
   var before=bag.items.Select(t=>new Stored{raw=t.raw,cell=t.cell}).ToList();
   if(!bag.Put(raw,cell)){status.Text="Already recorded. "+p.BagName;return;}
   try{Save();}catch{bag.items=before;throw;}
   var entry=Assess(p,bag.items.Last());
   var lines=entry.detail.Split('\n');
   string explanation=Rationale.Line(entry.detail);
   string brief=entry.name+"   /   "+bag.Location(cell)+"   /   "+bag.items.Count+" saved\n"+(explanation!=""?explanation:string.Join("\n",lines.Take(2)));
   status.Text=brief.Replace("\n"," ");Overlay(entry.state+"   /   "+p.BagName+"\n"+brief,false,key.Text);hide.Interval=1700;
  }catch(Exception e){if(!IsDisposed&&version==generation)BagNote(e.Message);}finally{busy=false;}
 }
}

partial class Forge {
 class Entry {
  public Stored record;public string name,state,detail,slot;public bool gear;public GemInfo gem;public double score;
  public Color tone{get{
   switch(state){
    case "LIKELY UPGRADE":return Color.FromArgb(84,224,157);
    case "LIKELY DOWNGRADE":return Color.FromArgb(255,121,125);
    case "NO SCORED CHANGE":case "SIDEGRADE":return Color.Khaki;
    default:return gem!=null?Color.Plum:Color.LightSkyBlue;
   }
  }}
 }
 static double Change(string text){
  var m=Regex.Match(text,@"Weighted change\s+([+-]?[\d.,]+) pts");
  double result;return double.TryParse(m.Groups[1].Value,out result)?result:0;
 }
 static Entry Assess(Profile p,Stored record){
  var e=new Entry{record=record,name=GemInfo.Title(record.raw),state="REVIEW"};
  try{
   if(Bag.Money(record.raw)&&!Regex.IsMatch(record.raw,@"(?im)^Item Class: .*Gems?\s*$")){
    int count=Bag.Count(record.raw);
    e.state="CURRENCY";e.detail=count>0?"Stack   "+count.ToString("N0"):"Stack size unknown";
    if(count>0)e.name+="   x"+count.ToString("N0");return e;
   }
   e.gem=GemInfo.Parse(record.raw);
   if(e.gem!=null){e.state=e.gem.kind.ToUpperInvariant();e.name=e.gem.Display;e.detail=e.gem.Review(p);return e;}
   var item=new Item(record.raw);e.name=item.Name;e.slot=item.Target(p);
   if(item.Slot=="Ring 1"){
    var options=new[]{"Ring 1","Ring 2"}.Where(p.Gear.ContainsKey).ToArray();
    if(options.Length>0)e.slot=options.OrderByDescending(s=>Change(Item.Compare(p,item,s))).First();
   }
   e.detail=Item.Compare(p,item,e.slot);
   e.gear=true;e.score=Change(e.detail);e.state=e.detail.Split('\n')[0].Split('/')[0].Trim();
  }catch(Exception ex){e.detail=ex.Message+"\nStored for manual review.";}
  return e;
 }
 // Bounded joint search on armour and jewellery. Never applies the proposed changes.
 static string Combine(Profile p,Bag bag,List<Entry> entries){
  var slots=new[]{"Body","Helmet","Boots","Gloves","Belt","Amulet","Ring 1","Ring 2"};
  var candidates=entries.Where(e=>e.gear&&slots.Contains(e.slot)&&!Regex.IsMatch(e.record.raw,"(?i)unmet|cannot use this item|unidentified")).GroupBy(e=>e.record.raw).Select(g=>g.First()).ToArray();
  var cur=new Profile{WornGems=p.WornGems,Gear=new Dictionary<string,string>(p.Gear),Res=p.Res.ToArray(),Known=p.Known,Chaos=p.Chaos,ChaosKnown=p.ChaosKnown,Style=p.Style,Combo=p.Combo,Abilities=p.Abilities,Supports=p.Supports,SupportsComplete=p.SupportsComplete,Focus=p.Focus,Rank=p.Rank,Share=p.Share,Single=p.Single,Passives=p.Passives,Picks=p.Picks,ScenarioInputs=p.ScenarioInputs,SheetTotals=p.SheetTotals,StartZone=p.StartZone,Custom=p.Custom,GearRules=p.GearRules,NodeRatings=p.NodeRatings,Uptime=p.Uptime};
  var plan=new List<string>();var used=new HashSet<string>();
  double gain=0;
  for(int step=0;step<slots.Length;step++){
   double best=0;Entry pick=null;string target=null;
   foreach(var slot in slots.Where(k=>cur.Gear.ContainsKey(k)&&!used.Contains(k))){
    foreach(var e in candidates.Where(a=>a.slot==slot||slot.StartsWith("Ring")&&a.slot.StartsWith("Ring")).OrderByDescending(a=>a.score).Take(5)){
     if(cur.Gear.Values.Contains(e.record.raw))continue;
     var t=Item.Compare(cur,new Item(e.record.raw),slot);
     if(!t.StartsWith("LIKELY UPGRADE"))continue;
     var value=Change(t);if(value>best){best=value;pick=e;target=slot;}
    }
   }
   if(pick==null)break;
   if(!UpdateRes(cur,target,cur.Gear[target],pick.record.raw))cur.Known=false;
   cur.Gear[target]=pick.record.raw;used.Add(target);gain+=best;
   plan.Add(target+"   /   "+pick.name+"   ["+bag.Location(pick.record.cell)+"]   "+Priorities.Number(best)+" pts");
  }
  return "SUGGESTED SWAPS   /   "+Priorities.Number(gain)+" estimated pts\n"+(plan.Count==0?"No clear upgrades with saved baselines.":string.Join("\n",plan))+"\n\n"+(cur.Known?Totals(cur,false):"Resistance totals unknown.")+"\n\nChecks up to five candidates per armour or jewellery slot, rescoring after each pick. Review items, weapons and other pages are excluded. This is a greedy shortlist and may miss combinations. Check requirements before equipping. Nothing was changed.";
 }
 void Inventory(){
  if(busy)return;
  CancelOffer();StopBag();hide.Stop();pop.Hide();generation++;
  using(var d=new Form{Text="Forge   /   Inventory and stash",ClientSize=new Size(1010,664),StartPosition=FormStartPosition.CenterParent,BackColor=bg,ForeColor=ink,Font=Px(14),AutoScroll=true}){
   Action<string,int,int,int,int,Action> btn=(s,x,y,w,h,act)=>{var b=new Button{Text=s,Bounds=new Rectangle(x,y,w,h),BackColor=panel,FlatStyle=FlatStyle.Flat};b.Click+=(o,e)=>{try{act();}catch(Exception ex){MessageBox.Show(d,ex.Message);}};b.Cursor=Cursors.Hand;b.FlatAppearance.BorderColor=lineColor;b.Font=Px(14,true);
   if(s=="Done"){b.BackColor=teal;b.ForeColor=bg;b.FlatAppearance.BorderSize=0;}
   d.Controls.Add(b);};
   Action<string,int,int,int,int> label=(s,x,y,w,h)=>d.Controls.Add(new Label{Text=s,Bounds=new Rectangle(x,y,w,h),ForeColor=teal});
   label("Page name    /    "+profiles.Text,18,14,300,22);
   label("Layout",325,14,180,22);label("Optional thumb button",532,14,202,22);
   var bag=CurrentBag();
   var pages=new ComboBox{Bounds=new Rectangle(18,39,294,28),MaxLength=45};pages.Items.AddRange(p.Bags.Keys.ToArray());pages.Text=p.BagName;d.Controls.Add(pages);
   var layout=new ComboBox{Bounds=new Rectangle(325,39,193,28),DropDownStyle=ComboBoxStyle.DropDownList};layout.Items.AddRange(new[]{"Inventory   12 x 5","Stash   12 x 12","Quad   24 x 24","Currency   51 + 1"});layout.SelectedIndex=bag.Layout();d.Controls.Add(layout);
   pages.SelectionChangeCommitted+=(o,e)=>{Bag b;if(p.Bags.TryGetValue((string)pages.SelectedItem,out b))layout.SelectedIndex=b.Layout();};
   layout.SelectionChangeCommitted+=(o,e)=>{
    int n=layout.SelectedIndex, rows=n;Bag b;
    if(p.Bags.TryGetValue(pages.Text.Trim(),out b)){if(b.Layout()==rows)return;}
    else if(pages.Text.Trim()!=""&&!Regex.IsMatch(pages.Text.Trim(),@"^(Inventory|Currency|Stash|Quad)( \d+)?$"))return;
    string prefix=new[]{"Inventory","Stash","Quad","Currency"}[n];
    string candidate=n==0||n==3?prefix:prefix+" 1";int i=2;
    while(p.Bags.TryGetValue(candidate,out b)&&b.Layout()!=rows)candidate=prefix+" "+i++;
    pages.Text=candidate;
   };
   var thumb=new ComboBox{Bounds=new Rectangle(532,39,202,28),DropDownStyle=ComboBoxStyle.DropDownList};thumb.Items.AddRange(new[]{"Keyboard only","Mouse 4   /   Back","Mouse 5   /   Forward"});thumb.SelectedIndex=p.Thumb==5?1:p.Thumb==6?2:0;d.Controls.Add(thumb);
   label("Choose a layout and name each page. Use page opens the grid here. Done saves and closes.\nOpen the same tab in PoE2. F11 starts collection. Hover each item and tap "+key.Text+". F11 finishes.",18,79,976,44);
   var heading=new Label{Bounds=new Rectangle(18,124,978,26),Font=Px(16,true),ForeColor=gold};d.Controls.Add(heading);
   var map=new Panel{Bounds=new Rectangle(18,155,400,400),BackColor=panel};d.Controls.Add(map);
   var list=new ListBox{Bounds=new Rectangle(436,155,555,191),BackColor=panel,ForeColor=ink,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=25,IntegralHeight=false,BorderStyle=BorderStyle.None};d.Controls.Add(list);
   var detail=new TextBox{Bounds=new Rectangle(436,355,555,200),BackColor=surface,ForeColor=ink,Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical};d.Controls.Add(detail);
   var data=new List<Entry>();int cell=400/bag.cols;
   Button totals=null;
   var foot=new Label{Bounds=new Rectangle(18,620,974,40),ForeColor=teal};d.Controls.Add(foot);
   Action refresh=()=>{
    totals.Text=bag.currency?"Stack totals":"Compare set";
    foot.Text=bag.currency?"Teal = saved. F6 alignment uses the top-left slot and the last slot in the bottom row of seven.\nSelect a recorded stack and click Remove entry if the slot is now empty. Gaps do not accept scans.":"Green   Upgrade      Red   Downgrade      Yellow   Similar      Purple   Gem      Blue   Review      Grey   Possible item\nWrong grid? During collection, tap F6 at the centres of the top-left and bottom-right slots.";
    list.Items.Clear();detail.Clear();data=bag.items.Select(t=>Assess(p,t)).OrderByDescending(e=>e.score).ToList();
    foreach(var e in data)list.Items.Add(bag.Location(e.record.cell)+"    "+e.state+"    "+e.name+(e.gear?"    "+Priorities.Number(e.score):""));
    heading.Text=p.BagName+"    /    "+data.Count+" saved    /    "+(bag.Mapped?"Estimated locations":"List mode until grid is detected or aligned")+"    /    "+(bagKey?"F11 ready":"F11 unavailable. Check hotkeys.");
    if(bag.currency)heading.Text=p.BagName+"   /   "+data.Count(t=>t.record.cell>=0)+" of 52 recorded   /   Hover a stack, tap "+key.Text+" to replace its count. F11 starts or ends.";
    cell=400/bag.cols;if(data.Count>0)list.SelectedIndex=0;map.Invalidate();
   };
   list.DrawItem+=(o,e)=>{if(e.Index<0||e.Index>=data.Count)return;bool active=list.SelectedIndex==e.Index;using(var brush=new SolidBrush(active?Color.FromArgb(36,68,84):panel))e.Graphics.FillRectangle(brush,e.Bounds);TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),list.Font,e.Bounds,data[e.Index].tone,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);};
   list.SelectedIndexChanged+=(o,e)=>{if(list.SelectedIndex<0)return;var item=data[list.SelectedIndex];detail.Text=(item.detail+"\n\nCOPIED ITEM\n"+item.record.raw).Replace("\r","").Replace("\n","\r\n");detail.SelectionStart=0;map.Invalidate();};
   map.Paint+=(o,e)=>{
    if(bag.currency){
     for(int i=0;i<Bag.slots.Length;i++){
      var box=Bag.Icon(i);int index=data.FindIndex(t=>t.record.cell==i);
      bool selected=index>=0&&list.SelectedIndex==index;
      using(var fill=new SolidBrush(index>=0?Color.FromArgb(33,91,94):bg))e.Graphics.FillRectangle(fill,box);
      e.Graphics.DrawRectangle(selected?Pens.White:index>=0?Pens.Turquoise:Pens.DimGray,box);
      int qty=index<0?0:Bag.Count(data[index].record.raw);
      string text=index>=0?(qty>0?qty.ToString():"OK"):i==51?"Item":i==0?"A":i==50?"B":"";
      using(var font=Px(text.Length>4?10:12,true))TextRenderer.DrawText(e.Graphics,text,font,box,index>=0?ink:gold,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
     }
     return;
    }
    for(int i=0;i<bag.rows*bag.cols;i++){
     var b=new Rectangle(i%bag.cols*cell+1,i/bag.cols*cell+1,cell-3,cell-3);
     int pos=data.FindIndex(item=>item.record.cell==i);
     using(var brush=new SolidBrush(pos>=0?data[pos].tone:i<bag.likely.Length&&bag.likely[i]=='?'?Color.SlateGray:bg))e.Graphics.FillRectangle(brush,b);
     if(pos>=0&&list.SelectedIndex==pos)e.Graphics.DrawRectangle(Pens.White,b);
    }
   };
   map.MouseClick+=(o,e)=>{if(bag.currency){
    int i=Enumerable.Range(0,Bag.slots.Length).FirstOrDefault(k=>Bag.Icon(k).Contains(e.Location));
    if(!Bag.Icon(i).Contains(e.Location))return;
    int pos=data.FindIndex(item=>item.record.cell==i);
    if(pos>=0)list.SelectedIndex=pos;else{list.ClearSelected();detail.Text=Bag.Group(i)+"   /   No saved stack. Hover this slot in game and tap "+key.Text+" during collection.";}
    return;
   }if(e.X>=cell*bag.cols||e.Y>=cell*bag.rows)return;int idx=data.FindIndex(item=>item.record.cell==e.X/cell+bag.cols*(e.Y/cell));if(idx>=0)list.SelectedIndex=idx;};
   Action usePage=()=>{
    string name=pages.Text.Trim();if(name.Length==0||name.Length>45)throw new Exception("Enter a short page name.");
    if(p.Bags.ContainsKey(name)&&p.Bags[name].Layout()!=layout.SelectedIndex)throw new Exception("Type a new page name for a different grid size.");
    if(!p.Bags.ContainsKey(name)){int n=layout.SelectedIndex;p.Bags[name]=new Bag{currency=n==3,cols=n==2?24:12,rows=n==0?5:n==1?12:24};pages.Items.Add(name);}
    p.BagName=name;bag=CurrentBag();layout.SelectedIndex=bag.Layout();p.Thumb=thumb.SelectedIndex==0?0:thumb.SelectedIndex+4;Save();refresh();
   };
   btn("Use page",745,33,126,37,usePage);
   btn("Done",880,33,110,37,()=>{usePage();d.Close();});
   btn("Compare set",18,572,152,38,()=>{
    if(!bag.currency){detail.Text=Combine(p,bag,data).Replace("\n","\r\n");return;}
    detail.Text="RECORDED STACK TOTALS\r\n"+string.Join("\r\n",data.Where(t=>t.record.cell>=0&&Bag.Count(t.record.raw)>0).GroupBy(t=>GemInfo.Title(t.record.raw)).OrderBy(g=>g.Key).Select(g=>g.Key+"   x"+g.Sum(t=>(long)Bag.Count(t.record.raw)).ToString("N0")));
   });
   btn("Remove entry",182,572,151,38,()=>{if(list.SelectedIndex<0)return;var remove=data[list.SelectedIndex].record;if(p.WornGems.Values.Contains(remove.raw)){if(MessageBox.Show(d,"Unlink this equipped gem and remove the entry?", "Forge",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;foreach(string k in p.WornGems.Where(kv=>kv.Value==remove.raw).Select(kv=>kv.Key).ToArray())p.WornGems.Remove(k);Replan();LiveBuild(true);}bag.items.Remove(remove);Save();refresh();});
   btn("Add copied",345,572,131,38,()=>{bag.Put(CleanCopy(Clipboard.GetText()),-1);Save();refresh();});
   btn("Confirm / unlink equipped skill gem",489,572,307,38,()=>{
    if(list.SelectedIndex<0)return;var item=data[list.SelectedIndex];var gem=item.gem;
    if(gem==null||!gem.cut||gem.kind=="Support"||gem.kind=="Other gem")throw new Exception("Select an engraved skill or Spirit gem. Link supports in Abilities.");
    var skills=Skills.Of(p);var matches=skills==null?new Ability[0]:skills.list.Where(a=>a.name==gem.name).ToArray();
    if(matches.Length!=1)throw new Exception("Select one matching ability in your rotation first.");
    var id=matches[0].id;bool remove=p.WornGems.ContainsKey(id)&&p.WornGems[id]==gem.raw;
    if(!remove&&gem.sockets>=0&&Support.Links(p,id).Length>gem.sockets)throw new Exception("More support links than available sockets. Correct the rotation first.");
    if(!remove&&gem.blocked)throw new Exception("The game reports unmet requirements.");
    if(MessageBox.Show(d,remove?"Unlink this gem from the planner?":"Confirm "+gem.Display+" is currently equipped? This updates the planner.", "Forge",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    if(remove)p.WornGems.Remove(id);else p.WornGems[id]=gem.raw;
    Save();refresh();Replan();LiveBuild(true);
   });
   btn("Reset grid",807,572,184,38,()=>{bag.w=bag.h=0;bag.likely="";Save();refresh();});

   totals=d.Controls.OfType<Button>().Single(t=>t.Text=="Compare set");
   refresh();d.ShowDialog(this);
  }
 }
}

#if VERIFY
partial class Forge {
 static void CollectionTests(){
  var c=new Bag{currency=true};
  using(var shot=new Bitmap(2048,1152))c.Locate(shot);
  if(c.Cell(new Point(68,191))!=0||c.Cell(new Point(551,761))!=50||c.Cell(new Point(350,518))!=51||c.Cell(new Point(212,536))!=-1)throw new Exception("Currency map");
  c.Calibrate(new Point(136,382),new Point(1102,1522),4096,2304);
  for(int k=0;k<52;k++){
   var r=Bag.slots[k];
   if(c.Cell(new Point(2*r.X+r.Width,2*r.Y+r.Height))!=k||Bag.Icon(k).Bottom>400)throw new Exception("Currency slot "+k);
  }
  string stack="Item Class: Stackable Currency\nRarity: Currency\nExalted Orb\n--------\nStack Size: ";
  c.Put(stack+"1/20",0);c.Put(stack+"12/20",0);c.Put(stack+"12/20",50);
  if(c.items.Count!=2||Bag.Count(c.items[0].raw)!=12||c.Put(stack+"12/20",0))throw new Exception("Currency quantities");
  Console.WriteLine("Currency geometry and replacement PASS");
  var p=new Profile{Known=true,ChaosKnown=true,Res=new[]{75,75,75},Passives=new int[0]};
  new Skills(Ability.combo).Apply(p);
  var bag=new Bag();p.Bags["Inventory"]=bag;
  string item="Item Class: Body Armours\nRarity: Rare\nVortex Shelter\nVagabond Armour\n--------\nArmour: 134 (augmented)\n+21 to maximum Life";
  string prior=item.Replace("134","15").Replace("21","2");
  p.Gear["Body"]=prior;
  bag.Calibrate(new Point(721,430),new Point(1106,570),1280,720);
  if(bag.Cell(new Point(721,430))!=0||bag.Cell(new Point(1106,570))!=59||bag.Cell(new Point(0,0))!=-1)throw new Exception("Grid boundaries");
  if(!bag.Put(item,0)||bag.Put(item,0)||!bag.Put(item,1)||bag.items.Count!=2)throw new Exception("Location duplicate");
  var gear=Assess(p,bag.items[0]);
  if(!gear.gear||gear.score<=0)throw new Exception("Gear scan "+gear.detail);
  var plan=Combine(p,bag,new List<Entry>{gear});
  if(!plan.Contains("Vortex Shelter")||p.Gear["Body"]!=prior)throw new Exception("Shortlist "+plan);
  foreach(int rows in new[]{5,12,24}){
   var g=new Bag{rows=rows,cols=rows==24?24:12};int size=360/g.cols,x=rows==5?870:40,y=rows==5?375:105;
   using(var bm=new Bitmap(1280,720)){
    using(var gfx=Graphics.FromImage(bm)){
     gfx.Clear(Color.Black);for(int i=0;i<=g.cols;i++)gfx.DrawLine(Pens.White,x+i*size,y,x+i*size,y+size*rows);
     for(int i=0;i<=rows;i++)gfx.DrawLine(Pens.White,x,y+i*size,x+360,y+i*size);
     gfx.FillRectangle(Brushes.Red,x+3,y+3,6,6);
    }
    g.Locate(bm);
    if(!g.Mapped||g.Cell(new Point(x+size/2,y+size/2))!=0||g.Cell(new Point(x+360-size/2,y+size*rows-size/2))!=g.cols*rows-1)throw new Exception("Detection "+rows+" "+g.x+" "+g.y+" "+g.w);
   }
  }
  string un="Item Class: Uncut Skill Gems\nRarity: Currency\nUncut Skill Gem (Level 8)\n--------\nStack Size: 1/10";
  var low=GemInfo.Parse(un);if(low.level!=8||!low.Guide(p).Contains("Blade Conduit   /   Needs level 9")||low.Guide(p).Contains("Stormy Seas"))throw new Exception("Uncut table "+low.Guide(p));
  var spirit=GemInfo.Parse(un.Replace("Skill","Spirit"));if(spirit.Guide(p).Contains("Charged Slash"))throw new Exception("Spirit filter");
  if(GemInfo.Tier("Herald of Thunder","Spirit")!=4||GemInfo.Tier("Herald of Thunder","Skill")!=0)throw new Exception("Wrong spirit tier");
  var support=GemInfo.Parse(un.Replace("Skill","Support").Replace("Level 8","Level 1"));
  if(!support.Guide(p).Contains("Blade Eruption")||GemInfo.CanCut(Support.all["Rapid Attacks II"],1)||Support.all.Values.Any(g=>g.tags.Contains("Lineage")&&GemInfo.CanCut(g,5)))throw new Exception("Support tier");
  string skill="Item Class: Skill Gems\nRarity: Gem\nBlade Conduit\n--------\nLevel: 9\nQuality: +12%\nSupport Sockets: 2\nRequires: Level 31, 32 Str, 24 Int";
  bag.Put(skill,20);var gem=Assess(p,bag.items.Last());
  if(gem.gear||gem.gem.req[2]!=24||gem.gem.level!=9||gem.gem.sockets!=2||gem.gem.quality!=12||gem.gem.characterLevel!=31||p.WornGems.Count!=0)throw new Exception("Skill parse");
  p.WornGems["Blade Conduit"]=skill;
  if(!GemInfo.Parse(un.Replace("Level 8","Level 10")).Review(p).StartsWith("Why   Potential upgrade for Blade Conduit")||GemInfo.Capacity(p,"Blade Conduit")!=2||!GemInfo.Parse(un.Replace("Level 8","Level 10")).Guide(p).Contains("Possible upgrade from 9 to 10"))throw new Exception("Gem ownership");
  p.ScenarioInputs["@Intelligence"]=17;
  string ring="Item Class: Rings\nRarity: Rare\nMoon\nGold Ring\n--------\n+";
  p.Gear["Ring 1"]=ring+"9 to Intelligence";
  if(!Item.Compare(p,new Item(ring+"1 to Intelligence"),"Ring 1").Contains("GEM REQUIREMENT"))throw new Exception("Gem swap check");
  var j=new System.Web.Script.Serialization.JavaScriptSerializer();var copy=j.Deserialize<Profile>(j.Serialize(p));
  if(copy.Bags["Inventory"].items.Count!=3||copy.WornGems.Count!=1)throw new Exception("Storage");
  if(GemInfo.Parse(skill.Replace("Skill Gems","Support Gems").Replace("Blade Conduit","Blade Eruption")).kind!="Support")throw new Exception("Cut support");
  Console.WriteLine("Collector, three grid sizes, duplicate locations, set scoring, skill, Spirit, support, uncut, socket count, gear risks and persistence PASS");
 }
}
#endif
