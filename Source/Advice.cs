using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Text.RegularExpressions;

partial class Forge{
 class Swap{
  public Snapshot baseline;public Profile owner;public string slot,old,raw,name;public long until;public int version;public IntPtr game;
  public bool Valid(Profile current,int v,long now,IntPtr w){
   string original;
   return current==owner&&version==v&&game==w&&now<until&&(current.Gear.TryGetValue(slot,out original)?original:null)==old;
  }
 }
 Swap pending,previous;
 Button revert,adviceButton;
 bool armed,adviceReady,testing;
 Keys confirmKey=Keys.F9,adviceKey=Keys.F10;
 Timer offerTimer=new Timer{Interval=20000};
 string KeysHint(){return key.Text=="Off"?"Hotkeys off. Use Recommendations in Forge.":key.Text+"    Hold to check     /     "+confirmKey+"    Confirm swap     /     "+(adviceReady?adviceKey.ToString()+"    Advice     /     ":"")+"F7    Resists     /     F5    Tree     /     F11    Collect";}
 void InitAdvice(bool test){
  testing=test;
  adviceButton=ActionBtn("Recommendations",827,10,211,()=>Recommendations(false),true);
  revert=ActionBtn("Undo swap",866,431,153,UndoSwap);revert.Enabled=false;revert.Visible=false;revert.EnabledChanged+=(o,e)=>revert.Visible=revert.Enabled;
  offerTimer.Tick+=(o,e)=>{if(pending!=null&&clock.ElapsedMilliseconds<pending.until)return;CancelOffer();};
 }
 void CancelOffer(bool replacing=false){
  offerTimer.Stop();
  if(armed&&!testing&&IsHandleCreated)UnregisterHotKey(Handle,17);
  armed=false;
  if(pending!=null){
   if(!replacing&&shownText!=null&&shownText.Contains("Did you swap")){hide.Stop();pop.Hide();}
   if(result.Text.Contains("Did you swap"))ShowText(string.Join("\n",result.Lines.Where(x=>!x.StartsWith("Did you swap")&&!x.StartsWith("Press "+confirmKey))));
   if(status.Text.StartsWith("Did you swap"))status.Text=KeysHint();}
  pending=null;
 }
 void BindAdvice(){
  CancelOffer();UnregisterHotKey(Handle,18);
  confirmKey=key.Text=="F9"?Keys.F8:Keys.F9;
  adviceKey=key.Text=="F10"?Keys.F8:Keys.F10;
  adviceReady=key.Text!="Off"&&RegisterHotKey(Handle,18,0x4000,(uint)adviceKey);
  adviceButton.Text=(adviceReady?adviceKey+"   ":"")+"Recommendations";
 }
 static string CleanCopy(string raw){return (raw??"").Replace("\r","").Trim();}
 bool Offer(Item item,string slot,IntPtr game){
  CancelOffer();
  string old;p.Gear.TryGetValue(slot,out old);
  if(item.Blocked||game==IntPtr.Zero||key.Text=="Off"||CleanCopy(old)==CleanCopy(item.Raw))return false;
  armed=testing||RegisterHotKey(Handle,17,0x4000,(uint)confirmKey);
  if(!armed){status.Text=confirmKey+" unavailable. Use Save copied as equipped.";return false;}
  pending=new Swap{owner=p,slot=slot,old=old,raw=item.Raw,name=item.Name,until=clock.ElapsedMilliseconds+20000,version=generation,game=game};
  offerTimer.Start();status.Text="Did you swap to "+item.Name+" in "+slot+"?   "+confirmKey+" for yes within 20 seconds.";
  return true;
 }
 string Question(){return "Did you swap to "+pending.name+"?\nPress "+confirmKey+" for yes   /   "+pending.slot+"   /   20s";}
 void ConfirmSwap(IntPtr w){
  var s=pending;CancelOffer(true);
  if(s==null||!s.Valid(p,generation,clock.ElapsedMilliseconds,w)){if(s!=null)pop.Hide();return;}
  s.baseline=new Snapshot(p);PersistGear(s.slot,s.raw);previous=s;revert.Enabled=true;
  AfterChange("Saved "+s.name+" in "+s.slot);
 }
 static bool UpdateRes(Profile profile,string slot,string old,string next){
  if(!profile.Known)return false;
  if(slot=="2H weapon")return true;
  if(string.IsNullOrEmpty(old)||string.IsNullOrEmpty(next))return false;
  try{
   var a=new Item(old);var b=new Item(next);
   if(a.Blocked||b.Blocked||a.UncertainRes||b.UncertainRes||a.Slot!=b.Slot||(a.Slot=="Ring 1"?slot!="Ring 1"&&slot!="Ring 2":a.Target(profile)!=slot||b.Target(profile)!=slot))return false;
   var totals=new Snapshot(profile).totals;
   for(int i=0;i<(profile.ChaosKnown?4:3);i++){
    string k=i==3?"Chaos":Item.Elements[i];
    double x=totals[i]-a.Get(k)+b.Get(k);
    if(x< -500||x>999||x!=Math.Truncate(x))return false;
    totals[i]=(int)x;
   }
   profile.Res=totals.Take(3).ToArray();profile.Chaos=totals[3];return true;
  }catch(Exception){return false;}
 }
 static string Totals(Profile profile,bool two){
  return string.Join("   ",Item.Elements.Concat(new[]{"Chaos"}).Select(k=>{
   double x=Priorities.Current(profile,k,two);
   return k+" "+(double.IsNaN(x)?"?":x+"%");
  }));
 }
 void PersistGear(string slot,string value,Snapshot restore=null){
  string original;p.Gear.TryGetValue(slot,out original);var snap=new Snapshot(p);
  try{
   if(value==null)p.Gear.Remove(slot);else p.Gear[slot]=value;
   if(restore!=null&&!p.Known)restore.Apply(p);
   else if(!UpdateRes(p,slot,original,value)){p.Known=false;p.ChaosKnown=false;}
   Save();
  }catch{if(original==null)p.Gear.Remove(slot);else p.Gear[slot]=original;snap.Apply(p);throw;}
  undo.Remove(p);generation++;
  loading=true;try{known.Checked=p.Known;for(int i=0;i<3;i++)res[i].Value=p.Res[i];chaos.Value=p.Chaos;}finally{loading=false;}
  RefreshLists();
 }
 void UndoSwap(){
  var s=previous;CancelOffer(true);
  if(s==null||s.owner!=p||!p.Gear.ContainsKey(s.slot)||p.Gear[s.slot]!=s.raw){revert.Enabled=false;status.Text="No matching swap to undo.";return;}
  PersistGear(s.slot,s.old,s.baseline);previous=null;revert.Enabled=false;AfterChange("Restored previous "+s.slot+" in Forge");
 }
 void AfterChange(string summary){
  scanState.Text=p.Known?"Set I totals updated. F7 verifies after other changes.":"Open Character in set I and tap F7 for a reliable baseline.";
  status.Text=summary+".   "+scanState.Text;
  string msg="SAVED   /   Build refresh\n"+summary+(p.Known?"\nSet I   /   Estimated uncapped\n"+Totals(p,false)+(double.IsNaN(Priorities.Current(p,"Fire",true))?"":"\nSet II   /   Estimated uncapped\n"+Totals(p,true))+(p.ChaosKnown?"":"\nChaos unknown. F7 to include it."):"\nMissing baseline or complex resistance effect.\nOpen Character in set I and press F7.");
  ShowText(msg+"\n\n"+Report(p,true));Overlay(msg,false);
  RefreshBuild();
 }
 void RefreshBuild(){
  if(planPage.Visible){if(p.Gear.ContainsKey("2H weapon")&&preset.Checked)preset.Checked=false;else Replan();}
  if(prefs.Visible)LiveBuild(false);
 }
 static string Watch(string name){
  switch(name.Replace('’','\'')){
   case "Wake of Destruction":return "Lightning attacks and Shocked Ground. Check boot speed and resists.";
   case "Ryslatha's Coil":return "Wider physical hit range. Compare both minimum and maximum damage.";
   case "Berek's Grip":return "Cold and lightning resistance. Wind synergy is conditional.";
   default:return null;
  }
 }
 static readonly string[] watchNames={"Berek's Grip","Wake of Destruction","Ryslatha's Coil"};
 static string Report(Profile profile,bool full){
  var items=new Dictionary<string,Item>();
  foreach(var pair in profile.Gear){
   try{items[pair.Key]=new Item(pair.Value,pair.Value.Contains("Item Class:")?null:pair.Key);}catch(Exception){}}
  var lines=new List<string>{"BUILD CHECK   /   Recommendations"};
  var gaps=new List<Tuple<string,double>>();
  if(!profile.Known)lines.Add("Refresh first   /   Set I, Character, F7.");
  else{
   foreach(string element in Item.Elements.Concat(new[]{"Chaos"})){
    double r=Priorities.Current(profile,element,false);
    if(double.IsNaN(r))continue;
    double alt=Priorities.Current(profile,element,true);
    bool lower=!double.IsNaN(alt)&&alt<r;if(lower)r=alt;
    if(r<75)gaps.Add(Tuple.Create(element+(lower?" II est.":""),r));
   }
   gaps=gaps.OrderBy(g=>g.Item2).ToList();
   if(gaps.Count>0){
    lines.Add("RESISTANCES   /   target 75%");
    foreach(var gap in gaps)lines.Add(gap.Item1+" resistance   "+gap.Item2+"%   →   need +"+(75-gap.Item2)+"%");
    var weak=items.Where(x=>new[]{"Ring 1","Ring 2","Belt","Helmet","Boots","Gloves"}.Contains(x.Key)&&!x.Value.Raw.Contains("Rarity: Unique")).OrderBy(x=>Item.Elements.Sum(k=>x.Value.Get(k))+x.Value.Get("Chaos")).FirstOrDefault();
    if(weak.Value!=null)lines.Add("Check "+weak.Key+" first for "+gaps[0].Item1.Split(' ')[0]+" resistance and life.");
   }else lines.Add("All measured resistances at target.");
   if(!profile.ChaosKnown)lines.Add("Chaos unknown. Refresh with F7.");
  }
  if(profile.Combo==true){
   Item offhand;
   if(!items.TryGetValue("Shield",out offhand)||!offhand.Skills.Any(s=>s.Contains("Parry")))lines.Add("Check Parry   /   Saved shield lacks Parry.");
   if(!items.ContainsKey("2H weapon"))lines.Add("Save your set II sword for a damage target.");
  }
  var skills=Skills.Of(profile);if(skills!=null)lines.Add(skills.Summary());
  string goal=profile.Focus=="Top 3"?profile.Rank[Array.IndexOf(profile.Share,profile.Share.Max())]:profile.Focus=="Single stat"?profile.Single:profile.Focus;
  var gear=new List<string>();
  var armour=items.Where(x=>new[]{"Helmet","Gloves","Boots","Body"}.Contains(x.Key)).OrderBy(x=>x.Value.Get("Armour")*.1+x.Value.Get("Life")).FirstOrDefault();
  if(armour.Value!=null)gear.Add(armour.Key+"   /   "+armour.Value.Name+" has "+armour.Value.Get("Armour")+" armour and +"+armour.Value.Get("Life")+" life. Look for more of both.");
  Item sword;
  if((skills==null||skills.Has("WeaponHit"))&&(items.TryGetValue("2H weapon",out sword)||items.TryGetValue("Weapon",out sword))){
   if(sword.Blocked)gear.Add("Verify the active weapon set and recopy "+sword.Name+".");
   else if(profile.Combo!=true&&(goal=="Elemental damage"||goal=="Lightning damage"||profile.Style=="Mixed hits"))gear.Add("Weapon   /   "+sword.Name+" has "+(sword.Get("Lightning DPS")+sword.Get("Other DPS")).ToString("0.##")+" elemental DPS. Compare attack speed and elemental rolls.");
   else if(Item.IsSword(sword.Raw))gear.Add((Item.TwoHand(sword.Raw)?"2H":"1H")+" sword   /   Beat "+sword.Get("Physical DPS").ToString("0.##")+" physical DPS. Compare attack speed and melee levels.");
   else if(profile.Combo==true)gear.Add("Check your saved weapon. The combo requires a sword.");
  }
  if(!Regex.IsMatch(goal,"life|Survivability|Block|Armour|Defence|Evasion|Recovery|shield"))gear.Reverse();
  lines.Add("GEAR TARGETS   /   "+goal);
  lines.AddRange(gear);
  if(profile.Combo==true)lines.Add("Conduit   /   Prioritise sword physical damage and added lightning to attacks. Fire and cold are secondary.");
  else if(skills!=null&&!skills.Has("WeaponHit")&&(goal=="Lightning damage"||goal=="Elemental damage"))lines.Add(skills.Has("Caster")?"Compare spell levels and matching damage to spells.":"Match bonuses to the skills that deal damage.");
  else if(goal=="Lightning damage")lines.Add("Compare flat lightning to attacks on rings and gloves.");
  else if(goal=="Elemental damage")lines.Add("Compare added elemental damage to attacks on rings and gloves.");
  else if(goal=="Survivability"||goal=="Defence")lines.Add("Prioritise life and your weakest uncapped resistances.");
  else if(goal=="Critical hits")lines.Add("Compare critical hit chance and critical damage bonus together.");
  var watch=watchNames.Where(name=>!items.Values.Any(x=>x.Name==name)).ToArray();
  if(profile.Combo==true&&watch.Length>0)lines.Add("WATCH   /   "+string.Join(", ",watch));
  if(full){
   lines.Add("\nBUILD   /   "+Priorities.Summary(profile));
   lines.Add(Effects.Active(profile).count+" active nodes   /   "+items.Count+" saved items");
   if(profile.Combo==true){
    lines.Add("\nCHARGED SLASH   /   Optional items");
    foreach(string name in watch)lines.Add(name+"   /   "+Watch(name));
    lines.Add("Rare alternatives include gloves with added attack physical damage and speed, or a melee-level amulet. Preserve required attributes, Parry and resistances.");
    lines.Add("\nGuide references   /   PoE 2 1.0\nhttps://metaroad.gg/poe2/build-guides/charged-slash-master-at-arms-endgame-guide-poe2-10\nhttps://mobalytics.gg/poe-2/builds/cyclone-duelist-build-leveling-starter");
   }
   lines.Add("\nTargets are based on saved gear. Set II assumes a set I scan and only weapon changes. Armour and life figures are item values. Verify each trade with F8.");
  }
  return string.Join("\n",lines);
 }
 void Recommendations(bool game){
  CancelOffer(true);
  string info=Report(p,true);ShowText(info);
  if(game&&position.Text!="Main window only")Overlay(Report(p,false),false,adviceKey.ToString());
  else{if(game)Tab(false);hide.Stop();pop.Hide();}
  status.Text="Recommendations updated. See Equipment for details.";
 }
}

partial class Forge{
 static void TestAdvice(){
  string oldFile=file;file=Path.Combine(Path.GetTempPath(),"forge-check-"+Guid.NewGuid()+".json");
  try{using(var f=new Forge(true)){
   var q=f.p;q.Ring="Ring 2";q.Known=true;q.ChaosKnown=true;q.Res=new[]{32,-10,5};q.Combo=true;
   string ring="Item Class: Rings\nRarity: Rare\nNew Star\nGold Ring\n--------\n+15% to Cold Resistance";
   var item=new Item(ring);q.Gear["Ring 2"]=ring.Replace("New Star","Old Star");
   q.Gear["Ring 1"]=ring.Replace("New Star","Other Star");
   IntPtr game=new IntPtr(77);
   if(!Report(q,false).Contains("Cold resistance   -10%")||!Report(q,false).Contains("need +85%"))throw new Exception("Gaps");
   if(!f.Offer(item,item.Target(q),game))throw new Exception("Offer");
   if(f.pending.Valid(q,f.generation,f.pending.until,game)||f.pending.Valid(new Profile(),f.generation,1,game)||f.pending.Valid(q,f.generation+1,1,game))throw new Exception("stale");
   f.ConfirmSwap(new IntPtr(55));if(!q.Gear["Ring 2"].Contains("Old Star"))throw new Exception("focus");
   f.Offer(item,item.Target(q),game);f.ConfirmSwap(game);f.ConfirmSwap(game);
   var saved=f.json.Deserialize<Dictionary<string,Profile>>(File.ReadAllText(file))["New character"];
   if(saved.Gear["Ring 2"]!=ring||!saved.Gear["Ring 1"].Contains("Other Star")||!saved.Known||f.pending!=null||saved.Res[1]!=-10)throw new Exception("confirmed");
   if(f.Offer(item,"Ring 2",game))throw new Exception("identical");
   f.UndoSwap();if(!q.Gear["Ring 2"].Contains("Old Star"))throw new Exception("undo");
   f.Offer(new Item(Finisher),"2H weapon",game);f.ConfirmSwap(game);
   if(!q.Gear.ContainsKey("2H weapon"))throw new Exception("new slot");
   f.UndoSwap();if(q.Gear.ContainsKey("2H weapon"))throw new Exception("undo empty");
   if(!q.Known)throw new Exception("2H cleared set I");
   q.Res=new[]{90,-10,-10};q.Chaos=2;
   string next=ring.Replace("+15% to Cold Resistance","+12(10-15)% to all Elemental Resistances (rune)\n+8% to Fire and Chaos Resistances\n-3% to Lightning Resistance");
   f.Offer(new Item(next),"Ring 2",game);f.ConfirmSwap(game);
   if(!q.Res.SequenceEqual(new[]{110,-13,-1})||q.Chaos!=10||f.res[0].Value!=110||!q.Known||!q.ChaosKnown)throw new Exception("delta "+Totals(q,false));
   f.Offer(item,"Ring 2",game);f.ConfirmSwap(game);
   if(!q.Res.SequenceEqual(new[]{90,-10,-10})||q.Chaos!=2)throw new Exception("second swap");
   f.UndoSwap();if(q.Res[0]!=110||q.Chaos!=10)throw new Exception("reverse");
   f.Offer(new Item(ring+"\n+20% to Fire Resistance while moving"),"Ring 2",game);f.ConfirmSwap(game);
   if(q.Known)throw new Exception("conditional");
   f.UndoSwap();if(!q.Known||q.Res[0]!=110)throw new Exception("fallback undo");
   q.Gear["Shield"]="Item Class: Targes\nRarity: Rare\nRook\nTarge\n--------\n+17% to Fire Resistance";
   q.Gear["Weapon"]=Finisher.Replace("Two Hand","One Hand");q.Gear["2H weapon"]=Finisher;
   f.Offer(new Item(ParryShield),"Shield",game);f.ConfirmSwap(game);
   if(q.Res[0]!=93||Priorities.Current(q,"Fire",true)!=93)throw new Exception("shield");
   f.Offer(new Item(Finisher+"\n+19% to Fire Resistance"),"2H weapon",game);f.ConfirmSwap(game);
   if(q.Res[0]!=93||Priorities.Current(q,"Fire",true)!=112)throw new Exception("weapon sets");
   if(UpdateRes(new Profile(),"Ring 2",next,ring)||UpdateRes(q,"Ring 2",null,ring))throw new Exception("no baseline");
   var fire=new Item(ring+"\nAdds 7 to 19 Fire Damage to Attacks");
   if(fire.Get("Added elemental")!=13||Priorities.Match("Lightning damage","Added elemental",0,true)!=0||Priorities.Match("Lightning damage","Elemental %",0,true)<=0)throw new Exception("fire weighting");
   Console.WriteLine("F9 chained swaps, overcap, negative, dual, rune, conditional, alternate set, undo, fire credit PASS");
   f.pop.Dispose();
  }}finally{if(File.Exists(file))File.Delete(file);file=oldFile;}
  Console.WriteLine("Swap, expiry, profile, ring target, rescan, undo and build advice PASS");
 }
}
