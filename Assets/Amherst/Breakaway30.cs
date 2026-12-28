using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Kind=Amherst.KerbsideKit.Kind;

// Street lamps, sign posts, parking meters and hydrants give way. A vehicle at about 20 km/h or more breaks them off
// before the physics step, so the solver never sees the hit: the vehicle keeps its course, loses a little speed and does
// not jump. Slower, the post stands and stops it as before. Utility poles, signal masts and trees are not touched.
namespace Amherst
{
    // A lamp post cut out of the drawn town, ready to be a thing of its own. Vertices are relative to the foot.
    internal sealed class Post30{
        public Vector2 map;
        public Vector3 foot,head;
        public float height,radius;
        public int kind;                       // 0 lantern, 1 bracket, 2 road arm
        public Vector3[] points,normals;
        public Vector2[] uv;
        public GameObject body;
        public bool held;                      // carries signal heads or walk signs: a mast, it stays solid and drawn
    }

    internal static class Lamps30{
        static int Colour(Vector2 uv)=>Mathf.RoundToInt(uv.x*256-.5f)+256*Mathf.RoundToInt(uv.y*128-.5f);
        static int Rgb(int r,int g,int b)=>r+32*g+1024*b;
        // The colours of the modelled lamp heads and of their dark posts in world.bin.
        static readonly int Lantern=Rgb(27,27,24),BracketA=Rgb(25,24,21),BracketB=Rgb(26,25,21),Arm=Rgb(25,25,23);
        static readonly int Iron=Rgb(5,5,5),Green=Rgb(4,6,6);
        // What hangs on a lantern's post outside its column: banner red, gold hem, banner blue and the iron of its rods.
        static readonly int Red=Rgb(14,7,8),Gold=Rgb(25,22,17),Blue=Rgb(5,10,12);
        static bool Banner(int c)=>c==Red||c==Gold||c==Blue||c==Iron;

        internal const int Acorn=3;
        static readonly int Cast=Rgb(4,6,7),Cap=Rgb(5,6,7);

        // The six Common eggs in map34 are not the downtown lamp_path model.
        // A hexagonal stem runs 4.4 m from its buried foot to the glass center.
        // Verify the complete 12 + 80 + 12 faces before removing any triangles.
        static void CutAcorns(List<int> index,Vector3[] v,Vector2[] uv,List<Post30> posts){
            List<Shaft> candidates=null;
            for(int i=0;i<index.Count;i+=3){
                if(Colour(uv[index[i]])!=Cast)continue;
                var a=v[index[i]];var b=v[index[i+1]];var c=v[index[i+2]];
                float low=Mathf.Min(a.y,Mathf.Min(b.y,c.y)),high=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                if(Mathf.Abs(high-low-4.4f)>.003f)continue;
                var lo=new Vector2(Mathf.Min(a.x,Mathf.Min(b.x,c.x)),Mathf.Min(a.z,Mathf.Min(b.z,c.z)));
                var hi=new Vector2(Mathf.Max(a.x,Mathf.Max(b.x,c.x)),Mathf.Max(a.z,Mathf.Max(b.z,c.z)));
                if((hi-lo).sqrMagnitude>.15f*.15f)continue;
                candidates??=new List<Shaft>();
                int k=0;
                while(k<candidates.Count&&(candidates[k].at-lo).sqrMagnitude>.25f*.25f)k++;
                if(k==candidates.Count)candidates.Add(new Shaft{at=lo,lo=lo,hi=hi,y0=low});
                else{
                    var shaft=candidates[k];
                    shaft.lo=Vector2.Min(shaft.lo,lo);shaft.hi=Vector2.Max(shaft.hi,hi);
                    candidates[k]=shaft;
                }
            }
            if(candidates==null)return;
            var faces=new List<int>(104);
            foreach(var shaft in candidates){
                var width=shaft.hi-shaft.lo;
                if(Mathf.Abs(width.x-.1888f)>.003f||Mathf.Abs(width.y-.218f)>.003f)continue;
                var center=(shaft.hi+shaft.lo)*.5f;
                var foot=new Vector3(center.x,shaft.y0,center.y);
                bool Inside(Vector3 point){
                    var d=point-foot;
                    return d.y>=-.003f&&d.y<=5.113f&&d.x*d.x+d.z*d.z<=.402f*.402f;
                }
                int glass=0,metal=0,cap=0;
                faces.Clear();
                for(int i=0;i<index.Count;i+=3){
                    if(!Inside(v[index[i]])||!Inside(v[index[i+1]])||!Inside(v[index[i+2]]))continue;
                    int color=Colour(uv[index[i]]);
                    int r=color&31,g=(color>>5)&31,b=color>>10;
                    if(color==Cast)metal++;
                    else if(color==Cap)cap++;
                    else if(r>=27&&g>=24&&g<=27&&b>=17&&b<=19&&v[index[i]].y-foot.y>=3.887f)glass++;
                    else continue;
                    faces.Add(i);
                }
                if(glass!=80||metal!=12||cap!=12)continue;
                int keep=0,next=0;
                for(int i=0;i<index.Count;i+=3){
                    if(next<faces.Count&&faces[next]==i){next++;continue;}
                    index[keep++]=index[i];index[keep++]=index[i+1];index[keep++]=index[i+2];
                }
                index.RemoveRange(keep,index.Count-keep);
                posts.Add(new Post30{kind=Acorn,foot=foot,map=new Vector2(center.x,-center.y),
                    height=5.11f,radius=.109f,head=foot+Vector3.up*4.4f});
            }
        }

        struct Head{public Vector3 at;public int kind;}
        struct Shaft{public Vector2 at,lo,hi;public float y0,y1;}

        // Worker thread. Finds the lamp posts of a tile and takes their triangles out of the plain layer.
        internal static List<Post30> Cut(Neighborhood.SurfaceBuffers s,Streets roads,Vector2Int cell){
            if(s==null||s.groups==null||s.normals==null||s.groupCount<1)return null;
            var index=s.groups[0];var v=s.vertices;var uv=s.uv;
            bool hasCast=false;
            List<Head> heads=null;
            for(int i=0;i+2<index.Count;i+=3){
                int c=Colour(uv[index[i]]);
                hasCast |= c==Cast;
                int kind=c==Lantern?0:c==BracketA||c==BracketB?1:c==Arm?2:-1;
                if(kind<0)continue;
                var at=(v[index[i]]+v[index[i+1]]+v[index[i+2]])/3;
                heads??=new List<Head>();
                bool known=false;
                foreach(var h in heads)if((h.at-at).sqrMagnitude<.8f*.8f){known=true;break;}
                if(!known)heads.Add(new Head{at=at,kind=kind});
            }
            if(!hasCast&&heads==null)return null;
            var posts=new List<Post30>();
            int whole=index.Count;
            if(hasCast)CutAcorns(index,v,uv,posts);
            s.cut+=whole-index.Count;
            int first=posts.Count;
            if(heads==null)return first==0?null:posts;
            var shafts=new List<Shaft>();
            for(int i=0;i+2<index.Count;i+=3){
                int c=Colour(uv[index[i]]);
                if(c!=Iron&&c!=Green)continue;
                Vector3 a=v[index[i]],b=v[index[i+1]],d=v[index[i+2]];
                float y0=Mathf.Min(a.y,Mathf.Min(b.y,d.y)),y1=Mathf.Max(a.y,Mathf.Max(b.y,d.y));
                if(y1-y0<1.5f)continue;
                var lo=new Vector2(Mathf.Min(a.x,Mathf.Min(b.x,d.x)),Mathf.Min(a.z,Mathf.Min(b.z,d.z)));
                var hi=new Vector2(Mathf.Max(a.x,Mathf.Max(b.x,d.x)),Mathf.Max(a.z,Mathf.Max(b.z,d.z)));
                if(hi.x-lo.x>.45f||hi.y-lo.y>.45f)continue;
                var mid=(lo+hi)*.5f;
                int k=0;
                while(k<shafts.Count&&(shafts[k].at-mid).sqrMagnitude>.35f*.35f)k++;
                if(k==shafts.Count){shafts.Add(new Shaft{at=mid,lo=lo,hi=hi,y0=y0,y1=y1});continue;}
                var g=shafts[k];
                g.lo=Vector2.Min(g.lo,lo);g.hi=Vector2.Max(g.hi,hi);g.y0=Mathf.Min(g.y0,y0);g.y1=Mathf.Max(g.y1,y1);
                shafts[k]=g;
            }
            var taken=new List<(Vector2 axis,Vector3 head,float y0)>();
            foreach(var h in heads){
                int best=-1;float near=4.2f*4.2f;
                var at=new Vector2(h.at.x,h.at.z);
                for(int k=0;k<shafts.Count;k++){
                    var g=shafts[k];
                    float wide=Mathf.Max(g.hi.x-g.lo.x,g.hi.y-g.lo.y),d=((g.lo+g.hi)*.5f-at).sqrMagnitude;
                    if(d>=near||wide>.6f||wide<.08f||g.y1<h.at.y-2||g.y1>h.at.y+1.8f||g.y1-g.y0<2.2f)continue;
                    best=k;near=d;
                }
                if(best<0)continue;
                var s0=shafts[best];
                var axis=(s0.lo+s0.hi)*.5f;
                bool twice=false;
                foreach(var t in taken)if((t.axis-axis).sqrMagnitude<.8f*.8f){twice=true;break;}
                if(twice)continue;
                taken.Add((axis,h.at,s0.y0));
                posts.Add(new Post30{map=new Vector2(axis.x,-axis.y),head=h.at,kind=h.kind,
                    radius=Mathf.Clamp(Mathf.Max(s0.hi.x-s0.lo.x,s0.hi.y-s0.lo.y)*.5f,.06f,.2f)});
            }
            if(posts.Count==first)return first==0?null:posts;
            Hold(posts,roads,cell);
            // One pass over the layer: a triangle belongs to the first post that has all its corners.
            var mine=new List<int>[taken.Count];
            for(int p=0;p<taken.Count;p++)mine[p]=new List<int>(1200);
            int keep=0;
            for(int i=0;i+2<index.Count;i+=3){
                int a=index[i],b=index[i+1],c=index[i+2],owner=-1;
                for(int p=0;p<taken.Count&&owner<0;p++){
                    var t=taken[p];
                    if(Mathf.Abs(v[a].x-t.axis.x)>5||Mathf.Abs(v[a].z-t.axis.y)>5)continue;
                    int kind=posts[first+p].kind;
                    float arm=kind==2?.75f:.6f;          // the road arm's head box is .62 m from the arm's line
                    if(Column(v[a],t)&&Column(v[b],t)&&Column(v[c],t)||Reach(v[a],t,arm)&&Reach(v[b],t,arm)&&Reach(v[c],t,arm)||
                       kind==0&&Banner(Colour(uv[a]))&&Flag(v[a],t)&&Flag(v[b],t)&&Flag(v[c],t))owner=p;
                }
                if(owner>=0){mine[owner].Add(a);mine[owner].Add(b);mine[owner].Add(c);}
                if(owner<0||posts[first+owner].held){index[keep++]=a;index[keep++]=b;index[keep++]=c;}
            }
            s.cut+=index.Count-keep;index.RemoveRange(keep,index.Count-keep);
            for(int p=taken.Count-1;p>=0;p--){
                var post=posts[first+p];var list=mine[p];
                if(list.Count==0){posts.RemoveAt(first+p);continue;}
                float low=float.MaxValue,high=float.MinValue;
                foreach(int j in list){low=Mathf.Min(low,v[j].y);high=Mathf.Max(high,v[j].y);}
                post.foot=new Vector3(taken[p].axis.x,low,taken[p].axis.y);
                post.height=high-low;
                if(post.held)continue;
                post.points=new Vector3[list.Count];post.normals=new Vector3[list.Count];post.uv=new Vector2[list.Count];
                for(int k=0;k<list.Count;k++){
                    int j=list[k];
                    post.points[k]=v[j]-post.foot;post.normals[k]=s.normals[j];post.uv[k]=uv[j];
                }
            }
            return posts;
        }
        // The post itself with its base and collars.
        static bool Column(Vector3 p,(Vector2 axis,Vector3 head,float y0) t){
            float x=p.x-t.axis.x,z=p.z-t.axis.y;
            return x*x+z*z<.48f*.48f&&p.y>t.y0-.8f&&p.y<t.head.y+1.6f;
        }
        // The arm and the head that hang out from its top.
        static bool Reach(Vector3 p,(Vector2 axis,Vector3 head,float y0) t,float reach){
            if(p.y<t.head.y-1.5f||p.y>t.head.y+1.6f)return false;
            var to=new Vector2(t.head.x,t.head.z)-t.axis;
            var d=new Vector2(p.x,p.z)-t.axis;
            float u=to.sqrMagnitude>1e-4f?Mathf.Clamp01(Vector2.Dot(d,to)/to.sqrMagnitude):0;
            return (d-to*u).sqrMagnitude<reach*reach;
        }
        // A banner and its rods stand out to .77 m from a lantern's post, below the lantern.
        static bool Flag(Vector3 p,(Vector2 axis,Vector3 head,float y0) t){
            float x=p.x-t.axis.x,z=p.z-t.axis.y;
            return x*x+z*z<.85f*.85f&&p.y>t.y0+1&&p.y<t.head.y+1.6f;
        }
        // The downtown crossing's bracket lamps are its signal poles: RoadFurniture hangs heads and walk signs on them.
        static void Hold(List<Post30> posts,Streets roads,Vector2Int cell){
            if(roads==null)return;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var area=roads.Get(cell+new Vector2Int(x,y));
                if(area==null)continue;
                foreach(var bar in area.bars)if(bar.kind==3&&bar.companion is Vector2 other){
                    Near(posts,bar.point+bar.forward*bar.span+new Vector2(-bar.forward.y,bar.forward.x)*bar.reach);
                    Near(posts,other);
                }
                foreach(var station in area.buttons)if(station.share)Near(posts,station.pos);
            }
        }
        static void Near(List<Post30> posts,Vector2 at){
            foreach(var p in posts)if(p.kind!=Acorn&&(p.map-at).sqrMagnitude<.6f*.6f)p.held=true;
        }
    }

    public sealed partial class Neighborhood{
        Solid8World Broken30=>host?host.solid8:null;   // no host yet while a save is being loaded
        // A block is attached: its lamp posts stand as objects of their own, unless they lie broken somewhere.
        void Posts30Stand(Block b){
            var posts=b.tile.posts30;
            if(posts==null)return;
            foreach(var p in posts){
                if(p.held||p.body||Broken30!=null&&Broken30.broken.Contains(Homecoming.Key30(p.map,Solid8Source.Pole)))continue;
                if(p.kind==Lamps30.Acorn){
                    p.body=Props32Town.Stand(b.root.transform,p.foot);
                    continue;
                }
                var mesh=new Mesh{name="Lamp post",indexFormat=p.points.Length>65000?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=p.points;mesh.normals=p.normals;mesh.uv=p.uv;
                var index=new int[p.points.Length];
                for(int i=0;i<index.Length;i++)index[i]=i;
                mesh.triangles=index;
                mesh.RecalculateTangents();
                p.body=Make(b.root.transform,"Lamp post",mesh,fronts[0]);
                p.body.transform.position=p.foot;
                p.body.AddComponent<Mesh30Owner>().mesh=mesh;
            }
        }
        // Lamp posts of a tile for those who only need to know where they are.
        internal List<Post30> Posts30At(Vector2Int cell)=>active.TryGetValue(cell,out var b)&&b.tile!=null?b.tile.posts30:null;
        internal bool Resident30(Vector2Int cell)=>active.ContainsKey(cell);

        // Keep removed map obstacles with their block so unloading also frees them.
        static void Footings30(Block b,Homecoming.Gone30 g,bool stand){
            var houses=b.tile.houses;
            if(stand){
                var hidden=b.footings30;
                if(hidden==null)return;
                for(int i=hidden.Count-1;i>=0;i--)if(hidden[i].key==g.key){
                    houses.Add(hidden[i].shape);hidden.RemoveAt(i);
                }
                return;
            }
            for(int i=houses.Count-1;i>=0;i--){
                var f=houses[i];
                if(f.half.x>=.6f||f.half.y>=.6f||(f.center-g.map).sqrMagnitude>=.25f)continue;
                (b.footings30??=new()).Add((g.key,f));houses.RemoveAt(i);
            }
        }
        // A guest can still have the whole block when the host repairs it.
        internal void Show30(Homecoming.Gone30 g,bool stand){
            if(g.source==Solid8Source.Pole&&(stand||!g.body))Lot30Redraw(Lots10.At(g.map));
            if(!active.TryGetValue(g.cell,out var b)||b.tile==null)return;
            Footings30(b,g,stand);
            if(g.source==Solid8Source.Pole){
                if(!stand&&g.body)return; // The live fall already removed the lamp.
                if(stand)Posts30Stand(b);
                else if(b.tile.posts30!=null)foreach(var p in b.tile.posts30)
                    if(p.body&&Homecoming.Key30(p.map,g.source)==g.key){Destroy(p.body);p.body=null;}
                NightBlockAttached(b);
                if(nightRig!=null)nightRig.snap=true;
            }else if(g.source==Solid8Source.Post){
                if(b.solid18!=null)for(int id=-1;id>=-2;id--){
                    if(!b.solid18.TryGetValue(id,out var part))continue;
                    for(int i=0;i<part.Made;i++)
                        if(Sign30Key(b.elements[id][i].GetPosition())==g.key)part[i].SetActive(stand);
                }
                var root=b.root.transform;
                for(int i=0;i<root.childCount;i++){
                    var t=root.GetChild(i);
                    if(t.name=="Road control"&&Sign30Key(t.position)==g.key)t.gameObject.SetActive(stand);
                }
            }else host.kerbside?.field.Show30(g.cell,g.key,stand);
        }

        // ---- parking lot poles: part of the lot tile's one mesh
        internal bool Lot30Hide(int id,out Mesh mesh,out Material material,out Vector3 foot,out float height){
            mesh=null;material=lots10Surface;foot=default;height=8.6f;
            var lots=Lots10Data();
            if(lots==null||lots10Surface==null||id<0||id>=lots.records.Count)return false;
            var r=lots.records[id];
            if(r.kind!=Lots10.Kind.Pole)return false;
            var kit=new Lots10Mesh{data=Data};
            kit.Pole(r.p,Lots10.U(r.a));
            foot=Data.World(r.p);
            for(int i=0;i<kit.v.Count;i++)kit.v[i]-=foot;
            mesh=kit.Take("Lot pole");
            Lot30Redraw(Lots10.At(r.p));
            return mesh!=null;
        }
#if AMHERST_TESTS
        internal Lots10 Lot30Records()=>Lots10Data();
#endif
        // The tile's poles again, without the broken ones.
        internal void Lot30Redraw(Vector2Int key){
            var lots=Lots10Data();
            if(lots==null||!lots.built.TryGetValue(key,out var tile)||!tile.root||!lots.tiles.TryGetValue(key,out var list))return;
            var filter=tile.root.transform.Find("Poles");
            var shown=filter?filter.GetComponentInChildren<MeshFilter>(true):null;
            var kit=new Lots10Mesh{data=Data};
            foreach(int id in list){
                var r=lots.records[id];
                if(r.kind==Lots10.Kind.Pole&&!Lot30Broken(r.p))kit.Pole(r.p,Lots10.U(r.a));
            }
            var next=kit.Take("Lots10 poles");
            var old=tile.poles;
            tile.poles=next;
            if(shown)shown.sharedMesh=next;
            else if(next)Lots10RaisePoles(tile);
            if(old)Destroy(old);
        }
        bool Lot30Broken(Vector2 p)=>Broken30!=null&&Broken30.broken.Contains(Homecoming.Key30(p,Solid8Source.Pole));
    }

    // A mesh made for one object goes with it.
    sealed class Mesh30Owner:MonoBehaviour{
        public Mesh mesh;
        void OnDestroy(){if(mesh)Destroy(mesh);}
    }

    public sealed partial class Homecoming
    {
        internal const byte Give30None=0,Give30Lamp=1,Give30Hydrant=2,Give30Sign=3,Give30Meter=4;
        internal const float Give30Strength=1e9f;          // no contact impulse ever fells one: only Break30Step does
        internal const float Give30Speed=5.4f;             // m/s, about 20 km/h
        const float Give30Away=400,Give30Hours=24;
        const int Give30Lying=24,Give30Fountains=4;
        static readonly float[] Give30Mass={0,90,60,14,22};

        // Round once at the same centimetre precision as messages 39 and 42.
        internal static long Key30(Vector2 c,Solid8Source source)=>
            ((long)Math.Round(c.x*100)<<32)^(uint)(int)Math.Round(c.y*100)^((long)source<<56)^(1L<<55);

        internal sealed class Gone30{
            public Vector2 map;
            public long key;
            public Vector2Int cell;
            public byte give;
            public Solid8Source source;
            public Vector3 foot;
            public GameObject body,stump;
            internal BoxCollider crossing58;
            public float away,lying,waterUntil;
        }
        internal readonly List<Gone30> gone30=new List<Gone30>(64);
        readonly Solid8Shape[] give30Found=new Solid8Shape[96];
        readonly List<Collider> give30Vehicles=new List<Collider>(64);
        float give30Tick,give30Hour=-1;
        internal int broke30,flights30;
        float breakaway30Npc=-1;          // what the last traffic car or police car that paid was left with, m/s
        Material give30Iron;
        AudioClip give30Clang,give30Hiss;
        AudioSource give30Voice;

        sealed class Fountain30{
            public GameObject root;public ParticleSystem water;public AudioSource hiss;public float left;public Vector2 map;
        }
        Fountain30[] fountains30;
        readonly Collider[] give30Near=new Collider[24];

        static float Post30WaterLeft(Gone30 g)=>Mathf.Clamp(g.waterUntil-Valley.Time,0,60);
        // Release just the local collider while waiting for confirmation, so a
        // high speed hit never catches a rigid post for one network round trip.
        readonly Dictionary<long,(Solid8Shape shape,double until)> post30Pending=new();
        readonly List<long> post30Expired=new();
        bool Post30Claim(Solid8Shape s,Vector2 velocity){
            if(post30Pending.ContainsKey(s.Key))return false;
            post30Pending[s.Key]=(s,Coop16Now+2);
            if(s.slot>=0)solid8Pool[Solid8Kind(s)][s.slot].t.gameObject.SetActive(false);
            var w=Coop16Begin16(C16Broke30);
            w.Fixed32(s.c.x,100);w.Fixed32(s.c.y,100);w.U16((int)s.source|(s.give<<8));
            w.Fixed16(velocity.x,100);w.Fixed16(velocity.y,100);Coop16Send(w);
            return true;
        }
        void Post30Timeout(bool clear=false){
            if(post30Pending.Count==0)return;
            post30Expired.Clear();
            foreach(var pair in post30Pending){
                if(!clear&&coop16Client&&Coop16Now<pair.Value.until)continue;
                var s=pair.Value.shape;
                if(!s.dead&&s.slot>=0){
                    var slot=solid8Pool[Solid8Kind(s)][s.slot];
                    if(slot.shape==s)slot.t.gameObject.SetActive(true);
                }
                post30Expired.Add(pair.Key);
            }
            foreach(long key in post30Expired)post30Pending.Remove(key);
        }
        void Coop29ApplyPost(in Coop29Item t,bool add){
            if(solid8==null)return;
            var map=Coop29At(t);var source=(Solid8Source)(t.data&255);
            long key=Key30(map,source);
            post30Pending.Remove(key);
            if(!add){
                for(int i=gone30.Count-1;i>=0;i--)if(gone30[i].key==key){Stand30(i);break;}
                return;
            }
            if(solid8.broken.Contains(key))return;
            byte give=(byte)(t.data>>8);
            float water=give!=Give30Hydrant?0:t.lift>0?60:Mathf.Min(60,-t.lift);
            var s=Coop29Breakable(map,(int)source);
            if(s!=null&&s.give==give&&s.Key==key){
                var v=new Vector2(Mathf.Sin(t.yaw),Mathf.Cos(t.yaw))*Mathf.Max(0,t.lift);
                Break30(s.c,source,s,v,false,water);
                return;
            }
            // An unloaded cell consults broken when its geometry is gathered.
            solid8.broken.Add(key);
            var cell=WorldData.Cell(map);
            var g=new Gone30{map=map,key=key,cell=cell,source=source,give=give,foot=data.World(map),waterUntil=Valley.Time+water};
            gone30.Add(g);
            town.Show30(g,false);
            if(water>0&&(map-player).sqrMagnitude<150*150)Fountain30Start(map,g.foot,water);
        }

        // ------------------------------------------------------------ what hits
        internal void Break30Step(){
            if(!ready||solid8==null||town==null)return;
            if(!coop16ServerOn&&motoring&&!walking){
                var f=Collide16Flat(chassis.rotation,WorldData.Direction(heading));
                var v=SolidMap(chassis.linearVelocity);
                // Only a slow return trip can put the tires on a settled lamp.
                foreach(var post in gone30){
                    var crossing=post.crossing58;
                    if(!crossing)continue;
                    bool near=v.sqrMagnitude<Give30Speed*Give30Speed&&(post.map-player).sqrMagnitude<30*30;
                    if(crossing.enabled!=near)crossing.enabled=near;
                }
                if(v.sqrMagnitude>Give30Speed*Give30Speed){
                    var at=SolidMap(chassis.position)+f*shellShift;
                    float dv=Break30Sweep(at,chassis.position.y,f,v,shellLength*.5f,shellWidth*.5f,chassis.mass,true);
                    if(dv>0){
                        var flat=new Vector3(chassis.linearVelocity.x,0,chassis.linearVelocity.z);
                        var lost=flat.normalized*Mathf.Min(dv,flat.magnitude*.4f);
                        chassis.linearVelocity-=lost;
                        speed=Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward);
                        // Mild: the nose takes a small dent and sounds it.
                        if(lost.magnitude>.7f)Crash8Impact(chassis.position+chassis.rotation*new Vector3(0,.6f,shellShift+(speed<0?-1:1)*shellLength*.5f),
                            -lost.normalized,lost.magnitude,Wreck31Post);
                    }
                }
            }
            if(TriumphRiding&&triumphBike!=null&&triumphBike.Speed>Give30Speed){
                var b=triumphBike;
                var f=WorldData.Direction(b.Heading);var right=new Vector2(-f.y,f.x);
                var v=f*b.U+right*b.V;
                float dv=Break30Sweep(TriumphBikeMap,float.NaN,f,v,1.05f,.4f,320,true);
                if(dv>0){float keep=Mathf.Max(.6f,1-dv/b.Speed);b.U*=keep;b.V*=keep;}
            }
            for(int k=0;k<Crash8Slots;k++){
                var s=crash8Cars[k];
                if(s==null||!s.active||s.body.isKinematic||coop16Client)continue;
                var v=SolidMap(s.body.linearVelocity);
                if(v.sqrMagnitude<=Give30Speed*Give30Speed)continue;
                var map=SolidMap(s.body.position);
                float dv=Break30Sweep(map,s.body.position.y,Collide16Flat(s.body.rotation,Vector2.up),v,
                    Valley.CarLength[s.type%Valley.CarLength.Length]*.5f,Valley.CarWidth[s.type%Valley.CarWidth.Length]*.5f,s.body.mass,true);
                if(dv>0){var flat=new Vector3(s.body.linearVelocity.x,0,s.body.linearVelocity.z);s.body.linearVelocity-=flat.normalized*Mathf.Min(dv,flat.magnitude*.4f);}
            }
            // Traffic and police are the host's, but it only has shapes around its own player: a guest sweeps the copies
            // around itself and reports what they break. Their speed stays the host's.
            var here=walking?parked:player;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.crash8!=0||c.speed<=Give30Speed||(coop16On?Coop16Nearest2(c.lane):(c.lane-here).sqrMagnitude)>60*60)continue;
                float dv=Break30Sweep(c.lane,float.NaN,c.forward,c.forward*c.speed,BodyLength(c)*.5f,BodyWidth(c)*.5f,1500,true);
                if(dv>0)breakaway30Npc=c.speed=Mathf.Max(0,c.speed-dv);
            }
            for(int m=0;m<street13Cops.Length&&m<6;m++){
                var c=street13Cops[m];
                if(c==null||!c.on||collide16Slot[m]!=0||c.speed<=Give30Speed||(coop16On?Coop16Nearest2(c.map):(c.map-here).sqrMagnitude)>60*60)continue;
                float dv=Break30Sweep(c.map,float.NaN,c.forward,c.forward*c.speed,Collide16CopLength*.5f,Collide16CopWidth*.5f,1900,true);
                if(dv>0)breakaway30Npc=c.speed=Mathf.Max(0,c.speed-dv);
            }
        }
        // Everything that gives way between a vehicle and where it will be in two steps. Returns the speed it pays.
        float Break30Sweep(Vector2 at,float height,Vector2 forward,Vector2 velocity,float halfLong,float halfWide,float mass,bool tell){
            float pace=velocity.magnitude,ahead=pace*Step*2.5f+.15f;
            var way=velocity/pace;
            var mid=at+way*(ahead*.5f);
            int n=solid8.Query(mid,halfLong+halfWide+ahead,give30Found);
            float pay=0;
            for(int i=0;i<n;i++){
                var s=give30Found[i];
                if(s.give==Give30None||s.dead||!Solid8RectHit(s,mid,forward,halfLong+ahead*.5f,halfWide+.02f))continue;
                if(!float.IsNaN(height)&&(s.y1<height-.5f||s.y0>height+2))continue;
                if(!Break30(s.c,s.source,s,velocity,tell))continue;
                // The bolts shear. Transfer horizontal momentum to the loose post.
                float kg=Give30Mass[s.give];
                pay+=(pace-pay)*kg/(mass+kg);
            }
            return pay;
        }

        // ------------------------------------------------------------ giving way
        internal bool Break30(Vector2 map,Solid8Source source,Solid8Shape shape,Vector2 velocity,bool tell,float water=60){
            long key=Key30(map,source);
            if(solid8==null||solid8.broken.Contains(key))return false;
            if(tell&&coop16On)return Coop29Host?Coop29PostHit(map,(int)source|(shape.give<<8),velocity):Post30Claim(shape,velocity);
            solid8.broken.Add(key);
            byte give=shape.give;
            Mesh mesh=null,crown;Material material=null,leaves;Matrix4x4 pose=default;GameObject whole,made=null;
            var foot=data.World(shape.c);
            float height=shape.y1-shape.y0;
            if(source==Solid8Source.Pole){
                var posts=town.Posts30At(shape.cell);
                Post30 post=null;
                if(posts!=null)foreach(var p in posts)if((p.map-shape.c).sqrMagnitude<.01f){post=p;break;}
                if(post!=null){
                    made=post.body;post.body=null;foot=post.foot;height=post.height;
                    Dark30(post.head);
                }else if(town.Lot30Hide(shape.element,out mesh,out material,out foot,out height)){
                    Dark30(foot+Vector3.up*8.2f);
                }
            }else if(town.Solid8Hide(shape,out mesh,out material,out crown,out leaves,out pose,out whole)){
                var scale=new Vector3(pose.GetColumn(0).magnitude,pose.GetColumn(1).magnitude,pose.GetColumn(2).magnitude);
                made=new GameObject("Broken "+source);
                var part=new GameObject("Part");part.transform.SetParent(made.transform,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=part.AddComponent<MeshRenderer>().Unbounced();
                var all=new Material[mesh.subMeshCount];
                for(int i=0;i<all.Length;i++)all[i]=material;
                renderer.sharedMaterials=all;
                // The object stands at the foot, the mesh hangs where it was drawn.
                Vector3 centre=pose.GetColumn(3),up=pose.GetColumn(1);
                var bounds=mesh.bounds;
                foot=centre+up*bounds.min.y;
                height=bounds.size.y*scale.y;
                made.transform.position=foot;
                part.transform.SetPositionAndRotation(centre,Quaternion.LookRotation(pose.GetColumn(2),pose.GetColumn(1)));
                part.transform.localScale=scale;
                town.Solid8Plates(shape,made.transform);
            }
            if(mesh!=null&&source==Solid8Source.Pole&&made==null){
                made=new GameObject("Broken lot pole");made.transform.position=foot;
                made.AddComponent<MeshFilter>().sharedMesh=mesh;
                made.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=material;
                made.AddComponent<Mesh30Owner>().mesh=mesh;
            }
            var gone=new Gone30{map=shape.c,key=key,cell=shape.cell,give=give,source=source,foot=foot,body=made};
            gone30.Add(gone);
            town.Show30(gone,false);
            solid8BrokenAt.Add(shape.c);
            solid8.Kill(shape);
            if(shape.slot>=0){
                int kind=Solid8Kind(shape);
                if(shape.slot<solid8Pool[kind].Count&&solid8Pool[kind][shape.slot].shape==shape)Solid8Release(solid8Pool[kind][shape.slot],kind);
            }
            if(solid8.cells.TryGetValue(shape.cell,out var cell)){   // the cell need not be gathered again for this
                cell.parts=town.Solid8Parts(shape.cell);
            }
            broke30++;
            if(made!=null&&velocity.sqrMagnitude==0){
                // A snapshot of an old break has no fall or new impact.
                Destroy(made);gone.body=null;
            }else if(made!=null){
                made.transform.SetParent(solid8Root,true);
                Fall30(made,gone,height,velocity);
            }
            Stump30(gone,shape.r);
            if(velocity.sqrMagnitude>0)Sound30(foot+Vector3.up*.7f,give);
            if(give==Give30Hydrant&&water>0){
                gone.waterUntil=Valley.Time+water;
                Fountain30Start(shape.c,foot,water);
            }
            Lie30Cap();
            return true;
        }
        // The real Rigidbody: it tips over from its foot the way the vehicle went. A hydrant flies aside.
        void Fall30(GameObject go,Gone30 gone,float height,Vector2 velocity){
            foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=Solid8DebrisLayer;
            var box=go.AddComponent<BoxCollider>();
            float wide=gone.give==Give30Hydrant?.34f:gone.give==Give30Lamp?.22f:gone.give==Give30Meter?.18f:.1f;
            // Raised pavements are drawn, not solid: thicker by twice their height, a post comes to rest on top of one.
            if(gone.give==Give30Lamp)wide+=2*town.WalkLift(gone.map);             // a meter that thick would not tip
            box.center=new Vector3(0,height*.5f,0);box.size=new Vector3(wide,Mathf.Max(.2f,height-.04f),wide);
            var body=go.AddComponent<Rigidbody>();
            body.mass=Give30Mass[gone.give];
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.maxDepenetrationVelocity=2;
            body.angularDamping=.3f;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;   // a thin post's top end strikes the road at 13 m/s
            // No vehicle is thrown by what it has just broken off.
            Vehicles30();
            foreach(var other in give30Vehicles)if(other)Physics.IgnoreCollision(box,other,true);
            var way=new Vector3(velocity.x,0,-velocity.y);
            float pace=way.magnitude;
            way=pace>.1f?way/pace:Vector3.forward;
            if(gone.give==Give30Hydrant){
                var side=Vector3.Cross(Vector3.up,way)*(Valley.Hash01(gone.map.x,gone.map.y)<.5f?-1:1);
                body.linearVelocity=way*Mathf.Min(6,pace*.35f)+side*3.5f+Vector3.up*3.5f;
                body.angularVelocity=Vector3.Cross(Vector3.up,way)*5+Vector3.up*2;
            }else{
                var spin=Vector3.Cross(Vector3.up,way)*Mathf.Clamp(.6f+pace*.07f,.8f,2.2f);
                body.angularVelocity=spin;
                body.linearVelocity=Vector3.Cross(spin,body.worldCenterOfMass-go.transform.position);
            }
        }
        void Vehicles30(){
            give30Vehicles.Clear();
            if(chassis)chassis.GetComponentsInChildren(true,give30Vehicles);
            var more=new List<Collider>(8);
            for(int k=0;k<Crash8Slots;k++)if(crash8Cars[k]!=null&&crash8Cars[k].go){crash8Cars[k].go.GetComponentsInChildren(true,more);give30Vehicles.AddRange(more);}
        }
        // What stays in the ground: a stub of the post, or the hydrant's flange with its bolts.
        void Stump30(Gone30 gone,float radius){
            if(Valley.Headless)return;
            if(!give30Iron){give30Iron=Valley.NewMaterial("Lit");give30Iron.SetColor("_BaseColor",new Color(.09f,.09f,.09f));give30Iron.SetFloat("_Smoothness",.3f);}
            var root=new GameObject("Stump");root.transform.SetParent(solid8Root,false);root.transform.position=gone.foot;
            void Peg(Vector3 at,float wide,float tall){
                var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                // Destroy runs after physics. The sheared bolts must never catch a wheel.
                var collider=go.GetComponent<Collider>();
                collider.enabled=false;
                Destroy(collider);
                go.transform.SetParent(root.transform,false);
                go.transform.localPosition=at+Vector3.up*(tall*.5f);
                go.transform.localScale=new Vector3(wide,tall*.5f,wide);
                go.GetComponent<MeshRenderer>().sharedMaterial=give30Iron;
            }
            float r=gone.give==Give30Hydrant?.16f:Mathf.Clamp(radius,.04f,.2f);
            Peg(Vector3.zero,r*2.6f,.05f);
            if(gone.give!=Give30Hydrant)Peg(Vector3.zero,r*1.7f,.14f);
            for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f+.4f;Peg(new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r),.035f,.11f);}
            gone.stump=root;
        }
        // Its light, glow and bulb go out with it.
        void Dark30(Vector3 head){
            if(nightRig==null)return;
            var cell=WorldData.Cell(new Vector2(head.x,-head.z));
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var key=cell+new Vector2Int(x,y);
                if(!nightRig.lamps.TryGetValue(key,out var list))continue;
                var left=Array.FindAll(list,l=>new Vector2(l.lens.x-head.x,l.lens.z-head.z).sqrMagnitude>1.2f*1.2f);
                if(left.Length==list.Length)continue;
                nightRig.Drop(key);
                if(left.Length>0)nightRig.lamps[key]=left;
                nightRig.snap=true;
            }
        }
        internal int Lamps30Near(Vector3 head,float reach){
            int n=0;
            if(nightRig!=null)foreach(var pair in nightRig.lamps)foreach(var l in pair.Value)
                if(new Vector2(l.lens.x-head.x,l.lens.z-head.z).sqrMagnitude<reach*reach)n++;
            return n;
        }
        void Lie30Cap(){
            int lying=0;
            for(int i=gone30.Count-1;i>=0;i--){
                if(!gone30[i].body)continue;
                if(++lying>Give30Lying){Destroy(gone30[i].body);gone30[i].body=null;}
            }
        }

        // ------------------------------------------------------------ sound and water
        static AudioClip Noise30(string name,float seconds,Func<float,float,float> shape){
            const int rate=22050;
            var data=new float[(int)(rate*seconds)];
            var random=new System.Random(30);
            for(int i=0;i<data.Length;i++)data[i]=shape(i/(float)rate,(float)random.NextDouble()*2-1);
            var clip=AudioClip.Create(name,data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
        AudioSource Source30(GameObject go){
            var a=go.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=1;a.minDistance=4;a.maxDistance=60;a.rolloffMode=AudioRolloffMode.Linear;
            return a;
        }
        void Sound30(Vector3 at,byte give){
            if(Valley.Headless||mute||!On(Valley.Sys.Audio))return;
            if(!give30Voice){
                var go=new GameObject("Breakaway sound");go.transform.SetParent(solid8Root,false);
                give30Voice=Source30(go);
                // A blow, then a few ringing partials of a hollow tube.
                give30Clang=Noise30("Clang",.9f,(t,n)=>.5f*n*Mathf.Exp(-t*38)+
                    .22f*Mathf.Sin(t*2*Mathf.PI*212)*Mathf.Exp(-t*6)+.16f*Mathf.Sin(t*2*Mathf.PI*547)*Mathf.Exp(-t*8)+.1f*Mathf.Sin(t*2*Mathf.PI*1130)*Mathf.Exp(-t*11));
            }
            give30Voice.transform.position=at;
            give30Voice.pitch=give==Give30Lamp?.8f:give==Give30Hydrant?.65f:1.35f;
            give30Voice.PlayOneShot(give30Clang,give==Give30Lamp||give==Give30Hydrant?.9f:.55f);
        }
        void Fountain30Init(){
            fountains30=new Fountain30[Give30Fountains];
            var drop=Valley.NewMaterial("UnlitTransparent");
            var soft=new Texture2D(32,32,TextureFormat.RGBA32,false){name="Water drop",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){
                float d=new Vector2(x-15.5f,y-15.5f).magnitude/15.5f;
                soft.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(1-d*d)));
            }
            soft.Apply(false,true);
            drop.SetTexture("_BaseMap",soft);
            var wet=new Material(drop);
            drop.SetColor("_BaseColor",new Color(.78f,.86f,.93f,.55f));
            wet.SetColor("_BaseColor",new Color(.02f,.025f,.035f,.55f));
            var round=new Vector3[25];var uv=new Vector2[25];var tris=new int[72];
            uv[0]=new Vector2(.5f,.5f);
            for(int i=0;i<24;i++){
                float a=i*Mathf.PI/12;
                round[i+1]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.6f;
                uv[i+1]=new Vector2(.5f+.36f*Mathf.Cos(a),.5f+.36f*Mathf.Sin(a));
                tris[i*3]=0;tris[i*3+1]=(i+1)%24+1;tris[i*3+2]=i+1;
            }
            var disc=new Mesh{name="Wet road",vertices=round,uv=uv,triangles=tris};
            disc.RecalculateNormals();disc.RecalculateBounds();
            give30Hiss=Noise30("Water",1.5f,(t,n)=>.22f*n);
            for(int i=0;i<Give30Fountains;i++){
                var f=fountains30[i]=new Fountain30();
                f.root=new GameObject("Hydrant fountain");f.root.SetActive(false);f.root.transform.SetParent(solid8Root,false);
                var puddle=new GameObject("Wet road");puddle.transform.SetParent(f.root.transform,false);
                puddle.transform.localPosition=Vector3.up*.035f;
                puddle.AddComponent<MeshFilter>().sharedMesh=disc;
                var shown=puddle.AddComponent<MeshRenderer>().Unbounced();shown.sharedMaterial=wet;shown.shadowCastingMode=ShadowCastingMode.Off;
                var go=new GameObject("Water");go.transform.SetParent(f.root.transform,false);
                go.transform.localRotation=Quaternion.Euler(-90,0,0);
                f.water=go.AddComponent<ParticleSystem>();
                f.water.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=f.water.main;
                main.playOnAwake=false;main.loop=true;main.maxParticles=900;main.gravityModifier=1;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.startLifetime=2.25f;main.startSpeed=new ParticleSystem.MinMaxCurve(10.2f,11.2f);      // 6 m high
                main.startSize=new ParticleSystem.MinMaxCurve(.12f,.34f);
                var emit=f.water.emission;emit.rateOverTime=330;
                var cone=f.water.shape;cone.shapeType=ParticleSystemShapeType.Cone;cone.angle=4;cone.radius=.07f;
                var draw=go.GetComponent<ParticleSystemRenderer>();
                draw.sharedMaterial=drop;draw.shadowCastingMode=ShadowCastingMode.Off;draw.renderMode=ParticleSystemRenderMode.Billboard;
                f.hiss=Source30(f.root);f.hiss.loop=true;f.hiss.clip=give30Hiss;f.hiss.volume=.5f;
            }
        }
        void Fountain30Start(Vector2 map,Vector3 foot,float remaining){
            if(Valley.Headless||solid8Root==null)return;
            if(fountains30==null)Fountain30Init();
            var best=fountains30[0];
            foreach(var f in fountains30)if(f.left<best.left)best=f;
            best.map=map;best.left=remaining;
            best.root.transform.position=foot;
            best.root.SetActive(true);
            best.water.Clear(true);best.water.Play(true);
            if(!mute&&On(Valley.Sys.Audio))best.hiss.Play();
            flights30++;
        }
        internal int Fountains30(Vector2 map){
            int n=0;
            if(fountains30!=null)foreach(var f in fountains30)if(f.left>0&&(f.map-map).sqrMagnitude<1)n++;
            return n;
        }

        // ------------------------------------------------------------ every frame
        internal void Break30Frame(){
            if(!ready||solid8==null)return;
#if AMHERST_TESTS
            if(!breakaway30Probed&&Valley.Has("-breakaway30Probe")){breakaway30Probed=true;StartCoroutine(Breakaway30Probe());}
            if(!breakaway30Probed&&Valley.Has("-breakaway30PairProbe")){breakaway30Probed=true;StartCoroutine(Breakaway30Pair());}
#endif
            Post30Timeout();
            float dt=Valley.Paused?0:Time.deltaTime;
            if(fountains30!=null)foreach(var f in fountains30){
                if(f.left<=0)continue;
                f.left-=dt;
                if(f.left<=2&&f.water.isEmitting)f.water.Stop(true,ParticleSystemStopBehavior.StopEmitting);
                if(f.left<=0){f.hiss.Stop();f.root.SetActive(false);continue;}
                Push30(f,dt);
            }
            for(int i=0;i<gone30.Count;i++){
                var g=gone30[i];
                if(!Valley.Headless&&g.waterUntil>Valley.Time&&(g.map-player).sqrMagnitude<100*100&&Fountains30(g.map)==0&&
                   (fountains30==null||Array.Exists(fountains30,f=>f.left<=0)))Fountain30Start(g.map,g.foot,Post30WaterLeft(g));
                if(!g.body||g.lying>9)continue;
                g.lying+=dt;
                var body=g.body.GetComponent<Rigidbody>();
                bool sunk=body&&body.position.y<data.Height(new Vector2(body.position.x,-body.position.z))-3;
                if((g.lying>9||sunk)&&body){
                    body.isKinematic=true;
                    var box=g.body.GetComponent<BoxCollider>();
                    if(box)box.enabled=false;
                    if(box&&!sunk&&g.give==Give30Lamp&&Mathf.Abs(g.body.transform.up.y)<.08f){
                        // The fall box includes pavement height. Only the rounded crown meets a tire.
                        var middle=g.body.transform.TransformPoint(box.center);
                        middle.y=data.Height(SolidMap(middle))+.025f;
                        var crown=new GameObject("Fallen lamp");
                        crown.transform.SetParent(g.body.transform,false);
                        crown.transform.SetPositionAndRotation(middle,Quaternion.LookRotation(Vector3.ProjectOnPlane(g.body.transform.up,Vector3.up)));
                        var crossing=g.crossing58=crown.AddComponent<BoxCollider>();
                        crossing.enabled=false;
                        crossing.excludeLayers=~(1<<Solid8WheelLayer);
                        crossing.size=new Vector3(.2f,.07f,box.size.y);
                    }
                }
            }
            if(!Coop29Host||(give30Tick+=dt)<1)return;
            give30Tick=0;
            float passed=give30Hour<0?0:Mathf.Repeat(Valley.Hour-give30Hour,24);
            give30Hour=Valley.Hour;
            if(passed>23)passed=0;
            for(int i=gone30.Count-1;i>=0;i--){
                var g=gone30[i];
                if(!Away30(g.map)){g.away=0;continue;}
                g.away+=passed;
                // Only when its block is not there: it is drawn afresh the next time, never in view.
                if(g.away<Give30Hours||town.Resident30(g.cell))continue;
                int item=coop16On?Coop29Find(4,g.map):-1;
                if(item>=0&&Coop29Post(coop29Things[item].data))Coop29ThingGone(coop29Things[item].number);
                else Stand30(i);
            }
        }
        bool Away30(Vector2 map){
            if(!coop16ServerOn&&(player-map).sqrMagnitude<Give30Away*Give30Away)return false;
            if(coop16On)for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g!=null&&g.here&&(g.map-map).sqrMagnitude<Give30Away*Give30Away)return false;
            }
            return true;
        }
        internal void Stand30(int i){
            var g=gone30[i];
            gone30.RemoveAt(i);
            if(fountains30!=null)foreach(var f in fountains30)if(f.left>0&&(f.map-g.map).sqrMagnitude<.01f){
                f.left=0;f.hiss.Stop();f.root.SetActive(false);
            }
            solid8.broken.Remove(g.key);
            solid8BrokenAt.Remove(g.map);
            if(g.body)Destroy(g.body);
            if(g.stump)Destroy(g.stump);
            solid8.Drop(g.cell);
            town.Show30(g,true);
        }
        // The water shoves people on foot and light loose things.
        void Push30(Fountain30 f,float dt){
            if(!coop16ServerOn&&walking&&(player-f.map).sqrMagnitude<1.1f*1.1f){
                var away=player-f.map;
                away=away.sqrMagnitude>.01f?away.normalized:WorldData.Direction(heading+Mathf.PI);
                player=Solid8Step(player,player+away*(dt*2.5f));
            }
            if(Coop29OwnCrowd)foreach(var man in folks){
                if(!man.alive)continue;
                var away=man.map-f.map;
                if(away.sqrMagnitude<1&&away.sqrMagnitude>1e-4f)man.map+=away.normalized*(dt*1.5f);
            }
            int n=Physics.OverlapSphereNonAlloc(f.root.transform.position+Vector3.up,1.1f,give30Near,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){
                var body=give30Near[i].attachedRigidbody;
                if(body&&!body.isKinematic&&body.mass<70)body.AddForce(Vector3.up*14,ForceMode.Acceleration);
            }
        }
    }
}
