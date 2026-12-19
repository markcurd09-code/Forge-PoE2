using System;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;


partial class Forge {
 Panel overview;Button viewSwitch;
 string[] glance;
 int verdictLine;
 void SetDetails(bool full){
  overview.Visible=!full;result.Visible=full;
  viewSwitch.Text=full?"Summary":"Full details";
  if(full){result.SelectionStart=0;result.ScrollToCaret();}
  else overview.Invalidate();
 }
 void Present(string text){
  glance=text.Replace("\r","").Split('\n');
  verdictLine=Array.FindIndex(glance,s=>s.Contains("   |   ")&&s.Contains("Damage ")&&s.Contains("Survival "))-1;
  bool summary=verdictLine>=0&&glance.Length>verdictLine+6&&glance[verdictLine+2].Contains("|")&&glance[verdictLine+3].StartsWith("Why ")&&text.Contains("FULL DETAILS");
  viewSwitch.Visible=summary;
  compareTitle.Text=glance[0].StartsWith("Item Class:")?"ITEM DETAILS":glance[0].StartsWith("BUILD CHECK")?"RECOMMENDATIONS":text.StartsWith("Check an item")?"GETTING STARTED":summary&&text.StartsWith("EXAMPLE")?"EXAMPLE    /    No gear changed":"ITEM COMPARISON";
  if(revert!=null)revert.Visible=revert.Enabled;SetDetails(!summary);
  SummaryStrip();
 }
 void DrawGlance(object sender,PaintEventArgs e){
  int i=verdictLine;if(glance==null||i<0||glance.Length<=i+6)return;
  var g=e.Graphics;
  Action<string,int,int,int,int,int,Color,bool> draw=(s,x,y,w,h,size,tone,bold)=>{
   using(var font=Px(size,bold))TextRenderer.DrawText(g,s,font,new Rectangle(x,y,w,h),tone,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|TextFormatFlags.WordBreak);
  };
  string title=glance[i];Color verdict=Signal(title);
  draw(title,0,0,644,33,23,verdict,true);
  draw(glance[i+4],0,36,641,23,16,ink,false);
  var stats=glance.Skip(i+1).Take(2).SelectMany(t=>t.Split('|')).Select(t=>t.Trim()).ToArray();
  for(int k=0;k<Math.Min(stats.Length,4);k++){
   var t=stats[k];int cut=t.LastIndexOf(' ');if(cut<2)continue;
   string value=t.Substring(cut+1);
   Color hue=value.StartsWith("+")?Color.FromArgb(103,232,171):value.StartsWith("-")?Color.FromArgb(255,140,132):muted;
   int x=162*k;
   using(var fill=new SolidBrush(panel))g.FillRectangle(fill,x,69,155,70);
   draw(t.Substring(2,cut-2).ToUpperInvariant(),x+12,77,137,19,12,muted,true);
   draw(value,x+12,97,137,36,23,hue,true);
  }
  draw(glance[i+3].Substring(4).Trim(),0,154,638,65,16,ink,true);
  string more=glance[i+6].StartsWith("Weighted change")?glance[i+6]:glance[i+5];
  draw(more,0,223,640,25,14,muted,false);
  var prompt=glance.Take(i).FirstOrDefault(l=>l.StartsWith("Press "));
  string hint=prompt!=null?"Swapped in game?  "+prompt:glance.Skip(i+7).TakeWhile(t=>t!="FULL DETAILS").FirstOrDefault(t=>t.Length>0);
  if(prompt==null&&hint!=null&&hint.Contains(" resistance drops")&&glance[i+3].Contains(hint.Split(' ')[0]+" resistance"))hint=null;
  if(hint!=null)draw(hint,0,251,643,37,13,prompt!=null?teal:muted,false);
 }
 void DrawGear(DrawItemEventArgs e){
  if(e.Index<0||e.Index>=slots.Length)return;
  var g=e.Graphics;int y=e.Bounds.Top;
  bool selected=(e.State&DrawItemState.Selected)!=0;
  string slot=slots[e.Index];bool set=p!=null&&p.Gear.ContainsKey(slot);
  using(var b=new SolidBrush(selected?Color.FromArgb(28,72,77):e.Index%2==0?panel:surface))g.FillRectangle(b,e.Bounds);
  using(var b=new SolidBrush(set?teal:lineColor))g.FillEllipse(b,9,y+9,6,6);
  var format=TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis;
  string row=gear.Items[e.Index].ToString();int start=row.IndexOf(" / ",StringComparison.Ordinal);
  TextRenderer.DrawText(g,slot,gear.Font,new Rectangle(24,y,87,24),muted,format);
  TextRenderer.DrawText(g,!set||start<0?"Empty":row.Substring(start+3).Trim(),gear.Font,new Rectangle(114,y,170,24),set?ink:Color.FromArgb(139,156,177),format);
 }
}

partial class Forge {
 static readonly Color muted=Color.FromArgb(166,181,199),lineColor=Color.FromArgb(49,65,83),surface=Color.FromArgb(22,31,44);
 readonly ToolTip hints=new ToolTip{InitialDelay=350,AutoPopDelay=12000,ReshowDelay=120};
 Button wornTab,recentTab,gearSave,historyClear,gearMore;
 Label buildInfo,countInfo,compareTitle;
 bool recent;
 static Color Signal(string s){
  if(s.StartsWith("LIKELY UPGRADE")||s.StartsWith("UPGRADE"))return Color.FromArgb(105,232,164);
  if(s.StartsWith("LIKELY DOWNGRADE")||s.StartsWith("DOWNGRADE"))return Color.FromArgb(255,139,137);
  return gold;
 }
 static ComboBox Choice(params string[] options){
  var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};c.Items.AddRange(options);c.SelectedIndex=0;return c;
 }
 void Card(Control parent,int x,int y,int w,int h){
  parent.Paint+=(sender,e)=>{
   using(var fill=new SolidBrush(surface))e.Graphics.FillRectangle(fill,x,y,w,h);
   using(var pen=new Pen(lineColor))e.Graphics.DrawRectangle(pen,x,y,w-1,h-1);
  };
 }
 Label SectionLabel(string t,int x,int y,int w){
  var l=Caption(t,x,y,w);l.BackColor=surface;l.ForeColor=muted;l.AutoEllipsis=true;return l;
 }
 Button Nav(string name,int x,int w,Action action){
  var b=ActionBtn(name,x,13,w,action);
  b.FlatAppearance.BorderSize=0;b.BackColor=bg;b.ForeColor=muted;
  b.Paint+=(o,e)=>{if(b.ForeColor==teal)using(var brush=new SolidBrush(teal))e.Graphics.FillRectangle(brush,10,b.Height-3,b.Width-20,3);};
  return b;
 }
 void Workspace(){
  var l=Caption("FORGE",59,11,90,19);l.Font=Px(24,true);l.ForeColor=ink;l.TextAlign=ContentAlignment.MiddleLeft;
  shell.Paint+=(o,e)=>{
   var g=e.Graphics;var old=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var brush=new SolidBrush(gold)){
    g.FillPolygon(brush,new[]{new Point(20,23),new Point(51,23),new Point(51,30),new Point(44,30),new Point(41,36),new Point(47,41),new Point(47,44),new Point(28,44),new Point(28,41),new Point(34,36),new Point(31,31),new Point(26,30)});
    g.FillPolygon(brush,new[]{new Point(35,10),new Point(39,16),new Point(35,20),new Point(31,16)});
   }
   g.Restore(old);
  };
  gearTab=Nav("Equipment",154,110,()=>Tab(false));
  prefsTab=Nav("Edit build",270,99,OpenPrefs);
  Nav("Abilities",375,90,()=>OpenSkills(false));
  planTab=Nav("Passive routes",471,136,()=>Tab(true));
  Nav("Bags / Stash",613,122,Inventory);
  ActionBtn("Guided setup",794,13,131,OpenGuide);
  ActionBtn("Settings",935,13,103,Options);
  Card(itemsPage,22,66,317,416);Card(itemsPage,355,66,683,416);Card(itemsPage,22,496,1016,106);
  Card(prefs,505,55,546,551);Card(planPage,687,103,361,453);
 }
 void Options(){
  using(var d=new Form{Text="Forge settings",Font=Font,ClientSize=new Size(464,282),BackColor=bg,ForeColor=ink,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   var a=Choice(key.Items.Cast<string>().ToArray());var b=Choice(position.Items.Cast<string>().ToArray());
   a.SelectedIndex=key.SelectedIndex;b.SelectedIndex=position.SelectedIndex;
   a.SetBounds(211,28,228,30);b.SetBounds(211,70,228,30);
   var save=new Button{Text="Apply",FlatStyle=FlatStyle.Flat,BackColor=teal,ForeColor=bg,Bounds=new Rectangle(311,222,128,36),DialogResult=DialogResult.OK};
   var log=new Button{Text="Overlay log",FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(24,222,138,36)};
   log.Click+=(o,e)=>ShowActivity();
   d.Controls.AddRange(new Control[]{a,b,save,log,new Label{Text="Item check key",Bounds=new Rectangle(24,32,170,22)},new Label{Text="Overlay position",Bounds=new Rectangle(24,74,170,22)},new Label{Text="F5   Capture passive tree       F7   Read resistances\nF11   Start or finish inventory collection\n\nChoose Off to disable Forge hotkeys this session.",ForeColor=muted,Bounds=new Rectangle(24,120,420,94)}});
   d.AcceptButton=save;
   if(d.ShowDialog(this)==DialogResult.OK){position.SelectedIndex=b.SelectedIndex;key.SelectedIndex=a.SelectedIndex;if(result.Text.StartsWith("Check an item"))WelcomeGear();}
  }
 }
 void Rail(bool log){
  recent=log;history.Visible=historyClear.Visible=log;gear.Visible=gearMore.Visible=gearSave.Visible=!log;
  foreach(var b in new[]{wornTab,recentTab}){
   bool active=(b==recentTab)==log;b.ForeColor=active?teal:muted;b.BackColor=active?Color.FromArgb(25,62,66):surface;
   b.FlatAppearance.BorderColor=active?teal:lineColor;
  }
  SummaryStrip();
 }
 void SummaryStrip(){
  if(p==null||countInfo==null)return;
  countInfo.Text=recent?(p.Log.Count==0?"No checks yet. Inspect an item in game.":p.Log.Count+" checks   /   Select a result to read it"):p.Gear.Count+" of "+slots.Length+" slots saved   /   Select to inspect";
  buildInfo.Text=((p.Abilities??new string[0]).FirstOrDefault()??"Choose abilities")+"    /    "+(p.Focus=="Single stat"?p.Single:p.Focus)+"    /    "+p.Passives.Length+" passives";
 }
 void Equipment(){
  profiles=Box(db.Keys.ToArray(),22,14,214);hints.SetToolTip(profiles,"Active character and saved loadout");
  Btn("+ New",245,10,94,NewProfile);
  buildInfo=Caption("",356,18,455);buildInfo.ForeColor=muted;buildInfo.Font=Px(14,true);buildInfo.AutoEllipsis=true;
  focus=Choice("Top 3","Single stat","Balanced","Damage","Defence");style=Choice("Physical","Mixed hits");
  key=Choice("F8","F9","F10","Off");position=Choice("Top right","Top left","Bottom right","Bottom left","Main window only");
  comboBox=new CheckBox();
  wornTab=ActionBtn("Equipped",36,80,140,()=>Rail(false));
  recentTab=ActionBtn("Recent checks",184,80,141,()=>Rail(true));
  countInfo=SectionLabel("",37,128,287);countInfo.Font=Px(13);
  gear=Place(new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,Font=Px(14)},36,154,289,264);
  history=Place(new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,Font=Px(14)},36,154,289,264);
  gear.SelectedIndexChanged+=(o,e)=>{
   if(gear.SelectedIndex<0||p==null)return;
   string slot=slots[gear.SelectedIndex],raw;
   ShowText(p.Gear.TryGetValue(slot,out raw)?raw:slot+" is empty\n\nHover over your equipped item in PoE2 and press Ctrl+C.\nClick Save copied gear here. Forge detects its slot.");
  };
  gearSave=ActionBtn("Save copied gear",36,431,174,()=>ReadItem(true));hints.SetToolTip(gearSave,"Press Ctrl+C over an equipped item in PoE2 first.");
  var menu=new ContextMenuStrip{Font=Font,ShowImageMargin=false};
  menu.Items.Add("Import PoB gear",null,(o,e)=>Safe(Import));
  menu.Items.Add("Load combo gear",null,(o,e)=>Safe(LoadCombo));
  menu.Items.Add("Try example",null,(o,e)=>Safe(Demo));
  gearMore=ActionBtn("More...",218,431,107,()=>menu.Show(gearMore,new Point(0,gearMore.Height)));
  gearMore.Disposed+=(o,e)=>menu.Dispose();
  historyClear=ActionBtn("Clear recent checks",36,431,289,()=>{
   if(MessageBox.Show(this,"Clear this character's comparison history? Equipped items are kept.","Recent checks",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   p.Log.Clear();p.LastCandidate=null;CancelOffer();pop.Hide();RefreshLists();Save();ShowText(Report(p,false));
  });
  compareTitle=SectionLabel("ITEM COMPARISON",373,87,382);compareTitle.ForeColor=gold;
  SectionLabel("RING SLOT",789,88,86);ring=Box(new[]{"Ring 1","Ring 2"},880,83,139);
  var body=Place(new Panel(),374,126,645,289);body.BackColor=surface;
  result=new TextBox{Multiline=true,ReadOnly=true,ForeColor=ink,BackColor=surface,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,Font=Px(15),Dock=DockStyle.Fill};
  overview=new Panel{BackColor=surface,Dock=DockStyle.Fill};overview.Paint+=DrawGlance;
  body.Controls.AddRange(new Control[]{result,overview});
  viewSwitch=ActionBtn("Full details",744,431,112,()=>SetDetails(overview.Visible));
  ActionBtn("Compare copied item",373,431,211,()=>ReadItem(false),true);
  Btn("Rate effects",594,431,140,RateEffects);
  SectionLabel("RESISTANCES",38,512,126).ForeColor=gold;
  known=Place(new CheckBox{Font=Px(14),Text="Use uncapped values"},176,504,204,34);known.BackColor=surface;
  hints.SetToolTip(known,"Enable only if the four displayed values are your uncapped totals.");
  scanState=SectionLabel(scanHint,391,512,628);scanState.Font=Px(13);
  for(int i=0;i<4;i++){
   int x=38+i*179;var l=SectionLabel(i==3?"Chaos":Item.Elements[i],x,556,82);
   l.ForeColor=new[]{Color.Salmon,Color.SkyBlue,Color.Khaki,Color.Plum}[i];
   var v=Place(new NumericUpDown{Minimum=-500,Maximum=999,TextAlign=HorizontalAlignment.Center,Font=Px(16,true)},x+87,551,72,30);
   if(i==3){chaos=v;chaos.ValueChanged+=(o,e)=>{if(!loading)p.ChaosKnown=true;Settings();};}
   else{res[i]=v;v.ValueChanged+=(o,e)=>Settings();}
  }
  Btn("Undo scan",765,547,119,UndoScan);
  Btn("Fix layout",893,547,126,()=>{mapping=!mapping;scanState.Text=mapping?"Tap F7 to mark the four values. Fix layout cancels.":scanHint;});
  Rail(false);
 }
#if VERIFY
 void ScreenExamples(){
  shell.Parent=null;shell.CreateControl();
  Action<string,Panel> render=(name,page)=>{
   using(var bmp=new Bitmap(1060,730)){
    shell.DrawToBitmap(bmp,shell.ClientRectangle);
    using(var g=Graphics.FromImage(bmp))foreach(var c in page.Controls.OfType<ComboBox>()){
     var r=new Rectangle(c.Left,c.Top+page.Top,c.Width-18,c.Height);
     DrawRow(c,new DrawItemEventArgs(g,c.Font,r,c.SelectedIndex,DrawItemState.None),c.Text);
    }
    bmp.Save(name+".png");
   }
  };
  render("Routes",planPage);ShowWhy();Tab(false);
  if(!gear.Visible||history.Visible)throw new Exception("Equipment tab");
  Rail(true);if(gear.Visible||!history.Visible)throw new Exception("History tab");Rail(false);
  render("Equipment",itemsPage);
  p.Gear["Shield"]=Sample(0);p.Gear["2H weapon"]=Finisher;RefreshLists();
  loading=true;
  p.Res=new[]{32,-10,-10};p.Known=true;p.ChaosKnown=true;known.Checked=true;
  for(int i=0;i<3;i++)res[i].Value=p.Res[i];
  loading=false;
  var details=Item.Compare(p,new Item(Sample(1)+"\n8% increased Attack Speed\nAdds 3 to 16 Lightning Damage to Attacks"),"Shield");
  ShowText(details);if(!overview.Visible||result.Visible)throw new Exception("Summary");
  viewSwitch.PerformClick();if(!result.Visible||!result.Text.Contains("FULL DETAILS"))throw new Exception("Details");
  viewSwitch.PerformClick();render("Example",itemsPage);
  Console.WriteLine("Equipment, history and summary toggle PASS");
 }
#endif
}
