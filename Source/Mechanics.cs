using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Globalization;
using System.Text.RegularExpressions;

class Mechanic {
 public int id,line;
 public string text,kind,gate,values,field,condition;
 public double rate,amount;
 public string Key {get{return id+"/"+line;}}
 public static Mechanic[] all;
 public static Dictionary<int,Mechanic[]> byNode;
 static Mechanic(){
  var data=new List<Mechanic>();
  using(var sr=new StreamReader(typeof(Mechanic).Assembly.GetManifestResourceStream("mechanics.tsv"))){
   string s;while((s=sr.ReadLine())!=null){
    var f=s.Split('\t');
    data.Add(new Mechanic{id=int.Parse(f[0]),line=int.Parse(f[1]),text=f[2],kind=f[3],rate=double.Parse(f[4],CultureInfo.InvariantCulture),gate=f[5],values=f[6],field=f[7],condition=f[8],amount=f[6]=="-"?0:double.Parse(f[6].Split(',')[0].TrimEnd('%'),CultureInfo.InvariantCulture)});
   }
  }
  all=data.ToArray();byNode=all.GroupBy(x=>x.id).ToDictionary(g=>g.Key,g=>g.ToArray());
 }
 public double Fraction(Profile p){
  if(condition=="")return 1;
  double n;return p!=null&&p.Uptime!=null&&p.Uptime.TryGetValue(Key,out n)?Math.Max(0,Math.Min(1,n/100)):0;
 }
 public bool Enabled(Profile p,Skills skills){
  if(gate=="")return true;
  if(skills!=null&&gate.Contains("&")&&!gate.Contains("Equipped")&&gate!="Chaos&Curse")return skills.Together(gate.Split('&'));
  return gate.Split('/').Any(alt=>alt.Split('&').All(tag=>{
   string raw;
   if(tag=="ShieldEquipped")return p.Gear.TryGetValue("Shield",out raw)&&Regex.IsMatch(raw,@"(?im)^Item Class: (?:Shields?|Targes?|Bucklers?)\s*$")&&!new Item(raw,raw.Contains("Item Class:")?null:"Shield").Blocked;
   if(tag=="TwoEquipped")return p.Gear.TryGetValue("2H weapon",out raw)&&Item.TwoHand(raw)&&!new Item(raw).Blocked;
   if(tag=="HelmetArmour"||tag=="HelmetEvasion"){
    if(!p.Gear.TryGetValue("Helmet",out raw))return false;
    var helm=new Item(raw,"Helmet");double delta=helm.Get("Armour")-helm.Get("Evasion Rating");
    return !helm.Blocked&&(tag=="HelmetArmour"?delta>0:delta<0);
   }
   if(tag=="OneMelee"||tag=="TwoMelee"){
    return p.Gear.TryGetValue(tag=="OneMelee"?"Weapon":"2H weapon",out raw)&&Regex.IsMatch(raw,@"(?im)^Item Class: (?:One[- ]Hand(?:ed)? |Two[- ]Hand(?:ed)? )?(?:Maces?|Swords?|Axes?|Flails?|Daggers?|Spears?|Quartersta(?:ff|ves))\s*$")&&!raw.Contains("cannot use this item");
   }
   if(tag=="Quiver"||tag=="Focus")return p.Gear.TryGetValue("Shield",out raw)&&Regex.IsMatch(raw,@"(?im)^Item Class: "+(tag=="Quiver"?"Quivers?":"Foc(?:us|i)")+@"\s*$");
   if(tag=="DualEquipped")return Fraction(p)>0&&!p.Gear.ContainsKey("Shield");
   if(tag=="Thorns")return p.Gear.Values.Any(v=>Regex.IsMatch(v,@"(?i)\bthorns\b"));
   if(tag=="Dagger"||tag=="Axe"||tag=="Flail"){
    return (skills==null||skills.Has("WeaponHit"))&&p.Gear.Any(v=>(v.Key=="Weapon"||v.Key=="2H weapon")&&Regex.IsMatch(v.Value,@"(?im)^Item Class: (?:One[- ]Hand(?:ed)? |Two[- ]Hand(?:ed)? )?"+tag+@"s?\s*$")&&!v.Value.Contains("cannot use this item"));
   }
   if(skills==null)return p.Combo==true&&new[]{"WeaponHit","ManualAttack","Lightning","Bleed","Shock","Sword","AoE","Parry","Melee","Projectile"}.Contains(tag);
   return skills.Has(tag);
  }));
 }
 public bool Rated(Profile p){return p.NodeRatings!=null&&p.NodeRatings.ContainsKey(Key);}
 public double Magnitude(Profile p){
  if(kind=="ShieldScaling"){
   string raw;if(p==null||!p.Gear.TryGetValue("Shield",out raw)||!Enabled(p,Skills.Of(p)))return 0;
   var sh=new Item(raw);
   return amount*Math.Floor((sh.Get("Armour")+sh.Get("Evasion Rating"))/double.Parse(values.Split(',')[1],CultureInfo.InvariantCulture));
  }
  if(text.Contains("per Hazard Triggered")&&values.Contains(","))return double.Parse(values.Split(',').Last().TrimEnd('%'),CultureInfo.InvariantCulture);
  if(field=="AccuracyPerInt")return 1;
  return Math.Abs(amount);
 }
 public double Points(Profile p,Skills skills){
  if(Rated(p))return p.NodeRatings[Key];
  if(kind=="Calculation")return Scenario.index[id].Score(p,skills);
  if(kind=="Linked")return 0;
  
  if(kind=="Equipment"){var fx=EquipmentEffect.Find(this);return fx.Value(p)*fx.unit;}
  if(rate==0||!Enabled(p,skills))return 0;
  if(kind=="Immunity"||kind=="Feature")return (kind=="Immunity"?8:6)*Fraction(p);
  if(text.StartsWith("Adds ")&&values.Contains(","))return (amount+double.Parse(values.Split(',')[1],CultureInfo.InvariantCulture))*.5;
  if(kind=="Damage"&&skills!=null){
   if(text.Contains("Elemental Damage with Attacks")&&!skills.Has("Fire")&&!skills.Has("Cold")&&!skills.Has("Lightning"))return 0;
   if(text.Contains("Attack")&&!skills.Has("WeaponHit")&&!text.StartsWith("Minions")&&!text.StartsWith("Companions"))return 0;
   if(text.Contains("Spell Damage")&&!skills.Has("Caster"))return 0;
  }
  return Magnitude(p)*rate*Fraction(p)*(field.StartsWith("-")?-1:1);
 }
 public string Status(Profile p,Skills skills){
  if(kind=="Calculation"||kind=="Linked")return (Rated(p)?"Manual points "+Points(p,skills)+" / ":"")+(kind=="Linked"?"Included in node calculation. ":"")+Scenario.index[id].Describe(p,skills);
  if(kind=="Equipment"){
   var fx=EquipmentEffect.Find(this);
   return (fx.slot.Split('/').Any(p.Gear.ContainsKey)?fx.stat+" +"+EquipmentEffect.Number(fx.Value(p)):"Save "+fx.slot)+" / "+(Rated(p)?"Manual ":"Base ")+Points(p,skills).ToString("0.##");
  }
  if(Rated(p))return "Manual "+Points(p,skills).ToString("0.##");
  if(kind=="Trade-off")return "Trade-off / avoided";if(rate==0)return kind+" / review";
  if(condition!=""&&Fraction(p)==0)return "Set uptime";
  if(kind=="Resistance")return "Cap-aware";
  return Points(p,skills)==0?"Inactive":"Base "+Points(p,skills).ToString("0.##");
 }
 public string Assigned(Profile profile){
  string v;return profile!=null&&profile.GearRules!=null&&profile.GearRules.TryGetValue(Key,out v)?v:"";
 }
 public string Field(){
  if(field!="")return field;
  var s=text.ToLowerInvariant();
  if(s.EndsWith("increased elemental damage with attacks"))return "AttackElemental";
  if(s.EndsWith("increased attack area damage"))return "AttackAreaDamage";
  if(s.EndsWith("increased spell area damage"))return "SpellAreaDamage";
  if(s.EndsWith("increased skill speed"))return "SkillSpeed";
  if(s.EndsWith("increased amount of life leeched"))return "LifeLeech";
  if(s.EndsWith("increased amount of mana leeched"))return "ManaLeech";
  if(s.EndsWith("increased armour, evasion and energy shield from equipped shield"))return "ShieldDefence";
  if(s.EndsWith("increased armour and evasion rating"))return "Armour/Evasion";
  if(s.EndsWith("increased armour and energy shield"))return "Armour/ES";
  if(s.EndsWith("increased evasion rating and energy shield"))return "Evasion/ES";
  if(s.EndsWith("increased armour, evasion and energy shield"))return "Armour/Evasion/ES";
  if(s.EndsWith("increased crossbow reload speed"))return "CrossbowSpeed";
  if(s.EndsWith("increased attack speed with bows"))return "BowSpeed";
  
  
  if(s.EndsWith("increased damage with flails"))return "Flail";
  if(s.EndsWith("increased damage with axes"))return "Axe";
  if(s.EndsWith("increased grenade damage"))return "Grenade";
  if(s.EndsWith("increased trap damage"))return "Trap";
  if(s.EndsWith("increased totem damage"))return "Totem";
  if(s.EndsWith("increased thorns damage"))return "Thorns";
  
  if(s.EndsWith("increased mana regeneration rate"))return "ManaRegen";
  return "";
 }
 public override string ToString(){return "#"+id+"   "+Node.index[id].name+"   /   "+(kind=="Calculation"?"[Calculate] ":kind=="Linked"?"[Linked] ":"")+text;}
}
partial class Forge {
 void RulesWindow(int selected){
  using(var d=new Form{Text="Passive effects   /   "+profiles.Text,ClientSize=new Size(920,668),BackColor=bg,ForeColor=ink,Font=Font,StartPosition=FormStartPosition.CenterParent}){
   var find=new TextBox{Bounds=new Rectangle(20,48,600,30),Text=selected>0?"#"+selected+" ":""};
   var only=new CheckBox{Bounds=new Rectangle(632,44,260,34),Text="Allocated only"};
   var caption=new Label{Bounds=new Rectangle(20,12,590,29),ForeColor=teal};
   var list=new ListBox{Bounds=new Rectangle(20,87,878,234),BackColor=panel,ForeColor=ink,IntegralHeight=false,HorizontalScrollbar=true};
   var detail=new TextBox{Bounds=new Rectangle(20,330,878,125),ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=panel,ForeColor=ink};
   var number=new NumericUpDown{Bounds=new Rectangle(20,474,114,34),Minimum=-100,Maximum=100,DecimalPlaces=1};
   var up=new NumericUpDown{Bounds=new Rectangle(517,474,75,34),Minimum=0,Maximum=100};
   var apply=new Button{Text="Set uptime %",Bounds=new Rectangle(600,470,155,38),FlatStyle=FlatStyle.Flat};
   var save=new Button{Text="Set route points",Bounds=new Rectangle(145,470,181,38),FlatStyle=FlatStyle.Flat};
   var reset=new Button{Text="Use default",Bounds=new Rectangle(338,470,160,38),FlatStyle=FlatStyle.Flat};
   var calculate=new Button{Text="Calculate",Bounds=new Rectangle(626,8,136,34),FlatStyle=FlatStyle.Flat,ForeColor=teal};d.Controls.Add(calculate);calculate.BringToFront();
   var clear=new Button{Text="All effects",Bounds=new Rectangle(775,12,123,33),FlatStyle=FlatStyle.Flat};
   var done=new Button{Text="Done",Bounds=new Rectangle(766,470,132,38),FlatStyle=FlatStyle.Flat};
   var gear=new ComboBox{Bounds=new Rectangle(20,575,272,32),DropDownStyle=ComboBoxStyle.DropDownList};
   gear.Items.AddRange(new[]{"Default gear treatment","Damage","Attack","Melee","Projectile","Area","Spell","Physical","Fire","Cold","Lightning","Chaos","Elemental","Armour","Evasion","Life","ES","Mana","Speed","Cast","Crit","Block","Accuracy","Stun","LifeRegenRate","Sword","Dagger","Bow","Crossbow","Grenade","Trap","Totem"});
   var pct=new NumericUpDown{Bounds=new Rectangle(312,575,100,32),Minimum=-100,Maximum=500,DecimalPlaces=1};
   var change=new Button{Text="Set gear %",FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(430,570,180,36)};
   var gearHint=new Label{Text="Optional effective percentage for this line when allocated. Replaces its built-in stat, including uptime. Use the first option to restore the default.",Bounds=new Rectangle(20,613,875,50)};
   var help=new Label{Text="Uptime is the share of combat when this effect applies. It starts at 0% for conditions. Route points override routing only. Negative points avoid a node. Use default resets points and uptime. Locks stay fixed.",Bounds=new Rectangle(20,519,878,53)};
   d.Controls.AddRange(new Control[]{gear,pct,change,gearHint,up,apply,caption,find,only,list,detail,number,save,reset,clear,done,help});
   var active=new HashSet<int>(Node.Connected(p.Passives,Skills.Zone(p)));var skills=Skills.Of(p);
   Action show=()=>{
    var m=list.SelectedItem as Mechanic;
    calculate.Enabled=m!=null&&Scenario.For(m)!=null;
    change.Enabled=save.Enabled=reset.Enabled=m!=null;apply.Enabled=up.Enabled=m!=null&&m.condition!="";
    help.Text=calculate.Enabled?"Calculate opens this node's inputs. A line marked Linked belongs to the same calculation. Save overrides on the calculation line. Changes do not move locked routes.":"Uptime is the share of combat when this effect applies. Route points override routing only. Negative points avoid a node. Use default resets points and uptime.";
    if(m!=null&&m.kind=="Linked"){save.Enabled=false;change.Enabled=false;}
    if(m==null){detail.Text="No additional rules here. Clear search or choose another node.";return;}
    var setting=m.Assigned(p).Split('=');
    gear.SelectedIndex=0;pct.Value=0;
    if(setting.Length==2&&gear.Items.Contains(setting[0])){gear.SelectedItem=setting[0];pct.Value=decimal.Parse(setting[1],CultureInfo.InvariantCulture);}
    up.Value=(decimal)(m.Fraction(p)*100);number.Value=m.Rated(p)?(decimal)p.NodeRatings[m.Key]:0;
    detail.Text=m+"   /   "+m.Status(p,skills)+"\r\n"+Plan.info[m.id][2].Replace(" | ","  •  ")+"\r\n"+m.kind+"   /   "+(m.condition==""?"":m.condition+"   /   ")+(m.gate==""?"No tag filter":m.gate)+"   /   "+(m.Assigned(p)!=""?"Gear override "+m.Assigned(p):Scenario.For(m)!=null?"Open Calculate for inputs":m.kind=="Equipment"?"From equipped item":m.Field()==""?"No direct gear multiplier":"Stat total "+m.Field())+"   /   "+(active.Contains(m.id)?"Allocated":"Unallocated");
   };
   calculate.Click+=(o,e)=>Safe(()=>{var m=list.SelectedItem as Mechanic;if(m!=null&&Scenario.For(m)!=null)ScenarioWindow(Scenario.For(m),show);});
   Action refresh=()=>{
    list.BeginUpdate();list.Items.Clear();
    foreach(var m in Mechanic.all)if((!only.Checked||active.Contains(m.id))&&(m+" "+m.kind+" "+m.gate).IndexOf(find.Text,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(m);
    caption.Text="SEARCH EXTRA EFFECTS    /    Name, #ID, mechanic or wording      •      "+list.Items.Count+" lines";
    list.EndUpdate();if(list.Items.Count>0)list.SelectedIndex=0;show();
   };
   Action<bool> update=manual=>{
    var m=list.SelectedItem as Mechanic;if(m==null)return;
    var oldUp=p.Uptime;p.Uptime=new Dictionary<string,double>(oldUp??new Dictionary<string,double>());if(!manual)p.Uptime.Remove(m.Key);
    var old=p.NodeRatings;p.NodeRatings=new Dictionary<string,double>(old??new Dictionary<string,double>());
    if(manual)p.NodeRatings[m.Key]=(double)number.Value;else p.NodeRatings.Remove(m.Key);
    try{Save();}catch{p.Uptime=oldUp;p.NodeRatings=old;throw;}show();LiveBuild(true);Replan();
   };
   change.Click+=(o,e)=>Safe(()=>{
    var m=list.SelectedItem as Mechanic;if(m==null)return;
    var old=p.GearRules;p.GearRules=new Dictionary<string,string>(old??new Dictionary<string,string>());
    if(gear.SelectedIndex<=0)p.GearRules.Remove(m.Key);
    else p.GearRules[m.Key]=gear.Text+"="+pct.Value.ToString(CultureInfo.InvariantCulture);
    try{Save();}catch{p.GearRules=old;throw;}show();LiveBuild(true);Replan();
   });
   apply.Click+=(o,e)=>Safe(()=>{
    var m=list.SelectedItem as Mechanic;if(m==null||m.condition=="")return;
    var old=p.Uptime;p.Uptime=new Dictionary<string,double>(old??new Dictionary<string,double>());
    p.Uptime[m.Key]=(double)up.Value;
    try{Save();}catch{p.Uptime=old;throw;}show();LiveBuild(true);Replan();
   });
   save.Click+=(o,e)=>Safe(()=>update(true));reset.Click+=(o,e)=>Safe(()=>update(false));done.Click+=(o,e)=>d.Close();
   clear.Click+=(o,e)=>{only.Checked=false;find.Clear();};
   find.TextChanged+=(o,e)=>refresh();only.CheckedChanged+=(o,e)=>refresh();list.SelectedIndexChanged+=(o,e)=>show();
   refresh();d.ShowDialog(this);
  }
 }
}
#if VERIFY
partial class Forge {
 static void PassiveAudit(){
  var json=new System.Web.Script.Serialization.JavaScriptSerializer();
  var p=new Profile();
  var refs=Node.all.SelectMany(n=>n.effects.Split(';').Where(x=>x.StartsWith("Rule=")).Select(x=>new{n.id,m=Mechanic.all[int.Parse(x.Substring(5))]})).ToList();
  if(refs.Count!=3479||refs.Select(x=>x.id).Distinct().Count()!=2787||refs.Select(x=>x.m.Key).Distinct().Count()!=3479||refs.Any(x=>x.id!=x.m.id||Plan.info[x.id][2].Split('|')[x.m.line].Trim()!=x.m.text))throw new Exception("Passive rule mismatch");
  var sample=new Profile();
  foreach(var m in Mechanic.all){
   if(m.condition!=""&&m.Fraction(sample)!=0)throw new Exception("Default condition");
   sample.NodeRatings[m.Key]=3;
   if(m.Points(sample,null)!=3)throw new Exception("Override "+m.Key);
   sample.NodeRatings.Clear();
  }
  using(var map=new TreeMap()){
   Func<int[],TreeTile> tile=ids=>new TreeTile(new Bitmap(20,20),true){ids=ids};
   if(map.Add(tile(Skills.starts[0]))!=null||!map.AutoApply(sample,()=>{}))throw new Exception("Scan did not apply");
   if(map.Add(tile(new int[0]))==null||map.Add(tile(new[]{59779}))==null||map.tiles.Count!=1||sample.Passives.Length!=2)throw new Exception("Scan loss");
   if(!map.Undo(sample,()=>{})||sample.Passives.Length!=0)throw new Exception("Auto undo");
   var weak=tile(Skills.starts[0]);weak.weak=true;
   if(map.Add(weak)!=null||map.AutoApply(sample,()=>{}))throw new Exception("Weak scan");
  }
  var names=new[]{"Charged Slash","Fireball","Ethereal Knives","Lightning Arrow","Boneshatter","Spark"};
  using(var image=new Bitmap(2560,1440)){
   using(var g=Graphics.FromImage(image)){
    g.Clear(Color.Black);
    using(var pen=new Pen(Color.White,3))using(var dim=new Pen(Color.Gray,3)){
     foreach(var n in Node.all){
      if(n.r!=6)continue;int x=n.x+1280,y=n.y+720;
      g.DrawEllipse(Skills.starts.Any(a=>a.Contains(n.id))?pen:dim,x-6,y-6,12,12);
     }
    }
   }
   var scan=MatchTree.From(image);
   Console.WriteLine("Synthetic scan "+scan.score+" "+scan.origin+" roots "+Skills.starts.SelectMany(a=>a).Count(scan.found.Contains));
   if(scan.score<105||Math.Abs(scan.origin.X-1280)>2||Math.Abs(scan.origin.Y-720)>2)throw new Exception("Graph registration");
   for(int i=0;i<6;i++){
    p.SwitchZone(i);new Skills(new[]{names[i]}).Apply(p);
    if(p.Passives.Length!=0||p.LockedNext!=null)throw new Exception("Cross-region leak");
    var roots=Skills.starts[i];
    int[] matches=Node.Connected(scan.found,i);
    if(!roots.All(matches.Contains))throw new Exception("Root match "+i);
    p.Passives=roots;
    if(Effects.Active(p).count!=2)throw new Exception("Region inactive");
    var plan=new Plan(p,123,false);
    if(!plan.routes.Any()||plan.owned.Count!=2||plan.routes[0].ids.Length!=121)throw new Exception("Region continuation "+i);
    var ids=plan.routes[0].ids;
    if(Node.Connected(roots.Concat(ids),i).Length!=123)throw new Exception("Disconnected");
    p.LockedNext=ids;
   }
  }
  p=json.Deserialize<Profile>(json.Serialize(p));
  for(int i=0;i<6;i++){
   p.SwitchZone(i);
   if(!p.Passives.SequenceEqual(Skills.starts[i])||p.LockedNext.Length!=121||new Plan(p,5,false).routes.Count==0)throw new Exception("Regions save "+i);
  }
  var q=new Profile();
  new Skills(new[]{"Boneshatter"}).Apply(q);
  q.Gear["2H weapon"]="Item Class: Two Hand Maces\nRarity: Normal\nGreat Hammer\n--------\nPhysical Damage: 50-60\nAttacks per Second: 1.20";
  var test=new Plan(q,3,false,true);
  if(test.Score(6923)<=0)throw new Exception("Two-handed mace");
  var spellTest=new Profile();
  foreach(var name in new[]{"Fireball","Ice Nova"}){
   new Skills(new[]{name}).Apply(spellTest);
   var v=new Effects(new[]{2955},null,spellTest).SpellFactor("Adds 2 to 4 Fire Damage to Spells");
   if(Math.Abs(v-(name=="Fireball"?1.1:1))>.0001)throw new Exception("Projectile "+name);
  }
  new Skills(new[]{"Ethereal Knives"}).Apply(spellTest);
  spellTest.Gear["Weapon"]="Item Class: Daggers\nRarity: Normal\nKnife";
  var blade=new Effects(new[]{3419},null,spellTest);
  if(Math.Abs(blade.Factor("Physical DPS",Skills.Of(spellTest))-1.12)>.0001)throw new Exception("Dagger scaling");
  new Skills(new[]{"Ice Nova","Lightning Arrow"}).Apply(spellTest);
  if(new Effects(new[]{2955},null,spellTest).SpellFactor("Adds 2 to 4 Cold Damage to Spells")!=1||Skills.Of(spellTest).Together("Caster","Projectile"))throw new Exception("Cross-skill projectile leakage");
  foreach(var item in Mechanic.all){
   if(item.kind=="Trade-off"&&new[]{270,2967,3896,4447,5580}.Contains(item.id))throw new Exception("False trade-off");
   if(item.id==3608&&item.line==1||item.id==4709&&item.line==1){
    q.Uptime[item.Key]=100;if(item.Points(q,Skills.Of(q))>=0)throw new Exception("Penalty");
   }
  }
  q.Uptime["5227/0"]=75;q.Uptime["5227/1"]=25;
  if(Math.Abs(new Effects(new[]{5227},null,q).Get("Evasion")-67.5)>.001||test.Score(5227)<=0)throw new Exception("Evasion trade");
  q.NodeRatings["5227/0"]=-1;
  if(test.Score(5227)>=0)throw new Exception("Manual veto");
  q.GearRules["5227/0"]="Life=5";
  var restored=json.Deserialize<Profile>(json.Serialize(q));
  var overrideTest=new Effects(new[]{5227},null,restored);
  if(overrideTest.Get("Life")!=5||overrideTest.Get("Evasion")!=-7.5)throw new Exception("Gear override");
  q.Gear["Shield"]="Item Class: Targes\nRarity: Normal\nOak\n--------\nArmour: 100\nEvasion Rating: 60";
  if(new Effects(new[]{27687},null,q).Get("Attack")!=8)throw new Exception("Shield stat threshold");
  var cond=Mechanic.byNode[1887].Single(m=>m.text.Contains("stationary"));
  if(new Effects(new[]{1887},null,q).Get("Armour")!=0)throw new Exception("Stationary");
  q.Uptime[cond.Key]=50;
  if(new Effects(new[]{1887},null,q).Get("Armour")!=15)throw new Exception("Half uptime");
  Console.WriteLine("3479 lines, 2787 nodes, synthetic graph, six continuations, saved region locks, uptime and mace PASS");
 }
}
#endif