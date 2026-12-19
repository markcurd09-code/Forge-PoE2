using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;

// Expressions are compiled with the application. No executable text is loaded from a profile.
partial class Scenario {
 public int id;
 public string gate;
 public string[] inputs,labels,fields;
 public double[] weights;
 public int[] groups;
 public Func<double,double,double,double,double[]> formula;
 public static Dictionary<int,Scenario> index=new Dictionary<int,Scenario>();
 static double M(double a,double b){return Math.Min(a,b);}
 static double P(double x){return Math.Max(0,x);}
 static double B(bool x){return x?1:0;}
 static double D(double x){return Math.Max(.000001,x);}
 static double F(double x){return Math.Floor(x);}
 static double Lucky(double a,double b){double n=b-a+1;return n<=1?0:(n*n-1)/(6*n);}
 static void Add(int id,string gate,string inputs,string labels,string fields,double[] weights,int[] groups,Func<double,double,double,double,double[]> fn){
  index.Add(id,new Scenario{id=id,gate=gate,inputs=inputs.Length==0?new string[0]:inputs.Split(','),labels=labels.Split(';'),fields=fields.Split(';'),weights=weights,groups=groups,formula=fn});
 }
 public static Scenario For(Mechanic m){
  Scenario s;return (m.kind=="Calculation"||m.kind=="Linked")&&index.TryGetValue(m.id,out s)?s:null;
 }
 public static string Format(double n){return n.ToString("0.###",CultureInfo.InvariantCulture);}
 public static bool Auto(string key){return key=="@ItemES"||key=="@ItemEvasion"||key=="@BootArmour";}
 public string Key(int n){string k=inputs[n];return k.StartsWith("@")?k:id+"."+n;}
 public static double Gear(Profile p,string key,string slot=null,Item candidate=null){
  double v=0;
  if(key=="@Block"){
   string raw;
   if(!p.Gear.TryGetValue("Shield",out raw))return 0;
   var sh=slot=="Shield"?candidate:new Item(raw,raw.Contains("Item Class:")?null:"Shield");
   if(sh==null||sh.Blocked)return 0;
   double bonus=0;
   foreach(int id in Node.Connected(p.Passives,Skills.Zone(p)))
    foreach(var entry in Node.index[id].effects.Split(';'))if(entry.StartsWith("Block="))bonus+=double.Parse(entry.Substring(6),CultureInfo.InvariantCulture);
   return sh.Get("Block %")*(1+(bonus+Gear(p,"@Block chance %",slot,candidate))/100);
  }
  foreach(var pair in p.Gear){
   if(pair.Key=="2H weapon"||string.IsNullOrEmpty(pair.Value))continue;
   if(key=="@BootArmour"&&pair.Key!="Boots")continue;
   if((key=="@ItemEvasion"||key=="@ItemES")&&!new[]{"Gloves","Helmet","Body","Boots"}.Contains(pair.Key))continue;
   var a=slot==pair.Key?candidate:new Item(pair.Value,pair.Value.Contains("Item Class:")?null:pair.Key);
   if(a==null||a.Blocked)continue;
   v+=a.Get(key=="@ItemES"?"Energy Shield":key=="@ItemEvasion"?"Evasion Rating":key=="@BootArmour"?"Armour":key.Substring(1));
  }
  return v;
 }
 public bool Fits(Skills s){return gate==""||s!=null&&gate.Split('/').Any(tag=>s.Has(tag));}
 public double? Input(Profile p,int n,string slot=null,Item candidate=null){
  if(p==null)return null;
  string k=Key(n);
  if(Auto(k))return Gear(p,k,slot,candidate);
  double num;
  if(!Saved(p,n)){
   if(inputs[n].EndsWith(" supports")&&Support.Count(p,inputs[n]).HasValue)return Support.Count(p,inputs[n]);
   var sharedKey=Shared(inputs[n]);
   if(sharedKey!=null&&p.ScenarioInputs!=null&&p.ScenarioInputs.TryGetValue(sharedKey,out num))return num;
   return Infer(p,n,slot,candidate);
  }
  num=p.ScenarioInputs[k];
  return k.StartsWith("@")?P(num+Gear(p,k,slot,candidate)):num;
 }
 public double[] Evaluate(Profile p,string slot=null,Item candidate=null){
  var args=new double[4];
  for(int i=0;i<inputs.Length;i++){
   var num=Input(p,i,slot,candidate);if(!num.HasValue)return null;
   args[i]=num.Value;
  }
  return Run(args);
 }
 public double[] Run(double[] a){
  if(id==64601&&(a[3]<1||a[3]>40||a[3]!=F(a[3])))return null;
  if((id==10500||id==45599)&&a[1]<=0)return null;
  if(id==60404&&a[2]<a[1]||id==9085&&a[2]<=0)return null;
  return formula(a[0],a[1],a[2],a[3]);
 }
 public string Describe(Profile p,Skills s){
  var v=Evaluate(p);
  string note=Node.index[id].r==16?"Keystone preview only. ":Plan.info[id][3]!=""?"Restricted node. ":"";
  if(id==49770||id==53237)note+=(s!=null&&s.Has("BladeSource")?"Blade Eruption linked. Check nearby Buried Blades. ":"No Blade Eruption link. Count only confirmed Buried Blades. ")+"Conduits are excluded. ";
  if(!Fits(s))note+="Profile gate inactive ("+gate+"). ";
  if(p!=null&&inputs.Length>0)note+=string.Join(", ",inputs.Select((key,i)=>Source(p,i)).Distinct())+". ";
  if(v==null)return note+"Open Calculate to set "+string.Join(", ",inputs.Where((key,i)=>!Input(p,i).HasValue).Select(Label))+".";
  return note+string.Join("  /  ",v.Select((n,i)=>labels[i]+" "+Format(n)));
 }
 public static string Label(string k){if(k=="@Block")return "Uncapped block % in set I";return k.TrimStart('?','#','~','@')+(k.StartsWith("@")&&!Auto(k)?" (sheet total, set I)":k.StartsWith("?")?" (1 yes, 0 no)":"");}
 public double Score(Profile p,Skills s,double off=1,double def=1,bool ranked=false){
  if(!Fits(s))return 0;
  var v=Evaluate(p);if(v==null)return 0;
  double score=0;
  for(int i=0;i<v.Length;i++){
   double z=groups[i]==0?off:groups[i]==1?def:1;
   if(ranked&&Priorities.Ranked(p))z*=Priorities.Scale(p,labels[i],groups[i]);
   score+=Math.Max(-40,M(40,v[i]*weights[i]))*z;
  }
  return score;
 }
 public void Apply(Effects tree,Profile p){
  if(!Fits(tree.model))return;
  var v=Evaluate(p);
  if(v==null){tree.review++;return;}
  for(int i=0;i<fields.Length;i++)if(fields[i]!="")tree.Include(fields[i],v[i]);
 }
}
partial class Forge {
 void ScenarioWindow(Scenario s,Action done){
  using(var d=new Form{Text="Node calculator    /    "+profiles.Text,ClientSize=new Size(808,601),BackColor=bg,ForeColor=ink,Font=Font,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   Func<string,int,int,int,int,Label> label=(str,x,y,w,h)=>{var l=new Label{Text=str,Bounds=new Rectangle(x,y,w,h),UseMnemonic=false};d.Controls.Add(l);return l;};
   label(Plan.info[s.id][1]+"    /    #"+s.id,20,15,760,30).ForeColor=teal;
   d.Controls.Add(new TextBox{Bounds=new Rectangle(20,48,768,90),Text=Plan.info[s.id][2].Replace(" | ","\r\n"),ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=panel,ForeColor=ink});
   var values=new NumericUpDown[s.inputs.Length];
   var output=new TextBox{Bounds=new Rectangle(20,345,768,102),Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=panel,ForeColor=ink};d.Controls.Add(output);
   var skills=Skills.Of(p);
   var old=p.ScenarioInputs;var touched=new bool[values.Length];
   Func<bool,Dictionary<string,double>> draft=clear=>{
    var next=new Dictionary<string,double>(old??new Dictionary<string,double>());
    for(int i=0;i<values.Length;i++){
     string k=s.Key(i);if(Scenario.Auto(k))continue;
     string common=Scenario.Shared(s.inputs[i]);
     if(clear){next.Remove(k);if(common!=null)next.Remove(common);continue;}
     if(!touched[i]&&s.Input(p,i).HasValue)continue;
     if(common!=null){next.Remove(k);k=common;}
     next[k]=(double)values[i].Value-(k.StartsWith("@")?Scenario.Gear(p,k):0);
    }
    return next;
   };
   Action show=()=>{
    p.ScenarioInputs=draft(false);
    try{output.Text=s.Describe(p,skills)+"\r\nBase route estimate   "+Scenario.Format(s.Score(p,skills))+" pts before priorities, exclusions and overrides.";}finally{p.ScenarioInputs=old;}
   };
   for(int i=0;i<values.Length;i++){
    string k=s.inputs[i];bool binary=k.StartsWith("?");bool count=k.StartsWith("#")||binary;
    label(s.Source(p,i)+"   /   "+Scenario.Label(k),24,155+44*i,523,34);
    var box=values[i]=new NumericUpDown{Minimum=k.StartsWith("~")?-100000:0,Maximum=binary?1:k.StartsWith("%")?100:k.StartsWith("#Skill level")?40:10000000,DecimalPlaces=count?0:2,Bounds=new Rectangle(558,150+44*i,216,35),Enabled=!Scenario.Auto(k)};
    box.Value=Math.Min(box.Maximum,Math.Max(box.Minimum,(decimal)(s.Input(p,i)??(k.StartsWith("#Skill level")?1:0))));d.Controls.Add(box);
   }
   for(int j=0;j<values.Length;j++){int idx=j;values[j].ValueChanged+=(o,e)=>{touched[idx]=true;show();};}
   label("F7 and build estimates update automatically. Editing pins an override. Matching combat inputs are shared in this profile. Clear removes shared overrides. Save confirms zeros too.",20,462,766,68);
   Action<bool> commit=clear=>{
    p.ScenarioInputs=draft(clear);
    try{
     if(!clear&&(s.Evaluate(p)==null||values.Any(b=>b.DecimalPlaces==0&&b.Value!=decimal.Truncate(b.Value))))throw new Exception("Check the block cap, whole counts, skill level, hit order or time between hits.");
     Save();
    }catch{p.ScenarioInputs=old;throw;}
    d.Close();LiveBuild(true);Replan();done();
   };
   Action<string,int,Action> button=(text,x,action)=>{var b=new Button{Text=text,Bounds=new Rectangle(x,538,235,42),FlatStyle=FlatStyle.Flat};b.Click+=(o,e)=>Safe(action);d.Controls.Add(b);};
   button("Save inputs",20,()=>commit(false));button("Clear these inputs",281,()=>commit(true));button("Close",548,()=>d.Close());
   show();d.ShowDialog(this);
  }
 }
}
partial class Item {
 static double ScenarioScore(Profile p,Effects tree,string slot,Item n,Item b,Priorities impact,List<string> rows,double[] sums,ref double total,Rationale why=null){
  double change=0;
  if(slot=="2H weapon"||b.Blocked||n.Blocked)return 0;
  foreach(var m in tree.rules){
   if(m.kind!="Calculation"||m.Assigned(p)!="")continue;
   var s=Scenario.index[m.id];
   if(!s.Fits(tree.model)||!s.inputs.Any(k=>k.StartsWith("@")||Scenario.Sheet(k)!=null||k.StartsWith("~Net ")||k=="Armour"||k=="?Using thorns"||k=="Evasion before conversion"))continue;
   var old=s.Evaluate(p,slot,b);var next=s.Evaluate(p,slot,n);
   if(old==null||next==null){
    rows.Add(Node.index[m.id].name+"   Set sheet totals in Effect rules > Calculate.");continue;
   }
   for(int j=0;j<old.Length;j++){
    if(Math.Abs(next[j]-old[j])<.00001||s.weights[j]==0)continue;
    int group=s.groups[j];
    double raw=(next[j]-old[j])*s.weights[j];
    string label=s.labels[j];
    if(group==1)raw*=Priorities.Defence(p,label,false);
    if(m.id==48418)raw*=tree.Factor("Stun threshold");
    if(m.id==54031)raw*=tree.Factor("Life");
    if(m.id==40292)raw*=tree.Factor("Accuracy Rating");
    double pts=raw*Priorities.Scale(p,label,group);
    sums[group]+=pts;change+=pts;total+=Math.Abs(pts);impact.Count(label,group,raw,p.Combo==true);
    if(why!=null)why.Add(pts,Priorities.Number(next[j]-old[j])+" "+label+" from "+Node.index[m.id].name);
    rows.Add(Node.index[m.id].name+"   "+label+"   "+Scenario.Format(old[j])+" -> "+Scenario.Format(next[j])+"   "+Priorities.Number(pts)+" pts");
   }
  }
  return change;
 }
}