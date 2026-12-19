using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Globalization;
partial class Plan {
 public static Dictionary<int,string[]> info=new Dictionary<int,string[]>();
 public static Dictionary<int,SortedSet<int>> edges=new Dictionary<int,SortedSet<int>>();
 static Plan(){
  using(var r=new StreamReader(typeof(Plan).Assembly.GetManifestResourceStream("passives.tsv"))){
   string line;while((line=r.ReadLine())!=null){var a=line.Split('\t');info[int.Parse(a[0])]=a;}}
  foreach(Node n in Node.all)edges[n.id]=new SortedSet<int>();
  foreach(Node n in Node.all)foreach(int k in n.links)if(edges.ContainsKey(k)){edges[k].Add(n.id);edges[n.id].Add(k);}
 }
 public class Pathway {public string firstChoice;public string bias;public Dictionary<int,Pick> picks=new Dictionary<int,Pick>();public int[] parents;public string label;public int start;public int[] ids=new int[0];}
 public HashSet<int> owned;
 public List<Pathway> routes=new List<Pathway>();
 public Dictionary<int,double> weights=new Dictionary<int,double>();
 public string loadout;
 bool combo,parry,sword,two,block;double off,def,armour,evasion;
 static Item Gear(Profile p,string k){if(!p.Gear.ContainsKey(k))return null;var v=p.Gear[k];return new Item(v,v.Contains("Item Class:")?null:k);}
 Profile profile;Skills skills;int[] roots;
 public bool fresh;
 public Plan(Profile p,int budget,bool preset,bool restart=false,bool ignoreLock=false){
  exampleGear=preset;skills=Skills.Of(p);roots=Skills.starts[Skills.Zone(p)];profile=p;combo=p.Combo==true;var main=Gear(p,"Weapon");var second=preset?new Item(Forge.Finisher):Gear(p,"2H weapon");var shield=preset?new Item(Forge.ParryShield):Gear(p,"Shield");
  loadoutType=second==null?"":second.Raw;mainHand=main!=null&&!main.Blocked&&!Item.TwoHand(main.Raw);parry=shield!=null&&shield.Skills.Any(t=>t.Contains("Parry"));block=shield!=null&&shield.Get("Block %")>0;
  two=second!=null&&Item.TwoHand(second.Raw)&&!second.Blocked;sword=two&&Item.IsSword(second.Raw)||main!=null&&Item.IsSword(main.Raw)&&!main.Blocked;
  loadout=(main==null?"No main hand":main.Name)+"  /  "+(shield==null?"No shield":shield.Name)+"  /  "+(second==null?"No 2H":second.Name);
  double a=0,e=0;
  foreach(string k in p.Gear.Keys.Where(k=>k!="Shield"&&k!="2H weapon").Concat(new[]{"Shield"})){
   var x=k=="Shield"?shield:Gear(p,k);if(x!=null){a+=x.Get("Armour");e+=x.Get("Evasion Rating");}}
  armour=Math.Min(1,a/500);evasion=Math.Min(1,e/500);
  off=p.Focus=="Damage"?1.45:p.Focus=="Defence"?.65:1;def=2-off;
  owned=new HashSet<int>(Node.Connected(p.Passives,Skills.Zone(p)));
  fresh=restart;if(fresh)owned.Clear();
  if(!fresh&&(owned.Count==0))return;
  int remaining=Limit-owned.Count;
  if(remaining<=0)return;
  int[] saved=ignoreLock?null:fresh?p.LockedFresh:p.LockedNext;
  if(saved!=null){
   var used=new HashSet<int>(owned);var path=new List<int>();var links=new List<int>();
   foreach(int id in saved){
    if(used.Contains(id))continue;
    if(!edges.ContainsKey(id)){invalid=true;return;}
    int parent=edges[id].FirstOrDefault(used.Contains);
    if(parent==0&&!roots.Contains(id)){invalid=true;return;}
    used.Add(id);path.Add(id);links.Add(parent);
    if(path.Count>=remaining)break;
   }
   if(path.Count>0)routes.Add(new Pathway{label="Locked",bias=fresh?p.freshBias:p.nextBias,ids=path.ToArray(),parents=links.ToArray(),start=path[0]});
  }else{
   double originalOff=off,originalDef=def;
   for(int i=0;i<3;i++){
    off=i==0?originalOff:i==1?1.8:.48;def=i==0?originalDef:i==1?.2:1.52;
    weights.Clear();var r=Rebuild(remaining);if(r.ids.Length==0||routes.Any(v=>v.ids.SequenceEqual(r.ids)))continue;
    r.label=i==0?"Recommended":i==1?"More damage":"More defence";routes.Add(r);
   }
  }
  var allocation=new Allocation(p,fresh,skills,preset);
  foreach(var path in routes){
   allocation.Fill(path);
   if(saved!=null)foreach(string entry in (fresh?p.freshAttrs:p.nextAttrs)??new string[0]){
    var fields=entry.Split('=');int id,k;
    if(fields.Length==2&&int.TryParse(fields[0],out id)&&int.TryParse(fields[1],out k)&&k>=0&&k<3&&path.picks.ContainsKey(id))
     path.picks[id]=new Pick{stat=k,why="Saved with this route. Check current requirements before spending. Recalculate to update choices."};
   }
  }
  routes=routes.Select(r=>Prefix(r,budget)).ToList();
 }
 public const int Limit=123;
 public bool invalid;
 public static Pathway Prefix(Pathway r,int count){
  return new Pathway{firstChoice=r.firstChoice,bias=r.bias,picks=r.picks,start=r.start,label=r.label,ids=r.ids.Take(count).ToArray(),parents=r.parents.Take(count).ToArray()};
 }
 Pathway Rebuild(int budget){
  string firstChoice=null;var taken=new HashSet<int>(owned);var order=new List<int>();var parents=new List<int>();
  var allocated=owned.OrderBy(x=>x).ToArray();
  while(order.Count<budget){
   var back=new Dictionary<int,int>();var cost=new Dictionary<int,int>();var benefit=new Dictionary<int,double>();
   var q=new Queue<int>();
   Action<int,int,int,double> push=(id,from,depth,baseValue)=>{
    if(taken.Contains(id)||back.ContainsKey(id)||info[id][3]!=""||Node.index[id].r==16)return;
    if(!weights.ContainsKey(id))weights[id]=Score(id);
    if(weights[id]<0)return;
    back[id]=from;cost[id]=depth;benefit[id]=baseValue+weights[id];q.Enqueue(id);
   };
   foreach(var root in roots)push(root,0,1,0);
   foreach(var from in allocated.Concat(order))foreach(var id in edges[from])push(id,from,1,0);
   int best=0,other=0;double rank=-1,secondRank=-1;
   while(q.Count>0){
    int id=q.Dequeue();double merit=benefit[id]/Math.Pow(cost[id],.84);
    if(merit>rank&&weights[id]>0){secondRank=rank;other=best;rank=merit;best=id;}
    else if(merit>secondRank&&weights[id]>0){secondRank=merit;other=id;}
    if(cost[id]>=Math.Min(10,budget-order.Count))continue;
    foreach(var child in edges[id])push(child,id,cost[id]+1,benefit[id]);
   }
   if(best==0)break;
   if(order.Count==0){
    Func<int,string> describe=id=>info[id][1]+" #"+id+" ("+cost[id]+" pt, "+(benefit[id]/Math.Pow(cost[id],.84)).ToString("0.##")+" weighted)";
    firstChoice="First target   "+describe(best)+(other==0?"":(rank==secondRank?" tied with ":" ranked ahead of ")+describe(other))+".";
   }
   var branch=new Stack<int>();
   while(back.ContainsKey(best)){branch.Push(best);best=back[best];}
   foreach(int id in branch){order.Add(id);taken.Add(id);parents.Add(back[id]);}
  }
  return new Pathway{firstChoice=firstChoice,start=order.FirstOrDefault(),ids=order.ToArray(),parents=parents.ToArray()};
 }
 internal double Score(int id){
  double accumulated=0;
  int line=-1;Mechanic[] extra;Mechanic.byNode.TryGetValue(id,out extra);
  foreach(string l in info[id][2].Split('|')){
   line++;
   var rule=extra==null?null:extra.FirstOrDefault(x=>x.line==line);
   if(rule!=null){
    if(rule.Rated(profile)){
     double manual=rule.Points(profile,skills);
     if(manual<0)return -10000;
     accumulated+=manual;continue;
    }
    if(rule.kind=="Linked")continue;
    if(rule.kind=="Calculation"){accumulated+=Scenario.index[id].Score(profile,skills,off,def,true);continue;}
    if(rule.kind=="Trade-off")return -10000;
    if(rule.kind!="Resistance"){
     double basePoints=rule.Points(profile,skills);
     if(rule.kind=="Equipment"){
      var fx=EquipmentEffect.Find(rule);
      int group=fx.stat=="Thorns"?0:1;
      basePoints*=group==0?off:def*Priorities.Defence(profile,fx.stat,false);
      if(Priorities.Ranked(profile))basePoints*=Priorities.Scale(profile,fx.stat,group);
     }
     if(rule.kind=="Damage"||rule.kind=="ShieldScaling")basePoints*=(skills==null?1:skills.SupportFactor(l))*off*(Priorities.Ranked(profile)?Priorities.Scale(profile,l,0):1);
     if(skills!=null&&rule.kind!="Damage"&&rule.kind!="ShieldScaling"&&skills.linkSummary!=""){
      double affinity=skills.SupportFactor(l);
      if(affinity!=1&&rule.kind=="Utility"&&basePoints==0&&rule.Enabled(profile,skills)
        &&(profile.Uptime==null||!profile.Uptime.ContainsKey(rule.Key))
        &&new[]{"uses this resource","using combo","optional utility relevance","when relevant to your rotation"}.Contains(rule.condition)
        &&Regex.IsMatch(l,@"(?i)maximum rage|empowered attacks deal|remnant|not destroy corpses|ice crystal life|additional combo|jagged ground duration|exposure effect|daze duration|maximum (power|endurance|frenzy) charges|maximum darkness|impale magnitude|knockback distance|slow magnitude|shade limit"))
        basePoints=rule.Magnitude(profile)*rule.rate;
      basePoints*=affinity;
     }
     if(rule.kind=="Defence")basePoints*=def*(Priorities.Ranked(profile)?Priorities.Scale(profile,l,1):1);
     accumulated+=basePoints;continue;
    }
   }
   double d=0,h=0,u=0;
   string s=l.Trim().ToLowerInvariant();
   if(Regex.IsMatch(s,@"\b(less|reduced|cannot|lose|loses|never)\b|increased damage taken|also applied to you|you take|you lose"))return -10000;
   var m=Regex.Match(s,@"^([\d.]+)% increased (.+)$");
   if(!m.Success){if(s=="+10 to armour"||s=="+8 to evasion rating")h+=2;else if(s=="+5 to any attribute")u+=.8;else if(s=="+3 to all attributes")u+=1.5;
    else if(s=="attack skills deal 20% increased damage while holding a shield"&&block)d+=9;
    else if(s.StartsWith("regenerate ")&&s.EndsWith("% of maximum life per second"))h+=6;
    var res=Regex.Match(s,@"^\+(\d+)% to (all elemental|fire|cold|lightning|chaos) resistances?$");
    if(res.Success){
     foreach(string k in Item.Elements.Concat(new[]{"Chaos"})){
      if(res.Groups[2].Value!=k.ToLowerInvariant()&&!(k!="Chaos"&&res.Groups[2].Value=="all elemental"))continue;
      double r=fresh?double.NaN:Priorities.Current(profile,k,false);double amt=int.Parse(res.Groups[1].Value);
      accumulated+=(k=="Chaos"?.65:1)*(double.IsNaN(r)?amt:Priorities.Balance(r,amt))*Math.Max(1,Priorities.Scale(profile,k,1));
     }}
   }else{
   double v=double.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture);
   switch(m.Groups[2].Value){
    case "damage with swords":if(sword)d+=v;break;
    case "attack damage":case "damage":d+=v;break;
    case "lightning damage":case "elemental damage":d+=v*(combo?.85:profile.Style=="Mixed hits"||profile.Focus=="Single stat"&&(profile.Single=="Elemental damage"||profile.Single=="Lightning damage")?.72:.15);break;
    case "damage with two handed weapons":if(two)d+=v*.7;break;
    case "damage with one handed weapons":if(mainHand)d+=v*(two?.4:1);break;
    case "physical damage":d+=v*(combo?.35:1);break;
    case "melee damage":d+=v*(combo?.6:1);break;
    case "attack speed":d+=v*2.3;break;
    case "accuracy rating":d+=v*.23;break;
    case "critical hit chance":d+=v*.22;break;
    case "area damage":case "attack area damage":case "projectile damage":if(combo)d+=v*.42;break;
    case "area of effect":case "area of effect for attacks":if(combo)d+=v*.4;break;
    case "area of effect while wielding a two handed melee weapon":if(two&&!Regex.IsMatch(loadoutType,@"(?i)Bows|Crossbows"))d+=v*.32;break;
    case "attack damage against bleeding enemies":case "magnitude of bleeding you inflict":if(combo)d+=v*.4;break;
    case "chance to shock":case "magnitude of shock you inflict":case "electrocute buildup":if(combo)d+=v*.24;break;
    case "parried debuff magnitude":case "parried debuff duration":if(parry)d+=v*.38;break;
    case "block chance":if(block)h+=v*1.15;break;
    case "armour":h+=v*.64*armour;break;
    case "evasion rating":h+=v*.56*evasion;break;
    case "armour and evasion rating":h+=v*(.64*armour+.56*evasion);break;
    case "maximum life":h+=v*3;break;
    case "stun threshold":h+=v*.2;break;
    case "movement speed":u+=v*1.8;break;
    case "amount of life leeched":case "life regeneration rate":h+=v*.35;break;
    case "energy shield":case "maximum energy shield":h+=v*.28;break;
    case "critical damage bonus":d+=v*.35;break;
   }
   }
   if(skills!=null){
    if(m.Success){
     double amount=double.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture);
     string stat=m.Groups[2].Value;
     if(Regex.IsMatch(stat,@"^(spell damage|damage with spells|cold damage|fire damage|chaos damage|lightning damage|elemental damage|projectile damage|area damage|trap damage|damage over time|minion damage|damage with (bows|crossbows|daggers|spears|maces|quarterstaves)|totem damage)$"))d=amount*.8;
     if(stat=="cast speed")d=amount*2;
     if(stat=="chance to shock"||stat=="magnitude of shock you inflict"||stat=="magnitude of poison you inflict"||stat=="magnitude of bleeding you inflict")d=amount*.35;
    }
    var pet=Regex.Match(s,@"^minions (?:deal|have) (\d+)% increased (damage|attack and cast speed|maximum life)");
    if(pet.Success&&skills.Has("Minion")){
     if(pet.Groups[2].Value=="maximum life")u+=int.Parse(pet.Groups[1].Value)*.35;
     else d=int.Parse(pet.Groups[1].Value)*.8;
    }
    if(u==0&&h==0&&d==0&&skills.linkSummary!=""){
     var resPet=Regex.Match(s,@"^(minions|totems) (?:have|gain) \+(\d+)% to (?:all )?(?:elemental|fire|cold|lightning|chaos) resistances?$");
     if(resPet.Success&&skills.Has(resPet.Groups[1].Value=="minions"?"Minion":"Totem")&&skills.SupportFactor(s)>1)u=int.Parse(resPet.Groups[2].Value)*.18;
    }
    if(d!=0)d*=skills.Weight(s);
    if(h!=0||u!=0){double f=skills.SupportFactor(s);h*=f;u*=f;}
    if(s.Contains("block chance")&&skills.Has("Blocking"))h*=1.25;
   }
   double o=off,z=def;
   if(Priorities.Ranked(profile)){
    o*=Priorities.Scale(profile,s,0);z*=Priorities.Scale(profile,s,1);
   }
   accumulated+=d*o+h*z*Priorities.Defence(profile,s,false)+u;
  }
  return accumulated;
 }
 bool mainHand;string loadoutType;
}

class Atlas:Control{
 public Plan plan;public Plan.Pathway route;public int selected=-1;
 public Action<int> inspect;
 float scale=1,cx,cy;Point last;bool moving;int drag;
 Dictionary<int,PointF> visible=new Dictionary<int,PointF>();
 public Atlas(){DoubleBuffered=true;BackColor=Color.FromArgb(12,19,30);SetStyle(ControlStyles.ResizeRedraw,true);}
 PointF Map(int i){var n=Node.index[i];return new PointF(Width/2+(n.x-cx)*scale,Height/2+(n.y-cy)*scale);}
 public void Fit(bool all){
  var nodes=(route==null||all?Node.all:route.ids.Concat(route.parents.Where(x=>x!=0)).Select(k=>Node.index[k])).ToArray();
  float l=nodes.Min(n=>n.x),r=nodes.Max(n=>n.x),t=nodes.Min(n=>n.y),b=nodes.Max(n=>n.y);
  cx=(r+l)/2;cy=(t+b)/2;scale=Math.Min(2.3f,Math.Min((Width-125)/Math.Max(r-l,1),(Height-125)/Math.Max(b-t,1)));Invalidate();
 }
 public void Centre(int id){cx=Node.index[id].x;cy=Node.index[id].y;scale=Math.Max(scale,1.55f);Invalidate();}
 public void Zoom(float f,int x,int y){float old=scale;scale=Math.Max(.07f,Math.Min(6,scale*f));cx+=(x-Width/2)*(1/old-1/scale);cy+=(y-Height/2)*(1/old-1/scale);Invalidate();}
 protected override void OnMouseWheel(MouseEventArgs e){Zoom(e.Delta>0?1.22f:1/1.22f,e.X,e.Y);}
 protected override void OnMouseDown(MouseEventArgs e){Focus();moving=true;Capture=true;last=e.Location;drag=0;}
 protected override void OnMouseMove(MouseEventArgs e){if(!moving)return;drag+=Math.Abs(e.X-last.X)+Math.Abs(e.Y-last.Y);cx-=(e.X-last.X)/scale;cy-=(e.Y-last.Y)/scale;last=e.Location;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){
  moving=false;Capture=false;if(drag>4)return;
  var id=visible.OrderBy(k=>Math.Pow(k.Value.X-e.X,2)+Math.Pow(k.Value.Y-e.Y,2)).FirstOrDefault();
  if(id.Key!=0&&Math.Abs(id.Value.X-e.X)<16&&Math.Abs(id.Value.Y-e.Y)<16)inspect(id.Key);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var wash=new LinearGradientBrush(ClientRectangle,Color.FromArgb(19,34,47),Color.FromArgb(10,15,25),55f))g.FillRectangle(wash,ClientRectangle);
  if(plan==null)return;
  visible.Clear();
  foreach(var n in Node.all){var p=Map(n.id);if(p.X>=-80&&p.Y>=-80&&p.X<Width+80&&p.Y<Height+80)visible.Add(n.id,p);}
  using(var line=new Pen(Color.FromArgb(56,75,93),1))
  using(var live=new Pen(Color.FromArgb(52,207,190),2))
  using(var path=new Pen(Color.FromArgb(255,190,89),4))
  using(var dark=new SolidBrush(Color.FromArgb(20,31,44)))
  using(var dot=new SolidBrush(Color.FromArgb(81,103,127)))
  using(var face=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel)){
   foreach(var pair in visible)foreach(int j in Plan.edges[pair.Key])if(j>pair.Key||!visible.ContainsKey(j))
    g.DrawLine(plan.owned.Contains(j)&&plan.owned.Contains(pair.Key)?live:line,pair.Value,Map(j));
   if(route!=null&&route.parents!=null){for(int i=0;i<route.ids.Length;i++)if(route.parents[i]!=0)g.DrawLine(path,Map(route.parents[i]),Map(route.ids[i]));}
   else if(route!=null){var pts=new[]{route.start}.Concat(route.ids).Select(Map).ToArray();g.DrawLines(path,pts);}
   foreach(var pair in visible){
    int id=pair.Key;var p=pair.Value;bool on=plan.owned.Contains(id);
    float r=Math.Max(1.5f,Math.Min(10,Node.index[id].r*Math.Min(scale,.85f)));
    g.FillEllipse(on?live.Brush:dot,p.X-r,p.Y-r,r*2,r*2);
    if(r>5)g.FillEllipse(dark,p.X-r+2,p.Y-r+2,2*r-4,2*r-4);
   }
   if(route!=null)for(int j=0;j<route.ids.Length;j++){
    var p=Map(route.ids[j]);int r=scale<.4?4:scale<.78?6:13;
    g.FillEllipse(path.Brush,p.X-r,p.Y-r,r*2,r*2);
    if(r>6)TextRenderer.DrawText(g,(j+1).ToString(),face,new Rectangle((int)p.X-17,(int)p.Y-14,34,28),BackColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   }
   if(selected>=0){var p=Map(selected);g.DrawEllipse(Pens.White,p.X-16,p.Y-16,32,32);
    Plan.Pick pick;
    if(route!=null&&route.ids.Contains(selected)&&route.picks.TryGetValue(selected,out pick)&&ClientRectangle.Contains((int)p.X,(int)p.Y)){
     var box=new Rectangle(Math.Max(0,Math.Min(Width-146,(int)p.X-73)),(int)p.Y<51?(int)p.Y+20:(int)p.Y-49,146,28);
     g.FillRectangle(dark,box);g.DrawRectangle(path,box);
     TextRenderer.DrawText(g,pick.Title,face,box,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
   }
  }
 }
}
partial class Forge{
 Panel shell,itemsPage,planPage,host;
 Button gearTab,planTab;
 Color teal=Color.FromArgb(85,225,199);
 Atlas atlas;
 NumericUpDown budget;
 ComboBox routes,mode;
 Label pointsLabel,progress;Button lockRoute;bool showAll=true;
 CheckBox preset;
 ListBox steps;
 Label setupLabel,planCaption,description;Button legend;
 bool refreshing,editingPath,plannerActive;Button cancelPath;
 static Font Px(int n,bool bold=false){return new Font("Segoe UI",n,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 Button ActionBtn(string t,int x,int y,int w,Action click,bool primary=false){
  var b=Place(new Button{Text=t,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=Px(14,true)},x,y,w,36);
  b.FlatAppearance.BorderColor=Color.FromArgb(62,82,101);b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(147,245,222):Color.FromArgb(47,66,84);
  if(primary){b.BackColor=teal;b.ForeColor=bg;b.FlatAppearance.BorderSize=0;}
  b.Click+=(o,e)=>Safe(click);return b;
 }
 void StyleList(ListBox b){
  b.DrawMode=DrawMode.OwnerDrawFixed;b.ItemHeight=b==steps?24:b==rotation?28:b==book?26:20;
  b.DrawItem+=(o,e)=>DrawRow(b,e,e.Index<0?"":b.Items[e.Index].ToString());
 }
 void DrawRow(Control c,DrawItemEventArgs e,string label){
  bool active=(e.State&DrawItemState.Selected)!=0;
  using(var fill=new SolidBrush(active?Color.FromArgb(31,75,77):panel))e.Graphics.FillRectangle(fill,e.Bounds);
  var rect=e.Bounds;rect.X+=9;rect.Width-=15;
  if(e.Index>=0&&(c==rotation||c==book)){
   string badge="";
   if(c==book&&e.Index<book.Items.Count){
    var skill=book.Items[e.Index] as Ability;
    if(skill!=null){label=skill.id;badge=skill.group;}
   }else if(c==rotation){
    int count=Support.Links(p,label).Length;
    badge=(e.Index==0?"Main    ":"")+(count==0?"":count+" linked");
   }
   rect.Width-=150;
   var badgeRect=new Rectangle(rect.Right+4,rect.Y,142,rect.Height);
   using(var f=Px(13,true))TextRenderer.DrawText(e.Graphics,badge,f,badgeRect,c==rotation&&e.Index==0?gold:muted,TextFormatFlags.NoPrefix|TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
  }
  TextRenderer.DrawText(e.Graphics,label,c.Font,rect,active?teal:ink,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
 }
 void Header(){
  Text="Forge 1.38   /   Path of Exile 2";AutoScaleMode=AutoScaleMode.None;Font=Px(14);BackColor=bg;
  FormBorderStyle=FormBorderStyle.Sizable;MaximizeBox=true;StartPosition=FormStartPosition.CenterScreen;AutoScroll=true;
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;
  ClientSize=new Size(Math.Min(1080,area.Width-40),Math.Min(752,area.Height-70));MinimumSize=new Size(560,420);
  shell=host=new Panel{Size=new Size(1060,730),BackColor=bg};Controls.Add(shell);
  Resize+=(o,e)=>{if(WindowState!=FormWindowState.Minimized)shell.Location=new Point(Math.Max(0,(ClientSize.Width-1060)/2)+AutoScrollPosition.X,Math.Max(0,(ClientSize.Height-730)/2)+AutoScrollPosition.Y);};
  var bar=Place(new Panel(),22,62,1016,1);bar.BackColor=Color.FromArgb(60,84,103);
  itemsPage=Place(new Panel(),0,69,1060,608);itemsPage.BackColor=bg;
  prefs=Place(new Panel(),0,69,1060,608);prefs.BackColor=bg;
  planPage=Place(new Panel(),0,69,1060,608);planPage.BackColor=bg;
  ActionBtn("Feedback",919,684,119,OpenFeedback);
  status=Caption("",22,682,884);status.Height=44;status.Font=Px(14);status.ForeColor=teal;
  Workspace();host=itemsPage;
 }
 void Tab(bool planning,bool deferPlan=false){
  prefs.Hide();prefsTab.BackColor=bg;prefsTab.ForeColor=muted;prefsTab.FlatAppearance.BorderColor=Color.FromArgb(53,70,88);
  itemsPage.Visible=!planning;planPage.Visible=planning;
  foreach(var b in new[]{gearTab,planTab}){bool active=b==(planning?planTab:gearTab);b.BackColor=active?Color.FromArgb(25,62,66):bg;b.ForeColor=active?teal:muted;b.FlatAppearance.BorderColor=active?teal:Color.FromArgb(53,70,88);}
  SummaryStrip();plannerActive=planning;editingPath=false;
  if(planning&&!deferPlan){refreshing=true;mode.SelectedIndex=p.PathFresh()?1:0;preset.Checked=false;refreshing=false;Replan();}
  else if(scanState!=null)status.Text=KeysHint();
 }
 void Planner(){
  host=planPage;
  mode=Box(new[]{"Continue my scanned tree","Plan from zero (simulation)"},22,6,249);
  ActionBtn("Rescan tree",283,2,133,BeginRescan,true);
  ActionBtn("Re-check scan",426,2,154,CheckRescan);
  planCaption=Caption("",595,10,443);planCaption.ForeColor=teal;
  setupLabel=Caption("",22,41,1016);setupLabel.Font=Px(14);setupLabel.ForeColor=ink;
  routes=Box(new[]{"Recommended"},22,69,248);
  lockRoute=ActionBtn("Recalculate",283,65,133,ChangePath,true);
  cancelPath=ActionBtn("Cancel",426,65,90,()=>{editingPath=false;preset.Checked=false;Replan();});
  preset=Place(new CheckBox{Text="Combo preview"},528,66,155,32);preset.BackColor=bg;
  legend=ActionBtn("Recalculate from saved points",426,65,257,()=>PreviewSavedPoints());
  hints.SetToolTip(legend,"Use your last applied tree and equipped gear. Leave the saved route untouched.");
  pointsLabel=Caption("SHOW STEPS",698,73,106);
  budget=Place(new NumericUpDown{Minimum=1,Maximum=Plan.Limit,Value=Plan.Limit},807,69,65,30);
  Btn("Show all",884,65,154,()=>{showAll=true;budget.Value=budget.Maximum;SelectPath();});
  atlas=Place(new Atlas(),22,105,656,345);ForecastControls();
  Btn("Effect rules",22,564,135,()=>RulesWindow(atlas.selected));
  Btn("Passive bonuses",166,564,163,()=>ReviewNodes(CurrentMap()));Btn("F5 scans",338,564,119,TreeWindow);
  Btn("Fit route",466,564,212,()=>atlas.Fit(false));
  progress=Caption("ALLOCATION ORDER",698,106,340);
  steps=Place(new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,HorizontalScrollbar=true,Font=Px(16)},698,137,340,223);
  description=Caption("",698,370,340);description.Font=Px(15);description.Height=174;description.ForeColor=ink;description.BackColor=progress.BackColor=surface;
  Btn("Full map",698,564,130,()=>atlas.Fit(true));
  Btn("Copy steps",838,564,200,()=>{if(atlas.route!=null)Clipboard.SetText(setupLabel.Text+"\r\n"+string.Join("\r\n",steps.Items.Cast<string>().Select((text,i)=>text+"   #"+atlas.route.ids[i])));});
  mode.SelectedIndexChanged+=(o,e)=>{if(refreshing||p==null)return;editingPath=false;showAll=true;refreshing=true;preset.Checked=false;refreshing=false;Safe(Replan);};
  budget.ValueChanged+=(o,e)=>{if(!refreshing&&atlas.plan!=null){showAll=budget.Value==budget.Maximum;SelectPath();}};
  steps.Click+=(o,e)=>{if(steps.SelectedIndex>=0&&atlas.route!=null)atlas.Centre(atlas.route.ids[steps.SelectedIndex]);};
  preset.CheckedChanged+=(o,e)=>Replan();
  routes.SelectedIndexChanged+=(o,e)=>{if(!refreshing)SelectPath();};
  StyleList(steps);
  steps.SelectedIndexChanged+=(o,e)=>{if(steps.SelectedIndex>=0&&atlas.route!=null){int id=atlas.route.ids[steps.SelectedIndex];Inspect(id);atlas.Centre(id);}};
  atlas.inspect=Inspect;host=itemsPage;Tab(false);
 }
 void Inspect(int id){
  atlas.selected=id;atlas.Invalidate();var data=Plan.info[id];
  Plan.Pick pick;
  if(Plan.IsChoice(id)){
   if(atlas.route!=null&&atlas.route.ids.Contains(id)&&atlas.route.picks.TryGetValue(id,out pick)){
    description.Text="Choose "+pick.Title+"   /   #"+id+"\nStep "+(Array.IndexOf(atlas.route.ids,id)+1)+"\n\n"+pick.why;
    return;
   }
   int previous=Plan.Selected(p,id);
   if(atlas.plan.owned.Contains(id)){
    description.Text="Allocated   /   #"+id+"\n\n"+(previous<0?"Choice unknown. Rescan this node with F5.":"Saved choice   +5 "+Plan.Attr[previous]);
    return;
   }
  }
  description.Text=data[1]+"   /   #"+id+(Scenario.index.ContainsKey(id)?"   /   Effect rules":"")+"\n"+(atlas.plan.owned.Contains(id)?"Allocated":atlas.route!=null&&atlas.route.ids.Contains(id)?"Suggested step "+(1+Array.IndexOf(atlas.route.ids,id)):"Unallocated")+"\n\n"+data[2].Replace(" | ","\n");
 }
 void StorePath(bool fresh,Plan.Pathway path){
  var prev=fresh?p.LockedFresh:p.LockedNext;
  var attrs=fresh?p.freshAttrs:p.nextAttrs;
  string bias=fresh?p.freshBias:p.nextBias;
  bool? previous=p.modeFresh;
  var frozen=path.picks.Select(t=>t.Key+"="+t.Value.stat).ToArray();
  var ids=path.ids.ToArray();string label=path.bias??path.label;
  p.modeFresh=fresh;
  if(fresh){p.LockedFresh=ids;p.freshBias=label;p.freshAttrs=frozen;}
  else{p.LockedNext=ids;p.nextBias=label;p.nextAttrs=frozen;}
  try{Save();}catch{
   p.modeFresh=previous;
   if(fresh){p.LockedFresh=prev;p.freshBias=bias;p.freshAttrs=attrs;}
   else{p.LockedNext=prev;p.nextBias=bias;p.nextAttrs=attrs;}
   throw;
  }
 }
 void ApplyScanned(TreeMap map,int[] ids,string[] picks){
  if(map!=CurrentMap()||ids.Length==0||!new HashSet<int>(Node.Connected(ids,Skills.Zone(p))).SetEquals(ids))
   throw new Exception("No connected tree for this character. Capture the class start again.");
  var old=p.Passives;var previous=p.Picks;var oldMode=p.modeFresh;
  p.Passives=ids.ToArray();p.Picks=picks.ToArray();p.modeFresh=false;
  try{Save();}catch{p.Passives=old;p.Picks=previous;p.modeFresh=oldMode;throw;}
  map.review=false;
  PreviewSavedPoints();
 }
 void PreviewSavedPoints(){
  if(p.Passives.Length==0){status.Text="Apply your scanned points first.";return;}
  if(p.PathFresh()){
   var prior=p.modeFresh;p.modeFresh=false;
   try{Save();}catch{p.modeFresh=prior;throw;}
  }
  LiveBuild(true);
  // Never restore the zero-based simulation after an explicit scan.
  refreshing=true;
  try{
   if(!plannerActive)Tab(true,true);
   mode.SelectedIndex=0;preset.Checked=false;showAll=true;
   editingPath=p.LockedNext!=null&&Node.Connected(p.Passives,Skills.Zone(p)).Length<Plan.Limit;
  }finally{refreshing=false;}
  Replan();
  if(!editingPath&&atlas.plan.routes.Count>0)
   setupLabel.Text="Recalculated from "+atlas.plan.owned.Count+" scanned points. First continuation saved. Recalculate to compare alternatives.";
 }
 static string Difference(Plan.Pathway saved,Plan.Pathway next){
  if(saved==null)return "No connected saved route.";
  int n=Math.Min(saved.ids.Length,next.ids.Length);
  for(int i=0;i<n;i++){
   int a=saved.ids[i],b=next.ids[i];
   if(a!=b)return "First change at step "+(i+1)+"   /   #"+a+" to #"+b+".";
   if(Plan.Step(saved,a)!=Plan.Step(next,b))return "Attribute change at step "+(i+1)+"   /   "+Plan.Step(next,b)+".";
  }
  return saved.ids.Length==next.ids.Length?"Same remaining steps and attributes.":"Same first "+n+" steps. New length "+next.ids.Length+".";
 }
 void ChangePath(){
  if(!editingPath){editingPath=true;showAll=true;Replan();return;}
  if(atlas.plan.routes.Count==0||routes.SelectedIndex<0)return;
  var next=atlas.plan.routes[routes.SelectedIndex];
  if(MessageBox.Show(this,"Replace the saved path for this mode with all "+next.ids.Length+" steps of "+next.label+"? Your actual points stay untouched.","Save new path",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  StorePath(atlas.plan.fresh,next);editingPath=false;preset.Checked=false;Replan();
 }
 void SelectPath(){
  if(atlas.plan==null)return;
  steps.Items.Clear();atlas.selected=-1;
  bool locked=(atlas.plan.fresh?p.LockedFresh:p.LockedNext)!=null;
  var full=routes.SelectedIndex<0||atlas.plan.routes.Count==0?null:atlas.plan.routes[routes.SelectedIndex];
  locked=locked&&!editingPath;
  cancelPath.Visible=editingPath;preset.Visible=false;legend.Visible=!editingPath&&atlas.plan.fresh&&p.Passives.Length>0;
  lockRoute.Text=editingPath?"Save path":atlas.plan.fresh?"Replan zero":"Recalculate";lockRoute.Enabled=editingPath?full!=null:atlas.plan.fresh||atlas.plan.owned.Count>0&&atlas.plan.owned.Count<Plan.Limit;
  routes.Enabled=editingPath;cancelPath.Enabled=editingPath;preset.Enabled=false;
  atlas.route=null;progress.Text="ALLOCATION ORDER";
  budget.Enabled=full!=null;UpdateOutlook(full);
  if(full==null){
   description.Text=atlas.plan.owned.Count>=Plan.Limit?"All 123 planned points are allocated.":editingPath?"No eligible continuation found. Check your class start and scan coverage. Your saved path is unchanged.":atlas.plan.invalid?"Locked route is disconnected. Check your scan or use Recalculate.":atlas.plan.owned.Count==0&&!atlas.plan.fresh?"Scan from the centre with F5. Check your class start under Abilities.":locked?"Locked route complete. Use Recalculate for a new plan.":"No further steps within the 123 point target.";
   status.Text=description.Text;atlas.Fit(true);return;
  }
  bool was=refreshing;refreshing=true;
  budget.Maximum=full.ids.Length;if(showAll)budget.Value=budget.Maximum;
  refreshing=was;
  atlas.route=Plan.Prefix(full,(int)budget.Value);
  progress.Text="ORDER    /    "+atlas.route.ids.Length+" of "+full.ids.Length+" steps";
  int j=0;foreach(int id in atlas.route.ids)steps.Items.Add("  "+(++j).ToString("00")+"     "+Plan.Step(atlas.route,id));
  steps.SelectedIndex=0;atlas.Fit(false);
  if(editingPath){
   var savedPlan=new Plan(p,Plan.Limit,false,atlas.plan.fresh);
   var reference=savedPlan.routes.FirstOrDefault();
   setupLabel.Text="Recalculated   /   "+(atlas.plan.fresh?"From zero":atlas.plan.owned.Count+" connected points")+"   /   "+Difference(reference,full);
  }
  status.Text=(locked?"Saved   /   ":"Preview   /   ")+atlas.plan.owned.Count+" taken + "+full.ids.Length+" planned   /   Target 123   /   "+(locked?"Recalculate previews a new route.":"Save path replaces the order. Cancel keeps the previous order.");
 }
 void Replan(){
  if(refreshing||p==null||atlas==null)return;refreshing=true;
  try{
   bool fresh=mode.SelectedIndex==1;
   var plan=atlas.plan=new Plan(p,Plan.Limit,preset.Checked,fresh,editingPath);
   if(plannerActive&&!editingPath){
    if(plan.routes.Count>0&&((fresh?p.LockedFresh:p.LockedNext)==null||(fresh?p.freshAttrs:p.nextAttrs)==null)){
     StorePath(fresh,plan.routes[0]);
     plan=atlas.plan=new Plan(p,Plan.Limit,false,fresh);
    }else if(p.modeFresh!=fresh){var old=p.modeFresh;p.modeFresh=fresh;try{Save();}catch{p.modeFresh=old;throw;}}
   }
   bool saved=(fresh?p.LockedFresh:p.LockedNext)!=null;
   planCaption.Text=(editingPath?"PREVIEW":saved?"PATH SAVED":"NO PATH")+"   /   "+p.Passives.Length+" saved points   /   "+(fresh?"From zero":plan.owned.Count+" connected");
   setupLabel.Text=editingPath?"Choose a route below. Save path replaces this mode only. Cancel keeps your saved path.":CurrentMap().review?"In PoE2 zoom fully out. F5 at centre, pan and repeat F5. Re-check scan compares before saving.":"Rescan tree starts a new F5 scan. Re-check scan compares points. Gold = planned, teal = taken.";
   routes.Items.Clear();
   foreach(var path in plan.routes)routes.Items.Add((path.bias??path.label)+"   /   "+path.ids.Length+" steps");
   if(plan.routes.Count==0){routes.Items.Add("No connected route");status.Text="Open Passive bonuses to review the saved tree.";}
   int preferred=editingPath?plan.routes.FindIndex(r=>r.label==(fresh?p.freshBias:p.nextBias)):-1;
   routes.SelectedIndex=preferred<0?0:preferred;SelectPath();
  }finally{refreshing=false;}
 }
}

