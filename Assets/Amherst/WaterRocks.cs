using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Broad, water-worn cobbles. Tilt the ledges away from the crown
        // and keep one continuous texture projection over the exposed face.
        Mesh WaterBoulder(int variant){
            const int sides=23,rows=9;
            int last=rows*sides;
            var points=new Vector3[last+1];
            var uv=new Vector2[last+1];
            var indices=new List<int>();
            var offset=new Vector2(.25f+.5f*(variant%2),.25f+.5f*(variant/2));
            for(int j=0;j<rows;j++){
                float t=j/(float)rows;
                float arc=Mathf.PI*.5f*t;
                for(int i=0;i<sides;i++){
                    float a=i*(Mathf.PI*2/sides);
                    float scallop=.06f*Mathf.Sin(3*a+variant)+.043f*Mathf.Cos(5*a-variant);
                    float radius=(.523f+scallop)*Mathf.Cos(arc);
                    float x=radius*Mathf.Cos(a),z=radius*Mathf.Sin(a);
                    float rough=Mathf.PerlinNoise(6*x+variant*21+8,6*z+18);
                    float h=.465f*Mathf.Sin(arc)+(.11f*rough-.06f+.18f*x-.095f*z)*(1-t*t);
                    if(j==0)h=-.49f;
                    int k=i+j*sides,next=j*sides+(i+1)%sides;
                    points[k]=new Vector3(x-.09f*t,h,z+.04f*t);
                    uv[k]=offset+new Vector2(x-.08f*t,z+.035f*t)*.36f;
                    indices.Add(k);indices.Add(j==rows-1?last:k+sides);indices.Add(next);
                    if(j==rows-1)continue;
                    indices.Add(next);indices.Add(k+sides);indices.Add(next+sides);
                }
            }
            points[last]=new Vector3(-.09f,.465f,.04f);
            uv[last]=offset+new Vector2(-.08f,.035f)*.36f;
            var mesh=new Mesh{name="Stream granite",vertexBufferTarget=LitMesh.Vertices,
                indexBufferTarget=LitMesh.Indices,vertices=points,uv=uv};
            mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Intermittent granite outcrops beside the deep channel. Vary both the
        // exposed crown and the buried portion. Keep a lane for a swimmer.
        void WaterOutcrops(Block block,List<Matrix4x4>[] groups){
            var cell=block.tile.cell;
            if(!fortPlants.TryGetValue(cell,out var plants))return;
            foreach(var station in plants){
                var rng=new System.Random(unchecked(station.seed*7919));
                float R()=>(float)rng.NextDouble();
                bool trail=station.seed==1219;
                if(!trail&&R()>.115f)continue;
                var axis=station.along;
                var side=new Vector2(-axis.y,axis.x)*(R()<.5f?-1:1);
                var centre=station.at+side*station.width*(trail?.31f:.28f+.37f*R());
                int count=5+rng.Next(5);
                for(int i=0;i<count;i++){
                    float scale=i==0?1.3f+.9f*R():.44f+.87f*R();
                    var p=i==0?centre:centre+axis*(R()-.5f)*5+side*(R()-.43f)*2.9f;
                    float above=(i==0?.19f+.12f*R():.135f+.17f*R())*scale;
                    int shape=BankShapes+rng.Next(RiverShapes);
                    var rotation=Quaternion.Euler(5-10*R(),360*R(),8-16*R());
                    float aspect=.69f+.58f*R();
                    if(WorldData.Cell(p)!=cell||Vector2.Dot(p-station.at,side)<1.1f+scale*.5f)continue;
                    if(!FortSample(p,out float level,out float bed)||level-bed<.18f||
                       Data.Nearest(block.tile,p).distance<10||FortLocal(p,out _,out float w)&&w<4)continue;
                    float height=(above+level-bed+.35f)/.92f;
                    var at=FortPoint(p,level+above-.465f*height);
                    var pose=Matrix4x4.TRS(at,rotation,new Vector3(scale,height,scale*aspect));
                    (groups[shape]??=new List<Matrix4x4>()).Add(pose);
                }
            }
        }

        void WaterStones(Block block)=>Flight275Stones(block.shingle,ref block.waterStones);

        static void Flight275Stones(List<(int shape,Matrix4x4[] poses)> shingle,ref List<Vector4> stones){
            if(shingle==null)return;
            foreach(var group in shingle)foreach(var m in group.poses){
                float size=Mathf.Max(m.GetColumn(0).magnitude,m.GetColumn(2).magnitude);
                if(size<.19f)continue;
                (stones??=new List<Vector4>()).Add(new Vector4(m.m03,-m.m23,m.m13+.465f*m.m11,size*.43f));
            }
        }

        void WaterObstacles(){
            var cell=WorldData.Cell(waterCentre);
            for(int x=-1;x<=1;x++)for(int s=-1;s<=1;s++){
                var key=cell+new Vector2Int(x,s);
                if(active.TryGetValue(key,out var block)&&block.waterStones!=null){
                    foreach(var b in block.waterStones){
                        var at=new Vector2(b.x,b.y);
                        if((at-waterCentre).sqrMagnitude>160)continue;
                        var q=(at-waterField.origin)/WD;
                        int r=Mathf.CeilToInt(b.w/WD);
                        for(int j=Mathf.Max(0,(int)q.y-r);j<=Mathf.Min(WN-1,(int)q.y+r+1);j++)
                        for(int i=Mathf.Max(0,(int)q.x-r);i<=Mathf.Min(WN-1,(int)q.x+r+1);i++){
                            int k=i+WN*j;
                            if(waterField.depth[k]<=0||waterStage[k]>b.z+.025f)continue;
                            float reach=b.w*Mathf.Lerp(.48f,1f,Mathf.Clamp01((b.z-waterStage[k])/b.w));
                            if((new Vector2(i,j)-q).sqrMagnitude*WD*WD<reach*reach)waterField.solid[k]=true;
                        }
                    }
                }
                if(riverTiles.TryGetValue(key,out var batches))
                    foreach(var batch in batches)if(batch.kind==3)WaterConcrete(batch.points);
            }
            // South East Street twin barrels. Same pier and abutments as FortRoad.
            if((waterCentre-new Vector2(857,3576)).sqrMagnitude>650)return;
            for(int k=0;k<WN*WN;k++){
                if(waterField.depth[k]<=0)continue;
                var p=waterField.origin+new Vector2(k%WN,k/WN)*WD;
                float w=Mathf.Abs(p.y-3576);
                if(Mathf.Abs(p.x-856.8f)<=3&&w<=.43f||Mathf.Abs(p.x-857)<=3&&Mathf.Abs(w-12.2f)<=.85f)
                    waterField.solid[k]=true;
            }
        }

        // Cut the flow along the actual waterline of each vertical concrete
        // face. Beams entirely above the surface contribute nothing.
        void WaterConcrete(Vector3[] v){
            for(int n=0;n<v.Length;n+=3){
                var a=v[n];var b=v[n+1];var c=v[n+2];
                var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                if(hi.y-lo.y<.14f||hi.x<waterCentre.x-8||lo.x>waterCentre.x+8||
                    -lo.z<waterCentre.y-8||-hi.z>waterCentre.y+8)continue;
                var p=new Vector2(lo.x,-hi.z);
                var d=new Vector2(hi.x,-lo.z)-p;
                if((a.x-b.x)*(a.z-b.z)>0||(a.x-c.x)*(a.z-c.z)>0){p.y+=d.y;d.y=-d.y;}
                int steps=Mathf.Max(1,Mathf.CeilToInt(d.magnitude*2/WD));
                for(int i=0;i<=steps;i++){
                    Vector2 q=(p+d*(i/(float)steps)-waterField.origin)/WD;
                    int x=Mathf.RoundToInt(q.x),y=Mathf.RoundToInt(q.y);
                    if(x<0||x>=WN||y<0||y>=WN)continue;
                    int k=x+WN*y;
                    if(waterField.depth[k]>0&&waterStage[k]>=lo.y&&waterStage[k]<=hi.y)waterField.solid[k]=true;
                }
            }
        }
    }
}
