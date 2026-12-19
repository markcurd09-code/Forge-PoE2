using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

partial class Item{
 public static bool TwoHand(string raw){return Regex.IsMatch(raw,@"(?im)^Item Class: (Two[- ]Hand|Quarterstav|Quarterstaff|Staves|Bows|Crossbows)");}
 public static bool IsSword(string raw){return Regex.IsMatch(raw,@"(?im)^Item Class: (?:One|Two)[- ]Hand(?:ed)? Swords?\s*$");}
 public string Target(Profile p){return Slot=="Ring 1"?p.Ring:Slot=="Weapon"&&TwoHand(Raw)?"2H weapon":Slot;}
 static double Hit(Item x,string k){return x.Get("APS")>0?x.Get(k)/x.Get("APS"):0;}
 static string Signed(double d){return d.ToString("+0.##;-0.##;0");}
 static string Breakdown(Item n,Item b){
  double phys=Hit(n,"Physical DPS")-Hit(b,"Physical DPS");
  double light=Hit(n,"Lightning DPS")-Hit(b,"Lightning DPS");
  return "\nAVERAGE BASE HIT CHANGE   /   before skill multipliers"+
   "\nBloodied Blade physical   "+Signed(phys)+
   "\nBlade Conduit lightning   "+Signed(light+phys)+
   "\nCharged Slash lightning   "+Signed(light+.75*phys)+
   "\nCharged Slash physical   "+Signed(.25*phys)+
   "\nThese are separate skill scenarios. They exclude supports, enemy mitigation, overlapping hits and triggered bolts. Unlabelled elemental rolls are excluded here.\n";
 }
 static void ComboWeights(Dictionary<string,double> w){
  w["Lightning DPS"]=1;w["Physical DPS"]=1;w["Other DPS"]=.30;w["Fire damage %"]=w["Cold damage %"]=.04;
  w["Added lightning"]=1.6;w["Added physical"]=1.6;w["Added elemental"]=.48;
  w["Lightning damage %"]=.55;w["Elemental %"]=.55;w["Physical %"]=.3;
  w["Bleed magnitude %"]=.32;w["Bleed refresh %"]=.12;w["Duration"]=.13;
  w["Melee %"]=.5;w["Sword %"]=.85;
 }
 internal static double ComboFactor(Effects t,string key,bool two){
  if(key=="Base crit %"&&two)return 1+t.Get("Crit")/100;
  if(!Regex.IsMatch(key,"DPS|^Added "))return t.Factor(key);
  double common=t.Get("AttackAreaDamage")+t.Get("Area")+t.Get("Damage")+t.Get("Attack")+t.Get("Sword")+(two?0:t.Get("OneHand"))+t.Get("Melee")*.5;
  double lightning=t.Get("Lightning")+t.Get("Elemental")+t.Get("AttackElemental");
  if(key=="Physical DPS"||key=="Added physical")
   common+=.75*lightning+.25*t.Get("Physical");
  if(key=="Lightning DPS"||key=="Added lightning")common+=lightning;
  return (1+common/100)*(1+(t.Get("Speed")+t.Get("SkillSpeed"))/100);
 }
 static void ComboChecks(Item n,Item b,string slot,List<string> warnings){
  if(slot=="Shield"&&!n.Skills.Any(x=>x.IndexOf("Parry",StringComparison.OrdinalIgnoreCase)>=0))
   warnings.Add("Check Parry   /   no Parry on this shield");
  if(slot=="2H weapon"||slot=="Weapon"){
   if(!IsSword(n.Raw))warnings.Add("Check weapon   /   sword skills require a sword");
   if(!IsSword(b.Raw))warnings.Add("Check saved weapon class");
  }
 }
 public static void CatalogueTests(){
  var p=new Profile{Combo=true,Known=true};
  var supplied=new Item(Forge.Finisher);var wheel=new Item(Forge.ParryShield);
  if(supplied.Name!="Onslaught Scratch"||supplied.Blocked||supplied.Other.Count!=0||supplied.Get("Physical DPS")!=94.25||supplied.Get("Accuracy Rating")!=35||supplied.Get("Crit bonus %")!=12||supplied.Get("Req dex")!=20||wheel.Other.Count!=0||!wheel.Skills.Contains("Parry"))throw new Exception("Preset parsing "+string.Join(" ",supplied.Other));
  var verify=new Profile{Combo=true};verify.Gear["2H weapon"]=supplied.Raw;verify.Gear["Shield"]=wheel.Raw;
  var inactive=new Item(supplied.Raw.Replace("Onslaught Scratch","You cannot use this item. Its stats will be ignored\n--------\nOnslaught Scratch"));
  if(!inactive.Blocked||!Compare(verify,inactive,"2H weapon").Contains("Provisional")||Compare(verify,supplied,"2H weapon").Contains("Provisional")||!Compare(verify,new Item(wheel.Raw.Replace("Parry","Raise Shield")),"Shield").Contains("Check Parry"))throw new Exception("Preset warning");
  string weapon="Item Class: Two Hand Swords\nRarity: Rare\nFinisher\nGreatsword\n--------\nPhysical Damage: 60-100\nAttacks per Second: 1.50\n";
  var n=new Item(weapon);
  if(n.Target(p)!="2H weapon"||!IsSword(weapon)||!Compare(p,n,n.Target(p)).StartsWith("NO BASELINE"))throw new Exception("Second set");
  p.Gear["2H weapon"]=weapon;p.Gear["Weapon"]=weapon.Replace("Two Hand","One Hand").Replace("Finisher","Opener");
  string v=Compare(p,new Item(weapon.Replace("60-100","70-110")),"2H weapon");
  if(!v.Contains("Charged Slash lightning   +7.5")||v.Contains("Opener")||v.Contains("shield compatibility"))throw new Exception(v);
  var old="Item Class: Rings\nRarity: Rare\nTest\nGold Ring\n--------\n";
  p.Gear["Ring 1"]=old;
  var x=new Item(old+"+14% to Cold and Chaos Resistances\n15(12-19)% increased Cooldown Recovery Rate\n10% chance to avoid being Frozen");
  var r=Compare(p,x,"Ring 1");
  if(x.Get("Cold")!=14||x.Get("Chaos")!=14||x.Matched.Count!=3||!r.Contains("pts est.")||r.Contains("Unscored")||r.Contains("needs rating"))throw new Exception(r);
  p.Custom["Roll: #% increased cooldown recovery rate"]=.5;
  r=Compare(p,new Item(old+"16% increased Cooldown Recovery Rate"),"Ring 1");
  if(!r.Contains("+8 pts custom")||r.Contains("pts est."))throw new Exception(r);
  p.Custom["16% increased Cooldown Recovery Rate"]=-1;
  if(!Compare(p,new Item(old+"16% increased Cooldown Recovery Rate"),"Ring 1").Contains("-1 pts custom"))throw new Exception("Override");
  if(!Compare(p,new Item(old+"12% increased Spell Damage"),"Ring 1").Contains("outside sword combo"))throw new Exception("Spell exclusion");
  if(!Compare(p,new Item(old+"Chill nearby Enemies when you Block"),"Ring 1").Contains("Known effect needs rating"))throw new Exception("Unrated");
  Console.WriteLine("Combo, ratings and "+Catalogue.index.Count+" catalogue patterns PASS");
 }
}

partial class Forge{
 public const string ParryShield=@"Item Class: Targes
Rarity: Unique
Arvil's Wheel
Hardwood Targe
--------
Block chance: 28% (augmented)
Armour: 19 (augmented)
Evasion Rating: 13 (augmented)
--------
Requires: Level 15
--------
Sockets: S 
--------
Item Level: 8
--------
{ Corruption Enhancement }
15(10-15)% increased Block chance
--------
+9 to Strength (rune)
--------
Grants Skill: Parry
--------
{ Unique Modifier — Armour, Evasion }
85(60-100)% increased Armour and Evasion
{ Unique Modifier — Life }
+56(40-60) to maximum Life
{ Unique Modifier — Mana }
+46(40-60) to maximum Mana
{ Unique Modifier — Life }
Lose 1% of maximum Life on Kill
{ Unique Modifier — Mana }
Lose 1% of maximum Mana on Kill
{ Unique Modifier }
39(30-50)% increased Skill Effect Duration
--------
The unending carnage of war
mercilessly grinds away
at body and mind.
--------
Corrupted";
 public const string Finisher=@"Item Class: Two Hand Swords
Rarity: Rare
Onslaught Scratch
Arced Blade
--------
Physical Damage: 51-94 (augmented)
Critical Hit Chance: 5.00%
Attacks per Second: 1.30
--------
Requires: Level 27, 28 (augmented) Str, 20 (augmented) Dex
--------
Item Level: 29
--------
{ Prefix Modifier ""Serrated"" (Tier: 7) — Damage, Physical, Attack }
52(50-64)% increased Physical Damage
{ Prefix Modifier ""Squire's"" (Tier: 8) — Damage, Physical, Attack }
19(15-19)% increased Physical Damage
+17(16-20) to Accuracy Rating
{ Prefix Modifier ""Precise"" (Tier: 9) — Attack }
+18(11-32) to Accuracy Rating
{ Suffix Modifier ""of Anger"" (Tier: 5) — Damage, Attack, Critical }
+12(12-13)% to Critical Damage Bonus
{ Suffix Modifier ""of the Worthy"" (Tier: 5) }
15% reduced Attribute Requirements";
 void LoadCombo(){
  if(System.Windows.Forms.MessageBox.Show("Replace only the shield and two-handed slot with Arvil's Wheel and Onslaught Scratch? Your one-handed weapon and other gear stay saved. Refresh resistances with F7 afterwards.","Load combo gear",System.Windows.Forms.MessageBoxButtons.OKCancel)!=System.Windows.Forms.DialogResult.OK)return;
  generation++;undo.Remove(p);previous=null;revert.Enabled=false;loading=true;
  try{p.Gear["Shield"]=ParryShield;p.Gear["2H weapon"]=Finisher;p.SupportsComplete=false;p.Abilities=Ability.combo.ToArray();p.Combo=true;comboBox.Checked=true;style.Enabled=false;known.Checked=false;p.Known=false;}
  finally{loading=false;}
  Save();RefreshLists();pop.Hide();LiveBuild(true);
  status.Text="Combo loaded. Scan resistances in set I with F7.";
  ShowText("SET I   /   Arvil's Wheel grants Parry.\n\nSET II   /   Onslaught Scratch\n94.25 physical weapon DPS, 35 accuracy and +12% critical damage bonus.\n\nReturn to set I and press F7 with the character sheet open.\n\nF8 compares two-handers with Onslaught Scratch, separately from your one-handed weapon.");
 }
}
