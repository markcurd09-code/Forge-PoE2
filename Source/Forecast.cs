
using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

partial class Plan {
 bool exampleGear;
 internal class Outlook {
  public int n;
  public string attack,guard,attrs;
  public string Short(string value){var parts=value.Split('|');return parts[0].Trim()+(parts.Length>1?" (+"+(parts.Length-1)+" more)":"");}
 }
 static string Signed(double n){return n.ToString("+0.##;-0.##;0");}
 internal Outlook Preview(Pathway path,int limit){
  var ids=path.ids.Where(id=>!owned.Contains(id)).Distinct().Take(limit).ToArray();
  var old=fresh?new string[0]:profile.Picks??new string[0];
  var picks=ids.Where(path.picks.ContainsKey).Select(id=>id+"="+Abbr[path.picks[id].stat]).Concat(old).ToArray();
  var a=new Effects(owned,old,profile);
  var b=new Effects(owned.Concat(ids),picks,profile);
  Func<string,double> diff=k=>b.Get(k)-a.Get(k);
  var hit=new List<string>();var guard=new List<string>();var attrs=new List<string>();
  Action<List<string>,string,double,double> relative=(lines,label,x,y)=>{
   if(x>0&&Math.Abs(y-x)>.000001)lines.Add(Signed(100*(y/x-1))+"% "+label);
  };
  var keys=new[]{"Physical DPS","Lightning DPS","Cold DPS","Fire DPS","Chaos DPS","Other DPS"};
  if(combo||skills!=null&&skills.Has("WeaponHit")){
   foreach(string slot in new[]{"2H weapon","Weapon"}){
    var w=exampleGear&&slot=="2H weapon"?new Item(Forge.Finisher):Gear(profile,slot);
    if(w==null||w.Blocked)continue;
    bool big=Item.TwoHand(w.Raw),blade=Item.IsSword(w.Raw);
    Func<Effects,double> damage=t=>{
     t.weaponType=w.Raw;
     return keys.Sum(k=>w.Get(k)*(combo&&blade?Item.ComboFactor(t,k,big):t.Factor(k,skills,big,blade)));
    };
    relative(hit,big?"2H attack":"main attack",damage(a),damage(b));
   }
  }
  if(skills!=null&&skills.Has("Caster")){
   foreach(var el in new[]{"Lightning","Cold","Fire","Physical","Chaos"}){
    if(!skills.Together("Caster",el))continue;
    string line="Adds 1 to 1 "+el+" Damage to Spells";
    relative(hit,el+" spell scaling",a.SpellFactor(line),b.SpellFactor(line));
   }
  }
  Action<List<string>,string,string> add=(lines,k,label)=>{
   if(Math.Abs(diff(k))>.00001)lines.Add(Signed(diff(k))+label);
  };
  foreach(string k in new[]{"Damage","Attack","Physical","Lightning","Cold","Fire","Chaos","Elemental","AttackElemental","Melee","Sword","TwoHand","OneHand","Spell","Minion","Projectile","Area","AttackAreaDamage","Bow","Speed","Cast","SkillSpeed","Crit","CritBonus","Accuracy","ShockChance","LightningPenetration"}){
   var names=new Dictionary<string,string>{{"Speed","attack speed"},{"Cast","cast speed"},{"Crit","crit chance"},{"CritBonus","crit bonus"},{"AttackElemental","elemental attack damage"},{"TwoHand","two-handed damage"},{"OneHand","one-handed damage"},{"ShockChance","shock chance"},{"LightningPenetration","lightning penetration"},{"SkillSpeed","skill speed"},{"AttackAreaDamage","area attack damage"}};
   add(hit,k,"% "+(names.ContainsKey(k)?names[k]:k.ToLowerInvariant()+(k=="Damage"||k=="Accuracy"?"":" damage")));
  }
  foreach(var k in new[]{"Armour","Evasion Rating","Energy Shield"}){
   string key=k=="Energy Shield"?"ES":k=="Armour"?"Armour":"Evasion";
   double gear=0,shieldBase=0;
   foreach(var slot in profile.Gear.Keys.Concat(exampleGear?new[]{"Shield"}:new string[0]).Distinct()){
    if(slot=="2H weapon"||slot=="Weapon")continue;
    var g=exampleGear&&slot=="Shield"?new Item(Forge.ParryShield):Gear(profile,slot);
    if(g==null||g.Blocked)continue;
    gear+=g.Get(k);if(slot=="Shield")shieldBase=g.Get(k);
   }
   Func<Effects,double> defence=t=>(gear+t.Get("Flat"+key))*t.Factor(k)+shieldBase*t.Get("ShieldDefence")/100;
 
   if(gear>0&&Math.Abs(defence(b)-defence(a))>.001)guard.Add(Signed(defence(b)-defence(a))+" "+key.ToLowerInvariant()+" est.");
   add(guard,key,"% "+key+" scaling");add(guard,"Flat"+key," flat "+key);
  }
  foreach(string k in new[]{"Life","Block","ShieldDefence","LifeRegenRate","Stun","Ailment","ESStart","ManaRegen","LifeFlaskRecovery"}){
   add(guard,k,"% "+System.Text.RegularExpressions.Regex.Replace(k,"([a-z])([A-Z])","$1 $2").ToLowerInvariant()+" scaling");
  }
  foreach(var el in new[]{"Fire","Cold","Lightning","Chaos"}){
   int gain=0;
   foreach(var id in ids)foreach(var line in info[id][2].Split('|')){
    var match=System.Text.RegularExpressions.Regex.Match(line.Trim(),@"^\+(\d+)% to (Fire Resistance|Cold Resistance|Lightning Resistance|Chaos Resistance|all Elemental Resistances)$");
    if(match.Success&&(match.Groups[2].Value==el+" Resistance"||el!="Chaos"&&match.Groups[2].Value=="all Elemental Resistances"))gain+=int.Parse(match.Groups[1].Value);
   }
   if(gain>0){
    double before=fresh?double.NaN:Priorities.Current(profile,el,false);
    guard.Add("+"+gain+"% "+el+" res"+(double.IsNaN(before)?"":" (uncapped "+before+" to "+(before+gain)+")"));
   }
  }
  for(int i=0;i<3;i++)add(attrs,Abbr[i]," "+Attr[i]);
  return new Outlook{n=ids.Length,attack=string.Join("  |  ",hit),guard=string.Join("  |  ",guard),attrs=string.Join("  |  ",attrs)};
 }
 internal string Explain(Pathway path,Outlook five,Outlook ten){
  var ids=path.ids.Take(10).ToArray();
  double saveOff=off,saveDef=def;
  var bias=path.bias??path.label;
  var scores=new Dictionary<int,double>();
  try{
   off=bias=="More damage"?1.8:bias=="More defence"?.48:profile.Focus=="Damage"?1.45:profile.Focus=="Defence"?.65:1;
   def=2-off;
   foreach(var id in ids)scores[id]=Score(id);
  }finally{off=saveOff;def=saveDef;}
  var lines=new List<string>();
  lines.Add("WHY THIS PATH    /    "+bias+"    /    "+(fresh?"From zero":owned.Count+" connected points"));
  lines.Add("Focus   "+Priorities.Summary(profile)+"\n"+loadout);
  lines.Add("Skills   "+(skills==null?"General weights":string.Join(", ",skills.list.Select(x=>x.name)))+(combo?"   /   Combo":""));
  lines.Add("Forge compares connected branches up to ten steps away. It divides their combined build score by the point cost raised to 0.84. A lower-value step can unlock a stronger target.");
  if(!string.IsNullOrEmpty(path.firstChoice))lines.Add(path.firstChoice);
  if(skills!=null&&skills.linkSummary!="")lines.Add("Support links   "+skills.linkSummary);
  if(combo)lines.Add("Combo sword estimates use the existing 75% lightning weighting on physical damage. They do not simulate every hit.");
  if(path.label=="Locked")lines.Add("Saved order. These scores use your build today. Recalculate to compare new routes.");
  foreach(var f in new[]{five,ten}.GroupBy(x=>x.n).Select(x=>x.First())){
   lines.Add("NEXT "+f.n+" POINTS    /    cumulative from "+(fresh?"zero":"your scanned tree"));
   int best=ids.Take(f.n).OrderByDescending(id=>scores[id]).First();
   if(scores[best]>0)lines.Add("Highest rated here   #"+(Array.IndexOf(ids,best)+1)+"   "+Step(path,best)+"    /    "+(path.picks.ContainsKey(best)?path.picks[best].why:info[best][2]));
   else lines.Add("This section connects to later steps. No positive individual rating here.");
   lines.Add("Damage   "+(f.attack==""?"No direct change modelled":f.attack));
   lines.Add("Survival   "+(f.guard==""?"No direct change modelled":f.guard));
   if(f.attrs!="")lines.Add("Attributes   "+f.attrs);
  }
  lines.Add("HOW TO READ THE ESTIMATES");
  lines.Add("Main and 2H attack compare saved weapon damage and speed with tree scaling. Spell scaling uses a fixed base hit. Other percentages are passive modifiers. Armour, evasion and ES estimates use saved gear with shield equipped. Do not add these figures together.");
  lines.Add("These are partial estimates. They exclude indirect attribute gains, full skill rotations, crit outcomes, enemy mitigation and unmodelled effects. Read individual conditions below. Ratings are ranking weights, never DPS or damage reduction.");
  lines.Add("STEP BY STEP    /    current ratings");
  int i=0;
  foreach(var id in ids){
   lines.Add((++i).ToString("00")+"    "+Step(path,id)+"   /   "+(scores[id]<=-9999?"excluded today":scores[id].ToString("0.##")+" rating")+"\n"+(path.picks.ContainsKey(id)?path.picks[id].why:info[id][2].Replace("|","\n")));
  }
  return string.Join("\n\n",lines);
 }
}


partial class Forge {
 Label[] outlookLabels=new Label[2];
 Button whyRoute;
 Plan.Outlook fivePreview,tenPreview;
 void ForecastControls(){
  whyRoute=ActionBtn("Why this path?",22,458,168,ShowWhy,true);
  var title=Caption("CUMULATIVE    /    ESTIMATES & PASSIVE MODIFIERS",208,466,469);title.ForeColor=teal;
  for(int i=0;i<2;i++){
   var row=outlookLabels[i]=Caption("",22,499+29*i,656);
   row.Height=27;row.AutoEllipsis=true;row.BackColor=surface;row.ForeColor=ink;row.TextAlign=ContentAlignment.MiddleLeft;
  }
 }
 void UpdateOutlook(Plan.Pathway path){
  whyRoute.Enabled=path!=null;
  foreach(var l in outlookLabels.Take(2))l.Text="";
  if(path==null)return;
  fivePreview=atlas.plan.Preview(path,5);
  tenPreview=path.ids.Length<=5?fivePreview:atlas.plan.Preview(path,10);
  int i=0;
  Func<string,string> shortText=s=>s.Replace("Strength","Str").Replace("Dexterity","Dex").Replace("Intelligence","Int");
  foreach(var f in new[]{fivePreview,tenPreview}.Distinct()){
   outlookLabels[i++].Text="   "+f.n+" pts    Damage   "+(f.attack==""?"none modelled":shortText(f.Short(f.attack)))+"    /    Survival   "+(f.guard==""?"none modelled":shortText(f.Short(f.guard)))+(f.attrs==""?"":"    /    "+shortText(f.Short(f.attrs)));
  }
  if(i==1)outlookLabels[1].Text="   End of this path. All remaining steps are included.";
 }
 void ShowWhy(){
  var path=atlas.plan.routes[routes.SelectedIndex];
  using(var f=new Form{Text="Forge   /   Path forecast",StartPosition=FormStartPosition.CenterParent,BackColor=bg,ClientSize=new Size(790,640),Padding=new Padding(18),MinimizeBox=false})
  using(var box=new RichTextBox{Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,BackColor=bg,ForeColor=ink,Font=Px(16),ReadOnly=true,DetectUrls=false,ScrollBars=RichTextBoxScrollBars.Vertical}){
   f.Controls.Add(box);
   box.Text=atlas.plan.Explain(path,fivePreview,tenPreview);
   int pos=0;
   foreach(string line in box.Text.Split('\n')){
    if(line.StartsWith("NEXT ")||line.StartsWith("WHY ")||line.StartsWith("STEP ")||line.StartsWith("HOW ")){
     box.Select(pos,line.Length);box.SelectionColor=gold;box.SelectionFont=Px(18,true);
    }else if(line.StartsWith("Damage ")||line.StartsWith("Survival ")||line.StartsWith("Attributes ")){
     box.Select(pos,line.IndexOf(' '));box.SelectionColor=teal;
    }
    pos+=line.Length+1;
   }
   box.Select(0,0);box.ScrollToCaret();
   f.KeyPreview=true;f.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)f.Close();};
#if VERIFY
   f.CreateControl();box.CreateControl();
   if(!box.Text.Contains("NEXT ")||box.Text.Length<100)throw new Exception("Missing forecast details");
#else
   f.ShowDialog(this);
#endif
  }
 }
}
