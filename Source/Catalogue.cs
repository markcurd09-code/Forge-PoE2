using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;

static class Catalogue{
 static readonly Regex number=new Regex(@"\+?\d+(?:\.\d+)?",RegexOptions.Compiled);
 public static string source="bundled";
 public static readonly Dictionary<string,string> index=Load();
 static Dictionary<string,string> Read(Stream input){
  var map=new Dictionary<string,string>();
  using(var r=new StreamReader(input)){
   string line;while((line=r.ReadLine())!=null){
    var pair=line.Split('\t');
    if(pair.Length!=2||line.Length>650||map.Count>=40000||!Regex.IsMatch(pair[1],"^[a-z,]+$"))throw new InvalidDataException();
    map.Add(pair[0],pair[1]);
   }}
  if(map.Count<3500||!map.ContainsKey("# to maximum life")||!map.ContainsKey("gain # life per enemy hit with attacks"))throw new InvalidDataException();
  return map;
 }
 static Dictionary<string,string> Load(){
  string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Tools","modifiers.update.tsv");
  if(!File.Exists(path))path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"modifiers.update.tsv");
  if(File.Exists(path))try{
   if(new FileInfo(path).Length>8000000)throw new InvalidDataException();
   var result=Read(File.OpenRead(path));source="updated";return result;
  }catch(Exception){source="bundled (update rejected)";}
  return Read(typeof(Catalogue).Assembly.GetManifestResourceStream("modifiers.tsv"));
 }
 public static string Key(string line){
  return number.Replace(line.Trim().ToLowerInvariant().Replace('–','-').Replace('—','-'),"#");
 }
 public static bool Single(string line,out double v){
  v=0;var m=number.Matches(line);
  return m.Count==1&&double.TryParse(m[0].Value.TrimStart('+'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)&&v>0;
 }
 public static string Family(string line){return "Roll: "+Key(line);}
 public static bool Rating(Profile p,string line,out double v){
  if(p.Custom.TryGetValue(line,out v))return true;
  double roll;
  if(Single(line,out roll)&&p.Custom.TryGetValue(Family(line),out v)){v*=roll;return true;}
  return false;
 }
 // These are Forge estimates for one-handed melee. Never infer polarity from a keyword alone.
 static readonly Dictionary<string,double> rates=new Dictionary<string,double>();
 static readonly Dictionary<string,int> categories=new Dictionary<string,int>();
 static void Group(int group,double weight,string keys){
  foreach(string key in keys.Split('|')){rates[key]=weight;categories[key]=group;}
 }
 static Catalogue(){
  Group(0,3,"attack and cast speed|skill speed");
  Group(0,.65,"critical damage bonus for attack damage|attack physical damage|physical damage with attacks|damage with hits|damage with one handed weapons");
  Group(0,.35,"critical hit chance for attacks|critical hit chance for attack damage|global critical strike chance");
  Group(0,.15,"area of effect|area of effect for attacks|armour break duration|bleeding duration|effect of fully broken armour|stun duration|magnitude of damaging ailments you inflict|magnitude of ailments you inflict");
  Group(0,.08,"freeze buildup|chance to shock|ignite magnitude|poison duration|magnitude of poison you inflict|duration of ailments on enemies|duration of damaging ailments on enemies|exposure effect|flammability magnitude");
  Group(1,.18,"elemental ailment threshold|charm charges gained|flask life recovery rate|amount of life leeched|energy shield recharge rate|life recovery rate|deflection rating");
  Group(1,.1,"runic ward|maximum runic ward|runic ward regeneration rate|evasion");
  Group(1,.96,"global armour, evasion and energy shield");
  Group(2,.35,"strength|strength and dexterity|strength and intelligence|attributes|all attributes|mana cost efficiency|reservation efficiency of skills|mana reservation efficiency of skills|cooldown recovery rate");
  Group(2,.16,"dexterity|intelligence|dexterity and intelligence|flask mana recovery rate|presence area of effect|quantity of gold dropped by slain enemies");
 }
 public static bool OutsideCombo(string line){
  var k=Key(line);return index.ContainsKey(k)&&Matches(k,
  @"(?:adds # to # (?:physical|cold|lightning|fire|chaos) damage to spells|#% increased (?:cast speed|spell damage|spell physical damage|trap damage|damage with bow skills|minion duration|projectile damage with bows)|# to level of all (?:(?:physical |fire |cold |lightning |chaos )?spell|minion|trap) skills|minions (?:deal|have) #% increased [a-z ]+|allies in your presence (?:deal|have) #(?:% increased| to # added attack) [a-z ]+|grenade skills fire (?:an|#) additional projectiles?|loads (?:an|#) additional bolts?)");
 }
 static bool Matches(string key,string pattern){return Regex.IsMatch(key,"^(?:"+pattern+")$");}
 public static bool Estimate(string line,out int group,out double value,out bool depends){
  group=2;value=0;depends=false;
  string k=Key(line);
  if(!index.ContainsKey(k))return false;
  if(k=="melee attacks fire an additional projectile"){group=0;value=4;depends=true;return true;}
  double v;if(!Single(line,out v))return false;
  string core=Regex.Replace(k,@" (?:while (?:on |at |you |missing |leeching|stationary|sprinting|shapeshifted|shocked)|if you |during (?:any |a )|when on |against (?:marked|bleeding|ignited|chilled|shocked)).*$","");
  if(core!=k){depends=true;v*=.35;k=core;}
  var inc=Regex.Match(k,@"^#% (increased|reduced) (.+)$");
  double weight;
  if(inc.Success&&rates.TryGetValue(inc.Groups[2].Value,out weight)){
   group=categories[inc.Groups[2].Value];value=v*weight*(inc.Groups[1].Value=="reduced"?-1:1);return true;}
  group=1;
  if(Matches(k,"#% increased (?:parry damage|parried debuff duration|parried debuff magnitude|parry hit area of effect|parry range)")){group=0;value=.18*v;depends=true;}
  else if(Matches(k,"#% increased (?:magnitude of shock inflicted|shock duration|magnitude of shock you inflict|projectile damage|projectile attack damage|damage with lightning skills|damage with sword skills)")){group=0;value=.12*v;depends=true;}
  else if(Matches(k,"#% chance to avoid (?:being (?:chilled|frozen|stunned|ignited|shocked|poisoned)|bleeding|elemental ailments)"))value=v*(k.EndsWith("elemental ailments")?.35:.12);
  else if(Matches(k,"#% reduced (?:duration of (?:ailments|curses|bleeding|chill|freeze|ignite|shock)|effect of curses) on you"))value=.15*v;
  else if(Matches(k,"#% of (?:(?:cold|fire|physical|elemental|chaos|lightning) )?damage taken recouped as (?:life|mana|energy shield|life, mana and energy shield)"))value=v*(k.Contains("of damage")?.5:.15);
  else if(Matches(k,"#% of armour also applies to (?:chaos|fire|cold|lightning) damage"))value=.09*v;
  else if(Matches(k,"#% (?:reduced (?:elemental |physical |chaos )?damage taken|additional physical damage reduction)"))value=v*2;
  else if(Matches(k,"#% reduced (?:chill|freeze|ignite|poison|shock) duration on you|#% reduced slowing potency of debuffs on you|hits against you have #% reduced critical damage bonus"))value=.16*v;
  else if(Matches(k,"#% (?:less damage taken|reduced chaos damage taken over time)"))value=1.5*v;
  else if(k=="#% reduced charm charges used"){group=2;value=.15*v;}
  else if(k=="#% reduced movement speed penalty from using skills while moving"){group=2;value=.18*v;}
  else if(k=="#% to quality of all skills"){group=2;value=1.2*v;}
  else if(Matches(k,"gain # (?:life|mana) per (?:cursed )?enemy hit with attacks|grants # life per enemy hit")){value=v*(k.Contains("cursed")?.25:.8);depends=true;}
  else if(Matches(k,"(?:life|mana) flasks gain # charges per second")){group=2;value=1.5*v;}
  else if(Matches(k,"leech (?:life|mana) #% (?:faster|slower)"))value=.15*v*(k.EndsWith("slower")?-1:1);
  else if(k=="#% faster start of energy shield recharge")value=v*.16;
  else if(k=="#% chance to block projectile attack damage")value=v;
  else if(k=="# to maximum runic ward")value=v*.08;
  else if(k=="gain # energy shield per enemy hit with attacks")value=v*.7;
  else if(Matches(k,"#% to (?:all maximum elemental resistances|maximum (?:fire|cold|lightning|chaos) resistance)")){value=v*(k.Contains("all")?3:1);depends=true;}
  else if(Matches(k,"#% (?:reduced mana cost of attacks|reduced mana cost|reduced cost of skills)")){group=2;value=.55*v;}
  else {
   group=0;
   if(k=="melee attacks fire # additional projectiles"){value=4*v;depends=true;}
   else if(Matches(k,"parried debuff lasts for an additional # seconds?")){value=v*3;depends=true;}
   else if(k=="#% more attack damage"){value=v*1.3;depends=true;}
   else if(Matches(k,"#% surpassing chance to (?:fire an additional projectile|pierce a target)")){value=.08*v;depends=true;}
   else if(Matches(k,"gain # rage (?:on melee hit|when hit by an enemy)")){value=v;depends=true;}
   else if(Matches(k,"gain #% of (?:physical |elemental )?damage as extra (?:physical|chaos|lightning|fire|cold|elemental) damage"))value=v*.8;
   else if(Matches(k,"(?:attacks with this weapon penetrate|damage penetrates|damage with weapons penetrates) #% (?:elemental resistances|(?:chaos|cold|lightning|fire) resistance)"))value=v*.2;
   else if(Matches(k,"#% chance to (?:aggravate bleeding on targets you hit with attacks|blind enemies on hit with attacks|crush on hit|poison on hit|inflict bleeding on hit with attacks|maim on hit)"))value=.15*v;
   else if(Matches(k,"#% (?:to (?:physical |chaos |cold |fire )?damage over time multiplier|increased (?:damage over time|damage with hits|attack damage|damage|physical damage|elemental damage|fire damage|cold damage|lightning damage))"))value=.25*v;
   else if(k=="# to weapon range")value=4*v;
   else if(depends&&k=="#% increased attack speed")value=v*3;
   else if(depends&&k=="#% increased movement speed"){group=2;value=v*2;}
   else if(depends&&k=="#% increased mana regeneration rate"){group=2;value=.16*v;}
   else return false;
  }
  return true;
 }
}
