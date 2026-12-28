using System;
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
        struct Crown {
            public float x,y,z,cos,sin,height;
            public int profile;
        }
        sealed class Stand {
            public Bounds box;
            public int count,slot21=-1;      // slot21: its place in the arrays of the job (Burst21Trees.cs)
            public Matrix4x4[][] groups;
        }
        sealed class Forest {
            public readonly Dictionary<Vector2Int,Stand> pages=new Dictionary<Vector2Int,Stand>(1024);
            public int count,reused;
        }
        byte[] woodland;
        readonly Mesh[] profiles=new Mesh[8];
        readonly List<Matrix4x4>[] canopyDraw=new List<Matrix4x4>[8];
        Material ridgeLeaves;
        Forest forest=new Forest(),preparedForest;

        // Two bent, intersecting views of each branching structure. Normals
        // follow a continuous crown independent of the direction of travel.
        static Mesh Profile(int family){
            var p=new Vector3[12];var n=new Vector3[12];var tex=new Vector2[12];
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
            mesh.RecalculateTangents();mesh.UploadMeshData(true);
            return mesh;
        }
        void InitForest(){
            var blob=Resources.Load<TextAsset>("ValleyTrees");
            woodland=blob.bytes;
            Resources.UnloadAsset(blob);
            if(woodland.Length!=8+218*150*288||System.BitConverter.ToUInt32(woodland,0)!=0x314b414f||
               System.BitConverter.ToUInt16(woodland,4)!=218||System.BitConverter.ToUInt16(woodland,6)!=150)
                throw new System.IO.InvalidDataException("Invalid valley woodland atlas");
            ridgeLeaves=new Material(LeafMaterial());
            ridgeLeaves.SetTexture("_BaseMap",Resources.Load<Texture2D>("Woodline"));
            ridgeLeaves.SetFloat("_Smoothness",.072f);
            for(int i=0;i<8;i++){
                profiles[i]=Profile(i);
                canopyDraw[i]=new List<Matrix4x4>(4096);
            }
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
        // North of the atlas, patch -1 is row 11 of page -1. Use the
        // current page directly whenever the full kernel stays inside it.
        int LakeWoodMass(int x,int z,byte[] current){
            int mass=0;
            for(int j=z-1;j<=z+1&&j<0;j++){
                int pageZ=(j-11)/12,within=(j-pageZ*12)*12;
                for(int i=x-1;i<=x+1;i++){
                    if((uint)i>=218*12)continue;
                    int pageX=i/12;
                    var page=current!=null&&pageX==x/12&&pageZ==(z-11)/12?
                        current:LakeWoodPage(new Vector2Int(pageX-72,pageZ-59));
                    if(page!=null)mass+=page[1+2*(within+i%12)]&127;
                }
            }
            return mass;
        }
        // Nine adjacent 12 m patches describe a stand, including across page
        // boundaries. A missing crown contributes zero. Heights are in 40 cm
        // units and include the atlas's estimates outside the lidar survey.
        // Dither the transitions so neighboring stands mix at their edges.
        int WoodlandProfile(int x,int z,bool pine,byte[] current=null){
            int mass=z<=0&&Data.lake27!=null?LakeWoodMass(x,z,current):0;
            for(int j=z-1;j<=z+1;j++){
                if((uint)j>=150*12)continue;
                int row=218*(j/12)*144+j%12*12;
                for(int i=x-1;i<=x+1;i++){
                    if((uint)i>=218*12)continue;
                    int patch=row+(i/12)*144+i%12;
                    mass+=woodland[9+2*patch]&127;
                }
            }
            // Full cover averages about 19 m for conifers and 17 m for
            // broadleaf. Keep open edges brighter and deep crowns darker.
            int shade=mass+(int)(CrownHash(z*2616+x)&63)-32;
            if(pine)return shade<426?6:7;
            return shade<345?5:shade<370?1:shade<395?0:2;
        }
        Stand PlantStand(Vector2Int cell,Crown[] scratch,int[] sizes){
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
                scratch[count++]=new Crown{x=p.x,y=p.y-.78f,z=p.z,height=height*1.15f+1.15f,
                    cos=Mathf.Cos(az)*breadth,sin=Mathf.Sin(az)*breadth,profile=type};
                lo=Mathf.Min(lo,p.y-8);hi=Mathf.Max(hi,p.y+height*1.2f+2);
            }
            if(count==0)return null;
            // Cache in submission order on the worker. Only the fade bands
            // need to touch individual matrices when the camera moves.
            var groups=new Matrix4x4[8][];
            for(int k=0;k<count;k++)sizes[scratch[k].profile]++;
            for(int k=0;k<8;k++)if(sizes[k]>0)groups[k]=new Matrix4x4[sizes[k]];
            // Walk backwards so the counters return to zero for the next page.
            for(int k=count-1;k>=0;k--){
                ref readonly var tree=ref scratch[k];
                int id=tree.profile;
                groups[id][--sizes[id]]=new Matrix4x4{
                    m00=tree.cos,m02=tree.sin,m20=-tree.sin,m22=tree.cos,m11=tree.height,
                    m03=tree.x,m13=tree.y,m23=tree.z,m33=1
                };
            }
            return new Stand{count=count,groups=groups,box=new Bounds(new Vector3(origin.x+72,(lo+hi)*.5f,-origin.y-72),new Vector3(194,hi-lo,194))};
        }
        Forest PlanForest(Vector2Int cell){
            var next=new Forest();
            var old=forest;
            var scratch=new Crown[144];var sizes=new int[8];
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
        // The far forest as the jobs have left it (Forest21Begin in Burst21Trees.cs).
        void Forest21Take(){
            if(!forest21Out)return;
            forest21Out=false;forest21Job.Complete();
            var draw=new RenderParams(ridgeLeaves){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            for(int i=0;i<8;i++)
                for(int k=forest21Starts[i],to=forest21Starts[i+1];k<to;k+=buffer.Length)
                    Graphics.RenderMeshInstanced(draw,profiles[i],0,forest21Poses,Mathf.Min(buffer.Length,to-k),k);
        }
        void ReleaseForest(){
            Destroy(ridgeLeaves);foreach(var item in profiles)Destroy(item);
        }
    }
}
