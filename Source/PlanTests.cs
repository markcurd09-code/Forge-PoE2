using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
partial class Forge {
 static void AttributeChecks(){
  var choices=Node.all.Where(n=>Plan.info[n.id][2]=="+5 to any Attribute").Select(n=>n.id).ToArray();
  if(choices.Length!=305||choices.Any(id=>!Plan.IsChoice(id)))throw new Exception("Choice coverage");
  var p=new Profile{Passives=new int[0],Abilities=new[]{"Charged Slash"}};
  p.ScenarioInputs["@Strength"]=80;p.ScenarioInputs["@Dexterity"]=59;p.ScenarioInputs["@Intelligence"]=17;
  p.Gear["Gloves"]="Item Class: Gloves\nRarity: Rare\nTraining Wraps\nSpiral Wraps\n--------\nRequires: Level 33, 24 Dex, 24 (unmet) Int";
  Func<int[],Plan.Pathway> simulate=ids=>{
   var route=new Plan.Pathway{ids=ids,label="Recommended"};
   new Plan.Allocation(p,false,Skills.Of(p),false).Fill(route);return route;
  };
  var testProfile=new Profile{Abilities=new[]{"Charged Slash"},Passives=new int[0]};
  testProfile.Gear["2H weapon"]=Finisher;
  testProfile.Gear["Body"]="Item Class: Body Armours\nRarity: Rare\nA\nB\n--------\nArmour: 200";
  var model=new Plan(testProfile,123,false,true);
  var testRoute=simulate(new[]{97,976,4128,5862,choices[0],4784,440,3823,8421,choices[1]});
  testRoute.parents=new int[testRoute.ids.Length];
  var a=model.Preview(testRoute,5);var b=model.Preview(testRoute,10);
  var explanation=model.Explain(testRoute,a,b);
  if(!a.attack.Contains("+12% physical")||a.attack.Contains("lightning")||!a.guard.Contains("+30 armour")||!a.guard.Contains("+5% Lightning")||!b.guard.Contains("+8% Lightning")||!b.attack.Contains("+12% lightning")||a.attrs!="+5 Intelligence"||b.attrs!="+10 Intelligence"||!b.attack.Contains("2H attack")||!explanation.Contains("NEXT 10")||model.owned.Count!=0||model.Preview(Plan.Prefix(testRoute,3),10).n!=3)throw new Exception(explanation);
  model.owned.Add(976);
  if(model.Preview(testRoute,5).attack.Contains("physical"))throw new Exception("Already allocated point counted");
  if(string.IsNullOrEmpty(model.routes.First().firstChoice))throw new Exception("Missing route explanation");
  Console.WriteLine("Forecast PASS - 5/10, partial, allocated, weapons, armour, attributes, resistance, branch comparison");
  var all=simulate(choices);
  if(all.picks.Count!=305||all.picks[choices[0]].stat!=2||all.picks[choices[1]].stat!=2||all.picks[choices[2]].stat==2)throw new Exception("Intelligence deficit");
  if(simulate(new[]{2254,choices[0]}).picks[choices[0]].stat==2)throw new Exception("Fixed intelligence");
  p.Gear.Clear();p.Focus="Defence";
  if(simulate(new[]{31172,choices[0]}).picks[choices[0]].stat!=1)throw new Exception("Falcon threshold");
  if(simulate(choices).picks[choices[0]].stat!=0)throw new Exception("Defence");
  p.Focus="Balanced";p.Abilities=new[]{"Fireball"};p.ScenarioInputs.Clear();
  if(simulate(choices).picks[choices[0]].stat!=2)throw new Exception("Caster");
  for(int sector=0;sector<6;sector++){
   p.StartZone=sector;p.LockedFresh=null;
   var plan=new Plan(p,123,false,true);
   foreach(var route in plan.routes){
    p.LockedFresh=route.ids;p.freshBias=route.label;
    var locked=new Plan(p,123,false,true).routes.Single();
    foreach(int id in route.ids.Where(Plan.IsChoice))
     if(Plan.Step(route,id)!=Plan.Step(locked,id)||!Plan.Step(route,id).StartsWith("+5 "))throw new Exception("Locked choice");
   }
  }
  Console.WriteLine("305 attribute choices, gear deficit, fixed attributes, attack speed, defence, caster and six locked starts PASS");
 }
 static bool PlanDifferenceCheck(){
  var a=new Plan.Pathway{ids=new[]{59779,59915}};
  var b=new Plan.Pathway{ids=new[]{59779,59779}};
  return Difference(a,a).StartsWith("Same")&&Difference(a,b).Contains("step 2");
 }
 static void PlanTests(){
  AttributeChecks();
  using(var f=new Forge(true)){
   var p=f.p;p.Passives=Node.initial.ToArray();p.Focus="Damage";p.Combo=true;
   var state=f.json.Serialize(p);
   if(Node.all.Any(n=>!Plan.info.ContainsKey(n.id)))throw new Exception("Missing passive");
   foreach(bool fresh in new[]{true,false})foreach(int n in fresh?new[]{1,20,54,105}:new[]{1,5,12}){
    var q=new Plan(p,n,true,fresh);
    if(!q.routes.Any())throw new Exception("No plan");
    foreach(var path in q.routes){
     var used=new HashSet<int>(q.owned);
     if(path.ids.Length>n||fresh&&path.ids.Length!=n)throw new Exception("budget");
     foreach(int id in path.ids){
      if(used.Contains(id)||!(fresh&&(id==59779||id==59915))&&!Plan.edges[id].Any(used.Contains))throw new Exception("Disconnected step "+id);
      used.Add(id);
     }
    }
   }

   var original=file;
   file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
   try{
    f.Tab(true);
    if(p.LockedNext==null||p.nextAttrs==null)throw new Exception("Auto save");
    foreach(int m in new[]{0,1}){
     f.mode.SelectedIndex=m;
     f.ChangePath();
     var plan=f.atlas.plan;
     for(int r=0;r<plan.routes.Count;r++){
      f.routes.SelectedIndex=r;f.budget.Value=f.budget.Maximum;
      var whole=plan.routes[r];var used=new HashSet<int>(plan.owned);
      for(int j=0;j<whole.ids.Length;j++){
       int parent=whole.parents[j],node=whole.ids[j];
       if(Plan.IsChoice(node)){
        f.steps.SelectedIndex=j;
        if(!f.steps.Items[j].ToString().Contains(whole.picks[node].Title)||!f.description.Text.Contains("Choose "+whole.picks[node].Title))throw new Exception("Choice missing from planner");
       }
       if((parent==0?node!=59779&&node!=59915:!used.Contains(parent)||!Plan.edges[parent].Contains(node))||!used.Add(node))throw new Exception("Bad route");
      }
      if(used.Count!=123)throw new Exception("Short route "+used.Count);
      foreach(int v in new[]{5,8,10,1,whole.ids.Length,5}){
       f.budget.Value=v;
       if(f.atlas.route.ids.Any(id=>Plan.Step(whole,id)!=Plan.Step(f.atlas.route,id)))throw new Exception("Choice changed on resize");
       if(plan!=f.atlas.plan||f.routes.SelectedIndex!=r||!whole.ids.Take(v).SequenceEqual(f.atlas.route.ids))throw new Exception("Unstable view");
      }
     }
     var ids=f.atlas.plan.routes.Last().ids;
     f.StorePath(m==1,plan.routes.Last());f.editingPath=false;f.Replan();
     var copy=f.json.Deserialize<Dictionary<string,Profile>>(System.IO.File.ReadAllText(file))["New character"];
     copy.Focus="Defence";copy.Combo=false;
     if(!new Plan(copy,123,false,m==1).routes.Single().ids.SequenceEqual(ids))throw new Exception("Lock");
     if(m==0){
      copy.Passives=copy.Passives.Concat(ids.Take(5)).ToArray();
      if(!new Plan(copy,123,false).routes.Single().ids.SequenceEqual(ids.Skip(5)))throw new Exception("Resume");
     }
     copy.Abilities=new[]{"Fireball"};
     foreach(var pick in plan.routes.Last().picks){
      var resumed=new Plan(copy,123,false,m==1).routes.Single();
      if(resumed.ids.Contains(pick.Key)&&resumed.picks[pick.Key].stat!=pick.Value.stat)throw new Exception("Changed saved attribute");
      break;
     }
    }
    var routeBefore=p.LockedNext.ToArray();var simBefore=p.LockedFresh.ToArray();
    var savedPoints=p.Passives;var savedPicks=p.Picks;
    var update=savedPoints.Concat(routeBefore.Take(4)).ToArray();
    f.PreviewSavedPoints();
    if(f.atlas.plan.fresh||!f.editingPath||!f.atlas.plan.owned.SetEquals(savedPoints)||!p.LockedNext.SequenceEqual(routeBefore))throw new Exception("Saved scan shortcut");
    f.mode.SelectedIndex=1;
    p.LockedNext=new[]{-100}; // simulate an obsolete saved connection
    var map=f.CurrentMap();map.review=true;
    f.ApplyScanned(map,update,savedPicks);
    var rebuilt=new Plan(p,Plan.Limit,false,false,true);
    if(!f.editingPath||map.review||f.atlas.plan.fresh||p.PathFresh()||f.mode.SelectedIndex!=0||
       f.atlas.plan.invalid||!f.atlas.plan.owned.SetEquals(update)||f.atlas.route==null||
       !rebuilt.routes.Any(r=>r.ids.SequenceEqual(f.atlas.route.ids))||
       f.atlas.route.ids.Intersect(update).Any()||p.LockedNext[0]!=-100||
       !p.LockedFresh.SequenceEqual(simBefore)||!f.setupLabel.Text.Contains("Recalculated"))throw new Exception("Rescan after zero-based mode");
    p.LockedNext=routeBefore;
    f.ApplyScanned(map,update,savedPicks);
    var stored=f.json.Deserialize<Dictionary<string,Profile>>(System.IO.File.ReadAllText(file))["New character"];
    if(stored.PathFresh()||!stored.Passives.SequenceEqual(update)||!stored.LockedNext.SequenceEqual(routeBefore)||
       !f.editingPath||!f.atlas.plan.routes.SelectMany(r=>r.ids).Any()||
       f.atlas.plan.routes.Any(r=>r.ids.Intersect(update).Any()))throw new Exception("Rescan changed saved path or reused allocated points");
    f.editingPath=false;f.Replan();
    if(!f.atlas.route.ids.SequenceEqual(routeBefore.Skip(4)))throw new Exception("Discard recalculation");
    if(!PlanDifferenceCheck())throw new Exception("Route difference display");
    p.LockedNext=null;p.nextAttrs=null;f.Tab(false);
    f.ApplyScanned(map,update,savedPicks);
    if(!f.plannerActive||f.editingPath||!p.LockedNext.SequenceEqual(rebuilt.routes.First().ids))throw new Exception("First scanned continuation");
    p.Passives=savedPoints;p.Picks=savedPicks;
    Console.WriteLine("Scan recalculation from zero mode, disconnected lock, saved path, cancellation and first route PASS");
    f.mode.SelectedIndex=0;
    p.LockedNext=p.LockedFresh=null;p.nextAttrs=p.freshAttrs=null;p.modeFresh=null;p.nextBias=p.freshBias=null;
   }finally{if(System.IO.File.Exists(file))System.IO.File.Delete(file);file=original;}
   Console.WriteLine("Stable 5/8/10/full order, parent links, alternate routes, saved lock and resume PASS");
   if(f.json.Serialize(p)!=state)throw new Exception("Saved state changed");
   foreach(int dpi in new[]{96,120,144,192}){
    f.ClientSize=new Size(1920*96/dpi-36,1080*96/dpi-80);
    foreach(bool changing in new[]{false,true})
    foreach(bool showHistory in new[]{false,true})
    foreach(var parent in new[]{f.shell,f.itemsPage,f.planPage,f.prefs}){
     var controls=parent.Controls.Cast<Control>().Where(c=>!(c is Panel)&&(changing?c!=f.legend:c!=f.preset&&c!=f.cancelPath)&&(showHistory?c!=f.gear&&c!=f.gearMore&&c!=f.gearSave:c!=f.history&&c!=f.historyClear)).ToList();
     foreach(var c in controls){
      if(!parent.ClientRectangle.Contains(c.Bounds))throw new Exception("Outside "+c.Text);
      if(c is Button&&TextRenderer.MeasureText(c.Text,c.Font).Width+4>c.Width)throw new Exception("Button width "+c.Text);
      if(controls.Any(x=>x!=c&&x.Bounds.IntersectsWith(c.Bounds)))throw new Exception("Overlap "+c.Text);
     }
    }
   }
#if VERIFY
   f.ScreenExamples();
#endif
   f.pop.Dispose();
  }
  Console.WriteLine("Passive map, route order, budgets, profile isolation and scaled viewport bounds PASS");
 }
}
