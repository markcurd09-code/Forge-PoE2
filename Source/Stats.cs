using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
partial class Item{
 public static Dictionary<string,string> themes=new Dictionary<string,string>{
 {"Physical / swords","Physical DPS|Added physical|Physical %|Sword|Melee|Attack damage"},
 {"Block / armour","Block|Armour|on block|Physical reduction"},
 {"Life / recovery","Life|Regen|Flask recovery"},
 {"Critical hits","crit|Crit"},
 {"Elemental hits","Other DPS|Added elemental|Elemental|Fire damage|Cold damage|Lightning damage"},
 {"Bleeding / stun","Bleed|Stun buildup"},
 {"Evasion / energy shield","Evasion|Energy [Ss]hield"}
 };
 static readonly Dictionary<string,double> bonus=new Dictionary<string,double>{
 {"Runic Ward",.08},{"Armour vs elemental %",.25},{"Strike range %",.16},{"Jagged Ground on slam %",.05},{"Bleed refresh %",.08},{"Faster ignite %",.04},{"Charm duration %",.08},{"Maximum block cap %",.25},{"Life cost on kill",-4},{"Mana cost on kill",-1.5},{"Duration",.08},{"Chill while bleeding",-2},{"Chill bleeding targets",3},{"Shatter bleeding enemies",1},{"Reload seconds",-8},
 {"Flask charges/sec",2},{"Flask efficiency %",.18},{"Skill speed %",2},{"Life %",5},{"Mana %",.7},{"Spirit",.65},{"Life regen %",.45},{"Life regen",.8},{"Regen %",11},{"Mana regen %",.16},{"Life leech %",3},{"Mana leech %",2},{"Life on hit",1},{"Life on spell hit",1},{"ES on attack hit",.7},{"Mana on hit",.8},{"Life on kill",.15},{"Mana on kill",.12},{"Life on block",1.1},{"Physical %",.7},{"Elemental %",.32},{"Attack damage %",.7},{"Melee %",.75},{"Sword %",.8},{"Damage %",.75},{"Added physical",1.6},{"Added elemental",.55},{"Added chaos",.5},{"Crit chance %",.35},{"Crit bonus %",.65},{"Stun buildup %",.2},{"Stun threshold %",.2},{"Stun threshold",.05},{"Bleed %",.12},{"Bleed magnitude %",.2},{"Melee skill levels",15},{"Attack skill levels",15},{"All skill levels",16},{"Armour %",.5},{"Evasion %",.23},{"Energy shield %",.28},{"Block chance %",.8},{"Block recovery %",.18},{"Physical reduction %",5},{"Ailment threshold %",.25},{"Rarity %",.12},{"Flask recovery %",.18},{"Flask charges %",.12},{"Charm slots",6},{"Light radius %",0},{"Reduced cost %",.55},{"Accuracy %",.18},{"Thorns",.08},{"Attack range",5},{"Fire damage %",.18},{"Cold damage %",.18},{"Lightning damage %",.18},{"Chaos damage %",.12}
 };
 static readonly Dictionary<string,string> mods=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
 {"maximum Life","Life %"},{"maximum Mana","Mana %"},{"Mana Regeneration Rate","Mana regen %"},{"Life Regeneration Rate","Life regen %"},{"Physical Damage","Physical %"},{"Elemental Damage with Attacks","Attack elemental %"},{"Elemental Damage","Elemental %"},{"Attack Damage","Attack damage %"},{"Melee Damage","Melee %"},{"Damage with Swords","Sword %"},{"Physical Damage with Swords","Sword %"},{"Damage","Damage %"},{"Critical Hit Chance","Crit chance %"},{"Critical Strike Chance","Crit chance %"},{"Global Critical Hit Chance","Crit chance %"},{"Critical Damage Bonus","Crit bonus %"},{"Critical Hit Damage Bonus","Crit bonus %"},{"Stun Buildup","Stun buildup %"},{"Stun Threshold","Stun threshold %"},{"Magnitude of Bleeding you inflict","Bleed magnitude %"},{"Armour","Armour %"},{"Evasion Rating","Evasion %"},{"maximum Energy Shield","Energy shield %"},{"Block chance","Block chance %"},{"Block Recovery","Block recovery %"},{"Ailment Threshold","Ailment threshold %"},{"Rarity of Items found","Rarity %"},{"Life Recovery from Flasks","Flask recovery %"},{"Flask Charges gained","Flask charges %"},{"Light Radius","Light radius %"},{"Accuracy Rating","Accuracy %"},{"Fire Damage","Fire damage %"},{"Cold Damage","Cold damage %"},{"Lightning Damage","Lightning damage %"},{"Chaos Damage","Chaos damage %"}
 };
 bool Extra(string line,bool imported){
  if(!imported&&Raw.Contains("Runic Ward:")&&Regex.IsMatch(line,@"^(?:\+\d+ to |\d+% increased )(?:maximum )?Runic Ward$"))return true;
  bool weapon=Slot=="Weapon",localDef=Regex.IsMatch(Slot,"^(Body|Shield|Gloves|Boots|Helmet)$");
  if(!imported&&Regex.IsMatch(line,@"^\d+% reduced Attribute Requirements$")&&Raw.Contains("Requires:"))return true;
  if(localDef&&!imported&&Regex.IsMatch(line,@"^\d+% increased (?:Armour and Evasion(?: Rating)?|(?:Armour|Evasion(?: Rating)?) and Energy Shield|Armour, Evasion(?: Rating)? and Energy Shield)$"))return true;
  if(!localDef){
   var flat=Regex.Match(line,@"^\+(\d+) to (Armour|Evasion Rating|(?:maximum )?Energy Shield)$");
   if(flat.Success){Add(flat.Groups[2].Value.Replace("maximum ",""),Num(flat.Groups[1].Value));return true;}}
  var thorn=Regex.Match(line,@"^(\d+) to (\d+) Physical Thorns damage$",RegexOptions.IgnoreCase);
  if(thorn.Success){Add("Thorns",(Num(thorn.Groups[1].Value)+Num(thorn.Groups[2].Value))/2);return true;}
  var penalty=Regex.Match(line,@"^(\d+)% reduced (Skill Speed|Movement Speed)$");
  if(penalty.Success){Add(penalty.Groups[2].Value=="Skill Speed"?"Skill speed %":"Movement Speed %",-Num(penalty.Groups[1].Value));return true;}
  Match m=Regex.Match(line,@"^([+-]?\d+(?:\.\d+)?)% increased (.+)$",RegexOptions.IgnoreCase);
  string key;
  if(m.Success&&mods.TryGetValue(m.Groups[2].Value,out key)){
   if((weapon&&(key=="Physical %"||key=="Crit chance %"&&!line.Contains("Global"))||(localDef&&(key=="Armour %"||key=="Evasion %"||key=="Energy shield %"))||Slot=="Shield"&&key=="Block chance %"))return !imported;
   Add(key,Num(m.Groups[1].Value));return true;}
  m=Regex.Match(line,@"^Adds (\d+) to (\d+) (Physical|Fire|Lightning|Cold|Chaos) Damage( to Attacks)?$");
  if(m.Success){
   if(weapon)return !imported&&m.Groups[4].Value=="";
   var type=m.Groups[3].Value;
   if(type=="Fire"||type=="Cold")Add("Added "+type.ToLowerInvariant(),(Num(m.Groups[1].Value)+Num(m.Groups[2].Value))/2);
   Add(type=="Physical"?"Added physical":type=="Chaos"?"Added chaos":type=="Lightning"?"Added lightning":"Added elemental",(Num(m.Groups[1].Value)+Num(m.Groups[2].Value))/2);return true;}
  if(localDef&&!imported&&Regex.IsMatch(line,@"^(\+\d+ to |[\d.]+% increased )(Armour|Evasion Rating|(?:maximum )?Energy Shield)( and (Armour|Evasion Rating|(?:maximum )?Energy Shield))?$"))return true;
  if(!imported&&Slot=="Shield"&&Regex.IsMatch(line,@"^\+\d+% to Block chance$",RegexOptions.IgnoreCase))return true;
  if(line=="All Damage taken from Hits while Bleeding Contributes to Magnitude of Chill on you"){Add("Chill while bleeding",1);return true;}
  if(line=="All Damage from Hits against Bleeding targets Contributes to Chill Magnitude"){Add("Chill bleeding targets",1);return true;}
  if(line=="Bleeding Enemies you Kill with Hits Shatter"){Add("Shatter bleeding enemies",1);return true;}
  string[] patterns={
  @"Armour vs elemental %|\+?#% of Armour also applies to Elemental Damage",
  @"Strike range %|#% increased Melee Strike Range(?: with this weapon)?",
  @"Jagged Ground on slam %|#% chance for Slam Skills to create Jagged Ground",
  @"Bleed refresh %|Hits have #% chance to refresh Bleeding Duration",
  @"Faster ignite %|Ignites you inflict deal Damage #% faster",
  @"Charm duration %|#% increased Charm Effect Duration",
  @"Maximum block cap %|\+?#% to maximum Block chance",
  @"Reload seconds|Reload Time: #(?: seconds)?",@"Spirit|Spirit: #",

  @"Charm slots|Has # Charm Slots?",@"Flask recovery %|#% increased Flask Life Recovery rate",@"Flask charges/sec|Flasks gain # charges per Second",@"Flask efficiency %|#% reduced Flask Charges used",@"Mana on kill|Gain # Mana per enemy killed",@"Life on kill|Gain # Life per enemy killed",
  @"Spirit|\+?# to Spirit",@"Life regen|Regenerate # Life per second",@"Life regen|# Life Regeneration per second",@"Regen %|Regenerate #% of (?:maximum )?Life per second",@"Life leech %|Leech(?:es)? #% of Physical (?:Attack )?Damage as Life",@"Mana leech %|Leech(?:es)? #% of Physical (?:Attack )?Damage as Mana",@"Life on spell hit|Gain # Life (?:per Enemy Hit|on Hit) with Spells",@"ES on attack hit|Gain # Energy Shield (?:per Enemy Hit|on Hit) with Attacks",@"Life on hit|(?:Gain )?\+?# Life (?:gained )?(?:per Enemy hit|on Hit)(?: with Attacks)?",@"Mana on hit|(?:Gain )?\+?# Mana (?:gained )?(?:per Enemy hit|on Hit)(?: with Attacks)?",@"Life on kill|Recover # Life on Kill",@"Mana on kill|Recover # Mana on Kill",@"Life on block|Recover # Life (?:on Block|when you Block)",@"Melee skill levels|\+# to Level of all Melee Skills",@"Attack skill levels|\+# to Level of all Attack Skills",@"All skill levels|\+# to Level of all Skills",@"Stun threshold|\+# to Stun Threshold",@"Crit bonus %|\+#% to Critical (?:Hit )?Damage Bonus",@"Bleed %|#% chance to (?:inflict Bleeding|Bleed)(?: on Hit)?",@"Physical reduction %|#% additional Physical Damage Reduction",@"Charm slots|\+# Charm Slots?",@"Reduced cost %|#% reduced Mana Cost of Skills",@"Attack range|\+# to Melee Strike Range",@"Thorns|# Physical Thorns damage"
  };
  foreach(var rule in patterns){int split=rule.IndexOf('|');m=Regex.Match(line,"^"+rule.Substring(split+1).Replace("#",@"(\d+(?:\.\d+)?)")+"$",RegexOptions.IgnoreCase);
   if(m.Success){string stat=rule.Substring(0,split);double amount=Num(m.Groups[1].Value);
    Add(stat,amount);
    if(Regex.IsMatch(line,@"(?i)with attacks|physical attack damage"))Add("Restricted "+stat,amount);
    return true;}}
  return false;
 }
 static int Category(string k){
  if(k=="Life cost on kill")return 1;
  if(Regex.IsMatch(k,"^(Duration|Strike range|Jagged Ground|Chill bleeding|Shatter|Faster ignite)"))return 2;
  if(Regex.IsMatch(k,@"Reload|DPS|Skill speed|crit|Crit|Attack|Accuracy|Melee|Sword|[Dd]amage|Added|Physical %|Elemental %|Bleed|Stun buildup|skill levels|Thorns"))return 0;
  if(Regex.IsMatch(k,@"Mana|Spirit|Rarity|Movement|Flask efficiency|Flask charges|Charm|Light radius|cost|Strength|Dexterity|Intelligence"))return 2;
  return 1;
 }
 static string[] Diff(IEnumerable<string> a,IEnumerable<string> b){
  var copy=b.ToList();return a.Where(x=>!copy.Remove(x)).ToArray();
 }
 static string Audit(Item a,Item b){
  Func<Item,string[]> lines=x=>x.Raw.Replace("\r","").Split('\n').Select(t=>t.Trim()).Where(t=>t!=""&&!t.StartsWith("---")).ToArray();
  return "\n\nALL CHANGED LINES  /  candidate\n"+string.Join("\n",Diff(lines(a),lines(b)))+"\n\nALL CHANGED LINES  /  equipped\n"+string.Join("\n",Diff(lines(b),lines(a)));
 }
 public static void StatTests(){
  var q=new Profile();q.Gear["Ring 1"]="Item Class: Rings\nRarity: Rare\nOld\nGold Ring\n--------\n+30 to maximum Life\n+10% to Fire Resistance";
  var n=new Item(q.Gear["Ring 1"]+"\n+45 to Spirit\nAdds 4 to 10 Physical Damage to Attacks\n15% increased Rarity of Items found\nRegenerate 7.5 Life per second\n+2 to Level of all Melee Skills\n30% increased Armour");
  if(n.Get("Spirit")!=45||n.Get("Added physical")!=7||n.Get("Rarity %")!=15||n.Get("Life regen")!=7.5||n.Get("Melee skill levels")!=2||n.Get("Armour %")!=30)throw new Exception("stat parsing");
  var r=Compare(q,n,"Ring 1");if(!r.StartsWith("LIKELY UPGRADE")||!r.Contains("Utility"))throw new Exception(r);
  var u=Compare(q,new Item(n.Raw+"\nUnknown A\nUnknown B\nUnknown C"),"Ring 1");
  if(!u.StartsWith("REVIEW")||!u.Contains("Unknown C"))throw new Exception("unscored");
  var test=new Profile();
 string sword="Item Class: One Hand Swords\nRarity: Rare\nTest\nBlade\n--------\nPhysical Damage: 80-120\nAttacks per Second: 1.00\n--------\nRequirements:\nLevel: 40\nStr: 75\n--------\n";
 test.Gear["Weapon"]=sword;
 var swap=new Item(sword.Replace("80-120","60-100") + "+40 to maximum Life");
 test.Focus="Defence";if(!Compare(test,swap,"Weapon").StartsWith("LIKELY UPGRADE"))throw new Exception(Compare(test,swap,"Weapon"));
 test.Focus="Damage";if(!Compare(test,swap,"Weapon").StartsWith("LIKELY DOWNGRADE"))throw new Exception("offence weighting");
 if(swap.Get("Req str")!=75)throw new Exception("requirement");
 var rolled=new Item("Item Class: Body Armours\nRarity: Rare\nSample\nPlate\n--------\nArmour: 411 (augmented)\n--------\nRequires: Level 33, 43 (augmented) Str\n--------\n+20(16-27) to Armour\n18(14-20)% increased Armour\n+36(34-37) to Spirit\n+10(6-10)% to Lightning Resistance\n2.2(2.1-3) Life Regeneration per second\n2(1-2) to 4(3-4) Physical Thorns damage\n20% reduced Attribute Requirements\nFractured Item");
  if(rolled.Other.Count!=0||rolled.Get("Armour")!=411||rolled.Get("Spirit")!=36||rolled.Get("Lightning")!=10||rolled.Get("Life regen")!=2.2||rolled.Get("Thorns")!=3||rolled.Get("Req str")!=43)throw new Exception("advanced armour rolls");
  var testItem=new Item(q.Gear["Ring 1"]+"\nStrange effect\nGrants Skill: Example");
  q.Custom["Strange effect"]=-5;q.Custom["Grants Skill: Example"]=2;
  var copy=new System.Web.Script.Serialization.JavaScriptSerializer();
  q=copy.Deserialize<Profile>(copy.Serialize(q));
  var rated=Compare(q,testItem,"Ring 1");
  if(rated.Contains("Unscored")||!rated.Contains("Weighted change  -3 pts")||!rated.Contains("Rate effect: Strange effect"))throw new Exception(rated);
  var previous=new Item(q.Gear["Ring 1"]);q.Gear["Ring 1"]=testItem.Raw;
  if(!Compare(q,previous,"Ring 1").Contains("Weighted change  +3 pts"))throw new Exception("reverse ratings");
  var effects=new Item(rolled.Raw+"\n+29(26-31)% of Armour also applies to Elemental Damage\n25% increased Melee Strike Range with this weapon\n25% chance for Slam Skills to create Jagged Ground\nLeeches 6.44(6-6.9)% of Physical Damage as Mana\nHits have 13(10-15)% chance to refresh Bleeding Duration\nIgnites you inflict deal Damage 23(15-25)% faster\n20(15-20)% increased Charm Effect Duration\n+10% to maximum Block chance");
  if(effects.Other.Count!=0||effects.Get("Mana leech %")!=6.44||effects.Get("Armour vs elemental %")!=29||effects.Get("Strike range %")!=25||effects.Get("Jagged Ground on slam %")!=25||effects.Get("Maximum block cap %")!=10)throw new Exception("effect coverage");
  var mitts=new Item(@"Item Class: Gloves
Rarity: Rare
Training Wraps
Spiral Wraps
--------
Evasion Rating: 116 (augmented)
Energy Shield: 36 (augmented)
--------
Requires: Level 33, 24 Dex, 24 (unmet) Int
--------
Sockets: S 
--------
Item Level: 34
--------
14% increased Armour, Evasion and Energy Shield (rune)
--------
{ Prefix Modifier ""Focused"" (Tier: 7) — Attack }
+82(61-84) to Accuracy Rating
{ Prefix Modifier ""Cobalt"" (Tier: 8) — Mana }
+24(15-24) to maximum Mana
{ Prefix Modifier ""Sylph's"" (Tier: 2) — Evasion, Energy Shield }
+59(42-64) to Evasion Rating
+17(16-21) to maximum Energy Shield
{ Suffix Modifier ""of Restoration"" (Tier: 3) — Life, Attack }
Gain 3 Life per Enemy Hit with Attacks
{ Suffix Modifier ""of the Augur"" (Tier: 5) — Attribute }
+20(17-20) to Intelligence
{ Suffix Modifier ""of Victory"" (Tier: 7) — Life }
Gain 8(7-9) Life per enemy killed");
  if(mitts.Other.Count!=0||mitts.Get("Life on hit")!=3||mitts.Get("Life on kill")!=8||mitts.Get("Req int")!=24||mitts.Get("Evasion Rating")!=116||mitts.Get("Energy Shield")!=36||mitts.Get("Mana")!=24||mitts.Get("Accuracy Rating")!=82||mitts.Get("Intelligence")!=20)throw new Exception("Training Wraps");
  var gloveTest=new Profile{Focus="Damage"};
  gloveTest.Gear["Gloves"]=mitts.Raw.Replace("Gain 3 Life per Enemy Hit with Attacks","");
  string check=Compare(gloveTest,mitts,"Gloves");
  if(check.Contains("Unscored")||!check.Contains("Life on hit")||!check.Contains("Check equip requirements")||!check.Contains("Weighted change  +1.05 pts"))throw new Exception(check);
  var hits=new Item(mitts.Raw.Replace("Gain 3 Life per Enemy Hit with Attacks","+3 Life gained per Enemy Hit with Attacks\nGain 2(1-3) Mana per Enemy hit with Attacks\nGain 4 Life on Hit with Spells"));
  if(hits.Get("Life on hit")!=3||hits.Get("Mana on hit")!=2||hits.Get("Life on spell hit")!=4||hits.Other.Count!=0)throw new Exception("hit variants");
  Console.WriteLine("Gear and Training Wraps PASS");
 }
}

