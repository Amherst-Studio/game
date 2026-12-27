using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// What a walker sees on the ground: grass tufts, fallen leaves, litter under trees and foundation planting.
// Everything is placed from its position alone, in 4 m patches near the camera.
// -notufts, -noleaffall, -nolitter, -nobeds switch the parts off.
namespace Amherst {
    public sealed partial class Neighborhood {
        // Mesh ids.
        const int MownId=0,TallId=4,DenseId=8,SparseId=14,PileId=20,NeedleId=21,MulchId=24,RootId=25,
            DriftId=27,CoverMeshes=33,FernId=33,ShrubId=36,YardIds=39;
        struct Cover { internal Matrix4x4 m; internal int mesh; internal float pick; }
        sealed class YardPatch {
            internal Vector2Int key,cell;
            internal WorldData.Tile tile;
            internal Cover[] grass,litter;
            internal Vector3 centre;
            internal int beds;
        }
        sealed class CellCover {
            internal MaterialPropertyBlock props;
            internal readonly List<Matrix4x4>[] lists=new List<Matrix4x4>[YardIds];
            internal bool used;
        }
        struct Trunk { internal Vector2 p; internal float crown,girth; internal int variety; }
        sealed class TrunkGrid { internal WorldData.Tile tile; internal int count; internal readonly List<Trunk>[] bins=new List<Trunk>[144]; }
        struct Planting { internal Vector2 p; internal Matrix4x4 bed,shrub; internal int mesh; }
        sealed class CellBeds { internal Mesh source; internal List<Planting> items; }

        Mesh[] coverMeshes;
        FolkWalks pondPaving;
        Material coverMaterial;
        bool yardReady,yardFailed,tufts,leafFall,groundLitter,houseBeds;
        readonly Dictionary<Vector2Int,YardPatch> yardPatches=new Dictionary<Vector2Int,YardPatch>(256);
        readonly Dictionary<Vector2Int,CellCover> cellCover=new Dictionary<Vector2Int,CellCover>();
        readonly Dictionary<Vector2Int,TrunkGrid> trunkGrids=new Dictionary<Vector2Int,TrunkGrid>();
        readonly Dictionary<Vector2Int,CellBeds> cellBeds=new Dictionary<Vector2Int,CellBeds>();
        readonly List<Vector2Int> yardGone=new List<Vector2Int>(128);
        readonly List<Cover> grassMade=new List<Cover>(256),litterMade=new List<Cover>(128);
        // nearHouses, nearFloors, nearWalks, nearTrunks and nearBeds: one set for each thread, in Patches21.cs.
        readonly System.Diagnostics.Stopwatch yardClock=new System.Diagnostics.Stopwatch();
        Vector2 yardEye=new Vector2(1e9f,0);
        int yardHurry,yardFrames,yardBuilt,yardDrawn,yardDrawCalls,yardTufts;
        double yardMs,yardBuildMs;

        void YardInit(){
            yardReady=true;
            tufts=!Valley.Off("tufts")&&Valley.Off("grass9");leafFall=!Valley.Off("leaffall");groundLitter=!Valley.Off("litter");houseBeds=!Valley.Off("beds");
            var template=Resources.Load<Material>("Yard/YardCover");
            if(template==null||!template.shader.isSupported){yardFailed=true;Debug.LogWarning("AMHERST yardcover disabled: no shader");return;}
            coverMaterial=new Material(template){enableInstancing=true};
            // The campus pond paving is a landmark model, in neither the ground page nor the walk field.
            pondPaving=new FolkWalks(null);
            coverMeshes=new Mesh[CoverMeshes];
            for(int i=0;i<4;i++){coverMeshes[MownId+i]=GrassClump(i,false);coverMeshes[TallId+i]=GrassClump(i,true);}
            for(int f=0;f<6;f++){coverMeshes[DenseId+f]=LeafClump(f,44,.5f);coverMeshes[SparseId+f]=LeafClump(f,6,.6f);coverMeshes[DriftId+f]=LeafDriftMesh(f);}
            coverMeshes[PileId]=LeafPile();
            coverMeshes[NeedleId]=Needles(0);coverMeshes[NeedleId+1]=Needles(1);
            coverMeshes[MulchId]=Blot(4,.82f,.035f,17);
            coverMeshes[RootId]=Roots(0);coverMeshes[RootId+1]=Roots(1);
            Debug.Log($"AMHERST yardcover ready: tufts {tufts} leaves {leafFall} litter {groundLitter} beds {houseBeds}");
        }
        Material shrubLeaves;                            // the leaf material, darkened to yew, holly and rhododendron
        void YardRelease(){
            if(coverMeshes!=null)foreach(var m in coverMeshes)if(m)Destroy(m);
            if(coverMaterial)Destroy(coverMaterial);
            Grass9Release();
            Under18Release();
            if(shrubLeaves)Destroy(shrubLeaves);
        }

        // ------------------------------------------------------------ meshes
        sealed class CoverMesh {
            readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<Vector4> t=new List<Vector4>();
            readonly List<int> tri=new List<int>();
            internal int Add(Vector3 p,float kind,float value){
                v.Add(p);n.Add(Vector3.up);t.Add(new Vector4(1,0,0,1));uv.Add(new Vector2(kind,value));return v.Count-1;
            }
            // A leaf's own slope, so that neighbours catch the light differently.
            internal void Slope(int first){
                var sum=new Vector3[v.Count-first];
                for(int i=tri.Count-3;i>=0&&tri[i]>=first;i-=3){
                    int a=tri[i],b=tri[i+1],c=tri[i+2];
                    var face=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                    if(face.y<0)face=-face;
                    sum[a-first]+=face;sum[b-first]+=face;sum[c-first]+=face;
                }
                for(int i=first;i<v.Count;i++)n[i]=Vector3.Lerp(Vector3.up,sum[i-first].normalized,.8f).normalized;
            }
            internal void Tri(int a,int b,int c){tri.Add(a);tri.Add(b);tri.Add(c);}
            internal Mesh Make(string name){
                var m=new Mesh{name=name};
                if(v.Count>65000)m.indexFormat=IndexFormat.UInt32;
                m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTangents(t);m.SetTriangles(tri,0);
                m.RecalculateBounds();m.UploadMeshData(true);
                return m;
            }
        }
        static Func<float> Draws(int seed){var random=new System.Random(seed);return ()=>(float)random.NextDouble();}
        static Vector3 Around(float a,float r)=>new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
        static Mesh GrassClump(int kind,bool tall){
            var R=Draws(911+kind*37+(tall?5:0));
            var m=new CoverMesh();
            int blades=tall?60:110;
            float radius=tall?.24f:.46f;
            Vector3 tuft=default;float tuftHeight=1;
            for(int i=0;i<blades;i++){
                // Blades come in small tufts; uneven ones have a few long stems.
                if(i%(tall?6:5)==0){tuft=Around(R()*6.283f,radius*Mathf.Sqrt(R()));tuftHeight=tall?.55f+.9f*R()*R():.8f+.4f*R();}
                var root=tuft+Around(R()*6.283f,(tall?.045f:.06f)*R());
                float h=(tall?.09f+.1f*R():.04f+.04f*R())*tuftHeight;
                float a=R()*6.283f;
                var side=Around(a,tall?.007f:.0068f);
                var lean=Around(a+1.57f,h*(.25f+.75f*R()));
                int q=m.Add(root-side-Vector3.up*.008f,0,0);
                m.Add(root+side-Vector3.up*.008f,0,0);
                m.Add(root+lean+Vector3.up*h,0,.75f+.25f*R());
                m.Tri(q,q+1,q+2);
            }
            return m.Make((tall?"Uneven grass ":"Mown grass ")+kind);
        }
        // Half outlines (along, across) from tip to base: maple, oak, small oval. The other half mirrors.
        static readonly Vector2[][] LeafShapes={
            new[]{new Vector2(1,0),new Vector2(.5f,.2f),new Vector2(.6f,.56f),new Vector2(.22f,.4f),new Vector2(.1f,.9f),new Vector2(-.14f,.52f),new Vector2(-.52f,.6f),new Vector2(-.46f,.16f),new Vector2(-.6f,0)},
            new[]{new Vector2(1,0),new Vector2(.74f,.28f),new Vector2(.5f,.14f),new Vector2(.28f,.48f),new Vector2(.02f,.18f),new Vector2(-.22f,.45f),new Vector2(-.46f,.14f),new Vector2(-.68f,.25f),new Vector2(-.94f,0)},
            new[]{new Vector2(1,0),new Vector2(.54f,.37f),new Vector2(-.04f,.52f),new Vector2(-.56f,.38f),new Vector2(-.84f,0)}};
        static readonly float[] LeafSize={.031f,.034f,.025f},LeafSpread={.027f,.03f,.018f};
        // Colour classes of YardCover.hlsl: 0 yellow, 1 orange, 2 rust, 3 red, 4 olive, 5 tan, 6 brown, 7 dark.
        // By tree family (the column of the foliage picture): its own colours and its own shape.
        static readonly int[] LeafAccent={0,0,2,4,1,0},LeafSecond={4,4,5,0,3,4},LeafShape={0,2,1,2,0,1};
        static void Leaf(CoverMesh m,Func<float> R,Vector3 at,int family){
            // Most have lain long enough to turn brown.
            float roll=R();
            int colour=roll<.4f?(R()<.7f?LeafAccent[family]:LeafSecond[family]):roll<.6f?5:roll<.87f?6:7;
            float shade=colour+R()*.98f;
            int shape=R()<.68f?LeafShape[family]:(int)(R()*2.999f);
            float size=LeafSize[shape]+LeafSpread[shape]*R(),a=R()*6.283f;
            var tip=Around(a,1);var side=new Vector3(-tip.z,0,tip.x);
            bool curled=R()<(colour>=5?.5f:.15f),tilted=R()<.16f;
            float tiltA=(R()-.5f)*(tilted?1.1f:.3f),tiltB=(R()-.5f)*(tilted?1.3f:.35f);
            float cup=curled?.7f+.7f*R():.1f+.2f*R(),fold=curled?(R()-.35f)*.8f:(R()-.5f)*.25f,width=curled?.8f:1;
            var edge=LeafShapes[shape];
            float Height(float along,float across){
                float end=Mathf.Max(0,Mathf.Abs(along)-.35f);
                return size*(along*tiltA+across*tiltB+cup*across*across+fold*Mathf.Abs(across)+(curled?.9f:.15f)*end*end);
            }
            float low=0;
            foreach(var e in edge)low=Mathf.Min(low,Mathf.Min(Height(e.x,e.y),Height(e.x,-e.y)));
            at.y-=low*.85f;
            Vector3 P(float along,float across){
                var p=at+(tip*along+side*(across*width))*size;
                p.y+=Height(along,across);
                return p;
            }
            // Midrib vertices carry 1, the margin 1.3: the shader draws the rib and darkens the rim.
            int c=m.Add(P(0,0),1,shade),top=m.Add(P(edge[0].x,0),1,shade),foot=m.Add(P(edge[edge.Length-1].x,0),1,shade);
            for(int s=-1;s<=1;s+=2){
                int last=top;
                for(int i=1;i<edge.Length;i++){
                    int next=i==edge.Length-1?foot:m.Add(P(edge[i].x,s*edge[i].y),1.3f,shade);
                    m.Tri(c,last,next);last=next;
                }
            }
            float end=edge[edge.Length-1].x;
            int q=m.Add(P(end,.045f),1,shade);m.Add(P(end,-.045f),1,shade);m.Add(P(end-.34f,.09f),1,shade);
            m.Tri(q,q+1,q+2);
            m.Slope(c);
        }
        // A few strays from the neighbouring trees.
        static int Stray(Func<float> R,int family)=>R()<.14f?(family==4?1:family==1?5:2):family;
        static Mesh LeafClump(int family,int count,float radius){
            var R=Draws(331+family*71+count);
            var m=new CoverMesh();
            // Thicker in a few spots than between them.
            Vector3 heap=default;
            for(int i=0;i<count;i++){
                if(i%12==0)heap=Around(R()*6.283f,radius*.55f*Mathf.Sqrt(R()));
                float r=R();
                var at=count>20&&i%3>0?heap+Around(R()*6.283f,radius*.5f*r):Around(R()*6.283f,radius*Mathf.Sqrt(r));
                at.y=.008f+.022f*R()*(1-r);
                Leaf(m,R,at,Stray(R,family));
            }
            return m.Make("Fallen leaves "+family);
        }
        // Blown against something that lies towards +z: long, ragged, deepest at that edge.
        static Mesh LeafDriftMesh(int family){
            var R=Draws(5303+family*97);
            var m=new CoverMesh();
            for(int i=0;i<84;i++){
                float x=(R()+R()-1)*.64f,r=R()*R();
                var at=new Vector3(x,0,.3f-.62f*r*(1+.35f*Mathf.Sin(x*9+family)));
                at.y=.008f+.075f*Mathf.Max(0,1-r*2.4f)*Mathf.Max(0,1-x*x*3)*R();
                Leaf(m,R,at,Stray(R,family));
            }
            return m.Make("Leaf drift "+family);
        }
        static Mesh LeafPile(){
            var R=Draws(4177);
            var m=new CoverMesh();
            for(int i=0;i<460;i++){
                float r=Mathf.Sqrt(R()),a=R()*6.283f;
                var at=Around(a,.82f*r*(1+.18f*Mathf.Sin(a*3)));
                float top=.34f*(1-r*r);
                at.y=.015f+top*(i%4==0?R():.82f+.25f*R());
                Leaf(m,R,at,i%9<4?4:i%9<6?1:2);
            }
            return m.Make("Raked pile");
        }
        static Mesh Needles(int kind){
            var R=Draws(7001+kind);
            var m=new CoverMesh();
            for(int i=0;i<150;i++){
                var at=Around(R()*6.283f,.52f*Mathf.Sqrt(R()));
                at.y=.006f+.014f*R();
                float a=R()*6.283f,shade=R();
                var along=Around(a,.035f+.03f*R());var side=Around(a+1.57f,.0028f);
                int q=m.Add(at-along-side,2,shade);m.Add(at-along+side,2,shade);m.Add(at+along+Vector3.up*.006f,2,shade);
                m.Tri(q,q+1,q+2);
            }
            return m.Make("Needle fall "+kind);
        }
        static Mesh Blot(int kind,float radius,float rise,int seed){
            var R=Draws(seed);
            var m=new CoverMesh();
            const int sides=14;
            int c=m.Add(Vector3.up*rise,kind,.5f);
            for(int i=0;i<sides;i++){
                float a=i*6.283f/sides,r=radius*(.68f+.42f*R());
                m.Add(Around(a,r*.62f)+Vector3.up*(rise*.8f),kind,R());
                m.Add(Around(a+.2f,r)-Vector3.up*.012f,kind,R());
            }
            for(int i=0;i<sides;i++){
                int a=c+1+2*i,b=c+1+2*((i+1)%sides);
                m.Tri(c,b,a);m.Tri(a,b,b+1);m.Tri(a,b+1,a+1);
            }
            return m.Make("Ground patch "+kind);
        }
        // Surface roots, for a trunk of one metre scale.
        static Mesh Roots(int kind){
            var R=Draws(2203+kind);
            var m=new CoverMesh();
            for(int i=0;i<6;i++){
                float a=i*1.047f+R()*.6f,reach=.75f+.75f*R(),bend=(R()-.5f)*.5f,shade=R();
                const int steps=4,sides=5;
                int first=-1;
                for(int j=0;j<=steps;j++){
                    float f=j/(float)steps;
                    var at=Around(a+bend*f,.16f+reach*f);
                    float w=Mathf.Lerp(.095f,.012f,f);
                    at.y=.055f*(1-f)*(1-f)-.012f-.012f*f+.012f*Mathf.Sin(f*7+i);
                    var across=Around(a+bend*f+1.57f,1);
                    for(int k=0;k<sides;k++){
                        float b=Mathf.PI*k/(sides-1);
                        int id=m.Add(at+across*(Mathf.Cos(b)*w)+Vector3.up*(Mathf.Sin(b)*w*.75f),5,shade*.5f+.5f*Mathf.Sin(b));
                        if(first<0)first=id;
                    }
                    if(j==0)continue;
                    for(int k=0;k<sides-1;k++){
                        int q=first+(j-1)*sides+k;
                        m.Tri(q,q+sides,q+1);m.Tri(q+1,q+sides,q+sides+1);
                    }
                }
            }
            return m.Make("Roots "+kind);
        }

        // ------------------------------------------------------------ the ground under a point
        // The same three metre triangles as the drawn terrain.
        Vector3 YardPoint(Vector2 p,out Vector3 normal){
            float x=Mathf.Floor(p.x/3)*3,z=Mathf.Floor(p.y/3)*3,u=(p.x-x)/3,v=(p.y-z)/3;
            float h00=Data.Height(new Vector2(x,z)),h10=Data.Height(new Vector2(x+3,z)),h01=Data.Height(new Vector2(x,z+3));
            float h,dx,dz;
            if(u+v<=1){dx=h10-h00;dz=h01-h00;h=h00+dx*u+dz*v;}
            else{float h11=Data.Height(new Vector2(x+3,z+3));dx=h11-h01;dz=h11-h10;h=h11-dx*(1-u)-dz*(1-v);}
            // World z runs opposite to map y.
            normal=new Vector3(-dx/3,1,dz/3).normalized;
            return new Vector3(p.x,h,-p.y);
        }
        Matrix4x4 Lay(Vector2 p,float turn,Vector3 scale,float lift=0){
            var at=YardPoint(p,out var normal);
            at.y+=lift;
            return Matrix4x4.TRS(at,Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,turn,0),scale);
        }
        bool YardBed(Block block,Vector2 p,Vector2 local){
            var mown=block.mown;
            if(mown!=null){
                int x=1+Mathf.FloorToInt(local.x),z=1+Mathf.FloorToInt(local.y);
                if((uint)x<Gardens.Side&&(uint)z<Gardens.Side&&mown[2*(z*Gardens.Side+x)+1]>70)return true;
            }
            if(yardBeds!=null&&p.x>552&&p.x<768&&p.y> -1176&&p.y< -984){
                int x=Mathf.FloorToInt((p.x-552)*4),y=Mathf.FloorToInt((p.y+1176)*4);
                if(yardBeds[4*(y*864+x)+1]>60)return true;
            }
            foreach(var bed in nearBeds)if((bed.p-p).sqrMagnitude<.6f*.6f)return true;
            return false;
        }
        // Hard surfaces drawn into the ground: roads, drives, walks, lots.
        bool YardPaved(WorldData.Tile tile,Vector2 p,Vector2 local,float margin,bool road){
            if(YardWalk(p,margin)||HandPaved(p,margin))return true;
            var page=tile.ground;
            bool owned=Groundwork.Owns(page,local,out _);
            if(owned&&Groundwork.Paved(page,local,margin))return true;
            int x=1+Mathf.FloorToInt(local.x*2),y=1+Mathf.FloorToInt(local.y*2);
            if((uint)x<290&&(uint)y<290){
                int k=4*(290*y+x),reach=Mathf.RoundToInt(margin*100);
                var walk=tile.walkField;
                if(walk!=null&&(walk[k+2]>=124-reach||walk[k+3]>=124-reach))return true;
                var lot=tile.aprons;
                if(!owned&&lot!=null&&(lot[k]>=60||lot[k+1]>=124-reach||lot[k+2]>=124-reach||lot[k+3]>=124-reach))return true;
            }
            if(owned)return false;
            Color32 c=tile.At(p);
            if(!(c.g>c.b*1.75f&&c.r<c.g*1.28f))return true;
            if(!road)return false;
            var near=Data.Nearest(tile,p);
            return near.distance-near.width<margin+.1f;
        }
        // Walks drawn as their own triangles, raised or laid on the lawn.
        bool YardWalk(Vector2 p,float margin){
            var nearWalks=Near21.walks;
            for(int i=0;i<nearWalks.Count;i+=3){
                var a=nearWalks[i];
                float dx=p.x-a.x,dz=-p.y-a.z;
                if(Mathf.Abs(dx)>14||Mathf.Abs(dz)>14)continue;
                var b=nearWalks[i+1]-a;var c=nearWalks[i+2]-a;
                float det=b.x*c.z-b.z*c.x;
                if(Mathf.Abs(det)<1e-6f)continue;
                for(int k=0;k<(margin>0?5:1);k++){
                    float x=dx+(k==1?margin:k==2?-margin:0),z=dz+(k==3?margin:k==4?-margin:0);
                    float u=(x*c.z-z*c.x)/det,v=(z*b.x-x*b.z)/det;
                    if(u>=-.02f&&v>=-.02f&&u+v<=1.02f)return true;
                }
            }
            return false;
        }
        bool YardHouse(Vector2 p,float margin){
            foreach(var h in nearHouses){
                float dx=p.x-h.center.x,dy=p.y-h.center.y,r=h.half.x+h.half.y+margin;
                if(dx*dx+dy*dy<r*r&&h.Contains(p,margin,true))return true;
            }
            return false;
        }
        // The nearest wall, porch or step within reach: which way it lies and how far.
        bool YardWall(Vector2 p,float reach,float ground,out Vector2 toward,out float gap){
            float best=reach*reach;var hit=p;
            void Edge(Vector2 a,Vector2 b){
                var ab=b-a;
                var q=a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,1e-6f));
                float d=(q-p).sqrMagnitude;
                if(d<best){best=d;hit=q;}
            }
            foreach(var h in nearHouses){
                float far=h.half.x+h.half.y+reach;
                if((h.center-p).sqrMagnitude>far*far)continue;
                var ring=h.poly;
                if(ring!=null&&ring.Length>2){for(int i=0,j=ring.Length-1;i<ring.Length;j=i++)Edge(ring[j],ring[i]);continue;}
                Vector2 u=new Vector2(h.cos,h.sin)*h.half.x,v=new Vector2(-h.sin,h.cos)*h.half.y;
                Edge(h.center+u+v,h.center-u+v);Edge(h.center-u+v,h.center-u-v);Edge(h.center-u-v,h.center+u-v);Edge(h.center+u-v,h.center+u+v);
            }
            for(int i=0;i<nearFloors.Count;i+=3){
                Vector3 a=nearFloors[i],b=nearFloors[i+1],c=nearFloors[i+2];
                if(a.y<ground-.06f||a.y>ground+2.2f||Mathf.Abs(p.x-a.x)>14||Mathf.Abs(-p.y-a.z)>14)continue;
                Vector2 m=new Vector2(a.x,-a.z),n=new Vector2(b.x,-b.z),o=new Vector2(c.x,-c.z);
                Edge(m,n);Edge(n,o);Edge(o,m);
            }
            gap=Mathf.Sqrt(best);
            toward=gap>.001f?(hit-p)/gap:Vector2.up;
            return best<reach*reach;
        }
        // The same for a kerb or the edge of a walk or drive, seen from the grass.
        bool YardKerb(WorldData.Tile tile,Vector2 p,Vector2 local,bool road,out Vector2 toward,out float gap){
            for(int ring=1;ring<=3;ring++){
                gap=ring*.22f;
                var sum=Vector2.zero;
                for(int k=0;k<8;k++){
                    float a=k*.7854f;
                    var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    if(YardPaved(tile,p+d*gap,local+d*gap,0,road))sum+=d;
                }
                if(sum.sqrMagnitude>.1f){toward=sum.normalized;gap-=.11f;return true;}
            }
            toward=Vector2.up;gap=9;return false;
        }
        // A porch, deck, step or raised walk over this point.
        bool YardFloored(Vector2 p,float ground){
            var nearFloors=Near21.floors;
            for(int i=0;i<nearFloors.Count;i+=3){
                var a=nearFloors[i];
                float dx=p.x-a.x,dz=-p.y-a.z;
                if(Mathf.Abs(dx)>14||Mathf.Abs(dz)>14)continue;
                var b=nearFloors[i+1]-a;var c=nearFloors[i+2]-a;
                float det=b.x*c.z-b.z*c.x;
                if(Mathf.Abs(det)<1e-6f)continue;
                float u=(dx*c.z-dz*c.x)/det,v=(dz*b.x-dx*b.z)/det;
                if(u>=-.02f&&v>=-.02f&&u+v<=1.02f&&a.y+u*b.y+v*c.y>ground-.06f)return true;
            }
            float top=HearthFloor(p,YardFloor(p,ShelterFloor(p,ground+GarageWalk(p))));
            top=EastSurface(p,ground,top);
            top=GablesSurface(p,ground,top);
            return RidgeSurface(p,ground,top)>ground+.03f;
        }
        static void Gather(List<Vector3> to,Vector3 a,Vector3 b,Vector3 c,Vector2 lo,Vector2 hi){
            if(Mathf.Min(a.x,Mathf.Min(b.x,c.x))>hi.x||Mathf.Max(a.x,Mathf.Max(b.x,c.x))<lo.x)return;
            if(Mathf.Min(-a.z,Mathf.Min(-b.z,-c.z))>hi.y||Mathf.Max(-a.z,Mathf.Max(-b.z,-c.z))<lo.y)return;
            to.Add(a);to.Add(b);to.Add(c);
        }
        void GatherSolid(Vector2Int cell,Vector2 lo,Vector2 hi){
            var near21=Near21;var nearHouses=near21.houses;var nearFloors=near21.floors;var nearBeds=near21.beds;var nearWalks=near21.walks;
            nearHouses.Clear();nearFloors.Clear();nearBeds.Clear();nearWalks.Clear();
            var wide=Vector2.one*.8f;
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                var key=cell+new Vector2Int(i,j);
                if(active.TryGetValue(key,out var block)){
                    foreach(var h in block.tile.houses){
                        float r=h.half.x+h.half.y;
                        if(h.center.x+r<lo.x-1.5f||h.center.x-r>hi.x+1.5f||h.center.y+r<lo.y-1.5f||h.center.y-r>hi.y+1.5f)continue;
                        nearHouses.Add(h);
                    }
                    var walks=block.walks;
                    if(walks!=null)for(int k=0;k+2<walks.Count;k+=3)Gather(nearWalks,walks[k],walks[k+1],walks[k+2],lo-wide,hi+wide);
                    var pond=pondPaving.PondWalks(key);
                    if(pond!=null)for(int k=0;k+2<pond.Count;k+=3)Gather(nearWalks,pond[k],pond[k+1],pond[k+2],lo-wide,hi+wide);
                }
                if(fabricLive.TryGetValue(key,out var live)&&live.floors!=null){
                    var f=live.floors;
                    for(int k=0;k+2<f.Length;k+=3)Gather(nearFloors,f[k],f[k+1],f[k+2],lo-wide,hi+wide);
                }
                if(cellBeds.TryGetValue(key,out var beds))
                    foreach(var bed in beds.items)
                        if(bed.p.x>lo.x-1&&bed.p.x<hi.x+1&&bed.p.y>lo.y-1&&bed.p.y<hi.y+1)nearBeds.Add(bed);
            }
        }

        // ------------------------------------------------------------ trees
        // Several workers may ask at once (Patches21.cs).
        TrunkGrid Trunks(Vector2Int cell){lock(trunkGrids)return Trunks21(cell);}
        TrunkGrid Trunks21(Vector2Int cell){
            if(!active.TryGetValue(cell,out var block))return null;
            if(trunkGrids.TryGetValue(cell,out var grid)&&grid.tile==block.tile&&grid.count==block.grove.Count)return grid;
            grid=new TrunkGrid{tile=block.tile,count=block.grove.Count};
            trunkGrids[cell]=grid;
            var origin=WorldData.Origin(cell);
            foreach(var tree in block.grove){
                if(tree.species>=18)continue;
                var m=tree.pose;
                float breadth=Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20);
                if(breadth<.45f||m.m11<.45f)continue;
                var p=new Vector2(m.m03,-m.m23);
                int x=Mathf.Clamp((int)((p.x-origin.x)/12),0,11),y=Mathf.Clamp((int)((p.y-origin.y)/12),0,11);
                // Fallen leaves in the colours of the tree that now stands here.
                int kind=tree.model13;
                int leaves=kind>0&&kind<=Trees13?LeafFamily13[kind-1]:tree.species;
                (grid.bins[y*12+x]??=new List<Trunk>(4)).Add(new Trunk{p=p,crown=Mathf.Min(8.5f,breadth*(tree.species>=15?3.9f:5.2f)),girth=breadth*.25f,variety=leaves});
            }
            return grid;
        }
        void GatherTrunks(Vector2 centre){
            var nearTrunks=Near21.trunks;
            nearTrunks.Clear();
            const float reach=13;
            var a=WorldData.Cell(centre-Vector2.one*reach);var b=WorldData.Cell(centre+Vector2.one*reach);
            for(int cy=a.y;cy<=b.y;cy++)for(int cx=a.x;cx<=b.x;cx++){
                var grid=Trunks(new Vector2Int(cx,cy));
                if(grid==null)continue;
                var origin=new Vector2(cx*144,cy*144);
                int x0=Mathf.Clamp(Mathf.FloorToInt((centre.x-reach-origin.x)/12),0,11),x1=Mathf.Clamp(Mathf.FloorToInt((centre.x+reach-origin.x)/12),0,11);
                int y0=Mathf.Clamp(Mathf.FloorToInt((centre.y-reach-origin.y)/12),0,11),y1=Mathf.Clamp(Mathf.FloorToInt((centre.y+reach-origin.y)/12),0,11);
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    var bin=grid.bins[y*12+x];
                    if(bin==null)continue;
                    foreach(var t in bin)if((t.p-centre).sqrMagnitude<(t.crown+6)*(t.crown+6))nearTrunks.Add(t);
                }
            }
        }
        // The fixed autumn breeze that carried the leaves (Valley's calm default).
        static readonly Vector2 LeafDrift=new Vector2(.95f,.31f);

        // ------------------------------------------------------------ patches
        bool YardCellReady(Vector2Int cell,Vector3 eye){
            if(!active.ContainsKey(cell))return false;
            if(fabric==null||!fabric.cells.ContainsKey(cell)||FabricGap(cell,eye)>FabricNearIn*.7f)return true;
            return fabricLive.TryGetValue(cell,out var live)&&live.floors!=null&&(!houseBeds||cellBeds.ContainsKey(cell));
        }
        static readonly bool noGrass21=Valley.Off("grass9");
        YardPatch MakePatch(Vector2Int key,Vector2Int cell){
            var block=active[cell];
            var tile=block.tile;
            var lo=(Vector2)key*4;var hi=lo+Vector2.one*4;var centre=lo+Vector2.one*2;
            var origin=WorldData.Origin(cell);
            GatherSolid(cell,lo,hi);
            GatherTrunks(centre);
            var nearest=Data.Nearest(tile,centre);
            bool road=nearest.distance-nearest.width<6;
            grassMade.Clear();litterMade.Clear();
            bool Water(Vector2 p,Color32 c)=>c.b>c.r*1.65f||RiverOpening(p)||Data.lakes.Nearby(cell)&&Data.lakes.Distance(p)>-.6f;
            if(tufts)for(int j=0;j<6;j++)for(int i=0;i<6;i++){
                float gx=lo.x+i*.6667f,gy=lo.y+j*.6667f;
                var p=new Vector2(gx+.333f+(Valley.Hash01(gx,gy,1)-.5f)*.3f,gy+.333f+(Valley.Hash01(gx,gy,2)-.5f)*.3f);
                var local=p-origin;
                Color32 c=tile.At(p);
                if(Water(p,c)||YardPaved(tile,p,local,.07f,road)||YardHouse(p,.08f))continue;
                var at=YardPoint(p,out _);
                if(YardFloored(p,at.y)||YardBed(block,p,local))continue;
                bool edge=YardHouse(p,.42f)||YardPaved(tile,p,local,.34f,road);
                if(!edge)foreach(var t in nearTrunks)if((t.p-p).sqrMagnitude<(t.girth+.34f)*(t.girth+.34f)){edge=true;break;}
                float pick=Valley.Hash01(gx,gy,3);
                // Wall and kerb strips are missed by the mower, but not evenly.
                bool tall=edge&&pick<.8f&&!(Campus10.Lawn(Data,p)&&!YardHouse(p,.6f));
                // Keep the wide clumps off the edge of every hard surface.
                if(!tall&&(YardPaved(tile,p,local,.28f,road)||YardHouse(p,.3f)))continue;
                float size=.82f+.36f*Valley.Hash01(gx,gy,4);
                grassMade.Add(new Cover{m=Lay(p,pick*997%360,new Vector3(1,size,1)),mesh=(tall?TallId:MownId)+(int)(Valley.Hash01(gx,gy,5)*3.999f),pick=Valley.Hash01(gx,gy,6)});
            }
            if(leafFall||groundLitter)for(int j=0;j<6;j++)for(int i=0;i<6;i++){
                float gx=lo.x+i*.6667f,gy=lo.y+j*.6667f;
                var p=new Vector2(gx+.05f+.56f*Valley.Hash01(gx,gy,11),gy+.05f+.56f*Valley.Hash01(gx,gy,12));
                var local=p-origin;
                Color32 c=tile.At(p);
                if(Water(p,c)||YardHouse(p,.05f))continue;
                float leaves=0,needles=0,best=0,trunkGap=9;int family=2;
                foreach(var t in nearTrunks){
                    bool pine=t.variety>=15;
                    var heart=pine?t.p:t.p+LeafDrift*(t.crown*.4f);
                    float r=t.crown*(pine?.82f:1.2f),d=(p-heart).sqrMagnitude/(r*r);
                    if(d<1){
                        float w=1-d*d;
                        if(pine)needles+=w;
                        else{leaves+=w;w*=.6f+.8f*Valley.Hash01(gx,gy,13+t.variety);if(w>best){best=w;family=t.variety%6;}}
                    }
                    trunkGap=Mathf.Min(trunkGap,(t.p-p).magnitude-t.girth);
                }
                var at=YardPoint(p,out _);
                if(YardFloored(p,at.y)||YardBed(block,p,local))continue;
                float roll=Valley.Hash01(gx,gy,14),turn=Valley.Hash01(gx,gy,15)*360,size=.78f+.44f*Valley.Hash01(gx,gy,16),pick=Valley.Hash01(gx,gy,17);
                void Put(int mesh,float scale,float lift=0)=>litterMade.Add(new Cover{m=Lay(p,turn,Vector3.one*scale,lift),mesh=mesh,pick=pick});
                // Leaves keep their own size: a clump is barely scaled.
                float even=.93f+.14f*pick;
                // A drift against whatever lies that way, its deep edge just short of it.
                void Drift(Vector2 toward,float gap,float lift){
                    var centre=p+toward*(gap-.36f);
                    float yaw=Mathf.Atan2(toward.x,-toward.y)*Mathf.Rad2Deg+(roll*997%1-.5f)*14;
                    litterMade.Add(new Cover{m=Lay(centre,yaw,Vector3.one*even,lift),mesh=DriftId+family,pick=pick*.6f});
                }
                bool paved=YardPaved(tile,p,local,0,road);
                bool conifer=needles>.12f&&needles>leaves*.8f;
                float patchy=Mathf.PerlinNoise(p.x*.21f+31,p.y*.21f+17);
                // Wide sparse places between the drifts.
                float heaped=Mathf.SmoothStep(0,1,(Mathf.PerlinNoise(p.x*.43f+7,p.y*.43f+53)-.38f)*3.4f);
                if(paved){
                    if(!leafFall||conifer)continue;
                    // The gutter and the edge of a walk catch what blows across.
                    Vector2 rim=Vector2.zero;
                    if(!YardPaved(tile,p,local+new Vector2(.3f,0),0,road))rim.x+=1;
                    if(!YardPaved(tile,p,local-new Vector2(.3f,0),0,road))rim.x-=1;
                    if(!YardPaved(tile,p,local+new Vector2(0,.3f),0,road))rim.y+=1;
                    if(!YardPaved(tile,p,local-new Vector2(0,.3f),0,road))rim.y-=1;
                    if(rim.sqrMagnitude>.1f){if(roll<(.06f+.7f*leaves)*(.3f+heaped))Drift(rim.normalized,.2f,.006f);}
                    else if(roll<.09f*leaves)Put(SparseId+family,even,.004f);
                    continue;
                }
                if(leafFall&&!conifer){
                    float near=Mathf.Min(1,leaves);
                    bool wall=YardWall(p,.8f,at.y,out var toward,out float gap);
                    bool kerb=!wall&&YardKerb(tile,p,local,road,out toward,out gap);
                    if(wall||kerb){
                        if(roll<((wall?.2f:.1f)+.75f*near)*(.35f+.9f*heaped))Drift(toward,gap,0);
                        else if(roll<.5f+.4f*near)Put(SparseId+family,even);
                    }else{
                        float gather=near*near*heaped*(.35f+.9f*patchy);
                        if(roll<gather)Put(DenseId+family,even);
                        else if(roll<gather+.05f+.34f*near)Put(SparseId+family,even);
                    }
                }
                bool against=YardHouse(p,.7f);
                bool step=!against&&nearFloors.Count>0&&(YardFloored(p+new Vector2(.65f,0),at.y+.12f)||YardFloored(p-new Vector2(.65f,0),at.y+.12f)||
                    YardFloored(p+new Vector2(0,.65f),at.y+.12f)||YardFloored(p-new Vector2(0,.65f),at.y+.12f));
                bool edge=!against&&!step&&YardPaved(tile,p,local,.55f,road);
                if(!groundLitter)continue;
                if(conifer&&roll<needles*1.1f)Put(NeedleId+(roll<.5f?0:1),size*1.15f);
                float shade=leaves+needles;
                if(shade>.45f&&!against&&!step&&!edge){
                    bool woods=c.a==9||c.a==10||c.a==13;
                    // With real grass, ferns stay in the woods: on lawns they read as planted spikes.
                    if((noGrass21||woods&&!Grass9Lived(block,p))&&trunkGap>.35f&&trunkGap<(woods?3.6f:1.7f)&&Valley.Hash01(gx,gy,18)<(woods?.11f:.07f)&&!YardHouse(p,2.2f)&&!YardPaved(tile,p,local,1.2f,road))
                        litterMade.Add(new Cover{m=Matrix4x4.TRS(at+Vector3.up*-.02f,Quaternion.Euler(0,turn,0),Vector3.one*(.045f+.04f*pick)),mesh=FernId+(int)(pick*2.999f),pick=pick*.5f});
                }
            }
            // Roots belong to the patch that holds their trunk.
            if(groundLitter)foreach(var t in nearTrunks){
                if(t.p.x<lo.x||t.p.x>=hi.x||t.p.y<lo.y||t.p.y>=hi.y||YardPaved(tile,t.p,t.p-origin,.9f,road)||YardHouse(t.p,1))continue;
                float roll=Valley.Hash01(t.p.x,t.p.y,19);
                litterMade.Add(new Cover{m=Lay(t.p,roll*360,Vector3.one*Mathf.Clamp(t.girth*3.6f,.6f,1.5f)),mesh=RootId+(roll<.5f?0:1),pick=0});
            }
            // Leaves lodge among the roots, most on the lee side.
            if(leafFall)foreach(var t in nearTrunks){
                if(t.p.x<lo.x||t.p.x>=hi.x||t.p.y<lo.y||t.p.y>=hi.y||t.variety>=15)continue;
                for(int k=0;k<5;k++){
                    float a=Valley.Hash01(t.p.x,t.p.y,31+k)*.8f+k*1.257f;
                    var toward=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    if(Valley.Hash01(t.p.x,t.p.y,41+k)>.55f-.35f*Vector2.Dot(toward,LeafDrift))continue;
                    // The drift's deep edge is on the trunk's side of it.
                    var p=t.p-toward*(t.girth+.36f);
                    var local=p-origin;
                    if(YardPaved(tile,p,local,.1f,road)||YardHouse(p,.4f))continue;
                    var at=YardPoint(p,out _);
                    if(YardFloored(p,at.y)||YardBed(block,p,local))continue;
                    litterMade.Add(new Cover{m=Lay(p,Mathf.Atan2(toward.x,-toward.y)*Mathf.Rad2Deg,Vector3.one*(.85f+.2f*Valley.Hash01(t.p.x,t.p.y,51+k))),
                        mesh=DriftId+t.variety%6,pick=.3f*Valley.Hash01(t.p.x,t.p.y,61+k)});
                }
            }
            // Now and then somebody has raked.
            if(leafFall){
                var lot=Vector2Int.FloorToInt(centre/17);
                if(Valley.Hash01(lot.x,lot.y)<.22f){
                    var p=((Vector2)lot+new Vector2(.2f+.6f*Valley.Hash01(lot.x+71,lot.y),.2f+.6f*Valley.Hash01(lot.x,lot.y+53)))*17;
                    if(p.x>=lo.x&&p.x<hi.x&&p.y>=lo.y&&p.y<hi.y&&!YardPaved(tile,p,p-origin,1.2f,road)&&!YardHouse(p,1.3f)&&YardHouse(p,11)){
                        float crowns=0;foreach(var t in nearTrunks)if(t.variety<15&&(t.p-p).sqrMagnitude<t.crown*t.crown*2.2f)crowns++;
                        var at=YardPoint(p,out _);
                        if(crowns>0&&!YardFloored(p,at.y))litterMade.Add(new Cover{m=Lay(p,Valley.Hash01(lot.x,lot.y)*3600%360,Vector3.one*(.85f+.3f*Valley.Hash01(lot.y,lot.x))),mesh=PileId,pick=0});
                    }
                }
            }
            yardBuilt++;
            return new YardPatch{key=key,cell=cell,tile=tile,grass=grassMade.ToArray(),litter=litterMade.ToArray(),
                centre=YardPoint(centre,out _),beds=nearBeds.Count};
        }

        // ------------------------------------------------------------ drawing
        partial void NatureDraw(Camera cam){
            if(!yardReady)YardInit();
            Shader.SetGlobalVector("_PlantWind",new Vector4(Valley.Wind.x,Valley.Wind.z,Valley.Gust,0));
            Patches21Take();
            Grass9Draw(cam);
            bool under=New18.On(New18.Under)&&Under18Draw(cam);   // one switch: the plants of Under18.cs, or the old ferns below
            if(yardFailed||!(tufts||leafFall||groundLitter||houseBeds))return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            var eye=cam.transform.position;
            var look=cam.transform.forward;
            var flat=new Vector2(look.x,-look.z);
            var eyeMap=new Vector2(eye.x,-eye.z);
            if((eyeMap-yardEye).sqrMagnitude>12*12){yardHurry=45;}
            yardEye=eyeMap;
            float quality=Mathf.InverseLerp(.35f,1,Valley.Quality);
            float grassFar=Mathf.Lerp(8.5f,14.5f,quality),litterFar=Mathf.Lerp(18,30,quality);
            // High above the ground there is nothing to see of a few centimetres.
            float height=eye.y-Data.Height(eyeMap);
            if(height>18){YardBedsDraw(eye,cam);return;}
            var focus=eyeMap+(flat.sqrMagnitude>.01f?flat.normalized*3:Vector2.zero);
            if(houseBeds)PlantCells(eyeMap);
            // Make the missing patches, nearest first, within a time budget.
            yardClock.Restart();
            float budget=yardHurry>0?5f:.45f;
            bool workers=patches21&&yardHurry==0&&(yardCrew21==null||yardCrew21.missed<3);
            if(yardHurry>0)yardHurry--;
            int rings=Mathf.CeilToInt(litterFar/4);
            var home=Vector2Int.FloorToInt(focus/4);
            foreach(var entry in cellCover.Values){entry.used=false;foreach(var list in entry.lists)list?.Clear();}
            for(int ring=0;ring<=rings;ring++)
            for(int j=-ring;j<=ring;j++)for(int i=-ring;i<=ring;i+=Math.Abs(j)==ring?1:Math.Max(1,2*ring)){
                var key=home+new Vector2Int(i,j);
                var middle=(Vector2)key*4+Vector2.one*2;
                float gap=(middle-focus).magnitude;
                if(gap>litterFar+2.8f)continue;
                var cell=WorldData.Cell(middle);
                yardPatches.TryGetValue(key,out var patch);
                if(patch!=null&&(!active.TryGetValue(cell,out var now)||now.tile!=patch.tile)){yardPatches.Remove(key);patch=null;}
                if(patch==null){
                    if(workers){if(yardAsks21.Count<16&&YardCellReady(cell,eye))yardAsks21.Add((key,cell));continue;}
                    if(yardClock.Elapsed.TotalMilliseconds>budget||!YardCellReady(cell,eye))continue;
                    patch=yardPatches[key]=MakePatch(key,cell);
                }
                if(!Valley.Visible(patch.centre,4.6f))continue;
                if(!cellCover.TryGetValue(cell,out var cover))cellCover[cell]=cover=new CellCover{props=new MaterialPropertyBlock()};
                cover.used=true;
                if(gap-2.9f<grassFar)for(int n=0;n<patch.grass.Length;n++){
                    ref var item=ref patch.grass[n];
                    float dx=item.m.m03-focus.x,dz=-item.m.m23-focus.y,d=Mathf.Sqrt(dx*dx+dz*dz);
                    float keep=(grassFar-d)/(grassFar*.4f);
                    if(keep<=0||item.pick>quality*.35f+.65f)continue;
                    var m=item.m;
                    // Blades sink into the lawn's own colour: no edge to the tufted ground.
                    if(keep<1){if(item.pick>keep+.35f)continue;float k=keep*(2-keep);m.m01*=k;m.m11*=k;m.m21*=k;}
                    Queue(cover,item.mesh,m);
                    yardTufts++;
                }
                for(int n=0;n<patch.litter.Length;n++){
                    ref var item=ref patch.litter[n];
                    if(under&&item.mesh>=FernId&&item.mesh<ShrubId)continue;
                    float dx=item.m.m03-focus.x,dz=-item.m.m23-focus.y,d=Mathf.Sqrt(dx*dx+dz*dz);
                    if(d>litterFar)continue;
                    // Fewer pieces with distance, each shrinking as it goes.
                    float limit=Mathf.Clamp01((litterFar-d)/(litterFar*.55f))*(quality*.4f+.6f);
                    float keep=item.mesh==PileId||item.mesh>=RootId&&item.mesh<DriftId?limit*3:(limit-item.pick)*4;
                    if(keep<=0)continue;
                    var m=item.m;
                    if(keep<1){
                        m.m00*=keep;m.m10*=keep;m.m20*=keep;m.m01*=keep;m.m11*=keep;m.m21*=keep;m.m02*=keep;m.m12*=keep;m.m22*=keep;
                    }
                    Queue(cover,item.mesh,m);
                }
            }
            yardBuildMs+=yardClock.Elapsed.TotalMilliseconds;
            FlushCover();
            YardBedsDraw(eye,cam);
            if(yardPatches.Count>420){
                yardGone.Clear();
                foreach(var p in yardPatches)if(((Vector2)p.Key*4-focus).sqrMagnitude>(litterFar+14)*(litterFar+14))yardGone.Add(p.Key);
                foreach(var key in yardGone)yardPatches.Remove(key);
                yardGone.Clear();
                foreach(var c in trunkGrids.Keys)if(!active.ContainsKey(c))yardGone.Add(c);
                foreach(var c in yardGone){trunkGrids.Remove(c);cellCover.Remove(c);}
            }
            yardMs+=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            if(Valley.Testing&&++yardFrames==240){
                Debug.Log(FormattableString.Invariant($"AMHERST yardcover cpu {yardMs/yardFrames:F3} ms (build {yardBuildMs/yardFrames:F3}) patches {yardPatches.Count} made {yardBuilt} instances {yardDrawn/yardFrames} tufts {yardTufts/yardFrames} calls {yardDrawCalls/yardFrames}"));
                yardFrames=yardBuilt=yardDrawn=yardDrawCalls=yardTufts=0;yardMs=yardBuildMs=0;
            }
        }
        static void Queue(CellCover cover,int mesh,in Matrix4x4 m){
            (cover.lists[mesh]??=new List<Matrix4x4>(64)).Add(m);
        }
        void FlushCover(){
            foreach(var entry in cellCover){
                var cover=entry.Value;
                if(!cover.used||!active.TryGetValue(entry.Key,out var block)||block.baked==null)continue;
                var origin=WorldData.Origin(entry.Key);
                cover.props.SetTexture("_YardPage",block.baked);
                cover.props.SetVector("_YardCell",new Vector4(origin.x,origin.y,0,0));
                cover.props.SetColor("_YardWet",block.mat.GetColor("_BaseColor"));
                var bounds=new Bounds(block.bounds.center,new Vector3(160,230,160));
                for(int id=0;id<YardIds;id++){
                    var list=cover.lists[id];
                    if(list==null||list.Count==0)continue;
                    bool fern=id>=FernId&&id<ShrubId;
                    var args=new RenderParams(fern?fronds:coverMaterial){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,worldBounds=bounds};
                    if(!fern)args.matProps=cover.props;
                    var mesh=fern?models[frondStart+id-FernId]:coverMeshes[id];
                    for(int start=0;start<list.Count;start+=buffer.Length){
                        int count=Mathf.Min(buffer.Length,list.Count-start);
                        list.CopyTo(start,buffer,0,count);
                        Graphics.RenderMeshInstanced(args,mesh,0,buffer,count);
                        yardDrawCalls++;
                    }
                    yardDrawn+=list.Count;
                }
            }
        }

        // ------------------------------------------------------------ foundation planting
        // One record cell a frame: shrubs and mulch along the fronts of its houses.
        void PlantCells(Vector2 eye){
            if(fabric==null)return;
            var home=WorldData.Cell(eye);
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                var key=home+new Vector2Int(i,j);
                if(!active.ContainsKey(key)||!fabricLive.TryGetValue(key,out var live)||!live.nearMesh||live.groups==null)continue;
                if(cellBeds.TryGetValue(key,out var made)&&made.source==live.nearMesh)continue;
                var bed=bedsJob21;
                if(bed==null||bed.key!=key||bed.block!=active[key]||bed.source!=live.nearMesh){
                    bed=bedsJob21=new BedsJob21{key=key,block=active[key],source=live.nearMesh};
                    for(int k=0;k<3;k++)brushBounds21[k]=models[brushStart+k].bounds;
                    bed.steps=PlantHouses(key,bed.block,live.groups,bed.items);
                }
                if(!bed.done){
                    if(patches21&&yardHurry==0&&(yardCrew21==null||yardCrew21.missed<3))return;
                    while(bed.steps.MoveNext()){}
                }
                bedsJob21=null;
                cellBeds[key]=new CellBeds{source=live.nearMesh,items=bed.items};
                // Patches made before the beds would have grass in them.
                yardGone.Clear();
                foreach(var p in yardPatches)if(p.Value.cell==key)yardGone.Add(p.Key);
                foreach(var k in yardGone)yardPatches.Remove(k);
                return;
            }
        }
        // In steps of one house, so that a worker can stop between them (Patches21.cs).
        IEnumerator<int> PlantHouses(Vector2Int cell,Block block,FabricGroup[] groups,List<Planting> made){
            if(!fabric.cells.TryGetValue(cell,out var page))yield break;
            var tile=block.tile;
            var origin=WorldData.Origin(cell);
            var doors=new List<(Vector2 p,float half,bool front)>();
            var windows=new List<Vector2>();
            var shops=new List<Vector2>();
            var flights=new List<(Vector2 centre,Vector2 u,Vector2 v)>();
            foreach(var group in groups){
                yield return 0;
                var name=fabric.kits[group.kit].name;
                if(name.StartsWith("steps_",StringComparison.Ordinal)||name=="bulkhead_door"||name.StartsWith("entry_",StringComparison.Ordinal)){
                    Vector3 low=Vector3.positiveInfinity,high=Vector3.negativeInfinity;
                    foreach(var corner in fabric.kits[group.kit].lods[0].position){low=Vector3.Min(low,corner);high=Vector3.Max(high,corner);}
                    var mid=(low+high)*.5f;var ext=(high-low)*.5f;
                    foreach(var m in group.poses){
                        Vector3 o=m.MultiplyPoint3x4(new Vector3(mid.x,0,mid.z)),u=m.MultiplyVector(new Vector3(ext.x,0,0)),v=m.MultiplyVector(new Vector3(0,0,ext.z));
                        flights.Add((new Vector2(o.x,-o.z),new Vector2(u.x,-u.z),new Vector2(v.x,-v.z)));
                    }
                }
                float half=fabric.kits[group.kit].width*.5f;
                bool door=name.StartsWith("door_",StringComparison.Ordinal),other=name.StartsWith("garage_",StringComparison.Ordinal)||name.StartsWith("steps_",StringComparison.Ordinal)||name=="bulkhead_door"||name.StartsWith("entry_",StringComparison.Ordinal);
                bool window=name.StartsWith("win_",StringComparison.Ordinal),shop=name.StartsWith("storefront",StringComparison.Ordinal)||name=="dock_door"||name=="curtain_panel";
                if(!(door||other||window||shop))continue;
                foreach(var m in group.poses){
                    var p=new Vector2(m.m03,-m.m23);
                    if(shop){shops.Add(p);continue;}
                    if(window){if(m.m13-Data.Height(p)<2.6f)windows.Add(p);continue;}
                    float scaled=half*Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20);
                    doors.Add((p,scaled,door&&name!="door_patio"&&m.m13-Data.Height(p)<2.6f));
                }
            }
            for(int b=0;b<page.count;b++){
                yield return 1;
                var house=fabric.buildings[page.first+b];
                var ring=house.ring;
                var size=house.hi-house.lo;
                var middle=(house.lo+house.hi)*.5f;
                if(ring.Length<3||size.x*size.y<45||size.x*size.y>520||InYards(middle)||FittedLots(middle)||KerbsideProps.Urban(middle))continue;
                bool shopfront=false;
                foreach(var s in shops)if(house.Holds(s,.6f)){shopfront=true;break;}
                if(shopfront)continue;
                float area=0;
                for(int i=0,j=ring.Length-1;i<ring.Length;j=i++)area+=ring[j].x*ring[i].y-ring[i].x*ring[j].y;
                // The front wall: the one with a door that looks most towards the street.
                var road=Data.Nearest(tile,middle);
                var street=(road.point-middle).normalized;
                Vector2 facing=default,doorAt=default;float best=.2f;
                foreach(var door in doors){
                    if(!door.front||!house.Holds(door.p,.7f))continue;
                    float closest=9;Vector2 normal=default;
                    for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                        Vector2 a=ring[j],ab=ring[i]-a;
                        float d=(door.p-a-ab*Mathf.Clamp01(Vector2.Dot(door.p-a,ab)/Mathf.Max(.001f,ab.sqrMagnitude))).magnitude;
                        if(d<closest){closest=d;normal=new Vector2(ab.y,-ab.x).normalized*(area>0?1:-1);}
                    }
                    float toward=Vector2.Dot(normal,street);
                    if(toward>best){best=toward;facing=normal;doorAt=door.p;}
                }
                if(best<=.2f)continue;
                var spots=new List<(Vector2 p,float tall)>();
                GatherSolid(cell,house.lo-Vector2.one*3,house.hi+Vector2.one*3);
                bool road6=road.distance-road.width<20;
                for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                    Vector2 a=ring[j],ab=ring[i]-a;
                    float length=ab.magnitude;
                    if(length<1.5f)continue;
                    var normal=new Vector2(ab.y,-ab.x).normalized*(area>0?1:-1);
                    // Walls in the front plane, or set back from the door a little.
                    float depth=Vector2.Dot(a-doorAt,facing);
                    if(Vector2.Dot(normal,facing)<.92f||depth< -4.5f||depth>2.5f)continue;
                    int count=Mathf.FloorToInt((length-.5f)/1.15f)+1;
                    for(int k=0;k<count;k++){
                        float along=count==1?length*.5f:.45f+(length-.9f)*k/(count-1);
                        var p=a+ab/length*along+normal*.62f;
                        bool clear=true;
                        foreach(var door in doors){
                            var d=door.p-p;
                            float side=Mathf.Abs(d.x*normal.y-d.y*normal.x),out_=Mathf.Abs(Vector2.Dot(d,normal));
                            if(side<door.half+(door.front?1:.75f)&&out_<3.5f){clear=false;break;}
                        }
                        if(!clear||YardHouse(p,.3f))continue;
                        var at=YardPoint(p,out _);
                        if(YardFloored(p,at.y)||YardFloored(p+normal*.5f,at.y))continue;
                        if(YardPaved(tile,p,p-origin,.45f,road6)||YardPaved(tile,p,p+normal*.6f-origin,.2f,road6))continue;
                        float tall=.95f+.45f*Valley.Hash01(p.x,p.y,21);
                        foreach(var w in windows)if((w-(p-normal*.62f)).sqrMagnitude<1.1f*1.1f){tall=.68f+.22f*Valley.Hash01(p.x,p.y,22);break;}
                        spots.Add((p,tall));
                    }
                }
                if(spots.Count<3)continue;
                // Grown together in groups with a gap here and there, never a row of equal balls.
                int shrubs=Mathf.Min(spots.Count,3);
                var chosen=new bool[spots.Count];
                for(int k=0;k<shrubs;k++)chosen[Mathf.RoundToInt(k*(spots.Count-1f)/(shrubs-1))]=true;
                for(int k=0;k<spots.Count;k++)if(Valley.Hash01(spots[k].p.x,spots[k].p.y,27)<.62f)chosen[k]=true;
                int kind=(int)(Valley.Hash01(middle.x,middle.y,23)*2.999f);
                for(int k=0;k<spots.Count;k++){
                    var (p,tall)=spots[k];
                    float turn=Valley.Hash01(p.x,p.y,24)*360,wide=1.05f+.55f*Valley.Hash01(p.x,p.y,25);
                    var along=new Vector2(-facing.y,facing.x);
                    var item=new Planting{p=p,bed=Lay(p,Mathf.Atan2(along.y,along.x)*Mathf.Rad2Deg,new Vector3(1,1,.82f),.004f),mesh=-1};
                    if(chosen[k]){
                        item.mesh=(kind+(k%3==2?1:0))%3;
                        var mesh=brushBounds21[item.mesh];
                        float up=(tall+.06f)/Mathf.Max(.1f,mesh.max.y),out_=Mathf.Min(wide,tall*1.35f)/Mathf.Max(.1f,Mathf.Max(mesh.size.x,mesh.size.z));
                        var set=p+along*(.5f*Valley.Hash01(p.x,p.y,28)-.25f)+facing*(.22f*Valley.Hash01(p.x,p.y,29));
                        item.shrub=Matrix4x4.TRS(YardPoint(set,out _)+Vector3.down*.06f,Quaternion.Euler(0,turn,0),new Vector3(out_,up,out_));
                        // Its outermost leaves stay .4 m from every way in.
                        if(!ShrubClear(tile,set,set-origin,Mathf.Min(wide,tall*1.35f)*.5f+.4f,road6,flights,doors))item.mesh=-1;
                    }
                    made.Add(item);
                }
            }
        }
        bool ShrubClear(WorldData.Tile tile,Vector2 p,Vector2 local,float clear,bool road,
            List<(Vector2 centre,Vector2 u,Vector2 v)> flights,List<(Vector2 p,float half,bool front)> doors){
            foreach(var f in flights){
                var d=p-f.centre;
                float a=f.u.magnitude,b=f.v.magnitude;
                float x=Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,f.u))/Mathf.Max(a,.01f)-a),y=Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,f.v))/Mathf.Max(b,.01f)-b);
                if(x*x+y*y<clear*clear)return false;
            }
            foreach(var door in doors)if((door.p-p).magnitude<door.half+clear)return false;
            // Porch floors, decks and the stone flights drawn into the shells.
            for(int i=0;i<nearFloors.Count;i++){
                Vector3 s=nearFloors[i],t=nearFloors[i%3==2?i-2:i+1];
                Vector2 a=new Vector2(s.x,-s.z),ab=new Vector2(t.x,-t.z)-a;
                if((p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,1e-6f))).sqrMagnitude<clear*clear)return false;
            }
            if(YardPaved(tile,p,local,0,road))return false;
            for(int ring=1;ring<=3;ring++)for(int k=0;k<12;k++){
                float a=k*.5236f,r=clear*ring/3;
                var d=new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
                if(YardPaved(tile,p+d,local+d,0,road))return false;
            }
            return true;
        }
        void YardBedsDraw(Vector3 eye,Camera cam){
            if(!houseBeds||coverMeshes==null)return;
            int beds=0;
            if(shrubLeaves==null){shrubLeaves=new Material(foliage);shrubLeaves.SetColor("_BaseColor",new Color(.60f,.68f,.52f));}
            if(plants13)foreach(var entry in cellBeds){
                if(!active.TryGetValue(entry.Key,out var block)||!GeometryUtility.TestPlanesAABB(planes,block.bounds))continue;
                foreach(var item in entry.Value.items){
                    if(item.mesh<0)continue;
                    float dx=item.shrub.m03-eye.x,dy=item.shrub.m13-eye.y,dz=item.shrub.m23-eye.z;
                    if(dx*dx+dz*dz<110*110&&Valley.Visible(new Vector3(item.shrub.m03,item.shrub.m13,item.shrub.m23),1))Flora13Bed(item.mesh,item.p,item.shrub,dx*dx+dy*dy+dz*dz);
                }
            }
            else for(int shrub=0;shrub<3;shrub++){
                int n=0;
                foreach(var entry in cellBeds){
                    if(!active.TryGetValue(entry.Key,out var block)||!GeometryUtility.TestPlanesAABB(planes,block.bounds))continue;
                    foreach(var item in entry.Value.items){
                        if(item.mesh!=shrub||n>=buffer.Length)continue;
                        float dx=item.shrub.m03-eye.x,dz=item.shrub.m23-eye.z;
                        if(dx*dx+dz*dz<110*110&&Valley.Visible(new Vector3(item.shrub.m03,item.shrub.m13,item.shrub.m23),1))buffer[n++]=item.shrub;
                    }
                }
                if(n>0)Graphics.RenderMeshInstanced(new RenderParams(shrubLeaves){shadowCastingMode=ShadowCastingMode.On,receiveShadows=true},models[brushStart+shrub],0,buffer,n);
            }
            foreach(var entry in cellBeds){
                if(!active.TryGetValue(entry.Key,out var block)||!GeometryUtility.TestPlanesAABB(planes,block.bounds))continue;
                if(beds>=buffer.Length)break;
                foreach(var item in entry.Value.items){
                    float dx=item.bed.m03-eye.x,dz=item.bed.m23-eye.z;
                    if(beds<buffer.Length&&dx*dx+dz*dz<90*90&&Valley.Visible(new Vector3(item.bed.m03,item.bed.m13,item.bed.m23),1))buffer[beds++]=item.bed;
                }
            }
            if(beds>0)Graphics.RenderMeshInstanced(new RenderParams(coverMaterial){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true},coverMeshes[MulchId],0,buffer,beds);
        }
    }
}
