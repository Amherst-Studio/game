using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;
using Clock22=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal List<Tree> SeasonGrove22(Vector2Int key)=>active.TryGetValue(key,out var b)?b.grove:null;
        internal Vector3 SeasonGround22(Vector2 p,out Vector3 up)=>YardPoint(p,out up);
        internal bool SeasonField22(Tile tile,Vector2 p)=>Grass9Kind(tile,p,false,false,true)==Grass9Field;

        // The near shell still has its vertices here. Only keep level lower edges of
        // pitched roof faces. A ridge has its third corner below the edge.
        const int SeasonRoofSlots22=49,SeasonRoofPoints22=48;
        struct SeasonRoof22 {internal Mesh owner;internal int count;}
        readonly SeasonRoof22[] seasonRoofs22=new SeasonRoof22[SeasonRoofSlots22];
        readonly Vector3[] seasonEdges22=new Vector3[SeasonRoofSlots22*SeasonRoofPoints22];
        internal long seasonRoofTicks22;
        static int SeasonSlot22(Vector2Int key)=>((key.x%7+7)%7)+7*((key.y%7+7)%7);

        void SeasonRoofRead22(FabricBuilt built,Mesh mesh,Vector3 origin){
            if(seasonRoofs22==null||Valley.Headless)return;
            long began=Clock22.GetTimestamp();
            int slot=SeasonSlot22(built.cell),left=768;
            ref var roof=ref seasonRoofs22[slot];
            roof.owner=mesh;roof.count=0;
            for(int s=0,start=0;s<built.slots.Length&&left>0&&roof.count<SeasonRoofPoints22;start+=built.counts[s],s++){
                if(!fabric.slots[built.slots[s]].StartsWith("roof_",StringComparison.Ordinal))continue;
                int end=start+built.counts[s];
                for(int i=start;i+2<end&&left>0&&roof.count<SeasonRoofPoints22;i+=3,left--){
                    var a=built.vertices[(int)built.indices[i]].position;
                    var b=built.vertices[(int)built.indices[i+1]].position;
                    var c=built.vertices[(int)built.indices[i+2]].position;
                    if(a.y>c.y)(a,c)=(c,a);
                    if(b.y>c.y)(b,c)=(c,b);
                    if(c.y-b.y<.18f||Mathf.Abs(a.y-b.y)>.06f||(a-b).sqrMagnitude<3)continue;
                    var edge=b-a;
                    var away=Vector3.Cross(edge,Vector3.up).normalized;
                    if(Vector3.Dot(away,c-a)>0)away=-away;
                    var p=origin+Vector3.Lerp(a,b,.19f+.62f*Valley.Hash01(a.x,a.z,22))+away*.08f;
                    seasonEdges22[slot*SeasonRoofPoints22+roof.count++]=p;
                }
            }
            seasonRoofTicks22+=Clock22.GetTimestamp()-began;
        }
        internal int SeasonEaves22(Vector2Int key,out Vector3[] edges,out int first){
            int slot=SeasonSlot22(key);
            first=slot*SeasonRoofPoints22;edges=seasonEdges22;
            if(edges==null||!fabricLive.TryGetValue(key,out var live)||!live.nearShown)return 0;
            ref var roof=ref seasonRoofs22[slot];
            return ReferenceEquals(roof.owner,live.nearMesh)?roof.count:0;
        }
    }

    // All positions passed to the renderer are world metres. Only road and
    // terrain queries use the map, whose second coordinate points south.
    public sealed partial class Season22
    {
        public static Vector3 Wind=>Valley.Wind;
        internal static Vector2 Map(Vector3 v)=>new Vector2(v.x,-v.z);
        static Vector3 WorldDir(Vector2 d)=>new Vector3(d.x,0,-d.y);
        static float Ease(float x)=>Mathf.SmoothStep(0,1,x);
        static float Seed(Vector2 p,int k)=>Valley.Hash01(p.x,p.y,k);

        // 144 m blocks split into 12 m squares. The player sees at most three
        // cells on either axis. No jobs, block lists or mesh data survive a swap.
        const int Side=12,Area=Side*Side,Step=Size/Side;
        internal struct Site
        {
            internal Vector3 tree,kerb,pool,bank,along,across,normal,poolUp,poolLong,poolWide;
            internal float crown,width,length,threshold,drop,seed,born,treeSeed,run;
            internal bool pond,low;
            internal float lastSplash;
            internal Props22.Slot leafView,runView,poolView;
            internal float leafScale,runScale,poolScale;
        }
        sealed class Page
        {
            internal readonly Site[] sites=new Site[Area];
            internal Tile tile;
            internal int surveyed,trees;
            internal Vector2 origin;
            internal void Bind(Tile next,Props22 ground){
                if(tile==next)return;
                if(tile!=null&&ground!=null)for(int i=0;i<sites.Length;i++){
                    ref var site=ref sites[i];
                    ground.Return(ref site.leafView);
                    ground.Return(ref site.runView);
                    ground.Return(ref site.poolView);
                }
                tile=next;surveyed=trees=0;
                if(next==null)return;
                origin=Origin(next.cell);
                Array.Clear(sites,0,Area);
            }
        }
        readonly Page[] pages=new Page[9];
        readonly WorldData data;
        readonly Neighborhood town;
        int cursor;
        internal int remaining;
        internal float water,drain,cold,mist,clock,detail;
        internal bool low;
        internal Vector2 eye;
        internal Season22(WorldData world,Neighborhood view){
            data=world;town=view;
            for(int i=0;i<pages.Length;i++)pages[i]=new Page();
            water=drain=Mathf.Clamp01(Valley.Rain);
        }
        internal void Climate(float dt){
            float rain=Mathf.Clamp01(Valley.Rain),hour=Valley.Hour;
            detail=Mathf.MoveTowards(detail,low?0:1,dt);
            // An October night cools until dawn. No external thermometer or
            // persistent state. This local film never changes the car's grip.
            float chill=1-Ease((hour-6.8f)/3.1f)+Ease((hour-18)/4);
            cold=Mathf.MoveTowards(cold,chill,dt*.8f);
            float fog=Valley.Weather==0?chill*Ease((hour-4.5f)/1.8f)*(1-Ease((hour-7)/2.1f)):0;
            mist=Mathf.MoveTowards(mist,fog,dt*.43f);
            water=Mathf.MoveTowards(water,rain,dt*(rain>water?.22f:.028f-.014f*chill));
            drain=Mathf.MoveTowards(drain,rain,dt*(rain>drain?.43f:.067f));
            clock=town.RoadTime;
        }
        internal float Growth(in Site s)=>Ease((water-s.threshold)/(1-s.threshold));
        internal static float Shore(Tile tile,Vector2 p){
            if(tile.bank==null)return -100;
            var v=(p-Origin(tile.cell))/3;
            int x=Mathf.Clamp((int)v.x,0,47),y=Mathf.Clamp((int)v.y,0,47),i=y*49+x;
            float u=v.x-x,w=v.y-y;
            var b=tile.bank;
            return u+w<=1?b[i].x*(1-u-w)+b[i+1].x*u+b[i+49].x*w:
                b[i+50].x*(u+w-1)+b[i+1].x*(1-w)+b[i+49].x*(1-u);
        }
        internal bool Dry(Vector2 p){
            var tile=town.Tile(p);
            if(tile?.pixels==null||Shore(tile,p)>-.35f)return false;
            var c=tile.At(p);
            return c.b<=c.r*1.65f&&data.spans.At(p)==null&&!town.InBuilding(p);
        }
        static int Index(Vector2Int cell)=>(cell.x%3+3)%3+3*((cell.y%3+3)%3);
        // Bind by tile identity, including when the same key has been retired
        // and reattached between frames. Never query a retired raster.
        internal void Survey(Vector2 centre){
            eye=centre;
            var home=Cell(centre);
            for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
                var key=home+new Vector2Int(x,z);
                var delta=Origin(key)+Vector2.one*72-centre;
                var tile=Mathf.Abs(delta.x)<178&&Mathf.Abs(delta.y)<178?town.Tile(Origin(key)+Vector2.one):null;
                pages[Index(key)].Bind(tile?.pixels!=null?tile:null,ground);
            }
            long stop=Clock22.GetTimestamp()+Clock22.Frequency*(low?24:42)/1000000;
            int idle=0;
            for(int jobs=0;jobs<128&&idle<pages.Length;jobs++){
                var page=pages[cursor];
                cursor=(cursor+1)%pages.Length;
                if(page.tile==null||page.surveyed>=Area&&page.trees<0){idle++;continue;}
                idle=0;
                if(page.trees>=0)Trees(page);
                if(page.surveyed<Area){
                    // 37 is coprime to 144. Successive samples cover different streets.
                    int i=page.surveyed++*37%Area;
                    var p=page.origin+new Vector2(i%Side+.5f,i/Side+.5f)*Step;
                    Place(page.tile,p,ref page.sites[i]);
                    Attach(ref page.sites[i]);
                }
                if(Clock22.GetTimestamp()>=stop)break;
            }
            remaining=0;
            foreach(var page in pages)if(page.tile!=null)remaining+=Area-page.surveyed+(page.trees>=0?1:0);
        }
        void Trees(Page page){
            var grove=town.SeasonGrove22(page.tile.cell);
            if(grove==null){page.trees=-1;return;}
            int end=Math.Min(grove.Count,page.trees+12);
            for(;page.trees<end;page.trees++){
                var t=grove[page.trees];
                if(t.brushRange>0||(uint)t.species>=15||t.model13>6)continue;
                var m=t.pose;
                var root=new Vector2(m.m03,-m.m23);
                var local=Vector2Int.FloorToInt((root-page.origin)/Step);
                if((uint)local.x>=Side||(uint)local.y>=Side)continue;
                ref var s=ref page.sites[local.y*Side+local.x];
                float h=Canopy.Heights[t.species]*m.m11;
                if(s.crown>0||h<3)continue;
                float radius=Mathf.Min(8.5f,5.2f*Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20));
                var branch=root+Direction(Seed(root,4)*6.283f)*radius*.49f;
                if(!Dry(branch))continue;
                s.tree=new Vector3(branch.x,m.m13+h*(.49f+.21f*Seed(root,5)),-branch.y);
                s.crown=radius;s.treeSeed=Seed(root,32);
            }
            if(page.trees>=grove.Count)page.trees=-1;
        }

        // A decal must not bridge a change in grade or climb a sidewalk.
        bool Asphalt22(Vector2 p){
            int paving=town.Paving(p);
            if(paving>=0)return paving==1;
            var tile=town.Tile(p);
            if(tile?.roadIds==null)return false;
            var road=data.Nearest(tile,p);
            return road.distance<=road.width;
        }
        bool Fits(Vector3 at,Vector3 offset){
            var p=Map(at+offset);
            return Dry(p)&&Asphalt22(p)&&Mathf.Abs(data.Height(p)-at.y-offset.y)<.012f;
        }

        void Place(Tile tile,Vector2 centre,ref Site s){
            float h=Seed(centre,22);
            s.seed=h;s.born=Valley.Time;s.lastSplash=-10;
            var p=centre+new Vector2(h-.5f,Seed(centre,23)-.5f)*5;
            float shore=Shore(tile,p);
            if(shore>1.5f&&tile.bank[0].y==0){
                s.pond=true;
                s.bank=new Vector3(p.x,Origin(tile.cell).x< -860?-29.08f:-28.96f,-p.y);
                return;
            }
            if(shore>-.4f||tile.roadIds==null)return;
            var road=data.Nearest(tile,p);
            if(road.distance>road.width+8){
                var c=tile.At(p);
                if(c.g>c.b*1.35f&&c.g>=c.r&&town.Paving(p)<=0&&town.SeasonField22(tile,p)&&Dry(p)){
                    foreach(var house in tile.houses)if(!house.low&&(house.center-p).sqrMagnitude<400)return;
                    var at=town.SeasonGround22(p,out var up);
                    if(up.y>.997f)s.bank=at;
                }
                return;
            }
            if(road.distance>10||road.width<2||road.type>=4)return;
            var axis=Direction(road.heading);
            var side=new Vector2(-axis.y,axis.x);
            if(Vector2.Dot(side,p-road.point)<0)side=-side;
            float edge=road.width;
            for(int k=0;k<8&&town.Paving(road.point+side*edge)==1;k++)edge+=.25f;
            // Unbroken paving beyond both lanes is usually another street
            // crossing this one. There is no curb to trap litter there.
            if(town.Paving(road.point+side*edge)==1)return;
            var lip=road.point+side*(edge-.32f);
            var street=town.Tile(lip);
            if(street?.roadIds==null||!Dry(lip)||!Asphalt22(lip))return;
            var match=data.Nearest(street,lip);
            if(match.id!=road.id||match.distance<edge-.9f)return;
            float a=data.Height(lip-axis*1.7f),b=data.Height(lip+axis*1.7f);
            if(b>a)axis=-axis;
            s.kerb=town.SeasonGround22(lip,out s.normal);
            if(s.normal.y<.993f){s.kerb=default;return;}
            s.drop=Mathf.Abs(b-a);
            s.along=Vector3.ProjectOnPlane(WorldDir(axis),s.normal).normalized;
            s.across=Vector3.Cross(s.normal,s.along);
            if(Vector3.Dot(s.across,WorldDir(side))<0)s.across=-s.across;
            s.run=1.66f;
            if(!Fits(s.kerb,s.along*s.run)||!Fits(s.kerb,-s.along*s.run)){
                s.run=.81f;
                if(!Fits(s.kerb,s.along*s.run)||!Fits(s.kerb,-s.along*s.run)){s.kerb=default;return;}
            }
            // Prefer a depression along the wheel track. A low gutter fills
            // first. Steep segments only drain and never hold standing water.
            var track=road.point+side*Mathf.Min(edge-1.1f,road.width*.5f+.65f);
            float y=data.Height(track),l=data.Height(track-axis*2.4f),r=data.Height(track+axis*2.4f);
            s.low=Mathf.Min(l,r)>=y-.009f&&l+r>2*y+.005f;
            if(!s.low&&(s.drop>.105f||h<.18f))return;
            s.width=s.low?.69f+.24f*h:.44f+.34f*h;
            s.length=1.05f+.88f*Seed(centre,26);
            var point=s.low?track:lip-side*(s.width-.19f);
            if(!Dry(point)||!Asphalt22(point))return;
            var wet=town.SeasonGround22(point,out var n);
            if(n.y<.9985f)return;
            s.poolUp=n;
            s.poolLong=Vector3.ProjectOnPlane(WorldDir(axis),n).normalized;
            s.poolWide=Vector3.Cross(n,s.poolLong);
            if(!Fits(wet,s.poolLong*s.length)||!Fits(wet,-s.poolLong*s.length))s.length*=.6f;
            if(!Fits(wet,s.poolLong*s.length)||!Fits(wet,-s.poolLong*s.length)||
                !Fits(wet,s.poolWide*s.width)||!Fits(wet,-s.poolWide*s.width)){
                // A crowned street falls away to both sides: a narrower pool lies on it.
                s.width*=.6f;
                if(!Fits(wet,s.poolLong*s.length)||!Fits(wet,-s.poolLong*s.length)||
                    !Fits(wet,s.poolWide*s.width)||!Fits(wet,-s.poolWide*s.width))return;
            }
            var left=(s.poolLong*s.length-s.poolWide*s.width)*.707107f;
            var rightEdge=(s.poolLong*s.length+s.poolWide*s.width)*.707107f;
            if(!Fits(wet,left)||!Fits(wet,-left)||!Fits(wet,rightEdge)||!Fits(wet,-rightEdge))return;
            s.threshold=s.low?.06f:.13f+.24f*h;
            s.pool=wet;
        }
    }
}
