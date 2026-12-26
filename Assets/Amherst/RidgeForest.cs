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
        Stand PlantStand(Vector2Int cell,Crown[] scratch,int[] sizes){
            int i=cell.x+72,j=cell.y+59;
            if((uint)i>=218||(uint)j>=150)return null;
            int start=8+288*(i+218*j),count=0;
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
                var hash=CrownHash(at);
                bool pine=(h&128)!=0;
                int type=pine?6+(int)(hash&1):(int)(hash%6);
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
        void DrawForest(Vector3 eye){
            for(int i=0;i<8;i++)canopyDraw[i].Clear();
            foreach(var pair in forest.pages){
                var g=pair.Value;
                if(g==null||!GeometryUtility.TestPlanesAABB(planes,g.box))continue;
                // A 144 m square, not the expanded box used to cull branches.
                // Both bounds are conservative even on the diagonal.
                var delta=g.box.center-eye;
                float x=Mathf.Abs(delta.x),z=Mathf.Abs(delta.z);
                float tx=Mathf.Max(0,x-72),tz=Mathf.Max(0,z-72);
                float near=tx*tx+tz*tz,far=(x+72)*(x+72)+(z+72)*(z+72);
                if(near>=LastWood*LastWood*gfx15Far||far<FirstWood*FirstWood)continue;
                bool full=near>=FullWood*FullWood&&far<=ThinWood*ThinWood;
                for(int i=0;i<8;i++){
                    var source=g.groups[i];
                    if(source==null)continue;
                    var output=canopyDraw[i];
                    if(full){output.AddRange(source);continue;}
                    for(int j=0;j<source.Length;j++){
                        ref readonly var tree=ref source[j];
                        float dx=tree.m03-eye.x,dz=tree.m23-eye.z,d=dx*dx+dz*dz;
                        if(d<FirstWood*FirstWood||d>=LastWood*LastWood)continue;
                        if(d>=FullWood*FullWood&&d<=ThinWood*ThinWood){output.Add(tree);continue;}
                        float fade=d<FullWood*FullWood?(Mathf.Sqrt(d)-FirstWood)/(FullWood-FirstWood):
                            (LastWood-Mathf.Sqrt(d))/(LastWood-ThinWood);
                        float taper=Mathf.SmoothStep(0,1,fade);
                        if(taper<.025f)continue;
                        var m=tree;
                        m.m00*=taper;m.m02*=taper;m.m20*=taper;m.m22*=taper;m.m11*=taper;
                        output.Add(m);
                    }
                }
            }
            var draw=new RenderParams(ridgeLeaves){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            for(int i=0;i<8;i++){
                var list=canopyDraw[i];
                for(int k=0;k<list.Count;k+=buffer.Length){
                    int n=Mathf.Min(buffer.Length,list.Count-k);
                    Graphics.RenderMeshInstanced(draw,profiles[i],0,list,n,k);
                }
            }
        }
        // Called after settling only in the native camera test.
        internal void AuditForest(string view){
            if(pendingRidge!=null||ridgeCell!=previous||forest.pages.Count!=709)
                throw new InvalidOperationException("Forest not settled at "+view);
            int visited=0,submitted=0,far=0;
            submitted=Forest21Drawn();
            var focus=WorldData.Origin(previous)+Vector2.one*72;
            foreach(var pair in forest.pages){
                var stand=pair.Value;
                if(stand==null)continue;
                bool lakeCell=Data.lakes.Nearby(pair.Key);
                foreach(var profile in stand.groups)if(profile!=null)foreach(var tree in profile){
                    var p=new Vector2(tree.m03,-tree.m23);
                    if(WorldData.Cell(p)!=pair.Key||tree.m11<4||tree.m11>52||
                            (lakeCell&&Data.lakes.Distance(p)>-1.7f)||
                            !stand.box.Contains(new Vector3(tree.m03,tree.m13,tree.m23)))
                        throw new InvalidOperationException("Check crown at "+p+" in "+view);
                    visited++;
                    float d=(p-focus).sqrMagnitude;
                    if(d>540*540&&d<LastWood*LastWood)far++;
                }
            }
            if(visited!=forest.count||far==0)throw new InvalidOperationException("Missing forest "+view);
            int w=steps.Length,n=0;
            for(int j=0;j<w;j++)for(int i=0;i<w;i++){
                if(Mathf.Max(Mathf.Abs(steps[i]),Mathf.Abs(steps[j]))<348)continue;
                var sample=samples[j*w+i].point;
                var p=new Vector2(sample.x,-sample.z);
                if(Mathf.Abs(Data.Height(p)-sample.y-.54f)>.0001f)
                    throw new InvalidOperationException("Unstable far terrain "+view);
                n++;
            }
            Debug.Log($"AMHERST woodland {view} cell={previous.x},{previous.y} pages={forest.pages.Count} reused={forest.reused} crowns={visited} outer={far} drawn={submitted} heights={n}");
        }
        void ReleaseForest(){
            Destroy(ridgeLeaves);foreach(var item in profiles)Destroy(item);
        }
    }
}
