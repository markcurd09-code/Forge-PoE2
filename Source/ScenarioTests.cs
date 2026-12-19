#if VERIFY
using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
partial class Forge {
 static void ScenarioChecks(){
  if(Scenario.index.Count!=221)throw new Exception("Node coverage");
  var report=new List<string>{"ID\tNode\tTree constraint\tAbility gate\tSample inputs (synthetic)\tCalculated example\tDefault handling\tItem multiplier fields\tNode description"};
  int checkedCount=0;
  var build=new Profile{Passives=new int[0]};
  new Skills(Ability.combo).Apply(build);
  string ring28="Item Class: Rings\nRarity: Rare\nTest\nGold Ring\n--------\n+5 to Dexterity\n10% increased Projectile Speed\n8% increased Magnitude of Bleeding you inflict";
  build.Gear["Ring 1"]=ring28;
  build.Gear["Shield"]="Item Class: Targes\nRarity: Unique\nArvil's Wheel\nHardwood Targe\n--------\nBlock chance: 28% (augmented)\nArmour: 19 (augmented)\nEvasion Rating: 13 (augmented)";
  build.Gear["Weapon"]="Item Class: One Hand Swords\nRarity: Rare\nTest\nSword\n--------\nPhysical Damage: 20-30";
  var more=new Dictionary<string,int>{{"@Strength",108},{"@Dexterity",79},{"@Intelligence",17},{"@Mana",331},{"@Life",859},{"@Level",44}};
  if(SheetNumber("59","58",3000)!=null||SheetNumber("59","59",3000)!=59||SheetNumber("59%","59%",3000)!=null)throw new Exception("Sheet agreement");
  Func<int,double> first=k=>Scenario.index[k].Evaluate(build)[0];
  if(Scenario.index[31172].Evaluate(build)!=null||first(45599)!=28||first(10500)!=42||first(9290)!=8||first(60764)!=10||first(51850)!=3.8&&Math.Abs(first(51850)-3.8)>.001)throw new Exception("Gear baselines");
  build.Gear["Amulet"]="Item Class: Amulets\nRarity: Unique\nThe Anvil\nBloodstone Amulet\n--------\n41(25-50)% increased Armour\n25% increased Block chance\n+10(5-10)% to maximum Block chance";
  if(Scenario.index[45599].Input(build,1)!=60||first(45599)!=35||Math.Abs(first(51850)-5.2)>.001)throw new Exception("Anvil global stats "+Scenario.index[45599].Input(build,1)+" "+first(45599)+" "+first(51850));
  build.Gear.Remove("Amulet");
  var beforeScan=new Snapshot(build);
  build.SheetTotals=Baselines(build,more);
  if(first(31172)!=3||first(16618)!=6||first(19044)!=9||Math.Abs(first(52880)-17.18)>.001||Scenario.index[31172].Evaluate(build,"Ring 1",new Item(ring28.Replace("+5 ","+6 ")))[0]!=4)throw new Exception("F7 recalculation");
  build.SheetTotals["@Block"]=39-Scenario.Gear(build,"@Block");
  if(first(45599)!=39)throw new Exception("Sheet block");
  beforeScan.Apply(build);if(Scenario.index[31172].Evaluate(build)!=null)throw new Exception("Undo sheet");
  build.SheetTotals=Baselines(build,more);
  build.ScenarioInputs["@Dexterity"]=95;if(first(31172)!=5)throw new Exception("Manual priority");
  build.ScenarioInputs.Clear();
  if(Scenario.index[49770].Evaluate(build)!=null||Scenario.index[53237].Evaluate(build)!=null)throw new Exception("Conduits must not count");
  build.ScenarioInputs["common:#Buried blades nearby"]=2;
  if(first(49770)!=4||first(53237)!=4)throw new Exception("Shared count");
  build.ScenarioInputs.Clear();
  build.Passives=Item.ScenarioPath(10681);
  if(Scenario.index[45599].Input(build,1)<54)throw new Exception("Passive block cap");
  build.Passives=new int[0];
  var profiles28=new List<Profile>{build};
  foreach(string ability in new[]{"Volcanic Fissure","Siege Ballista","Skeletal Storm Mage","Shockwave Totem","Firestorm"}){
   var variant=new JavaScriptSerializer().Deserialize<Profile>(new JavaScriptSerializer().Serialize(build));new Skills(new[]{ability}).Apply(variant);profiles28.Add(variant);
  }
  if(Scenario.index[33496].Evaluate(profiles28[1])[0]!=12||first(33496)!=0||Scenario.index[58817].Evaluate(profiles28[2])[0]!=1||Scenario.index[53910].Evaluate(profiles28[3])[3]!=20)throw new Exception("Ability inference");
  var wand=new Profile();wand.Gear["Weapon"]="Item Class: Wands\nRarity: Rare\nExample\nWand";profiles28.Add(wand);
  var tal=new Profile();tal.Gear["Weapon"]="Item Class: Talismans\nRarity: Rare\nExample\nTalisman";profiles28.Add(tal);
  var sceptre=new Profile();sceptre.Gear["Weapon"]="Item Class: Sceptres\nRarity: Rare\nExample\nSceptre";profiles28.Add(sceptre);
  var audit28=new List<string>{"Node ID\tName\tCoverage\tAutomatic inputs (where applicable)\tOther inputs\tCan reuse manual scenario values\tSource text"};
  foreach(var rule in Scenario.index.Values.OrderBy(t=>t.id)){
   var needed=Enumerable.Range(0,rule.inputs.Length).Where(i=>!Scenario.Auto(rule.inputs[i])).ToArray();
   if(needed.Length==0)continue;
   var inferred=needed.Where(i=>profiles28.Any(h=>rule.Input(h,i).HasValue)).ToArray();
   var rest=needed.Except(inferred).ToArray();
   bool complete=profiles28.Any(h=>rule.Evaluate(h)!=null);
   string state=complete?(needed.Any(i=>Scenario.Sheet(rule.inputs[i])!=null&&rule.inputs[i]!="@Block")?"F7":"Build"):inferred.Length>0?"Partial":"Context";
   audit28.Add(string.Join("\t",rule.id.ToString(),Plan.info[rule.id][1],state,string.Join(", ",inferred.Select(i=>rule.inputs[i])),string.Join(", ",rest.Select(i=>rule.inputs[i])),string.Join(", ",rest.Select(i=>rule.inputs[i]).Where(k=>Scenario.Shared(k)!=null)),Plan.info[rule.id][2]));
  }
  if(audit28.Count!=202)throw new Exception("Automation denominator");
  File.WriteAllLines("Forge-Input-Audit.tsv",audit28,System.Text.Encoding.UTF8);
  Console.WriteLine("Profile, sheet, shared counts, passives and automatic inputs PASS");
  var seed=new Profile();
  foreach(var s in Scenario.index.Values.OrderBy(a=>a.id)){
   var rules=Mechanic.byNode[s.id].Where(m=>m.kind=="Calculation").ToArray();
   if(rules.Length!=1||s.inputs.Length>4||s.weights.Length!=s.fields.Length||s.labels.Length!=s.weights.Length)throw new Exception("Invalid calculation "+s.id);
   var sample=new double[4];
   for(int i=0;i<s.inputs.Length;i++){
    string k=s.inputs[i];
    sample[i]=k.StartsWith("?")?1:k.StartsWith("%")?50:k.StartsWith("@")?100:k.StartsWith("#Skill level")?20:3;
   }
   if(s.id==49770)sample[0]=2;
   if(s.id==60404)sample[2]=8;
   var v=s.Run(sample);
   if(v==null||v.Length!=s.labels.Length||v.Any(t=>double.IsInfinity(t)||double.IsNaN(t)))throw new Exception("Example "+s.id);
   var data=Plan.info[s.id];string start=string.Join(" / ",s.inputs.Select((n,i)=>Scenario.Label(n)+" = "+Scenario.Format(sample[i])));
   string result=string.Join(" / ",s.labels.Select((n,i)=>n+" = "+Scenario.Format(v[i])));
   report.Add(string.Join("\t",s.id,data[1],data[3],s.gate,start,result,s.inputs.Any(n=>!Scenario.Auto(n))?"Set inputs":"Automatic",string.Join(", ",s.fields.Where(t=>t!="")),data[2]));
   if(s.inputs.Select((key,i)=>s.Input(seed,i)).Any(t=>!t.HasValue)&&s.Evaluate(seed)!=null)throw new Exception("Missing input "+s.id);
   foreach(var num in new double[]{0,1,2,5,10,20,100,500}){
    double[] x=new double[4];
    for(int i=0;i<s.inputs.Length;i++)x[i]=s.inputs[i].StartsWith("?")?Math.Min(1,num):s.inputs[i].StartsWith("%")?Math.Min(100,num):num;
    if(s.id==64601)x[3]=Math.Max(1,Math.Min(40,num));
    if(s.id==10500||s.id==45599)x[1]=Math.Max(1,x[1]);
    if(s.id==9085)x[2]=Math.Max(.01,num);
    var y=s.Run(x);
    if(y==null||y.Any(z=>double.IsNaN(z)||double.IsInfinity(z)))throw new Exception("Boundary "+s.id);
    checkedCount++;
   }
  }
  File.WriteAllLines("Node-examples.tsv",report,System.Text.Encoding.UTF8);
  Action<int,int,double,double,double,double,double> check=(key,j,w,x,y,z,want)=>{
   var v=Scenario.index[key].Run(new[]{w,x,y,z});if(v==null||Math.Abs(v[j]-want)>.000001)throw new Exception("Mismatch "+key+" output "+j);
  };
  check(5332,0,5,5,2,0,0);check(5332,1,3,4,2,0,1);check(5332,2,1,2,3,0,1);
  check(32151,0,5,4,5,0,0);check(32151,0,5,5,5,0,1);
  check(9085,2,100,0,2,0,150);check(9085,3,100,0,2,0,50);
  check(6655,0,4,1,0,0,0);check(6655,0,4.01,1,0,0,1);
  check(49770,0,2,0,0,0,4);check(49770,0,0,0,0,0,0);
  check(10500,0,39,75,0,0,57);check(45599,0,89,75,0,0,75);
  check(19288,0,40,20,0,0,16);check(19288,1,40,20,0,0,36);
  check(16618,0,50,54,49,0,18);check(19044,0,299,0,0,0,6);
  check(10873,0,29,0,0,0,24);check(31172,0,260,0,0,0,12);
  check(31172,0,19,0,0,0,0);check(31172,0,20,0,0,0,1);
  check(4810,0,15,3,0,0,3);check(25362,0,6,0,0,0,40);
  check(27417,0,3,0,0,0,66);check(37688,0,4,0,0,0,0);check(47994,2,3,0,0,0,50);
  check(4959,0,1,-20,0,0,0);check(4959,0,1,30,0,0,30);
  check(34497,0,100,.9,0,0,50);check(34497,0,100,1,0,0,150);
  check(54031,0,79,0,0,0,19);check(14793,1,44,500,100,0,40);
  check(15606,0,29,0,0,0,60);check(60404,0,1,1,2,0,.25);
  check(64601,1,1,149,129,20,1);check(64601,2,1,149,129,20,1.2);
  check(64601,3,1,149,129,20,180);check(64601,4,1,149,129,40,462);
  check(64601,4,0,150,150,20,0);check(53607,2,3,0,0,0,30);
  check(63031,0,5,3,0,0,6);check(59263,0,11,0,0,0,20);
  check(65256,0,5,0,0,0,100);check(28329,0,1,0,0,0,0);
  check(28329,0,0,0,0,0,3);check(12324,0,20,0,0,0,1);
  var p=new Profile{Known=true,ChaosKnown=true};
  new Skills(new[]{"Charged Slash"}).Apply(p);
  var ring="Item Class: Rings\nRarity: Rare\nTrial\nGold Ring\n--------\n+";
  p.Gear["Ring 1"]=ring+"5 to Dexterity";
  p.ScenarioInputs["@Dexterity"]=74;
  var q=Scenario.index[31172];
  var candidate=new Item(ring+"6 to Dexterity");
  if(q.Evaluate(p)[0]!=3||q.Evaluate(p,"Ring 1",candidate)[0]!=4)throw new Exception("Dex threshold");
  p.Passives=Item.ScenarioPath(31172);
  if(!Item.Compare(p,candidate,"Ring 1").Contains("Falcon Technique   Attack speed increase %   3 -> 4"))throw new Exception("F8 threshold");
  p.Gear["Ring 1"]=candidate.Raw;
  var json=new JavaScriptSerializer();var copy=json.Deserialize<Profile>(json.Serialize(p));
  if(q.Evaluate(copy)[0]!=4||Effects.Active(copy).count!=p.Passives.Length)throw new Exception("Formula persistence");
  p.ScenarioInputs["59263.0"]=4;
  if(new Effects(new[]{59263},null,p).Get("Speed")!=8)throw new Exception("Sword");
  new Skills(new[]{"Fireball"}).Apply(p);
  if(new Effects(new[]{59263},null,p).Get("Speed")!=0)throw new Exception("Skill mismatch");
  Console.WriteLine("221 scenario examples, "+checkedCount+" range cases, arithmetic checks, gear threshold and profile persistence PASS");
 }
}
partial class Item {public static int[] ScenarioPath(int id){return PathTo(id);}}
#endif