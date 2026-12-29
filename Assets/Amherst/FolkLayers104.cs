using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Joints104 {
            internal Vector3 hip,chest,head,left,right,el,er,wl,wr,tl,tr,kl,kr,al,ar;
            internal Quaternion face;
            internal Joints104(CastRig r,Quaternion rest){
                hip=r.pelvis.position;chest=r.spine.position;head=r.head.position;
                left=r.left.upper.position;right=r.right.upper.position;
                el=r.left.lower.position;er=r.right.lower.position;
                wl=r.left.wrist.position;wr=r.right.wrist.position;
                tl=r.left.thigh.position;tr=r.right.thigh.position;
                kl=r.left.knee.position;kr=r.right.knee.position;
                al=r.left.ankle.position;ar=r.right.ankle.position;
                face=r.head.rotation*rest;
            }
            internal void Place(Vector3 at,Quaternion q,float size){
                Vector3 P(Vector3 v)=>at+q*(v*size);
                hip=P(hip);chest=P(chest);head=P(head);face=q*face;
                left=P(left);right=P(right);el=P(el);er=P(er);wl=P(wl);wr=P(wr);
                tl=P(tl);tr=P(tr);kl=P(kl);kr=P(kr);al=P(al);ar=P(ar);
            }
        }
        readonly Quaternion[] faceRest104=new Quaternion[12];

        // One moving mesh for all additions. Fixed indices let each frame upload only visible vertices.
        sealed class Cloth104 {
            struct Vertex {internal Vector3 p,n;internal Vector2 uv;}
            const int Sides=8,Max=FolkCapacity*32;
            readonly Vertex[] points=new Vertex[Max*Sides*2];
            readonly Mesh mesh=new Mesh{name="Street layers"};
            readonly MeshRenderer view;
            readonly Vector2[] circle=new Vector2[Sides];
            int count;
#if AMHERST_TESTS
            internal long Bytes104()=>points.LongLength*32+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);
#endif
            Bounds bounds;
            const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
            internal Cloth104(Transform parent,FolkLooks owner){
                var go=new GameObject("Street layers");
                go.transform.SetParent(parent,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                view=go.AddComponent<MeshRenderer>().Unbounced();
                view.enabled=false;view.shadowCastingMode=ShadowCastingMode.Off;
                view.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                var m=Valley.NewMaterial("Lit");
                var palette=new Texture2D(colors104.Length,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                palette.SetPixels32(colors104);palette.Apply(false,true);
                m.SetTexture("_BaseMap",palette);m.SetColor("_BaseColor",Color.white);
                m.SetFloat("_Smoothness",.19f);m.SetFloat("_Cull",0);
                view.sharedMaterial=m;owner.Own(mesh);owner.Own104(m);owner.Own104(palette);
                for(int i=0;i<Sides;i++){
                    float a=i*Mathf.PI*2/Sides;
                    circle[i]=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                }
                mesh.MarkDynamic();
                mesh.SetVertexBufferParams(points.Length,new VertexAttributeDescriptor(VertexAttribute.Position),
                    new VertexAttributeDescriptor(VertexAttribute.Normal),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                int[] indices=new int[Max*Sides*6];
                for(int i=0,k=0;i<points.Length;i+=2*Sides)for(int j=0;j<Sides;j++){
                    int a=i+j,b=i+(j+1)%Sides;
                    indices[k++]=a;indices[k++]=b;indices[k++]=a+Sides;
                    indices[k++]=b;indices[k++]=b+Sides;indices[k++]=a+Sides;
                }
                mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt32);
                mesh.SetIndexBufferData(indices,0,0,indices.Length,Flags);
                mesh.subMeshCount=1;
            }
            internal void Begin()=>count=0;
            internal void End(){
                if(view.enabled!=(count!=0))view.enabled=count!=0;
                if(count==0)return;
                mesh.SetVertexBufferData(points,0,0,count,0,Flags);
                bounds.Expand(5);
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,count*3){bounds=bounds,vertexCount=count},Flags);
                mesh.bounds=bounds;
            }
            void Band(Vector3 a,Vector3 b,Vector3 x,Vector3 z,float w,float d,float w2,float d2,int color){
                var uv=new Vector2((color+.5f)/colors104.Length,.5f);
                for(int i=0;i<Sides;i++){
                    var u=x*circle[i].x;var v=z*circle[i].y;
                    points[count+i]=new Vertex{p=a+u*w+v*d,n=u+v,uv=uv};
                    points[count+i+Sides]=new Vertex{p=b+u*w2+v*d2,n=u+v,uv=uv};
                }
                count+=2*Sides;
            }
            void Tube(Vector3 a,Vector3 b,float r,float end,int dye){
                var axis=(b-a).normalized;
                var x=Vector3.Cross(axis,Mathf.Abs(axis.z)<.9f?Vector3.forward:Vector3.right).normalized;
                Band(a,b,x,Vector3.Cross(x,axis),r,r,end,end,dye);
            }
            internal void Wear(Folk f,Cut104 cut,in Joints104 j,float size,People20Library.Person body,bool close){
                if(count==0)bounds=new Bounds(j.chest,Vector3.zero);else bounds.Encapsulate(j.chest);
                int key=Key104(f),accent=Roll104(f,31,12),top=Top104(key);
                int outer=cut switch{Cut104.Safety=>20,Cut104.Denim=>4,Cut104.Office=>31,Cut104.Rain=>accent==3?30:accent,_=>top};
                var x=(j.right-j.left).normalized;
                var z=Vector3.Cross(x,j.chest-j.hip).normalized;
                var y=Vector3.Cross(z,x);
                float s=size;
                var shoulder=(j.left+j.right)*.5f;
                float back=Mathf.Clamp(body.back,.085f,.18f),front=Mathf.Clamp(body.front,.10f,.20f);
                var center=z*((front-back)*.5f*s);
                var neck=shoulder+y*(.055f*s)+center;
                var waist=j.hip+y*(.015f*s)+center;
                float depth=(front+back)*.5f+.022f;
                float width=Mathf.Clamp((j.right-j.left).magnitude*.5f/s,.165f,.23f);
                void Ring(Vector3 a,Vector3 b,float w,float d,float w2,float d2,int dye)=>
                    Band(a,b,x,z,w*s,d*s,w2*s,d2*s,dye);
                void Sleeve(Vector3 arm,Vector3 elbow,Vector3 hand,int dye){
                    // Both panels share the same ring through the bend.
                    var axis=(elbow-hand).normalized;
                    var across=Vector3.Cross(axis,Mathf.Abs(axis.z)<.9f?Vector3.forward:Vector3.right).normalized;
                    var along=Vector3.Cross(across,axis);
                    var seam=Vector3.Lerp(arm,elbow,.26f);
                    var cuff=Vector3.Lerp(hand,elbow,.05f);
                    var upper=(arm-elbow).normalized;
                    var turn=Quaternion.FromToRotation(axis,upper);
                    Band(cuff,elbow,across,along,.041f*s,.041f*s,.064f*s,.064f*s,dye);
                    Band(elbow,seam,across,along,.064f*s,.064f*s,.084f*s,.084f*s,dye);
                    for(int k=count-Sides;k<count;k++){
                        points[k].n=turn*points[k].n;
                        points[k].p=seam+points[k].n*(.084f*s);
                    }
                    Band(seam,arm,turn*across,turn*along,.084f*s,.084f*s,.047f*s,.047f*s,dye);
                    if(close)Tube(hand,cuff,.034f*s,.041f*s,cut==Cut104.Office?19:dye);
                }
                bool shell=cut is Cut104.Safety or Cut104.Puffer or Cut104.Rain or Cut104.Denim or Cut104.Office;
                bool relaxed=f.park100!=null||f.state==FolkState.Sitting;
                if(shell){
                    int bands=close&&cut==Cut104.Puffer?4:1;
                    var upper=neck-y*(.05f*s);
                    for(int k=0;k<bands;k++){
                        var a=Vector3.Lerp(waist,upper,k/(float)bands);
                        var b=Vector3.Lerp(waist,upper,(k+1f)/bands);
                        float w=Mathf.Lerp(.194f,width,k/(float)bands);
                        if(bands==1)Ring(a,b,w,depth,width,depth,outer);
                        else{
                            var mid=(a+b)*.5f;
                            Ring(a,mid,w,depth,w+.014f,depth+.014f,outer);
                            Ring(mid,b,w+.014f,depth+.014f,w,depth,outer);
                        }
                    }
                    Ring(upper,neck,width,depth,.09f,.086f,outer);
                    if(cut==Cut104.Safety){
                        var stripe=Vector3.Lerp(waist,upper,.32f);
                        Ring(stripe,stripe+y*(.042f*s),.212f,depth+.006f,.212f,depth+.006f,21);
                    }
                    if(close)for(int side=-1;side<=1;side+=2){
                        var seam=z*(depth*s)+x*(side*.018f*s);
                        Tube(waist+seam,upper+seam+x*(side*.034f*s),.009f*s,.013f*s,cut==Cut104.Denim?19:22);
                    }
                }
                if(cut!=Cut104.Apron){
                    int sleeve=shell&&cut!=Cut104.Puffer&&cut!=Cut104.Safety?outer:top;
                    Sleeve(j.left,j.el,j.wl,sleeve);Sleeve(j.right,j.er,j.wr,sleeve);
                }
                if(cut==Cut104.Apron){
                    var bib=neck+z*(depth*s);
                    var belt=waist+z*(depth*s);
                    Ring(belt,bib,.173f,.028f,.091f,.021f,16);
                    Ring(belt-y*(.23f*s),belt,.19f,.041f,.173f,.028f,16);
                    Ring(belt,belt+y*(.026f*s),.177f,.035f,.177f,.035f,8);
                }
                if(cut==Cut104.Skirt&&!relaxed){
                    var knees=(j.kl+j.kr)*.5f;
                    var hem=Vector3.Lerp(knees,(j.al+j.ar)*.5f,.52f);
                    float swing=Mathf.Abs(Vector3.Dot(j.kl-j.kr,z))*.5f/s;
                    Ring(knees,waist,.267f,.19f+swing,.204f,.162f,Leg104(key));
                    Ring(hem,knees,.30f,.235f+swing,.267f,.19f+swing,Leg104(key));
                }
                if(cut is Cut104.Hoodie or Cut104.Rain){
                    var fold=neck-z*(back*s);
                    if((f.wear&Pack22)==0)Ring(fold-y*(.184f*s),fold,.064f,.032f,.159f,.079f,outer);
                    Ring(neck-y*(.049f*s),neck+y*(.025f*s),.152f,.118f,.127f,.102f,outer);
                }else if(cut is Cut104.Flannel or Cut104.Denim or Cut104.Office)
                    Ring(neck-y*(.056f*s),neck+y*(.012f*s),.138f,.123f,.084f,.089f,outer);
                else if(cut==Cut104.Knit&&accent%2==0){
                    Ring(neck-y*(.067f*s),neck+y*(.027f*s),.153f,.136f,.127f,.113f,accent);
                    var end=neck+(z*depth-x*.063f)*s;
                    Ring(end-y*(s*.25f),end,.045f,.021f,.054f,.03f,accent);
                }
                void Leg(Vector3 ankle,Vector3 knee,Vector3 thigh){
                    int leg=Leg104(key),shoe=Shoe104(key);
                    var cuff=Vector3.Lerp(ankle,knee,.32f);
                    if(leg!=14&&close){
                        Tube(ankle,knee,s*.071f,s*.088f,leg);
                        var axis=(knee-ankle).normalized;
                        var edge=Vector3.Cross(axis,Mathf.Abs(axis.z)<.9f?Vector3.forward:Vector3.right).normalized;
                        Band(knee,Vector3.Lerp(knee,thigh,.43f),edge,Vector3.Cross(edge,axis),s*.088f,s*.088f,s*.082f,s*.082f,leg);
                    }
                    if(shoe!=19)Tube(ankle,cuff,s*.079f,s*.083f,shoe);
                }
                if(cut!=Cut104.Skirt){
                    Leg(j.al,j.kl,j.tl);Leg(j.ar,j.kr,j.tr);
                }
                var h=j.head;var right=j.face*Vector3.right;var forward=j.face*Vector3.forward;
                var up=j.face*Vector3.up;
                var brow=h+(up*.128f+forward*.017f)*s;
                if(Roll104(f,92,6)==1){
                    Band(brow-up*(.015f*s),brow+up*(.024f*s),right,forward,.112f*s,.132f*s,.113f*s,.133f*s,accent);
                    Band(brow+up*(.024f*s),brow+up*(.10f*s),right,forward,.11f*s,.13f*s,.073f*s,.086f*s,accent);
                    Band(brow+up*(.10f*s),brow+up*(.127f*s),right,forward,.073f*s,.086f*s,0,0,accent);
                }
                else if(body.female&&Roll104(f,93,4)==0){
                    var bun=brow-forward*(.119f*s);
                    Band(bun-up*(.061f*s),bun,right,forward,0,0,.061f*s,.065f*s,Hair104(key));
                    Band(bun,bun+up*(.061f*s),right,forward,.061f*s,.065f*s,0,0,Hair104(key));
                }
                if(close&&(Gray104(key)||Roll104(f,17,5)==0)){
                    var bridge=brow+(forward*.106f-up*.039f)*s;
                    Tube(bridge-right*(.069f*s),bridge+right*(.069f*s),.003f*s,.003f*s,17);
                    for(int i=-1;i<=1;i+=2){
                        var rim=bridge+right*(i*.036f*s)-up*(.014f*s);
                        Band(rim-forward*(.005f*s),rim,right,up,.032f*s,.023f*s,.032f*s,.023f*s,17);
                    }
                }
                if(close&&!body.female&&Roll104(f,46,4)==0){
                    var chin=h+forward*(.076f*s);
                    Band(chin-up*(.041f*s),chin+up*(.026f*s),right,forward,.036f*s,.038f*s,.071f*s,.056f*s,Hair104(key));
                }
            }
        }
    }
}
