
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

partial class Support {
 public string note="";
 public string Status {
  get {
   if(gate=="Disabled"||rule=="x")return "Disabled";
   if(rule=="!")return "Behaviour only";
   if(rule=="swap"||rule.StartsWith("n"))return "Link dependent";
   if(rule.Contains("?"))return "Conditional estimate";
   return "Estimate / source";
  }
 }
 static void LoadRules(){
  using(var reader=new StreamReader(typeof(Support).Assembly.GetManifestResourceStream("gemrules.tsv"))){
   string line;
   while((line=reader.ReadLine())!=null){
    var row=line.Split('\t');
    var g=all[row[0]];
    if(g.rule!=""||row.Length!=3)throw new InvalidDataException(line);
    g.rule=row[1];g.note=row[2];
   }
  }
 }
 public static string Mode(string t){return t.EndsWith("|on")?"On":t.EndsWith("|off")?"Off":"Estimate";}
 public string Resolve(int count,string packed){
  if(rule=="!"||rule=="x")return "";
  if(rule.StartsWith("n"))return count==1+(rule[1]-'0')?"^Level":"";
  if(!rule.Contains("?"))return rule;
  if(Mode(packed)=="On")return rule.Replace('?','+');
  if(Mode(packed)=="Off")return string.Join(" ",rule.Split(' ').Where(c=>!c.StartsWith("?")));
  return rule;
 }
 public static string[] Codes(Profile p,Ability a,HashSet<string> tags,out string description){
  var row=Links(p,a.id).Where(t=>all[Gem(t)].Fit(a)>=0).GroupBy(t=>all[Gem(t)].family).Select(g=>g.First()).ToArray();
  var codes=new List<string>();var labels=new List<string>();
  foreach(string t in row){
   var g=all[Gem(t)];string resolved=g.Resolve(row.Length,t);
   labels.Add(g.name+(g.rule.Contains("?")?" ["+Mode(t)+"]":g.rule.StartsWith("n")?(resolved==""?" [inactive]":" [active]"):g.rule=="!"?" [behaviour]":""));
   codes.AddRange(resolved.Split(' ').Where(c=>c.Length>0));
  }
  description=string.Join(", ",labels);
  if(codes.Remove("swap")){
   bool b=tags.Contains("Bleed")||codes.Contains("+Bleed"),v=tags.Contains("Poison")||codes.Contains("+Poison");
   codes.RemoveAll(c=>c=="+Bleed"||c=="+Poison");
   tags.Remove("Bleed");tags.Remove("Poison");
   if(b)codes.Add("+Poison");if(v)codes.Add("+Bleed");
  }
  return codes.Distinct().ToArray();
 }
 public static bool Extra(string k,string token){
  switch(token){
   case "Hit":return k.EndsWith(" dps")||k.StartsWith("added ")||k=="damage %"||k=="physical %"||k=="melee %"||k=="sword %"||k=="elemental %"||
    (k.Contains("damage")&&!Regex.IsMatch(k,"taken|over time|ailment|bleed|poison|ignite|crit|reflect|thorns|reduction|received"));
   case "AttackDamage":return k.Contains("attack damage")||k.Contains("increased damage with attacks")||k.EndsWith(" dps");
   case "CritDamage":return k.Contains("crit")&&(k.Contains("damage")||k.Contains("bonus"));
   case "CritChance":return k.Contains("crit")&&(k.Contains("chance")||k=="base crit %");
   case "ES":return k.Contains("energy shield")||k.StartsWith("es ");
   case "Life":case "Mana":if(k.Contains("their maximum")||k.Contains("enemy")||k.Contains("enemies"))return false;var t=token.ToLowerInvariant();return k==t||k==t+" %"||k.Contains("maximum "+t)&&!k.Contains("minion")&&!k.Contains("per second");
   case "LifeRecovery":case "ManaRecovery":return k.Contains(token=="LifeRecovery"?"life":"mana")&&Regex.IsMatch(k,"recov|recoup|regen|leech|on hit|on kill|on block");
   case "LifeRegen":case "ManaRegen":return k.Contains(token=="LifeRegen"?"life":"mana")&&k.Contains("regen")||token=="LifeRegen"&&k=="regen %";
   case "MinionDamage":case "MinionLife":case "MinionResistance":return (k.Contains("minion")||k.Contains("companion"))&&k.Contains(token.Substring(6).ToLowerInvariant());
   case "TotemLife":case "TotemPlacement":case "TotemResistance":case "TotemLimit":return k.Contains("totem")&&k.Contains(token.Substring(5).ToLowerInvariant());
   case "AmmoSustain":return k.Contains("reload");
   case "Consecrated":return k.Contains("consecrated ground");
   case "Jagged":return k.Contains("jagged ground");
   case "Ammo":return k.Contains("ammunition")||k.Contains("bolt")&&!k.Contains("bolt speed");
   case "Guard":return Regex.IsMatch(k,@"\bguard\b");
   case "Slow":return k.Contains("slow magnitude")||k.Contains("effect of slows");
   case "Duration":return k=="duration"||k.Contains("skill effect duration")||k.Contains("curse duration");
   case "Power":case "Frenzy":case "Endurance":return k.Contains(token.ToLowerInvariant()+" charge");
   case "Charge":return k.Contains("charge")&&!Regex.IsMatch(k,"flask|charm|recharge|charged slash");
   case "EnergyGen":return k.Contains("energy")&&!k.Contains("energy shield");
   case "Level":return k.Contains("skill level")||k.Contains("level of")&&k.Contains("skill");
   case "Armour":return k.Contains("armour")&&!Regex.IsMatch(k,"break|broken|enemy|enemies|pierce");
   case "ShockChance":case "ShockDuration":case "BleedDuration":case "PoisonDuration":return k.Contains(token.Substring(0,5).ToLowerInvariant())&&k.Contains(token.EndsWith("Chance")?"chance":"duration");
   case "FirePen":return k.Contains("fire")&&k.Contains("penetrat");
   case "ProjectileCount":return k.Contains("projectile")&&(k.Contains("additional")||k.Contains("number")||k.Contains("extra"));
   case "Ward":return k.Contains("runic ward");
   case "Ailment":return k.Contains("ailment")&&!k.Contains("threshold")||Regex.IsMatch(k,"poison|ignite|bleed|shock|chill|freeze")&&!k.Contains("aftershock");
   case "ManaCost":return k.Contains("mana cost")||k=="reduced cost %";
   case "Wind":return k.Contains("wind blade");
   case "Limit":return k.Contains("limit")&&!k.Contains("curse");
   case "Melee":return k.Contains("melee")&&!k.Contains("range")||k=="sword %";
   case "OnKill":return k.Contains("on kill")||k.Contains("on killing");
   default:return k.Contains(Regex.Replace(token,"([a-z])([A-Z])","$1 $2").ToLowerInvariant());
  }
 }
}


#if VERIFY
partial class Item {
 public static IEnumerable<string> ProbeKeys(){return bonus.Keys.Concat("Life|Mana|Physical DPS|Other DPS|Lightning DPS|Cold DPS|Fire DPS|Chaos DPS|Base crit %|Attack Speed %|Block %|Movement Speed %|Armour|Evasion Rating|Energy Shield|Accuracy Rating|Added lightning|Added fire|Added cold|Attack elemental %".Split('|'));}
}
partial class Forge {
 static void ProbeSupports(){
  if(Environment.GetEnvironmentVariable("FORGE_PROBE")=="1")MeasureLinks();
  var gList=Support.all.Values.Where(g=>g.note!="").ToArray();
  if(gList.Length!=541||Support.all.Values.Any(g=>g.rule==""&&g.gate!="Disabled"))throw new Exception("Incomplete coverage");
  var report=new List<string>{"Support\tHandling\tMechanic\tRule\tPossible item key (sample)\tPossible passive line (sample)"};
  var keys=Item.ProbeKeys().Concat(Catalogue.index.Keys.Where(t=>{
    int cat;double estimate;bool cond;
    return Catalogue.Estimate(t.Replace("#","10"),out cat,out estimate,out cond)&&estimate!=0;
   })).Concat(new[]{"Guard gained","Effect of Consecrated Ground you create","Spell Damage","Projectile Damage","Trap Damage","Totem Damage","Damage over Time","Cast Speed","Area Damage","Minions deal 10% increased Damage","Minions have 10% increased maximum Life"}).ToArray();
  var lines=Plan.info.Values.SelectMany(t=>t[2].Split('|')).Select(t=>t.Trim()).Distinct().Where(t=>!t.Contains("Resistance")||t.Contains("Minion")||t.Contains("Totem")).OrderBy(t=>t.Length).ToArray();
  var samples=new Dictionary<string,string[]>();
  foreach(var g in gList){
   var tokens=g.rule.StartsWith("n")?new[]{"Level"}:g.rule=="swap"?new[]{"Bleed","Poison"}:g.rule.Split(' ').Where(c=>c.Length>1).Select(c=>c.Substring(1)).ToArray();
   foreach(var token in tokens){
    if(samples.ContainsKey(token))continue;
    Func<string,bool> match=t=>Support.Matches(t.ToLowerInvariant(),token);
    samples[token]=new[]{keys.FirstOrDefault(t=>match(t)),lines.FirstOrDefault(t=>match(t))};
   }
   if(g.Resolve(1,g.name+"|Blue|off").Contains("?")||g.Resolve(1,g.name+"|Blue|on").Contains("?"))throw new Exception("Mode "+g.name);
   report.Add(g.name+"\t"+g.Status+"\t"+g.note+"\t"+g.rule+"\t"+string.Join("\t",new[]{0,1}.Select(i=>tokens.Select(t=>samples[t][i]).FirstOrDefault(t=>t!=null)??"-")));
  }
  File.WriteAllLines("Forge-Interactions.tsv",report,System.Text.Encoding.UTF8);
  var p=new Profile{Known=true,ChaosKnown=true,Passives=new int[0]};
  new Skills(new[]{"Charged Slash"}).Apply(p);
  string raw="Item Class: Rings\nRarity: Rare\nTrial\nGold Ring\n--------\n";
  p.Gear["Ring 1"]=raw+"+14 to maximum Life";
  var candidate=new Item(raw+"+14 to maximum Life\n40% increased Physical Damage");
  Func<string> value=()=>Item.Compare(p,candidate,"Ring 1").Split('\n').First(t=>t.Contains("Weighted change"));
  Func<double> node=()=>new Plan(p,5,false,true,true).Score(976);
  var before=value();double start=node();
  Action<string> link=t=>p.Supports=new Dictionary<string,string[]>{{"Charged Slash",t.Split(';')}};
  link("Heft|Red");
  if(value()==before||node()<=start)throw new Exception("Heft "+before+value()+start+"/"+node());
  link("Execute I|Blue|off");if(value()!=before||node()!=start)throw new Exception("Condition off");
  link("Execute I|Blue|on");if(value()==before||node()<=start)throw new Exception("Condition on");
  link("Uhtred's Exodus|Blue");if(Skills.Of(p).SupportFactor("Attack skill levels")<=1)throw new Exception("Only link");
  link("Uhtred's Exodus|Blue;Heft|Red");if(Skills.Of(p).SupportFactor("Attack skill levels")!=1)throw new Exception("Extra link");
  link("Supercritical|Red");var skills=Skills.Of(p);
  if(skills.SupportFactor("Crit chance %")>=1||skills.SupportFactor("Crit bonus %")<=1)throw new Exception("Crit trade");
  link("Stormchain|Blue");if(Support.all["Stormchain"].Fit(Ability.all["Charged Slash"])>=0&&Skills.Of(p).Weight("Shock chance")!=0)throw new Exception("Shock gate");
  p.Abilities=new[]{"Bloodied Blade"};p.Supports=new Dictionary<string,string[]>{{"Bloodied Blade",new[]{"Malady|Green"}}};
  if(!Skills.Of(p).Has("Poison")||Skills.Of(p).Has("Bleed"))throw new Exception("Malady");
  Console.WriteLine("541 records checked. F8, passive, condition, socket, crit and swap tests PASS");
 }
}
#endif


#if VERIFY
partial class Forge {
 static void MeasureLinks(){
  var records=new List<string>{"Support\tSample ability\tCompatibility\tF8 changed sample\tPassive changed sample ID\tMechanic"};
  var ids=new Dictionary<string,int[]>();
  foreach(var g in Support.all.Values.Where(x=>x.note!="")){
   var tags=g.tags.Replace(", ",",").Split(',').Where(t=>t!=""&&t!="Lineage").ToArray();
   string prefer=g.rule.Contains("Minion")?"Skeletal Sniper":g.rule.Contains("Totem")?"Ancestral Warrior Totem":g.rule.Contains("Ammo")||g.rule.Contains("Reload")?"Explosive Shot":g.rule.Contains("Grenade")?"Explosive Grenade":g.rule=="swap"?"Bloodied Blade":g.rule.Contains("Slam")?"Earthquake":g.rule.Contains("Spell")?"Fireball":"Charged Slash";
   if(g.rule.Contains("EnergyGen"))prefer="Barrier Invocation";
   if(g.rule.Contains("Crystal"))prefer="Frost Wall";
   if(g.rule.Contains("Consecrated"))prefer="Leap Slam";
   if(g.rule.Contains("DoT"))prefer="Contagion";
   if(g.rule.Contains("Empower")||g.name=="Raging Cry")prefer="Ancestral Cry";
   if(g.rule.Contains("Glory"))prefer="War Banner";
   if(g.rule.Contains("Combo"))prefer="Bloodied Blade";
   if(g.rule.Contains("Corpse"))prefer="Detonate Dead";
   var a=Ability.all.Values.Where(t=>g.Fit(t)>=0).OrderByDescending(t=>g.Fit(t)).ThenByDescending(t=>(t.id==prefer?3:0)+t.tags.Split(',').Intersect(tags).Count()).FirstOrDefault();
   if(a==null){records.Add(g.name+"\t-\t"+g.Status+"\t-\t-\t"+g.note);continue;}
   var p=new Profile{Known=true,ChaosKnown=true,Passives=new int[0],Abilities=a.tags.Contains("Buff")||a.tags.Contains("Mark")||a.tags.Contains("Totem")||g.rule.Contains("Rage")?new[]{a.id,"Bloodied Blade"}.Distinct().ToArray():new[]{a.id}};
   var raw="Item Class: Rings\nRarity: Rare\nTrial\nGold Ring\n--------\n";
   p.Gear["Ring 1"]=raw+"+14 to maximum Life";
   var links=new List<string>{g.name+"|Blue"};
   if(g.rule.StartsWith("n"))links.AddRange(Support.all.Values.Where(t=>!t.tags.Contains("Lineage")&&t.Fit(a)>=0&&t.rule!="x").Take(g.rule[1]-'0').Select(t=>t.name+"|Blue"));
   p.Supports=new Dictionary<string,string[]>{{a.id,links.Skip(1).ToArray()}};
   var before=new Plan(p,1,false);var sample=new Item(raw+"+14 to maximum Life\n10% increased Spell Damage\n10% increased Cast Speed\n25% increased Damage over Time\n10% increased Area Damage\n10% increased Projectile Damage\nMinions deal 10% increased Damage\nMinions have 10% increased maximum Life\n10% increased Cooldown Recovery Rate\n10% increased Area of Effect\n12% increased Exposure Effect\n15% increased Presence Area of Effect\n10% increased Mana Cost Efficiency\n10% chance to Maim on Hit\n10% increased Guard gained\n10% increased Effect of Consecrated Ground you create");
   foreach(string key in Item.ProbeKeys())sample.Stats[key]=23;
   Func<string> result=()=>Item.Compare(p,sample,"Ring 1").Split('\n').First(t=>t.Contains("Weighted change"));
   string old=result();p.Supports[a.id]=links.ToArray();
   var after=new Plan(p,1,false);
   if(Skills.Of(p).linkSummary.IndexOf(g.name,StringComparison.Ordinal)<0)throw new Exception("Link missing "+g.name);
   var tokens=g.rule.StartsWith("n")?new[]{"Level"}:g.rule=="swap"?new[]{"Bleed","Poison"}:g.rule.Split(' ').Where(c=>c.Length>1).Select(c=>c.Substring(1)).ToArray();
   foreach(string token in tokens)if(!ids.ContainsKey(token))
    ids[token]=Plan.info.Where(kv=>Support.Matches(kv.Value[2].ToLowerInvariant(),token)).OrderBy(kv=>kv.Value[2].Length).Select(kv=>kv.Key).ToArray();
   int hit=tokens.SelectMany(t=>ids[t]).Distinct().FirstOrDefault(id=>Math.Abs(after.Score(id)-before.Score(id))>.0001);

   string changed=old==result()?"No":"Yes";
   if(g.rule=="!"&&(hit!=0||changed=="Yes"))throw new Exception("Behaviour leakage "+g.name);
   records.Add(g.name+"\t"+a.id+"\t"+(g.Fit(a)==1?"Listed":"Approximate")+"\t"+changed+"\t"+(hit==0?"-":hit.ToString())+"\t"+g.note);
  }
  File.WriteAllLines("Forge-Probes.tsv",records,System.Text.Encoding.UTF8);
 }
}
#endif
