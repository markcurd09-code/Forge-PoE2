using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;

partial class Support {
 public string name,tier,tags,gate,mask,rule,family;
 public static string[] mapped={"Parry","Bloodied Blade","Blade Conduit","Conduit of the Stormy Seas","Charged Slash","Fireball"};
 public static Dictionary<string,Support> all=new Dictionary<string,Support>();
 static Support(){
  using(var r=new StreamReader(typeof(Support).Assembly.GetManifestResourceStream("supports.tsv"))){
   string line;while((line=r.ReadLine())!=null){
    var t=line.Split('\t');var s=new Support{name=t[0],tier=t[1],tags=t[2],gate=t[3],mask=t[4]};
    s.family=Regex.Replace(s.name,@" (I|II|III|IV|V)$","");
    if(s.family=="Pure Brutality")s.family="Brutality";
    s.rule=s.Rule();all.Add(s.name,s);
   }
  }
  LoadRules();
 }
 string Rule(){
  if(name=="Bleed IV")return "-Bleed";
  switch(family){
   case "Blade Eruption":return "BladeSource";
   case "Heavy Swing":return "+Physical ~AttackSpeed";
   case "Heavy Projectiles":return "+Projectile ~ProjectileSpeed";
   case "Projectile Acceleration":return "+ProjectileSpeed";
   case "Stun":case "Relentless Stun":return "+StunBuildup";
   case "Brink":return "+StunBuildup HeavyStunRestricted";
   case "Deep Cuts":return "+BleedScale";
   case "Swift Affliction":return "+DoT ~Duration";
   case "Prolonged Duration":return "+Duration";
   case "Compressed Duration":return "~Duration";
   case "Heightened Accuracy":return "+Accuracy";
   case "Armour Demolisher":return "+ArmourBreak";
   case "Blinding Potency":return "+Blind";
   case "Life Leech":return "+LifeLeech";
   case "Mana Leech":return "+ManaLeech";
   case "Elemental Confluence":return "+Elemental";
   case "Fire Mastery":case "Cold Mastery":case "Lightning Mastery":case "Chaos Mastery":case "Physical Mastery":case "Minion Mastery":return "+"+family.Split(' ')[0];
   case "Static Shocks":case "Living Lightning":case "Electromagnetism":case "Innervate":return "+LightningPayoff";
   case "Fire Exposure":case "Cold Exposure":case "Lightning Exposure":return "+Exposure";
   case "Cooldown Recovery":return "+Cooldown";
   case "Chain":return "+Chaining";
   case "Fork":return "+Fork";
   case "Pin":return "+Pin";
   case "Rage":return "+Rage";
   case "Surprise Attack":return "+Blind";
   case "Culling Strike":return "+Cull";
   case "Magnified Area":return "+AreaSize";
   case "Persistent Ground":return "+GroundDuration";
   case "Efficiency":return "+Cost";
   case "Elemental Focus":return "+Elemental -Shock -Ignite -Freeze -Chill -Electrocute";
   case "Controlled Destruction":return "+Spell -Crit";
   case "Rapid Attacks":return "+AttackSpeed";
   case "Rapid Casting":return "+CastSpeed";
   case "Shock":case "Shock Conduction":return "+Shock";
   case "Electrocute":return "+Electrocute";
   case "Shattering Parry":return "+ArmourBreak";
   case "Bleed":return "+Bleed";
   case "Poison":return "+Poison";
   case "Ignite":return "+Ignite";
   case "Freeze":return "+Freeze";
   case "Deadly Poison":return "+PoisonScale";
   case "Elemental Armament":case "Elemental Penetration":return "+Elemental";
   case "Concentrated Area":return "+Area";
   case "Brutality":return "+Physical ~Lightning ~Fire ~Cold ~Chaos ~Elemental";
   case "Lightning Attunement":return "+Lightning ~Fire ~Cold";
   case "Fire Attunement":return "+Fire ~Cold ~Lightning";
   case "Cold Attunement":return "+Cold ~Fire ~Lightning";
   case "Chaos Attunement":return "+Chaos";
   default:return "";
  }
 }
 public int Fit(Ability a){
  if(gate=="Disabled"||rule=="x")return -1;
  int i=Array.IndexOf(mapped,a.name);
  if(i>=0)return mask[i]=='1'?1:-1;
  if(gate!=""&&!a.tags.Split(',').Contains(gate)&&a.group!=gate)return -1;
  return 0;
 }
 public override string ToString(){return name+(rule=="!"||rule=="x"?"":"   *");}
 public string Detail(){
  if(note!="")return note+"  /  "+Status+(rule=="!"||rule=="x"||rule=="swap"||rule.StartsWith("n")?"":"  "+rule);
  if(rule=="")return "Unavailable";
  if(rule=="BladeSource")return "Can trigger Buried Blades. Set a nearby count in Blade Transistor for a combat scenario. No assumed uptime.";
  return "Score estimate    "+rule.Replace("~","less ").Replace("-","blocks ").Replace("PoisonScale","Poison scaling").Replace(" +","    +");
 }
 public static string Gem(string packed){return packed.Split('|')[0];}
 public static string Colour(string packed){return packed.Contains("|")?packed.Split('|')[1]:"Unknown";}
 public static string[] Links(Profile p,string id){
  string[] row;
  if(p==null||p.Supports==null||!p.Supports.TryGetValue(id,out row)||row==null)return new string[0];
  return row.Where(t=>t!=null&&all.ContainsKey(Gem(t))).ToArray();
 }
 public static string[] Active(Profile p){
  return (p.Abilities??new string[0]).Where(t=>t!=null&&Ability.all.ContainsKey(t)).Distinct().SelectMany(t=>Links(p,t)).ToArray();
 }
 public static double? Count(Profile p,string k){
  if(!p.SupportsComplete)return null;
  var gems=Active(p);if(gems.Any(t=>Colour(t)=="Unknown"))return null;
  return gems.Count(t=>k.StartsWith("#"+Colour(t)+" "));
 }
 public static bool Matches(string k,string token){
  switch(token){
   case "Projectile":return k.Contains("projectile damage")||k.Contains("damage with projectiles");
   case "ProjectileSpeed":return k.Contains("projectile speed");
   case "StunBuildup":return k.Contains("stun buildup");
   case "BleedScale":return k.Contains("bleed")&&!k.Contains("chance");
   case "LifeLeech":return k.Contains("life leech");
   case "ManaLeech":return k.Contains("mana leech");
   case "DoT":return k.Contains("damage over time");
   case "Chaining":return k.Contains("chain");
   case "Pin":return Regex.IsMatch(k,@"\bpin(?:ned|ning)?\b");
   case "Rage":return Regex.IsMatch(k,@"\brage\b");
   case "LightningPayoff":return k.Contains("lightning");
   case "AreaSize":return k.Contains("area of effect");
   case "GroundDuration":return k.Contains("ground")&&k.Contains("duration");
   case "Cost":return k.Contains("reduced cost")||k.Contains("cost efficiency");
   case "Crit":return k.Contains("crit");
   case "Elemental":if(k.Contains("reduction")||k.Contains("armour"))return false;return k.Contains("elemental")||k.Contains("fire")||k.Contains("cold")||k.Contains("lightning");
   case "AttackSpeed":return k.Contains("attack speed")||k=="physical dps"||k=="elemental dps";
   case "CastSpeed":return k.Contains("cast speed");
   case "ArmourBreak":return k.Contains("armour break")||k.Contains("break armour");
   case "PoisonScale":return k.Contains("poison");
   case "Area":return k.Contains("area damage")||k.Contains("damage in an area");
   case "Spell":return k.Contains("spell damage")||k.Contains("damage with spells")||k.Contains("damage to spells");
   case "Shock":return k.Contains("shock")&&!k.Contains("aftershock");
   default:return Extra(k,token);
  }
 }
}

partial class Skills {
 List<string[]> adjustments=new List<string[]>();
 List<double> shares=new List<double>();
 public string linkSummary="";
 public double SupportFactor(string key){
  if(linkSummary==""||key.IndexOf("resistance",StringComparison.OrdinalIgnoreCase)>=0&&!key.ToLowerInvariant().Contains("minion")&&!key.ToLowerInvariant().Contains("totem")&&!key.ToLowerInvariant().Contains("penetrat"))return 1;
  string k=key.ToLowerInvariant();
  if(k.Contains("resistance")&&!k.Contains("penetrat")&&(k.Contains("minion")||k.Contains("totem"))){
   string needed=k.Contains("minion")?"MinionResistance":"TotemResistance";
   return adjustments.Any(row=>row.Contains("+"+needed))?1.18:1;
  }
  double denom=0,num=0;
  for(int i=0;i<adjustments.Count;i++){
   var family=families[i];
   bool shared=family.Contains("Buff")||family.Contains("Mark")||family.Contains("Aura");
   if(!shared&&(k.Contains("spell")&&!family.Contains("Caster")||k.Contains("attack")&&!family.Contains("WeaponHit")||k.Contains("minion")&&!family.Contains("Minion")))continue;
   if(!shared&&(k.Contains(" dps")||k.Contains("sword")||k.Contains("melee"))&&!family.Contains("WeaponHit"))continue;
   if(adjustments[i].Length==0&&!family.Contains("Caster")&&!family.Contains("WeaponHit")&&!family.Contains("Minion"))continue;
   double f=1;
   foreach(string code in adjustments[i]){
    if(code.Length<2||code=="HeavyStunRestricted"||code=="BladeSource"||!Support.Matches(k,code.Substring(1)))continue;
    f*=code.EndsWith("AmmoSustain")?(code[0]=='?'?.91:.82):code[0]=='-'?0:code[0]=='~'?.75:code[0]=='?'?1.09:code[0]=='^'?1.36:1.18;
   }
   denom+=shares[i];num+=shares[i]*Math.Min(1.6,f);
  }
  return denom==0?1:num/denom;
 }
 public double Weight(string key){return BaseWeight(key)*SupportFactor(key);}
}

partial class Forge {
 void EditSupports(){
  if(rotation.SelectedItem==null){MessageBox.Show(this,"Add an ability and select it in your rotation first.");return;}
  string id=rotation.SelectedItem.ToString();var a=Ability.all[id];
  var draft=Support.Links(p,id).ToList();
  using(var d=new Form{Text="Forge    /    Support gems",BackColor=bg,ForeColor=ink,Font=Px(15),ClientSize=new Size(900,602),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   Action<string,int,int,int,int> label=(t,x,y,w,h)=>d.Controls.Add(new Label{Text=t,Bounds=new Rectangle(x,y,w,h),ForeColor=teal,UseMnemonic=false});
   Action<string,int,int,int,Action> btn=(t,x,y,w,fn)=>{var b=new Button{Text=t,Bounds=new Rectangle(x,y,w,37),BackColor=panel,FlatStyle=FlatStyle.Flat};d.Controls.Add(b);b.Click+=(o,e)=>Safe(fn);};
   bool mapped=Support.mapped.Contains(a.name);
   label("SUPPORT GEMS    /    "+id,20,14,855,28);
   label(mapped?"Filtered by the PoE2DB support list for this skill. Confirm actual sockets in game.":"Approximate tag filter only. Select gems you have verified in game.",20,45,865,25);
   var query=new TextBox{Bounds=new Rectangle(20,81,405,32),BackColor=panel,ForeColor=ink};d.Controls.Add(query);
   var list=new ListBox{Bounds=new Rectangle(20,122,405,252),IntegralHeight=false};StyleList(list);d.Controls.Add(list);
   var linked=new ListBox{Bounds=new Rectangle(455,122,425,160),IntegralHeight=false};StyleList(linked);d.Controls.Add(linked);
   label("SOCKETED    /    select a gem to remove it",455,82,420,32);
   var tone=new ComboBox{Bounds=new Rectangle(455,295,143,32),DropDownStyle=ComboBoxStyle.DropDownList};tone.Items.AddRange(new[]{"Unknown","Red","Green","Blue"});tone.SelectedIndex=0;d.Controls.Add(tone);
   var details=new TextBox{Bounds=new Rectangle(20,390,860,82),BackColor=panel,ForeColor=ink,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical};d.Controls.Add(details);
   var complete=new CheckBox{Bounds=new Rectangle(20,479,862,30),Text="All socketed supports and colours are entered for this profile. Use for colour passives.",Checked=p.SupportsComplete};d.Controls.Add(complete);
   label("* estimated rule. ? conditional. Choose mode and click Add / update, then Save supports.",20,512,860,26);
   var total=new Label{Bounds=new Rectangle(20,556,432,30),ForeColor=teal};d.Controls.Add(total);
   var mode=new ComboBox{Bounds=new Rectangle(692,339,182,32),DropDownStyle=ComboBoxStyle.DropDownList};
   mode.Items.AddRange(new[]{"Estimate","On","Off"});mode.SelectedIndex=0;d.Controls.Add(mode);
   label("? condition when adding",455,342,230,35);
   Action refresh=()=>{linked.Items.Clear();foreach(var t in draft)linked.Items.Add(Support.Gem(t)+"   /   "+Support.Colour(t)+(Support.all[Support.Gem(t)].rule.Contains("?")?"   /   "+Support.Mode(t):""));};
   Action filter=()=>{
    list.BeginUpdate();list.Items.Clear();
    foreach(var g in Support.all.Values.Where(g=>g.Fit(a)>=0&&(g.name+" "+g.tags).IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).OrderBy(g=>g.name))list.Items.Add(g);
    list.EndUpdate();if(list.Items.Count>0)list.SelectedIndex=0;else details.Text="No matching supports for this skill.";
    total.Text=list.Items.Count+" results    /    "+Support.all.Count+" in catalogue";
   };
   Action add=()=>{
    var g=list.SelectedItem as Support;if(g==null)return;
    if(draft.Any(t=>Support.Gem(t)==g.name)){draft.RemoveAll(t=>Support.Gem(t)==g.name);}
    else if(draft.Count>=GemInfo.Capacity(p,id)){details.Text="No free support socket. Check the confirmed skill gem or remove a support.";return;}
    else if(draft.Any(t=>Support.all[Support.Gem(t)].family==g.family)){details.Text="Remove the other tier of this support first.";return;}
    if(g.tags.Contains("Lineage")&&(p.Abilities??new string[0]).Any(n=>n!=id&&Support.Links(p,n).Any(t=>Support.Gem(t)==g.name))){details.Text="This Lineage support is already linked to another ability.";return;}
    draft.Add(g.name+"|"+tone.Text+(g.rule.Contains("?")&&mode.SelectedIndex>0?"|"+mode.Text.ToLowerInvariant():""));mode.SelectedIndex=0;refresh();complete.Checked=false;tone.SelectedIndex=0;
   };
   query.TextChanged+=(o,e)=>filter();
   list.SelectedIndexChanged+=(o,e)=>{var g=list.SelectedItem as Support;if(g!=null)details.Text=g.name+"    /    Tier "+g.tier+"   "+g.tags+"\r\n"+g.Detail();};
   linked.SelectedIndexChanged+=(o,e)=>{if(linked.SelectedIndex>=0){string t=draft[linked.SelectedIndex];tone.SelectedItem=Support.Colour(t);mode.SelectedItem=Support.Mode(t);list.SelectedItem=Support.all[Support.Gem(t)];var g=Support.all[Support.Gem(t)];details.Text=g.name+"\r\n"+g.Detail();}};
   mode.SelectedIndexChanged+=(o,e)=>{if(linked.SelectedIndex>=0&&list.SelectedItem==Support.all[Support.Gem(draft[linked.SelectedIndex])])details.Text=list.SelectedItem.ToString()+"   /   "+mode.Text+"   /   Click Add to update before saving.\r\n"+((Support)list.SelectedItem).Detail();};
   list.DoubleClick+=(o,e)=>add();
   btn("Add / update",608,290,143,add);
   btn("Remove",761,290,119,()=>{if(linked.SelectedIndex>=0){draft.RemoveAt(linked.SelectedIndex);refresh();complete.Checked=false;}});
   
   btn("Cancel",462,546,145,()=>d.Close());
   btn("Save supports",621,546,259,()=>{
    if(draft.Count>GemInfo.Capacity(p,id)){details.Text="More links than confirmed sockets. Remove excess supports.";return;}
    var before=new BuildState(p);
    var next=new Dictionary<string,string[]>(p.Supports??new Dictionary<string,string[]>());
    next[id]=draft.ToArray();
    if(complete.Checked&&p.Abilities.SelectMany(n=>next.ContainsKey(n)?next[n]:new string[0]).Any(t=>Support.Colour(t)=="Unknown")){details.Text="Some supports have unknown colours. Recolour them or leave the confirmation unticked.";return;}
    p.Supports=next;p.SupportsComplete=complete.Checked;
    ApplyBuild(before);ShowSkills();rotation.SelectedItem=id;d.Close();
   });
   filter();refresh();d.ShowDialog(this);
  }
 }
}

#if VERIFY
partial class Forge {
 static void CheckLinks(){
  ProbeSupports();
  var p=new Profile{Known=true,ChaosKnown=true,Passives=new int[0]};new Skills(new[]{"Charged Slash"}).Apply(p);
  var a=Skills.Of(p).list[0];
  if(Support.all.Keys.Any(k=>k.Contains("?"))||Support.all.Count!=641||Support.all["Blade Eruption"].Fit(a)!=1||Support.all["Blade Eruption"].Fit(Ability.all["Blade Conduit"])!=-1)throw new Exception("Support list");
  int[] counts={270,284,238,294,304,228};
  for(int i=0;i<6;i++)if(Support.all.Values.Count(g=>g.mask[i]=='1')!=counts[i])throw new Exception("Support coverage");
  string raw="Item Class: Rings\nRarity: Rare\nTrial\nGold Ring\n--------\n";
  p.Gear["Ring 1"]=raw+"+14 to maximum Life";
  var candidate=new Item(raw+"+14 to maximum Life\n20% increased Attack Speed");
  Func<string> value=()=>Item.Compare(p,candidate,"Ring 1").Split('\n').First(t=>t.Contains("Weighted change"));
  string start=value();double route=new Plan(p,5,false,true,true).Score(97);
  var before=new BuildState(p);
  p.Supports=new Dictionary<string,string[]>{{"Charged Slash",new[]{"Rapid Attacks II|Green","Blade Eruption|Red"}}};
  if(!Skills.Of(p).Has("BladeSource")||Scenario.index[49770].Evaluate(p)!=null)throw new Exception("Blade count");
  var after=value();
  if(start==after||new Plan(p,5,false,true,true).Score(97)<=route)throw new Exception("Gem scoring "+start+" / "+after+" / "+route);
  if(Scenario.index[5332].Evaluate(p)!=null)throw new Exception("Partial colours");
  p.SupportsComplete=true;
  if(Scenario.index[5332].Input(p,0)!=1||Scenario.index[5332].Input(p,1)!=1||Scenario.index[5332].Input(p,2)!=0)throw new Exception("Colours");
  var j=new System.Web.Script.Serialization.JavaScriptSerializer();
  var restored=j.Deserialize<Profile>(j.Serialize(p));
  if(Support.Active(restored).Length!=2||!restored.SupportsComplete)throw new Exception("Save support links");
  before.Restore(p);
  if(value()!=start||Support.Active(p).Length!=0)throw new Exception("Support undo");
  p.Supports["Charged Slash"]=new[]{"Elemental Focus|Blue"};
  if(Skills.Of(p).Weight("Shock chance")!=0||Skills.Of(p).Has("Shock"))throw new Exception("Elemental Focus");
  p.Abilities=new[]{"Fireball"};
  if(Skills.Of(p).linkSummary!=""||Support.Active(p).Length>0)throw new Exception("Orphan");
  p.Abilities=new[]{"Fireball","Charged Slash"};
  if(Skills.Of(p).SupportFactor("Fire Spell damage")!=1)throw new Exception("Cross skill leakage");
  var report=new List<string>{"Support\tTier\tTags\tHandling\tInteraction\t"+string.Join("\t",Support.mapped)};
  foreach(var g in Support.all.Values)report.Add(g.name+"\t"+g.tier+"\t"+g.tags+"\t"+(g.Status)+"\t"+g.Detail()+"\t"+string.Join("\t",g.mask.Select(v=>v=='1'?"Listed":"-")));
  File.WriteAllLines("Forge-Supports.tsv",report,System.Text.Encoding.UTF8);
  Console.WriteLine("Support links PASS "+Support.all.Values.Count(g=>g.Status!="Disabled"&&g.rule!="!")+" modelled. "+start+" -> "+after);
 }
}
#endif
