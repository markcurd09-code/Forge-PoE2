using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Forge {
 Panel guide,setupIntro,setupLive;
 TextBox character;ComboBox resume,guideZone;int kind;RadioButton[] build;Label resumeLabel;CheckBox duelist;
 Label introNote,choices,guideNote,stageLabel,stepLabel;
 PictureBox exampleCard;
 Button skip,goBack,resumeBtn;
 bool guiding,guideOpen,treeKeyOK,resKeyOK,checkKeyOK;
 Timer guideTimer=new Timer{Interval=250};Popup coach=new Popup();
 string feedback="",stage;long guideAfter;
 static string[] builds={"Physical attacks","Elemental attacks","Defence and recovery","Conduit combo  /  Duelist","General gear"};
 static int[][] priorities={new[]{4,1,5},new[]{3,1,5},new[]{1,11,7},new[]{0,1,2},new[]{0,1,11}};
 static string[] GuideSlots(Profile q){
  var a=new List<string>{"Weapon","Shield","Helmet","Body","Gloves","Boots","Belt","Amulet","Ring 1","Ring 2","2H weapon","Resistances"};
  if(q.GuideTree)a.Add("Passive tree");a.Add("Review");return a.ToArray();
 }
 void InitGuide(){
  coach.FormBorderStyle=FormBorderStyle.None;coach.TopMost=true;coach.ShowInTaskbar=false;coach.BackColor=bg;
  guideTimer.Tick+=(s,e)=>PositionCoach();
  guide=new Panel{Bounds=shell.ClientRectangle,BackColor=bg};shell.Controls.Add(guide);guide.Hide();host=guide;
  Caption("FORGE    /    GUIDED SETUP",48,32,650,16);
  ActionBtn("Save and close",840,26,168,CloseGuide);
  setupIntro=new Panel{Bounds=new Rectangle(0,84,1060,630),BackColor=bg};guide.Controls.Add(setupIntro);host=setupIntro;
  Caption("Set up your character",48,0,900,24).ForeColor=ink;
  Caption("CHARACTER NAME",48,86,420);character=Place(new TextBox{Font=Px(19),MaxLength=32},48,116,440,36);
  Caption("BUILD PRESET",48,161,440);build=new RadioButton[builds.Length];
  for(int i=0;i<build.Length;i++){
   int choice=i;
   var opt=build[i]=Place(new RadioButton{Font=Px(15),Text=builds[i],AutoSize=false},48,186+i*32,440,30);
   opt.CheckedChanged+=(s,e)=>{if(opt.Checked){kind=choice;PresetHint();}};
  }
  duelist=Place(new CheckBox{Text="Include F5 scan",Font=Px(15)},48,353,165,34);guideZone=Box(Skills.zones,214,353,315);guideZone.SelectedIndex=0;
  choices=Caption("",48,396,488,13);choices.Height=78;choices.ForeColor=teal;
  character.TextChanged+=(s,e)=>{if(introNote!=null&&character.Text.Length>0)introNote.Text="Creates a separate profile. Your existing characters stay unchanged.";};
  build[4].Checked=true;
  ActionBtn("Start new setup",48,480,214,StartGuide,true);
  Caption("BEFORE YOU START",554,86,452);
  var how=Caption("1    Run PoE 2 in borderless windowed mode.\n      Use English item text and equip your gear.\n\n2    Start setup, then Alt+Tab to PoE 2.\n      Keep Forge running in the background.\n\n3    Follow the card in the game. Return here\n      with Alt+Tab to go back, skip or pause.",554,117,466,14);
  how.ForeColor=ink;how.Height=242;
  resumeLabel=Caption("CONTINUE A SAVED SETUP",554,370,453);
  resume=Box(new[]{"No unfinished setups"},554,404,440);
  resumeBtn=ActionBtn("Resume setup",554,448,210,()=>BeginGuide(resume.Text));
  foreach(var c in new[]{resume}){c.DrawMode=DrawMode.Normal;c.BackColor=Color.FromArgb(231,238,245);c.ForeColor=bg;c.Font=Px(16);}
  introNote=Caption("",48,534,950,14);introNote.Height=84;
  setupLive=new Panel{Bounds=setupIntro.Bounds,BackColor=bg};guide.Controls.Add(setupLive);host=setupLive;
  stageLabel=Caption("",48,0,966,20);stageLabel.ForeColor=ink;
  exampleCard=Place(new PictureBox{SizeMode=PictureBoxSizeMode.Normal},48,77,464,430);
  stepLabel=Caption("",554,78,448,15);stepLabel.Height=342;stepLabel.ForeColor=ink;
  goBack=ActionBtn("Back",554,451,115,()=>{if(!busy)MoveGuide(-1,"Review this step.");});
  skip=ActionBtn("Skip",680,451,306,AdvanceGuide,true);
  guideNote=Caption("",48,512,970,14);guideNote.Height=86;guideNote.ForeColor=teal;
  host=itemsPage;
 }
 void PresetHint(){
  int i=kind;duelist.Checked=i==3;if(i==3)guideZone.SelectedIndex=0;
  choices.Text="Priorities   /   50%    30%    20%\n"+string.Join("  /  ",priorities[i].Select(k=>Priorities.names[k]))+"\nPick your skills in Abilities after setup.";
 }
 void OpenGuide(){
  StopBag();
  if(busy){status.Text="Finish the current check first.";return;}
  CancelOffer();generation++;hide.Stop();pop.Hide();mapping=false;
  guideOpen=true;guide.Show();guide.BringToFront();setupLive.Hide();setupIntro.Show();
  resume.Items.Clear();foreach(var entry in db)if(entry.Value.GuideStep>=0)resume.Items.Add(entry.Key);
  resumeLabel.Visible=resume.Visible=resumeBtn.Visible=resumeBtn.Enabled=resume.Enabled=resume.Items.Count>0;if(!resume.Enabled)resume.Items.Add("No unfinished setups");resume.SelectedIndex=0;
  character.Clear();PresetHint();introNote.Text="Creates a separate profile. Your existing characters stay unchanged.\nSelect your class start beside F5. Gear scoring estimates item value.";
  character.Focus();
 }
 void CloseGuide(){
  generation++;guideTimer.Stop();coach.Hide();guideOpen=guiding=false;guide.Hide();Tab(false);
  RefreshLists();status.Text=p.GuideStep>=0?"Setup paused. Choose Guided setup, then Resume setup.":KeysHint();
 }
 void StartGuide(){
  var name=character.Text.Trim();
  if(name==""||db.Keys.Any(k=>string.Equals(k,name,StringComparison.OrdinalIgnoreCase))){introNote.Text="Enter a new character name. Existing profiles cannot be overwritten.";return;}
  if(!SetupReady())return;
  int i=kind;
  var q=new Profile{StartZone=guideZone.SelectedIndex,GuideStep=0,GuideTree=duelist.Checked,GuideKind=i,Combo=i==3,Style=i==1?"Mixed hits":"Physical",Focus="Top 3",Rank=priorities[i].Select(k=>Priorities.names[k]).ToArray(),Share=new[]{50,30,20}};
  if(q.Combo==true)q.Abilities=Ability.combo.ToArray();db.Add(name,q);profiles.Items.Add(name);BeginGuide(name);
 }
 bool SetupReady(){
  if(testing||checkKeyOK&&key.Text!="Off")return true;
  introNote.Text="Close setup and choose an available Check key on Equipment, then try again.";return false;
 }
 void BeginGuide(string name){
  if(!db.ContainsKey(name)||db[name].GuideStep<0){introNote.Text="Start a new setup first.";return;}
  if(!SetupReady())return;
  foreach(var q in db.Values)q.GuideLast=q==db[name];
  profiles.SelectedItem=name;guiding=true;setupIntro.Hide();setupLive.Show();
  if(!testing)guideTimer.Start();
  MoveGuide(0,"Alt+Tab to PoE 2. The card stays visible while the game is in front.");
 }
 void MoveGuide(int delta,string note){
  int old=p.GuideStep;
  p.GuideStep=Math.Max(0,Math.Min(GuideSlots(p).Length-1,old+delta));
  try{Save();}catch(Exception ex){p.GuideStep=old;note="Could not save. Retry this step. "+ex.Message;}
  repeatRing=false;stage=GuideSlots(p)[p.GuideStep];feedback=note;RenderGuide();
 }
 bool GearStep(){return slots.Contains(stage);}
 void AdvanceGuide(){
  if(busy)return;
  if(stage=="Review"){
   if(p.Gear.Count==0){feedback="Save at least one equipped item first. Use Back in Forge.";RenderGuide();return;}
   int prev=p.GuideStep;p.GuideStep=-1;
   try{Save();}catch{p.GuideStep=prev;throw;}
   CloseGuide();ShowText("SETUP COMPLETE   /   "+profiles.Text+"\n"+Report(p,true));
   status.Text="Setup complete. "+KeysHint();
   Overlay("SAVED   /   Setup complete\n"+profiles.Text+"   /   "+p.Gear.Count+" items\nHold "+key.Text+" over a drop to compare.\n"+confirmKey+" confirms a swap. "+adviceKey+" shows recommendations.");return;
  }
  MoveGuide(1,(GearStep()&&!p.Gear.ContainsKey(stage)?"Skipped ":"Finished ")+stage+".");
 }
 void GuideItem(string raw){
  var item=new Item(raw);
  if(!GearStep())return;
  bool ringSlot=stage.StartsWith("Ring ");
  if(item.Blocked||!(ringSlot?item.Slot=="Ring 1":item.Target(p)==stage)){
   feedback=item.Blocked?"The game says this item is inactive. Check the weapon set.":"Read "+item.Target(p)+". Hover your equipped "+stage+" and retry.";RenderGuide();return;
  }
  if(stage=="Ring 2"&&p.Gear.ContainsKey("Ring 1")&&CleanCopy(p.Gear["Ring 1"])==CleanCopy(raw)&&!repeatRing){
   repeatRing=true;feedback="Matches ring 1. If both are identical, scan the right ring again.";RenderGuide();return;
  }
  repeatRing=false;
  string old;p.Gear.TryGetValue(stage,out old);
  p.Gear[stage]=item.Raw;
  if(stage!="2H weapon"&&old!=item.Raw){p.Known=p.ChaosKnown=false;loading=true;known.Checked=false;loading=false;}
  RefreshLists();MoveGuide(1,"Saved "+stage+"   /   "+item.Name);
 }
 bool repeatRing;
 void GuideKey(int id,int vk,int age){
  long now=clock.ElapsedMilliseconds;
  if(now<guideAfter||!IsGame(GetForegroundWindow()))return;
  if(id==18&&vk==(int)adviceKey&&adviceReady){guideAfter=now+600;AdvanceGuide();return;}
  if(id==13&&GearStep()&&key.Text==((Keys)vk).ToString()){
   if(gate.Begin(now,age,Down(vk)))Check(vk);return;
  }
  if((id==14&&stage=="Resistances")||(id==16&&stage=="Passive tree")){
   guideAfter=now+900;coach.Hide();if(id==14)Scan();else CaptureTree();return;
  }
  feedback="Follow the highlighted action for this step.";RenderGuide();
 }
 void GuideMessage(string s){
  feedback=s.StartsWith("SAVED")?"Read "+Totals(p,false):s.Contains("\n")?string.Join(" ",s.Split('\n').Skip(1)):s;
  RenderGuide();
 }
 string ActionText(){
  if(GearStep())return "Hold "+key.Text+" for ¼ second, then release";
  if(stage=="Review"&&p.Gear.Count==0)return "Alt+Tab to Forge and click Back";
  if(stage=="Review")return adviceReady?"Press "+adviceKey+" to finish":"Alt+Tab to Forge and click Finish";
  return stage=="Resistances"?(resKeyOK?"Press F7 to read all four values":"F7 unavailable. Skip in Forge."):(treeKeyOK?"Press F5 for each overlapping view":"F5 unavailable. Skip in Forge.");
 }
 string Instructions(){
  if(stage=="Review"&&p.Gear.Count==0)return "At least one equipped item is required. Use Back to return to an occupied slot.";
  if(stage=="Review")return p.Gear.Count+" items saved   /   "+p.Passives.Length+" passives\n"+(p.Known?Totals(p,false):"Resistance totals unknown. Use F7 later.")+"\nAlt+Tab to review your list before finishing.";
  if(stage=="Resistances")return "Close inventory. Switch to weapon set I.\nOpen Character (C). Show Fire, Cold, Lightning and Chaos with no tooltip over them.";
  if(stage=="Passive tree")return "Close Character. Open Passives (P) at 16:9.\nZoom out fully. Start at the centre, then pan along your allocated paths.";
  string target=stage=="Ring 1"?"left ring":stage=="Ring 2"?"right ring":stage=="Body"?"body armour":stage=="Shield"?"shield or off-hand":stage=="2H weapon"?"two-handed weapon":stage;
  return "Open Inventory (I). "+(stage=="2H weapon"?"Activate the set with your two-hander.":"Use weapon set I.")+"\nHover the equipped "+target+". Keep the cursor still until the card changes."+(stage=="Weapon"?" Only a two-hander? Skip to its step later.":"");
 }
 string NextLabel(){
  if(stage=="Review")return "Finish setup";
  if(stage=="Passive tree"&&p.Passives.Length>0||stage=="Resistances"&&p.Known||p.Gear.ContainsKey(stage))return "Continue";
  return "Skip this step";
 }
 void RenderGuide(){
  if(!guiding)return;
  int total=GuideSlots(p).Length;
  stageLabel.Text=profiles.Text+"   /   "+(MatchedPreset()==builds.Length?"Custom":builds[MatchedPreset()]);
  goBack.Enabled=p.GuideStep>0;skip.Text=NextLabel();
  string hint=stage=="Review"?"Review saved equipment":GearStep()?"Empty slot? Skip it. Only copy equipped gear.":stage=="Passive tree"?"Scan until the connected count matches your tree.":"Verify the totals, then continue or scan again.";
  stepLabel.Text=hint+"\n\n"+string.Join("\n",slots.Where(p.Gear.ContainsKey).Select(k=>k+"    /    "+new Item(p.Gear[k]).Name));
  guideNote.Text="Alt+Tab to switch between Forge and PoE 2. Use Back to correct a slot.\nSave and close pauses setup. Resume it from Guided setup.";
  var bmp=new Bitmap(464,430);
  using(var g=Graphics.FromImage(bmp))using(var small=Px(14,true))using(var body=Px(16))using(var title=Px(22,true)){
   g.Clear(Color.FromArgb(16,25,36));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   Action<string,Font,Color,int,int> txt=(s,f,c,y,h)=>TextRenderer.DrawText(g,s,f,new Rectangle(18,y,428,h),c,TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
   using(var brush=new SolidBrush(teal))g.FillRectangle(brush,0,0,464*(p.GuideStep+1)/total,4);
   txt("FORGE    /    SETUP     "+(p.GuideStep+1)+"  OF  "+total,small,teal,15,22);
   txt(stage=="Weapon"?"One-handed weapon":stage=="2H weapon"?"Two-handed weapon":stage,title,ink,40,34);
   DrawGuideMap(g,small);
   txt(Instructions(),body,ink,169,94);
   txt(ActionText(),title,teal,265,32);
   txt(stage=="Review"?"Back in Forge lets you correct a slot.":(adviceReady?adviceKey.ToString():"Alt+Tab to Forge")+"    /    "+NextLabel(),small,gold,304,24);
   g.DrawLine(Pens.SlateGray,18,338,445,338);
   txt(feedback,body,ink,350,72);
  }

  var old=exampleCard.Image;exampleCard.Image=bmp;if(old!=null)old.Dispose();
  if(!testing){coachGame=IntPtr.Zero;PositionCoach(true);}
 }

 void DrawGuideMap(Graphics g,Font font){
  using(var pen=new Pen(teal,2))using(var muted=new Pen(Color.FromArgb(76,99,125),2))using(var fill=new SolidBrush(Color.FromArgb(25,73,75))){
   Action<string,int,int,int,int,bool> box=(label,x,y,w,h,on)=>{
    if(on)g.FillRectangle(fill,x,y,w,h);
    g.DrawRectangle(on?pen:muted,x,y,w,h);
    TextRenderer.DrawText(g,label,font,new Rectangle(x,y,w,h),on?teal:ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   };
   if(stage=="Passive tree"){
    for(int i=0;i<5;i++){int x=35+78*i;g.DrawLine(pen,x,126,x+78,102);g.DrawEllipse(pen,x-6,120,12,12);if(i!=4)g.DrawLine(pen,x+78,102,x+78,126);}
    box("1",24,104,39,40,true);box("2",186,90,39,40,true);box("3",365,82,39,40,true);
   }else if(stage=="Resistances"){
    int i=0;foreach(var k in new[]{"Fire","Cold","Lightning","Chaos"}){box(k+"     %",19+216*(i%2),80+40*(i/2),207,34,true);i++;}
   }else if(stage=="Review"){
    box("Gear   "+p.Gear.Count,20,90,126,52,p.Gear.Count>0);box(p.Known?"Resists saved":"No totals",159,90,145,52,p.Known);box("Tree   "+p.Passives.Length,317,90,126,52,p.Passives.Length>0);
   }else{
    g.DrawRectangle(muted,20,78,422,78);g.DrawRectangle(muted,294,78,148,78);
    TextRenderer.DrawText(g,"Game",font,new Point(126,105),ink);
    box("Inventory",302,85,132,30,true);box("Equipped",302,119,132,29,true);
   }
  }
 }
 IntPtr coachGame;Point coachPoint;
 void PositionCoach(bool redraw=false){
  if(!guiding||testing||exampleCard.Image==null)return;
  try{
   var w=GetForegroundWindow();
   if(w==IntPtr.Zero||w!=coachGame&&!IsGame(w)){if(coach.Visible)coach.Hide();coachGame=IntPtr.Zero;return;}
   if(busy&&!GearStep())return;
   Rectangle rect;Point pt=Point.Empty;
   if(!GetClientRect(w,out rect)||!ClientToScreen(w,ref pt))return;
   var dest=new Point(pt.X+(stage=="Resistances"?Math.Max(0,rect.Width-484):18),pt.Y+Math.Max(0,Math.Min(64,rect.Height-432)));
   if(!coach.Visible||redraw||coachGame!=w||coachPoint!=dest){
    coach.Present((Bitmap)exampleCard.Image.Clone(),dest);coachGame=w;coachPoint=dest;
   }
  }catch{coach.Hide();coachGame=IntPtr.Zero;}
 }
}


#if VERIFY
partial class Forge {
 static void GuideTests(){
  string original=file;file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
  try{using(var f=new Forge(true)){
   var prior=f.json.Serialize(f.p);f.adviceReady=f.treeKeyOK=f.resKeyOK=true;
   f.OpenGuide();f.character.Text="New character";f.StartGuide();
   if(f.guiding)throw new Exception("Reused profile");
   f.character.Text="Rowan";f.build[3].Checked=true;
   f.guide.Parent=null;f.guide.CreateControl();
   using(var bmp=new Bitmap(1060,730)){f.guide.DrawToBitmap(bmp,f.guide.ClientRectangle);bmp.Save("Welcome.png");}
   f.guide.Parent=f.shell;
   f.StartGuide();
   if(!f.guiding||f.stage!="Weapon"||f.p.Combo!=true||!f.p.GuideTree)throw new Exception("Start");
   f.GuideItem(ParryShield);if(f.stage!="Weapon"||f.p.Gear.Count!=0)throw new Exception("Wrong slot");
   f.GuideItem(Finisher.Replace("Two Hand","One Hand"));f.GuideItem(ParryShield);
   if(f.stage!="Helmet"||f.pending!=null||f.p.Gear.Count!=2)throw new Exception("gear");
   f.exampleCard.Image.Save("Gear-guide.png");
   f.CloseGuide();f.OpenGuide();f.BeginGuide("Rowan");
   if(f.stage!="Helmet"||f.p.Gear.Count!=2)throw new Exception("Resume");
   while(f.p.GuideStep<8)f.AdvanceGuide();
   string ring="Item Class: Rings\nRarity: Rare\nStar\nRing\n--------\n+10 to maximum Life";
   f.GuideItem(ring);f.GuideItem(ring);if(f.stage!="Ring 2")throw new Exception("Ring");
   f.GuideItem(ring);f.GuideItem(Finisher);if(f.stage!="Resistances")throw new Exception("2H");
   f.ApplyScan(new[]{77,-12,23,0},null);f.exampleCard.Image.Save("Resist-guide.png");
   if(f.stage!="Resistances"||!f.p.Known||!f.feedback.Contains("77%"))throw new Exception("Totals");
   f.AdvanceGuide();if(f.stage!="Passive tree")throw new Exception("Tree");
   f.AdvanceGuide();f.AdvanceGuide();
   if(f.guideOpen||f.guiding||f.p.GuideStep!=-1||prior!=f.json.Serialize(f.db["New character"]))throw new Exception("Complete");
   f.OpenGuide();f.build[1].Checked=true;f.character.Text="New player";f.StartGuide();
   if(f.p.Combo!=false||GuideSlots(f.p).Contains("Passive tree")||f.p.Gear.Count!=0||f.p.Rank[0]!="Elemental damage")throw new Exception("Standard");
   f.CloseGuide();f.pop.Dispose();f.coach.Dispose();f.guideTimer.Dispose();
  }}finally{if(System.IO.File.Exists(file))System.IO.File.Delete(file);file=original;}
  Console.WriteLine("Guided setup, gear validation, resume, both rings, totals, completion, profile isolation PASS");
 }
}
#endif
