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

#if AMHERST_TESTS
                internal readonly List<string> labels67=new();
#endif
                internal void Pad64(string part,Vector3 center,Vector3 size,int finish,float rake=0,float taper=0){
#if AMHERST_TESTS
                    labels67.Add(part);
#endif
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
                internal void Append67(Stitch64 source){
#if AMHERST_TESTS
                    labels67.AddRange(source.labels67);
#endif
                    int start=points64.Count;
                    points64.AddRange(source.points64);
                    cloth64.AddRange(source.cloth64);
                    foreach(int v in source.faces64)faces64.Add(start+v);
                }
                internal void Wrap67(Vector3[] edge,float sign,float skin,bool frame){
                    int n=edge.Length;
                    var inner=new Vector3[n];
                    var center=Vector3.zero;
                    for(int i=0;i<n;i++){
                        var v=edge[i];
                        v.x-=sign*Mathf.Clamp(sign*v.x-skin-.008f,.06f,.12f);
                        inner[i]=v;
                        center+=v;
                    }
                    center/=n;
                    center.x=sign*(skin+.008f);
                    void Point(Vector3 v){
                        points64.Add(v);cloth64.Add(new Vector2(2.5f/8,.44f));
                    }
                    void Face(int a,int b,int c){
                        if((sign>0)!=frame)Face64(a,b,c);
                        else Face64(a,c,b);
                    }
                    for(int i=0;i<n;i++){
                        int j=(i+1)%n;
                        // The fixed reveal faces into the opening. Leave the window clear.
                        if(frame&&edge[i].y>center.y&&edge[j].y>center.y&&
                            Mathf.Abs(edge[i].y-edge[j].y)<.0001f)continue;
                        int k=points64.Count;
                        Point(edge[i]);Point(edge[j]);Point(inner[j]);Point(inner[i]);
                        Face(k,k+1,k+2);Face(k,k+2,k+3);
                        if(frame)continue;
                        // Step down to the card behind its padded face.
                        var a=Vector3.Lerp(inner[i],center,.18f);a.x=center.x;
                        var b=Vector3.Lerp(inner[j],center,.18f);b.x=center.x;
                        Point(inner[i]);Point(inner[j]);Point(b);Point(a);Point(center);
                        Face(k+4,k+5,k+6);Face(k+4,k+6,k+7);Face(k+7,k+6,k+8);
                    }
                }
                void Face64(int a,int b,int c){faces64.Add(a);faces64.Add(b);faces64.Add(c);}
                internal Mesh Sew64(string label){
                    var mesh=new Mesh{name=label,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    mesh.SetVertices(points64);mesh.SetUVs(0,cloth64);mesh.SetTriangles(faces64,0);
                    mesh.RecalculateNormals();
#if AMHERST_TESTS
                    labels67.Clear();
#endif
                    points64.Clear();cloth64.Clear();faces64.Clear();
                    return mesh;
                }
            }

            // Inboard surface of the packed door at the armrest, in meters from center.
            static readonly float[] card64={.59f,.70f,.635f,.71f,.705f,.70f,.785f,.735f,.635f,.635f,.785f,.88f,.76f,.74f,.73f,.74f,.784f,.875f,.75f};
            readonly Mesh[] closed64=new Mesh[Shapes];
            readonly Mesh[][] split64=new Mesh[Shapes][];
            readonly Material[] upholstery64=new Material[3];
            readonly List<Car10Pose>[] nearby64=new List<Car10Pose>[Shapes*3];
            readonly List<int> used64=new(Shapes*3);
            readonly List<Car10Pose> driver64=new(1);
            int driven64;
            int Fabric64(int id,int finish)=>(finish%liveries+id)%3;

            // Weld split normals by position. Only edges used once border the cut.
            static Vector3[] Rim67(Vector3[] p,int[] indices,int first,int count,float belt,float width,int samples){
                var edges=new Dictionary<(Vector3,Vector3),int>();
                var outline=new List<(Vector3 a,Vector3 b)>();
                var box=new Bounds(p[indices[first]],Vector3.zero);
                for(int i=first;i<first+count;i+=3){
                    Vector3 cut=default;
                    bool crossed=false;
                    for(int j=0;j<3;j++){
                        var a=p[indices[i+j]];var b=p[indices[i+(j+1)%3]];
                        box.Encapsulate(a);
                        if(a.y>belt&&b.y>belt)continue;
                        if(a.y>b.y||a.y==b.y&&(a.z>b.z||a.z==b.z&&a.x>b.x))(a,b)=(b,a);
                        edges.TryGetValue((a,b),out int uses);
                        edges[(a,b)]=uses+1;
                        if(b.y<=belt)continue;
                        var hit=Vector3.Lerp(a,b,(belt-a.y)/(b.y-a.y));
                        if(crossed)outline.Add((cut,hit));
                        cut=hit;crossed=true;
                    }
                }
                foreach(var pair in edges){
                    if(pair.Value!=1)continue;
                    var (a,b)=pair.Key;
                    if(b.y>belt)b=Vector3.Lerp(a,b,(belt-a.y)/(b.y-a.y));
                    outline.Add((a,b));
                }
                // Take the farthest crossing so handle holes don't become jambs.
                var center=box.center;
                center.y=(box.min.y+belt)*.5f;
                var rim=new Vector3[samples];
                for(int i=0;i<samples;i++){
                    float angle=i*2*Mathf.PI/samples;
                    float y=Mathf.Sin(angle)*(belt-box.min.y),z=Mathf.Cos(angle)*box.size.z;
                    float best=0;
                    foreach(var (a,b) in outline){
                        var delta=b-a;var r=a-center;
                        float det=y*delta.z-z*delta.y;
                        if(Mathf.Abs(det)<1e-9f)continue;
                        float u=(r.y*z-r.z*y)/det;
                        if(u<0||u>1)continue;
                        float t=(r.y*delta.z-r.z*delta.y)/det;
                        // A folded lip can share the same outline as the outside face.
                        var hit=a+delta*u;
                        if(Mathf.Abs(hit.x)>width+.005f)continue; // The mirror isn't part of the jamb.
                        if(t>best+.002f||t>0&&t>=best-.002f&&Mathf.Abs(hit.x)>Mathf.Abs(rim[i].x)){
                            best=Mathf.Max(t,best);rim[i]=hit;
                        }
                    }
                }
                // Bridge breaks where trim takes over from paint.
                for(int i=0;i<samples;i++){
                    if(rim[i]!=Vector3.zero)continue;
                    int before=1,after=1;
                    while(before<samples&&rim[(i+samples-before)%samples]==Vector3.zero)before++;
                    while(after<samples&&rim[(i+after)%samples]==Vector3.zero)after++;
                    rim[i]=Vector3.Lerp(rim[(i+samples-before)%samples],rim[(i+after)%samples],before/(float)(before+after));
                }
                return rim;
            }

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
                    if(Cars18.Have21(id)!=id)continue;
                    var b=Cars18.Body(id);
                    var pieces=split64[id]=new Mesh[b.pieces.Length];
                    var shell=parts[id*Levels].shell;
                    var glass=parts[id*Levels].windows;
                    var verts=shell.vertices;var paint=shell.GetTriangles(0);
                    var panes=glass.vertices;var clear=glass.triangles;
                    Homecoming.FleetPane80(id,panes,clear);
                    int start=b.bodyIndices,window=b.glassIndices;
                    // These packs put one edge of the door on the texture sheet.
                    var trim=id is Cars18.Taxi or Cars18.Police or Cars18.Ambulance?shell.GetTriangles(1):null;
                    int dress=b.trimIndices;
                    int[] lengths=null;
                    if(id==Cars18.Wagon){
                        var cut=new Doors18.Whole(shell);
                        cut.Cards64(id,b,paint.Length);
                        lengths=cut.Cards64(id,b,0,true);
                        paint=cut.Paint67;
                        start=lengths[0];
                    }
                    var closed=new Stitch64();
                    var frame=new Stitch64();
                    Interior64(frame,b,id);
                    closed.Append67(frame);
#if AMHERST_TESTS
                    var pads=padCounts67[id]=new int[pieces.Length];
                    pads[0]=frame.labels67.Count;
#endif
                    for(int i=1;i<pieces.Length;i++){
                        var piece=b.pieces[i-1];
                        int count=lengths==null?piece.shell:lengths[i];
                        float belt=piece.panel52.box.max.y;
                        for(int j=window;j<window+piece.glass;j++)belt=Mathf.Min(belt,panes[clear[j]].y);
                        var indices=paint;
                        if(trim!=null){
                            indices=new int[count+piece.trim];
                            System.Array.Copy(paint,start,indices,0,count);
                            System.Array.Copy(trim,dress,indices,count,piece.trim);
                            dress+=piece.trim;
                        }
                        // Cars with baked inner skins already have the folded edge and jamb.
                        var rim=id>=Cars18.Juniper124?null:Rim67(verts,indices,trim==null?start:0,trim==null?count:indices.Length,
                            belt-.006f,b.width,pieces.Length>3?52:96);
                        start+=count;window+=piece.glass;
                        float sign=Mathf.Sign(piece.Pivot.x);
                        Lining64(work,b,piece,id);
                        closed.Append67(work);
#if AMHERST_TESTS
                        pads[i]=work.labels67.Count;
#endif
                        if(rim!=null){
                            float skin=Skin67(id,sign);
                            work.Wrap67(rim,sign,skin,false);
                            frame.Wrap67(rim,sign,skin,true);
                        }
                        pieces[i]=Keep(work.Sew64(b.name+" lining "+i));
                    }
                    pieces[0]=Keep(frame.Sew64(b.name+" upholstery"));
#if AMHERST_TESTS
                    labels67[id]=closed.labels67.ToArray();
#endif
                    closed64[id]=Keep(closed.Sew64(b.name+" cabin"));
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
                    bool low=b.roofInside-s.y<.72f;
                    foreach(var seat in new[]{s,Cars18.V(b.passenger)}){
                        float w=Mathf.Min(.232f,side-Mathf.Abs(seat.x)-.018f);
                        work.Pad64("cushion",seat+new Vector3(0,-.073f,.096f),new Vector3(w*2,.135f,.445f),0,0,.05f);
                        for(int sign=-1;sign<=1;sign+=2){
                            float x=sign*(w-(low?.022f:.034f));
                            work.Pad64("seat_bolster",seat+new Vector3(x,low?-.046f:-.029f,.09f),new Vector3(low?.044f:.068f,.097f,.39f),1);
                            work.Pad64("back_bolster",seat+new Vector3(x,.19f,-.181f),new Vector3(.075f,.443f,.121f),0,.27f,.22f);
                        }
                        // Sew three flutes onto the existing reclined back.
                        float pitch=(w*2-.116f)/3;
                        for(int flute=-1;flute<=1;flute++)
                            work.Pad64("back_flute",seat+new Vector3(flute*pitch,.203f,-.195f),
                                new Vector3(pitch-.003f,.414f,.088f),0,.30f,.045f);
                        // The first sedan has flat backs with no separate head pads.
                        if(id==Cars18.Sedan)
                            work.Pad64("headrest",seat+new Vector3(0,.512f,-.274f),new Vector3(.255f,.183f,.119f),0,.15f,.13f);
                    }
                }
                // Leave the original rear bench, cargo bay or roll cage clear.
                float start=s.z-.19f,end=wheel.z+.165f;
                work.Pad64("carpet",new Vector3(0,floor+.003f,(start+end)*.5f),new Vector3(width*2,.022f,end-start),3);
                if(id>=Cars18.Juniper124){
                    // The upholstered center post stays in place when either door opens.
                    float post=b.pieces[2].Pivot.z;
                    for(int sign=-1;sign<=1;sign+=2)
                        work.Pad64("pillar",new Vector3(sign*(side-.078f),(s.y+roof)*.5f,post),
                            new Vector3(.044f,roof-s.y,.071f),1,.064f,.15f);
                    return;
                }
                work.Pad64("tunnel",new Vector3(0,floor+.076f,(start+end)*.5f),new Vector3(.167f,.158f,end-start),1,0,.25f);
                work.Pad64("console",new Vector3(0,s.y-.055f,s.z+.15f),new Vector3(.187f,.172f,.55f),2,0,.15f);
                work.Pad64("lid",new Vector3(0,s.y+.047f,s.z),new Vector3(.17f,.05f,.254f),0);
                work.Pad64("shifter_base",new Vector3(0,s.y+.036f,s.z+.263f),new Vector3(.112f,.016f,.15f),5);
                work.Pad64("shifter",new Vector3(0,s.y+.078f,s.z+.272f),new Vector3(.052f,.095f,.065f),6,.18f,.1f);
                // A shallow binnacle stays behind the rim and below the sight line.
                float top=Mathf.Min(wheel.y+.117f,roof-.285f);
                work.Pad64("dash_hood",new Vector3(wheel.x,top,wheel.z+.114f),new Vector3(.30f,.042f,.095f),1,0,.18f);
                work.Pad64("gauges",new Vector3(wheel.x,top-.053f,wheel.z+.14f),new Vector3(.284f,.088f,.061f),5,.25f);
                work.Pad64("headliner",new Vector3(0,roof-.057f,s.z-(id==Cars18.Pickup?.01f:.121f)),new Vector3(width*1.55f,.021f,.478f),6);
                for(int sign=-1;sign<=1;sign+=2){
                    var door=b.pieces[sign<0?0:1];
                    float rear=door.panel52.box.min.z;
                    work.Pad64("sill",new Vector3(sign*width,floor+.025f,(rear+door.Pivot.z)*.5f),new Vector3(.042f,.045f,door.Pivot.z-rear),2);
                    float high=roof-.125f,low=s.y+.08f;
                    work.Pad64("pillar",new Vector3(sign*(side-(id==Cars18.WhiteSedan||id==Cars18.Town?.165f:.115f)),(low+high)*.5f,rear-.042f),new Vector3(.049f,high-low,.072f),1,.06f,.28f);
                }
            }

            // Leave room at the left elbow and the outside of the rim.
            static float Skin67(int id,float sign)=>card64[id]+(sign>0?0:id switch{
                Cars18.Sedan=>.033f,Cars18.BoxTruck=>.006f,
                Cars18.Wagon or Cars18.Hatchback or Cars18.Pickup or Cars18.Muscle or Cars18.Police or Cars18.Sedan2=>.012f,
                _=>0
            });

            static void Lining64(Stitch64 work,Cars18Body b,Cars18Piece piece,int id){
                var box=piece.panel52.box;
                float sign=Mathf.Sign(piece.Pivot.x),skin=Skin67(id,sign);
                bool narrow=skin>card64[id];
                float rear=box.min.z+.085f,front=Mathf.Min(piece.Pivot.z,box.max.z)-.086f;
                float span=front-rear,z=(front+rear)*.5f;
                float bottom=id==Cars18.BoxTruck?.92f:id==Cars18.Wagon?b.floor+.045f:Mathf.Max(box.min.y+.03f,b.floor+.016f);
                float top=Mathf.Min(box.max.y-.045f,b.Seat.y+.245f);
                float height=top-bottom;
                void Part(string label,float inset,float y,float along,float depth,float h,float length,int color,float rake=0)=>
                    work.Pad64(label,new Vector3(sign*(skin-inset),bottom+y*height,z+along*span),new Vector3(depth,h,length*span),color,rake);
                float depth=id is Cars18.Wagon or Cars18.Hatchback or Cars18.Pickup or Cars18.BoxTruck or Cars18.WhiteSedan?.032f:.08f;
                if(narrow)depth=.024f;
                if(id==Cars18.Suv&&sign<0)
                    work.Pad64("mirror_trim",new Vector3(-.644f,.971f,.818f),new Vector3(.023f,.195f,.178f),1,.33f,.12f);
                if(id>=Cars18.Juniper124){
                    // The shell carries the armrest, handle and switches. Keep the pocket clear of the rear arch.
                    Part("insert",.008f,.69f,.04f,.023f,height*.42f,.72f,0);
                    Part("pocket",.015f,.22f,.18f,.045f,.085f,.42f,1);
                    return;
                }
                Part("card",.015f-depth*.5f,.53f,0,depth,height*.83f,id==Cars18.Hatchback?.70f:.87f,2);
                Part("insert",.006f,.68f,0,.027f,height*.41f,.83f,0);
                Part("armrest",narrow?.014f:.037f,.51f,-.065f,narrow?.044f:.082f,.056f,.55f,1);
                Part("handle_recess",narrow?.013f:.026f,.802f,.214f,.027f,.067f,.207f,5);
                Part("handle",narrow?.024f:.047f,.803f,.214f,.023f,.022f,.149f,4,.4f);
                Part("pocket",.024f,.194f,.027f,.053f,.102f,.63f,1);
                Part("pocket_lip",.027f,.194f+.05f/height,.027f,.034f,.009f,.56f,5);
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
