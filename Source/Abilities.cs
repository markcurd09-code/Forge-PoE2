using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Ability {
 public string name,group,tags,traits,conversion,id;
 public static readonly Dictionary<string,Ability> all=new Dictionary<string,Ability>();
 public static string[] combo={"Charged Slash","Bloodied Blade","Blade Conduit","Conduit of the Stormy Seas","Parry"};
 static Ability(){
  using(var r=new StreamReader(typeof(Ability).Assembly.GetManifestResourceStream("abilities.tsv"))){
   string l;while((l=r.ReadLine())!=null){
    var f=l.Split('\t');var a=new Ability{name=f[0],group=f[1],tags=f[2],traits=f[3],conversion=f[4]};
    a.id=a.name;if(all.ContainsKey(a.id))a.id+=" ["+a.group+" "+(a.tags.Contains("Sword")?"Sword":"variant")+"]";
    all.Add(a.id,a);
   }
  }
 }
 public override string ToString(){return id+"    /    "+group;}
 public string Describe(){return id+"   /   "+group+"\n"+(tags+(traits==""?"":","+traits)).Replace(",",", ")+(conversion=="-"?"":"\nPhysical conversion by stage   "+conversion.Replace(" ","% ").Replace("/"," / "));}
}
partial class Skills{
 public static readonly int[][] starts={new[]{59779,59915},new[]{4739,44871},new[]{10364,52980},new[]{56651,13828},new[]{3936,38646},new[]{50084,13855}};
 public static readonly string[] zones={"South   /   Duelist, Mercenary","North   /   Witch, Sorceress","North-east   /   Monk, Shadow","South-east   /   Ranger, Huntress","South-west   /   Warrior, Marauder","North-west   /   Druid, Templar"};
 public static int Zone(Profile q){return q.StartZone>=0&&q.StartZone<starts.Length?q.StartZone:0;}
 public Ability[] list;
 readonly List<HashSet<string>> families=new List<HashSet<string>>();
 public bool Together(params string[] tags){return families.Any(row=>tags.All(row.Contains));}
 Dictionary<string,double> power=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
 public double W(string key){double v;return power.TryGetValue(key,out v)?v:0;}
 public bool Has(string k){return W(k)>0;}
 public static Skills Of(Profile p){return p.Abilities==null||!p.Abilities.Any(n=>n!=null&&Ability.all.ContainsKey(n))?null:new Skills(p.Abilities,p);}
 public bool Conduit{get{return Ability.combo.All(n=>list.Any(a=>a.name==n))&&list[0].name=="Charged Slash";}}
 public Skills(string[] names,Profile profile=null){
  list=names.Where(n=>n!=null&&Ability.all.ContainsKey(n)).Distinct().Select(n=>Ability.all[n]).ToArray();
  for(int i=0;i<list.Length;i++){
   var a=list[i];var tags=new HashSet<string>((a.tags+","+a.traits+","+a.group.Replace('/',',')).Split(','));
   bool helper=tags.Contains("Buff")||tags.Contains("Curse")||tags.Contains("Mark")||a.name=="Parry"||a.name=="Raise Shield";
   double weight=(i==0?2:1)*(helper?.45:1);
   if(a.name=="Blood of the Arena")tags.Add("Recovery");
   if(tags.Contains("Minion")&&!tags.Contains("Attack")&&!tags.Contains("Spell"))tags.Add("MinionOnly");
   if(tags.Contains("Attack")&&a.conversion!="-"&&!tags.Contains("Physical"))tags.Add("Converted");
   if(a.conversion!="-")foreach(string type in a.conversion.Split('/'))tags.Add(type.Split(' ')[1]);
   if(tags.Contains("Attack")&&!new[]{"Lightning","Fire","Cold","Chaos"}.Any(tags.Contains))tags.Add("Physical");
   if(tags.Contains("Bow")||tags.Contains("Crossbow"))tags.Add("Projectile");
   if(tags.Contains("Attack")&&tags.Contains("Sword"))tags.Add("SwordAttack");
   if(a.name=="Conduit")tags.Add("Trap");
   if(a.name=="Conduit of the Stormy Seas")tags.Add("Stormy");
   if(a.name=="Bloodied Blade")tags.Add("Bleed");
   string description;
   var codes=Support.Codes(profile,a,tags,out description);
   if(description!="")linkSummary+="\n"+a.id+"   /   "+description;
   adjustments.Add(codes);shares.Add(weight);
   foreach(var code in codes){
    if(code=="BladeSource")tags.Add("BladeSource");
    if(code=="+LightningPayoff")tags.Add("Lightning");
    if(code=="+Area"||code=="?Area")tags.Add("AoE");
    if((code.StartsWith("+")||code.StartsWith("?")||code.StartsWith("^"))&&new[]{"DoT","Impale","Daze","Remnant","Maim","Knockback","Glory","Physical","Fire","Cold","Lightning","Chaos","Bleed","Poison","Shock","Ignite","Electrocute","Freeze","ArmourBreak","Chaining","Fork","Pin","Rage","Cull","Exposure","Blind"}.Contains(code.Substring(1)))tags.Add(code.Substring(1));
   }
   foreach(var code in codes.Where(c=>c.StartsWith("-")))tags.Remove(code.Substring(1));
   bool hybrid=new[]{"Unearth","Abyssal Pact","Dark Pact","Skyfall"}.Contains(a.name);
   if(a.name=="Dark Pact"||a.name=="Abyssal Pact")tags.Remove("Minion");
   bool pet=tags.Contains("Minion")&&!tags.Contains("Attack")&&!hybrid;
   if(!tags.Contains("Trigger")&&!helper){
    if(tags.Contains("Spell")&&!pet)tags.Add("ManualCast");
    if(tags.Contains("Attack"))tags.Add("ManualAttack");
   }
   if(!pet&&!helper&&(tags.Contains("Attack")||tags.Contains("Spell"))){
    bool physical=tags.Contains("Physical")||tags.Contains("Attack")&&(a.conversion=="-"||a.conversion.Split('/').Any(t=>!t.StartsWith("100 ")));
    if(physical)tags.Add(tags.Contains("Attack")?"PhysAttackHit":"PhysSpellHit");
    foreach(var element in new[]{"Fire","Cold","Lightning","Physical","Chaos"})if(tags.Contains(element))power[(tags.Contains("Spell")?"Cast:":"Hit:")+element]=weight;
   }
   foreach(string k in tags){
    if(k==""||pet&&new[]{"Fire","Cold","Lightning","Chaos","Physical","Projectile","Melee","Spell","Shock","Ignite","Poison","Bleed","Freeze"}.Contains(k))continue;
    power[k]=W(k)+weight;
   }
   var family=new HashSet<string>(tags,StringComparer.OrdinalIgnoreCase);
   if(tags.Contains("Attack")&&(!helper||tags.Contains("Blocking")))family.Add("WeaponHit");
   if(tags.Contains("Spell")&&!helper&&!pet)family.Add("Caster");
   families.Add(family);
   if(tags.Contains("Attack")&&(!helper||tags.Contains("Blocking")))power["WeaponHit"]=W("WeaponHit")+weight;
   if(tags.Contains("Spell")&&!helper&&!pet)power["Caster"]=W("Caster")+weight;
  }
 }
 public string[] Top(){
  if(!Has("Caster")&&!Has("WeaponHit")&&Has("Minion"))return new[]{"Minion damage","Survivability",Has("Persistent")?"Spirit":"Maximum life"};
  if(Conduit&&list[0].name=="Charged Slash"&&!adjustments.Any(row=>row.Any(x=>x.StartsWith("+")||x.StartsWith("-"))))return Priorities.Default();
  if(!Has("Caster")&&!Has("WeaponHit")&&!Has("Minion")&&!Has("Blocking"))return new[]{"Survivability","Recovery and leech","Resistance balance"};
  var scores=new Dictionary<string,double>();
  Action<string,double> put=(s,v)=>{if(v>0)scores[s]=v*SupportFactor(s);};
  put("Minion damage",W("Minion")*1.6);put("Spell damage",W("Caster")*1.25);
  put("Attack speed",W("ManualAttack")*.7);put("Cast speed",W("ManualCast")*.6);
  put("Physical damage",W("Physical")*.86);put("Lightning damage",W("Lightning")*1.18);
  put("Cold damage",W("Cold")*1.18);put("Fire damage",W("Fire")*1.18);put("Chaos damage",W("Chaos")*1.18);
  put("Block",W("Blocking")*1.5);put("Bleeding",W("Bleed"));put("Poison",W("Poison")*1.3);
  put("Projectile damage",W("Projectile")*.8);put("Trap damage",W("Trap")*1.4);
  put("Overall damage",.01);put("Maximum life",.009);
  var names=scores.OrderByDescending(k=>k.Value).Select(k=>k.Key).ToArray();
  return new[]{names[0],"Survivability",names[1]};
 }
 public void Apply(Profile q){
  q.Abilities=list.Select(x=>x.id).ToArray();q.Combo=Conduit;q.Focus="Top 3";q.Rank=Top();q.Share=new[]{50,30,20};
  q.Style=!Conduit&&Has("WeaponHit")&&(Has("Fire")||Has("Cold")||Has("Lightning"))?"Mixed hits":"Physical";
 }
 public string Aim(){
  var tips=new List<string>();
  if(Has("WeaponHit"))tips.Add(Has("ManualAttack")?"weapon base damage and attack speed":"weapon hit damage");
  if(Has("DoT"))tips.Add("damage over time");
  if(Has("Totem"))tips.Add("totem damage");
  if(Has("Persistent")&&!Has("Minion"))tips.Add("check Spirit costs");
  if(Has("Converted"))tips.Add("physical base for conversion");
  if(Has("Caster"))tips.Add("spell levels and spell damage");
  if(Has("Minion"))tips.Add("minion levels and minion damage"+(Has("Persistent")?", check Spirit":""));
  if(Has("Blocking"))tips.Add("block chance");
  if(Has("Trap"))tips.Add("trap damage");
  if(Has("Bleed"))tips.Add("bleed magnitude");
  if(Has("Poison"))tips.Add("poison magnitude");
  if(Has("Shock"))tips.Add("shock magnitude");
  if(Has("Projectile")&&!Has("MinionOnly"))tips.Add("projectile damage");
  if(tips.Count==0)tips.Add("verify utility and resource costs");
  return string.Join(", ",tips)+".";
 }
 public string Summary(){return "Main   /   "+list[0].id+"   +   "+(list.Length-1)+" other skills\nLook for "+Aim()+linkSummary;}
 public double Eligible(Item item,string k){
  double total=item.Get(k);
  if(k=="Life on spell hit")return Has("Caster")?total:0;
  if(k=="ES on attack hit")return Has("WeaponHit")?total:0;
  if(k=="Life on hit"||k=="Mana on hit"){
   if(!Has("WeaponHit"))return Has("Caster")?total-item.Get("Restricted "+k):0;
  }
  if(k=="Life leech %"||k=="Mana leech %"){
   if(!Has("PhysAttackHit"))return Has("PhysSpellHit")?total-item.Get("Restricted "+k):0;
  }
  if(k=="Life on kill"||k=="Mana on kill")if(!Has("WeaponHit")&&!Has("Caster"))return 0;
  return total;
 }
 public double BaseWeight(string key){
  string k=key.ToLowerInvariant();
  bool attack=Has("WeaponHit"),spell=Has("Caster"),pet=Has("Minion");
  if((k.Contains("damage with one handed")||k.Contains("damage with two handed"))&&!attack)return 0;
  if(k.Contains("damage over time"))return Has("DoT")||Has("Bleed")||Has("Poison")||Has("Ignite")?1.2:0;
  if(k.Contains("area damage")&&!Has("AoE"))return 0;
  if(k.Contains("crossbow")&&!Has("Crossbow")||k.Contains("bow")&&!k.Contains("crossbow")&&!Has("Bow")||k.Contains("dagger")&&!Has("Dagger & Trap")||k.Contains("spear")&&!Has("Spear")||k.Contains("mace")&&!Has("Mace")||k.Contains("quartersta")&&!Has("Quarterstaff"))return 0;
  if(k.Contains("grenade")&&!Has("Grenade")||k.Contains("slam")&&!Has("Slam")||k.Contains("warcry")&&!Has("Warcry")||k.Contains("curse")&&!Has("Curse")||k.Contains("shapeshift")&&!Has("Shapeshift"))return 0;
  if(k.Contains("minion")||k.Contains("companion"))return pet?1.4:0;
  if(k.Contains("attack and cast speed"))return Has("ManualCast")||Has("ManualAttack")?1:0;
  if(k.Contains("cast speed")&&!Has("ManualCast")||k.Contains("attack speed")&&!Has("ManualAttack"))return 0;
  if(k.Contains("attack")&&!attack)return 0;
  if(k.Contains("spell")||k.Contains("cast speed")){
   if(!spell)return 0;
   foreach(var el in new[]{"fire","cold","lightning","chaos","physical"})if(k.Contains(el)&&!Has("Cast:"+el))return k.Contains("adds " )?.25:0;
   return 1.35;
  }
  if(k.Contains("trap"))return Has("Trap")?1.35:0;
  if(k.Contains("totem"))return Has("Totem")?1.3:0;
  if(k.Contains("projectile")&&!Has("Projectile")||k.Contains("melee")&&!Has("Melee"))return 0;
  if(k.Contains("sword")&&!Has("SwordAttack")||k.Contains("parr")&&!Has("Parry"))return 0;
  if(k.Contains("bleed"))return Has("Bleed")?1.5:0;
  if(k.Contains("poison"))return Has("Poison")?1.5:0;
  if(k.Contains("shock"))return Has("Shock")||Has("Lightning")?1.25:0;
  if(k.Contains("ignite"))return Has("Ignite")||Has("Fire")?1.1:0;
  if(k.Contains("freeze"))return Has("Freeze")||Has("Cold")?1.15:0;
  bool local=k.EndsWith(" dps")||k.StartsWith("added ")||k.Contains("attack")||k.Contains("accuracy")||k=="base crit %"||k.Contains("melee")||k.Contains("sword")||k.Contains("reload");
  if(local&&!attack)return 0;
  if(!attack&&!spell&&pet&&!k.Contains("all skill"))return 0;
  if(k.Contains("physical")&&local&&Has("Converted"))return 1.25;
  if(k.Contains("physical")&&!local&&Has("Converted")&&!Has("Physical"))return .15;
  foreach(string el in new[]{"lightning","cold","fire","chaos","physical"})
   if(k.Contains(el))return Has(el)?1+Math.Min(.55,W(el)*.22):local?.28:0;
  if(k.Contains("elemental")||k=="other dps")return Has("Fire")||Has("Cold")||Has("Lightning")?1.15:local?.3:0;
  if(k.Contains("projectile"))return 1.35;
  return 1;
 }
 public bool Estimate(string line,out int cat,out double value,out bool conditional){
  cat=0;value=0;conditional=false;
  var specific=Regex.Match(line,@"(?i)^(\d+)% increased (Guard gained|Effect of Consecrated Ground you create)$");
  if(specific.Success&&SupportFactor(line)>1){
   cat=1;conditional=true;value=int.Parse(specific.Groups[1].Value)*.12;return true;
  }
  var m=Regex.Match(line,@"(?i)^\+?(\d+)(?:% increased | to (?:the )?level of (?:all )?)(.+)$");
  if(m.Success){
   string key=m.Groups[2].Value.ToLowerInvariant();
   if(Regex.IsMatch(key,@"^(?:(?:fire|lightning|cold|chaos|physical|elemental) )?(?:spell|minion|projectile|trap|totem|bow|crossbow|grenade|spear|mace|dagger|sword|curse|warcry|shapeshift|companion|slam|lightning|cold|fire|chaos|physical|area) (?:skills|damage)$|^cast speed$|^damage over time$")){
    value=int.Parse(m.Groups[1].Value)*(key.EndsWith("skills")?16:key=="cast speed"?2.4:.6);return true;
   }
  }
  m=Regex.Match(line,@"(?i)^Minions (?:deal|have) (\d+)% increased (Damage|Attack Speed|Cast Speed|maximum Life|Attack and Cast Speed)$");
  if(m.Success){
   if(!Has("Minion"))return true;
   if(m.Groups[2].Value.ToLowerInvariant()=="maximum life")cat=2;
   value=int.Parse(m.Groups[1].Value)*.55;return true;}
  m=Regex.Match(line,@"(?i)^Adds (\d+) to (\d+) (Physical|Lightning|Fire|Cold|Chaos) Damage to Spells$");
  if(m.Success){value=(int.Parse(m.Groups[1].Value)+int.Parse(m.Groups[2].Value))*.65;return true;}
  return false;
 }
}

partial class Forge{
 Panel skillsPage;ListBox book,rotation;TextBox searchSkill,skillPreview;ComboBox family,sector;
 Label skillInfo,bookCount;bool picking,fromPrefs;BuildState originalBuild;
 void MakeSkills(){
  skillsPage=new Panel{Bounds=shell.ClientRectangle,BackColor=bg};shell.Controls.Add(skillsPage);skillsPage.Hide();host=skillsPage;
  Caption("Abilities and support gems",22,12,610,18).ForeColor=teal;
  ActionBtn("Support gems",655,14,220,EditSupports);
  ActionBtn("Done",895,14,142,CloseSkills,true);
  Caption("FIND AN ABILITY",22,76,205);Caption("SOURCE",272,76,215);
  searchSkill=Place(new TextBox{Font=Px(17)},22,103,236,30);
  family=Box(new[]{"All sources"}.Concat(Ability.all.Values.SelectMany(x=>x.group.Split('/')).Distinct().OrderBy(x=>x)).ToArray(),272,102,222);
  book=Place(new ListBox{IntegralHeight=false,BorderStyle=BorderStyle.None,Font=Px(15)},22,146,472,298);StyleList(book);
  bookCount=Caption("",22,451,470);skillInfo=Caption("",22,485,473,14);skillInfo.ForeColor=ink;skillInfo.Height=117;skillInfo.Font=Px(15);
  ActionBtn("Add selected",22,608,204,AddAbility,true);
  Btn("Use Conduit rotation",236,608,258,()=>ChangeSkills(Ability.combo));
  Caption("YOUR ROTATION    /    Main skill counts twice",520,75,509);
  rotation=Place(new ListBox{IntegralHeight=false,BorderStyle=BorderStyle.None,Font=Px(15)},520,104,517,143);StyleList(rotation);
  Btn("Make main",520,255,153,()=>{if(rotation.SelectedIndex>=0)ChangeSkills(new[]{rotation.SelectedItem.ToString()}.Concat(p.Abilities).Distinct());});
  Btn("Remove",685,255,133,()=>{if(rotation.SelectedIndex>=0)ChangeSkills(p.Abilities.Where(x=>x!=rotation.SelectedItem.ToString()));});
  Btn("Auto priorities",830,255,207,()=>ChangeSkills(p.Abilities??new string[0]));
  Caption("PASSIVE TREE START",520,305,519);
  sector=Box(Skills.zones,520,334,516);
  skillPreview=Place(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Font=Px(15),BorderStyle=BorderStyle.None},520,380,517,264);
  Btn("Undo changes",22,670,204,()=>{var before=new BuildState(p);originalBuild.Restore(p);ApplyBuild(before);ShowSkills();});
  var note=Caption("Select an ability in your rotation to edit its support gems.\nAuto priorities recalculates your top three stats. Saved paths stay fixed.",238,661,795,13);note.Height=60;note.ForeColor=muted;note.Font=Px(14);
  book.SelectedIndexChanged+=(o,e)=>{var a=book.SelectedItem as Ability;skillInfo.Text=a==null?"No matching skills.":a.Describe();};
  searchSkill.TextChanged+=(o,e)=>FilterSkills();family.SelectedIndexChanged+=(o,e)=>FilterSkills();
  book.DoubleClick+=(o,e)=>Safe(AddAbility);
  sector.SelectedIndexChanged+=(o,e)=>{if(picking)return;var old=new BuildState(p);p.SwitchZone(sector.SelectedIndex);ApplyBuild(old);ShowSkills();};
  host=itemsPage;
 }
 void FilterSkills(){
  var words=searchSkill.Text.Trim().ToLowerInvariant().Split(' ');
  book.BeginUpdate();book.Items.Clear();
  foreach(var a in Ability.all.Values.Where(x=>!x.name.Contains("[DNT]")).OrderBy(a=>a.id)){
   if(family.SelectedIndex>0&&!a.group.Split('/').Contains(family.Text))continue;
   string s=(a+" "+a.tags+" "+a.traits).ToLowerInvariant();
   if(words.All(w=>s.Contains(w)))book.Items.Add(a);
  }
  if(book.Items.Count>0)book.SelectedIndex=0;else skillInfo.Text="No matching skills.";
  book.EndUpdate();bookCount.Text=book.Items.Count+" of "+Ability.all.Values.Count(x=>!x.name.Contains("[DNT]"))+" entries     /     Double-click to add";
 }
 void OpenSkills(bool prefsOrigin){
  if(busy)return;
  generation++;CancelOffer();hide.Stop();pop.Hide();
  fromPrefs=prefsOrigin;originalBuild=new BuildState(p);
  skillsPage.Show();skillsPage.BringToFront();searchSkill.Clear();family.SelectedIndex=0;FilterSkills();ShowSkills();searchSkill.Focus();
 }
 void CloseSkills(){
  skillsPage.Hide();
  if(fromPrefs)LoadBuild();else Tab(false);
  LiveBuild(true);
 }
 void AddAbility(){
  var a=book.SelectedItem as Ability;if(a==null)return;
  var current=p.Abilities??new string[0];
  if(current.Contains(a.id)){rotation.SelectedItem=a.id;return;}
  ChangeSkills(current.Concat(new[]{a.id}));
 }
 void ChangeSkills(IEnumerable<string> ids){
  var before=new BuildState(p);var set=new Skills(ids.ToArray(),p);
  if(!(p.Abilities??new string[0]).OrderBy(x=>x).SequenceEqual(set.list.Select(t=>t.id).OrderBy(x=>x)))p.SupportsComplete=false;
  if(set.list.Length>0)set.Apply(p);
  else {p.Abilities=new string[0];p.Combo=false;p.Focus="Balanced";p.Style="Physical";}
  ApplyBuild(before);ShowSkills();
 }
 void ShowSkills(){
  picking=true;sector.SelectedIndex=Skills.Zone(p);picking=false;
  var model=Skills.Of(p);
  rotation.Items.Clear();
  if(model!=null)rotation.Items.AddRange(model.list.Select(a=>a.id).ToArray());
  if(rotation.Items.Count>0)rotation.SelectedIndex=0;
  var plan=new Plan(p,Plan.Limit,false,p.PathFresh());
  var route=plan.routes.FirstOrDefault();
  string steps=route==null?"No matching route.":string.Join("\n",route.ids.Take(3).Select((n,i)=>(i+1)+". "+Plan.Step(route,n)+"   #"+n));
  string last=Latest();
  string msg=(model==null?"Select your main skill, then add the rest.":model.Summary())+"\n"+Priorities.Summary(p)+"\n\n"+(last==""?"Check an item with F8 to compare.":string.Join("\n",last.Split('\n').Take(6)))+"\n\n"+(plan.fresh?"Fresh":"Current")+" route preview   /   "+(p.LockedNext!=null||p.LockedFresh!=null?"lock preserved":"suggested")+"\n"+steps;
  skillPreview.Text=msg.Replace("\n",Environment.NewLine);skillPreview.SelectionStart=0;
 }
}


#if VERIFY
partial class Forge {
 static void TestAbilities(){
  string old=file;file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
  try{
   if(Ability.all.Count!=564||Ability.all.Values.Select(a=>a.name).Distinct().Count()!=558)throw new Exception("Catalogue size");
   foreach(string name in Ability.combo)if(new Skills(Ability.combo.Where(x=>x!=name).ToArray()).Conduit)throw new Exception("Missing skill "+name);
   foreach(string name in new[]{"Unearth","Dark Pact","Abyssal Pact"}){
    var hybrid=new Skills(new[]{name});
    if(hybrid.Weight("Spell Damage")==0||hybrid.Weight(name=="Dark Pact"?"Chaos Damage":"Physical Damage")==0)throw new Exception(name);
   }
   if(new Skills(new[]{"Arohongui's Bloodmoon"}).Weight("Cast Speed")!=0)throw new Exception("trigger speed");
   var isolated=new Profile{Passives=new[]{1755},StartZone=1};
   if(Effects.Active(isolated).count!=0)throw new Exception("Stale south passives");
   isolated.StartZone=0;
   if(new Effects(isolated.Passives).SpellFactor("Adds 2 to 5 Fire Damage to Spells")<=1)throw new Exception("Spell passive");
   if(Node.all.Any(n=>string.IsNullOrWhiteSpace(n.name)||!Plan.info.ContainsKey(n.id)||n.name!=Plan.info[n.id][1]||n.links.Contains(n.id)))throw new Exception("Missing node");
   var seed=new Profile{Known=true,ChaosKnown=true};
   string raw="Item Class: Rings\nRarity: Rare\nGold Star\nGold Ring\n--------\n";
   seed.Gear["Ring 1"]=raw+"+20 to maximum Life";
   var attackOnly=new Item(raw+"50% increased Elemental Damage with Attacks");
   if(attackOnly.Get("Attack elemental %")!=50||attackOnly.Get("Elemental %")!=0||new Skills(new[]{"Fireball"}).Weight("Attack elemental %")!=0)throw new Exception("Attack-only");
   if(new Item(raw+"Gain 4 Life on Hit with Spells").Get("Life on spell hit")!=4)throw new Exception("Spell hit alias");
   var restricted=new Item(raw+"Gain 4 Life per Enemy Hit with Spells\nGain 3 Energy Shield per Enemy Hit with Attacks");
   foreach(string name in new[]{"Fireball","Skeletal Sniper","Bloodied Blade"}){
    var model=new Skills(new[]{name});
    if(model.Eligible(restricted,"Life on spell hit")!=(name=="Fireball"?4:0)||model.Eligible(restricted,"ES on attack hit")!=(name=="Bloodied Blade"?3:0))throw new Exception("Restricted hit "+name);
   }
   var healing=new Item(raw+"Gain 3 Life per Enemy Hit with Attacks\nLeeches 6% of Physical Damage as Mana");
   foreach(string name in new[]{"Fireball","Skeletal Sniper","Bloodied Blade"}){
    var model=new Skills(new[]{name});bool ok=name=="Bloodied Blade";
    if(model.Eligible(healing,"Life on hit")!=(ok?3:0)||model.Eligible(healing,"Mana leech %")!=(ok?6:0))throw new Exception("Recovery "+name);
    int cat;double val;bool cond;
    if(!model.Estimate("Minions have 50% increased maximum Life",out cat,out val,out cond)||(name=="Skeletal Sniper"?cat!=2||val<=0:val!=0))throw new Exception("Pet survival "+name);
   }
   var candidate=new Item(raw+"20% increased Spell Damage\n20% increased Fire Damage\n12% increased Cast Speed\nMinions deal 10% increased Damage\nAdds 1 to 5 Lightning Damage to Attacks");
   var audit=new List<string>{"Ability\tSource\tTags\tInferred cues\tPhysical conversion variants\tFirst 50%\tSecond 30%\tThird 20%\tSample start\tFirst three sample nodes\tAdvice"};
   foreach(var skill in Ability.all.Values){
    var info=new Skills(new[]{skill.id});info.Apply(seed);
    if(Environment.GetEnvironmentVariable("FORGE_AUDIT")=="1"){
     seed.StartZone=info.Has("Sword")?0:info.Has("Caster")||info.Has("Minion")?1:info.Has("Dagger & Trap")||info.Has("Quarterstaff")?2:info.Has("Bow")||info.Has("Spear")?3:info.Has("Mace")?4:info.Has("Primal")?5:0;
     var route=new Plan(seed,3,false,true).routes.FirstOrDefault();
     string steps=route==null?"No route":string.Join(" / ",route.ids.Select(i=>Plan.Step(route,i)+" #"+i));
     audit.Add(string.Join("\t",skill.id,skill.group,skill.tags,skill.traits,skill.conversion,seed.Rank[0],seed.Rank[1],seed.Rank[2],Skills.zones[seed.StartZone],steps,info.Aim()));
    }
    if(seed.Rank.Distinct().Count()!=3||seed.Rank.Any(k=>!Priorities.names.Contains(k))||skill.tags==""||!Report(seed,false).Contains(skill.id)||Item.Compare(seed,candidate,"Ring 1").Contains("NaN"))throw new Exception(skill.id);
   }
   if(audit.Count>1)File.WriteAllLines("Ability-coverage.tsv",audit,System.Text.Encoding.UTF8);
   using(var f=new Forge(true)){
    f.writeTest=true;var q=f.p;q.Gear=seed.Gear;q.LastCandidate=candidate.Raw;
    f.OpenSkills(false);f.searchSkill.Text="Charged Slash";if(f.book.Items.Count<1)throw new Exception("Search");
    f.ChangeSkills(Ability.combo);if(!q.Combo.Value||!f.skillPreview.Text.Contains("Charged Slash"))throw new Exception("Rotation");
    f.searchSkill.Text="conduit";f.book.SelectedIndex=2;
    f.skillsPage.Parent=null;f.skillsPage.CreateControl();
    using(var bmp=new Bitmap(1060,730)){
     f.skillsPage.DrawToBitmap(bmp,f.skillsPage.ClientRectangle);
     using(var g=Graphics.FromImage(bmp)){
      var c=f.family;
      f.DrawRow(c,new DrawItemEventArgs(g,c.Font,new Rectangle(c.Left,c.Top,c.Width-18,c.Height),0,DrawItemState.None),c.Text);
      c=f.sector;f.DrawRow(c,new DrawItemEventArgs(g,c.Font,new Rectangle(c.Left,c.Top,c.Width-18,c.Height),0,DrawItemState.None),c.Text);
     }
     bmp.Save("Ability-picker.png");}
    f.skillsPage.Parent=f.shell;
    var names=new[]{"Fireball","Skeletal Sniper","Lightning Arrow","Charged Slash","Parry","Raise Zombie"};
    for(int i=0;i<Skills.starts.Length;i++){
     q.StartZone=i;new Skills(new[]{names[i]}).Apply(q);
     var plan=new Plan(q,123,false,true);
     if(!plan.routes.Any())throw new Exception("No route "+i);
     var used=new HashSet<int>();
     foreach(int id in plan.routes[0].ids){
      if(!Skills.starts[i].Contains(id)&&!Plan.edges[id].Any(used.Contains)||!used.Add(id))throw new Exception("Disconnected route");
     }
     Console.WriteLine("Sector "+i+"  "+used.Count+" steps");
    }
    q.StartZone=1;
    f.ChangeSkills(new[]{"Fireball"});string fire=f.Latest();var caster=new Plan(q,10,false,true).routes[0].ids;
    if(!q.Rank.Contains("Spell damage")||q.Combo==true||!fire.Contains("Cast Speed"))throw new Exception("Spell");
    f.ChangeSkills(new[]{"Skeletal Sniper"});
    if(q.Rank[0]!="Minion damage"||q.Rank[2]!="Spirit"||f.Latest()==fire||new Plan(q,10,false,true).routes[0].ids.SequenceEqual(caster))throw new Exception("Minion");
    var saved=f.json.Deserialize<Dictionary<string,Profile>>(File.ReadAllText(file))["New character"];
    if(saved.Abilities.Single()!="Skeletal Sniper"||saved.StartZone!=1)throw new Exception("Persistence");
    f.CloseSkills();f.pop.Dispose();f.coach.Dispose();
   }
  }finally{if(File.Exists(file))File.Delete(file);file=old;}
  Console.WriteLine("564 skill profiles, spell, minion, rotation, saved choices and six starts PASS");
 }
}
#endif
