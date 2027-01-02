using System;
using System.Threading.Tasks;
using Unity.Mathematics;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The ridge worker changes the set of pages. A page is immutable
        // after publication. Rendering only needs a pointer swap and never
        // waits for tree placement in the middle of a drive.
        const int ForestRadius=15;
        const float FirstWood=336,FullWood=429,LastWood=1980,ThinWood=1590;
        sealed class Stand {
            public Bounds box;
            public int count;
            public Matrix4x4[][] groups;
        }
        sealed class Forest {
            public readonly Dictionary<Vector2Int,Stand> pages=new Dictionary<Vector2Int,Stand>(1024);
            public int count,reused;
        }
        byte[] woodland;
        readonly Mesh[] profiles=new Mesh[8];
        sealed class RidgeTrees {
            internal FarPiece18 piece;
            internal Vector3[] full, vertices, roots;
            internal Vector3 eye;
            internal bool whole;
        }
        readonly Dictionary<Stand,RidgeTrees> ridgeTrees=new();
        readonly List<Stand> ridgeRetired=new();
        readonly List<(float order,Stand stand,bool whole)> ridgeUpdates=new();
        FarStore18 ridgeTreeStore;
        Vector3 previousRidgeEye;
        Forest renderedForest;
        const int CrownVertices=12,RidgeUploads=18;
        Material ridgeLeaves;
        Material[] ridgeCoat;
        Forest forest=new Forest(),preparedForest;

        // Two bent, intersecting views of each branching structure. Normals
        // follow a continuous crown independent of the direction of travel.
        static Mesh Profile(int family){
            var p=new Vector3[CrownVertices];var n=new Vector3[CrownVertices];var tex=new Vector2[CrownVertices];
            var tris=new int[24];int o=0;
            if(family==3||family==4)family-=3;      // the picture's ochre and red crowns: the trees in town are green
            for(int side=0;side<2;side++){
                int id=family+side*8;
                var axis=side==0?Vector3.right:Vector3.forward;
                var bend=side==0?Vector3.forward:Vector3.left;
                for(int u=0;u<=2;u++){
                    int a=side*6+u*2;
                    for(int k=0;k<2;k++){
                        float q=u-1;
                        p[a+k]=q*.5f*axis+Vector3.up*(k-.09f)+bend*(.091f*(u==1?-1:1)*(k==0?-.5f:1));
                        n[a+k]=(axis*(q*.58f)+Vector3.up*(k==0?.48f:1)+bend*.075f).normalized;
                        tex[a+k]=new Vector2((id%4+.005f+.495f*u)/4,(3-id/4+.005f+.99f*k)/4);
                    }
                    if(u==0)continue;
                    tris[o++]=a-2;tris[o++]=a;tris[o++]=a+1;
                    tris[o++]=a+1;tris[o++]=a-1;tris[o++]=a-2;
                }
            }
            var mesh=new Mesh{name="Upland crown "+family,vertices=p,normals=n,uv=tex,triangles=tris};
            mesh.RecalculateTangents();
            return mesh;
        }
        void InitForest(bool render){
            var blob=Resources.Load<TextAsset>("ValleyTrees");
            woodland=blob.bytes;
            Resources.UnloadAsset(blob);
            if(woodland.Length!=8+218*150*288||System.BitConverter.ToUInt32(woodland,0)!=0x314b414f||
               System.BitConverter.ToUInt16(woodland,4)!=218||System.BitConverter.ToUInt16(woodland,6)!=150)
                throw new System.IO.InvalidDataException("Invalid valley woodland atlas");
            if(!render)return;
            ridgeLeaves=new Material(LeafMaterial());
            ridgeLeaves.SetTexture("_BaseMap",Resources.Load<Texture2D>("Woodline"));
            ridgeLeaves.SetFloat("_Smoothness",.072f);
            ridgeLeaves.SetVector("_Flora13Band",new Vector4(0,0,1,1));
            for(int i=0;i<profiles.Length;i++)profiles[i]=Profile(i);
            ridgeTreeStore=new FarStore18(transform,"Ridge forest",RidgeUploads);
            ridgeCoat=new[]{ridgeLeaves};
        }
        static uint CrownHash(int id){
            uint a=(uint)id;
            a^=a>>16;a*=0x7feb352d;a^=a>>15;a*=0x846ca68b;
            return a^(a>>16);
        }
        // Woods generates an immutable 288-byte page. Share it between the
        // horizon and near planting workers. Only lake cells enter the cache.
        readonly System.Collections.Concurrent.ConcurrentDictionary<Vector2Int,byte[]> lakeWoods=new();
        byte[] LakeWoodPage(Vector2Int cell){
            if(cell.y>=-59||Data.lake27==null)return null;
            if(lakeWoods.TryGetValue(cell,out var page))return page;
            page=Data.lake27.Woods(cell);
            return page==null?null:lakeWoods.GetOrAdd(cell,page);
        }
        // Nine adjacent 12 m patches describe a stand, including across page
        // boundaries. A missing crown contributes zero. Heights are in 40 cm
        // units and include the atlas's estimates outside the lidar survey.
        // Dither the transitions so neighboring stands mix at their edges.
        int WoodlandProfile(int x,int z,bool pine,byte[] current=null){
            int mass=0,left=Mathf.Max(0,x-1),right=Mathf.Min(218*12-1,x+1);
            for(int j=z-1;j<=z+1&&j<150*12;j++){
                // Floor keeps patch -1 in row 11 of the lake page immediately north of the atlas.
                int pageZ=Mathf.FloorToInt(j/12f),within=(j-pageZ*12)*12;
                for(int i=left;i<=right;i++){
                    int pageX=i/12,at=1+2*(within+i%12);
                    if(pageZ>=0)mass+=woodland[8+288*(218*pageZ+pageX)+at]&127;
                    else{
                        var page=current!=null&&pageX==x/12&&(uint)(z-pageZ*12)<12?
                            current:LakeWoodPage(new Vector2Int(pageX-72,pageZ-59));
                        if(page!=null)mass+=page[at]&127;
                    }
                }
            }
            // Full cover averages about 19 m for conifers and 17 m for
            // broadleaf. Keep open edges brighter and deep crowns darker.
            int shade=mass+(int)(CrownHash(z*2616+x)&63)-32;
            if(pine)return shade<426?6:7;
            return shade<345?5:shade<370?1:shade<395?0:2;
        }
        Stand PlantStand(Vector2Int cell,Span<(int profile,Matrix4x4 pose)> scratch,Span<int> sizes){
            int i=cell.x+72,j=cell.y+59;
            // The lake's cells north of the atlas bring a page of the same kind.
            var page=LakeWoodPage(cell);
            if(page==null&&((uint)i>=218||(uint)j>=150))return null;
            int start=page!=null?0:8+288*(i+218*j),count=0,mark=page!=null?288*(i+218*(150-j)):0;
            var woodland=page??this.woodland;
            var origin=WorldData.Origin(cell);
            bool shore=Data.lakes.Nearby(cell);
            float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
            for(int s=0;s<144;s++){
                int at=start+2*s,h=woodland[at+1];
                if(h==0)continue;
                int q=woodland[at];
                var spot=origin+new Vector2(s%12*12+(q&15)+.5f,s/12*12+(q>>4)+.5f);
                if(shore&&Data.lakes.Distance(spot)>-1.7f)continue;
                if(spot.x> -373&&spot.x< -10&&spot.y< -2810&&spot.y> -3141&&Data.controls.WaterDepth(spot)>-1.2f)continue;
                var p=Data.World(spot);
                var hash=CrownHash(at+mark);
                bool pine=(h&128)!=0;
                int type=WoodlandProfile(i*12+s%12,j*12+s/12,pine,page);
                float az=((hash>>8)&255)*.0245436926f;
                float height=(h&127)*.4f;
                float breadth=(pine?.72f:.94f)*(.88f+.27f*((hash>>16)&255)/255f)*Mathf.Clamp(10+height*.56f,13,25);
                // Sink only the roots to cover the 12 m surface interpolation.
                var scale=float3x3.Scale(breadth,height*1.15f+1.15f,breadth);
                scratch[count++]=(type,new float4x4(math.mul(float3x3.RotateY(az),scale),new float3(p.x,p.y-.78f,p.z)));
                sizes[type]++;
                lo=Mathf.Min(lo,p.y-8);hi=Mathf.Max(hi,p.y+height*1.2f+2);
            }
            if(count==0)return null;
            // Group the crowns by their atlas profile for the resident page mesh.
            var groups=new Matrix4x4[8][];
            for(int k=0;k<8;k++)if(sizes[k]>0)groups[k]=new Matrix4x4[sizes[k]];
            // Walk backwards so the counters return to zero for the next page.
            for(int k=count-1;k>=0;k--){
                ref readonly var tree=ref scratch[k];
                groups[tree.profile][--sizes[tree.profile]]=tree.pose;
            }
            return new Stand{count=count,groups=groups,box=new Bounds(new Vector3(origin.x+72,(lo+hi)*.5f,-origin.y-72),new Vector3(194,hi-lo,194))};
        }
        Forest PlanForest(Vector2Int cell){
            var next=new Forest();
            var old=forest;
            Span<(int profile,Matrix4x4 pose)> scratch=stackalloc (int,Matrix4x4)[144];
            Span<int> sizes=stackalloc int[8];sizes.Clear();
            for(int j=-ForestRadius;j<=ForestRadius;j++)for(int i=-ForestRadius;i<=ForestRadius;i++){
                if(i*i+j*j>ForestRadius*ForestRadius)continue;
                var key=cell+new Vector2Int(i,j);
                if(!old.pages.TryGetValue(key,out var stand))stand=PlantStand(key,scratch,sizes);
                else next.reused++;
                next.pages.Add(key,stand);
                if(stand!=null)next.count+=stand.count;
            }
            return next;
        }
        // One small 144 m mesh per forest page keeps the same low-poly atlas
        // silhouettes without a GameObject for every crown. Unity culls the
        // finished renderers. The camera only orders new uploads and moves the
        // crowns in the existing near handoff and distant fade bands.
        void UpdateRidgeForest(Vector3 eye){
            bool visible=!testHideTrees&&!testHideDistance;
            ridgeTreeStore?.Show(visible&&!overhead41);
            flightTreeStore?.Show(warmingFlight41||visible&&overhead41);
            if(!visible)return;
            bool reset=renderedForest==null||(eye-previousRidgeEye).sqrMagnitude>432*432;
            previousRidgeEye=eye;
            if(woods41!=null)UpdateFlightWoods(eye);
            if(overhead41)return;
            if(ridgeTreeStore==null)return;
            ridgeTreeStore.Begin(false);
            if(renderedForest!=null&&renderedForest!=forest){
                foreach(var pair in renderedForest.pages){
                    var stand=pair.Value;
                    if(stand!=null&&ridgeTrees.ContainsKey(stand)&&
                       (!forest.pages.TryGetValue(pair.Key,out var current)||current!=stand))
                        ridgeRetired.Add(stand);
                }
            }
            renderedForest=forest;
            // Old pages stop rendering at the publication boundary, even if
            // their meshes take another frame to return to the store.
            foreach(var stand in ridgeRetired)ridgeTrees[stand].piece.view.enabled=false;
            for(int i=0;i<RidgeUploads&&ridgeRetired.Count>0;i++){
                var stand=ridgeRetired[^1];ridgeRetired.RemoveAt(ridgeRetired.Count-1);
                GiveRidgePage(ridgeTrees[stand]);ridgeTrees.Remove(stand);
            }
            ridgeUpdates.Clear();
            float reach=LastWood*LastWood*gfx15Far;
            foreach(var stand in forest.pages.Values){
                if(stand==null)continue;
                var d=stand.box.center-eye;
                float x=Mathf.Abs(d.x),z=Mathf.Abs(d.z);
                float tx=Mathf.Max(0,x-72),tz=Mathf.Max(0,z-72);
                float near=tx*tx+tz*tz,far=(x+72)*(x+72)+(z+72)*(z+72);
                bool show=near<reach&&far>=FirstWood*FirstWood;
                bool whole=near>=FullWood*FullWood&&far<=ThinWood*ThinWood;
                if(ridgeTrees.TryGetValue(stand,out var page)){
                    if(page.piece.view.enabled!=show)page.piece.view.enabled=show;
                    if(!show||page.whole==whole&&(whole||RidgeShift(eye,page.eye)<9))continue;
                }else if(!show)continue;
                bool inView=GeometryUtility.TestPlanesAABB(planes,stand.box);
                float priority=(inView?0:LastWood*LastWood)+near;
                ridgeUpdates.Add((priority,stand,whole));
            }
            ridgeUpdates.Sort(static (a,b)=>a.order.CompareTo(b.order));
            int uploads=reset?RidgeUploads*3:RidgeUploads;
            foreach(var update in ridgeUpdates){
                if(uploads--==0)break;
                if(!ridgeTrees.TryGetValue(update.stand,out var page)){
                    page=MakeRidgePage(update.stand,update.whole,eye);
                    ridgeTrees.Add(update.stand,page);
                }else UpdateRidgePage(page,update.whole,eye);
            }
        }
        static float RidgeShift(Vector3 a,Vector3 b){
            float x=a.x-b.x,z=a.z-b.z;
            return x*x+z*z;
        }
        RidgeTrees MakeRidgePage(Stand stand,bool whole,Vector3 eye){
            var center=stand.box.center;
            var fromCenter=Matrix4x4.Translate(-center);
            var parts=new CombineInstance[stand.count];
            var roots=new Vector3[stand.count];
            int n=0;
            for(int k=0;k<profiles.Length;k++){
                var group=stand.groups[k];
                if(group==null)continue;
                foreach(var pose in group){
                    parts[n]=new CombineInstance{mesh=profiles[k],transform=fromCenter*pose};
                    roots[n++]=(Vector3)pose.GetColumn(3)-center;
                }
            }
            var mesh=new Mesh{name="Upland crowns"};
            mesh.MarkDynamic();
            mesh.CombineMeshes(parts,true,true);
            mesh.bounds=new Bounds(Vector3.zero,stand.box.size);
            var page=new RidgeTrees{
                roots=roots,
                full=mesh.vertices,
                vertices=new Vector3[mesh.vertexCount],
                whole=true,
                piece=ridgeTreeStore.Take(new FarLot18{mesh=mesh,coat=ridgeCoat},
                    Matrix4x4.Translate(center),ShadowCastingMode.Off,false,false)
            };
            UpdateRidgePage(page,whole,eye);
            page.piece.view.enabled=true;
            return page;
        }
        static float RidgeTaper(float distance){
            if(distance>=FullWood&&distance<=ThinWood)return 1;
            float fade=distance<FullWood?Mathf.InverseLerp(FirstWood,FullWood,distance):
                Mathf.InverseLerp(LastWood,ThinWood,distance);
            float scale=Mathf.SmoothStep(0,1,fade);
            return scale<.025f?0:scale;
        }
        static void UpdateRidgePage(RidgeTrees page,bool whole,Vector3 eye){
            if(!whole||!page.whole){
                var positions=page.full;
                if(!whole){
                    var localEye=eye-page.piece.view.transform.position;
                    int n=0;
                    foreach(var root in page.roots){
                        float dx=root.x-localEye.x,dz=root.z-localEye.z;
                        float scale=RidgeTaper(Mathf.Sqrt(dx*dx+dz*dz));
                        for(int k=0;k<CrownVertices;k++,n++)
                            page.vertices[n]=root+(page.full[n]-root)*scale;
                    }
                    positions=page.vertices;
                }
                page.piece.form.sharedMesh.SetVertices(positions,0,positions.Length,
                    MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices);
            }
            page.eye=eye;page.whole=whole;
        }
        void GiveRidgePage(RidgeTrees page){
            Destroy(page.piece.form.sharedMesh);
            page.piece.form.sharedMesh=null;
            ridgeTreeStore.Give(page.piece);
        }
        // Each flight owns its publication queue. A canceled read can finish its
        // current tile without waiting on the render thread or feeding a later trip.
        struct FlightTree41 {
            internal Matrix4x4 pose;
            internal int kind;
        }
        struct FlightPage41 {
            internal Vector2Int key;
            internal Bounds bounds;
            internal FlightTree41[] trees;
        }
        sealed class FlightForest41 {
            internal volatile bool stop;
            internal volatile int ready;
            internal FlightPage41[] pages;
            internal volatile Exception error;
            internal volatile int trees;
        }
        FlightForest41 woods41;
        static readonly Color groundTint41=new Color(.75f,.78f,.78f);
        Material ground41;
        MaterialPropertyBlock ridgeTint41;
        bool overhead41;
        sealed class FlightTrees41 {
            internal readonly List<FarPiece18> pieces=new();
            internal readonly HashSet<Vector2> excluded=new();
            internal int touched;
        }
        FarStore18 flightTreeStore;
        readonly Dictionary<Vector2Int,FlightTrees41> flightTreePages=new();
        readonly Dictionary<Material,Material[]> flightTreeCoats=new();
        bool warmingFlight41;
        readonly List<Vector2Int> flightTreeRetired=new();
        readonly List<(float distance,int index)> flightTreeUpdates=new();
        int workers41;

        void StartWoods41(Vector2 from,Vector2 to){
            if(!plants13)return;
            var route=woods41=new FlightForest41();
            System.Threading.Interlocked.Increment(ref workers41);
            Task.Run(()=>{
                try{PlanWoods41(route,from,to);}
                catch(Exception e){route.error=e;}
                finally{System.Threading.Interlocked.Decrement(ref workers41);}
            });
            ground41=GroundMaterial44();
            // The ridge sits above the strip outside its central opening.
            ridgeTint41=new MaterialPropertyBlock();
            ridgeTint41.SetColor("_BaseColor",groundTint41);
        }
        internal void Overhead41(float height){
            if(woods41==null)return;
            if(woods41.error!=null){
                Debug.LogException(woods41.error);StopWoods41();return;
            }
            bool above=height>=25;
            if(above==overhead41)return;
            overhead41=above;
            ridgeRenderer.SetPropertyBlock(above?ridgeTint41:null);
        }
        internal void StopWoods41(){
            if(woods41==null&&!ground41&&flightTreeStore==null)return;
            if(woods41!=null)woods41.stop=true;
            woods41=null;
            if(overhead41&&ridgeRenderer)ridgeRenderer.SetPropertyBlock(null);
            overhead41=false;warmingFlight41=false;ridgeTint41=null;
#if AMHERST_TESTS
            drawFrame41=-1;submitted41=0;
#endif
            if(switch30Floor)switch30Floor.GetComponent<MeshRenderer>().sharedMaterial=slope;
            Destroy(ground41);ground41=null;
            if(flightTreeStore==null)return;
            flightTreeStore.Show(false);
            foreach(var page in flightTreePages.Values)GiveFlightPage(page);
            flightTreePages.Clear();flightTreeRetired.Clear();flightTreeUpdates.Clear();
            Destroy(flightTreeStore.Root.gameObject);flightTreeStore=null;
        }

        void PlanWoods41(FlightForest41 route,Vector2 from,Vector2 to){
            // Include a page diagonal beyond the corners at 180 m, plus relief.
            const float reach=420;
            var low=WorldData.Cell(Vector2.Min(from,to)-Vector2.one*reach);
            var high=WorldData.Cell(Vector2.Max(from,to)+Vector2.one*reach);
            var delta=to-from;
            float length=delta.magnitude;
            var axis=length>0?delta/length:Vector2.up;
            var order=new List<(float priority,Vector2Int cell)>();
            for(int y=low.y;y<=high.y;y++)for(int x=low.x;x<=high.x;x++){
                var cell=new Vector2Int(x,y);
                var r=WorldData.Origin(cell)+new Vector2(72,72)-from;
                float along=Mathf.Clamp(Vector2.Dot(axis,r),0,length);
                if((r-axis*along).sqrMagnitude<=reach*reach)order.Add((r.sqrMagnitude,cell));
            }
            order.Sort(static (a,b)=>a.priority.CompareTo(b.priority));
            route.pages=new FlightPage41[order.Count];
            var pixels=new byte[WorldData.Pixels*WorldData.Pixels*4];
            var walks=new byte[Aprons.Bytes];
            var ground=new byte[Aprons.Bytes];
            var stand=new List<Tree>(640);
            var crowns=new List<FlightTree41>(400);
            foreach(var entry in order){
                if(route.stop)return;
                var cell=entry.cell;
                var origin=WorldData.Origin(cell);
                stand.Clear();crowns.Clear();
                // Use the streaming worker's seeds and poses so a page can change
                // hands in one frame. The distant atlas alone includes overhangs.
                var tile=Data.Read(cell,pixels,null,walkPage:walks,groundPage:ground,flight41:true);
                if(route.stop)return;
                bool north=cell.y< -59&&Data.lake27!=null;
                if(north&&!Data.lake27.Strip(cell)){
                    // Outside the surveyed strip only the lake's far wood mask exists.
                    var page=Data.lake27.Woods(cell);
                    if(page!=null)for(int i=0;i<144;i++){
                        int h=page[2*i+1],q=page[2*i];
                        if(h==0)continue;
                        var p=origin+new Vector2(i%12*12+(q&15)+.5f,i/12*12+(q>>4)+.5f);
                        int species=h>=128?15:0;
                        var size=Vector3.one*((h&127)*.4f/Canopy.Heights[species]);
                        stand.Add(new Tree(6+species,Matrix4x4.TRS(Data.World(p,-.13f),Quaternion.identity,size)));
                    }
                }else if(tile.pixels!=null){
                    Data.IndexRoads(tile);
                    tile.bank=ShoreProfile(origin);
                    foreach(var row in tile.instances){
                        int id=(int)row[0];
                        if(id>=44&&id<50)tile.houses.Add(CarFootprint(row,id,new Vector2((float)row[1],(float)row[3]),(float)row[4]));
                    }
                    PlantStandTrees(tile,origin,stand);
                }
                float lo=float.MaxValue,hi=float.MinValue;
                foreach(var tree in stand){
                    if(tree.model13==0||tree.model13>Trees13||tree.brushRange>0)continue;
                    var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                    if(north){
                        if(Data.lake27.Strip(cell)&&Data.lake27.Cover(p)!=0)continue;
                    }else if(!Under18Woods(tile,p))continue;
                    if(Swim21Pondside(p)||RiverOpening(p)||Groundwork.Paved(tile.ground,p-origin,.6f)||
                        Data.rural.TrackRoot(cell,p)||WorldData.Cell(p)!=cell)continue;
                    if(tile.walkField!=null){
                        int i=4*((1+(int)((p.y-origin.y)*2))*Aprons.Side+1+(int)((p.x-origin.x)*2));
                        var w=tile.walkField;
                        if((w[i+1]&1)!=0||w[i+2]>=65||w[i+3]>=65)continue;
                    }
                    if(p.y<Lake27Data.Settled&&Data.lake27!=null){
                        if(Data.lake27.Water(p,out _))continue;
                        var road=Data.Nearest(tile,p);
                        if(road.distance<road.width+1.6f)continue;
                        bool built=false;
                        foreach(var house in tile.houses)if(house.Contains(p,3)){built=true;break;}
                        if(built)continue;
                    }
                    int kind=north?Which18(tree.model13):Woods156Kind(tree);
                    var pose=Pose18(kind,tree.species,false,tree.pose,out float tall);
                    lo=Mathf.Min(lo,pose.m13);hi=Mathf.Max(hi,pose.m13+tall);
                    crowns.Add(new FlightTree41{kind=kind,pose=pose});
                }
                int n=route.ready;
                if(crowns.Count!=0){
                    route.pages[n]=new FlightPage41{key=cell,trees=crowns.ToArray(),
                        bounds=new Bounds(new Vector3(origin.x+72,(hi+lo)*.5f,-origin.y-72),new Vector3(194,hi-lo+12,194))};
                    route.trees+=crowns.Count;
                }
                route.ready=n+1;
            }
        }

        // The flight route publishes the same placements as the streamed
        // grove. Combine the authored last LOD per tile and material and return
        // the whole tile to Unity as soon as the streamed grove takes over.
        void UpdateFlightWoods(Vector3 eye){
            var route=woods41;
            if(route==null)return;
            if(flightTreeStore==null){
                flightTreeStore=new FarStore18(transform,"Flight woodland",36);
                flightTreeStore.Show(overhead41);
            }
            flightTreeStore.Begin(false);
            int frame=Time.frameCount,ready=route.ready;
            flightTreeUpdates.Clear();
            for(int i=0;i<ready;i++){
                ref readonly var page=ref route.pages[i];
                if(page.trees==null)continue;
                flightTreePages.TryGetValue(page.key,out var resident);
                if(active.ContainsKey(page.key)){
                    if(resident!=null)SetFlightPage(resident,false);
                    continue;
                }
                float distance=page.bounds.SqrDistance(eye);
                if(!GeometryUtility.TestPlanesAABB(planes,page.bounds)&&distance>144*144)continue;
                if(resident!=null){
                    resident.touched=frame;
                    if(FlightPageMatches(page,resident)){
                        SetFlightPage(resident,true);
                        continue;
                    }
                    SetFlightPage(resident,false);
                }
                flightTreeUpdates.Add((distance,i));
            }
            flightTreeUpdates.Sort(static (a,b)=>a.distance.CompareTo(b.distance));
            int uploads=overhead41?3:1;
            foreach(var update in flightTreeUpdates){
                if(uploads--==0)break;
                ref readonly var page=ref route.pages[update.index];
                if(!flightTreePages.TryGetValue(page.key,out var resident)){
                    resident=new FlightTrees41();flightTreePages.Add(page.key,resident);
                }else GiveFlightPage(resident);
                MakeFlightPage(page,resident);
                resident.touched=frame;
            }
            flightTreeRetired.Clear();
            foreach(var entry in flightTreePages)
                if(frame-entry.Value.touched>30)flightTreeRetired.Add(entry.Key);
            for(int i=0;i<3&&i<flightTreeRetired.Count;i++){
                var cell=flightTreeRetired[i];
                GiveFlightPage(flightTreePages[cell]);flightTreePages.Remove(cell);
            }
#if AMHERST_TESTS
            if(!overhead41)return;
            drawFrame41=frame;submitted41=0;
            for(int i=0;i<ready;i++){
                ref readonly var page=ref route.pages[i];
                if(page.trees==null||!flightTreePages.TryGetValue(page.key,out var resident)||
                   resident.pieces.Count==0||!resident.pieces[0].view.enabled)continue;
                foreach(var tree in page.trees){
                    var m=tree.pose;
                    if(!resident.excluded.Contains(new Vector2(m.m03,m.m23))&&
                       GeometryUtility.TestPlanesAABB(planes,new Bounds(new Vector3(m.m03,m.m13+8,m.m23),Vector3.one)))submitted41++;
                }
            }
#endif
        }
        bool FlightPageMatches(in FlightPage41 page,FlightTrees41 resident){
            if(stand18.Count==0)return resident.excluded.Count==0;
            foreach(var tree in page.trees){
                var at=new Vector2(tree.pose.m03,tree.pose.m23);
                if(stand18.ContainsKey(at)!=resident.excluded.Contains(at))return false;
            }
            return true;
        }
        static void SetFlightPage(FlightTrees41 page,bool shown){
            foreach(var p in page.pieces)if(p.view.enabled!=shown)p.view.enabled=shown;
        }
        void MakeFlightPage(in FlightPage41 page,FlightTrees41 resident){
            var center=page.bounds.center;
            var fromCenter=Matrix4x4.Translate(-center);
            var atCenter=Matrix4x4.Translate(center);
            var byKind=new List<CombineInstance>[kinds18.Length];
            foreach(var tree in page.trees){
                var at=new Vector2(tree.pose.m03,tree.pose.m23);
                if(stand18.ContainsKey(at)){resident.excluded.Add(at);continue;}
                (byKind[tree.kind]??=new()).Add(new CombineInstance{transform=fromCenter*tree.pose});
            }
            for(int i=0;i<byKind.Length;i++){
                if(byKind[i]==null)continue;
                var kind=kinds18[i];
                var parts=byKind[i].ToArray();
                Add(kind.wood,kind.trunk);Add(kind.leaves,kind.leaf);
                void Add(Mesh source,Material material){
                    for(int j=0;j<parts.Length;j++)parts[j].mesh=source;
                    var mesh=new Mesh{name="Flight crowns",indexFormat=IndexFormat.UInt32};
                    mesh.CombineMeshes(parts,true,true);
                    mesh.UploadMeshData(true);
                    resident.pieces.Add(flightTreeStore.Take(new FarLot18{mesh=mesh,coat=FlightTreeCoat(material)},atCenter,
                        ShadowCastingMode.Off,true,true));
                }
            }
        }
        Material[] FlightTreeCoat(Material material){
            if(flightTreeCoats.TryGetValue(material,out var coat))return coat;
            // These aerial silhouettes share a tile origin. Disable the
            // authored model's root-relative branch sway on the combined mesh.
            var still=new Material(material);still.SetFloat("_Tree",-1);
            coat=new[]{still};flightTreeCoats.Add(material,coat);
            return coat;
        }
        void GiveFlightPage(FlightTrees41 page){
            foreach(var p in page.pieces){
                Destroy(p.form.sharedMesh);p.form.sharedMesh=null;
                flightTreeStore.Give(p);
            }
            page.pieces.Clear();page.excluded.Clear();
        }
        // Use the flight materials and shadow settings behind the opening card.
        internal void WarmFlight44(Camera lens,Vector2 map,bool woods){
            Switch30Floor(map,map,false);
            var eye=lens.transform;
            var at=eye.position+eye.forward*3;
            var floor=switch30Floor.transform;
            floor.localScale=Vector3.one*.00015f;
            floor.rotation=eye.rotation*Quaternion.Euler(-90,0,0);
            floor.position=at-floor.TransformVector(switch30Floor.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            if(!plants13||!woods)return;
            ground41=GroundMaterial44();
            switch30Floor.GetComponent<MeshRenderer>().sharedMaterial=ground41;
            flightTreeStore??=new FarStore18(transform,"Flight woodland",36);
            warmingFlight41=true;flightTreeStore.Show(true);
            var pose=Matrix4x4.TRS(at,Quaternion.identity,Vector3.one*.01f);
            for(int k=0;k<Shrubs18;k++){
                var kind=kinds18[k];
                Warm(kind.wood,kind.trunk);Warm(kind.leaves,kind.leaf);
            }
            void Warm(Mesh mesh,Material material){
                flightTreeStore.Take(new FarLot18{mesh=mesh,coat=FlightTreeCoat(material)},pose,
                    ShadowCastingMode.Off,true,true);
            }
        }
        Material GroundMaterial44(){
            var material=new Material(slope);
            material.SetColor("_BaseColor",groundTint41);
            return material;
        }
        void ReleaseForest(){
            Switch30FloorDrop();
            foreach(var page in ridgeTrees.Values)GiveRidgePage(page);
            ridgeTrees.Clear();ridgeRetired.Clear();
            if(ridgeTreeStore!=null){
                ridgeTreeStore.Show(false);Destroy(ridgeTreeStore.Root.gameObject);ridgeTreeStore=null;
            }
            foreach(var coat in flightTreeCoats.Values)Destroy(coat[0]);
            flightTreeCoats.Clear();
            Destroy(ridgeLeaves);foreach(var item in profiles)Destroy(item);
        }
    }
}
