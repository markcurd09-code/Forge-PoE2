using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Web.Script.Serialization;
class RegionData {
 public int[] ids,next,fresh;public string nextBias,freshBias;
 public string[] picks,nextAttrs,freshAttrs;public bool? modeFresh;
}
class Profile {
 public Dictionary<string,Bag> Bags=new Dictionary<string,Bag>();
 public Dictionary<string,string> WornGems=new Dictionary<string,string>();
 public int Thumb;
 public string BagName="Inventory";
 public string nextBias,freshBias;
 public string[] nextAttrs,freshAttrs;public bool? modeFresh;
 public bool PathFresh(){return modeFresh??(LockedFresh!=null&&LockedNext==null||Passives.Length==0&&LockedNext==null&&Skills.Of(this)!=null);}
 public Dictionary<string,string[]> Supports=new Dictionary<string,string[]>();
 public bool SupportsComplete;
 public Dictionary<string,double> SheetTotals=new Dictionary<string,double>();
 public Dictionary<string,double> ScenarioInputs=new Dictionary<string,double>();
 public Dictionary<string,RegionData> Regions=new Dictionary<string,RegionData>();
 public Dictionary<string,string> GearRules=new Dictionary<string,string>();
 public Dictionary<string,double> Uptime=new Dictionary<string,double>();
 public Dictionary<string,double> NodeRatings=new Dictionary<string,double>();
 public void SwitchZone(int zone){
  if(zone<0||zone>=Skills.starts.Length||zone==StartZone)return;
  if(Regions==null)Regions=new Dictionary<string,RegionData>();
  Regions[StartZone.ToString()]=new RegionData{modeFresh=modeFresh,nextAttrs=nextAttrs,freshAttrs=freshAttrs,nextBias=nextBias,freshBias=freshBias,ids=Passives,picks=Picks,next=LockedNext,fresh=LockedFresh};
  StartZone=zone;RegionData saved;
  if(!Regions.TryGetValue(zone.ToString(),out saved)||saved==null)saved=new RegionData();
  modeFresh=saved.modeFresh;nextAttrs=saved.nextAttrs;freshAttrs=saved.freshAttrs;Passives=saved.ids??new int[0];Picks=saved.picks??new string[0];LockedNext=saved.next;LockedFresh=saved.fresh;nextBias=saved.nextBias;freshBias=saved.freshBias;
  Regions.Remove(zone.ToString());
 }
 public Dictionary<string,string> Gear=new Dictionary<string,string>();
 public Dictionary<string,double> Custom=new Dictionary<string,double>();
 public List<string> Log=new List<string>();
 public string Focus="Balanced", Style="Physical", Ring="Ring 1";
 public string[] Picks=new string[0];public int[] Passives=new int[0];public List<string> Priorities=new List<string>();
 public int GuideStep=-1,GuideKind;public bool GuideTree,GuideLast;public bool? Combo;public string LastCandidate;public string[] Abilities;public int StartZone; public int[] LockedNext,LockedFresh;
 public string Single="Overall damage"; public string[] Rank; public int[] Share;
 public int[] Res={0,0,0}; public bool Known;public int Chaos;public bool ChaosKnown;public int[] Areas;
}
partial class Item {
 public string Slot,Name,Raw;
 public bool Blocked,UncertainRes;
 public Dictionary<string,double> Stats=new Dictionary<string,double>();
 public List<string> Skills=new List<string>();
 public List<string> Matched=new List<string>();
 public List<string> Other=new List<string>();
 public static string[] Elements={"Fire","Cold","Lightning"};
 public double Get(string k){return Stats.ContainsKey(k)?Stats[k]:0;}
 void Add(string k,double v){Stats[k]=Get(k)+v;}
 static double Num(string s){return double.Parse(s.Replace(",",""),CultureInfo.InvariantCulture);}
 static string ClassSlot(string c){
 foreach(var pair in new[]{"Shield:Shield|Targe|Buckler|Focus|Foci|Quiver","Helmet:Helmet","Body:Body Armour","Boots:Boot","Gloves:Glove","Belt:Belt","Amulet:Amulet","Ring 1:Ring","Weapon:Sword|Axe|Mace|Bow|Staff|Staves|Spear|Dagger|Claw|Wand|Sceptre|Flail|Quarterstaff|Talisman"})
 if(Regex.IsMatch(c,pair.Split(':')[1],RegexOptions.IgnoreCase))return pair.Split(':')[0];
 return null;}
 public Item(string raw,string forced=null){
 Raw=raw.Trim();var lines=Raw.Replace("\r","").Split('\n').Select(x=>x.Trim()).ToArray();
 int i=Array.FindIndex(lines,x=>x.StartsWith("Rarity:"));
 if(!lines.Any(x=>x.StartsWith("Item Class:"))&&forced==null)throw new Exception("No equipment class. Copy an item in game.");if(i<0||i+1>=lines.Length||raw.Length>16000)throw new Exception("Copy an English equipment tooltip first.");
 if(lines.Any(x=>x=="Unidentified"))throw new Exception("Identify this item first.");
 Blocked=lines.Any(l=>l.StartsWith("You cannot use this item",StringComparison.OrdinalIgnoreCase));
 if(Blocked){lines=lines.Take(i+1).Concat(lines.Skip(i+1).SkipWhile(l=>l.StartsWith("You cannot use this item",StringComparison.OrdinalIgnoreCase)||l.StartsWith("---")||l=="")).ToArray();if(lines.Length<=i+1)throw new Exception("Missing item name");}
 Name=lines[i+1];Slot=forced??ClassSlot(lines.FirstOrDefault(x=>x.StartsWith("Item Class:"))??"");
 if(Slot==null)throw new Exception("Unsupported item class. Copy a weapon, shield, armour or jewellery.");
 bool unique=lines[i].Contains("Unique");
 double speed=0,phys=0,ele=0,chaosDps=0,lightning=0,fire=0,cold=0;bool req=false;
 foreach(string orig in lines.Skip(i+2)){
 string s=Regex.Replace(orig,@"\{[^}]*\}|\s*\((augmented|implicit|rune|enchant|crafted|fractured)\)","").Trim();
 // Strip only numeric roll bounds adjacent to an actual value, including decimal and reversed ranges.
 s=Regex.Replace(s,@"(?<=\d)\(\s*[+-]?\d+(?:\.\d+)?\s*[-–−]\s*[+-]?\d+(?:\.\d+)?\s*\)","");
 s=Regex.Replace(s,@"\s+"," ");
 s=Regex.Replace(s,@"\s*[-–—]\s*Unscalable Value$","").Replace(" (unmet)","");
 if(unique&&((Name=="The Anvil"&&s=="Forge your Perseverance on the Anvil of Faith.")||(Name=="Venopuncture"&&(s=="There is a way to survive the bite of an ice snake,"||s=="but few have the resolve to attempt it."))))continue;
 if(s=="Fractured Item"||s=="Synthesised Item")continue;
 if(s.StartsWith("---")){req=false;continue;}
 if(s.StartsWith("Requirements"))req=true;
 if(req||Regex.IsMatch(s,@"^(Requires|Level|Str|Dex|Int):")){
 foreach(Match attr in Regex.Matches(s,@"(?i)(Level|Str(?:ength)?|Dex(?:terity)?|Int(?:elligence)?)\s*:?\s*(\d+)|(\d+)\s*(Str|Dex|Int)")){
 var code=(attr.Groups[1].Success?attr.Groups[1].Value:attr.Groups[4].Value).Substring(0,3).ToLowerInvariant();
 Stats["Req "+code]=Num(attr.Groups[2].Success?attr.Groups[2].Value:attr.Groups[3].Value);}
 continue;}
 if(s==""||Regex.IsMatch(s,@"^(Quality|Item Level|Sockets|Level|Str|Int|Dex|Implicits|Variant|Selected Variant|Unique ID|League|Source|Crafted|Armour Breed|Catalyst|Radius|Limited to):|^Corrupted$"))continue;
 string family=Catalogue.Key(s);string kinds;
 if(Catalogue.index.TryGetValue(family,out kinds))Matched.Add(s+" ["+kinds+"]");
 Match m=Regex.Match(s,@"^(Physical|Elemental|Fire|Cold|Lightning|Chaos) Damage: (.+)");
 if(m.Success){foreach(Match d in Regex.Matches(m.Groups[2].Value,@"([\d,]+)\s*[-–]\s*([\d,]+)(?:\s*\((fire|cold|lightning|chaos)\))?")){
 double avg=(Num(d.Groups[1].Value)+Num(d.Groups[2].Value))/2;
 if(m.Groups[1].Value=="Physical")phys+=avg;else if(m.Groups[1].Value=="Lightning"||d.Groups[3].Value=="lightning")lightning+=avg;else if(m.Groups[1].Value=="Chaos"||d.Groups[3].Value=="chaos")chaosDps+=avg;else {ele+=avg;if(m.Groups[1].Value=="Fire"||d.Groups[3].Value=="fire")fire+=avg;else if(m.Groups[1].Value=="Cold"||d.Groups[3].Value=="cold")cold+=avg;}}continue;}
 m=Regex.Match(s,@"^(Armour|Evasion Rating|Energy Shield|Runic Ward|Block [Cc]hance|Chance to Block|Attacks per Second|Critical Hit Chance|Critical Strike Chance|Accuracy Rating): ([\d,.]+)");
 if(m.Success){string k=m.Groups[1].Value;double v=Num(m.Groups[2].Value);
 if(k=="Attacks per Second"){speed=v;Stats["APS"]=v;}else Add(k.Contains("Block")?"Block %":k.Contains("Critical")?"Base crit %":k,v);continue;}
 m=Regex.Match(s,@"^([+-]?\d+)% to (all Elemental|Fire|Cold|Lightning|Chaos|Fire and Chaos|Lightning and Chaos|Cold and Chaos|Chaos and Fire|Chaos and Lightning|Chaos and Cold|Fire and Cold|Cold and Lightning|Fire and Lightning|Lightning and Cold|Cold and Fire|Lightning and Fire) Resistances?$",RegexOptions.IgnoreCase);
 if(m.Success){foreach(string e in Elements.Concat(new[]{"Chaos"}))if(s.IndexOf(e,StringComparison.OrdinalIgnoreCase)>=0||e!="Chaos"&&s.IndexOf("all Elemental",StringComparison.OrdinalIgnoreCase)>=0)Add(e,Num(m.Groups[1].Value));continue;}
 if(Regex.IsMatch(s,@"(?i)\bresistances?\b|effect of socketed|effect of .*modifiers|bonuses from .*ring|magnitudes? of .*modifiers")&&!Regex.IsMatch(s,@"(?i)penetrate|enemy|enemies"))UncertainRes=true;
 m=Regex.Match(s,@"^\+?(\d+) to (maximum Life|maximum Mana|Strength|Dexterity|Intelligence|all Attributes|Accuracy Rating)$",RegexOptions.IgnoreCase);
 if(m.Success){var k=m.Groups[2].Value.Replace("maximum ","");if(k=="all Attributes")foreach(var a in new[]{"Strength","Dexterity","Intelligence"})Add(a,Num(m.Groups[1].Value));else Add(k,Num(m.Groups[1].Value));continue;}
 if(s.StartsWith("Grants Skill: ")){Skills.Add(s.Substring(14).Trim());continue;}
 m=Regex.Match(s,@"^Lose (\d+(?:\.\d+)?)% of maximum (Life|Mana) on Kill$",RegexOptions.IgnoreCase);
 if(m.Success){Add(m.Groups[2].Value+" cost on kill",Num(m.Groups[1].Value));continue;}
 m=Regex.Match(s,@"^(\d+(?:\.\d+)?)% (increased|reduced) Skill Effect Duration$",RegexOptions.IgnoreCase);
 if(m.Success){Add("Duration",Num(m.Groups[1].Value)*(m.Groups[2].Value=="reduced"?-1:1));continue;}
 if(unique&&Name=="Arvil's Wheel"&&new[]{"The unending carnage of war","mercilessly grinds away","at body and mind."}.Contains(s))continue;
 if(Extra(s,forced!=null))continue;
 m=Regex.Match(s,@"^(\d+)% increased (Movement Speed|Attack Speed|Physical Damage|Armour|Evasion Rating|Energy Shield)$");
 if(m.Success&&forced==null){string k=m.Groups[2].Value;if(k=="Movement Speed"||k=="Attack Speed"&&Slot!="Weapon")Add(k+" %",Num(m.Groups[1].Value));else if(k=="Physical Damage"&&Slot!="Weapon")Other.Add(s);continue;}
 if(forced==null&&Slot=="Weapon"&&Regex.IsMatch(s,@"^Adds \d+ to \d+ (Physical|Fire|Cold|Lightning|Chaos) Damage$"))continue;
 if(orig==lines[i+2]&&!orig.Contains(":")&&!Regex.IsMatch(orig,@"\d")&&!orig.StartsWith("Grants")||Regex.IsMatch(s,@"^(One Hand|Two Hand|Bow$|Sword$|Shield$|Crossbow$|Spear$)"))continue;
 Other.Add(s);
 }
 if(speed>0){Add("Physical DPS",phys*speed);Add("Other DPS",ele*speed);Add("Fire DPS",fire*speed);Add("Cold DPS",cold*speed);Add("Chaos DPS",chaosDps*speed);Add("Lightning DPS",lightning*speed);}
 }
 public static string Compare(Profile p,Item n,string slot){
 var skills=global::Skills.Of(p);bool combo=p.Combo==true,two=slot=="2H weapon",weapon=two||slot=="Weapon";
 if(two&&!p.Gear.ContainsKey(slot))return "NO BASELINE   /   2H weapon\nWhy   Save your equipped two-hander first so Forge can compare it.";
 if(!p.Gear.ContainsKey(slot))return "NO BASELINE   /   "+slot+"\nWhy   Save your equipped item first. There is no comparison yet.";
 Item b=new Item(p.Gear[slot],p.Gear[slot].Contains("Item Class:")?null:slot);
 var rows=new List<string>();var warnings=new List<string>();double score=0,total=0;
 string gemRisk=GemInfo.Risk(p,b,n,slot);if(gemRisk!=null)warnings.Add("GEM REQUIREMENT   "+gemRisk);
 if(n.Blocked)warnings.Add("Check candidate   /   game says stats ignored");
 if(b.Blocked)warnings.Add(two?"Check set II   /   saved sword had inactive stats":"Check equipped copy   /   game says stats ignored");
 var why=new Rationale();var impact=new Priorities();var shifts=new List<string>();double penalty=0;
 bool checkedTwo=false,rawTwo=false;
 var weights=new Dictionary<string,double>{{"Physical DPS",p.Style=="Physical"?1:.8},{"Other DPS",p.Style=="Physical"?.25:.8},{"Base crit %",4},{"Attack Speed %",3},{"Life",.5},{"Block %",4},{"Movement Speed %",2},{"Armour",.035},{"Evasion Rating",.018},{"Energy Shield",.1},{"Chaos",.65},{"Fire",1},{"Cold",1},{"Lightning",1},{"Accuracy Rating",.025},{"Strength",.2},{"Dexterity",.12},{"Intelligence",.12},{"Mana",.08}};
 foreach(var x in bonus)weights[x.Key]=x.Value;
 if(p.Style!="Physical"){weights["Added elemental"]=1.4;weights["Elemental %"]=.75;}
 weights["Lightning DPS"]=weights["Other DPS"];weights["Added lightning"]=weights["Added elemental"];
 if(combo)ComboWeights(weights);weights["Chaos DPS"]=weights["Other DPS"];
 if(skills!=null){
  weights["Fire DPS"]=weights["Cold DPS"]=weights["Other DPS"];
  weights["Added fire"]=weights["Added cold"]=weights["Added elemental"];
  weights.Remove("Added elemental");
 }
 weights["Attack elemental %"]=weights["Elemental %"];
 var tree=Effects.Active(p);tree.shield=slot=="Shield";if(weapon)tree.weaponType=n.Raw;
 if(tree.count<p.Passives.Length)rows.Add("Disconnected passive nodes ignored. Scan from your class start.");
 if(tree.review>0)rows.Add(tree.review+" passive lines need context. See Effect rules.");double treeDiff=0;
 var sums=new double[3];var groups=new[]{"Offence","Defence","Utility"};
 double equippedChange=EquipmentScore(p,tree,slot,n,b,impact,rows,sums,ref total,why);
 equippedChange+=ScenarioScore(p,tree,slot,n,b,impact,rows,sums,ref total,why);
 score+=equippedChange;treeDiff+=equippedChange;
 foreach(var pair in weights){
 string k=pair.Key;double delta=skills==null?n.Get(k)-b.Get(k):skills.Eligible(n,k)-skills.Eligible(b,k);
 if(skills!=null&&k=="Other DPS")delta-=(n.Get("Fire DPS")+n.Get("Cold DPS")-b.Get("Fire DPS")-b.Get("Cold DPS"));
 if(Math.Abs(delta)<.01&&!(two&&combo&&k.EndsWith(" DPS")&&Math.Abs(Hit(n,k)-Hit(b,k))>.01))continue;
 if(k=="Reload seconds"&&(!n.Stats.ContainsKey(k)||!b.Stats.ContainsKey(k))){warnings.Add("Check reload time across weapon types");continue;}
 double val=delta;double baseline=double.NaN;
 if(combo&&two&&k.EndsWith(" DPS")&&n.Get("APS")>0&&b.Get("APS")>0){
  double diff=Hit(n,k)-Hit(b,k);
  if(skills!=null&&k=="Other DPS")diff-=Hit(n,"Fire DPS")+Hit(n,"Cold DPS")-Hit(b,"Fire DPS")-Hit(b,"Cold DPS");
  val=.5*delta+.5*1.3*diff;if(Math.Abs(val)<.00001)continue;
 }
 int idx=Array.IndexOf(Elements,k);
 if(Priorities.Resistance(k)){
  double r=Priorities.Current(p,k,two);baseline=r;
  double alt=weapon||slot=="Shield"?double.NaN:Priorities.Current(p,k,true);
  if(!double.IsNaN(r)){
   bool both=!double.IsNaN(alt)&&alt!=r;
   checkedTwo|=two||both;
   val=Priorities.Balance(r,delta);
   if(both)val=(val+Priorities.Balance(alt,delta))/2;
   double biggest=0;string broken="";
   foreach(double start in both?new[]{r,alt}:new[]{r}){
    double after=start+delta;
    string label=k+(two||start!=r?" II est.":both?" I":"");
    why.Resistance(label,start,after);
    string shift=label+"   "+start+"% → "+after+"%";
    if(start>=75&&after<75){
     double cost=5+Math.Min(25,75-after);
     if(cost>biggest){if(broken!="")shifts.Add(broken);biggest=cost;broken=shift;}else shifts.Add(shift);
    }else if(delta<0&&after<75)warnings.Add(label+" resistance drops to "+after+"%  (was "+start+"%)");
    else shifts.Add(shift);
   }
   if(biggest>0){penalty+=biggest;warnings.Insert(0,"CAP LOST   "+broken+"   (-"+biggest+" pts)");}
  }else{rawTwo|=two;shifts.Add(k+"   "+Priorities.Number(delta)+"%   (total unknown)");}
 }
 if(delta<0&&Regex.IsMatch(k,"^(Strength|Dexterity|Intelligence)$"))warnings.Add("Check "+k+" requirements");
 if(k=="Spirit"&&delta<0)warnings.Add("Check Spirit reservations before swapping");
 int group=Category(k);
 double scale=Priorities.Scale(p,k,group);
 if(Priorities.Resistance(k))scale=Math.Max(1,scale);
 if(!Priorities.Ranked(p)&&tree.count==0&&p.Priorities.Any(pattern=>themes.ContainsKey(pattern)&&Regex.IsMatch(k,themes[pattern])))scale*=1.25;
 double factor=combo?ComboFactor(tree,k,two):tree.Factor(k,skills,two,weapon?IsSword(n.Raw)&&IsSword(b.Raw):p.Gear.ContainsKey("Weapon")&&IsSword(p.Gear["Weapon"]));
 double build=group==1?Priorities.Defence(p,k,two):1;
 double multiplier=1;
 if(skills!=null){
  if(group==0||k=="Duration"||k=="Spirit")multiplier*=k=="Spirit"?(skills.Has("Persistent")?1.5:1):k=="Duration"?(skills.Has("Duration")?1.4:.1):skills.Weight(k);
  if(!Priorities.Resistance(k)&&(group!=0||k=="Duration"||k=="Spirit"))multiplier*=skills.SupportFactor(k);
  if(k=="Block %"&&skills.Has("Blocking"))multiplier*=1.25;
 }
 double raw=val*(pair.Value*factor+tree.Bonus(k))*build*multiplier;
 impact.Count(k,group,raw,combo);
 double pts=raw*scale;treeDiff+=pts-val*pair.Value*build*scale*multiplier;sums[group]+=pts;
 score+=pts;total+=Math.Abs(pts);
 if(combo&&two&&k.EndsWith(" DPS")&&Math.Sign(delta)!=Math.Sign(val))why.Add(pts,Priorities.Number(Hit(n,k)-Hit(b,k))+" "+k.Replace(" DPS","")+" per hit for Charged Slash");else why.Stat(k,delta,pts,baseline,combo);
 rows.Add(delta.ToString("+0.##;-0.##;0")+"  "+(k=="Other DPS"?"Other elemental DPS":k=="Added elemental"?"Added fire/cold to hits":k=="Duration"?"skill effect duration %":k.EndsWith("cost on kill")?k+" %":k=="Thorns"?"average physical thorns":k=="Life regen"?"life per second":k)+(idx>=0||k=="Chaos"?" resistance %":"")+"    ("+pts.ToString("+0.##;-0.##;0")+" pts)");
 }
 if(penalty>0){score-=penalty;total+=penalty;sums[1]-=penalty;}
 if((skills==null||skills.Has("WeaponHit"))&&weapon&&Priorities.Ranked(p)&&n.Get("APS")>0&&b.Get("APS")>0){
 double emphasis=Priorities.Scale(p,"Attack Speed %",0)-Priorities.Scale(p,"base weapon",0);
 double rate=(n.Get("APS")-b.Get("APS"))*45*emphasis;
 if(Math.Abs(rate)>.005){why.Add(rate,Priorities.Number(n.Get("APS")-b.Get("APS"))+" attacks per second");score+=rate;total+=Math.Abs(rate);sums[0]+=rate;rows.Add(Priorities.Number(rate)+" pts   speed priority");}}
 foreach(var need in new[]{"lev","str","dex","int"}){
 double amount=n.Get("Req "+need);
 if(amount>b.Get("Req "+need))rows.Add(need=="lev"?"Requires level "+amount:"Requires "+amount+" "+need.ToUpperInvariant());}
 if(rawTwo)warnings.Add("Check 2H resistances   /   raw changes only");
 if(!b.Raw.Contains("Item Class:"))warnings.Add("PoB gear may omit base stats. Verify in game.");
 if(combo)ComboChecks(n,b,slot,warnings);
 if(skills!=null)foreach(var selected in skills.list)
  if(b.Skills.Any(v=>v.EndsWith(selected.name,StringComparison.OrdinalIgnoreCase))&&!n.Skills.Any(v=>v.EndsWith(selected.name,StringComparison.OrdinalIgnoreCase)))warnings.Add("Check lost ability   /   "+selected.name);
 if(combo&&new[]{"Other DPS","Added elemental","Fire damage %","Cold damage %"}.Any(k=>n.Get(k)!=b.Get(k)))rows.Insert(0,"Fire/cold or untyped damage is secondary. No lightning credit.");
 if(skills==null&&!combo&&tree.count>0&&slot=="Weapon"&&!Regex.IsMatch(n.Raw,@"Item Class: One Hand(?:ed)? Swords",RegexOptions.IgnoreCase))warnings.Add("Tree model assumes one-handed sword hits.");
 if((skills==null||skills.Has("WeaponHit"))&&weapon&&n.Get("APS")!=b.Get("APS"))rows.Add("Attacks/sec   "+b.Get("APS")+" → "+n.Get("APS")+"  (in DPS)");
 if((skills==null||skills.Has("WeaponHit"))&&weapon&&(!b.Stats.ContainsKey("Physical DPS")||!n.Stats.ContainsKey("Physical DPS")))warnings.Add("Missing weapon totals");
 if(slot=="Weapon"&&Regex.IsMatch(n.Raw,@"Two Hand|Two-Hand|Bows|Staves|Quarterstaff"))warnings.Add("Check shield compatibility");
 var unrated=new List<string>();var unknown=new List<string>();var choices=new List<string>();
 var removed=Diff(b.Skills,n.Skills);var gained=Diff(n.Skills,b.Skills);
 bool skillChange=removed.Length+gained.Length>0;
 if(skillChange)warnings.Add("Skill change   "+(removed.Length==0?"None":string.Join(", ",removed))+" → "+(gained.Length==0?"None":string.Join(", ",gained)));
 foreach(int sign in new[]{1,-1}){
 var grants=sign==1?gained:removed;
 foreach(string line in Diff(sign==1?n.Other:b.Other,sign==1?b.Other:n.Other).Concat(grants.Select(x=>"Grants Skill: "+x))){
 choices.Add(line);double value;
 if(!Catalogue.Rating(p,line,out value)){
 if(skills==null&&combo&&Catalogue.OutsideCombo(line)){rows.Add("0 pts outside sword combo   "+(sign==1?"Gain ":"Lose ")+line);continue;}
 int category;bool conditional;
 if((skills!=null&&skills.Estimate(line,out category,out value,out conditional))||Catalogue.Estimate(line,out category,out value,out conditional)){
  double estimate=sign*value*(category==1?Priorities.Defence(p,line,two):1);
  if(combo&&Regex.IsMatch(line,"[Pp]arr(?:y|ied)|[Ss]hock|[Ll]ightning [Ss]kills|[Pp]rojectile [Dd]amage|[Bb]leeding"))estimate*=1.5;
  if(skills!=null&&(!skills.Has("WeaponHit")&&Regex.IsMatch(line,@"(?i)\bwith attacks\b")||!skills.Has("Caster")&&Regex.IsMatch(line,@"(?i)\bwith spells\b")))estimate=0;
  if(skills!=null&&category!=0)estimate*=skills.SupportFactor(line);
  if(skills!=null&&category==0)estimate*=skills.Weight(line)*tree.SpellFactor(line);
  impact.Count(line,category,estimate,combo);
  estimate*=Priorities.Scale(p,line,category);
  why.Add(estimate,(sign==1?"gain ":"lose ")+line);
  score+=estimate;total+=Math.Abs(estimate);sums[category]+=estimate;
  rows.Add(estimate.ToString("+0.##;-0.##;0")+" pts est.   "+(sign==1?"Gain ":"Lose ")+line);
  if(conditional&&!warnings.Contains("Check conditional estimates"))warnings.Add("Check conditional estimates");
  continue;
 }
 if(line.StartsWith("Grants Skill: ")){rows.Add(line+" (neutral until rated)");continue;}
 if(Catalogue.index.ContainsKey(Catalogue.Key(line))){unrated.Add((sign==1?"Gain ":"Lose ")+line);continue;}
 unknown.Add((sign==1?"New: ":"Lost: ")+line);continue;}
 double pts=sign*value;why.Add(pts,(sign==1?"gain ":"lose ")+line);score+=pts;total+=Math.Abs(pts);sums[2]+=pts;
 rows.Add(pts.ToString("+0.##;-0.##;0")+" pts custom   "+(sign==1?"Gain ":"Lose ")+line);
 }}
 if(unrated.Count>0)warnings.Add("Known effect needs rating   /   "+string.Join(" / ",unrated.Take(2))+(unrated.Count>2?" + more":""));
 bool special=n.Raw.Contains("Rarity: Unique")||b.Raw.Contains("Rarity: Unique");
 if(special)warnings.Add("Check unique interactions");
 if(n.Get("Jagged Ground on slam %")!=b.Get("Jagged Ground on slam %"))warnings.Add("Jagged Ground requires slams");
 if(n.Get("Life cost on kill")!=b.Get("Life cost on kill")||n.Get("Mana cost on kill")!=b.Get("Mana cost on kill"))warnings.Add("Check life and mana loss on kill");
 if(Regex.IsMatch(n.Raw,"Unmet|unmet|not met|unfulfilled",RegexOptions.IgnoreCase))warnings.Add("Check equip requirements");
 if((!p.Known||!p.ChaosKnown)&&n.Get("Chaos")<b.Get("Chaos"))warnings.Add("Check chaos resistance");if(!p.Known&&Elements.Any(e=>n.Get(e)<b.Get(e)))warnings.Add("Check resistance losses");if(unknown.Count>0)warnings.Add("Unscored: use Rate effects in Forge\n"+string.Join(" / ",unknown.Take(2))+(unknown.Count>2?" (+"+(unknown.Count-2)+" more in details)":""));
 string verdict=warnings.Count>0?"REVIEW":total==0&&rows.Count==0?"NO SCORED CHANGE":Math.Abs(score)<3||Math.Abs(score)<.15*total?"SIDEGRADE":score>0?"LIKELY UPGRADE":"LIKELY DOWNGRADE";
 string direction=total==0?"No weighted difference":Math.Abs(score)<3||Math.Abs(score)<.15*total?"Close trade":score>0?"Favours new item":"Favours equipped";
 if(n.Blocked||b.Blocked)direction="Provisional   /   verify active weapon set";
 if(unknown.Count>0||unrated.Count>0||skillChange)direction="Scored stats only   /   "+direction;
 if(unknown.Count==0&&warnings.Count>0&&verdict=="REVIEW"&&warnings.All(w=>w.StartsWith("Check Spirit")||w.StartsWith("Check Strength")||w.StartsWith("Check Dexterity")||w.StartsWith("Check Intelligence"))&&direction=="Favours equipped")verdict="LIKELY DOWNGRADE";

 string summary=Priorities.Summary(p)+(skills==null?"":"\n"+skills.Summary());
 string reason=why.Explain(verdict,warnings,gemRisk,removed,unknown.Count+unrated.Count,n.Raw==b.Raw,combo);
 string shortView=verdict+"   /   "+slot+"\n"+impact.Bar()+"\n"+reason+"\n"+n.Name+"  vs  "+b.Name+"\n"+direction+"\nWeighted change  "+Priorities.Number(score)+" pts   /   "+p.Focus+"\n"+string.Join("\n",warnings)+"\n"+string.Join("\n",shifts)+"\n"+(tree.count>0?"Tree "+tree.count+"   /   "+Priorities.Number(treeDiff)+" pts included\n":"")+string.Join("\n",rows)+(p.Known?"":"\nResistances inactive. Open character sheet and tap F7.");
 string setup=skills!=null&&!combo?"Ability estimates use tags and selected mechanics. Check conditional interactions.\n":combo?"Combo estimate. Physical hit weighting follows Charged Slash. Parry setup, bleeding, duration and lightning are prioritised. No guaranteed shock or conduit triggers.\n":two?"Two-handed comparison. One-handed hit bonuses excluded.\n":"One-handed melee estimate. Unspecified elemental damage gets no lightning bonus.\n";
 return shortView+"\n\nFULL DETAILS\n"+summary+"\nScore estimates before priorities. Elemental and lightning overlap damage.\n"+string.Join("   ",groups.Select((g,i)=>g+" "+Priorities.Number(sums[i])))+"\n"+(checkedTwo?"Set II assumes F7 was taken in set I and only the weapons change.\n":"")+setup+(combo&&weapon&&IsSword(n.Raw)&&IsSword(b.Raw)&&n.Get("APS")>0&&b.Get("APS")>0?Breakdown(n,b):"")+(!combo&&!two&&tree.count>0?tree.Summary()+"\n":"")+(tree.count==0&&p.Priorities.Count>0?"Build emphasis: "+string.Join(", ",p.Priorities)+"\n":"")+string.Join("\n",unknown.Concat(unrated))+"\n"+string.Join("\n",choices.Distinct().Select(x=>"Rate effect: "+x))+"\n\nMODIFIER CATALOGUE   /   "+Catalogue.index.Count+" patterns   /   "+Catalogue.source+"\nCandidate\n"+string.Join("\n",n.Matched)+"\nEquipped\n"+string.Join("\n",b.Matched)+Audit(n,b);
 }
}
#if VERIFY
// No native window, visibility changes, screen drawing or hotkeys in test builds.
sealed class Popup:IDisposable{
 public Bitmap Frame;
 public bool Visible,TopMost,ShowInTaskbar;
 public FormBorderStyle FormBorderStyle;
 public Color BackColor;
 public int frames,paints=0,shows,hides;
 public Action<string> trace;
 public Rectangle Bounds;
 public Size NativeSize(){return Bounds.Size;}
 public void Present(Bitmap next,Point dest){
  if(Frame!=null)Frame.Dispose();
  Frame=next;frames++;Bounds=new Rectangle(dest,next.Size);
  if(!Visible){Visible=true;shows++;if(trace!=null)trace("Show");}
 }
 public void Hide(){if(Visible){Visible=false;hides++;if(trace!=null)trace("Hide");}}
 public void Dispose(){if(Frame!=null)Frame.Dispose();Frame=null;}
}
#else
class Popup:Form{
 public Bitmap Frame;
 public bool layered=true;
 public int frames,paints,shows,hides;
 public Action<string> trace;
 protected override void OnVisibleChanged(EventArgs e){
  base.OnVisibleChanged(e);
  if(Visible)shows++;else hides++;
  if(trace!=null)trace(Visible?"Show":"Hide");
 }
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rectangle r);
 public Size NativeSize(){Rectangle r;if(!GetWindowRect(Handle,out r))return Size.Empty;return new Size(r.Width-r.X,r.Height-r.Y);}
 [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point dest,ref Size size,IntPtr source,ref Point origin,int key,IntPtr blend,int flags);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 bool Upload(Bitmap image,Point dest){
  IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bmp=IntPtr.Zero,prev=IntPtr.Zero;
  if(dc==IntPtr.Zero)return false;
  try{
   bmp=image.GetHbitmap();prev=SelectObject(dc,bmp);
   if(prev==IntPtr.Zero)return false;
   var origin=Point.Empty;var size=image.Size;
   return UpdateLayeredWindow(Handle,IntPtr.Zero,ref dest,ref size,dc,ref origin,0,IntPtr.Zero,4);
  }finally{
   if(prev!=IntPtr.Zero)SelectObject(dc,prev);
   if(bmp!=IntPtr.Zero)DeleteObject(bmp);
   DeleteDC(dc);
  }
 }
 public void Present(Bitmap next,Point dest){
  frames++;var old=Frame;Frame=next;
  try{
   if(layered&&!Upload(next,dest)){layered=false;RecreateHandle();}
   if(!layered)Bounds=new Rectangle(dest,next.Size);
   if(!Visible)Show();
   if(!layered)Invalidate();
  }finally{if(old!=null)old.Dispose();}
 }
 protected override void OnPaintBackground(PaintEventArgs e){if(Frame==null)base.OnPaintBackground(e);}
 public Popup(){DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;}
 protected override void OnPaint(PaintEventArgs e){paints++;if(Frame!=null)e.Graphics.DrawImageUnscaled(Frame,0,0);}
 protected override void Dispose(bool disposing){if(disposing&&Frame!=null){Frame.Dispose();Frame=null;}base.Dispose(disposing);}

 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080000A0;if(layered)p.ExStyle|=0x80000;return p;}}
}
#endif
partial class Forge:Form{
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]static extern uint GetClipboardSequenceNumber();
 static Color bg=Color.FromArgb(13,19,29),panel=Color.FromArgb(29,41,57),gold=Color.FromArgb(245,199,123),ink=Color.FromArgb(230,235,242);
 static string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ForgeAdvisor","profiles.json");
 JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32000000};
 Dictionary<string,Profile> db=new Dictionary<string,Profile>();
 Profile p;ComboBox profiles,focus,style,ring,key,position;CheckBox known;NumericUpDown[] res=new NumericUpDown[3];Label status;ListBox gear,history;TextBox result;Popup pop=new Popup();int example;Timer hide=new Timer{Interval=8500};bool loading,busy;
 CheckBox comboBox;
 static string[] slots={"Weapon","2H weapon","Shield","Helmet","Body","Gloves","Boots","Belt","Amulet","Ring 1","Ring 2"};
 T Place<T>(T c,int x,int y,int w,int h) where T:Control{c.SetBounds(x,y,w,h);c.BackColor=panel;c.ForeColor=ink;host.Controls.Add(c);return c;}
 Label Caption(string s,int x,int y,int w,int size=10){var l=Place(new Label{Text=s,Font=Px(size+3,true)},x,y,w,size==10?21:size*2+8);l.BackColor=bg;l.ForeColor=gold;return l;}
 ComboBox Box(string[] a,int x,int y,int w){var c=Place(new ComboBox{Font=Px(14),DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},x,y,w,30);c.DrawMode=DrawMode.OwnerDrawFixed;c.ItemHeight=21;c.DrawItem+=(o,e)=>DrawRow(c,e,e.Index<0?c.Text:c.Items[e.Index].ToString());c.Items.AddRange(a);c.SelectedIndex=0;return c;}
 void Btn(string s,int x,int y,int w,Action a){ActionBtn(s,x,y,w,a);}
 void Safe(Action a){try{a();}catch(Exception ex){status.Text=ex.Message;}}
 public Forge(bool test=false){
 Header();
 if(!test&&File.Exists(file))db=json.Deserialize<Dictionary<string,Profile>>(File.ReadAllText(file));
 bool firstUse=db.Count==0&&!test;
 if(db.Count==0)db["Duelist"]=new Profile();
 Equipment();
 comboBox.CheckedChanged+=(o,e)=>{if(!loading&&p!=null){p.Combo=comboBox.Checked;style.Enabled=!comboBox.Checked;Settings();status.Text=p.Combo==true?"Combo active. Save your two-handed sword and Parry shield separately.":"Standard scoring active.";}};
 pop.trace=Record;
 InitAdvice(test);gear.DrawMode=DrawMode.OwnerDrawFixed;gear.DrawItem+=(o,e)=>DrawGear(e);StyleList(history);gear.ItemHeight=history.ItemHeight=24;BuildPrefs();Planner();
 history.SelectedIndexChanged+=(o,e)=>{if(history.SelectedIndex>=0)ShowText(p.Log[history.SelectedIndex]);};
 profiles.SelectedIndexChanged+=(o,e)=>LoadProfile();
 foreach(var c in new[]{focus,style,ring})c.SelectedIndexChanged+=(o,e)=>Settings();
 known.CheckedChanged+=(o,e)=>Settings();
 pop.FormBorderStyle=FormBorderStyle.None;pop.TopMost=true;pop.ShowInTaskbar=false;pop.BackColor=bg;
 position.SelectedIndexChanged+=(o,e)=>{CancelOffer();hide.Stop();pop.Hide();};
 hide.Tick+=(o,e)=>{hide.Stop();long left=expires-clock.ElapsedMilliseconds;if(left>0){hide.Interval=(int)left;hide.Start();return;}pop.Hide();};
 thumbTimer.Tick+=(o,e)=>ThumbTick();key.SelectedIndexChanged+=(o,e)=>Bind();if(!test)Shown+=(o,e)=>Bind();FormClosed+=(o,e)=>{hints.Dispose();focus.Dispose();style.Dispose();key.Dispose();position.Dispose();thumbTimer.Dispose();UnregisterHotKey(Handle,19);UnregisterHotKey(Handle,20);CancelOffer();offerTimer.Dispose();UnregisterHotKey(Handle,18);UnregisterHotKey(Handle,13);UnregisterHotKey(Handle,14);UnregisterHotKey(Handle,16);guideTimer.Dispose();coach.Dispose();if(exampleCard.Image!=null)exampleCard.Image.Dispose();hide.Dispose();DisposeTrees();pop.Dispose();};
 var last=db.FirstOrDefault(x=>x.Value.GuideLast).Key;
 if(last!=null)profiles.SelectedItem=last;
 LoadProfile();InitGuide();MakeSkills();if(firstUse)OpenGuide();
 }
 void RateEffects(){
 var options=result.Lines.Where(l=>l.StartsWith("Rate effect: ")).Select(l=>l.Substring(13)).Concat(p.Custom.Keys).Distinct().ToArray();
 if(options.Length==0){status.Text="Run a new comparison first. Only unknown effects and granted skills need ratings.";return;}
 using(var d=new Form{Text="Rate effects   /   "+profiles.Text,ClientSize=new Size(660,215),StartPosition=FormStartPosition.CenterParent,Font=Font}){
 var list=new ComboBox{Left=16,Top=14,Width=628,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=880};
 var label=new Label{Left=16,Top=53,Width=628,Height=52};
 var points=new NumericUpDown{Left=16,Top=110,Width=110,Minimum=-1000,Maximum=1000,DecimalPlaces=2};
 var ok=new Button{Text="Save rating",Left=375,Top=106,Width=130,Height=34,DialogResult=DialogResult.OK};
 var reset=new Button{Text="Remove rating",Left=515,Top=106,Width=129,Height=34,DialogResult=DialogResult.Retry};
 var family=new CheckBox{Left=135,Top=108,Width=230,Height=30,Text="Scale across rolls"};
 var hint=new Label{Left=16,Top=151,Width=628,Height=60,Text="Enter utility points for this roll. Scaling applies the same points per unit to other rolls. Roll entries show points per unit. Recheck with F8."};
 d.Controls.AddRange(new Control[]{list,label,points,ok,reset,hint,family});points.DecimalPlaces=4;list.Items.AddRange(options);
 list.SelectedIndexChanged+=(o,e)=>{double v,roll;bool exact=p.Custom.TryGetValue(list.Text,out v);
 family.Enabled=!list.Text.StartsWith("Roll: ")&&Catalogue.Single(list.Text,out roll)&&!list.Text.StartsWith("Grants Skill:");
 family.Checked=family.Enabled&&!exact&&p.Custom.ContainsKey(Catalogue.Family(list.Text));
 reset.Enabled=exact||family.Checked;if(family.Checked)Catalogue.Rating(p,list.Text,out v);
 points.Value=(decimal)Math.Max(-1000,Math.Min(1000,v));label.Text=list.Text;};list.SelectedIndex=0;
 var answer=d.ShowDialog(this);double unit=1;string rating=list.Text;
 if(family.Checked&&Catalogue.Single(list.Text,out unit))rating=Catalogue.Family(list.Text);
 if(answer==DialogResult.OK){p.Custom[rating]=(double)points.Value/unit;if(family.Checked)p.Custom.Remove(list.Text);}
 else if(answer==DialogResult.Retry)p.Custom.Remove(rating);else return;
 Save();LiveBuild(true);
 }}
 void Bind(){BindBag();UnregisterHotKey(Handle,13);BindAdvice();UnregisterHotKey(Handle,16);bool treeOK=treeKeyOK=key.Text=="Off"||RegisterHotKey(Handle,16,0x4000,(uint)Keys.F5);scanState.Text=key.Text=="Off"?"F7 disabled. Select a check key to enable it.":scanHint;generation++;pop.Hide();UnregisterHotKey(Handle,14);resKeyOK=key.Text!="Off"&&RegisterHotKey(Handle,14,0x4000,(uint)Keys.F7);if(key.Text!="Off"&&!resKeyOK)scanState.Text="F7 unavailable. Close other apps using F7 and reopen Forge.";UnregisterHotKey(Handle,13);checkKeyOK=key.Text!="Off"&&RegisterHotKey(Handle,13,0x4000,(uint)(Keys)Enum.Parse(typeof(Keys),key.Text));status.Text=key.Text=="Off"?"Hotkey disabled.":checkKeyOK?KeysHint():"Key unavailable. Choose another key.";if(!treeOK)status.Text="F5 unavailable. Close the other application using F5."; }
 void Settings(){if(loading||p==null)return;CancelOffer();generation++;p.Chaos=(int)chaos.Value;p.Focus=focus.Text;p.Style=style.Text;p.Ring=ring.Text;p.Known=known.Checked;p.Res=res.Select(x=>(int)x.Value).ToArray();Safe(Save);if(!testing&&!guiding){hide.Stop();pop.Hide();LiveBuild(true);}}
 void Save(){Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".tmp",json.Serialize(db));if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);}
 void NewProfile(){using(var d=new Form{Text="New character",ClientSize=new Size(320,90),StartPosition=FormStartPosition.CenterParent}){
 var t=new TextBox{Left=12,Top=12,Width=290,MaxLength=32};var ok=new Button{Text="Create",DialogResult=DialogResult.OK,Left=225,Top=50};d.Controls.Add(t);d.Controls.Add(ok);d.AcceptButton=ok;if(d.ShowDialog(this)!=DialogResult.OK)return;var name=t.Text.Trim();if(name==""||db.ContainsKey(name))return;db[name]=new Profile();profiles.Items.Add(name);profiles.SelectedItem=name;Save();}}
 void LoadProfile(){StopBag();CancelOffer();revert.Enabled=false;editingPath=false;mapping=false;scanState.Text=scanHint;generation++;if(IsHandleCreated){pop.Hide();}loading=true;p=db[profiles.Text];var chosen=global::Skills.Of(p);if(chosen!=null)p.Combo=chosen.Conduit;if(p.Rank==null||p.Share==null||p.Rank.Length!=3||p.Share.Length!=3||p.Rank.Distinct().Count()!=3||p.Rank.Any(t=>!Priorities.names.Contains(t))||p.Share.Any(t=>t<1||t>100)||p.Share.Sum()!=100){p.Rank=Priorities.Default();p.Share=new[]{50,30,20};if(profiles.Text=="Duelist")p.Focus="Top 3";}if(!p.Combo.HasValue)p.Combo=profiles.Text=="Duelist";if(p.Abilities==null&&p.Combo==true)p.Abilities=Ability.combo.ToArray();comboBox.Checked=p.Combo==true;style.Enabled=!comboBox.Checked;chaos.Value=p.Chaos;focus.SelectedItem=p.Focus;style.SelectedItem=p.Style;ring.SelectedItem=p.Ring;known.Checked=p.Known;for(int i=0;i<3;i++)res[i].Value=p.Res[i];loading=false;RefreshLists();
 Rail(false);WelcomeGear();if(!string.IsNullOrEmpty(p.LastCandidate))LiveBuild(true);}
 void WelcomeGear(){
  ShowText("Check an item\n\n"+(key.Text=="Off"?"Hotkeys are off. Copy an item in game, then choose Compare copied item.":"Hover over an item in PoE2 and hold "+key.Text+" briefly.")+"\nForge compares it with the gear saved for this character.\n\nSave equipped gear\nPress Ctrl+C over an equipped item, then click Save copied gear.\nGuided setup walks you through every slot.\n\nReview a previous check\nSelect Recent checks, then pick an item from the list.");
 }
 void RefreshLists(){gear.Items.Clear();foreach(string s in slots)gear.Items.Add("  "+s+"   /   "+(p.Gear.ContainsKey(s)?new Item(p.Gear[s],s).Name:"—"));history.Items.Clear();foreach(string l in p.Log)history.Items.Add(l.Split('\n')[0]);SummaryStrip();}
 void ShowText(string s){
  result.Text=s.Replace("\r","").Replace("\n",Environment.NewLine);
  Present(s);
 }
 void ReadItem(bool save,string tag=null,string copied=null){CancelOffer();string input=copied??Clipboard.GetText();
 if(!save&&copied==null){var gem=GemInfo.Parse(input);if(gem!=null){ShowText(gem.Display+"\n"+gem.Review(p)+"\n\n"+input);return;}}
 Item n=new Item(input);string slot=n.Target(p);
 if(save){generation++;undo.Remove(p);previous=null;revert.Enabled=false;p.Gear[slot]=n.Raw;known.Checked=false;status.Text="Saved "+n.Name+" in "+slot+". Press F7 on your character sheet after gear changes.";ShowText(n.Raw);}
 else{
 string detail=Item.Compare(p,n,slot);p.LastCandidate=n.Raw;if(prefs.Visible)LiveBuild(false);
 string brief=detail.Split(new[]{"\n\nFULL DETAILS"},StringSplitOptions.None)[0];
 var extra=new List<string>();
 if(tag!=null&&Offer(n,slot,GetForegroundWindow()))extra.Add(Question());
 if(p.Combo==true&&Watch(n.Name)!=null)extra.Add("WATCHLIST   /   "+Watch(n.Name));
 if(extra.Count>0){
  var parts=brief.Split('\n').ToList();
  parts.Insert(parts.Count>=4&&parts[3].StartsWith("Why   ")?4:1,string.Join("\n",extra));
  brief=string.Join("\n",parts);
 }
 ShowText((pending==null?"":Question()+"\n")+detail);
 Overlay(brief,false,tag??"MANUAL");
 if(!p.Gear.ContainsKey(slot)){Save();return;}
 if(p.Log.Count>0&&p.Log[0].EndsWith("\n"+detail,StringComparison.Ordinal)){status.Text=pending==null?KeysHint():status.Text;Save();return;}
 p.Log.Insert(0,DateTime.Now.ToString("dd MMM HH:mm:ss")+"  "+n.Name+"\n"+detail);if(p.Log.Count>40)p.Log.RemoveAt(40);}
 RefreshLists();Save();if(save)LiveBuild(true);}
 void Import(){using(var d=new OpenFileDialog{Filter="PoB XML|*.xml"}){if(d.ShowDialog()!=DialogResult.OK)return;
 var reader=new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=8000000};
 XElement items;using(var r=System.Xml.XmlReader.Create(d.FileName,reader))items=XDocument.Load(r).Root.Element("Items");
 if(items==null)throw new Exception("No PoB items found.");
 var loaded=ParseGear(items);ConfirmGear(loaded);}}
 static Dictionary<string,string> ParseGear(XElement items){var set=items.Elements("ItemSet").FirstOrDefault(a=>(string)a.Attribute("id")== (string)items.Attribute("activeItemSet"))??items.Element("ItemSet")??items;
 var loaded=new Dictionary<string,string>();
 foreach(var entry in set.Elements("Slot")){
 string name=(string)entry.Attribute("name")??"";string slot=name=="Weapon 1"?"Weapon":name=="Weapon 2"?"Shield":name=="Body Armour"?"Body":name;
 if(!slots.Contains(slot))continue;
 var el=items.Elements("Item").FirstOrDefault(a=>(string)a.Attribute("id")== (string)entry.Attribute("itemId"));if(el==null)continue;
 var item=new Item(string.Join("\n",el.Nodes().OfType<XText>().Select(x=>x.Value)),slot);loaded[slot]=item.Raw;}
 return loaded;} void ConfirmGear(Dictionary<string,string> loaded){if(loaded.Count==0)throw new Exception("No supported slots found.");
 if(MessageBox.Show("Replace saved gear with "+loaded.Count+" slots from this build? Main weapon set only. Raw PoB modifiers may lack base stats. For accurate item totals use Ctrl+C in game.","Import gear",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 generation++;undo.Remove(p);previous=null;revert.Enabled=false;if(p.Gear.ContainsKey("2H weapon")&&!loaded.ContainsKey("2H weapon"))loaded["2H weapon"]=p.Gear["2H weapon"];p.Gear=loaded;known.Checked=false;RefreshLists();Save();LiveBuild(true);status.Text="Imported gear only. Verify totals using in-game copies.";}
 static string Sample(int v){return "Item Class: Shields\nRarity: Rare\n"+(v==0?"Iron Guard":"Dawn Ward")+"\nTower Shield\n--------\nBlock chance: 25%\nArmour: "+(300+v*200)+"\n--------\n+"+(45+v*40)+" to maximum Life\n+"+(20-v*10)+"% to Fire Resistance";}
 readonly Font titleFont=new Font("Segoe UI",18,FontStyle.Bold,GraphicsUnit.Pixel), normal=new Font("Segoe UI",16,GraphicsUnit.Pixel),strong=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel);
 void Demo(){CancelOffer();
 int mode=example++%4;
 var q=new Profile{Known=true,Res=new[]{mode==0?80:100,75,75}};
 q.Gear["Shield"]=Sample(mode==2?1:0);
 string item=Sample(mode==2?0:1);
 if(mode==0)item=item.Replace("500","150").Replace("85 to","35 to")+"\nAdds 3 to 16 Lightning Damage to Attacks\n8% increased Attack Speed";
 if(mode==3)item=item.Replace("500","310").Replace("85 to","46 to");
 var s=Item.Compare(q,new Item(item),"Shield");
 ShowText("EXAMPLE   /   no gear changed\n"+s);Overlay(s.Split(new[]{"\n\nFULL DETAILS"},StringSplitOptions.None)[0],true);
 }
 readonly Queue<string> activity=new Queue<string>();
 void Record(string what){
  if(activity.Count>=80)activity.Dequeue();
  activity.Enqueue(DateTime.Now.ToString("HH:mm:ss.fff")+"   "+what);
 }
 void ShowActivity(){
  ShowText("OVERLAY LOG   /   Current session\n"+checks+" game checks   /   "+pop.frames+" frames   /   "+pop.paints+" paints\n"+pop.shows+" shows   /   "+pop.hides+" hides\nRepeated paints can come from Windows.\nNewest event first. Select text to copy.\n\n"+string.Join("\n",activity.Reverse()));
 }
 string shownText;bool shownDemo;long expires;
 void Overlay(string s,bool demo=false,string tag=null){
 if(guiding){GuideMessage(s);return;}
 if(position.Text=="Main window only")return;
 if(pop.Visible&&shownText==s&&shownDemo==demo){
  if(pending!=null&&s.Contains("Did you swap")){
   hide.Stop();expires=pending.until;hide.Interval=Math.Max(1,(int)(expires-clock.ElapsedMilliseconds));hide.Start();
  }
  Record("Unchanged frame kept");return;
 }
 hide.Stop();
 hide.Interval=collecting?1800:s.Contains("Did you swap")?20000:s.StartsWith("BUILD CHECK")?16000:s.Contains("Skill change")?13000:8500;var lines=s.Replace("\r","").Split('\n');
 var parts=lines[0].Split(new[]{"   /   "},StringSplitOptions.None);
 string verdict=parts.Length==2?parts[0]:"CHECK ITEM";
 var up=Color.FromArgb(70,237,155);var down=Color.FromArgb(255,108,118);
 var tone=Color.FromArgb(145,200,253);string icon="?";
 switch(verdict){
 case "BUILD CHECK":tone=up;icon="+";break;
 case "SAVED":tone=up;icon="✓";break;
 case "NO CHANGE":tone=gold;icon="!";break;
 case "LIKELY UPGRADE":tone=up;icon="▲";break;
 case "LIKELY DOWNGRADE":tone=down;icon="▼";break;
 case "SIDEGRADE":tone=Color.FromArgb(255,225,91);icon="↔";break;
 case "REVIEW":tone=Color.FromArgb(255,164,66);icon="!";break;
 case "NO SCORED CHANGE":icon="=";break;
 }
 var a=Screen.FromPoint(Cursor.Position).WorkingArea;
 int limit=Math.Max(220,a.Height-48), y=62;
 var flags=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl;
 var rows=new List<Tuple<string,Font,Color,Rectangle>>();
 var content=lines.Skip(parts.Length==2?1:0).Where(l=>!String.IsNullOrWhiteSpace(l)).ToList();
 bool metrics=lines.Length>=3&&lines[1].Contains(" Damage ")&&lines[1].Contains("   |   ")&&lines[2].Contains(" Elemental ")&&lines[2].Contains("   |   ");
 if(metrics){content.RemoveRange(0,2);y+=86;}
 if(parts.Length==2)content.Insert(0,(demo?"EXAMPLE    /    ":"")+parts[1].ToUpperInvariant());
 if(content.Count==0)content.Add("No details available. Copy the item again.");
 foreach(string line in content){
 bool first=y==(metrics?148:62)&&parts.Length==2;
 bool plus=line.StartsWith("+"),minus=line.StartsWith("-");
 if(Regex.IsMatch(line,@"\(-[\d.]+ pts\)")){plus=false;minus=true;}
 else if(Regex.IsMatch(line,@"\(\+[\d.]+ pts\)")){plus=true;minus=false;}
 bool warning=line.StartsWith("Did you swap")||line.StartsWith("Press F")||line.StartsWith("WATCH")||line.StartsWith("GEAR TARGETS")||line.StartsWith("CAP LOST")||line.StartsWith("Skill change")||line=="Gear checks"||line.StartsWith("On kill")||line.StartsWith("Known effect")||line.StartsWith("Unscored")||line.Contains("drops to")||line.StartsWith("Check ")||line.Contains("not configured")||line.StartsWith("Missing ")||line.StartsWith("PoB ");
 bool explanation=line.StartsWith("Why   ");
 var font=first||plus||minus||warning||explanation?strong:normal;
 var color=explanation?(line.StartsWith("Why   Check")?gold:tone):line.StartsWith("Did you swap")||line.StartsWith("Press F")?teal:line.StartsWith("CAP LOST")?down:first?tone:plus?up:minus?down:warning?gold:ink;
 int ht=TextRenderer.MeasureText(line,font,new Size(396,limit),flags).Height+2;
 if(y+ht>limit-50){rows.Add(Tuple.Create("See full comparison in Forge",strong,gold,new Rectangle(17,y,396,27)));y+=29;break;}
 rows.Add(Tuple.Create(line,font,color,new Rectangle(17,y,396,ht)));
 y+=ht+(line.StartsWith("Weighted")?12:4);
 }
 int h=Math.Min(limit,y+14);
 var next=new Bitmap(430,h);
 using(var g=Graphics.FromImage(next)){
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;g.Clear(tone);
 using(var brush=new SolidBrush(bg))g.FillRectangle(brush,3,49,424,h-52);
 TextRenderer.DrawText(g,icon+"    "+verdict,titleFont,new Rectangle(16,0,410,49),bg,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
 if(tag!=null)TextRenderer.DrawText(g,tag,strong,new Rectangle(305,0,110,49),bg,TextFormatFlags.VerticalCenter|TextFormatFlags.Right|TextFormatFlags.SingleLine);
 if(metrics){
  using(var small=Px(12,true)){
   for(int i=0;i<2;i++){
    var cells=lines[i+1].Split(new[]{"   |   "},StringSplitOptions.None);
    for(int j=0;j<2;j++){
     string cell=cells[j];var c=cell.StartsWith("▲")?up:cell.StartsWith("▼")?down:ink;
     int left=9+j*207,top=55+i*31;
     using(var brush=new SolidBrush(Color.FromArgb(26,c)))g.FillRectangle(brush,left,top,204,29);
     TextRenderer.DrawText(g,cell,strong,new Rectangle(left+5,top,195,29),c,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
    }
   }
   TextRenderer.DrawText(g,"EST. POINTS    /    BEFORE PRIORITY WEIGHTS",small,new Point(16,119),Color.Silver);
  }}
 foreach(var row in rows)TextRenderer.DrawText(g,row.Item1,row.Item2,row.Item4,row.Item3,flags);
 }
 Record("Frame "+(pop.frames+1)+"   "+(tag??(demo?"Demo":parts.Last()))+"   "+verdict);
 pop.Present(next,new Point(position.Text.Contains("right")?a.Right-452:a.Left+22,position.Text.Contains("Top")?a.Top+22:a.Bottom-h-22));
 shownText=s;shownDemo=demo;expires=clock.ElapsedMilliseconds+hide.Interval;hide.Start();
 }

 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int keyCode);
 [DllImport("user32.dll")] static extern int GetMessageTime();
 static bool Down(int vk){return (GetAsyncKeyState(vk)&0x8000)!=0;}
 static bool Modified(){return Down(16)||Down(17)||Down(18)||Down(91)||Down(92);}
 int generation,checks;
 long nextScan;
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly PressGate gate=new PressGate();
 class PressGate{
  long start,allowAfter;bool holding;
  public bool Begin(long now,int age,bool down){
   if(holding||!down||age<0||age>150||now<allowAfter)return false;
   start=now;holding=true;return true;
  }
  public bool Finish(long now,bool valid){
   if(!holding)return false;
   holding=false;long ms=now-start;
   bool ok=valid&&ms>=180&&ms<=1600;
   allowAfter=now+(ok?1000:180);
   return ok;
  }
 }
 protected override void WndProc(ref Message m){
  if(m.Msg!=0x312){base.WndProc(ref m);return;}
  if(busy&&collecting&&!IsDisposed&&m.WParam.ToInt32()==19&&IsGame(GetForegroundWindow())){StopBag();status.Text="Collection stopped.";return;}
  if(busy||key.Text=="Off"||IsDisposed)return;
  int vk=(int)((m.LParam.ToInt64()>>16)&65535);
  if((m.LParam.ToInt64()&15)!=0)return;
  int age=unchecked(Environment.TickCount-GetMessageTime());
  int hotId=m.WParam.ToInt32();
  if(skillsPage!=null&&skillsPage.Visible)return;
  if(guideOpen){if(guiding&&age>=0&&age<=250&&!Modified())Safe(()=>GuideKey(hotId,vk,age));return;}
  if(hotId==19&&vk==(int)Keys.F11&&age>=0&&age<=250&&!Modified()&&bagKey){ToggleBag();return;}
  if(collecting){
   if(age<0||age>220||Modified())return;
   if(hotId==20&&calKey&&vk==(int)Keys.F6)Corners();
   if(hotId==13&&key.Text==((Keys)vk).ToString())Collect();
   return;
  }
  switch(hotId){
   case 17:case 18:
    if(age<0||age>300||Modified())break;
    Safe(()=>{
     var game=GetForegroundWindow();
     if(!IsGame(game))return;
     if(hotId==17&&vk==(int)confirmKey&&armed)ConfirmSwap(game);
     else if(hotId==18&&vk==(int)adviceKey&&adviceReady)Recommendations(true);
    });break;
   case 13:if(key.Text==((Keys)vk).ToString()&&gate.Begin(clock.ElapsedMilliseconds,age,Down(vk)))Check(vk);break;
   case 16:if(vk==(int)Keys.F5&&age>=0&&age<=300&&clock.ElapsedMilliseconds>=nextScan){CancelOffer();nextScan=clock.ElapsedMilliseconds+1000;CaptureTree();}break;
   case 14:if(vk==(int)Keys.F7&&age>=0&&age<=300&&clock.ElapsedMilliseconds>=nextScan){CancelOffer();nextScan=clock.ElapsedMilliseconds+1000;Scan();}break;
   
  }
 }
 async void Check(int vk){
  busy=true;int version=generation;var w=GetForegroundWindow();long started=clock.ElapsedMilliseconds;
  string tag=null;
  try{
   if(!IsGame(w)||Modified())return;
   while(Down(vk)){
    if(IsDisposed||version!=generation||GetForegroundWindow()!=w||Modified()||clock.ElapsedMilliseconds-started>1600)return;
    await System.Threading.Tasks.Task.Delay(15);
   }
   if(IsDisposed||version!=generation||GetForegroundWindow()!=w||Modified()||!IsGame(w))return;
   if(!gate.Finish(clock.ElapsedMilliseconds,true)){
    if(guiding){feedback="Hold "+key.Text+" a little longer, then release over the equipped item.";RenderGuide();}return;
   }
   CancelOffer(true);uint seq=GetClipboardSequenceNumber();
   if(GetForegroundWindow()!=w||Down(vk)||Modified())return;
   tag=key.Text+"  #"+(++checks);Record("Accepted "+tag);
   status.Text="Last game check    "+tag+"    /    "+DateTime.Now.ToString("HH:mm:ss")+"    /    Hold briefly and release to compare.";
   SendKeys.SendWait("^c");
   await System.Threading.Tasks.Task.Delay(240);
   if(IsDisposed||version!=generation||GetForegroundWindow()!=w)return;
   if(seq==GetClipboardSequenceNumber())throw new Exception("No new copy. Hover an item and retry.");
   string copy=Clipboard.GetText();
   if(guiding)GuideItem(copy);
   else if(GemInfo.Parse(copy)!=null){
    var gem=GemInfo.Parse(copy);var help=gem.Review(p);ShowText(gem.Display+"\n"+help+"\n\n"+copy);Overlay(gem.kind.ToUpperInvariant()+"   /   "+gem.Display+"\n"+string.Join("\n",help.Split('\n').Take(6)),false,tag);
   }else ReadItem(false,tag,copy);
  }catch(Exception ex){if(tag!=null&&!IsDisposed&&version==generation&&GetForegroundWindow()==w){
 status.Text=tag+"   /   "+ex.Message;
 Overlay(ex.Message,false,tag);
 }}
  finally{if(!IsDisposed&&pending==null&&shownText!=null&&shownText.Contains("Did you swap")&&pop.Visible)pop.Hide();gate.Finish(clock.ElapsedMilliseconds,false);busy=false;}
 }
#if !VERIFY
 [STAThread]static void Main(string[] args){Application.EnableVisualStyles();if(args.Length>0&&args[0]=="test")return;bool first;using(var mutex=new System.Threading.Mutex(false,@"Local\ForgeAdvisorSingleInstance",out first)){
 if(!first){MessageBox.Show("Forge is already running. Close the other window first.");return;}
 Application.Run(new Forge());}}
#else
 [STAThread]static void Main(){Application.EnableVisualStyles();Test();}
 static void Test(){
 ExplainTests();CollectionTests();CheckLinks();ScenarioChecks();Item.EquipmentTests();PassiveAudit();TestAbilities();TestBuildChanges();GuideTests();TestAdvice();TestPriorities();PlanTests();
 var gate=new PressGate();
 if(gate.Begin(0,0,false)||gate.Begin(0,300,true))throw new Exception("up or stale");
 for(int i=0;i<6;i++){long start=i*300;if(gate.Begin(start,0,true)&&gate.Finish(start+50,true))throw new Exception("short pulse");}
 if(!gate.Begin(2000,0,true)||gate.Begin(2200,0,true)||!gate.Finish(2300,true)||gate.Finish(2301,true))throw new Exception("repeat");
 for(int i=0;i<6;i++)if(gate.Begin(2350+150*i,0,true))throw new Exception("burst");
 if(!gate.Begin(3400,0,true)||gate.Finish(3700,false))throw new Exception("focus");
 if(!gate.Begin(4000,0,true)||gate.Finish(6000,true))throw new Exception("stuck");
 if(!gate.Begin(6400,0,true)||!gate.Finish(6700,true))throw new Exception("rearm");
 Console.WriteLine("Press gate PASS");
 using(var f=new Forge(true)){f.Demo();if(!f.result.Text.Contains("70%"))throw new Exception("Demo");int j=0;foreach(var verdict in new[]{"REVIEW","LIKELY UPGRADE","LIKELY DOWNGRADE","SIDEGRADE"}){
 if(j>0)f.Demo();
 if(!f.result.Text.Contains(verdict)||f.pop.Frame==null)throw new Exception(verdict);
 j++;
 }
 for(int cycle=0;cycle<24;cycle++){
 if(cycle%2==0)f.pop.Hide();
 f.Overlay("REVIEW   /   Shield\nTest Shield vs Equipped\nWeighted change +3 pts\n+20 Life\n-10 Fire resistance %\nFire drops to 70%\nUnscored: "+new string('X',3000));
 Application.DoEvents();
 if(!f.pop.Visible||f.pop.Frame.Height>Screen.FromPoint(Cursor.Position).WorkingArea.Height)throw new Exception("layout");
 using(var bmp=(Bitmap)f.pop.Frame.Clone()){
 int hits=0;
 for(int y=60;y<bmp.Height-10;y++)for(int x=12;x<415;x++)if(bmp.GetPixel(x,y).R>200)hits++;
 if(hits<200)throw new Exception("Empty review body");
 }
 f.Demo();
 }
 f.Overlay("LIKELY DOWNGRADE   /   Shield\nNew vs Equipped\n-10 Life",false,"F8  #12");
 if(typeof(Form).IsAssignableFrom(f.pop.GetType())||Application.OpenForms.Count!=0)throw new Exception("Visible test surface");
 var same=f.pop.Frame;long until=f.expires;
 for(int r=0;r<50;r++)f.Overlay("LIKELY DOWNGRADE   /   Shield\nNew vs Equipped\n-10 Life",false,"F8  #"+(r+13));
 if(!object.ReferenceEquals(f.pop.Frame,same)||until!=f.expires||!f.pop.Visible)throw new Exception("duplicate redraw");
 Console.WriteLine("Duplicate guard PASS. Memory only");
 f.position.SelectedIndex=4;f.Overlay("No corner");
 if(f.pop.Visible||f.hide.Enabled)throw new Exception("mute");
 f.position.SelectedIndex=0;f.Overlay("Resume");
 if(!f.pop.Visible||!f.hide.Enabled)throw new Exception("resume");
 for(int i=0;i<40;i++){
 if(i%4==0)f.pop.Hide();var text="REVIEW   /   Shield\nRapid replacement "+i+new string('\n',1)+new string('X',i*9+1);
 f.Overlay(text);Application.DoEvents();
 if(!f.pop.Visible||f.pop.NativeSize()!=f.pop.Frame.Size||f.shownText!=text)throw new Exception("replacement "+i+" "+f.pop.Visible+" "+f.pop.NativeSize()+" "+f.pop.Frame.Size+" "+f.pop.Bounds);
 }
 Console.WriteLine("40 replacements PASS");
 f.hide.Stop();f.pop.Dispose();}
 var q=new Profile{Known=true,Res=new[]{100,90,90}};q.Gear["Shield"]=Sample(0);
 if(!Item.Compare(q,new Item(Sample(1)),"Shield").StartsWith("LIKELY U"))throw new Exception("upgrade");
 var sword=new Item("Item Class: One Hand Swords\nRarity: Rare\nSteel\nSabre\n--------\nPhysical Damage: 100-200 (augmented)\nAttacks per Second: 1.50 (augmented)\n--------\n100% increased Physical Damage");
 if(sword.Get("Physical DPS")!=225||sword.Other.Count!=0)throw new Exception("dps");
 var ring=new Item("Item Class: Rings\nRarity: Normal\nGold Ring\n--------\n+12% to all Elemental Resistances\n+15% to Fire and Cold Resistances");
 if(ring.Get("Fire")!=27||ring.Get("Lightning")!=12)throw new Exception("res");
  q.Gear["Shield"]=Sample(1);
 if(!Item.Compare(q,new Item(Sample(0)),"Shield").StartsWith("LIKELY D"))throw new Exception("downgrade");
 if(!Item.Compare(q,new Item(Sample(1)+"\nGrants a special skill"),"Shield").StartsWith("REVIEW"))throw new Exception("unknown");
 if(!Item.Compare(q,ring,"Ring 2").StartsWith("NO BASELINE"))throw new Exception("missing");
 var js=new JavaScriptSerializer();if(js.Deserialize<Profile>(js.Serialize(q)).Gear["Shield"]!=Sample(1))throw new Exception("persist");
 try{new Item("wrong clipboard");throw new Exception("accepted");}catch(Exception e){if(e.Message=="accepted")throw;}
 var sample=XElement.Parse("<Items activeItemSet='2'><Item id='3'>Rarity: Rare\nMy Shield\nTower Shield\n+50 to maximum Life</Item><ItemSet id='1'/><ItemSet id='2'><Slot name='Weapon 2' itemId='3'/></ItemSet></Items>");
 if(new Item(ParseGear(sample)["Shield"],"Shield").Get("Life")!=50)throw new Exception("import");
 if(ParseSheet(new[]{"Character","Fire 10%"})!=null||ParseSheet(new[]{"Fire 11%","Cold -5%","Lightning 75% (114%)","Chaos 8%"})[1]!=-5)throw new Exception("panel");
 if(Value("75% (113%)")!=113||Value("-18%")!=-18||Value("75%")!=75||Value("75% (12%)")!=null)throw new Exception("parse");
 using(var shot=new Bitmap(1024,620)){
 var regions=new List<int>{1024,620};
 using(var g=Graphics.FromImage(shot))using(var font=new Font("Segoe UI",28,GraphicsUnit.Pixel)){
 g.Clear(Color.Black);
 for(int i=0;i<4;i++){
 var y=60+i*90;
 g.DrawString(names[i]+" Resistance",font,Brushes.White,20,y);
 g.DrawString(new[]{"75% (113%)","64%","39%","12%"}[i],font,Brushes.White,310,y);
 regions.AddRange(new[]{300,y-5,200,50});}}
 foreach(var map in new[]{regions.ToArray(),null}){
 var read=System.Threading.Tasks.Task.Run(()=>Extract(shot,map)).GetAwaiter().GetResult();
 if(read==null||!read.SequenceEqual(new[]{113,64,39,12})){Console.WriteLine(string.Join(" / ",System.Threading.Tasks.Task.Run(()=>Reader.Read(shot)).Result));throw new Exception(map==null?"auto":"map");}
 Console.WriteLine(Describe(read));}}
 ScanTests();Item.StatTests();Item.CatalogueTests();
 var testTarge=new Item("Item Class: Targes\nRarity: Unique\nExample\nHardwood Targe\n--------\nBlock chance: 28% (augmented)\n--------\n15(10-15)% increased Block chance\nGrants Skill: Parry\nLose 1% of maximum Life on Kill\n39(30-50)% increased Skill Effect Duration");
 if(testTarge.Slot!="Shield"||testTarge.Get("Block %")!=28||testTarge.Skills.Single()!="Parry"||testTarge.Get("Life cost on kill")!=1||testTarge.Get("Duration")!=39)throw new Exception("Targe");TreeTests();Console.WriteLine("Windowless overlay tests PASS");Console.WriteLine("PASS");}
#endif
}









