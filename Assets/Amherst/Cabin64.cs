using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        sealed partial class StreetFleet
        {
            // Four rounded sections give the pads a rolled seam and a flatter center.
            sealed class Stitch64
            {
                readonly List<Vector3> points64=new();
                readonly List<Vector2> cloth64=new();
                readonly List<int> faces64=new();

                internal void Pad64(Vector3 center,Vector3 size,int finish,float rake=0,float taper=0){
                    var half=size*.5f;
                    int first=points64.Count;
                    float radius=Mathf.Min(.055f,Mathf.Min(half.x,half.z)*.74f);
                    for(int row=0;row<4;row++){
                        bool rim=row==0||row==3;
                        float y=half.y*(row<2?-1:1)*(rim?1:.62f);
                        float r=radius*(rim?.61f:1);
                        for(int i=0;i<12;i++){
                            float a=(i/3*2+i%3)*Mathf.PI*.25f;
                            float x=(i<3||i>=9?1:-1)*(half.x-radius)+Mathf.Cos(a)*r;
                            float z=(i<6?1:-1)*(half.z-radius)+Mathf.Sin(a)*r;
                            points64.Add(center+new Vector3(x*(1-taper*row/3f),y,z-rake*y));
                            cloth64.Add(new Vector2((finish+.5f)/8f,row==0?.12f:row==3?.78f:.44f));
                            int v=first+row*12+i,w=first+row*12+(i+1)%12;
                            if(row==0)continue;
                            Face64(v-12,v,w);Face64(v-12,w,w-12);
                        }
                    }
                    for(int i=1;i<11;i++){
                        Face64(first,first+i,first+i+1);
                        Face64(first+36,first+37+i,first+36+i);
                    }
                }
                void Face64(int a,int b,int c){faces64.Add(a);faces64.Add(b);faces64.Add(c);}
                internal Mesh Sew64(string label){
                    var mesh=new Mesh{name=label,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    mesh.SetVertices(points64);mesh.SetUVs(0,cloth64);mesh.SetTriangles(faces64,0);
                    mesh.RecalculateNormals();
                    points64.Clear();cloth64.Clear();faces64.Clear();
                    return mesh;
                }
            }

            // Inboard surface of the packed door at the armrest, in meters from center.
            static readonly float[] card64={.59f,.70f,.635f,.71f,.705f,.70f,.785f,.735f,.635f,.635f,.785f,.88f,.76f,.74f,.73f,.74f};
            readonly Mesh[] closed64=new Mesh[Shapes];
            readonly Mesh[][] split64=new Mesh[Shapes][];
            readonly Material[] upholstery64=new Material[3];
            readonly List<Car10Pose>[] nearby64=new List<Car10Pose>[Shapes*3];
            readonly List<int> used64=new(Shapes*3);
            readonly List<Car10Pose> driver64=new(1);
            int driven64;
            int Fabric64(int id,int finish)=>(finish%liveries+id)%3;

            void Tailor64(Material template){
                for(int i=0;i<3;i++){
                    var fabric=i==0?new Color32(64,66,71,255):i==1?new Color32(155,125,95,255):new Color32(112,116,119,255);
                    var map=new[]{fabric,new Color32(35,37,41,255),new Color32(49,50,53,255),new Color32(29,30,33,255),
                        new Color32(147,149,150,255),new Color32(19,21,24,255),new Color32(76,78,80,255),new Color32(170,159,137,255)};
                    var mask=new Color32[8];
                    for(int j=0;j<8;j++)mask[j]=new Color32((byte)(j==4?130:0),255,0,(byte)(j==4?152:j==0||j==3?26:72));
                    var mat=upholstery64[i]=Keep(new Material(template){enableInstancing=true});
                    mat.SetTexture("_BaseMap",Shaded18(map,Rows18.Colour));
                    var finish=Shaded18(mask,Rows18.Mask);
                    mat.SetTexture("_OcclusionMap",finish);mat.SetTexture("_MetallicGlossMap",finish);
                    LitGlow.Set(mat,Color.black);
                }
                var work=new Stitch64();
                for(int id=0;id<Cars18.Loaded;id++){
                    var b=Cars18.Body(id);
                    var pieces=split64[id]=new Mesh[b.pieces.Length];
                    Interior64(work,b,id);
                    pieces[0]=Keep(work.Sew64(b.name+" upholstery"));
                    for(int i=1;i<pieces.Length;i++){
                        Lining64(work,b,b.pieces[i-1],id);
                        pieces[i]=Keep(work.Sew64(b.name+" lining "+i));
                    }
                    var all=new CombineInstance[pieces.Length];
                    for(int i=0;i<all.Length;i++)all[i].mesh=pieces[i];
                    var mesh=closed64[id]=Keep(new Mesh{name=b.name+" cabin",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices});
                    mesh.CombineMeshes(all,true,false);
                    for(int i=0;i<3;i++)nearby64[id*3+i]=new List<Car10Pose>(16);
                }
            }

            static void Interior64(Stitch64 work,Cars18Body b,int id){
                var s=b.Seat;var wheel=b.Wheel;
                float side=card64[id],width=Mathf.Min(b.width*.74f,side-.038f);
                float floor=Mathf.Max(b.floor,id==Cars18.BoxTruck?.92f:0);
                float roof=Mathf.Min(b.roofInside,id==Cars18.BoxTruck?2.16f:b.height);
                // The sheet cars have low seat pans. The other four already have raised upholstery.
                if(b.sheet){
                    foreach(var seat in new[]{s,Cars18.V(b.passenger)}){
                        float w=Mathf.Min(.232f,side-Mathf.Abs(seat.x)-.018f);
                        work.Pad64(seat+new Vector3(0,-.073f,.096f),new Vector3(w*2,.135f,.445f),0,0,.05f);
                        for(int sign=-1;sign<=1;sign+=2){
                            float x=sign*(w-.034f);
                            work.Pad64(seat+new Vector3(x,-.029f,.09f),new Vector3(.068f,.097f,.39f),1);
                            work.Pad64(seat+new Vector3(x,.19f,-.181f),new Vector3(.075f,.443f,.121f),0,.27f,.22f);
                        }
                        // Sew three flutes onto the existing reclined back.
                        float pitch=(w*2-.116f)/3;
                        for(int flute=-1;flute<=1;flute++)
                            work.Pad64(seat+new Vector3(flute*pitch,.203f,-.195f),
                                new Vector3(pitch-.003f,.414f,.088f),0,.30f,.045f);
                        // The first sedan has flat backs with no separate head pads.
                        if(id==Cars18.Sedan)
                            work.Pad64(seat+new Vector3(0,.512f,-.274f),new Vector3(.255f,.183f,.119f),0,.15f,.13f);
                    }
                }
                // Leave the original rear bench, cargo bay or roll cage clear.
                float start=s.z-.19f,end=wheel.z+.165f;
                work.Pad64(new Vector3(0,floor+.003f,(start+end)*.5f),new Vector3(width*2,.022f,end-start),3);
                work.Pad64(new Vector3(0,floor+.076f,(start+end)*.5f),new Vector3(.167f,.158f,end-start),1,0,.25f);
                work.Pad64(new Vector3(0,s.y-.055f,s.z+.15f),new Vector3(.187f,.172f,.55f),2,0,.15f);
                work.Pad64(new Vector3(0,s.y+.047f,s.z),new Vector3(.17f,.05f,.254f),0);
                work.Pad64(new Vector3(0,s.y+.036f,s.z+.263f),new Vector3(.112f,.016f,.15f),5);
                work.Pad64(new Vector3(0,s.y+.078f,s.z+.272f),new Vector3(.052f,.095f,.065f),6,.18f,.1f);
                // A shallow binnacle stays behind the rim and below the sight line.
                float top=Mathf.Min(wheel.y+.117f,roof-.285f);
                work.Pad64(new Vector3(wheel.x,top,wheel.z+.114f),new Vector3(.30f,.042f,.095f),1,0,.18f);
                work.Pad64(new Vector3(wheel.x,top-.053f,wheel.z+.14f),new Vector3(.284f,.088f,.061f),5,.25f);
                work.Pad64(new Vector3(0,roof-.057f,s.z-(id==Cars18.Pickup?.01f:.121f)),new Vector3(width*1.55f,.021f,.478f),6);
                for(int sign=-1;sign<=1;sign+=2){
                    var door=b.pieces[sign<0?0:1];
                    float rear=door.panel52.box.min.z;
                    work.Pad64(new Vector3(sign*width,floor+.025f,(rear+door.Pivot.z)*.5f),new Vector3(.042f,.045f,door.Pivot.z-rear),2);
                    float high=roof-.125f,low=s.y+.08f;
                    work.Pad64(new Vector3(sign*(side-(id==Cars18.WhiteSedan||id==Cars18.Town?.165f:.115f)),(low+high)*.5f,rear-.042f),new Vector3(.049f,high-low,.072f),1,.06f,.28f);
                }
            }

            static void Lining64(Stitch64 work,Cars18Body b,Cars18Piece piece,int id){
                var box=piece.panel52.box;
                float sign=Mathf.Sign(piece.Pivot.x),skin=card64[id];
                float rear=box.min.z+.085f,front=Mathf.Min(piece.Pivot.z,box.max.z)-.086f;
                float span=front-rear,z=(front+rear)*.5f;
                float bottom=id==Cars18.Wagon?b.floor+.045f:Mathf.Max(box.min.y+.03f,b.floor+.016f);
                float top=Mathf.Min(box.max.y-.045f,b.Seat.y+.245f);
                float height=top-bottom;
                void Part(float inset,float y,float along,float depth,float h,float length,int color,float rake=0)=>
                    work.Pad64(new Vector3(sign*(skin-inset),bottom+y*height,z+along*span),new Vector3(depth,h,length*span),color,rake);
                // Keep the original skin. Wrap the latch end with a continuous rubber return.
                Part(id==Cars18.WhiteSedan?.025f:-.013f,.5f,-.475f,.06f,height,.047f,2);
                float depth=id is Cars18.Wagon or Cars18.Hatchback or Cars18.Pickup or Cars18.BoxTruck or Cars18.WhiteSedan?.032f:.08f;
                Part(.015f-depth*.5f,.53f,0,depth,height*.83f,id==Cars18.Hatchback?.70f:.87f,2);
                Part(.006f,.68f,0,.027f,height*.41f,.83f,0);
                Part(.037f,.51f,-.065f,.082f,.056f,.55f,1);
                Part(.026f,.802f,.214f,.027f,.067f,.207f,5);
                Part(.047f,.803f,.214f,.023f,.022f,.149f,4,.4f);
                Part(.024f,.194f,.027f,.053f,.102f,.63f,1);
                Part(.027f,.194f+.05f/height,.027f,.034f,.009f,.56f,5);
            }

            void Queue64(int id,int finish,Car10Pose pose,bool driver){
#if AMHERST_TESTS
                long begin64=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                int key=id*3+Fabric64(id,finish);
                var batch=driver?driver64:nearby64[key];
                if(driver)driven64=key;
                else if(batch.Count==0)used64.Add(key);
                batch.Add(pose);
#if AMHERST_TESTS
                ticks64+=System.Diagnostics.Stopwatch.GetTimestamp()-begin64;
#endif
            }
            void Draw64(){
                if(driver64.Count>0){
                    Render(driver64,upholstery64[driven64%3],closed64[driven64/3],true,true);
                    driver64.Clear();
                }
                foreach(int key in used64){
                    var batch=nearby64[key];
                    Render(batch,upholstery64[key%3],closed64[key/3],false,true);
                    batch.Clear();
                }
                used64.Clear();
            }
        }
    }
}
