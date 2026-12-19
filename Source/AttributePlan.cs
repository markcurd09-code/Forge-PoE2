using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

partial class Plan {
 public class Pick {
  public int stat;
  public string why;
  public string Title {get{return "+5 "+Attr[stat];}}
 }
 public static readonly string[] Attr={"Strength","Dexterity","Intelligence"};
 static readonly string[] Abbr={"Str","Dex","Int"};
 public static bool IsChoice(int id){return Node.index[id].effects=="Choice=5";}
 public static string Step(Pathway r,int id){
  Pick choice;
  return r!=null&&r.picks.TryGetValue(id,out choice)?choice.Title:info[id][1];
 }
 public static int Selected(Profile p,int id){
  var old=(p.Picks??new string[0]).FirstOrDefault(v=>v!=null&&v.StartsWith(id+"="));
  return old==null?-1:Array.IndexOf(Abbr,old.Split('=')[1]);
 }
 static void Flat(int id,double[] stats,int sign){
  foreach(var entry in Node.index[id].effects.Split(';')){
   var t=entry.Split('=');int k=Array.IndexOf(Abbr,t[0]);int n;
   if(k>=0&&t.Length==2&&int.TryParse(t[1],out n))stats[k]+=sign*n;
  }
  foreach(string line in info[id][2].Split('|')){
   var all=Regex.Match(line.Trim(),@"^\+(\d+) to all Attributes$",RegexOptions.IgnoreCase);
   if(all.Success)for(int j=0;j<3;j++)stats[j]+=sign*int.Parse(all.Groups[1].Value);
  }
 }
 internal class Allocation {
  double[] baseline=new double[3],need=new double[3];
  string[] source=new string[3];
  bool[] known=new bool[3];
  HashSet<int> taken;
  bool physical,caster,accuracy,life,speed,unresolved;
  public Allocation(Profile p,bool fresh,Skills skills,bool preset){
   var equipped=p.Gear.Keys.Union(preset?new[]{"Shield","2H weapon"}:new string[0]).Select(k=>new{slot=k,item=preset&&k=="Shield"?new Item(Forge.ParryShield):preset&&k=="2H weapon"?new Item(Forge.Finisher):Gear(p,k)}).Where(t=>t.item!=null).ToList();
   taken=new HashSet<int>(Node.Connected(p.Passives,Skills.Zone(p)));
   physical=skills!=null?skills.Has("WeaponHit"):p.Combo==true||equipped.Any(t=>t.slot=="Weapon"||t.slot=="2H weapon");
   caster=skills!=null&&(skills.Has("Caster")||skills.Has("Minion"));
   string priority=p.Focus=="Single stat"?p.Single:p.Focus=="Top 3"&&p.Rank!=null?p.Rank.FirstOrDefault():"";
   accuracy=priority=="Accuracy";life=priority=="Maximum life"||priority=="Survivability"||p.Focus=="Defence";speed=priority=="Attack speed";
   for(int i=0;i<3;i++){
    double? current=Scenario.index[16618].Input(p,i);
    known[i]=current.HasValue;
    if(!known[i])continue;
    baseline[i]=current.Value;
    if(skills!=null)foreach(var a in skills.list){
     string raw;if(!p.WornGems.TryGetValue(a.id,out raw))continue;
     var gem=GemInfo.Parse(raw);
     if(gem!=null&&gem.req[i]>need[i]){need[i]=gem.req[i];source[i]=a.name+" needs "+need[i]+" "+Abbr[i];}
    }
    if(preset)baseline[i]+=equipped.First(t=>t.slot=="Shield").item.Get(Attr[i])-(p.Gear.ContainsKey("Shield")?Gear(p,"Shield").Get(Attr[i]):0);
    Func<string,double> bonus=slot=>equipped.Where(t=>t.slot==slot&&!t.item.Blocked).Sum(t=>t.item.Get(Attr[i]));
    double difference=bonus("Weapon")+bonus("Shield")-bonus("2H weapon");
    bool alternate=equipped.Any(t=>t.slot=="2H weapon");
    foreach(var pair in equipped){
     double req=pair.item.Get("Req "+Abbr[i].ToLowerInvariant());
     if(req<=0)continue;
     bool shared=pair.slot!="Weapon"&&pair.slot!="Shield"&&pair.slot!="2H weapon";
     double adjust=pair.slot=="2H weapon"?difference:shared&&alternate?Math.Max(0,difference):0;
     if(req+adjust>need[i]){
      need[i]=req+adjust;
      source[i]=pair.item.Name+" needs "+req+" "+Abbr[i]+(adjust!=0?" in set II":"");
     }
    }
   }
   if(fresh){
    foreach(int id in taken){
     Flat(id,baseline,-1);
     if(IsChoice(id)){
      int k=Selected(p,id);
      if(k>=0)baseline[k]-=5;else unresolved=true;
     }
    }
    taken.Clear();
    if(unresolved)for(int i=0;i<3;i++)known[i]=false;
   }
   for(int i=0;i<3;i++)if(baseline[i]<0)known[i]=false;
  }
  public void Fill(Pathway route){
   var stats=(double[])baseline.Clone();
   var active=new HashSet<int>(taken);
   var spent=new int[3];
   bool defence=(route.bias??route.label)=="More defence"||life;
   bool damage=(route.bias??route.label)=="More damage";
   foreach(int id in route.ids){
    if(IsChoice(id)){
     double[] merits={defence?1.65:1,physical?(accuracy?2.15:damage?1.65:1.11):.1,caster?(physical?1.08:1.48):.1};
     string[] reasons={"Maximum life for survivability.","Accuracy for your attack skills.","Mana for your selected skills."};
     for(int i=0;i<3;i++){
      merits[i]/=1+.09*spent[i];
      if(!known[i]||stats[i]>=need[i])continue;
      merits[i]=1000+Math.Min(500,need[i]-stats[i]);
      reasons[i]=source[i]+". "+(stats[i]+5>=need[i]?"Requirement reached.":"Still short by "+Math.Ceiling(need[i]-stats[i]-5)+".");
     }
     if(active.Contains(48418)&&merits[0]<1000){merits[0]+=.3;reasons[0]="Hefty Unit also adds 15 stun threshold.";}
     if(active.Contains(40292)&&physical&&merits[0]<1000){merits[0]+=.24;reasons[0]="Nimble Strength also adds accuracy.";}
     if(active.Contains(54031)&&merits[1]<1000){merits[1]+=.32;reasons[1]="The Great Boar also grants life and stun threshold.";}
     if(active.Contains(53185)&&merits[2]<1000){merits[2]+=.5;reasons[2]="The Winter Owl also adds accuracy.";}
     if(known[1]&&physical&&active.Contains(31172)&&stats[1]<240&&merits[1]<1000){
      var threshold=(Math.Floor(stats[1]/20)+1)*20;
      if(stats[1]+5>=threshold){merits[1]+=speed?6:4;reasons[1]="Falcon Technique reaches "+threshold+" Dex for another 1% attack speed.";}
     }
     if(active.Contains(16618)&&known.All(v=>v)){
      int low=Array.IndexOf(stats,stats.Min());
      if(merits[low]<1000){
       var next=(double[])stats.Clone();next[low]+=5;
       bool gain=Math.Floor(next.Min()/5)>Math.Floor(stats.Min()/5);
       merits[low]+=gain?3:.22;
       reasons[low]=gain?"Jack of all Trades adds 2% increased damage.":"Raise your lowest attribute for Jack of all Trades.";
      }
     }
     int k=Array.IndexOf(merits,merits.Max());
     string total=known[k]?"Estimated "+Abbr[k]+"   "+Math.Floor(stats[k])+" to "+Math.Floor(stats[k]+5):"Build estimate only";
     string tip=known.All(v=>v)?"":unresolved?"\nUnconfirmed picks limit fresh estimates.":"\nF7 checks gear needs with sheet totals.";
     route.picks[id]=new Pick{stat=k,why=reasons[k]+"\n"+total+tip};
     stats[k]+=5;spent[k]++;
    }
    Flat(id,stats,1);active.Add(id);
   }
  }
 }
}
