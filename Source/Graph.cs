using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
class Node {
 public int id,x,y,r;public string name,effects;public int[] links;
 public static Node Parse(string l){var a=l.Split('\t');return new Node{id=int.Parse(a[0]),x=(int)Math.Round(.144*int.Parse(a[1])),y=(int)Math.Round(.144*int.Parse(a[2])),r=a[3]=="2"?16:a[3]=="1"?10:6,name=a[4],effects=a[5],links=a[6].Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray()};}
 public static Node[] all=Read();
 static Node[] Read(){using(var sr=new StreamReader(typeof(Node).Assembly.GetManifestResourceStream("nodes.tsv")))return sr.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(Parse).ToArray();}
 public static int[] initial={59779,59915,11311,97,2455,38057,52442,14254,48588,7741,34061,13081,56910,44605,47150,44836,14926,50609,11916,8092,59028,41210,43578,28370,63526,29558,20827,31869,48635,44330,16538,5108,9217,47733,61281,21755,19223,9825,12526,934,56608,56978,7275,8875,23724,38270,54282,29402,4046,50687,52125,54099,2847};
 public static Dictionary<int,Node> index=all.ToDictionary(n=>n.id);
 public static int[] Connected(IEnumerable<int> ids,int zone=0){
 var set=new HashSet<int>(ids.Where(index.ContainsKey));var reached=new HashSet<int>(Skills.starts[zone]);reached.IntersectWith(set);
 bool changed=true;while(changed){changed=false;
 foreach(var id in set){if(!index.ContainsKey(id))continue;foreach(int j in index[id].links){
 if(!set.Contains(j))continue;
 if(reached.Contains(id))changed|=reached.Add(j);
 if(reached.Contains(j))changed|=reached.Add(id);}}}
 return reached.OrderBy(id=>index[id].y).ToArray();}

}
class MatchTree {
 public Point origin;
 public int score;
 const int W=2560,H=1440;
 byte[] buf=new byte[W*H*4];
 public Dictionary<int,string> choices=new Dictionary<int,string>();
 public List<int> found=new List<int>();
 public Dictionary<int,int> strengths=new Dictionary<int,int>();
 public static MatchTree From(Bitmap b){
 if(b.Width>=2540&&b.Width<=2570&&b.Height<=1450)return new MatchTree(b);
 using(var normal=new Bitmap(b,2560,Math.Min(1440,(int)(b.Height*2560.0/b.Width))))return new MatchTree(normal);
 }
 public MatchTree(Bitmap b){
 var data=b.LockBits(new Rectangle(0,0,b.Width,b.Height),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
 try{for(int y=0;y<Math.Min(H,b.Height);y++)Marshal.Copy(IntPtr.Add(data.Scan0,data.Stride*y),buf,y*W*4,Math.Min(W,b.Width)*4);}finally{b.UnlockBits(data);}
 // Translate the whole graph by voting from circular frame centres.
 int bin=6,side=1400;int[] hist=new int[side*side];
 List<Point> points=new List<Point>();
 int[] far=Circle(9,8);
 for(int by=100;by<1300;by+=16)for(int bx=30;bx<2520;bx+=16){
 if((by>1030&&(bx<760||bx>1800))||(by<370&&bx>2200))continue;
 int peak=430;Point candidate=Point.Empty;
 for(int y=by;y<by+16;y+=2)for(int x=bx;x<bx+16;x+=2){
 int k=(y*W+x)*4+1,v=0;
 for(int a=0;a<8;a++)v+=buf[k+near[a]]-buf[k+far[a]];
 if(v>peak){peak=v;candidate=new Point(x,y);}}
 if(!candidate.IsEmpty)points.Add(candidate);
 }
 if(points.Count<80)return;
 foreach(var n in Node.all){
 if(n.r!=6||Math.Abs(n.x)>1900||Math.Abs(n.y)>1900)continue;
 foreach(var pt in points)hist[(pt.Y-n.y+4000)/bin*side+(pt.X-n.x+4000)/bin]++;}
 int best=0;for(int j=0;j<hist.Length;j++)if(hist[j]>hist[best])best=j;
 score=hist[best];if(score<105)return;int ox=best%side*bin-3997,oy=best/side*bin-3997;
 double top=0;
 for(int dx=-6;dx<=6;dx++)for(int dy=-6;dy<=6;dy++){
 int total=0,count=0;
 foreach(var n in Node.all){
 int x=n.x+ox+dx,y=n.y+oy+dy;if(x<40||y<105||x>2520||y>1300||n.r!=6)continue;
 int k=(y*W+x)*4;foreach(int j in near)total+=buf[k+j+1];count++;
 }
 if(count>120&&total/(double)count>top){top=total/(double)count;origin=new Point(ox+dx,oy+dy);}
 }
 if(top==0){score=0;return;}
 foreach(var n in Node.all){
 int x=n.x+origin.X,y=n.y+origin.Y;
 if(x<25||x>2535||y<75||y>1384||y<370&&x>2210||y>1020&&(x<750||x>1810))continue;
 int max=0;
 for(int u=-2;u<=2;u++)for(int v=-2;v<=2;v++){
 int k=((y+v)*W+x+u)*4,count=0;
 foreach(int j in n.r==6?small:large){
 int a=k+j;
 if(buf[a+2]>220&&buf[a+1]>185&&buf[a]>95)count++;}
 max=Math.Max(max,count);}
 strengths[n.id]=max;
 if(max>=18&&n.r!=16){
 found.Add(n.id);
 if(n.effects=="Choice=5"){
 int red=0,green=0,blue=0;
 for(int u=-4;u<=4;u++)for(int v=-4;v<=4;v++){
 int a=4*((y+v)*W+x+u);red+=buf[a+2];green+=buf[a+1];blue+=buf[a];}
 if(red>green+900&&red>blue+900)choices[n.id]="Str";
 else if(green>red+600&&green>blue+900)choices[n.id]="Dex";
 else if(blue>green+900&&blue>red-150)choices[n.id]="Int";
 }
 }}
 }
 static int[] Circle(int r,int count){return Enumerable.Range(0,count).Select(i=>4*((int)Math.Round(r*Math.Cos(2*Math.PI*i/count))+W*(int)Math.Round(r*Math.Sin(2*Math.PI*i/count)))).ToArray();}
 static int[] near=Circle(5,8),small=Circle(6,24),large=Circle(10,24);
}

