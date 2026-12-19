using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;
class Priorities {
 public static readonly string[] names={"Overall damage","Survivability","Lightning damage","Elemental damage","Physical damage","Attack speed","Critical hits","Maximum life","Armour","Evasion","Block","Resistance balance","Recovery and leech","Bleeding","Energy shield","Accuracy","Spell damage","Cold damage","Fire damage","Chaos damage","Minion damage","Projectile damage","Trap damage","Cast speed","Poison","Spirit"};
 public static string[] Default(){return names.Take(3).ToArray();}
 public static bool Ranked(Profile p){return p.Focus=="Top 3"||p.Focus=="Single stat";}
 public static string Summary(Profile p){
  if(!Ranked(p))return p.Focus;
  return p.Focus=="Single stat"?p.Single:string.Join(" / ",p.Rank.Select((t,i)=>t+" "+p.Share[i]+"%"));
 }
 public static bool Resistance(string k){return k=="Fire"||k=="Cold"||k=="Lightning"||k=="Chaos";}
 public static double Match(string stat,string key,int group,bool combo){
  string k=key.ToLowerInvariant();
  bool resist=Resistance(key)||k.Contains("resistance");
  bool lightning=k.Contains("lightning")||k.Contains("shock")||k.Contains("electrocut");
  bool converted=combo&&(k=="physical dps"||k=="added physical");
  switch(stat){
   case "Spirit":return k=="spirit"?1:0;
   case "Cast speed":return k.Contains("cast speed")?1:0;
   case "Spell damage":return group==0&&k.Contains("spell")?1:0;
   case "Cold damage":case "Fire damage":case "Chaos damage":case "Trap damage":case "Projectile damage":case "Minion damage":case "Poison":
    return group==0&&k.Contains(stat.Split(' ')[0].ToLowerInvariant())?1:0;
   case "Overall damage":return group==0?1:0;
   case "Survivability":return group==1?1:0;
   case "Lightning damage":return group!=0?0:lightning?1:converted?.75:combo&&k!="added elemental"&&k.Contains("elemental")?.7:0;
   case "Elemental damage":return group!=0||k.Contains("chaos")?0:converted?.75:lightning||k.Contains("fire")||k.Contains("cold")||k.Contains("elemental")||k=="other dps"?1:0;
   case "Physical damage":return group==0&&k.Contains("physical")?(converted?.25:1):0;
   case "Attack speed":return k.Contains("attack speed")||k.Contains("skill speed")?1:0;
   case "Critical hits":return group==0&&k.Contains("crit")?1:0;
   case "Maximum life":return k=="life"||k=="life %"||k.Contains("maximum life")&&!k.Contains("regenerate")?1:0;
   case "Armour":return group==1&&k.Contains("armour")?1:0;
   case "Evasion":return group==1&&k.Contains("evasion")?1:0;
   case "Block":return group==1&&k.Contains("block")?1:0;
   case "Resistance balance":return resist?1:0;
   case "Recovery and leech":return Regex.IsMatch(k,"regen|leech|life on|recovery|recoup|life per|life cost on kill")?1:0;
   case "Bleeding":return k.Contains("bleed")?1:0;
   case "Energy shield":return k.Contains("energy shield")?1:0;
   case "Accuracy":return k.Contains("accuracy")?1:0;
  }
  return 0;
 }
 public static double Scale(Profile p,string k,int group){
  if(!Ranked(p))return group==2?1:p.Focus=="Damage"?(group==0?1.65:.35):p.Focus=="Defence"?(group==0?.55:1.45):1;
  double share=0;
  for(int i=0;i<(p.Focus=="Single stat"?1:3);i++)share+=Match(p.Focus=="Single stat"?p.Single:p.Rank[i],k,group,p.Combo==true)*(p.Focus=="Single stat"?1:p.Share[i]/100.0);
  return .6+1.8*share;
 }
 public static double Defence(Profile p,string key,bool two){
  if(p.Combo!=true)return 1;
  string k=key.ToLowerInvariant();
  if(k.Contains("block"))return two?.15:1.22;
  if(k.Contains("armour"))return 1.16;
  if(k.Contains("evasion"))return .85;
  if(k.Contains("energy shield"))return .55;
  if(k.Contains("life on hit")||k.Contains("life leech"))return 1.18;
  if(k.Contains("life on kill"))return .65;
  if(k=="life"||k.Contains("maximum life")||k.Contains("life regen"))return 1.15;
  return 1;
 }
 public static double Balance(double before,double change){
  double a=Math.Max(0,75-before),b=Math.Max(0,75-before-change);
  return (a-b)*(1+Math.Min(2,(a+b)/150.0));
 }
 public static double Current(Profile p,string key,bool two){
  if(!p.Known||key=="Chaos"&&!p.ChaosKnown)return double.NaN;
  double r=key=="Chaos"?p.Chaos:p.Res[Array.IndexOf(Item.Elements,key)];
  if(!two)return r;
  foreach(var slot in new[]{"Weapon","Shield","2H weapon"}){
   if(!p.Gear.ContainsKey(slot)||!p.Gear[slot].Contains("Item Class:"))return double.NaN;
   var it=new Item(p.Gear[slot]);if(it.Blocked||it.UncertainRes)return double.NaN;
   r+=(slot=="2H weapon"?1:-1)*it.Get(key);
  }
  return r;
 }
 public double damage,tank,ele,bolt;
 public void Count(string k,int group,double pts,bool combo){
  if(group==0){damage+=pts;ele+=pts*Match("Elemental damage",k,group,combo);bolt+=pts*Match("Lightning damage",k,group,combo);}
  if(group==1)tank+=pts;
 }
 public static string Number(double v){return Math.Abs(v)<.005?"0":v.ToString("+0.##;-0.##;0");}
 static string Indicator(double v,string label){return (Math.Abs(v)<.005?"— ":v>0?"▲ ":"▼ ")+label+" "+Number(v);}
 public string Bar(){return Indicator(damage,"Damage")+"   |   "+Indicator(tank,"Survival")+"\n"+Indicator(ele,"Elemental")+"   |   "+Indicator(bolt,"Lightning");}
}
partial class Forge{
 Panel prefs;
 Button prefsTab,applyPrefs;
 ComboBox[] chooseStat=new ComboBox[3];
 NumericUpDown[] shares=new NumericUpDown[3];
 ComboBox strategy,buildChoice,weaponChoice;
 CheckBox useCombo;
 Label totalLabel,buildTitle;
 TextBox impactBox;
 Label statHeader,weightHeader;Label[] units=new Label[3];
 bool editing,selectingPreset,writeTest=false;
 BuildState entry;
 class BuildState {
  Dictionary<string,string[]> links;bool complete;
  public string[] skills;public int zone;public string focus,style,single;public bool combo;public string[] rank;public int[] share;
  public BuildState(Profile q){
   links=q.Supports;complete=q.SupportsComplete;skills=q.Abilities;zone=q.StartZone;focus=q.Focus;style=q.Style;single=q.Single;combo=q.Combo==true;
   rank=q.Rank.ToArray();share=q.Share.ToArray();
  }
  public void Restore(Profile q){
   q.Supports=links;q.SupportsComplete=complete;q.Abilities=skills;q.SwitchZone(zone);q.Focus=focus;q.Style=style;q.Single=single;q.Combo=combo;q.Rank=rank.ToArray();q.Share=share.ToArray();
  }
 }
 void BuildPrefs(){
  host=prefs;
  buildTitle=Caption("EDIT BUILD",22,12,490,15);buildTitle.ForeColor=teal;
  Caption("BUILD PRESET",22,60,475);
  buildChoice=Box(builds.Concat(new[]{"Custom"}).ToArray(),22,88,463);
  Caption("WEAPON SCORING",22,135,210);
  weaponChoice=Box(new[]{"Physical","Mixed hits"},22,161,215);
  useCombo=new CheckBox();ActionBtn("Choose abilities",251,157,234,()=>OpenSkills(true),true);
  Caption("PRIORITY MODE",22,211,220);
  strategy=Box(new[]{"Top 3","Single stat","Balanced","Damage","Defence"},22,237,463);
  statHeader=Caption("STAT",22,284,290);weightHeader=Caption("WEIGHT",367,284,110);
  for(int i=0;i<3;i++){
   int y=312+45*i;
   chooseStat[i]=Box(Priorities.names,22,y,328);shares[i]=Place(new NumericUpDown{Minimum=1,Maximum=98},367,y,84,29);
   units[i]=Caption("%",460,y+2,25);
   int row=i;
   chooseStat[i].SelectedIndexChanged+=(o,e)=>EditRow(row,false);shares[i].ValueChanged+=(o,e)=>EditRow(row,true);
  }
  totalLabel=Caption("",22,450,470,13);totalLabel.Height=53;
  Btn("Boss damage",22,508,148,()=>SetDraft("Top 3",new[]{"Overall damage","Lightning damage","Critical hits"},new[]{50,30,20}));
  Btn("Tank",180,508,131,()=>SetDraft("Top 3",new[]{"Survivability","Maximum life","Block"},new[]{50,30,20}));
  Btn("Glass cannon",321,508,164,()=>SetDraft("Top 3",new[]{"Overall damage","Attack speed","Critical hits"},new[]{60,25,15}));
  Btn("Undo build edits",22,559,213,UndoBuild);
  applyPrefs=ActionBtn("Done",246,559,239,()=>Tab(false),true);
  Caption("LIVE BUILD PREVIEW",519,16,501,14).ForeColor=teal;
  impactBox=Place(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,Font=Px(15)},519,63,518,531);impactBox.BackColor=surface;
  strategy.SelectedIndexChanged+=(o,e)=>{if(!editing)SetDraft(strategy.Text,p.Rank,p.Share);};
  buildChoice.SelectedIndexChanged+=(o,e)=>{
   int i=buildChoice.SelectedIndex;if(editing||i<0)return;
   if(i>=builds.Length){status.Text="Select your own mode, weapon type and priorities below.";return;}
   selectingPreset=true;editing=true;useCombo.Checked=i==3;weaponChoice.SelectedIndex=i==1?1:0;
   SetDraft("Top 3",priorities[i].Select(k=>Priorities.names[k]).ToArray(),new[]{50,30,20});
  };
  useCombo.CheckedChanged+=(o,e)=>ValidateDraft();weaponChoice.SelectedIndexChanged+=(o,e)=>ValidateDraft();
  host=itemsPage;
 }
 void OpenPrefs(){
  Tab(false);itemsPage.Hide();prefs.Show();gearTab.BackColor=bg;gearTab.ForeColor=muted;gearTab.FlatAppearance.BorderColor=Color.FromArgb(53,70,88);
  prefsTab.BackColor=Color.FromArgb(28,70,73);prefsTab.ForeColor=teal;prefsTab.FlatAppearance.BorderColor=teal;
  entry=new BuildState(p);LoadBuild();
 }
 int MatchedPreset(){
  if(p.Focus=="Top 3"&&p.Share.SequenceEqual(new[]{50,30,20}))
   for(int i=0;i<builds.Length;i++)if(p.Combo==(i==3)&&p.Style==(i==1?"Mixed hits":"Physical")&&p.Rank.SequenceEqual(priorities[i].Select(k=>Priorities.names[k])))return i;
  return builds.Length;
 }
 void LoadBuild(){
  buildTitle.Text="Edit build    /    "+profiles.Text;
  editing=true;useCombo.Checked=p.Combo==true;weaponChoice.SelectedItem=p.Style;
  buildChoice.SelectedIndex=MatchedPreset();SetDraft(p.Focus,p.Rank,p.Share,false);
  LiveBuild(false);
 }
 void SetDraft(string modeName,string[] picks,int[] vals,bool commit=true){
  editing=true;strategy.SelectedItem=modeName;
  for(int i=0;i<3;i++){chooseStat[i].SelectedItem=picks[i];shares[i].Value=vals[i];}
  if(modeName=="Single stat")chooseStat[0].SelectedItem=p.Single;
  editing=false;ValidateDraft(commit);
 }
 void EditRow(int row,bool weight){
  if(editing)return;
  if(strategy.Text=="Top 3"){
   editing=true;
   try{
    if(weight){
     int keep=row==0?1:0,other=3-keep-row;
     int left=100-(int)shares[row].Value;
     shares[keep].Value=Math.Min(left-1,(int)shares[keep].Value);
     shares[other].Value=left-shares[keep].Value;
    }else for(int j=0;j<3;j++)if(j!=row&&chooseStat[j].Text==chooseStat[row].Text)chooseStat[j].SelectedItem=p.Rank[row];
   }finally{editing=false;}
  }
  ValidateDraft();
 }
 void ValidateDraft(bool commit=true){
  if(editing)return;
  bool three=strategy.Text=="Top 3",single=strategy.Text=="Single stat";
  int sum=shares.Sum(x=>(int)x.Value);
  bool distinct=chooseStat.Select(c=>c.Text).Distinct().Count()==3;
  weaponChoice.Enabled=!useCombo.Checked;
  statHeader.Visible=three||single;weightHeader.Visible=three;
  for(int i=0;i<3;i++){units[i].Visible=shares[i].Visible=shares[i].Enabled=three;chooseStat[i].Visible=chooseStat[i].Enabled=three||single&&i==0;}
  applyPrefs.Enabled=!three||sum==100&&distinct;
  totalLabel.ForeColor=applyPrefs.Enabled?teal:Color.Salmon;
  totalLabel.Text=applyPrefs.Enabled?(three?"Saved automatically. Weights add up to 100%.":single?"Saved automatically. Your chosen stat takes priority.":"Saved automatically. "+strategy.Text+" mode sets the weights."):!distinct?"Choose three different stats. Preview shows last valid build.":sum+"% total   /   Reach 100% to update the saved build.";
  if(!applyPrefs.Enabled){status.Text="Incomplete edits. Your last valid settings are still in use.";return;}
  if(!commit)return;
  var before=new BuildState(p);if(selectingPreset){p.SupportsComplete=false;p.Abilities=useCombo.Checked?Ability.combo.ToArray():null;selectingPreset=false;}p.Combo=useCombo.Checked;p.Style=weaponChoice.Text;p.Focus=strategy.Text;
  if(single)p.Single=chooseStat[0].Text;
  if(three){p.Rank=chooseStat.Select(c=>c.Text).ToArray();p.Share=shares.Select(x=>(int)x.Value).ToArray();}
  ApplyBuild(before);
 }
 void UndoBuild(){
  var before=new BuildState(p);entry.Restore(p);ApplyBuild(before);LoadBuild();
 }
 void ApplyBuild(BuildState before){
  try{if(!testing||writeTest)Save();}
  catch(Exception ex){before.Restore(p);LoadBuild();status.Text="Could not save build. "+ex.Message;return;}
  CancelOffer();generation++;hide.Stop();pop.Hide();editingPath=false;
  loading=editing=true;
  try{comboBox.Checked=p.Combo==true;style.Enabled=p.Combo!=true;style.SelectedItem=p.Style;focus.SelectedItem=p.Focus;buildChoice.SelectedIndex=MatchedPreset();}
  finally{loading=editing=false;}
  LiveBuild(true);
 }
 string Latest(){
  if(string.IsNullOrEmpty(p.LastCandidate))return "";
  var n=new Item(p.LastCandidate);string target=n.Target(p);
  if(!p.Gear.ContainsKey(target))return "No saved item in "+target+".";
  if(CleanCopy(n.Raw)==CleanCopy(p.Gear[target]))return n.Name+" is equipped in "+target+". Check another item.";
  return Item.Compare(p,n,target);
 }
 void LiveBuild(bool publish){
  if(guiding||p==null)return;
  try{
   string latest=Latest();
   string last=latest.Length==0?"Check an item with "+key.Text+" to see it change here.":string.Join("\n",latest.Split('\n').Take(6));
   string paths="No connected class scan.";
   if(p.Passives.Length>0||Skills.Of(p)!=null){
    var model=new Plan(p,Plan.Limit,false,p.PathFresh());
    paths=model.routes.Count==0?"No further connected steps.":string.Join("\n",model.routes[0].ids.Take(3).Select((id,i)=>(i+1)+".  "+Plan.Step(model.routes[0],id)+"   #"+id));
   }
   string lockText=(p.LockedNext!=null||p.LockedFresh!=null)?"Locked routes preserved. Use Recalculate in Passive routes to replace it.\n":"";
   string report=Report(p,false);
   string info=(Skills.Of(p)==null?"":Skills.Of(p).Summary()+"\n\n")+"LATEST ITEM   /   "+p.Focus+"\n"+last+"\n\nPASSIVES   /   Next steps\n"+lockText+paths+"\n\n"+report;
   impactBox.Text=info.Replace("\n",Environment.NewLine);impactBox.SelectionStart=0;
   if(publish){
    history.ClearSelected();
    ShowText("LIVE   /   "+Priorities.Summary(p)+"\n\n"+(latest.Length==0?"":latest+"\n\n")+Report(p,true));
    status.Text="Updated    /    "+Priorities.Summary(p)+(lockText.Length>0?"    /    Route lock kept":"");
   }
  }catch(Exception ex){impactBox.Text="Preview unavailable. "+ex.Message;status.Text=impactBox.Text;}
 }
}
partial class Forge{
 static void TestPriorities(){
  var q=new Profile{Rank=Priorities.Default(),Share=new[]{50,30,20},Focus="Top 3",Combo=true,Known=true,ChaosKnown=true,Res=new[]{80,-10,60}};
  string ring="Item Class: Rings\nRarity: Rare\nCheck\nGold Ring\n--------\n";
  q.Gear["Ring 1"]=ring+"+10% to Fire Resistance\n+30 to maximum Life";
  var cand=new Item(ring+"Adds 1 to 10 Lightning Damage to Attacks");
  string r=Item.Compare(q,cand,"Ring 1");
  if(!r.Contains("CAP LOST   Fire   80% → 70%   (-10 pts)")||!r.Contains("▲ Damage")||!r.Contains("▼ Survival")||!r.Contains("▲ Lightning")||!r.StartsWith("REVIEW"))throw new Exception(r);
  if(Priorities.Balance(-10,10)<=Priorities.Balance(50,10)||Priorities.Balance(80,-5)!=0||Priorities.Balance(80,-6)>=0)throw new Exception("Resistance curve");
  q.Focus="Single stat";q.Single="Overall damage";q.Res[0]=85;
  string d=Item.Compare(q,cand,"Ring 1");
  q.Single="Survivability";string h=Item.Compare(q,cand,"Ring 1");
  if(!d.StartsWith("LIKELY UPGRADE")||!h.StartsWith("LIKELY DOWNGRADE")||!d.Split('\n').Skip(1).Take(2).SequenceEqual(h.Split('\n').Skip(1).Take(2)))throw new Exception(d+"\n"+h);
  q.Gear["Weapon"]="Item Class: One Hand Swords\nRarity: Rare\nTest\nSword\n--------\n+10% to Fire Resistance";
  q.Gear["Shield"]=ParryShield;q.Gear["2H weapon"]=Finisher;
  if(!Item.Compare(q,cand,"Ring 1").Contains("CAP LOST   Fire II est."))throw new Exception("Set II cap");
  q.Known=false;if(Item.Compare(q,cand,"Ring 1").Contains("CAP LOST"))throw new Exception("Inactive totals");
  q.Passives=Node.initial;q.Single="Lightning damage";var lightning=new Plan(q,5,true);
  q.Single="Armour";var armour=new Plan(q,5,true);
  if(armour.routes[0].ids.SequenceEqual(lightning.routes[0].ids))throw new Exception("Planner priorities");
  var serializer=new System.Web.Script.Serialization.JavaScriptSerializer();
  var saved=serializer.Deserialize<Profile>(serializer.Serialize(q));
  if(saved.Single!="Armour"||saved.Share.Sum()!=100||saved.Rank[2]!="Lightning damage")throw new Exception("Save");
  using(var f=new Forge(true)){
   f.OpenPrefs();f.strategy.SelectedItem="Top 3";f.shares[0].Value=60;if(!f.applyPrefs.Enabled||f.p.Share.Sum()!=100||f.p.Share[0]!=60)throw new Exception("Rebalance");
   f.shares[0].Value=50;f.chooseStat[1].SelectedIndex=0;if(!f.applyPrefs.Enabled||f.p.Rank.Distinct().Count()!=3)throw new Exception("Duplicate");
   f.strategy.SelectedItem="Single stat";if(!f.applyPrefs.Enabled||f.chooseStat[1].Enabled)throw new Exception("Single");
   f.pop.Dispose();
  }
  Console.WriteLine("Build priorities, independent indicators, cap loss in both sets and passive preferences PASS");
 }
}

#if VERIFY
partial class Forge{
 static void TestBuildChanges(){
  var old=file;file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
  try{using(var f=new Forge(true)){
   f.writeTest=true;var q=f.p;
   q.Gear["Shield"]=Sample(0);q.LastCandidate=Sample(1);
   q.Res=new[]{80,30,-4};q.Known=true;q.Passives=Node.initial.ToArray();
   q.LockedNext=new Plan(q,123,false).routes.First().ids;
   var original=f.json.Serialize(q);f.OpenPrefs();
   f.buildChoice.SelectedIndex=2;
   if(q.Combo!=false||q.Rank[0]!="Survivability"||!f.impactBox.Text.Contains("Locked routes preserved"))throw new Exception("Switch preset");
   string scored=f.Latest();f.buildChoice.SelectedIndex=1;
   if(f.Latest()==scored||q.Style!="Mixed hits"||!f.impactBox.Text.Contains("added elemental damage"))throw new Exception("Live gear");
   f.shares[0].Value=98;f.shares[2].Value=45;
   if(q.Share.Sum()!=100||q.Share.Min()<1||q.Share[2]!=45)throw new Exception("Boundary");
   f.strategy.SelectedItem="Single stat";f.chooseStat[0].SelectedItem="Block";
   var copy=f.json.Deserialize<Dictionary<string,Profile>>(System.IO.File.ReadAllText(file))["New character"];
   if(copy.Single!="Block"||copy.Focus!="Single stat"||copy.LastCandidate!=Sample(1)||!copy.Known||copy.Res[2]!=-4||!copy.LockedNext.SequenceEqual(q.LockedNext))throw new Exception("Build persistence");
   f.UndoBuild();if(original!=f.json.Serialize(q))throw new Exception("Build restore");
   f.prefs.Parent=null;f.prefs.CreateControl();
   using(var bmp=new Bitmap(1060,608)){
    f.prefs.DrawToBitmap(bmp,f.prefs.ClientRectangle);
    // WM_PRINT does not ask the parent to draw the selected field of a native combo.
    using(var g=Graphics.FromImage(bmp))foreach(var c in f.prefs.Controls.OfType<ComboBox>()){
     var r=new Rectangle(c.Left,c.Top,c.Width-18,c.Height);f.DrawRow(c,new DrawItemEventArgs(g,c.Font,r,c.SelectedIndex,DrawItemState.None),c.Text);
    }
    bmp.Save("Build-editor.png");
   }
   f.prefs.Parent=f.shell;f.pop.Dispose();
  }}finally{if(System.IO.File.Exists(file))System.IO.File.Delete(file);file=old;}
  Console.WriteLine("Live comparisons, build switch, lock, weight balance, persistence and undo PASS");
 }
}
#endif
