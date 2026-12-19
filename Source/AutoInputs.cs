using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

partial class Scenario {
 public static string Sheet(string k){
  switch(k){
   case "Maximum life":return "@Life";
   case "Maximum mana":return "@Mana";
   case "#Character level":return "@Level";
   case "@Strength":case "@Dexterity":case "@Intelligence":case "@Mana":case "@Block":return k;
   default:return null;
  }
 }
 public static string[] shared={"#Buried blades nearby","#Red supports","#Green supports","#Blue supports","#Infusions collected","#Successful blocks","#Power charges after normal gain","#Power charge limit","#Impales on target","#Enemies killed recently","?Shapeshifted","?Totem active","#Curses on you","Seconds since mana flask","#Defilers available","#Necrotic poisons","#Allies affected","#Trap order after stealth","?Target already poisoned","?Companion nearby"};
 public static string Shared(string k){return shared.Contains(k)?"common:"+k:null;}
 static IEnumerable<string> Lines(Profile p,string slot,Item candidate){
  foreach(int i in Node.Connected(p.Passives,Skills.Zone(p))){
   foreach(string part in Plan.info[i][2].Split('|'))yield return part.Trim();
  }
  foreach(var pair in p.Gear){
   if(pair.Key=="2H weapon"||string.IsNullOrEmpty(pair.Value))continue;
   var gear=slot==pair.Key?candidate:new Item(pair.Value,pair.Value.Contains("Item Class:")?null:pair.Key);
   if(gear==null||gear.Blocked)continue;
   foreach(string part in gear.Raw.Split('\n'))
    yield return Regex.Replace(part.Trim(),@"\([\d.]+-[\d.]+\)|\s+\((?:implicit|rune|enchant)\)$","").Trim();
  }
 }
 static double Modifier(List<string> lines,string pattern){
  double sum=0;
  foreach(string line in lines){
   var m=Regex.Match(line,"^"+pattern+"$",RegexOptions.IgnoreCase);
   if(m.Success)sum+=double.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)*(line.ToLowerInvariant().Contains("reduced")?-1:1);
  }
  return sum;
 }
 public double? Infer(Profile p,int i,string slot=null,Item candidate=null){
  string k=inputs[i],sk=Sheet(k);
  if(k.EndsWith(" supports"))return Support.Count(p,k);
  double v;
  if(sk!=null){
   if(p.SheetTotals!=null&&p.SheetTotals.TryGetValue(sk,out v))
    return P(v+(sk=="@Level"?0:Gear(p,sk,slot,candidate)));
   if(sk=="@Block"&&p.Gear.ContainsKey("Shield"))return Gear(p,sk,slot,candidate);
   return null;
  }
  if(k=="?Using fissures"||k=="?Using minions"||k=="?Ballista in use"||k=="?Slam"||k=="?Strike"||k=="?Storm or plant spell"||k=="?Fissure"){
   var s=Skills.Of(p);if(s==null)return null;
   if(k=="?Using fissures")return B(s.list.Any(a=>a.name=="Volcanic Fissure"));
   if(k=="?Using minions")return B(s.Has("Minion"));
   if(k=="?Ballista in use")return B(s.list.Any(a=>a.name.EndsWith(" Ballista")));
   var main=s.list[0];var tags=main.tags.Split(',');
   if(k=="?Storm or plant spell")return tags.Contains("Spell")?(double?)B(tags.Contains("Storm")||tags.Contains("Plant")):null;
   if(!tags.Contains("Attack")||id==23557&&!tags.Contains("Totem"))return null;
   return B(k=="?Fissure"?main.name.Contains("Fissure"):tags.Contains(k.Substring(1)));
  }
  if(k=="?Wand present"||k=="?Non-unique sceptre"||k=="?Talisman equipped"||k=="?Both hands empty"){
   foreach(string hand in new[]{"Weapon","Shield"}){
    string raw;if(!p.Gear.TryGetValue(hand,out raw))continue;
    if(slot==hand&&candidate!=null)raw=candidate.Raw;
    if(string.IsNullOrEmpty(raw)||raw.Contains("You cannot use this item"))continue;
    if(k=="?Both hands empty")return 0;
    if(k=="?Wand present"&&raw.Contains("Item Class: Wand"))return 1;
    if(k=="?Non-unique sceptre"&&raw.Contains("Item Class: Sceptre"))return B(!raw.Contains("Rarity: Unique"));
    if(k=="?Talisman equipped"&&raw.Contains("Item Class: Talisman"))return 1;
   }
   return null;
  }
  if(k=="%Block cap"||k=="?Using thorns"||k=="Armour"||k=="Evasion before conversion"||k.StartsWith("~Net ")||k=="~Mana regen rate increase %"){
   var lines=Lines(p,slot,candidate).ToList();
   const string rate=@"([\d.]+)% (?:increased|reduced) ";
   switch(k){
    case "%Block cap":return M(90,50+Modifier(lines,@"\+(\d+)% to maximum Block chance"));
    case "?Using thorns":return B(Gear(p,"@Thorns",slot,candidate)>0||lines.Any(t=>Regex.IsMatch(t,@"^Gain Physical Thorns damage equal to",RegexOptions.IgnoreCase)));
    case "~Net companion damage increase %":return Modifier(lines,"Companions deal "+rate+"Damage")+Modifier(lines,rate+"Companion Damage");
    case "~Net bleed magnitude increase %":return Modifier(lines,rate+"Magnitude of Bleeding(?: you inflict)?");
    case "~Net projectile speed increase %":return Modifier(lines,rate+"Projectile Speed");
    case "~Mana regen rate increase %":return Modifier(lines,rate+"Mana Regeneration Rate");
    case "Armour":case "Evasion before conversion":
     if(!p.Gear.Any(a=>new[]{"Helmet","Body","Gloves","Boots","Shield"}.Contains(a.Key)))return null;
     bool arm=k=="Armour";double flat=Gear(p,arm?"@Armour":"@Evasion Rating",slot,candidate);
     double pct=Gear(p,arm?"@Armour %":"@Evasion %",slot,candidate);
     foreach(int n in Node.Connected(p.Passives,Skills.Zone(p)))
      foreach(string part in Node.index[n].effects.Split(';'))
       if(part.StartsWith(arm?"Armour=":"Evasion="))pct+=double.Parse(part.Split('=')[1],System.Globalization.CultureInfo.InvariantCulture);
     return F(flat*(1+pct/100));
   }
  }
  return null;
 }
 public bool Saved(Profile p,int n){return p.ScenarioInputs!=null&&p.ScenarioInputs.ContainsKey(Key(n));}
 public string Source(Profile p,int i){
  if(Saved(p,i))return "Manual";
  string k=inputs[i],sk=Sheet(k),common=Shared(k);
  if(Auto(k))return "Gear";
  if(k.EndsWith(" supports")&&Support.Count(p,k).HasValue)return "Gems";
  if(common!=null&&p.ScenarioInputs!=null&&p.ScenarioInputs.ContainsKey(common))return "Shared";
  if(sk!=null&&p.SheetTotals!=null&&p.SheetTotals.ContainsKey(sk))return "F7 est.";
  return Infer(p,i).HasValue?"Build est.":"Needed";
 }
}

partial class Forge {
 internal static int? SheetNumber(string a,string b,int max){
  a=a.Trim();b=b.Trim();
  int v;
  if(a!=b||!Regex.IsMatch(a,@"^[1-9]\d{0,5}$")||!int.TryParse(a,out v)||v>max)return null;
  return v;
 }
 static async Task<Dictionary<string,int>> ReadMore(Bitmap shot){
  var result=new Dictionary<string,int>();
  if(shot.Height<650||shot.Width<shot.Height*.65)return result;
  double z=shot.Height/1149.0;
  try{
   using(var head=shot.Clone(SheetBox(z,414,130,230,86),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
   using(var enlarged=new Bitmap(head,690,258)){
    string title=string.Join("",await Reader.Read(enlarged)).ToUpperInvariant().Replace(" ","");
    if(new[]{"STRENGTH","INTELLIGENCE","DEXTERITY"}.Count(a=>title.Contains(a))<2)return result;
   }
   string[] keys={"@Strength","@Dexterity","@Intelligence","@Life","@Mana","@Level","@Block"};
   int[,] boxes={{554,135,64,25},{554,162,64,25},{554,188,64,25},{65,309,102,27},{384,309,102,27},{123,136,27,25},{482,424,82,24}};
   for(int i=0;i<keys.Length;i++){
    using(var crop=shot.Clone(SheetBox(z,boxes[i,0],boxes[i,1],boxes[i,2],boxes[i,3]),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
    using(var big=new Bitmap(crop,boxes[i,2]*4,boxes[i,3]*4))
    using(var inverted=Contrast(crop,3.0/z)){
     var normal=string.Join("",await Reader.Read(big));var neg=string.Join("",await Reader.Read(inverted));
     if(i==6){
      if(!normal.EndsWith("%")||!neg.EndsWith("%"))continue;
      normal=normal.TrimEnd('%');neg=neg.TrimEnd('%');
     }
     var n=SheetNumber(normal,neg,i==6?49:i==5?100:i<3?3000:100000);
     if(n.HasValue)result[keys[i]]=n.Value;
    }
   }
  }catch(Exception){return new Dictionary<string,int>();}
  return result;
 }
 internal static Dictionary<string,double> Baselines(Profile profile,Dictionary<string,int> nums){
  var saved=new Dictionary<string,double>();
  foreach(var kv in nums)saved[kv.Key]=kv.Value-(kv.Key=="@Level"?0:Scenario.Gear(profile,kv.Key));
  return saved;
 }
}
