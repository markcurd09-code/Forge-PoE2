using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

// Use the same marginal points as the verdict, including priorities and passive effects.
class Rationale {
 class Part {public double weight;public string text;}
 readonly List<Part> facts=new List<Part>();
 string cap,drop;
 double loss;
 public void Add(double points,string text){
  if(Math.Abs(points)<.005||string.IsNullOrWhiteSpace(text))return;
  text=Regex.Replace(text,@"\s+"," ").Trim();
  facts.Add(new Part{weight=points,text=text.Length>64?text.Substring(0,61)+"...":text});
 }
 public void Resistance(string label,double before,double after){
  string text=label+" resistance falls from "+before+"% to "+after+"%";
  if(before>=75&&after<75&&75-after>loss){cap=text;loss=75-after;}
  else if(after<before&&after<75&&drop==null)drop=text;
 }
 public void Stat(string key,double amount,double pts,double current,bool combo){
  string label=key;
  if(Priorities.Resistance(key)){
   label=key+" resistance";
   if(!double.IsNaN(current)){
    double end=current+amount;
    if(current<75&&end>=75)label+=" reaches 75%";
    else if(current>=75&&end>=75)label+=" above cap";
   }
   Add(pts,Priorities.Number(amount)+"% "+label);return;
  }
  if(key=="Life")label="maximum life";
  if(key=="Mana")label="maximum mana";
  if(key=="Other DPS")label="other weapon DPS";
  if(key=="Added elemental")label="added fire/cold";
  if(key=="Duration")label="skill duration %";
  if(key=="Life regen")label="life per second";
  if(key=="Physical DPS")label=combo?"physical weapon DPS for Charged Slash":"physical weapon DPS";
  if(key=="Lightning DPS")label="lightning weapon DPS";
  if(key=="Block %")label="item block %";
  if(key=="Reload seconds")label="seconds to reload";
  if(key.EndsWith("cost on kill"))label=key+" %";
  bool percent=label.EndsWith(" %");
  Add(pts,Priorities.Number(amount)+(percent?"% ":" ")+(percent?label.Substring(0,label.Length-2):label));
 }
 public static string Line(string detail){
  return detail.Split('\n').FirstOrDefault(t=>t.StartsWith("Why   "))??"";
 }
 public string Explain(string verdict,List<string> warnings,string gemRisk,string[] removed,int unscored,bool same,bool combo){
  var sorted=facts.OrderByDescending(f=>Math.Abs(f.weight)).ToList();
  var positive=sorted.FirstOrDefault(f=>f.weight>0);var negative=sorted.FirstOrDefault(f=>f.weight<0);
  string risk=null;
  Func<string,bool> has=t=>warnings.Any(w=>w.StartsWith(t));
  if(has("Check candidate")||has("Check equip requirements"))risk="The game flags this item as unusable. Check requirements";
  else if(has("Check Parry"))risk="This shield lacks Parry for your combo";
  else if(has("Check weapon   "))risk="Your sword skills need a sword";
  else if(gemRisk!=null)risk=gemRisk.Replace(" short "," would be short by ");
  else if(has("Check lost ability"))risk="You lose "+warnings.First(w=>w.StartsWith("Check lost ability")).Split('/').Last().Trim();
  else if(has("Check set II")||has("Check equipped copy"))risk="The equipped item was inactive when copied. Recheck the weapon set";
  else if(removed.Length>0)risk="You lose "+removed[0];
  else if(has("Missing weapon totals"))risk="Weapon damage is missing. Copy both weapons again";
  else if(unscored>0)risk=unscored==1?"One changed effect has no score":unscored+" changed effects have no score";
  else if(has("Check Spirit"))risk="Less Spirit may disable a reserved skill";
  else if(has("Check resistance")||has("Check chaos resistance"))risk="Use F7 to check the resistance loss";
  else if(has("Check 2H"))risk="Set II resistance totals are unknown";
  else if(has("Check unique"))risk="Verify the unique effects";
  else if(has("Check conditional"))risk="Some effects depend on combat conditions";
  else if(warnings.Count>0&&cap==null&&drop==null)risk=warnings[0].Split('\n')[0].Replace("   /   "," ").Replace("\u001a","to");
  string warning=cap??drop;
  if(risk!=null||warning!=null){
   string caution=risk!=null&&warning!=null?risk+". "+warning:risk??warning;
   string benefit=warning!=null&&risk!=null?"":positive!=null?" Best gain is "+positive.text+".":negative!=null&&warning==null?" Main loss is "+negative.text+".":"";
   return "Why   "+(verdict=="LIKELY DOWNGRADE"?"Keep yours. ":"Check first. ")+caution.TrimEnd('.')+"."+benefit;
  }
  if(same)return "Why   Keep yours. The copied item matches your saved item.";
  if(verdict=="NO SCORED CHANGE")return "Why   No scored advantage for your current build.";
  if(verdict=="SIDEGRADE"){
   if(positive!=null&&negative!=null)return "Why   Close trade. "+positive.text+" versus "+negative.text+".";
   return "Why   Little impact on your build."+(sorted.Count>0?" Main change is "+sorted[0].text+".":"");
  }
  bool good=verdict=="LIKELY UPGRADE";
  var main=good?positive:negative;var trade=good?negative:positive;
  string lead=good?"Upgrade":"Keep yours";
  if(main==null)return "Why   "+lead+" based on the weighted total. See details.";
  string other=trade!=null?" despite "+trade.text:sorted.Count>1?" and "+sorted[1].text:"";
  return "Why   "+(good?"Upgrade for ":"Keep yours. Swapping means ")+main.text+other+".";
 }
}

#if VERIFY
partial class Forge {
 static void ExplainTests(){
  string ring="Item Class: Rings\nRarity: Rare\nTrial\nGold Ring\n--------\n";
  var p=new Profile{Known=true,ChaosKnown=true,Res=new[]{75,40,20},Passives=new int[0]};
  new Skills(Ability.combo).Apply(p);
  Func<string,string,string> compare=(old,raw)=>{
   p.Gear["Ring 1"]=ring+old;
   return Rationale.Line(Item.Compare(p,new Item(ring+raw),"Ring 1"));
  };
  var gain=compare("+10 to maximum Life","+70 to maximum Life");
  var loss=compare("+70 to maximum Life","+10 to maximum Life");
  var cap=compare("+10% to Fire Resistance","+85 to maximum Life");
  var trade=compare("+20 to maximum Life","+50 to maximum Life\n+5% to Cold Resistance");
  if(!gain.Contains("+60 maximum life")||!gain.Contains("Upgrade")||!loss.Contains("-60 maximum life")||!loss.Contains("Keep yours")||!cap.Contains("75% to 65%")||!trade.Contains("Cold resistance"))throw new Exception("Explanation "+gain+loss+cap+trade);
  if(!compare("+10 to maximum Life","+11 to maximum Life").Contains("Little impact"))throw new Exception("Marginal upgrade");
  if(!compare("+10 to maximum Life","+10 to maximum Life").Contains("matches"))throw new Exception("Identity");
  p.Gear["Shield"]=ParryShield;
  var shield=Rationale.Line(Item.Compare(p,new Item("Item Class: Shields\nRarity: Rare\nTower\nShield\n--------\nArmour: 445\n+99 to maximum Life"),"Shield"));
  if(!shield.Contains("lacks Parry"))throw new Exception(shield);
  p.ScenarioInputs["@Intelligence"]=17;
  p.WornGems["Blade Conduit"]="Item Class: Skill Gems\nRarity: Gem\nBlade Conduit\n--------\nLevel: 9\nRequires: Level 31, 24 Int";
  var risk=compare("+9 to Intelligence","+75 to maximum Life");
  if(!risk.Contains("Blade Conduit would be short by 7 Intelligence"))throw new Exception(risk);
  var stored=Assess(p,new Stored{raw=ring+"+75 to maximum Life"});
  if(Rationale.Line(stored.detail)!=risk)throw new Exception("Collection reason");
  if(!Rationale.Line(Item.Compare(p,new Item(ring+"+5 to maximum Life"),"Ring 2")).Contains("Save your equipped"))throw new Exception("Blank baseline");
  Console.WriteLine("Explanations PASS\n"+gain+"\n"+loss+"\n"+cap+"\n"+trade+"\n"+shield+"\n"+risk);
 }
}
#endif
