using System.Collections.Generic;
using UnityEngine;

// Ferns, nettles and clover between the grass and the trees.
// They are kept and drawn as the grass is: Plants18 in Grass18.cs. Resources/Yard/Under18.hlsl is the shader part.
// Never on mown lawns, roads, paths, beds, floors or water: Grass9Look and Grass9Clear decide, as for the grass.
//
// The models and their picture are made from "Fern 02", "Nettle Plant" and "Shrub Sorrel 01" of Poly Haven
// (polyhaven.com), which are CC0: free to copy, change and publish. Sorrel leaves, without the flowers, stand in for clover.
namespace Amherst {
    public sealed partial class Neighborhood {
        const int Under18Fern=0,Under18Nettle=1,Under18Clover=2,Sapling40=3,Branch40=4,Log40=5,
            Woods156Fern=6,Woods156Sapling=7,Woods156Branch=8,Under18Kinds=9;
        static readonly string[] under18Names={"Fern","Nettle","Clover"};
        // Height of each model file in metres, in case an importer setting ever changes its size.
        static readonly float[] under18Tall={.426f,.805f,.089f};
        static readonly int[] under18Caps={44,24,64,4,4,4,16,8,4};     // the most in a patch of 8 m
        bool under18Ready,under18Failed;
        Material under18Material;
        Plants18 under18;
        readonly float[] under18Unit=new float[Under18Kinds];

        bool Under18Init(){
            under18Ready=true;
            var template=Resources.Load<Material>("Yard/Under18");
            string missing=template==null||!template.shader||!template.shader.isSupported||!SystemInfo.supportsComputeShaders?" Under18.mat or shader/compute support":"";
            var meshes=new Mesh[Under18Kinds*2];
            for(int kind=0;kind<under18Names.Length;kind++)for(int far=0;far<2;far++){
                string name="Under18"+under18Names[kind]+(far>0?"Far":"Near");
                var found=Resources.LoadAll<Mesh>("Yard/"+name);
                if(found.Length==0)missing+=" "+name;else meshes[kind*2+far]=found[0];
            }
            if(missing!=""){under18Failed=true;Debug.LogError("AMHERST under18 unavailable. Missing:"+missing);return false;}
            under18Material=new Material(template);
            // Reuse the low fern and both woody silhouettes for the forest interior.
            under18=new Plants18(this,"under18",under18Material,new[]{39f,30f,30f,38f,22f,52f,98f,98f,94f},under18Caps,8,14,.5f,.2,Under18Place);
            for(int id=Sapling40*2;id<Woods156Fern*2;id++)meshes[id]=WoodMesh40(id/2,id%2);
            meshes[Woods156Fern*2]=meshes[Woods156Fern*2+1]=meshes[Under18Fern*2+1];
            System.Array.Copy(meshes,Sapling40*2,meshes,Woods156Sapling*2,4);
            for(int id=0;id<meshes.Length;id++){under18.meshes[id]=meshes[id];under18.weight[id]=(int)(meshes[id].GetIndexCount(0)/3);}
            for(int kind=0;kind<under18Names.Length;kind++)under18Unit[kind]=under18Tall[kind]/Mathf.Max(.001f,meshes[kind*2].bounds.size.y);
            Debug.Log("AMHERST under18 ready");
            return true;
        }
        // Only the generated meshes belong to us.
        void Under18Release(){
            if(under18!=null)for(int i=Sapling40*2;i<Woods156Fern*2;i++)Destroy(under18.meshes[i]);
            under18?.Release();
            if(under18Material)Destroy(under18Material);
            under18=null;under18Failed=true;
        }
        void Under18Draw(Camera cam){
            if(!under18Ready)Under18Init();
            if(under18Failed)return;
            Grass9Globals();
            under18.Draw(cam);
        }

        // Two silhouettes per kind. The patch keeps its choice at every distance.
        static Mesh WoodMesh40(int kind,int variant){
            var points=new List<Vector3>();
            var uv=new List<Vector2>();
            var faces=new List<int>();
            var up=Vector3.up;
            void Face(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
            // A narrow strip of dry stem at the foot of the nettle atlas.
            void Limb(Vector3 a,Vector3 b,float root,float tip,int sides){
                var axis=(b-a).normalized;
                var x=Vector3.Cross(axis,Vector3.forward).normalized;
                var z=Vector3.Cross(axis,x);
                int start=points.Count;
                for(int i=0;i<sides;i++){
                    float angle=i*6.283185f/sides;
                    var outwards=x*Mathf.Cos(angle)+z*Mathf.Sin(angle);
                    points.Add(a+outwards*root);
                    points.Add(b+outwards*tip+axis*(tip*(i%3)*.34f));
                    float v=.023f+.008f*(i%3);
                    uv.Add(new Vector2(.626f,v));uv.Add(new Vector2(.678f,v));
                    int j=start+2*i,k=start+2*((i+1)%sides);
                    Face(j,k,j+1);Face(j+1,k,k+1);
                    if(i>0&&i<sides-1){Face(start,k,j);Face(start+1,j+1,k+1);}
                }
            }
            if(kind==Sapling40){
                var bend=new Vector3(.07f,.61f,0);
                Limb(Vector3.zero,bend,.029f,.017f,5);
                Limb(bend,new Vector3(-.04f,1.31f,0),.018f,.005f,4);
                for(int i=0;i<7+variant;i++){
                    float t=i/8f,angle=i*(2.4f+.32f*variant);
                    var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var side=Vector3.Cross(dir,up);
                    var basePt=bend+new Vector3(-.11f*t,.7f*t-.11f,0);
                    var end=basePt+dir*(.36f-.24f*t)+up*(.11f+.12f*t);
                    Limb(basePt,end,.011f,.004f,3);
                    for(int j=-1;j<=1;j++){
                        var foot=end-(j==0?Vector3.zero:dir*.09f);
                        var along=(dir+side*j+up*(.3f+.22f*Mathf.Sin(i+j))).normalized;
                        var width=Vector3.Cross(along,up).normalized*.069f;
                        var mid=foot+along*.125f+up*.033f;
                        int q=points.Count;
                        points.Add(foot);points.Add(mid+width);points.Add(foot+along*.24f);points.Add(mid-width);
                        uv.Add(new Vector2(.776f,.92f));uv.Add(new Vector2(.764f,.874f));
                        uv.Add(new Vector2(.776f,.816f));uv.Add(new Vector2(.786f,.874f));
                        Face(q,q+1,q+2);Face(q,q+2,q+3);
                    }
                }
            }else{
                bool log=kind==Log40;
                float r=log?.137f:.041f,h=r*.66f,sign=variant==0?1:-1;
                var elbow=new Vector3(.04f,h,.06f*sign);
                int sides=log?8:5;
                Limb(new Vector3(-1,h,0),elbow,r,r*.88f,sides);
                Limb(elbow,new Vector3(.94f,h,-.05f*sign),r*.91f,r*(log?.72f:.24f),sides);
                Limb(elbow,new Vector3(log?.18f:.6f,h+.16f,(log?.19f:.47f)*sign),r*.57f,r*.21f,4);
                Limb(new Vector3(-.44f,h,.03f*sign),new Vector3(-.24f,h+.1f,-.27f*sign),r*.45f,r*.14f,4);
                if(log)for(int i=0;i<3;i++){
                    var p=new Vector3(.86f,h+.045f*i,(i-1)*.048f);
                    Limb(p,p+new Vector3(.15f+.052f*((i+variant)%3),.022f,0),.035f,.008f,3);
                }
            }
            var mesh=new Mesh{name="Underwood "+kind+"-"+variant};
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();mesh.UploadMeshData(true);
            return mesh;
        }

        void WoodPlace40(Vector2Int cell,Block block,Vector2 lo,bool wild){
            float pick=Valley.Hash01(lo.x,lo.y,403);
            if(pick>=.64f)return;
            int kind=pick<.22f||pick>=.38f?Sapling40:pick<.37f?Branch40:Log40;
            float size=.68f+.47f*Valley.Hash01(lo.x,lo.y,404);
            float turn=6.283185f*Valley.Hash01(lo.x,lo.y,405);
            var p=lo+Vector2.one*.4f+new Vector2(Valley.Hash01(lo.x,lo.y,406),Valley.Hash01(lo.x,lo.y,407))*3.2f;
            var tile=block.tile;
            if(kind==Branch40){
                // A short broken fork catches in the leaf drift beside a trunk.
                float best=2.2f*2.2f;
                Vector2 closest=default;
                foreach(var trunk in nearTrunks){
                    float d=(trunk.p-p).sqrMagnitude;
                    if(d>=best)continue;
                    best=d;
                    closest=trunk.p+(p-trunk.p).normalized*(trunk.girth+.54f);
                }
                if(best>=2.2f*2.2f)return;
                p=closest;
                size*=.38f;
            }
            if(!Under18Woods(tile,p)||DealerLot78.ClearPlants124(p))return;
            float depth=Verge17(tile,p);
            if(depth<(kind==Log40?4:1.2f))return;
            if(kind==Sapling40){
                if(pick>=.38f){
                    if(Plants147Edge(p,depth)<.32f)return;
                    size*=.49f;
                }else{
                    if(pick>.105f&&depth>7&&!WoodEdge40(tile,p))return;
                    size*=.76f;
                }
            }
            var root=YardPoint(p,out var normal);
            if(normal.y<.87f)return;
            float sx=-normal.x/normal.y,sz=-normal.z/normal.y;
            // Turn18 rotates toward negative world z. Keep the whole footprint inside the gathered square.
            var axis=new Vector2(Mathf.Cos(turn),Mathf.Sin(turn));
            int steps=kind==Sapling40?0:5;
            float margin=kind==Log40?.46f:kind==Branch40?.29f:.73f;
            for(int i=-steps;i<=steps;i++){
                var delta=axis*(i*.23f*size);
                var q=p+delta;
                if(Mathf.Abs(q.x-lo.x-2)>1.99f||Mathf.Abs(q.y-lo.y-2)>1.99f||
                    !Under18Woods(tile,q)||Grass9Look(tile,q,true,wild)!=Grass9Woods||
                    Rally21.Near(q,2,out _)||!Grass9Clear(block,cell,q,true,margin)||YardHouse(q,1.5f))return;
                if(Mathf.Abs(YardPoint(q,out _).y-root.y-sx*delta.x+sz*delta.y)>(kind==Branch40?.017f:.05f))return;
            }
            under18.Add(kind,new Tuft18{at=root,turn=turn,slopeX=sx,slopeZ=sz,high=size,own=Valley.Hash01(lo.x,lo.y,408)});
        }

        // Four staggered fans per full square. Let young trees take the dampest pockets.
        void Woods156Floor(Block block,Vector2Int cell,Vector2 lo,bool wild){
            var tile=block.tile;
            float drift=Mathf.PerlinNoise(lo.x*.083f+71,lo.y*.083f+139);
            if(drift<.28f)return;
            int fans=drift>.43f?4:2;
            int young=drift>.56f?2:0;
            bool fallen=Valley.Hash01(lo.x,lo.y,1564)<.23f;
            for(int i=0;i<fans+young+(fallen?1:0);i++){
                int kind=i<fans?Woods156Fern:i<fans+young?Woods156Sapling:Woods156Branch;
                float x=lo.x+i*.125f,y=lo.y;
                float own=Valley.Hash01(x,y,1565),turn=6.283185f*Valley.Hash01(x,y,1566);
                var p=lo+new Vector2(Valley.Hash01(x,y,1567),Valley.Hash01(x,y,1568));
                if(kind==Woods156Fern){
                    int slot=(i+Mathf.FloorToInt(4*Valley.Hash01(lo.x,lo.y,1569)))%4;
                    p=lo+new Vector2(2*(slot&1)+.4f,2*(slot>>1)+.4f)+(p-lo)*1.2f;
                }else p=lo+Vector2.one*.85f+(p-lo)*2.3f;
                if(!Under18Woods(tile,p)||Woods156Clearing(p)||DealerLot78.ClearPlants124(p)||Grass9Look(tile,p,true,wild)!=Grass9Woods||
                    Rally21.Near(p,2,out _)||Data.rural.TrackRoot(tile,p)||!Grass9Clear(block,cell,p,true,1.1f)||YardHouse(p,2))continue;
                var at=YardPoint(p,out var n);
                if(n.y<.85f)continue;
                float sx=-n.x/n.y,sz=-n.z/n.y;
                float size=kind==Woods156Fern?(1.52f+.68f*own)*under18Unit[Under18Fern]:.81f+.65f*own;
                if(kind==Woods156Branch){
                    size=.52f+.26f*own;
                    var d=new Vector2(Mathf.Cos(turn),Mathf.Sin(turn))*size;
                    float rise=sx*d.x-sz*d.y;
                    if(Mathf.Abs(YardPoint(p+d,out _).y-at.y-rise)>.035f||Mathf.Abs(YardPoint(p-d,out _).y-at.y+rise)>.035f)continue;
                }
                under18.Add(kind,new Tuft18{at=at,turn=turn,slopeX=sx,slopeZ=sz,high=size,own=own});
            }
        }

        static bool Under18Woods(WorldData.Tile tile,Vector2 p){byte a=((Color32)tile.At(p)).a;return a==9||a==10||a==13;}
        // Read through tile seams instead of stretching the last row of trees.
        bool OpenSide40(WorldData.Tile tile,Vector2 p){
            var cell=WorldData.Cell(p);
            if(cell!=tile.cell){
                if(!active.TryGetValue(cell,out var neighbor))return false;
                tile=neighbor.tile;
            }
            return !Under18Woods(tile,p);
        }
        bool WoodEdge40(WorldData.Tile tile,Vector2 p){
            const float d=4.24264f;
            return OpenSide40(tile,p+new Vector2(6,0))||OpenSide40(tile,p-new Vector2(6,0))||
                OpenSide40(tile,p+new Vector2(0,6))||OpenSide40(tile,p-new Vector2(0,6))||
                OpenSide40(tile,p+new Vector2(d,d))||OpenSide40(tile,p-new Vector2(d,d))||
                OpenSide40(tile,p+new Vector2(d,-d))||OpenSide40(tile,p-new Vector2(d,-d));
        }
        // The land map often ends the woods a few yards short of the shoulder.
        static bool Plants150Shoulder(WorldData.Tile tile,Vector2 p,Vector2 outward,bool woods){
            if(woods)return true;
            var c=tile.At(p);
            return c.r==146&&c.g==155&&Under18Woods(tile,p+outward*4);
        }
        // Use the same footprint as the ground cover.
        float Plants147Edge(Vector2 p,float gap){
            if(gap<.7f||gap>11)return 0;
            // The open slope needs cover before the first trunk enters the search radius.
            return GroundCut.Plants147Drift(p)*GroundCut.Plants147Band(gap);
        }
        // One 4 m square: every half metre a plant may stand, where its kind grows in a group.
        void Under18Place(Vector2Int key,Vector2Int cell){
            var block=active[cell];
            var tile=block.tile;
            var lo=(Vector2)key*4;var centre=lo+Vector2.one*2;
            GatherSolid(cell,lo,lo+Vector2.one*4);
            GatherTrunks(centre);
            var nearest=Data.Nearest(tile,centre);
            bool road=nearest.distance-nearest.width<9,wild=Grass9Around(cell,centre),lake=Data.lakes.Nearby(cell);
            float gap=nearest.distance-nearest.width;
            var outward=(centre-nearest.point).normalized;
            bool interior=gap>13&&Under18Woods(tile,centre)&&!WoodEdge40(tile,centre)&&!Woods156Clearing(centre);
            if(under18.lush)WoodPlace40(cell,block,lo,wild);
            if(interior){
                Woods156Floor(block,cell,lo,wild);
                // Only waterside nettles and clover can still qualify this far from an edge.
                if(!lake)return;
            }
            // A quarter of the patch's limit for each of its squares.
            bool lush=under18.lush;
            int ferns=lush?under18Caps[Under18Fern]/4:5,nettles=under18Caps[Under18Nettle]/4,clovers=under18Caps[Under18Clover]/4;
            for(int n=0;n<64;n++){
                // In mixed order, so a full square is not full on one side only.
                int spot=n*37%64;
                float gx=lo.x+(spot&7)*.5f,gy=lo.y+(spot>>3)*.5f;
                var p=new Vector2(gx+.5f*Valley.Hash01(gx,gy,190),gy+.5f*Valley.Hash01(gx,gy,191));
                float roll=Valley.Hash01(gx,gy,192);
                bool woods=Under18Woods(tile,p);
                float depth=gap+Vector2.Dot(p-centre,outward);
                bool strip=lush&&depth>.7f&&depth<11&&Plants150Shoulder(tile,p,outward,woods);
                float drift=strip&&roll<.76f?Plants147Edge(p,depth):0;
                bool rim=lush&&woods&&roll<.4f&&depth>=11&&WoodEdge40(tile,p);
                bool fern=!interior&&ferns>0&&(strip?roll<.39f*drift:
                    roll<(rim?.35f:lush&&woods?.20f:.13f)&&Mathf.PerlinNoise(p.x*.13f+211,p.y*.13f+37)>(rim?.32f:lush?.38f:.5f));
                bool nettle=!fern&&nettles>0&&roll<.4f&&Mathf.PerlinNoise(p.x*.17f+83,p.y*.17f+149)>.62f;
                bool clover=!fern&&!nettle&&clovers>0&&(strip?roll<.76f*drift:
                    roll>.25f&&Mathf.PerlinNoise(p.x*.29f+17,p.y*.29f+251)>.57f);
                if(!fern&&!nettle&&!clover)continue;
                int look=Grass9Look(tile,p,road,wild);
                if(look==Grass9Mown)continue;
                bool edge=rim||Under18Woods(tile,p+new Vector2(4,0))!=woods||Under18Woods(tile,p-new Vector2(4,0))!=woods||
                    Under18Woods(tile,p+new Vector2(0,4))!=woods||Under18Woods(tile,p-new Vector2(0,4))!=woods;
                // Metres from the water of a pond.
                bool bank=lake&&Data.lakes.Distance(p)>-5;
                int kind;float margin,size;
                float own=Valley.Hash01(gx,gy,193);
                if(fern){
                    if(!strip&&!woods&&!edge)continue;
                    kind=Under18Fern;size=strip?.92f+.48f*own:lush&&woods?.73f+.54f*own:.6f+.5f*own;margin=Mathf.Max(.55f,.5f*size);
                }else if(nettle){
                    if(!edge&&!bank&&look!=Grass9Verge)continue;
                    kind=Under18Nettle;margin=.4f;size=.7f+.45f*own;
                }else{
                    if(!strip&&look!=Grass9Verge&&!bank&&!(edge&&!woods))continue;
                    kind=Under18Clover;margin=.25f;size=(strip?1.32f:.85f)+.55f*own;
                }
                if(lush&&Rally21.Near(p,margin,out _)||!Grass9Clear(block,cell,p,road,margin)||kind!=Under18Clover&&YardHouse(p,1.5f))continue;
                if(kind==Under18Fern)ferns--;else if(kind==Under18Nettle)nettles--;else clovers--;
                var at=YardPoint(p,out var normal);
                under18.Add(kind,new Tuft18{at=at,turn=6.28318f*Valley.Hash01(gx,gy,194),slopeX=-normal.x/normal.y,slopeZ=-normal.z/normal.y,
                    high=size*under18Unit[kind],own=Valley.Hash01(gx,gy,195)});
            }
        }
    }
}
