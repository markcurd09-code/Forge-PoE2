using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Collections.Generic;
using System.Windows.Forms;
class Effects{
 Dictionary<string,double> sums=new Dictionary<string,double>();
 public void Include(string k,double v){sums[k]=Get(k)+v;}
 public double Get(string k){return sums.ContainsKey(k)?sums[k]:0;}
 public int count,review;
 public List<Mechanic> rules=new List<Mechanic>();
 public bool shield;
 public Skills model;
 public Profile current;
 public string weaponType;
 public bool Uses(Skills skills,string tag,bool two){
  if(skills==null)return false;
  if(tag=="Area")return skills.Together("WeaponHit","AoE");
  if(tag=="Projectile")return skills.Together("WeaponHit","Projectile");
  if(!new[]{"Dagger","Bow","Crossbow","Quarterstaff","Sword","Mace","Axe","Flail","Spear"}.Contains(tag))return skills.Has(tag);
  string raw=weaponType;
  if(raw==null&&current!=null)current.Gear.TryGetValue(two?"2H weapon":"Weapon",out raw);
  if(!string.IsNullOrEmpty(raw)&&raw.Contains("Item Class:"))return skills.Has("WeaponHit")&&System.Text.RegularExpressions.Regex.IsMatch(raw,@"(?im)^Item Class: (?:One[- ]Hand(?:ed)? |Two[- ]Hand(?:ed)? )?"+(tag=="Quarterstaff"?"Quartersta(?:ff|ves)":tag)+@"s?\s*$");
  return skills.Has(tag)||tag=="Dagger"&&skills.Has("Dagger & Trap")&&skills.Has("WeaponHit")&&!skills.Has("Trap");
 }
 public static string[] initialPicks={"28370=Str","48635=Str","52125=Str","54099=Str","56608=Str","21755=Dex","54282=Dex","56978=Dex","7741=Dex","63526=Int","2847=Int"};
 public Effects(IEnumerable<int> ids,string[] picks=null,Profile profile=null){
 current=profile;if(profile!=null)model=Skills.Of(profile);
 foreach(int id in ids.Distinct()){
 Node node;if(!Node.index.TryGetValue(id,out node))continue;
 count++;
 foreach(string pair in node.effects.Split(';')){var t=pair.Split('=');if(t[0]=="Rule"){
 var rule=Mechanic.all[int.Parse(t[1])];rules.Add(rule);
 var assigned=rule.Assigned(profile).Split('=');
 if(assigned.Length==2){sums[assigned[0]]=Get(assigned[0])+double.Parse(assigned[1],CultureInfo.InvariantCulture);continue;}
 if(rule.kind=="Linked")continue;
 if(rule.kind=="Calculation"){Scenario.index[id].Apply(this,profile);continue;}
 if(rule.rate==0||rule.condition!=""&&rule.Fraction(profile)==0)review++;
 if(rule.Fraction(profile)==0)continue;
 if(profile!=null&&rule.condition!=""&&!rule.Enabled(profile,Skills.Of(profile)))continue;
 foreach(string field in rule.Field().TrimStart('-').Split('/'))if(field!="")sums[field]=Get(field)+rule.Magnitude(profile)*rule.Fraction(profile)*(rule.Field().StartsWith("-")?-1:1);
 continue;}
 if(t[0]=="Choice"&&picks!=null){
 var choice=picks.FirstOrDefault(x=>x.StartsWith(id+"="));if(choice!=null)t[0]=choice.Split('=')[1];}
 sums[t[0]]=Get(t[0])+double.Parse(t[1],CultureInfo.InvariantCulture);}
 }}
 public string Report(){return count+" connected main-tree nodes\n"+string.Join("\n",sums.OrderBy(x=>x.Key).Select(x=>x.Key+"    "+x.Value.ToString("0.##")+(System.Text.RegularExpressions.Regex.IsMatch(x.Key,"^(Str|Dex|Int|Choice|FlatArmour|FlatEvasion|FlatES|FlatAccuracy|StunPerDex|AccuracyPerInt|AilmentPerDex|StunPerStr|ShockGround|Socket|Unknown)$")?"":"%")));}
 public static Effects Active(Profile p){return new Effects(Node.Connected(p.Passives,Skills.Zone(p)),p.Picks,p){model=Skills.Of(p)};}
 public double SpellFactor(string line){
 string k=line.ToLowerInvariant();
 if(k.StartsWith("minions deal ")&&k.EndsWith("increased damage"))return 1;
 if(!k.StartsWith("adds ")||!k.EndsWith(" to spells"))return 1;
 double bonus=Get("Damage")+Get("Spell")+(model!=null&&model.Together("Caster","Projectile")?Get("Projectile"):0)+(model!=null&&model.Together("Caster","AoE")?Get("SpellAreaDamage")+Get("Area"):0);
 foreach(var el in new[]{"Physical","Lightning","Cold","Fire","Chaos"})if(k.Contains(el.ToLowerInvariant()))bonus+=Get(el)+(el=="Chaos"||el=="Physical"?0:Get("Elemental"));
 return (1+bonus/100)*(model!=null&&model.Has("ManualCast")?1+(Get("Cast")+Get("SkillSpeed"))/100:1);
 }
 public double Factor(string k,Skills skills=null,bool two=false,bool sword=true){
 double damage=Get("Damage")+Get("Attack")+(skills==null||skills.Has("Melee")?Get("Melee"):0)+(two?Get("TwoHand"):Get("OneHand"))+(sword?Get("Sword"):0);
 if(skills!=null){
 foreach(string tag in new[]{"Bow","Crossbow","Mace","Spear","Quarterstaff","Projectile","Dagger","Area","Trap","Grenade","Totem","Axe","Flail"})
 if(Uses(skills,tag,two))damage+=Get(tag);
 }
 if(skills!=null&&skills.Together("WeaponHit","AoE"))damage+=Get("AttackAreaDamage");
 if(k=="Fire DPS"||k=="Lightning DPS"||k=="Cold DPS"||k=="Added fire"||k=="Added cold"||k=="Added lightning"||k=="Added elemental"||k=="Other DPS")damage+=Get("AttackElemental");
 double rate=1+(skills==null||skills.Has("ManualAttack")?Get("Speed")+Get("SkillSpeed")+(Uses(skills,"Bow",two)?Get("BowSpeed"):0):0)/100;
 if(shield&&(k=="Armour"||k=="Energy Shield"||k=="Evasion Rating"))return 1+(Get("ShieldDefence")+Get(k=="Energy Shield"?"ES":k=="Armour"?"Armour":"Evasion"))/100;
 if(k=="Life leech %")return 1+Get("LifeLeech")/100;
 if(k=="Reload seconds"&&Uses(skills,"Crossbow",two))return 1/(1+Get("CrossbowSpeed")/100);
 
 if(k=="Mana leech %")return 1+Get("ManaLeech")/100;
 if(k=="Thorns")return 1+Get("Thorns")/100;
 switch(k){
 case "Physical DPS":case "Added physical":return (1+(damage+Get("Physical"))/100)*rate;
 case "Lightning DPS":case "Added lightning":return (1+(damage+Get("Lightning")+Get("Elemental"))/100)*rate;
 case "Fire DPS":case "Added fire":return (1+(damage+Get("Fire")+Get("Elemental"))/100)*rate;
 case "Cold DPS":case "Added cold":return (1+(damage+Get("Cold")+Get("Elemental"))/100)*rate;
 case "Chaos DPS":case "Added chaos":return (1+(damage+Get("Chaos"))/100)*rate;
 case "Other DPS":case "Added elemental":return (1+(damage+Get("Elemental"))/100)*rate;
 
 case "Life regen":return 1+Get("LifeRegenRate")/100;
 case "Accuracy Rating":return 1+Get("Accuracy")/100;
 case "Mana":return 1+Get("Mana")/100;
 case "Energy Shield":return 1+Get("ES")/100;
 case "Block %":return 1+Get("Block")/100;
 case "Armour":return 1+Get("Armour")/100;
 case "Evasion Rating":return 1+Get("Evasion")/100;
 case "Life":return 1+Get("Life")/100;
 case "Base crit %":return 1+((two?0:Get("OneHandCrit"))+Get("Crit"))/100;
 case "Ailment threshold":return 1+Get("Ailment")/100;
 case "Stun threshold":return 1+Get("Stun")/100;
 default:return 1;}
 }
 public double Bonus(string k){
 if(k=="Life")return Get("Regen")*.008*(1+Get("LifeRegenRate")/100);
 if(k=="Intelligence"&&model!=null&&model.Has("WeaponHit"))return Get("AccuracyPerInt")*.025*Factor("Accuracy Rating");
 if(k=="Dexterity")return Get("StunPerDex")*.05*Factor("Stun threshold");
 if(k=="Strength")return Get("StunPerStr")*.05*Factor("Stun threshold");
 return 0;}
 public string Summary(){return "Tree   /   "+count+" nodes   /   "+review+" lines need context";}
}
partial class Forge{
 static string ScanDiff(Profile p,int[] ids,string[] picks){
  int[] added=ids.Except(p.Passives).ToArray(),lost=p.Passives.Except(ids).ToArray();
  Func<int,string> title=id=>"#"+id+"  "+(Plan.info.ContainsKey(id)?Plan.info[id][1]:"Unknown");
  var changed=picks.Where(x=>p.Picks.Any(v=>v.Split('=')[0]==x.Split('=')[0]&&v!=x)).ToArray();
  return "SAVED "+p.Passives.Length+"    /    SCANNED "+ids.Length+"    /    NEW "+added.Length+"    /    MISSING "+lost.Length+"\n"+
    (lost.Length>0?"Missing points may be outside the scan. Close and capture more views if needed.\n":"")+
    string.Join("\n",added.Select(i=>"+  "+title(i)).Concat(lost.Select(i=>"-  "+title(i))).Concat(changed.Select(x=>"Changed attribute   "+x)))+"\n\n";
 }
 bool ReviewNodes(TreeMap map,bool check=false){
 bool appliedScan=false;
 using(var form=new Form{Text="Forge    /    Passive effects",ClientSize=new Size(830,594),BackColor=bg,ForeColor=ink,Font=Font,StartPosition=FormStartPosition.CenterParent}){
 var choose=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Left=16,Top=14,Width=505};
 choose.Items.AddRange(new[]{"Example Duelist  /  53 matched main-tree points","This session's F5 scans  /  "+map.Connected().Length+" connected points","Saved selection  /  "+p.Passives.Length+" points","Disable passive adjustments"});
 var report=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Left=16,Top=58,Width=798,Height=468,BackColor=panel,ForeColor=ink};
 var apply=new Button{Text="Apply to "+profiles.Text,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(540,12,274,34)};
 var hint=new Label{Text=check?"Apply updates your points and recalculates the next steps. An existing path stays saved until you choose Save path.":"Choose your class start in Abilities. Scan from the centre. Conditional effects, attribute choices and ascendancy skills are listed separately or omitted. Rescan after changing points.",Bounds=new Rectangle(16,536,798,56)};
 form.Controls.AddRange(new Control[]{choose,report,apply,hint});
 int[] ids=new int[0];string[] picks=null;
 choose.SelectedIndexChanged+=(o,e)=>{
 ids=new[]{Node.initial,map.Connected(),Node.Connected(p.Passives,Skills.Zone(p)),new int[0]}[choose.SelectedIndex];
 apply.Enabled=(choose.SelectedIndex!=0||p.StartZone==0)&&ids.Length>0||choose.SelectedIndex==3;
 picks=new[]{Effects.initialPicks,map.Picks(),p.Picks,new string[0]}[choose.SelectedIndex];var eff=new Effects(ids,picks,p);
 if(choose.SelectedIndex==1){
  var seen=picks.Where(v=>ids.Any(i=>v.StartsWith(i+"="))).ToArray();
  picks=seen.Concat(p.Picks.Where(v=>ids.Any(i=>v.StartsWith(i+"="))&&!seen.Any(t=>t.Split('=')[0]==v.Split('=')[0]))).ToArray();
  eff=new Effects(ids,picks,p);
  if(map.tiles.Any(t=>t.weak)){apply.Enabled=false;hint.Text="Preview only. Start a new scan at 1920 x 1080 or higher, 16:9.";}
 }
 report.Text=((choose.SelectedIndex==1?ScanDiff(p,ids,picks):"")+eff.Report()+"\n"+eff.review+" lines require context or judgement." +"\n\nSCORE INPUTS\nWeapon and added damage, attack speed, accuracy, armour, evasion, energy shield, mana, block, base crit, stun and life recovery affect matching item changes. Rates are percentages except flat bonuses and per-attribute values.\n\nOTHER EFFECTS\nRecent kill/hit, electrocuted target, shocked ground, ailment, parry, efficiency, flasks and choices do not directly change the score. Choice is the total unassigned attribute budget. Open Effect rules for conditional lines and route values. Totals outside SCORE INPUTS are for reference only. Socket counts exclude jewel contents. Spell and elemental bonuses affect matching flat spell damage.\n\nMATCHED NODES\n"+string.Join("\n",ids.Where(i=>Node.index.ContainsKey(i)).OrderBy(i=>Node.index[i].y).Select(i=>i+"  "+Node.index[i].name+"   "+Plan.info[i][2]+"\n     "+string.Join("   ",Node.index[i].effects.Split(';').Select(v=>v.StartsWith("Rule=")?Mechanic.all[int.Parse(v.Substring(5))].Status(p,Skills.Of(p)):v)).Replace("Choice",picks.Where(x=>x.StartsWith(i+"=")).Select(x=>x.Split('=')[1]).FirstOrDefault()??"Choice").Replace(";","   ")))).Replace("\n","\r\n");};
 choose.Enabled=!check;choose.SelectedIndex=check?1:2;if(check)apply.Text="Apply and recalculate";
 apply.Click+=(o,e)=>Safe(()=>{var before=p.Passives;var old=p.Picks;
 if(choose.SelectedIndex==1&&before.Except(ids).Any()&&MessageBox.Show(form,"This removes "+before.Except(ids).Count()+" saved points. Have you covered every branch and confirmed these removals?","Replace saved points",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 if(choose.SelectedIndex==1){
  ApplyScanned(map,ids,picks);appliedScan=true;form.Close();return;
 }
 p.Picks=picks;p.Passives=ids.ToArray();try{Save();}catch{p.Passives=before;p.Picks=old;throw;}LiveBuild(true);if(plannerActive)Replan();status.Text=ids.Length+" passive nodes applied.";form.Close();});
 form.ShowDialog(this);return appliedScan;}
 }
}
