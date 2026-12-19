using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Use local totals from copied equipment, before global modifiers. Evaluate
// both loadouts independently so minima, thresholds and rounding can change.
class EquipmentEffect {
 public string slot,stat,source;
 public double unit,divisor,multiplier;
 public bool lower,local;
 public EquipmentEffect(string slot,string stat,double unit,string source="",double divisor=1,double multiplier=1,bool local=false){
  this.slot=slot;this.stat=stat;this.unit=unit;this.source=source;
  this.divisor=divisor;this.multiplier=multiplier;this.local=local;lower=source=="";
 }
 static Dictionary<string,EquipmentEffect> rules=new Dictionary<string,EquipmentEffect>{
  {"10998/0",new EquipmentEffect("Helmet","Stun threshold",.05)},
  {"9736/0",new EquipmentEffect("Boots","Ailment threshold",.05)},
  {"31724/0",new EquipmentEffect("Boots","Armour",.035,"Energy Shield",1,2)},
  {"51446/0",new EquipmentEffect("Gloves","Evasion Rating",.018,"Armour")},
  {"55193/0",new EquipmentEffect("Helmet","Evasion Rating",.018,"Energy Shield")},
  {"18959/0",new EquipmentEffect("Helmet","Energy Shield",.1,"Armour",8)},
  {"34324/0",new EquipmentEffect("Body","Energy Shield",.1,"Evasion Rating",12)},
  {"59589/0",new EquipmentEffect("Helmet/Boots/Gloves","Armour",.035,"Req str",1,1.5)},
  {"27950/1",new EquipmentEffect("Body/Helmet/Gloves/Boots/Shield","Stun threshold",.05,"Armour",1,.3)},
  {"3188/0",new EquipmentEffect("Body","Thorns",.08,"Armour",1,.1)},
  {"1823/1",new EquipmentEffect("Helmet","Energy Shield",.1,"Energy Shield",1,.7,true)},
  {"5728/0",new EquipmentEffect("Body","Armour",.035,"Armour",1,.6,true)},
  {"5728/1",new EquipmentEffect("Body","Energy Shield",.1,"Energy Shield",1,.6,true)},
  {"32416/0",new EquipmentEffect("Body","Armour",.035,"Armour",1,.8,true)},
  {"59720/0",new EquipmentEffect("Body","Evasion Rating",.018,"Evasion Rating",1,1,true)}
 };
 public static EquipmentEffect Find(Mechanic m){
  EquipmentEffect value;return rules.TryGetValue(m.Key,out value)?value:null;
 }
 public bool Applies(string changed){return slot.Split('/').Contains(changed);}
 public double Value(Profile p,string changed=null,Item next=null){
  double total=0;
  foreach(string key in slot.Split('/')){
   Item item=next;
   if(key!=changed){
    string raw;if(p==null||!p.Gear.TryGetValue(key,out raw)||string.IsNullOrEmpty(raw))continue;
    item=new Item(raw,raw.Contains("Item Class:")?null:key);
   }
   if(item==null||item.Blocked)continue;
   if(key=="Shield"&&!Regex.IsMatch(item.Raw,@"(?im)^Item Class: (?:Shields?|Targes?|Bucklers?)\s*$"))continue;
   total+=lower?Math.Min(item.Get("Armour"),item.Get("Evasion Rating")):item.Get(source);
  }
  return Math.Floor(total/divisor)*multiplier;
 }
 public static string Number(double v){return v.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);}
}
partial class Item {
 static double EquipmentScore(Profile p,Effects tree,string slot,Item n,Item b,Priorities impact,List<string> rows,double[] sums,ref double total,Rationale why=null){
  double change=0;
  foreach(var rule in tree.rules){
   var fx=EquipmentEffect.Find(rule);
   if(fx==null||!fx.Applies(slot)||rule.Assigned(p)!="")continue;
   double old=fx.Value(p,slot,b),now=fx.Value(p,slot,n);
   if(old==now)continue;
   int group=fx.stat=="Thorns"?0:1;
   double factor=fx.local?1:tree.Factor(fx.stat,tree.model);
   if(group==1)factor*=Priorities.Defence(p,fx.stat,false);
   double raw=(now-old)*fx.unit*factor;
   double pts=raw*Priorities.Scale(p,fx.stat,group);
   if(why!=null)why.Add(pts,Priorities.Number(now-old)+" "+fx.stat+" from "+Node.index[rule.id].name);
   impact.Count(fx.stat,group,raw,p.Combo==true);
   sums[group]+=pts;change+=pts;total+=Math.Abs(pts);
   rows.Add(Node.index[rule.id].name+"   "+fx.stat+"   "+EquipmentEffect.Number(old)+" -> "+EquipmentEffect.Number(now)+"   ("+Priorities.Number(now-old)+")   "+Priorities.Number(pts)+" pts");
  }
  return change;
 }
}

#if VERIFY
partial class Item {
 static int[] PathTo(int target){
  var back=new Dictionary<int,int>();var q=new Queue<int>();
  foreach(int r in global::Skills.starts[0]) {back[r]=0;q.Enqueue(r);}
  while(q.Count>0){
   int id=q.Dequeue();if(id==target)break;
   foreach(int v in Plan.edges[id])if(!back.ContainsKey(v)&&Node.index[v].r!=16&&Plan.info[v][3]==""){back[v]=id;q.Enqueue(v);}
  }
  var path=new List<int>();while(target!=0){path.Add(target);target=back[target];}return path.ToArray();
 }

 public static void EquipmentTests(){
  Func<string,int,int,int,Item> make=(kind,a,e,es)=>new Item("Item Class: "+kind+"\nRarity: Rare\nTrial\nTest\n--------\n"+(a>0?"Armour: "+a+" (augmented)\n":"")+(e>0?"Evasion Rating: "+e+" (augmented)\n":"")+(es>0?"Energy Shield: "+es+" (augmented)\n":"")+"Requires: Level 20, 21 Str, 12 Dex\n--------\nItem Level: 20");
  var p=new Profile{Known=true,ChaosKnown=true};
  foreach(string kind in new[]{"Helmets","Boots","Gloves","Body Armours"}){
   var v=make(kind,200,150,33);p.Gear[v.Slot]=v.Raw;
  }
  var expected=new Dictionary<string,double>{{"10998/0",150},{"9736/0",150},{"31724/0",66},{"51446/0",200},{"55193/0",33},{"18959/0",25},{"34324/0",12},{"59589/0",94.5},{"27950/1",240},{"3188/0",20},{"1823/1",23.1},{"5728/0",120},{"5728/1",19.8},{"32416/0",160},{"59720/0",150}};
  var effects=Mechanic.all.Where(x=>x.kind=="Equipment").ToArray();
  if(effects.Length!=15)throw new Exception("Equipment rule count");
  foreach(var m in effects){
   var fx=EquipmentEffect.Find(m);
   if(Math.Abs(fx.Value(p)-expected[m.Key])>.00001||Math.Abs(m.Points(p,null)-fx.unit*expected[m.Key])>.00001)throw new Exception("Item formula "+m.Key);
   if(fx.Value(new Profile())!=0)throw new Exception("Missing gear "+m.Key);
  }
  var step=EquipmentEffect.Find(effects.Single(m=>m.id==18959));
  if(step.Value(p,"Helmet",make("Helmets",199,33,0))!=24)throw new Exception("Rounding");
  foreach(int id in new[]{10998,9736}){
   var m=effects.Single(v=>v.id==id);
   var fx=EquipmentEffect.Find(m);var slot=fx.slot;string kind=id==10998?"Helmets":"Boots";
   var b=make(kind,200,150,0);var n=make(kind,350,80,0);p.Gear[slot]=b.Raw;
   var baseTree=new Effects(new[]{id},null,p);
   foreach(int a in new[]{0,1,8,79,80,81,149,150,151,350,1024})
   foreach(int e in new[]{0,1,8,79,80,81,149,150,151,350,1024}){
    var candidate=make(kind,a,e,0);
    if(fx.Value(p,slot,candidate)!=(a<e?a:e))throw new Exception("Minimum grid");
    double volume=0;var buckets=new double[3];
    var points=EquipmentScore(p,baseTree,slot,candidate,b,new Priorities(),new List<string>(),buckets,ref volume);
    if(Math.Abs(points-((a<e?a:e)-150)*.05)>.00001||buckets[1]!=points)throw new Exception("Point grid");
   }
   double none=0;
   if(EquipmentScore(p,baseTree,"Gloves",make("Gloves",5,2,0),make("Gloves",50,40,0),new Priorities(),new List<string>(),new double[3],ref none)!=0)throw new Exception("Wrong slot");
   var scaled=new Effects(new[]{id,9825},null,p);
   if(Math.Abs(EquipmentScore(p,scaled,slot,n,b,new Priorities(),new List<string>(),new double[3],ref none)+3.85)>.00001)throw new Exception("Threshold scaling");
   Console.WriteLine("121 armour / evasion pairs plus slot and scaling checks PASS");
   if(baseTree.Factor("Armour")!=1.25||baseTree.Factor("Evasion Rating")!=1.25)throw new Exception("Global defences");
   if(fx.Value(p,slot,make(kind,400,0,0))!=0||fx.Value(p,slot,make(kind,0,400,0))!=0||fx.Value(p,slot,make(kind,84,84,0))!=84)throw new Exception("Minimum "+id);
   double abs=0;var rows=new List<string>();var sums=new double[3];
   double pts=EquipmentScore(p,baseTree,slot,n,b,new Priorities(),rows,sums,ref abs);
   if(pts!=-3.5||sums[1]!=pts||sums[0]!=0||abs!=3.5)throw new Exception("Survival score "+pts);
   p.Passives=PathTo(id);
   var msg=Compare(p,n,slot);
   if(!msg.Contains(Node.index[id].name+"   "+fx.stat+"   150 -> 80   (-70)"))throw new Exception("F8 "+id+" "+msg.Substring(0,Math.Min(600,msg.Length)));
   var model=new Plan(p,1,false,false);double before=model.Score(id);
   p.Gear[slot]=n.Raw;
   if(model.Score(id)>=before||!Compare(p,b,slot).Contains("80 -> 150   (+70)"))throw new Exception("Reverse "+id);
   p.GearRules[m.Key]="Life=5";
   if(Compare(p,b,slot).Contains("80 -> 150"))throw new Exception("Override counted twice");
   p.GearRules.Clear();p.Passives=new int[0];
   if(Compare(p,b,slot).Contains("80 -> 150"))throw new Exception("Unallocated");
   Console.WriteLine(Node.index[id].name+" PASS   "+rows[0]);
  }
  Console.WriteLine("15 equipment formulas, minimum, missing stats, rounding, connected gear, route and overrides PASS");
 }
}
#endif
