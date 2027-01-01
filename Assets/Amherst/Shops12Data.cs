using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Unity.Collections;
using UnityEngine;
using Debug=UnityEngine.Debug;

// Shop fronts (sprint 12). A separate data file (StreamingAssets/Amherst/shops12.bin, written by
// labs/s12shops/geo/export12.py) is laid over the cells fabric.bin draws, on the loading thread: letters of the
// listed names move to lit materials, shop glass moves to the room-behind-the-glass shader, flat cut-outs in the
// windows go, small fittings are added. A building the fabric does not draw gets nothing.
namespace Amherst {
    internal struct Shops12Sign {
        internal Vector3 at;            // building space: x from the origin, y above datum, z north of it
        internal Vector2 along;
        internal float width,height;
        internal byte cls,kind;
        internal int letters;
    }
    internal struct Shops12Box { internal byte slot; internal Color32 colour; internal Vector3 at; internal Vector2 along; internal Vector3 half; internal int gate; }
    internal sealed class Shops12Building {
        internal Vector2 key,origin;
        internal float up;
        internal bool shop;
        internal Shops12Sign[] signs;
        internal Shops12Box[] boxes;
    }
    // A lit name standing in a loaded cell (world space).
    internal struct Shops12Mark { internal Vector3 at,along,ahead; internal float width,height; internal byte cls; internal Color colour; }
    internal static class Shops12Book {
        internal const int Early=0,Late=1,Night=2,Lamp=3,Glass=4,Fronts128Glass=5,Fronts129Paint=6,Slots=7;
        internal const string Fronts128Slot="fronts128_pane";
        internal const int WallPack=4;               // a mark's class only: the lamp on a service wall
        internal static readonly string[] SlotNames={"sign_early","sign_late","sign_night","sign_lamp","shopfront",Fronts128Slot,"paint"};
        internal static Dictionary<long,Shops12Building> buildings;
        internal static int First=-1;                 // fabric slot number of sign_early once the materials exist
        internal static bool rooms;                   // the shop glass shader is in this player
        internal static int signsListed,shopsListed;
        internal static double applyWorst,applySum;
        internal static int applied;
        static long Key(float x,float s)=>(long)Mathf.RoundToInt(x*2)*4000000L+Mathf.RoundToInt(s*2);
        internal static Shops12Building Find(Vector2 first){
            int x=Mathf.RoundToInt(first.x*2),s=Mathf.RoundToInt(first.y*2);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                if(buildings.TryGetValue((long)(x+i)*4000000L+s+j,out var b)&&(b.key-first).sqrMagnitude<.09f)return b;
            return null;
        }
        internal static bool Load(string path){
            buildings=null;First=-1;signsListed=shopsListed=0;
            if(!File.Exists(path))return false;
            using var r=new BinaryReader(File.OpenRead(path));
            if(r.ReadUInt32()!=0x41323153)throw new InvalidDataException("Expected S12A");
            int count=r.ReadInt32();
            var all=new Dictionary<long,Shops12Building>(count);
            Vector3 V(){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
            Vector2 W(){return new Vector2(r.ReadSingle(),r.ReadSingle());}
            for(int n=0;n<count;n++){
                var b=new Shops12Building{key=W(),origin=W(),up=r.ReadSingle(),shop=(r.ReadByte()&1)!=0};
                b.signs=new Shops12Sign[r.ReadUInt16()];b.boxes=new Shops12Box[r.ReadUInt16()];
                for(int i=0;i<b.signs.Length;i++)b.signs[i]=new Shops12Sign{at=V(),along=W(),width=r.ReadSingle(),height=r.ReadSingle(),cls=r.ReadByte(),kind=r.ReadByte(),letters=r.ReadUInt16()};
                for(int i=0;i<b.boxes.Length;i++)b.boxes[i]=new Shops12Box{slot=r.ReadByte(),colour=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255),at=V(),along=W(),half=V(),gate=r.ReadUInt16()};
                all[Key(b.key.x,b.key.y)]=b;signsListed+=b.signs.Length;if(b.shop)shopsListed++;
            }
            buildings=all;
            return true;
        }
    }

    sealed partial class FabricBuilt { internal Shops12Mark[] shops12; internal int shops12Panes,shops12Rooms,shops12Gone,shops12Signs,shops12Listed,shops12Packs; }

    // Worker side.
    sealed partial class FabricReader {
        struct Shops12Run { internal int sub,building,from,count; }
        sealed class Shops12Pane { internal bool fronts128Fitted; internal int from,tris; internal Vector2 n,t; internal float o,a,b,low,high; internal int group; }
        sealed class Shops12Group { internal Vector2 n,t; internal float o,a,b,low,high; internal List<Shops12Pane> panes=new List<Shops12Pane>(); }
        readonly List<Shops12Run> shops12Runs=new List<Shops12Run>(1024);
        readonly Dictionary<int,int> shops12Colours=new Dictionary<int,int>();
        readonly Stopwatch shops12Clock=new Stopwatch();
        void Shops12Note(int sub,int building,int from,int count){
            if(Shops12Book.First<0)return;
            if(from==0)shops12Runs.Clear();
            shops12Runs.Add(new Shops12Run{sub=sub,building=building,from=from,count=count});
        }
        int Shops12Colour(Color32 c){
            int key=c.r<<16|c.g<<8|c.b;
            if(shops12Colours.TryGetValue(key,out int found))return found;
            int best=0,score=int.MaxValue;
            for(int i=0;i<set.palette.Length;i++){
                var p=set.palette[i];int r=p.r-c.r,g=p.g-c.g,b=p.b-c.b,d=r*r+g*g+b*b;
                if(d<score){score=d;best=i;}
            }
            return shops12Colours[key]=best;
        }
        void Shops12Apply(FabricBuilt built,Vector2Int cell,float[] datum){
            if(Shops12Book.First<0||shops12Runs.Count==0){return;}
            var first=set.cells[cell].first;
            Dictionary<int,Shops12Building> here=null;
            foreach(var run in shops12Runs){
                if(here!=null&&here.ContainsKey(run.building))continue;
                var found=Shops12Book.Find(set.buildings[first+run.building].ring[0]);
                if(found==null)continue;
                (here??=new Dictionary<int,Shops12Building>())[run.building]=found;
            }
            if(here==null){shops12Runs.Clear();return;}
            shops12Clock.Restart();
            var index=built.indices;var vertex=built.vertices;
            var tag=new byte[built.indexCount/3];          // 0 as it was, 1+class, 250 gone
            var marks=new List<Shops12Mark>();
            var extra=new List<FabricVertex>();var extraPaint=new List<uint>();var extraMetal=new List<uint>();var fronts128Glass=new List<uint>();
            var centre=new Vector3(cell.x*144+72,0,-(cell.y*144+72));
            foreach(var pair in here){
                var b=pair.Value;
                float ground=datum[pair.Key];
                var shift=new Vector3(centre.x-b.origin.x,-ground,centre.z+b.origin.y);   // vertex -> building space
                var found=new bool[b.signs.Length];
                Shops12Signs(built,pair.Key,b,shift,ground,centre,tag,found,marks);
                if(b.shop&&Shops12Book.rooms)Shops12Shops(built,pair.Key,b,shift,tag,extra,extraPaint,fronts128Glass);
                bool downtown=b.key.x> -620&&b.key.x< -120&&b.key.y>1280&&b.key.y<1830;
                for(int i=0;i<b.boxes.Length;i++){
                    var box=b.boxes[i];
                    if(!built.near||box.gate<found.Length&&!found[box.gate])continue;
                    var at=box.at-shift;
                    if(downtown&&i>0&&box.gate<found.Length&&
                       Shops12Canopy(extra,extraMetal,built.vertexCount,at,b.boxes[i-1],box))continue;
                    if(box.slot==2){
                        var ahead=new Vector3(box.along.y,0,-box.along.x);
                        marks.Add(new Shops12Mark{at=at+centre,along=new Vector3(box.along.x,0,box.along.y),ahead=ahead,width=box.half.x*2,height=1,cls=Shops12Book.WallPack,colour=box.colour});
                        built.shops12Packs++;
                    }
                    Shops12AddBox(extra,box.slot==1?extraMetal:extraPaint,built.vertexCount,cell,at,box.along,box.half,Shops12Colour(box.colour));
                }
            }
            Shops12Split(built,tag,extra,extraPaint,extraMetal,fronts128Glass);
            built.shops12=marks.ToArray();
            shops12Runs.Clear();
            double ms=shops12Clock.Elapsed.TotalMilliseconds;
            Shops12Book.applySum+=ms;Shops12Book.applied++;Shops12Book.applyWorst=Math.Max(Shops12Book.applyWorst,ms);
        }
        void Shops12Signs(FabricBuilt built,int building,Shops12Building b,Vector3 shift,float ground,Vector3 centre,byte[] tag,bool[] found,List<Shops12Mark> marks){
            if(b.signs.Length==0)return;
            var index=built.indices;var vertex=built.vertices;
            var hits=new List<int>[b.signs.Length];
            var colour=new int[b.signs.Length];
            foreach(var run in shops12Runs){
                if(run.building!=building||set.slots[built.slots[run.sub]]!="paint")continue;
                for(int t=run.from;t+2<run.from+run.count;t+=3){
                    var p=vertex[(int)index[t]].position+shift;
                    for(int s=0;s<b.signs.Length;s++){
                        var sign=b.signs[s];
                        if(Mathf.Abs(p.x-sign.at.x)>sign.width+1||Mathf.Abs(p.z-sign.at.z)>sign.width+1||p.y<sign.at.y-1.5f||p.y>sign.at.y+2.5f)continue;
                        bool inside=true;
                        for(int i=0;i<3&&inside;i++){
                            var q=vertex[(int)index[t+i]].position+shift-sign.at;
                            float u=q.x*sign.along.x+q.z*sign.along.y,d=q.x*sign.along.y-q.z*sign.along.x;
                            inside=Mathf.Abs(u)<=sign.width*.5f+.12f&&d>0&&d<.24f&&q.y>-.4f*sign.height&&q.y<1.25f*sign.height;
                        }
                        if(!inside)continue;
                        if(hits[s]==null){hits[s]=new List<int>();colour[s]=FabricVertex.Colour(vertex[(int)index[t]].at);}
                        hits[s].Add(t/3);break;
                    }
                }
            }
            if(built.near)built.shops12Listed+=b.signs.Length;
            for(int s=0;s<b.signs.Length;s++){
                var sign=b.signs[s];
                // Far shapes carry a name as one block per word; near ones must match what the file was made from.
                if(hits[s]==null||built.near&&hits[s].Count<sign.letters/2)continue;
                found[s]=true;
                foreach(int t in hits[s])tag[t]=(byte)(1+sign.cls);
                if(!built.near)continue;
                built.shops12Signs++;
                var c=set.palette[Mathf.Clamp(colour[s],0,set.palette.Length-1)];
                marks.Add(new Shops12Mark{at=sign.at-shift+centre,along=new Vector3(sign.along.x,0,sign.along.y),
                    ahead=new Vector3(sign.along.y,0,-sign.along.x),width=sign.width,height=sign.height,cls=sign.cls,colour=c});
            }
        }
        // Panes of one wall face side by side are one shop: one room, one kind, its own light.
        void Shops12Shops(FabricBuilt built,int building,Shops12Building b,Vector3 shift,byte[] tag,
            List<FabricVertex> extra,List<uint> paint,List<uint> fronts128Glass){
            var index=built.indices;var vertex=built.vertices;
            var panes=new List<Shops12Pane>();
            foreach(var run in shops12Runs){
                string slot=set.slots[built.slots[run.sub]];
                if(run.building!=building||slot!="glass"&&slot!="lit_glass")continue;
                for(int t=run.from;t+2<run.from+run.count;){
                    int n=3;
                    if(t+5<run.from+run.count){
                        int shared=0;
                        for(int i=0;i<3;i++)for(int j=3;j<6;j++)if(index[t+i]==index[t+j])shared++;
                        if(shared>=2)n=6;
                    }
                    Vector3 p0=vertex[(int)index[t]].position,p1=vertex[(int)index[t+1]].position,p2=vertex[(int)index[t+2]].position;
                    uint packed=vertex[(int)index[t]].normal;
                    var normal=new Vector3((sbyte)packed,(sbyte)(packed>>8),(sbyte)(packed>>16))/127f;
                    var flat=new Vector2(normal.x,normal.z);
                    if(Mathf.Abs(normal.y)<.25f&&flat.sqrMagnitude>.25f){
                        flat.Normalize();
                        var along=new Vector2(-flat.y,flat.x);
                        var pane=new Shops12Pane{from=t,tris=n/3,n=flat,t=along,a=float.MaxValue,b=float.MinValue,low=float.MaxValue,high=float.MinValue};
                        float o=0;
                        for(int i=0;i<n;i++){
                            var p=vertex[(int)index[t+i]].position+shift;
                            float s=p.x*along.x+p.z*along.y;
                            pane.a=Mathf.Min(pane.a,s);pane.b=Mathf.Max(pane.b,s);pane.low=Mathf.Min(pane.low,p.y);pane.high=Mathf.Max(pane.high,p.y);
                            o+=p.x*flat.x+p.z*flat.y;
                        }
                        pane.o=o/n;
                        if(pane.high-pane.low>=1.15f&&pane.low-b.up<=2.6f&&pane.b-pane.a>=.4f)panes.Add(pane);
                    }
                    t+=n;
                }
            }
            if(panes.Count==0)return;
            Fronts128Fit(built,building,b,panes,shift,extra,paint,fronts128Glass);
            panes.Sort((p,q)=>{int c=Mathf.Atan2(p.n.y,p.n.x).CompareTo(Mathf.Atan2(q.n.y,q.n.x));return c!=0?c:p.a.CompareTo(q.a);});
            var groups=new List<Shops12Group>();
            foreach(var p in panes){
                Shops12Group into=null;
                foreach(var g in groups)
                    if(Vector2.Dot(g.n,p.n)>.98f&&Mathf.Abs(g.o-p.o)<1&&p.a-g.b<1.9f&&p.b-g.a>-1.9f&&
                        Mathf.Max(g.b,p.b)-Mathf.Min(g.a,p.a)<13.5f&&Mathf.Abs(g.low-p.low)<1.2f){into=g;break;}
                if(into==null)groups.Add(into=new Shops12Group{n=p.n,t=p.t,o=p.o,a=p.a,b=p.b,low=p.low,high=p.high});
                else{into.a=Mathf.Min(into.a,p.a);into.b=Mathf.Max(into.b,p.b);into.low=Mathf.Min(into.low,p.low);into.high=Mathf.Max(into.high,p.high);}
                into.panes.Add(p);
            }
            groups.Sort((p,q)=>{
                int c=Mathf.RoundToInt(Mathf.Atan2(p.n.y,p.n.x)*10).CompareTo(Mathf.RoundToInt(Mathf.Atan2(q.n.y,q.n.x)*10));
                if(c==0)c=Mathf.RoundToInt(p.o/8).CompareTo(Mathf.RoundToInt(q.o/8));
                return c!=0?c:p.a.CompareTo(q.a);});
            int turn=(int)(Valley.Hash01(b.key.x,b.key.y)*7),last=-1;
            for(int i=0;i<groups.Count;i++){
                var g=groups[i];
                var mid=g.t*((g.a+g.b)*.5f)+g.n*g.o;
                int kind=-1;float best=14;
                foreach(var sign in b.signs){
                    if(sign.kind==255)continue;
                    var rel=new Vector2(sign.at.x,sign.at.z)-mid;
                    float outD=Mathf.Abs(Vector2.Dot(rel,g.n)),d=outD+Mathf.Abs(Vector2.Dot(rel,g.t));
                    if(outD<6&&d<best){kind=sign.kind;best=d;}
                }
                if(kind<0){kind=(turn+i*3)%7+1;if(kind==last)kind=kind%7+1;}
                last=kind;
                int seed=(int)(Valley.Hash01(Mathf.RoundToInt((mid.x+b.origin.x)/3),Mathf.RoundToInt((mid.y-b.origin.y)/3))*16)&15;
                int half=Mathf.Clamp(Mathf.RoundToInt((g.b-g.a)*5),8,255);
                var code=new Vector2((kind*16+seed+.5f)/256f,(half+.5f)/256f);
                float centreAt=(g.a+g.b)*.5f,floor=g.low-.25f;
                if(FrontSite22.Reading)try{FrontRoom22(built,g,kind,seed,shift);}catch(System.Exception e){FrontSite22.Fail(e);}
                foreach(var p in g.panes){
                    for(int k=0;k<p.tris;k++)tag[p.from/3+k]=(byte)(1+Shops12Book.Glass);
                    for(int k=0;k<p.tris*3;k++){
                        var v=vertex[(int)index[p.from+k]];
                        var at=v.position+shift;
                        v.at=code;v.uv=new Vector2(at.x*g.t.x+at.z*g.t.y-centreAt,at.y-floor);
                        vertex[(int)index[p.from+k]]=v;
                    }
                    built.shops12Rooms++;
                }
            }
            built.shops12Panes+=panes.Count;
            // What used to stand flat in the window: anything lying a few centimetres in front of a pane, facing its way.
            foreach(var run in shops12Runs){
                string slot=set.slots[built.slots[run.sub]];
                if(run.building!=building||slot!="paint"&&slot!="lit_glass"&&slot!="glass"&&slot!="wood")continue;
                for(int t=run.from;t+2<run.from+run.count;t+=3){
                    if(tag[t/3]!=0)continue;
                    var q0=vertex[(int)index[t]].position+shift;
                    foreach(var p in panes){
                        float off=q0.x*p.n.x+q0.z*p.n.y-p.o;
                        if(off<.0035f||off>.048f||q0.y<p.low-.02f||q0.y>p.high+.02f)continue;
                        bool inside=true;
                        for(int i=0;i<3&&inside;i++){
                            var q=vertex[(int)index[t+i]].position+shift;
                            float s=q.x*p.t.x+q.z*p.t.y,d=q.x*p.n.x+q.z*p.n.y-p.o;
                            inside=Mathf.Abs(d-off)<.004f&&s>p.a-.02f&&s<p.b+.02f&&q.y>p.low-.02f&&q.y<p.high+.02f;
                        }
                        if(!inside)continue;
                        tag[t/3]=250;built.shops12Gone++;break;
                    }
                }
            }
        }
        void Shops12AddBox(List<FabricVertex> verts,List<uint> into,int baseVertex,Vector2Int cell,Vector3 at,Vector2 along,Vector3 half,int colour){
            var u=new Vector3(along.x,0,along.y);var o=new Vector3(along.y,0,-along.x);var up=Vector3.up;
            void Face(Vector3 n,Vector3 a,Vector3 b,float na,float ha,float hb){
                uint from=(uint)(baseVertex+verts.Count);
                var c=at+n*na;
                for(int i=0;i<4;i++){
                    var p=c+a*(i==1||i==2?ha:-ha)+b*(i>=2?hb:-hb);
                    var v=FabricVertex.Make(p,(sbyte)Mathf.RoundToInt(n.x*127),(sbyte)Mathf.RoundToInt(n.y*127),(sbyte)Mathf.RoundToInt(n.z*127),colour,new Vector2(i==1||i==2?ha*2:0,i>=2?hb*2:0));
                    verts.Add(v);
                }
                bool flip=Vector3.Dot(Vector3.Cross(a*ha*2,b*hb*2),n)<0;     // clockwise seen from n
                into.Add(from);into.Add(from+(flip?2u:1u));into.Add(from+(flip?1u:2u));
                into.Add(from);into.Add(from+(flip?3u:2u));into.Add(from+(flip?2u:3u));
            }
            Face(o,u,up,half.z,half.x,half.y);Face(-o,u,up,half.z,half.x,half.y);
            Face(u,o,up,half.x,half.z,half.y);Face(-u,o,up,half.x,half.z,half.y);
            Face(up,u,o,half.y,half.x,half.z);Face(-up,u,o,half.y,half.x,half.z);
        }
        // New index order: what stayed, sub-mesh by sub-mesh, then one sub-mesh for each new material.
        void Shops12Split(FabricBuilt built,byte[] tag,List<FabricVertex> extra,List<uint> paint,List<uint> metal,List<uint> fronts128Glass){
            var index=built.indices;
            int subs=built.slots.Length;
            var moved=new List<uint>[Shops12Book.Slots];
            var keep=new List<uint>[subs];
            var slots=new List<int>(built.slots);
            for(int s=0,at=0;s<subs;s++){
                var list=keep[s]=new List<uint>(built.counts[s]);
                for(int t=at;t+2<at+built.counts[s];t+=3){
                    int code=tag[t/3];
                    if(code==250)continue;
                    var into=code==0?list:moved[code-1]??=new List<uint>();
                    into.Add(index[t]);into.Add(index[t+1]);into.Add(index[t+2]);
                }
                at+=built.counts[s];
            }
            var all=new List<List<uint>>(keep);
            void Extra(List<uint> add,string name){
                if(add.Count==0)return;
                for(int s=0;s<subs;s++)if(set.slots[slots[s]]==name){all[s].AddRange(add);return;}
                int slot=Array.IndexOf(set.slots,name);
                if(slot>=0){slots.Add(slot);all.Add(add);}
            }
            Extra(paint,"paint");Extra(metal,"metal");
            if(fronts128Glass.Count!=0){
                // Swap the page's paint in place so the displays share its draw.
                for(int k=0;k<slots.Count;k++)if(set.slots[slots[k]]=="paint")slots[k]=Shops12Book.First+Shops12Book.Fronts129Paint;
                moved[Shops12Book.Fronts128Glass]=fronts128Glass;
            }
            for(int k=0;k<Shops12Book.Slots;k++)if(moved[k]!=null){slots.Add(Shops12Book.First+k);all.Add(moved[k]);}
            int total=0;
            foreach(var list in all)total+=list.Count;
            var indices=new NativeArray<uint>(total,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            var counts=new int[all.Count];
            for(int s=0,at=0;s<all.Count;s++){
                counts[s]=all[s].Count;
                for(int i=0;i<all[s].Count;i++)indices[at++]=all[s][i];
            }
            built.indices.Dispose();built.indices=indices;built.indexCount=total;
            built.slots=slots.ToArray();built.counts=counts;
            if(extra.Count>0){
                var verts=new NativeArray<FabricVertex>(built.vertexCount+extra.Count,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
                NativeArray<FabricVertex>.Copy(built.vertices,verts,built.vertexCount);
                for(int i=0;i<extra.Count;i++)verts[built.vertexCount+i]=extra[i];
                built.vertices.Dispose();built.vertices=verts;built.vertexCount=verts.Length;
            }
        }
    }
}
