using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Norwottuck Rail Trail at the Fort River. Map coordinates are east and south.
        // Fit between the two surviving rail embankments in the height field.
        static readonly Vector2 FortCentre=new Vector2(828,3564);
        static readonly Vector2 FortAxis=new Vector2(.345f,.939f).normalized;
        static readonly Vector2 FortSide=new Vector2(FortAxis.y,-FortAxis.x);
        const float FortEnd=17.6f,FortRail=1.76f;
        static Vector2 FortMap(float t,float side)=>FortCentre+t*FortAxis+side*FortSide;
        static Vector3 FortPoint(Vector2 p,float y)=>new Vector3(p.x,y,-p.y);
        static float FortGrade(float t)=>-39.22f-.009f*t;
        static Vector3 FortAt(float t,float side,float height)=>FortPoint(FortMap(t,side),FortGrade(t)+height);
        static bool FortLocal(Vector2 p,out float t,out float width){
            t=width=0;
            var d=p-FortCentre;
            if(Mathf.Abs(d.x)>23||Mathf.Abs(d.y)>45)return false;
            t=Vector2.Dot(d,FortAxis);
            width=Mathf.Abs(Vector2.Dot(d,FortSide));
            return Mathf.Abs(t)<=43;
        }
        float FortPath(Vector2 p,float t){
            float d=Mathf.Abs(t);
            if(d<=FortEnd)return FortGrade(t);
            // The coarse DEM steps down either side of the old railway grade.
            // Carry a crowned, continuous tread above it and blend at both ends.
            float slope=t>0?-.019f:-.012f;
            float crown=.015f*(1-Mathf.Abs(Vector2.Dot(p-FortCentre,FortSide))/1.92f);
            float grade=FortGrade(Mathf.Sign(t)*FortEnd)+(d-FortEnd)*slope+crown;
            float ground=Data.Height(p)+.065f;
            return Mathf.Lerp(Mathf.Max(grade,ground),ground,Mathf.SmoothStep(0,1,(d-37)/5));
        }
        bool FortFloor(Vector2 p,out float y){
            var span=CrossingAt(p,.12f,out float tSpan,out float wSpan);
            if(span!=null&&!span.OnGrade){y=span.Height(Data,tSpan,wSpan);return true;}
            if(GroffLocal(p,out float along,out float side)&&Mathf.Abs(side)<=1.68f){
                y=GroffHeight(along,side);return true;
            }
            if(ConteSurface(p,0,out y,out _))return true;
            y=0;
            if(!FortLocal(p,out float t,out float w)||w>1.92f)return false;
            y=FortPath(p,t);return true;
        }
        internal static bool FortUnder(Vector2 p,float y)=>
            (y< -49.6f&&GroffLocal(p,out float along,out float side)&&Mathf.Abs(along)<GroffEnd-.65f&&Mathf.Abs(side)<2.1f)||
            y< -42.5f&&FortLocal(p,out float t,out float w)&&Mathf.Abs(t)<FortEnd-1&&w<3;
        bool FortBarrier(Vector2 p,float margin,out bool blocked){
            var span=CrossingAt(p,margin+.1f,out float tSpan,out float wSpan);
            if(span!=null&&span.kind!=SpanKind.Drain&&Mathf.Abs(tSpan)<=span.end){
                blocked=(!span.OnGrade&&margin>=.6f)||Mathf.Abs(wSpan)+margin>=span.half-.05f;
                return true;
            }
            if(GroffLocal(p,out float along,out float side)&&Mathf.Abs(side)<1.95f+margin){
                blocked=Mathf.Abs(along)<=GroffEnd+4.55f&&(margin>=.6f||Mathf.Abs(side)+margin>=GroffRail-.03f);
                return true;
            }
            if(ConteSurface(p,margin,out _,out blocked))return true;
            blocked=false;
            if(FortLocal(p,out float t,out float w)&&Mathf.Abs(t)<=FortEnd+.3f&&w<=FortRail+.1f+margin){
                blocked=margin>=.6f||w+margin>=FortRail-.08f;
                return true;
            }
            if(!swim21Pass&&FortWater(p,out float water)&&water>Data.Height(p)+.24f)return blocked=true;
            return false;
        }

        // Nine metre sections following the thalweg. The same sloping plane clips
        // into the surveyed banks for rendering, tree clearance and immersion.
        static readonly float[] FortCourse={
            3390,3392,3396,3402,3407,3417,3430,3441,3453,3463,3470,3475,3481,
            3493,3500,3507,3516,3526,3537,3547,3555,3562,3564,3566,3572,3578,3579
        };
        static float FortLevel(int i)=>-48.27f+(630+9*i-828)*.003f-Mathf.Max(0,5-i)*.48f;
        bool FortCleared(Vector2 p){
            if(CrossingAt(p,1.6f,out _,out _)!=null)return true;
            if(GroffLocal(p,out _,out float side)&&Mathf.Abs(side)<3.25f)return true;
            if(ConteClear(p))return true;
            if(FortLocal(p,out _,out float w)&&w<4.2f)return true;
            return FortWater(p,out float level)&&Data.Height(p)<level+.55f;
        }
        void FortCrossing(Block block){
            var cell=block.tile.cell;
            FortTile(block);
            GroffCrossing(block);
            WaterCrossings(block);
            ConteAttach(block);
            if(cell.x<4||cell.x>6||cell.y<23||cell.y>25)return;
            block.grove.RemoveAll(tree=>FortCleared(new Vector2(tree.pose.m03,-tree.pose.m23)));
            if(Valley.Headless)return;
            if(cell!=WorldData.Cell(FortCentre))return;
            FortBanks(block);
            FortSpan(block);
        }

        // Follow the waterline on both banks. Keep saplings off the trail,
        // bridge seats and graded road, even on the margin of another cell.
        void FortBanks(Block block){
            // Frame the sightline upstream from the bend. Alternate high
            // canopy with low, spreading crowns along the steep cut.
            void Crown(int id,float x,float south,float height,float spread,float lean,float yaw){
                var p=new Vector2(x,south);
                var root=Data.World(p,-.21f);
                if(FortWater(p,out float river)&&root.y<river-.2f)return;
                var turn=Quaternion.AngleAxis(lean,Vector3.right)*Quaternion.Euler(0,yaw,0);
                block.grove.Add(new Tree(id,Matrix4x4.TRS(root,turn,new Vector3(spread,height,spread))));
            }
            Crown(7,799,3531,1.51f,1.43f,-11,95);
            Crown(8,804,3536,1.19f,1.47f,-16,149);
            Crown(11,807,3542,.81f,1.08f,-13,52);
            Crown(6,809,3537,1.36f,1.48f,-8,206);
            Crown(10,812,3547,.67f,.84f,-17,19);
            Crown(8,815,3549,.48f,.69f,-14,136);
            Crown(9,803,3564,1.27f,1.32f,14,56);
            Crown(12,811,3569,1.38f,1.57f,12,311);
            Crown(6,819,3573,1.46f,1.52f,16,194);
            Crown(10,822,3574,.74f,1.09f,20,65);
            Crown(8,825,3576,.91f,1.14f,14,202);
            Crown(7,845,3587,1.29f,1.42f,6,46);
            var random=new System.Random(3564828);
            float R()=>(float)random.NextDouble();
            for(int bank=-1;bank<=1;bank+=2){
                for(float x=764;x<852;x+=.85f+1.2f*R()){
                    float k=(x-630)/9;
                    int i=(int)k;
                    float centre=Mathf.Lerp(FortCourse[i],FortCourse[i+1],k-i);
                    float level=Mathf.Lerp(FortLevel(i),FortLevel(i+1),k-i);
                    for(float offset=1;offset<=20;offset+=.5f){
                        var p=new Vector2(x,centre+bank*offset);
                        if(Data.Height(p)<level+.13f)continue;
                        for(int n=0;n<3;n++){
                            var q=p+new Vector2(R()-.5f,bank*(n*1.65f+R()*.85f));
                            var root=Data.World(q,-.09f);
                            float size=.13f+.14f*R()+.052f*n;
                            float yaw=360*R();
                            int variety=random.Next(3);
                            if(WorldData.Cell(q)!=block.tile.cell||root.y<level-.1f||
                               FortLocal(q,out _,out float width)&&width<3.5f)continue;
                            var scale=new Vector3(size*1.9f,size,size*1.61f);
                            var turn=Quaternion.Euler(0,yaw,0);
                            block.grove.Add(new Tree(24+variety,Matrix4x4.TRS(root,turn,scale),shrub:variety==0?Evergreen13:Rhodo13));
                            // A second storey reaches over the water without
                            // putting trunks in the channel or across the path.
                            if(n==1&&x>779&&yaw<156&&Mathf.Abs(Vector2.Dot(q-FortCentre,FortSide))>5){
                                float h=.69f+.56f*size+.23f*variety;
                                var lean=Quaternion.AngleAxis(bank*12,Vector3.right)*turn;
                                block.grove.Add(new Tree(6+(int)yaw%9,Matrix4x4.TRS(root,lean,new Vector3(h*1.15f,h,h*1.12f))));
                            }
                        }
                        break;
                    }
                }
            }
        }

        // One mesh per finish, owned and released by the streaming block.
        sealed class FortBatch {
            readonly List<Vector3> points=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> indices=new List<int>();
            public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int k=points.Count;
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                float u=Vector3.Distance(a,b),v=Vector3.Distance(a,d);
                uv.Add(Vector2.zero);uv.Add(new Vector2(u,0));uv.Add(new Vector2(u,v));uv.Add(new Vector2(0,v));
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            }
            public void Beam(Vector3 a,Vector3 b,float width,float depth,Vector3 guide){
                Vector3 axis=(b-a).normalized,side=Vector3.Cross(guide,axis).normalized;
                Vector3 h=Vector3.Cross(axis,side)*(depth*.5f),w=side*(width*.5f);
                Face(a-w-h,a-w+h,a+w+h,a+w-h);
                Face(b-w-h,b+w-h,b+w+h,b-w+h);
                Face(a-w-h,a+w-h,b+w-h,b-w-h);
                Face(a+w-h,a+w+h,b+w+h,b+w-h);
                Face(a+w+h,a-w+h,b-w+h,b+w+h);
                Face(a-w+h,a-w-h,b-w-h,b-w+h);
            }
            // TrailBoards is a clamped atlas. Only its upper rows are timber.
            // Map the long edge of each plank or rail along the grain.
            public void MapBoards(){
                for(int i=0;i<uv.Count;i+=4){
                    float a=uv[i+1].x,b=uv[i+3].y;
                    float length=Mathf.Clamp(Mathf.Max(a,b)*.31f,.08f,.97f);
                    float x=.015f+(.97f-length)*((i/4*7)%13)/12f;
                    float y=.685f+.061f*((i/4*3)%5);
                    var start=new Vector2(x,y);
                    var along=new Vector2(length,0);
                    var across=new Vector2(0,.049f);
                    uv[i]=start;uv[i+1]=start+(a>b?along:across);
                    uv[i+2]=start+along+across;uv[i+3]=start+(a>b?across:along);
                }
            }
            public void MapTrail(){
                for(int i=0;i<points.Count;i++)uv[i]=new Vector2(points[i].x,points[i].z)*.29f;
            }
            public void Attach(Block block,string name,Material finish){
                var mesh=new Mesh{name=name,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                mesh.SetVertices(points);mesh.SetTriangles(indices,0);
                mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();
                mesh.UploadTextured();
                (block.bridgeMeshes??=new List<Mesh>()).Add(mesh);
                Make(block.root.transform,name,mesh,finish);
            }
        }

        void FortSpan(Block block){
            var steel=new FortBatch();var oxide=new FortBatch();var timber=new FortBatch();
            var path=new FortBatch();var stone=new FortBatch();var concrete=new FortBatch();
            var up=Vector3.up;
            var across=FortPoint(FortSide,0);
            Vector3 At(float t,float s,float h)=>FortAt(t,s,h);
            const float end=FortEnd,bot=-3.73f,top=-.53f,web=1.42f;
            const int bays=16;
            float Step(int i)=>Mathf.Lerp(-end,end,(float)i/bays);
            path.Beam(At(-end,0,-.09f),At(end,0,-.09f),3.86f,.18f,up);
            for(int i=0;i<=bays;i++){
                float a=Step(i),b=Step(i+1);
                steel.Beam(At(a,-1.93f,-.35f),At(a,1.93f,-.35f),.25f,.34f,up);
                if(i%2==0)steel.Beam(At(a,-web,bot),At(a,web,bot),.16f,.19f,up);
                foreach(int sign in new[]{-1,1}){
                    float rail=sign*FortRail,s=sign*web;
                    timber.Beam(At(a,rail,-.27f),At(a,rail,1.32f),.16f,.16f,across);
                    for(int j=0;j<4;j++){
                        float y=.22f+j*.335f;
                        steel.Beam(At(a,rail-sign*.1f,y),At(a,rail+sign*.145f,y),.043f,.043f,up);
                        if(i<bays)timber.Beam(At(a,rail+sign*.105f,y),At(b,rail+sign*.105f,y),.057f,.135f,up);
                    }
                    // Gusset plates sit outside the paired diagonal straps.
                    foreach(float y in new[]{bot,top}){
                        oxide.Beam(At(a-.19f,s+sign*.14f,y),At(a+.19f,s+sign*.14f,y),.04f,.42f,up);
                        for(int j=-1;j<=1;j+=2)
                            steel.Beam(At(a+.115f*j,s+sign*.15f,y),At(a+.115f*j,s+sign*.19f,y),.052f,.052f,up);
                    }
                    if(i==bays)continue;
                    steel.Beam(At(a,s,bot),At(b,s,bot),.29f,.33f,up);
                    steel.Beam(At(a,s,top),At(b,s,top),.3f,.37f,up);
                    oxide.Beam(At(a,s,bot+.17f),At(b,s,bot+.17f),.36f,.045f,up);
                    steel.Beam(At(a,s,bot),At(b,s,top),.187f,.14f,across);
                    oxide.Beam(At(a,s,top),At(b,s,bot),.125f,.105f,across);
                    if(i%2==0)steel.Beam(At(a,s,bot),At(Step(i+2),-s,bot),.095f,.085f,up);
                }
            }
            foreach(int sign in new[]{-1,1}){
                float seat=sign*(end+.47f);
                stone.Beam(At(seat,-2.45f,-6.55f),At(seat,2.45f,-6.55f),1.6f,5.6f,up);
                concrete.Beam(At(seat,-2.54f,-4.12f),At(seat,2.54f,-4.12f),2,.4f,up);
                stone.Beam(At(seat+.48f*sign,-2.25f,-2.18f),At(seat+.48f*sign,2.25f,-2.18f),1.76f,3.94f,up);
                for(int i=0;i<26;i++){
                    float a=sign*(end+i*.97f),b=a+sign*.97f;
                    Vector3 Approach(float t,float w){
                        var p=FortMap(t,w);
                        return FortPoint(p,FortPath(p,t));
                    }
                    for(int j=-4;j<4;j++){
                        float l=-sign*.48f*j,r=l-sign*.48f;
                        path.Face(Approach(a,l),Approach(b,l),Approach(b,r),Approach(a,r));
                    }
                    foreach(float w in new[]{-1.92f,1.92f}){
                        Vector3 l=Approach(a,w),r=Approach(b,w);
                        Vector3 Verge(float t){
                            var p=FortMap(t,w*1.39f);
                            return FortPoint(p,Data.Height(p)-.08f);
                        }
                        Vector3 outerL=Verge(a),outerR=Verge(b);
                        if(w*sign>0){(l,r)=(r,l);(outerL,outerR)=(outerR,outerL);}
                        stone.Face(l,r,outerR,outerL);
                    }
                }
            }
            FortRoad(concrete,steel);
            block.fortMaterials=new List<Material>();
            void Finish(FortBatch part,string name,string texture,float gloss,Color tint){
                var mat=Lit(Resources.Load<Texture2D>(texture),gloss);
                mat.SetColor("_BaseColor",tint);block.fortMaterials.Add(mat);
                part.Attach(block,"Norwottuck · "+name,mat);
            }
            Finish(steel,"iron","PavementGrain",.41f,new Color(.23f,.19f,.165f));
            Finish(oxide,"weathered plates","PavementGrain",.24f,new Color(.43f,.255f,.16f));
            Finish(timber,"timber","Bark",.17f,new Color(.94f,.76f,.55f));
            Finish(stone,"abutments","BankGranite",.14f,new Color(.62f,.58f,.51f));
            Finish(concrete,"bearings and road bridge","CampusConcrete",.21f,new Color(.89f,.86f,.78f));
            path.MapTrail();
            Finish(path,"trail","worn_asphalt_Diffuse",.17f,new Color(.74f,.74f,.7f));
        }

        // South East Street behind the trail. Recess the two barrels into
        // the existing graded road fill, without changing its driving surface.
        static void FortRoad(FortBatch concrete,FortBatch dark){
            Vector3 P(float s,float y,float x=854)=>new Vector3(x,y,-3576-s);
            concrete.Beam(P(-13,-45.41f,857),P(13,-45.41f,857),6,.64f,Vector3.up);
            foreach(int sign in new[]{-1,1}){
                Vector3 Arch(int i,float x){
                    float a=i*Mathf.PI/24;
                    return P(5.9f*sign-5.48f*Mathf.Cos(a),-48.45f+2.78f*Mathf.Sin(a),x);
                }
                for(int i=0;i<24;i++){
                    Vector3 a=Arch(i,854),b=Arch(i+1,854);
                    Vector3 Cap(Vector3 p)=>new Vector3(p.x,-45.1f,p.z);
                    concrete.Face(b,a,Cap(a),Cap(b));
                    concrete.Face(b,Arch(i+1,859),Arch(i,859),a);

                }
                concrete.Beam(P(sign*12.2f,-49,857),P(sign*12.2f,-45.1f,857),6,1.7f,Vector3.forward);
            }
            concrete.Beam(P(0,-49,856.8f),P(0,-45.1f,856.8f),6,.86f,Vector3.forward);
        }
    }
}
