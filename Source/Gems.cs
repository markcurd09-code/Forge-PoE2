using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

class GemInfo {
 public string kind,name,raw,uncut;
 public int level;
 public int[] req=new int[3];
 public bool cut,blocked;
 public int sockets=-1,reservation=-1,characterLevel,quality;
 public static int Capacity(Profile p,string skill){
  string raw;
  if(p.WornGems.TryGetValue(skill,out raw)){
   var g=Parse(raw);if(g!=null&&g.sockets>=0)return g.sockets;
  }
  return 5;
 }
 public static string Risk(Profile p,Item old,Item next,string slot){
  if(p.WornGems.Count==0||p.Abilities==null)return null;
  foreach(string id in p.Abilities){
   string text;if(!p.WornGems.TryGetValue(id,out text))continue;
   var g=Parse(text);if(g==null)continue;
   for(int i=0;i<3;i++){
    if(g.req[i]==0||old.Get(Plan.Attr[i])<=next.Get(Plan.Attr[i]))continue;
    if(slot=="2H weapon")return "Verify "+id+" attributes in set II";
    var n=Scenario.index[16618].Input(p,i,slot,next);
    if(!n.HasValue)return "F7 needed for "+id+" requirements";
    if(n.Value<g.req[i])return id+" short "+Math.Ceiling(g.req[i]-n.Value)+" "+Plan.Attr[i];
   }
  }
  return null;
 }
 public void ReadProperties(){
  var socket=Regex.Match(raw,@"(?im)^(?:Support )?Sockets:\s*([RGBWS \-]+)$");
  if(socket.Success)sockets=Math.Min(5,Regex.Matches(socket.Groups[1].Value,@"[RGBWS]").Count);
  var count=Regex.Match(raw,@"(?im)^Support Sockets: *([0-5])\b");
  if(count.Success)sockets=int.Parse(count.Groups[1].Value);
  var res=Regex.Match(raw,@"(?im)^(?:Reservation|Reserves?):? *(\d{1,5}) Spirit");
  if(res.Success)reservation=int.Parse(res.Groups[1].Value);
  var q=Regex.Match(raw,@"(?im)^Quality: *\+?(\d{1,3})%");
  if(q.Success)quality=int.Parse(q.Groups[1].Value);
  var charReq=Regex.Match(raw,@"(?im)^Requires(?:ments)?:?\s*Level:? *(\d{1,3})");
  if(charReq.Success)characterLevel=int.Parse(charReq.Groups[1].Value);
 }

 static List<string[]> table=new List<string[]>();
 static GemInfo(){
  using(var reader=new StreamReader(typeof(GemInfo).Assembly.GetManifestResourceStream("gemcuts.tsv"))){
   string s;while((s=reader.ReadLine())!=null)table.Add(s.Split('\t'));
  }
 }
 public static int Tier(string name,string type){
  return table.Where(t=>t[0]==name&&t[1]==type).Select(t=>int.Parse(t[2])).DefaultIfEmpty(0).Min();
 }
 public static string Title(string raw){
  var lines=raw.Replace("\r","").Split('\n').Select(t=>t.Trim()).ToArray();
  int i=Array.FindIndex(lines,t=>t.StartsWith("Rarity:"));
  if(i<0||!lines.Any(t=>t.StartsWith("Item Class:"))||raw.Length>16000)throw new Exception("Hover an English item tooltip and try again.");
  var name=lines.Skip(i+1).FirstOrDefault(t=>t!=""&&!t.StartsWith("---")&&!t.StartsWith("You cannot use"));
  if(string.IsNullOrWhiteSpace(name))throw new Exception("No item name found.");
  return name;
 }
 public static GemInfo Parse(string raw){
  raw=raw.Replace("\r","");string title=Title(raw);
  var type=Regex.Match(raw,@"(?im)^Item Class: *(.+)$").Groups[1].Value.Trim();
  var un=Regex.Match(title,@"^Uncut (Skill|Spirit|Support) Gem\b",RegexOptions.IgnoreCase);
  if(!un.Success&&!Regex.IsMatch(type,@"(?i)\bGems?\b")&&!Regex.IsMatch(raw,@"(?im)^Rarity: Gem\s*$"))return null;
  var g=new GemInfo{raw=raw,name=title,blocked=Regex.IsMatch(raw,@"(?i)unmet|cannot use this item")};
  var match=Regex.Match(raw,@"(?im)^(?:Uncut (?:Skill|Spirit|Support) Gem\s*\(?|Gem )?(?:Level|Tier)\s*:?\s*(\d+)");
  if(match.Success)int.TryParse(match.Groups[1].Value,out g.level);
  if(un.Success){
   g.uncut=un.Groups[1].Value;g.name="Uncut "+g.uncut+" Gem";g.kind=g.name;return g;
  }
  g.cut=true;g.ReadProperties();
  g.kind=Support.all.ContainsKey(title)||type.Contains("Support")?"Support":Tier(title,"Spirit")>0||type.Contains("Spirit")?"Spirit":Tier(title,"Skill")>0||type.Contains("Skill")?"Skill":"Other gem";
  bool inReq=false;
  foreach(string line in raw.Split('\n')){
   if(line.StartsWith("Requires")||line.StartsWith("Requirements"))inReq=true;
   if(line.StartsWith("---"))inReq=false;
   if(!inReq)continue;
   string cleaned=Regex.Replace(line,@"\s*\((?:unmet|augmented)\)","");
   for(int i=0;i<3;i++){
    string a=Plan.Attr[i].Substring(0,3);
    var m=Regex.Match(cleaned,@"(?i)(\d+)\s*"+a+@"\b|"+a+@"(?:ength|terity|elligence)?\s*:?\s*(\d+)");
    int num;if(m.Success&&int.TryParse(m.Groups[1].Value+m.Groups[2].Value,out num))g.req[i]=num;
   }
  }
  return g;
 }
 static Dictionary<string,string> shortlists=new Dictionary<string,string>{
{"Charged Slash","Lightning Attunement|Chain I|Innervate|Chain II|Elemental Armament II|Living Lightning I|Magnified Area II|Fork|Static Shocks|Rapid Attacks II|Ancestral Call I|Living Lightning II|Close Combat II|Rage III|Culling Strike II"},
{"Bloodied Blade","Rapid Attacks I|Open Wound|Vampirism|Brutality II|Overchannel|Defensive Stance|Magnified Area II|Deep Cuts I|Cleaving Stance|Rapid Attacks II|Heavy Swing|Ancestral Call I|Close Combat II|Rage III|Deep Cuts II"},
{"Parry","Steadfast I|Vanguard I|Shattering Parry|Surprise Attack|Stun I|Steadfast II|Brink II|Vanguard II|Deadly Resolve|Heavy Swing|Stun II|Retaliate II|Blinding Potency|Close Combat II|Relentless Stun"},
{"Blade Conduit","Magnified Area I|Innervate|Elemental Armament I|Elemental Armament II|Encroaching Ground|Magnified Area II|Cooldown Recovery I|Astral Projection|Second Wind II|Cooldown Recovery II|Living Lightning II|Second Wind III|Elemental Confluence|Persistent Ground II"},
{"Conduit of the Stormy Seas","Lightning Attunement|Elemental Armament I|Elemental Armament II|Living Lightning I|Durability I|Cooldown Recovery I|Static Shocks|Electromagnetism|Lightning Exposure|Living Lightning II|Lightning Mastery|Elemental Confluence"},
{"Fireball","Fire Attunement|Controlled Destruction|Arcane Surge|Multishot II|Rising Tempest|Elemental Penetration|Magnified Area II|Elemental Focus|Deliberation|Efficiency II|Rapid Casting II|Execute II|Shifting Rapid Casting|Fire Mastery|Wildshards II"}
 };
 public static bool CanCut(Support s,int level){
  return level>=1&&level<=5&&int.Parse(s.tier)<=level&&!s.tags.Contains("Lineage")&&s.gate!="Disabled";
 }
 public string Display{get{return name+(level>0?"   L"+level:"");}}
 public string Review(Profile p){
  string detail=Guide(p);
  var skills=Skills.Of(p);
  var active=skills==null?new Ability[0]:skills.list;
  string reason=GemReason(p,active);
  return "Why   "+reason+"\n"+detail;
 }
 string GemReason(Profile p,Ability[] active){
  if(active.Length==0)return "Select your abilities to check this gem against your build.";
  if(!cut){
   if(level<1||level>(uncut=="Support"?5:20))return "Check the uncut level before spending it.";
   if(uncut=="Support")return "Check the shortlist before cutting. A compatible skill still needs an open socket.";
   string first=null;bool matched=false,eligible=false;
   foreach(var a in active){
    int min=Tier(a.name,uncut);if(min==0)continue;
    matched=true;if(level<min)continue;
    eligible=true;string text;
    var old=p.WornGems.TryGetValue(a.id,out text)?Parse(text):null;
    if(old==null||old.level==0){if(first==null)first=a.name;continue;}
    if(level>old.level)return "Potential upgrade for "+a.name+" from level "+old.level+" to "+level+". Check requirements first.";
   }
   if(first!=null)return "Can cut "+first+". Confirm its equipped level before spending this gem.";
   if(!matched)return "No matching cut in your current rotation. Save it for another skill.";
   return eligible?"Save it. No level gain for eligible confirmed gems.":"Save it. Your matching skills need a higher tier.";
  }
  if(blocked)return "Hold off. The game reports unmet requirements.";
  double lvl;if(p.SheetTotals.TryGetValue("@Level",out lvl)&&characterLevel>lvl)return "Hold until character level "+characterLevel+".";
  for(int i=0;i<3;i++)if(req[i]>0){
   var current=Scenario.index[16618].Input(p,i);
   if(current.HasValue&&current.Value<req[i])return "Hold off. You need "+Math.Ceiling(req[i]-current.Value)+" more "+Plan.Attr[i]+" in set I.";
  }
  if(kind=="Support"){
   Support g;
   if(!Support.all.TryGetValue(name,out g))return "Support not recognised. Verify compatibility in game.";
   var linked=active.FirstOrDefault(a=>Support.Links(p,a.id).Any(t=>Support.Gem(t)==name));
   if(linked!=null&&g.tags.Contains("Lineage"))return "Already linked to "+linked.name+". Only one copy is allowed.";
   var fit=active.FirstOrDefault(a=>g.Fit(a)>0&&Support.Links(p,a.id).Length<Capacity(p,a.id)&&!Support.Links(p,a.id).Any(t=>Support.all[Support.Gem(t)].family==g.family));
   if(fit!=null)return "Possible link for "+fit.name+". "+(name=="Blade Eruption"?"It can generate Buried Blades on hit.":name=="Elemental Focus"?"This prevents elemental ailments on that skill.":"Confirm a free socket in game.");
   if(linked!=null)return "Already linked to "+linked.name+". No extra benefit from another copy on that skill.";
   return "No confirmed free match. Check compatibility and existing links.";
  }
  if(kind=="Other gem")return "Unknown gem. Check its tooltip before equipping.";
  var target=active.FirstOrDefault(a=>a.name==name);
  if(target==null)return "No match in your current rotation. Keep only if you plan to use this skill.";
  if(sockets>=0&&Support.Links(p,target.id).Length>sockets)return "Hold off. This gem has fewer sockets than your recorded links.";
  string rawOld;
  if(!p.WornGems.TryGetValue(target.id,out rawOld))return "This fits your rotation. Confirm the equipped gem to compare levels.";
  var equipped=Parse(rawOld);
  if(equipped==null||equipped.level==0||level==0)return "Check both gem levels before swapping.";
  if(level>equipped.level)return "Higher level ("+equipped.level+" to "+level+"). Check cost, quality and sockets.";
  return "No level upgrade. Compare quality and sockets before swapping.";
 }
 public string Guide(Profile p){
  var skill=Skills.Of(p);var active=skill==null?new Ability[0]:skill.list;
  var lines=new List<string>();
  if(!cut){
   if(level<=0||level>(uncut=="Support"?5:20))return "Check the gem level in game. No automatic cut recommendation.";
   if(uncut=="Support"){
    var seen=new HashSet<string>();
    foreach(var a in active){
     string options;if(!shortlists.TryGetValue(a.name,out options))continue;
     var suggested=options.Split('|');
     var list=Support.all.Values.Where(s=>CanCut(s,level)&&s.Fit(a)>0&&!Support.Links(p,a.id).Any(t=>Support.all[Support.Gem(t)].family==s.family))
      .Where(s=>!s.tags.Contains("Lineage")&&!s.rule.Contains("-Shock")&&!s.rule.Contains("~Lightning"))
      .Where(s=>suggested.Contains(s.name)||s.name=="Blade Eruption"&&a.name=="Charged Slash")
      .OrderBy(s=>s.name=="Blade Eruption"?-1:Array.IndexOf(suggested,s.name))
      .Where(s=>!s.name.Contains("Lightning")&&!s.name.Contains("Shock")||a.tags.Contains("Lightning"))
      .GroupBy(s=>s.family).Select(group=>group.OrderByDescending(x=>int.Parse(x.tier)).First()).Take(4).Select(s=>s.name).ToArray();
     if(list.Length>0&&Support.Links(p,a.id).Length<Capacity(p,a.id)&&seen.Add(a.id))lines.Add(a.name+"   /   "+string.Join(", ",list));
    }
    if(lines.Count==0)lines.Add("No short-listed support for your selected skills. Check Gemcutting.");
    lines.Add("Shortlist for mapped abilities only. Tier and support-list matches. Confirm a free socket, family, cost and availability. Lineage drops excluded.");
   }else{
    foreach(var a in active){
     int min=Tier(a.name,uncut);if(min==0)continue;
     GemInfo old=p.WornGems.ContainsKey(a.id)?Parse(p.WornGems[a.id]):null;
     lines.Add(a.name+"   /   "+(min>level?"Needs level "+min:old==null||old.level==0?"Cut available. Check current level.":old.level>=level?"No level gain":"Possible upgrade from "+old.level+" to "+level));
    }
    if(lines.Count==0)lines.Add("No selected "+uncut.ToLowerInvariant()+" gem matches this cutting table.");
    lines.Add(uncut=="Spirit"?"Check available Spirit and reservation before enabling.":"Check weapon type, mana cost and attribute requirements before upgrading.");
    lines.Add("Only the matching gem type counts. Granted skills and triggered subskills may not be cuttable.");
   }
   return string.Join("\n",lines);
  }
  if(kind=="Support"){
   Support s;
   if(Support.all.TryGetValue(name,out s)){
    lines.Add(s.Detail());
    if(s.tags.Contains("Lineage"))lines.Add("Lineage support. One copy across skills. Not a standard uncut option.");
    foreach(var a in active){
     int fit=s.Fit(a);var used=Support.Links(p,a.id);
     lines.Add(a.name+"   /   "+(used.Any(t=>Support.Gem(t)==name)?"Already linked":fit<0?"Not listed / incompatible":used.Any(t=>Support.all[Support.Gem(t)].family==s.family)?"Replace related support":used.Length>=Capacity(p,a.id)?"No recorded socket free":fit>0?"Listed. Check open socket.":"Verify in game"));
    }
   }else lines.Add("Unknown support. Check the in-game link rules.");
   lines.Add("Manage sockets under Abilities > Support gems.");
  }else{
   lines.Add(active.Any(a=>a.name==name)?"In your rotation. Confirm only if actually equipped.":"Not in your selected rotation.");
   if(kind=="Spirit")lines.Add("Check Spirit reservation and requirements before enabling.");
   if(Regex.IsMatch(raw,@"(?im)^Corrupted\s*$"))lines.Add("Corrupted. Check restrictions before modifying.");
  }
  if(kind=="Skill"||kind=="Spirit"){
   var weapon=Regex.Match(raw,@"(?im)^Requires: *(?!Level|\d)([^\r\n]+)");
   if(weapon.Success)lines.Add("Check weapon   /   "+weapon.Groups[1].Value);
   var cost=Regex.Match(raw,@"(?im)^Cost: *(.+)");
   if(cost.Success)lines.Add("Cost per use   /   "+cost.Groups[1].Value);
   if(p.WornGems.Values.Contains(raw))lines.Add("Confirmed equipped in Forge.");
  }
  if(quality>0)lines.Add("Quality +"+quality+"%. Check skill-specific effects.");
  if(characterLevel>0){
   double lvl;
   lines.Add("Requires character level "+characterLevel+(p.SheetTotals.TryGetValue("@Level",out lvl)?(lvl<characterLevel?"   /   too low":"   /   met"):"   /   verify in game"));
  }
  if(sockets>=0){
   var matching=active.FirstOrDefault(t=>t.name==name);
   int used=matching==null?0:Support.Links(p,matching.id).Length;
   lines.Add(sockets+" support sockets. "+used+" links recorded."+(used>sockets?" Too many links.":""));
  }
  if(reservation>=0)lines.Add("Reserves "+reservation+" Spirit before other changes. Check available Spirit.");
  if(blocked)lines.Add("Game reports an unmet requirement.");
  for(int i=0;i<3;i++)if(req[i]>0){
   var stat=Scenario.index[16618].Input(p,i);
   lines.Add(Plan.Attr[i]+" "+req[i]+" required"+(!stat.HasValue?"   /   F7 to check":stat.Value<req[i]?"   /   short "+(req[i]-stat.Value):"   /   met in set I"));
  }
  return string.Join("\n",lines);
 }
}
