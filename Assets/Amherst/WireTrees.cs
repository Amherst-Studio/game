using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The mask extends beyond the block that owns the post or wire.
        // Build it once from the same anchor bytes as ProjectWayside.
        readonly Dictionary<Vector2Int,List<Corridor>> clearances=new();
        readonly struct Corridor {
            public readonly Vector2 a,d;
            public readonly float inverse,radius;
            public readonly bool wire;
            public Corridor(Vector2 a,Vector2 b,float r,bool wire){
                this.a=a;d=b-a;inverse=1f/Mathf.Max(d.sqrMagnitude,.001f);
                radius=r;this.wire=wire;
            }
        }
        void KeepSpace(Vector2 a,Vector2 b,float r,bool wire){
            var c=new Corridor(a,b,r,wire);
            // Coordinates for this envelope use game east and south.
            var lo=WorldData.Cell(Vector2.Min(a,b)-Vector2.one*16);
            var hi=WorldData.Cell(Vector2.Max(a,b)+Vector2.one*16);
            for(int i=lo.x;i<=hi.x;i++)for(int j=lo.y;j<=hi.y;j++){
                var k=new Vector2Int(i,j);
                if(!clearances.TryGetValue(k,out var list))clearances.Add(k,list=new List<Corridor>());
                list.Add(c);
            }
        }
        void ReadClearances(){
            float F(int i)=>System.BitConverter.ToSingle(waysideData,i);
            foreach(var item in waysideIndex.Values){
                int at=item.start;
                for(int i=0;i<item.posts;i++,at+=16){
                    Vector2 p=new Vector2(F(at),F(at+4));
                    var axis=new Vector2(Mathf.Cos(F(at+8)),Mathf.Sin(F(at+8)));
                    int type=waysideData[at+12]&3;
                    KeepSpace(p,p,type==2?.37f:1.28f,false);
                    if(type!=0)KeepSpace(p,p+axis*2.67f,.4f,false);
                }
                for(int i=0;i<item.wires;i++,at+=24)
                    KeepSpace(new Vector2(F(at),F(at+4)),new Vector2(F(at+12),F(at+16)),1.14f,true);
            }
        }
        int trimStart;
        // Preserve the six broadleaf palettes, including autumn reds.
        static readonly int[] varieties={12,13,14,9,10,11,16,17};
        readonly float[] trainedHeight=new float[varieties.Length];
        void LoadTrimmed(){
            trimStart=models.Count;
            for(int i=0;i<varieties.Length;i++)for(int detail=0;detail<3;detail++){
                bool stair=i==7; // Reserved for the pine over 7761, not a wire clearance.
                var kit=Canopy.Grow(varieties[i],detail>0,detail==2,!stair,stair);
                if(detail==0)trainedHeight[i]=kit.leaves.bounds.max.y;
                visible[models.Count]=new List<Matrix4x4>(12);
                models.Add(kit.wood);models.Add(kit.leaves);
            }
        }
        // Every trimmed tree has a ready-made model (Pick13), so this is reached only if those could not be loaded.
        Shown18 wireShown;
        void RenderTrimmed(int mesh,int count){
            if(!wireShown)wireShown=Shown18.New("Trimmed trees",transform);
            var cast=(mesh-trimStart)%6==4?ShadowCastingMode.Off:ShadowCastingMode.On;
            for(int i=0;i<count;i++){
                wireShown.Put(models[mesh],bark,buffer[i],0,cast);
                wireShown.Put(models[mesh+1],foliage,buffer[i],0,cast);
            }
        }
        // Choose the trimmed variant only where an ordinary crown could
        // reach the route. Change no seeds and retain the same root and height.
        void TrimRightOfWay(Block block){
            if(!clearances.TryGetValue(block.tile.cell,out var list))return;
            var grove=block.grove;
            for(int i=grove.Count-1;i>=0;i--){
                var tree=grove[i];
                if(tree.treeWell)continue;
                var m=tree.pose;var p=new Vector2(m.m03,-m.m23);
                float breadth=Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20);
                bool low=tree.brushRange>0;
                float nearest=low?.37f:Mathf.Min(13f,(tree.species>=15?4.25f:7.75f)*breadth);
                Vector2 axis=default;
                foreach(var space in list){
                    if(low&&space.wire)continue;
                    var delta=space.a-p;
                    delta+=space.d*Mathf.Clamp01(-Vector2.Dot(delta,space.d)*space.inverse);
                    float r=nearest+space.radius;
                    if(delta.sqrMagnitude>=r*r)continue;
                    nearest=delta.magnitude-space.radius;axis=delta;
                    if(nearest<0)break;
                }
                if(nearest<0||(low&&axis.sqrMagnitude>0)){grove.RemoveAt(i);continue;}
                if(axis.sqrMagnitude<.00001f)continue;
                if(nearest<.95f){
                    // A low plant under the cable instead of a trunk through it.
                    var root=new Vector3(m.m03,m.m13,m.m23);
                    grove[i]=new Tree(6+tree.species%3,Matrix4x4.TRS(root,Quaternion.identity,new Vector3(.214f,.171f,.215f)));
                    continue;
                }
                int variant=tree.species>=15?6:tree.species%6;
                float reach=Mathf.Min(breadth,nearest/1.5f);
                float height=Mathf.Max(.35f,m.m11*Canopy.Heights[tree.species]/trainedHeight[variant]);
                var facing=Quaternion.Euler(0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg,0);
                var pose=Matrix4x4.TRS(new Vector3(m.m03,m.m13,m.m23),facing,new Vector3(reach,height,breadth));
                grove[i]=new Tree(varieties[variant]+6,pose,false,variant+1);
            }
        }
    }
}
