using System.Collections.Generic;
using UnityEngine;

// What makes a stage read as a rally stage: arches, boards, snow fence and tape, hay bales, barriers at drops, a farm
// stand and a few cars at the start. Laid out once from data (the same on every machine), drawn instanced, growing in
// from far off. Boards, fence, tape, bales and the table break; arch posts, barriers and cars stop a car.
namespace Amherst
{
    internal sealed class Rally21Props
    {
        internal const int ArrowRight=0,ArrowLeft=1,Fence=2,Tape=3,Bale=4,Table=5,Barrier=6,Kinds=7,Single=7;
        internal sealed class Item {
            public int kind,stage;public Vector2 a,b;   // the line it takes up on the map: equal ends for a small thing
            public Vector3 at;public Quaternion turn;
            public Mesh mesh;                           // only for kind Single
            public float broken=-1;public Vector3 push;
        }
        internal struct Car { public Vector2 map;public Matrix4x4 pose;public int type,paint; }

        internal readonly List<Item> items=new List<Item>(1024);
        internal readonly List<WorldData.Footprint> solids=new List<WorldData.Footprint>();
        internal readonly List<Car> cars=new List<Car>();
        internal readonly List<Vector3> clear=new List<Vector3>();      // x, y on the map and radius kept free of plants
        internal readonly Dictionary<Vector2Int,List<int>> bins=new Dictionary<Vector2Int,List<int>>();
        internal readonly Mesh[] shapes=new Mesh[Kinds];
        readonly List<Mesh> own=new List<Mesh>();
        readonly WorldData data;
        List<Vector4> road;List<float> roadHalf;

        static Rally21Props cached;
        internal static Rally21Props For(WorldData data){
            if(cached==null||cached.data!=data){cached?.Release();cached=new Rally21Props(data);}
            return cached;
        }
        void Release(){foreach(var m in own)Object.Destroy(m);own.Clear();}

        Rally21Props(WorldData data){
            this.data=data;
            Shapes();
            Roads();
            foreach(var stage in Rally21.Stages){
                Arch(stage,stage.start,"START",Ink.Green);Arch(stage,stage.finish,"FINISH",Ink.Green);
                for(int k=0;k<stage.splits.Length;k++)Arch(stage,stage.splits[k],"SPLIT "+(k+1),Ink.Blue);
                StartArea(stage);
                Boards(stage);
                Corners(stage);
                Crossings(stage);
                Drops(stage);
            }
            for(int i=0;i<items.Count;i++){
                var key=Bin((items[i].a+items[i].b)*.5f);
                if(!bins.TryGetValue(key,out var list))bins[key]=list=new List<int>(8);
                list.Add(i);
            }
            road=null;roadHalf=null;
        }
        internal static Vector2Int Bin(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x/8),Mathf.FloorToInt(p.y/8));

        // ---- existing roads near the stages: nothing is put on them
        void Roads(){
            road=new List<Vector4>();roadHalf=new List<float>();
            foreach(var r in data.roads){
                for(int i=1;i<r.points.Length;i++){
                    Vector2 a=r.points[i-1],b=r.points[i],lo=Vector2.Min(a,b),hi=Vector2.Max(a,b);
                    foreach(var s in Rally21.Stages){
                        if(hi.x<s.low.x-8||lo.x>s.high.x+8||hi.y<s.low.y-8||lo.y>s.high.y+8)continue;
                        road.Add(new Vector4(a.x,a.y,b.x,b.y));roadHalf.Add(WorldData.HalfRoad(r,i,0));
                        break;
                    }
                }
            }
        }
        bool OnRoad(Vector2 p,float margin){
            for(int i=0;i<road.Count;i++){
                var s=road[i];Vector2 a=new Vector2(s.x,s.y),ab=new Vector2(s.z,s.w)-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude));
                float reach=roadHalf[i]+margin;
                if((p-a-ab*t).sqrMagnitude<reach*reach)return true;
            }
            return false;
        }
        // Off every road and off every stage, the own one included.
        bool Free(Vector2 p,float margin){
            if(OnRoad(p,margin))return false;
            return !Rally21.Near(p,Rally21.Margin,out var g)||Mathf.Abs(g.across)>=Rally21.Wide(in g)+Mathf.Min(margin,.3f);
        }
        static float Edge(Rally21Stage s,float along)=>s.Section(along).drive?Mathf.Max(6,s.half):s.half;

        // ---- places
        Vector3 World(Vector2 p,float lift=0)=>data.World(p,lift);
        static Quaternion Facing(Vector2 way)=>Quaternion.LookRotation(new Vector3(way.x,0,-way.y),Vector3.up);
        Item Put(int kind,Rally21Stage s,Vector2 p,Vector2 way){
            var item=new Item{kind=kind,stage=s.index,a=p,b=p,at=World(p),turn=Facing(way)};
            items.Add(item);return item;
        }
        // A thing 4 m long lying between two map points, following the slope. Its x axis runs from a to b.
        void Span(int kind,Rally21Stage s,Vector2 a,Vector2 b){
            if(!Free(a,.5f)||!Free(b,.5f)||!Free((a+b)*.5f,.5f))return;
            Vector3 from=World(a),to=World(b),x=to-from;
            if(x.sqrMagnitude<.25f)return;
            x.Normalize();
            Vector3 z=Vector3.Cross(x,Vector3.up);
            var item=new Item{kind=kind,stage=s.index,a=a,b=b,at=(from+to)*.5f,turn=Quaternion.LookRotation(z,Vector3.Cross(z,x))};
            items.Add(item);
        }
        // Fence or tape beside the track from one distance to another. side: +1 right, -1 left.
        void Run(int kind,Rally21Stage s,float from,float to,int side,float off){
            from=Mathf.Max(0,from);to=Mathf.Min(s.length,to);
            for(float d=from;d+4<=to;d+=4)Span(kind,s,s.Beside(d,side*(Edge(s,d)+off)),s.Beside(d+4,side*(Edge(s,d+4)+off)));
        }
        void Solid(Vector2 p,Vector2 way,float halfAcross,float halfAlong,float tall=0){
            float a=WorldData.Heading(way);
            solids.Add(new WorldData.Footprint{low=true,rally=true,tall=tall,center=p,half=new Vector2(halfAcross,halfAlong),cos=Mathf.Cos(a),sin=Mathf.Sin(a),poly=System.Array.Empty<Vector2>()});
        }

        void Arch(Rally21Stage s,float along,string word,Ink beam){
            Vector2 p=s.Point(along),way=s.Way(along);
            float post=Edge(s,along)+1;
            var m=new Build();
            foreach(int side in new[]{-1,1}){
                m.Box(new Vector3(side*post-.14f,-.4f,-.14f),new Vector3(side*post+.14f,4.75f,.14f),Ink.White);
                for(int k=0;k<4;k++)m.Box(new Vector3(side*post-.15f,.3f+k*1.1f,-.15f),new Vector3(side*post+.15f,.85f+k*1.1f,.15f),Ink.Red);
                var at=s.Beside(along,side*post);
                Solid(at,way,.2f,.2f);clear.Add(new Vector3(at.x,at.y,1.5f));
            }
            m.Box(new Vector3(-post,3.55f,-.1f),new Vector3(post,4.85f,.1f),beam);
            float wide=post*2-.5f;
            m.Words("QUABBIN RALLY CLUB",new Vector3(0,4.48f,-.11f),wide,.5f,Ink.White,false);
            m.Words("QUABBIN RALLY CLUB",new Vector3(0,4.48f,.11f),wide,.5f,Ink.White,true);
            m.Words(word,new Vector3(0,3.88f,-.11f),wide,.42f,Ink.Yellow,false);
            m.Words(word,new Vector3(0,3.88f,.11f),wide,.42f,Ink.Yellow,true);
            Put(Single,s,p,way).mesh=Keep(m.Mesh("rally arch"));
        }

        // Orange snow fence along both sides, the farm stand on the left, cars of spectators behind the fence.
        void StartArea(Rally21Stage s){
            float from=s.start-20,to=s.start+18;
            // Open towards the yard (Rally21Cars.cs), whose cars drive out there.
            for(int side=-1;side<=1;side+=2)for(float a=Mathf.Max(0,from);a+4<=to;a+=4)
                if(!Homecoming.Yard21Near(s.index,s.Beside(a+2,side*(Edge(s,a+2)+1.6f)),6.5f,3))Run(Fence,s,a,a+4,side,1.6f);
            for(int b=0;b<4;b++){var bay=Homecoming.Bay21At(s.index,b);clear.Add(new Vector3(bay.x,bay.y,3));}
            float d=Mathf.Max(2,s.start-8);
            Vector2 way=s.Way(d),right=new Vector2(-way.y,way.x);
            Vector2 table=s.Beside(d,-(Edge(s,d)+3.4f));
            if(Free(table,1.2f)){Put(Table,s,table,-right);clear.Add(new Vector3(table.x,table.y,2.5f));}
            int parked=0;
            for(int k=0;k<10&&parked<3;k++){
                int side=(k&1)==0?1:-1;
                float along=Mathf.Max(2,s.start-18+(k/2)*6.5f);
                Vector2 w=s.Way(along),p=s.Beside(along,side*(Edge(s,along)+5.6f));
                Vector2 across=new Vector2(-w.y,w.x)*side;
                // The table's side starts further on.
                if(side<0&&(p-table).sqrMagnitude<25||Homecoming.Yard21Near(s.index,p,4.2f,4))continue;
                if(!Free(p,3)||!Free(p+across*2.3f,1)||!Free(p-across*2.3f,.6f))continue;
                if(Mathf.Abs(data.Height(p+across*2)-data.Height(p-across*2))>.7f)continue;
                float a=WorldData.Heading(across);
                cars.Add(new Car{map=p,pose=Matrix4x4.TRS(World(p,.012f),data.Orientation(p,a),Vector3.one),type=(s.index+parked*2)%6,paint=(s.index*3+parked*5)%12});
                Solid(p,across,1,2.43f);clear.Add(new Vector3(p.x,p.y,3.2f));
                parked++;
            }
        }

        // Distance from the start every 250 m, on the right.
        void Boards(Rally21Stage s){
            for(int n=1;s.start+n*250<s.finish-60;n++){
                float along=s.start+n*250;
                Vector2 p=s.Beside(along,Edge(s,along)+1.1f);
                if(!Free(p,.6f))continue;
                var m=new Build();
                m.Box(new Vector3(-.05f,-.3f,-.03f),new Vector3(.05f,1,.03f),Ink.Wood);
                m.Box(new Vector3(-.55f,1,-.04f),new Vector3(.55f,1.55f,.04f),Ink.White);
                m.Words((n*250).ToString(),new Vector3(0,1.275f,-.05f),.95f,.36f,Ink.Black,false);
                Put(Single,s,p,s.Way(along)).mesh=Keep(m.Mesh("rally distance"));
                clear.Add(new Vector3(p.x,p.y,1));
            }
        }

        // Arrow boards before tight corners; bales, tape and a second board outside the tightest few.
        void Corners(Rally21Stage s){
            var found=new List<Vector3>();             // entry, apex, sharpest bend
            int n=s.line.Length,i=Mathf.RoundToInt(s.start/Rally21.Step)+12,end=Mathf.RoundToInt(s.finish/Rally21.Step)-6;
            while(i<end){
                if(Mathf.Abs(s.bend[i])<1/34f){i++;continue;}
                int first=i,apex=i;float side=Mathf.Sign(s.bend[i]),turned=0;
                while(i<end&&s.bend[i]*side>1/55f){
                    turned+=Mathf.Abs(s.bend[i])*Rally21.Step;
                    if(Mathf.Abs(s.bend[i])>Mathf.Abs(s.bend[apex]))apex=i;
                    i++;
                }
                i++;
                if(turned>.6f)found.Add(new Vector3(first*Rally21.Step,apex*Rally21.Step,s.bend[apex]));
            }
            float last=-100;
            foreach(var c in found){
                float along=Mathf.Max(s.start+8,c.x-22);
                if(along-last<25)continue;
                last=along;
                int out_=c.z>0?-1:1;                    // the outside of a right hand corner is on the left
                Vector2 p=s.Beside(along,out_*(Edge(s,along)+1));
                if(!Free(p,.6f))continue;
                Put(c.z>0?ArrowRight:ArrowLeft,s,p,s.Way(along));
                clear.Add(new Vector3(p.x,p.y,1));
            }
            var tight=new List<Vector3>(found);
            tight.Sort((a,b)=>Mathf.Abs(b.z).CompareTo(Mathf.Abs(a.z)));
            var used=new List<float>();
            foreach(var c in tight){
                if(used.Count>=4)break;
                if(used.Exists(u=>Mathf.Abs(u-c.y)<80))continue;
                used.Add(c.y);
                int out_=c.z>0?-1:1;
                Vector2 apexSpot=s.Beside(c.y,out_*(Edge(s,c.y)+1));
                if(Free(apexSpot,.6f)){Put(c.z>0?ArrowRight:ArrowLeft,s,apexSpot,s.Way(c.y));clear.Add(new Vector3(apexSpot.x,apexSpot.y,1));}
                for(int k=-2;k<=2;k++){
                    float d=c.y+k*1.7f+3;
                    Vector2 p=s.Beside(d,out_*(Edge(s,d)+.95f));
                    if(Free(p,.5f))Put(Bale,s,p,s.Way(d));
                }
                // People stand behind tape at the two sharpest.
                if(used.Count<=2)Run(Tape,s,c.y-14,c.y+16,out_,2.6f);
            }
        }

        // A warning board before and after every road or paved stretch the stage crosses.
        void Crossings(Rally21Stage s){
            var at=new List<float>();
            for(int i=0;i+1<s.line.Length;i++){
                float along=(i+.5f)*Rally21.Step;
                ref readonly var part=ref s.Section(along);
                if(part.drive)continue;
                if((part.soil==Rally21Soil.None||OnRoad(s.Point(along),0))&&along>s.start&&along<s.length-4)at.Add(along);
            }
            for(int k=0;k<at.Count;){
                int e=k;
                while(e+1<at.Count&&at[e+1]-at[e]<30)e++;
                Warning(s,at[k]-24,1);Warning(s,at[e]+24,-1);
                k=e+1;
            }
        }
        void Warning(Rally21Stage s,float along,int ahead){
            if(along<4||along>s.length-4)return;
            Vector2 way=s.Way(along)*ahead,right=new Vector2(-way.y,way.x),p=s.Point(along)+right*(Edge(s,along)+1.1f);
            if(!Free(p,.6f))return;
            var m=new Build();
            m.Box(new Vector3(-.05f,-.3f,-.03f),new Vector3(.05f,1,.03f),Ink.Wood);
            m.Box(new Vector3(-.6f,1,-.04f),new Vector3(.6f,1.75f,.04f),Ink.Yellow);
            m.Words("ROAD",new Vector3(0,1.5f,-.05f),1,.3f,Ink.Black,false);
            m.Words("SLOW",new Vector3(0,1.15f,-.05f),1,.24f,Ink.Red,false);
            Put(Single,s,p,way).mesh=Keep(m.Mesh("rally warning"));
            clear.Add(new Vector3(p.x,p.y,1));
        }

        // A guard of timber only where the ground falls away more than 1.6 m within 4 m of the edge.
        void Drops(Rally21Stage s){
            for(float d=0;d+4<=s.length;d+=4)for(int side=-1;side<=1;side+=2){
                float mid=d+2;
                if(s.Section(mid).soil==Rally21Soil.None)continue;
                if(data.Height(s.Point(mid))-data.Height(s.Beside(mid,side*(Edge(s,mid)+4)))<1.6f)continue;
                Vector2 a=s.Beside(d,side*(Edge(s,d)+1.1f)),b=s.Beside(d+4,side*(Edge(s,d+4)+1.1f));
                int before=items.Count;
                Span(Barrier,s,a,b);
                if(items.Count==before)continue;
                Vector2 way=(b-a).normalized;
                for(int k=0;k<4;k++){var p=Vector2.Lerp(a,b,(k+.5f)/4);Solid(p,way,.18f,.56f,.8f);}
                clear.Add(new Vector3((a.x+b.x)*.5f,(a.y+b.y)*.5f,2));
            }
        }

        // ---- the shapes. Local space: -z faces the driver, x to the right, y up.
        Mesh Keep(Mesh m){own.Add(m);return m;}
        void Shapes(){
            for(int side=0;side<2;side++){
                var m=new Build();
                m.Box(new Vector3(-.55f,-.3f,-.02f),new Vector3(-.47f,.7f,.04f),Ink.Wood);
                m.Box(new Vector3(.47f,-.3f,-.02f),new Vector3(.55f,.7f,.04f),Ink.Wood);
                m.Box(new Vector3(-.75f,.55f,-.04f),new Vector3(.75f,1.35f,.02f),Ink.Yellow);
                float to=side==0?1:-1;
                for(int c=-1;c<=1;c++){
                    float x=c*.42f;
                    Vector3 P(float along,float y)=>new Vector3(x+along*to,y,-.045f);
                    // Mirrored for a left arrow, so the corners go round the other way to keep the front in front.
                    void Half(Vector3 p,Vector3 q,Vector3 r,Vector3 w){if(to>0)m.Flat(p,q,r,w,Ink.Black);else m.Flat(w,r,q,p,Ink.Black);}
                    Half(P(-.2f,1.24f),P(.02f,1.24f),P(.2f,.95f),P(-.02f,.95f));
                    Half(P(-.02f,.95f),P(.2f,.95f),P(.02f,.66f),P(-.2f,.66f));
                }
                shapes[side==0?ArrowRight:ArrowLeft]=Keep(m.Mesh("rally arrow"));
            }
            var fence=new Build();
            for(int k=0;k<=2;k++)fence.Box(new Vector3(-2+k*2-.03f,-.3f,-.03f),new Vector3(-2+k*2+.03f,1.15f,.03f),Ink.Wood);
            for(int k=0;k<4;k++)fence.Box(new Vector3(-2,.22f+k*.24f,-.012f),new Vector3(2,.31f+k*.24f,.012f),Ink.Orange);
            for(int k=0;k<20;k++)fence.Box(new Vector3(-1.93f+k*.2f,.22f,-.01f),new Vector3(-1.89f+k*.2f,1.03f,.01f),Ink.Orange);
            shapes[Fence]=Keep(fence.Mesh("rally fence"));
            var tape=new Build();
            tape.Box(new Vector3(-2.03f,-.3f,-.03f),new Vector3(-1.97f,1,.03f),Ink.Wood);
            for(int k=0;k<10;k++)tape.Box(new Vector3(-2+k*.4f,.86f,-.006f),new Vector3(-1.6f+k*.4f,.94f,.006f),(k&1)==0?Ink.Red:Ink.White);
            shapes[Tape]=Keep(tape.Mesh("rally tape"));
            var bale=new Build();                          // lies along the track
            bale.Box(new Vector3(-.3f,-.05f,-.6f),new Vector3(.3f,.55f,.6f),Ink.Straw);
            bale.Box(new Vector3(-.31f,-.04f,-.33f),new Vector3(.31f,.56f,-.29f),Ink.Wood);
            bale.Box(new Vector3(-.31f,-.04f,.29f),new Vector3(.31f,.56f,.33f),Ink.Wood);
            // Loose stalks all over it, or it reads as a parcel.
            for(int k=0;k<84;k++){
                float a=Valley.Hash01(k,2101),b=Valley.Hash01(k,2102),c=Valley.Hash01(k,2103),l=.06f+.12f*Valley.Hash01(k,2104),z=-.56f+1.12f*a;
                var ink=k%3==0?Ink.Straw:Ink.Chaff;int face=k%4;
                var at=face==0?new Vector3(-.28f+.56f*b,.555f,z):face==3?new Vector3(-.28f+.56f*b,.02f+.5f*c,k%8==3?-.605f:.605f):new Vector3(face==1?-.305f:.305f,.02f+.5f*b,z);
                var half=face==3?new Vector3(k%16<8?l:.008f,k%16<8?.008f:l,.01f):face==0?new Vector3(c<.4f?l:.008f,.01f,c<.4f?.008f:l):new Vector3(.01f,c<.4f?l:.008f,c<.4f?.008f:l);
                bale.Box(at-half,at+half,ink);
            }
            shapes[Bale]=Keep(bale.Mesh("rally bale"));
            var table=new Build();                         // the farm stand: apples and pumpkins on boards
            foreach(float x in new[]{-.85f,.79f})foreach(float z in new[]{-.4f,.34f})table.Box(new Vector3(x,-.3f,z),new Vector3(x+.06f,.82f,z+.06f),Ink.Wood);
            table.Box(new Vector3(-.95f,.82f,-.48f),new Vector3(.95f,.88f,.48f),Ink.Wood);
            for(int k=0;k<5;k++)table.Box(new Vector3(-.82f+k*.22f,.88f,-.3f),new Vector3(-.68f+k*.22f,1.01f,-.16f),Ink.Red);
            for(int k=0;k<3;k++)table.Box(new Vector3(-.7f+k*.55f,.88f,.04f),new Vector3(-.38f+k*.55f,1.12f,.36f),Ink.Orange);
            foreach(float x in new[]{-.95f,.89f})table.Box(new Vector3(x,.82f,.42f),new Vector3(x+.06f,1.9f,.48f),Ink.Wood);
            table.Box(new Vector3(-.95f,1.6f,.42f),new Vector3(.95f,1.9f,.46f),Ink.White);
            table.Words("APPLES",new Vector3(0,1.75f,.41f),1.7f,.22f,Ink.Green,false);
            shapes[Table]=Keep(table.Mesh("rally stand"));
            var bar=new Build();
            for(int k=0;k<=2;k++)bar.Box(new Vector3(-2+k*2-.08f,-.5f,-.08f),new Vector3(-2+k*2+.08f,.8f,.08f),Ink.Wood);
            bar.Box(new Vector3(-2,.42f,-.11f),new Vector3(2,.72f,.11f),Ink.Wood);
            shapes[Barrier]=Keep(bar.Mesh("rally barrier"));
        }

        internal enum Ink { White,Black,Red,Yellow,Orange,Straw,Wood,Green,Blue,Chaff }
        internal const int Inks=10;

        // Boxes and flat faces coloured from a palette of one row, so that every shape needs one material.
        sealed class Build
        {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> t=new List<int>();
            // Corners clockwise as seen from the front.
            public void Flat(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Ink ink){
                int n=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                var at=new Vector2(((int)ink+.5f)/Inks,.5f);
                for(int i=0;i<4;i++)uv.Add(at);
                t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
            }
            public void Box(Vector3 a,Vector3 b,Ink ink){
                Vector3 P(int x,int y,int z)=>new Vector3(x==0?a.x:b.x,y==0?a.y:b.y,z==0?a.z:b.z);
                Flat(P(0,0,0),P(0,1,0),P(1,1,0),P(1,0,0),ink);Flat(P(1,0,1),P(1,1,1),P(0,1,1),P(0,0,1),ink);
                Flat(P(0,0,1),P(0,1,1),P(0,1,0),P(0,0,0),ink);Flat(P(1,0,0),P(1,1,0),P(1,1,1),P(1,0,1),ink);
                Flat(P(0,1,0),P(0,1,1),P(1,1,1),P(1,1,0),ink);
            }
            // Letters of 3 by 5 dots, centred at 'mid', no wider than 'wide'. back: read from +z.
            public void Words(string text,Vector3 mid,float wide,float tall,Ink ink,bool back){
                float dot=Mathf.Min(tall/5,wide/(text.Length*4-1));
                float flip=back?-1:1,x=-(text.Length*4-1)*dot*.5f;
                foreach(char ch in text){
                    int bits=Glyph(ch);
                    for(int row=0;row<5;row++)for(int col=0;col<3;col++){
                        if((bits>>(14-row*3-col)&1)==0)continue;
                        float x0=(x+col*dot)*flip,x1=(x+(col+1)*dot)*flip,y1=mid.y+(2.5f-row)*dot,y0=y1-dot;
                        float lo=back?x1:x0,hi=back?x0:x1,z=mid.z+(back?.004f:-.004f);
                        if(back)Flat(new Vector3(mid.x+hi,y0,z),new Vector3(mid.x+hi,y1,z),new Vector3(mid.x+lo,y1,z),new Vector3(mid.x+lo,y0,z),ink);
                        else Flat(new Vector3(mid.x+lo,y0,z),new Vector3(mid.x+lo,y1,z),new Vector3(mid.x+hi,y1,z),new Vector3(mid.x+hi,y0,z),ink);
                    }
                    x+=4*dot;
                }
            }
            static int Glyph(char c){
                switch(c){
                    case '0':return 0x7B6F;case '1':return 0x2C97;case '2':return 0x73E7;case '3':return 0x73CF;case '4':return 0x5BC9;
                    case '5':return 0x79CF;case '6':return 0x79EF;case '7':return 0x7249;case '8':return 0x7BEF;case '9':return 0x7BCF;
                    case 'A':return 0x2BED;case 'B':return 0x6BAE;case 'C':return 0x3923;case 'D':return 0x6B6E;case 'E':return 0x79A7;
                    case 'F':return 0x79A4;case 'H':return 0x5BED;case 'I':return 0x7497;case 'L':return 0x4927;case 'N':return 0x6B6D;
                    case 'O':return 0x2B6A;case 'P':return 0x6BA4;case 'Q':return 0x2B73;case 'R':return 0x6BAD;case 'S':return 0x388E;
                    case 'T':return 0x7492;case 'U':return 0x5B6F;case 'W':return 0x5BFD;case 'Y':return 0x5A92;
                    default:return 0;
                }
            }
            public Mesh Mesh(string name){
                var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name};
                m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);
                m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
                return m;
            }
        }
    }

    public sealed partial class Homecoming
    {
        Rally21Props rally21Props;
        Material rally21Paint;
        Texture2D rally21Ink;
        Matrix4x4[][] rally21Poses;
        int[] rally21Count;
        readonly List<Rally21Props.Item> rally21Down=new List<Rally21Props.Item>(64);
        int rally21Ran=-1;
        float rally21Mend;
        // Full size up to Near, gone at Far: nothing appears at once.
        const float Rally21Near=480,Rally21Far=620;

        partial void TrackStart21(){
            rally21Props=Rally21Props.For(data);
            rally21Paint=Valley.NewMaterial("Lit");
            rally21Ink=new Texture2D(Rally21Props.Inks,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            rally21Ink.SetPixels32(new[]{
                new Color32(225,225,218,255),new Color32(24,24,26,255),new Color32(184,36,30,255),new Color32(238,190,26,255),
                new Color32(235,98,16,255),new Color32(196,160,82,255),new Color32(112,82,52,255),new Color32(34,84,58,255),new Color32(28,66,128,255),new Color32(146,112,54,255)});
            rally21Ink.Apply(false,true);
            if(rally21Paint!=null){
                rally21Paint.SetTexture("_BaseMap",rally21Ink);rally21Paint.SetColor("_BaseColor",Color.white);
                rally21Paint.SetFloat("_Smoothness",.12f);
            }
            rally21Poses=new Matrix4x4[Rally21Props.Kinds][];
            rally21Count=new int[Rally21Props.Kinds];
            var total=new int[Rally21Props.Kinds];
            foreach(var item in rally21Props.items)if(item.kind<Rally21Props.Kinds)total[item.kind]++;
            for(int k=0;k<total.Length;k++)rally21Poses[k]=new Matrix4x4[Mathf.Max(1,Mathf.Min(1023,total[k]))];
            rally21Ran=-1;rally21Down.Clear();
            foreach(var item in rally21Props.items)item.broken=-1;
        }
        partial void TrackDispose21(){
            if(rally21Paint!=null)Destroy(rally21Paint);
            if(rally21Ink!=null)Destroy(rally21Ink);
            rally21Paint=null;rally21Ink=null;rally21Props=null;rally21Down.Clear();
        }
        partial void TrackTick21(float dt){
            if(rally21Props==null||dt<=0)return;
            if(Rally21.Running!=rally21Ran){
                rally21Ran=Rally21.Running;
                if(rally21Ran>=0){Rally21Mend(true);Rally21Sweep();}
            }
            if((rally21Mend-=dt)<=0){rally21Mend=1;Rally21Mend(false);}
            for(int i=0;i<rally21Down.Count;i++){var item=rally21Down[i];if(item.broken<1)item.broken=Mathf.Min(1,item.broken+dt*2.5f);}
            if(walking||!motoring||Mathf.Abs(speed)<1)return;
            // The car as a line of 3.2 m; small things round it give way.
            Vector2 way=WorldData.Direction(heading),front=player+way*1.6f,back=player-way*1.6f;
            var cell=Rally21Props.Bin(player);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!rally21Props.bins.TryGetValue(new Vector2Int(cell.x+x,cell.y+y),out var list))continue;
                for(int k=0;k<list.Count;k++){
                    var item=rally21Props.items[list[k]];
                    if(item.broken>=0||item.kind==Rally21Props.Barrier)continue;
                    // Arches stand on their own posts.
                    if(item.kind==Rally21Props.Single&&item.mesh.bounds.size.y>3)continue;
                    float reach=item.kind==Rally21Props.Bale?1.25f:item.kind==Rally21Props.Table?1.7f:1.05f;
                    float gap=Mathf.Min(Mathf.Min(Rally21Gap(front,back,item.a),Rally21Gap(front,back,item.b)),
                        Mathf.Min(Rally21Gap(item.a,item.b,front),Rally21Gap(item.a,item.b,back)));
                    gap=Mathf.Min(gap,Rally21Gap(item.a,item.b,player));
                    if(gap>reach*reach||Mathf.Abs(item.at.y-data.Height(player))>2)continue;
                    item.broken=0;
                    Vector2 go=way*Mathf.Sign(speed);
                    item.push=new Vector3(go.x,0,-go.y)*Mathf.Min(1,Mathf.Abs(speed)/15);
                    rally21Down.Add(item);
                    float keep=item.kind==Rally21Props.Bale?.93f:item.kind==Rally21Props.Table?.9f:.985f;
                    if(chassis!=null)chassis.linearVelocity*=keep;
                }
            }
        }
        static float Rally21Gap(Vector2 a,Vector2 b,Vector2 p){
            var ab=b-a;
            return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude))).sqrMagnitude;
        }
        // Stands everything up again: at the start of a run, and by and by what nobody is near.
        void Rally21Mend(bool all){
            for(int i=rally21Down.Count-1;i>=0;i--){
                var item=rally21Down[i];
                if(!all&&(item.a-player).sqrMagnitude<Rally21Far*Rally21Far)continue;
                item.broken=-1;rally21Down.RemoveAt(i);
            }
        }
        partial void TrackLate21(float dt){
            if(rally21Props==null||rally21Paint==null||lens==null)return;
            Vector3 eye=lens.transform.position;
            Vector2 seen=new Vector2(eye.x,-eye.z);
            var args=new RenderParams(rally21Paint){receiveShadows=true,shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On};
            System.Array.Clear(rally21Count,0,rally21Count.Length);
            var stages=Rally21.Stages;
            bool any=false;
            for(int s=0;s<stages.Length;s++){
                var b=stages[s];
                if(seen.x>b.low.x-Rally21Far&&seen.y>b.low.y-Rally21Far&&seen.x<b.high.x+Rally21Far&&seen.y<b.high.y+Rally21Far){any=true;break;}
            }
            if(!any)return;
            var items=rally21Props.items;
            for(int i=0;i<items.Count;i++){
                var item=items[i];
                float x=item.at.x-eye.x,z=item.at.z-eye.z,away=x*x+z*z;
                if(away>Rally21Far*Rally21Far)continue;
                float size=away<Rally21Near*Rally21Near?1:(Rally21Far-Mathf.Sqrt(away))/(Rally21Far-Rally21Near);
                Vector3 at=item.at;Quaternion turn=item.turn;
                if(item.broken>0){
                    // Knocked flat, away from the car.
                    float fall=item.broken;
                    Vector3 axis=Vector3.Cross(Vector3.up,item.push.sqrMagnitude>.001f?item.push:Vector3.forward);
                    turn=Quaternion.AngleAxis((item.kind==Rally21Props.Bale?35:82)*fall*fall,axis.normalized)*turn;
                    at+=item.push*(fall*(item.kind==Rally21Props.Bale?1.6f:.8f))+Vector3.up*(.08f*fall);
                }
                var pose=Matrix4x4.TRS(at,turn,new Vector3(size,size,size));
                if(item.kind==Rally21Props.Single){Graphics.RenderMesh(args,item.mesh,0,pose);continue;}
                var into=rally21Poses[item.kind];
                if(rally21Count[item.kind]<into.Length)into[rally21Count[item.kind]++]=pose;
            }
            for(int k=0;k<Rally21Props.Kinds;k++)
                if(rally21Count[k]>0)Graphics.RenderMeshInstanced(args,rally21Props.shapes[k],0,rally21Poses[k],rally21Count[k]);
        }
    }
}
