using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Work in meters while the prefab is still in bind pose.
        sealed class Tailor105 {
            enum Panel { Skin, Hair, Shirt, Sleeve, Arm, Shorts, Leg, Shoe, Skip }
            readonly Matrix4x4 world,local;
            readonly Matrix4x4[] bind;
            readonly Vector3[] p,n,smooth;
            readonly Vector2[] uv;
            readonly Vector4[] tangent;
            readonly BoneWeight[] weight;
            readonly int[] tri,weld;
            readonly bool[] front;
            readonly Vector3[] shift;
            readonly Panel[] panel;
            readonly int head,chest,hips;
            readonly Vector3 brow,neck,waist;
            readonly Vector3[] elbow=new Vector3[2],wrist=new Vector3[2],knee=new Vector3[2],ankle=new Vector3[2];
            readonly Bounds[] foot=new Bounds[2];
            Bounds skull,seat,collar;
            readonly List<Vector3> points=new(3500),normals=new(3500);
            readonly List<Vector4> tangents=new(3500);
            readonly List<Vector2> tex=new(3500);
            readonly List<BoneWeight> joints=new(3500);
            readonly List<int> skin=new(5000),cloth=new(10000);
            readonly int[,] index;
            readonly Dictionary<(int,int),(int a,int b,Panel part)> border=new();
            readonly int[] next;
            readonly List<int>[] loops=new List<int>[8];
            readonly int[] original;
            readonly int rig;
            internal Tailor105(CastRig r,int rig){
                this.rig=rig;
                var view=r.person.mid;
                var source=view.sharedMesh;bind=source.bindposes;
                world=view.transform.localToWorldMatrix;local=world.inverse;
                p=source.vertices;n=source.normals;uv=source.uv;weight=source.boneWeights;
                tangent=source.tangents;tri=source.triangles;
                var bones=view.bones;
                int Bone(Transform t){
                    for(;t;t=t.parent){
                        int k=System.Array.IndexOf(bones,t);
                        if(k>=0)return k;
                    }
                    return 0;
                }
                head=Bone(r.head);chest=Bone(r.named["Bip01 Spine2"]);hips=Bone(r.pelvis);
                waist=r.pelvis.position;
                neck=(r.left.upper.position+r.right.upper.position)*.5f;
                brow=r.head.position+Vector3.up*.115f;
                for(int s=0;s<2;s++){
                    bool leftFirst=r.left.upper.position.x<r.right.upper.position.x;
                    var side=leftFirst==(s==0)?r.left:r.right;
                    thigh[s]=Bone(side.thigh);footBone[s]=Bone(side.ankle);shin[s]=Bone(side.knee);
                    elbow[s]=side.lower.position;wrist[s]=side.wrist.position;
                    knee[s]=side.knee.position;ankle[s]=side.ankle.position;
                    foot[s]=new Bounds(ankle[s],Vector3.zero);
                }
                skull=new Bounds(brow,Vector3.zero);seat=new Bounds(waist,Vector3.zero);
                collar=new Bounds(neck,Vector3.zero);
                next=new int[p.Length];
                index=new int[9,p.Length];original=new int[2*p.Length+1500];
                front=new bool[p.Length];shift=new Vector3[p.Length];
                weld=new int[p.Length];smooth=new Vector3[p.Length];panel=new Panel[tri.Length/3];
                var islands=new Dictionary<Vector2,int>();
                var shared=new Dictionary<Vector3Int,int>();
                var island=new int[p.Length];var size=new int[p.Length];
                int Root(int a){
                    while(island[a]!=a){island[a]=island[island[a]];a=island[a];}
                    return a;
                }
                for(int i=0;i<p.Length;i++){
                    p[i]=world.MultiplyPoint3x4(p[i]);n[i]=world.MultiplyVector(n[i]).normalized;
                    var key=Vector3Int.RoundToInt(p[i]*10000);
                    if(!shared.TryGetValue(key,out int j))shared.Add(key,j=i);
                    weld[i]=j;
                    if(!islands.TryGetValue(uv[i],out int k))islands.Add(uv[i],k=i);
                    island[i]=k;
                }
                // The turned-back linings are separate, narrow UV islands on every body.
                for(int i=0;i<tri.Length;i+=3){
                    int a=Root(tri[i]);
                    island[Root(tri[i+1])]=a;island[Root(tri[i+2])]=a;
                }
                for(int i=0;i<tri.Length;i+=3)size[Root(tri[i])]++;
                for(int i=0;i<tri.Length;i+=3){
                    int a=tri[i],b=tri[i+1],c=tri[i+2];
                    var q=(p[a]+p[b]+p[c])/3;
                    var u=(uv[a]+uv[b]+uv[c])/3;
                    int s=q.x<0?0:1;
                    Panel part=Panel.Skin;
                    if(u.x>.5f&&u.y>.5f){
                        int count=size[Root(a)];
                        part=count<90?Panel.Skip:count<200?Panel.Sleeve:Panel.Shirt;
                    }else if(u.x>.75f)part=u.y>.25f?Panel.Hair:Panel.Shoe;
                    else if(u.x>.5f&&u.y>.25f)part=size[Root(a)]<90?Panel.Skip:Panel.Shorts;
                    else if(u.x<.5f&&u.y<.5f){
                        if(size[Root(a)]>=180&&u.y<.325f)part=Panel.Leg;
                        else if(u.y<.2f)part=Panel.Skip;
                        else if(Vector3.Dot(q-wrist[s],elbow[s]-wrist[s])>0)part=Panel.Arm;
                    }
                    panel[i/3]=part;
                    if(part==Panel.Skip)continue;
                    if(part!=Panel.Skin&&part!=Panel.Hair&&part!=Panel.Shoe){
                        Edge(a,b,part);Edge(b,c,part);Edge(c,a,part);
                    }
                    for(int k=i;k<i+3;k++){
                        int j=tri[k];var v=p[j];
                        front[j]=part==Panel.Shirt&&size[Root(j)]>375;
                        smooth[weld[j]]+=n[j];
                        if(part==Panel.Shoe)foot[s].Encapsulate(v);
                        if(part==Panel.Shorts)seat.Encapsulate(v);
                        if(part==Panel.Skin&&v.y>brow.y-.035f)skull.Encapsulate(v);
                        if(part==Panel.Shirt&&v.y>neck.y&&Mathf.Abs(v.x)<.108f)collar.Encapsulate(v);
                    }
                }
                for(int i=0;i<p.Length;i++)smooth[i].Normalize();
                for(int i=0;i<loops.Length;i++)loops[i]=new List<int>();
            }
            static Vector2 Ink(int color)=>new((color*8+4)/256f,.95f);
            static BoneWeight On(int bone)=>new(){boneIndex0=bone,weight0=1};
            int Add(Vector3 v,Vector3 normal,Vector2 u,BoneWeight w,int from=-1){
                int id=points.Count;
                points.Add(v);normals.Add(normal);tex.Add(u);joints.Add(w);original[id]=from;
                Vector3 along=Vector3.Cross(Vector3.up,normal);
                if(along.sqrMagnitude<.001f)along=Vector3.right;
                along.Normalize();tangents.Add(new Vector4(along.x,along.y,along.z,-1));
                return id;
            }
            Cut104 cut;
            float lift;
            int Vertex(int j,Panel part){
                ref int cached=ref index[(int)part,j];
                if(cached!=0)return cached-1;
                var v=p[j];var normal=smooth[weld[j]];
                int s=v.x<0?0:1;
                Vector2 u=uv[j];
                bool bare=part==Panel.Skin||part==Panel.Hair;
                if(!bare){
                    float amount=lift;
                    float x=Mathf.Clamp(.5f+v.x*1.65f,.035f,.965f);
                    float y=Mathf.InverseLerp(waist.y-.11f,neck.y+.11f,v.y);
                    if(part==Panel.Arm||part==Panel.Sleeve){
                        float cuff=Vector3.Distance(v,wrist[s]);
                        y=Mathf.Clamp01(cuff*1.65f);
                        amount+=.006f*(1-Mathf.Clamp01(cuff*9));
                        float z=Mathf.Lerp(wrist[s].z,elbow[s].z,cuff/(wrist[s]-elbow[s]).magnitude);
                        x=.5f+Mathf.Clamp((v.z-z)*4.5f,-.42f,.42f);
                    }else if(part==Panel.Shirt){
                        amount+=.006f*(1-Mathf.Clamp01(y*7));
                        if(cut==Cut104.Puffer)amount-=.008f*Mathf.Pow(Mathf.Cos(y*18.85f),8);
                    }
                    u=new Vector2(4+x*56,front[j]?5+101*y:117+70*y)/256;
                    if(part==Panel.Leg||part==Panel.Shorts){
                        amount=part==Panel.Shorts?.006f:Mathf.Lerp(.021f,.011f,Mathf.InverseLerp(ankle[s].y,knee[s].y,v.y));
                        u=new Vector2((4+x*56)/256,(196+31*Mathf.InverseLerp(ankle[s].y,waist.y,v.y))/256);
                    }
                    if(part==Panel.Shoe){amount=.003f;u=Ink(0);}
                    v+=normal*amount;
                }
                int id=Add(v,bare?n[j]:normal,u,weight[j],j);
                if(bare){
                    var t=tangent[j];Vector3 a=world.MultiplyVector(t).normalized;
                    tangents[id]=new Vector4(a.x,a.y,a.z,t.w);
                }
                cached=id+1;
                return id;
            }
            void Edge(int a,int b,Panel part){
                int x=weld[a],y=weld[b];
                var key=x<y?(x,y):(y,x);
                if(!border.Remove(key))border.Add(key,(a,b,part));
            }
            void Face(int a,int b,int c){
                cloth.Add(a);cloth.Add(b);cloth.Add(c);
            }
            void Edges(){
                System.Array.Clear(shift,0,shift.Length);
                foreach(var loop in loops)loop.Clear();
                foreach(var edge in border.Values){
                    var part=edge.part;
                    int a=index[(int)part,edge.a]-1,b=index[(int)part,edge.b]-1;
                    if(a<0||b<0)continue;
                    Vector3 q=(points[a]+points[b])*.5f;
                    int s=q.x<0?0:1;
                    int ring=part switch{
                        Panel.Sleeve=>0,Panel.Arm when (q-wrist[s]).sqrMagnitude>.0225f=>1,
                        Panel.Shorts when q.y<seat.center.y=>2,Panel.Leg when q.y>knee[s].y=>3,_=>-1
                    };
                    if(ring>=0){
                        // Opposite sides of the join wind in opposite directions.
                        if((ring&1)!=0)(a,b)=(b,a);
                        loops[s*4+ring].Add(a);
                        next[weld[original[a]]]=weld[original[b]];
                        continue;
                    }
                    // Fold the exposed edges back to the exact weighted skin seam.
                    int Rim(int i){
                        int j=original[i];
                        return Add(p[j],-normals[i],tex[i],weight[j]);
                    }
                    int c=Rim(a),d=Rim(b);
                    Face(b,a,c);Face(b,c,d);
                }
                for(int i=0;i<8;i+=2)Join(loops[i],loops[i+1]);
                // UV splits must move together or the stitch opens at the side seam.
                for(int i=0;i<points.Count;i++)if(original[i]>=0)points[i]+=shift[weld[original[i]]];
            }
            // Start at the same azimuth and follow the actual edges, including concave bends.
            void Join(List<int> a,List<int> b){
                if(a.Count<3||b.Count<3)return;
                Vector3 Center(List<int> loop){
                    Vector3 sum=default;foreach(int j in loop)sum+=points[j];return sum/loop.Count;
                }
                var ca=Center(a);var cb=Center(b);

                int side=ca.x<0?0:1;
                var up=ca.y>waist.y?(ca-elbow[side]).normalized:Vector3.up;
                var x=Vector3.Cross(up,Vector3.forward).normalized;
                var z=Vector3.Cross(x,up);
                float Angle(int j,Vector3 center){
                    var d=points[j]-center;
                    return Mathf.Atan2(Vector3.Dot(d,x),Vector3.Dot(d,z));
                }
                void Order(List<int> loop,Vector3 center){
                    int first=0;
                    for(int i=1;i<loop.Count;i++)
                        if(Angle(loop[i],center)<Angle(loop[first],center))first=i;
                    (loop[0],loop[first])=(loop[first],loop[0]);
                    for(int i=1;i<loop.Count;i++){
                        int target=next[weld[original[loop[i-1]]]];
                        for(int j=i;j<loop.Count;j++){
                            if(weld[original[loop[j]]]!=target)continue;
                            (loop[i],loop[j])=(loop[j],loop[i]);
                            break;
                        }
                    }
                }
                Order(a,ca);Order(b,cb);
                // Put the join below the old hem so the panels never double back.
                float gap=Vector3.Dot(cb-ca,up)+.022f;
                if(gap>0)foreach(int j in a)shift[weld[original[j]]]=up*gap;
                int l=0,r=0;
                while(l<a.Count||r<b.Count){
                    int i=a[(l+a.Count-1)%a.Count],j=b[(r+b.Count-1)%b.Count];
                    if(r==b.Count||l<a.Count&&Angle(a[l],ca)<Angle(b[r],cb))Face(i,j,a[l++]);
                    else Face(i,j,b[r++]);
                }
            }

            const int Sides=16;
            int Ring(Vector3 center,float width,float depth,BoneWeight w,Vector2 dye,int last=-1,float rise=0,float dip=0){
                int first=points.Count;
                for(int i=0;i<Sides;i++){
                    float a=i*(Mathf.PI*2/Sides);
                    float x=Mathf.Sin(a),z=Mathf.Cos(a);
                    var at=center+new Vector3(x*width,-dip*z,z*depth);
                    Add(at,new Vector3(x,rise,z).normalized,dye,w);
                    if(last<0)continue;
                    int j=(i+1)%Sides;
                    Face(last+i,last+j,first+i);Face(last+j,first+j,first+i);
                }
                return first;
            }
            void Drape(int ring,float follow){
                for(int i=0;i<Sides;i++){
                    float side=Mathf.Clamp01(.5f+points[ring+i].x*4);
                    joints[ring+i]=new BoneWeight{boneIndex0=hips,weight0=1-follow,
                        boneIndex1=thigh[0],weight1=follow*(1-side),boneIndex2=thigh[1],weight2=follow*side};
                }
            }
            void Details(){
                var up=Vector3.up;var forward=Vector3.forward;
                var dye=Ink(3);
                var pants=new Vector2(.125f,.84f);
                var c=collar.center;
                c.y=Mathf.Max(neck.y+.045f,c.y);
                float width=Mathf.Max(.084f,collar.extents.x),depth=Mathf.Max(.086f,collar.extents.z);
                var body=On(chest);var cap=On(head);
                if(cut==Cut104.Skirt){
                    var h=On(hips);
                    var center=seat.center;
                    float w=seat.extents.x+.021f,d=seat.extents.z+.027f;
                    float length=(seat.center.y-knee[0].y)*1.28f;
                    int edge=Ring(center-up*(length-.012f),w+.075f,d+.067f,h,pants);
                    Drape(edge,.64f);
                    edge=Ring(center-up*length,w+.088f,d+.08f,h,pants,edge,-.45f);
                    Drape(edge,.64f);
                    edge=Ring(center-up*(length*.42f),w+.042f,d+.038f,h,pants,edge);
                    Drape(edge,.38f);
                    edge=Ring(center,w,d,h,pants,edge);
                    Ring(center+up*seat.extents.y,w-.022f,d-.018f,h,pants,edge,.3f);
                }
                if(cut==Cut104.Apron){
                    var belt=seat.center+forward*seat.extents.z;
                    belt.y=waist.y;
                    float w=seat.extents.x*.91f;
                    var hem=belt-up*.23f+forward*.045f;
                    int a=Ring(hem+up*.008f,w-.01f,.008f,On(hips),Ink(1));
                    Drape(a,.52f);
                    a=Ring(hem,w,.016f,On(hips),Ink(1),a);
                    Drape(a,.52f);
                    a=Ring(belt,w,.025f,On(hips),Ink(1),a);
                    a=Ring(belt+up*.022f,w,.025f,On(hips),Ink(2),a);
                    Ring(c+forward*depth-up*.065f,.089f,.014f,body,Ink(1),a);
                }
                if(cut==Cut104.Hoodie){
                    var back=c-forward*depth;
                    int a=Ring(back-up*.205f-forward*.043f,.043f,.017f,body,dye);
                    a=Ring(back-up*.14f-forward*.048f,.13f,.048f,body,dye,a);
                    a=Ring(back-up*.05f,.17f,.084f,body,dye,a);
                    Ring(back,.125f,.053f,body,dye,a,.8f);
                }
                bool scarf=cut==Cut104.Knit;
                if(cut!=Cut104.Apron&&cut!=Cut104.Skirt){
                    var tint=scarf?Ink(4):dye;
                    float thick=scarf||cut==Cut104.Hoodie?.037f:.019f;
                    int a=Ring(c-up*.045f,width,depth,body,tint,-1,0,.024f);
                    a=Ring(c-up*.034f,width+thick,depth+thick,body,tint,a,-.55f,.023f);
                    a=Ring(c+up*thick,width+.012f,depth+.018f,body,tint,a,.35f,.019f);
                    Ring(c+up*(thick+.006f),width-.01f,depth-.01f,body,tint,a,1,.019f);
                    if(scarf){
                        int last=-1;
                        for(int k=0;k<=6;k++){
                            var end=c-up*(.235f-.034f*k)-Vector3.right*(.05f-.004f*k);
                            end.z+=depth;
                            for(int i=0;i<points.Count;i++){
                                var v=points[i];
                                if(original[i]>=0&&Mathf.Abs(v.x-end.x)<.067f&&Mathf.Abs(v.y-end.y)<.04f)
                                    end.z=Mathf.Max(end.z,v.z);
                            }
                            if(k==0)last=Ring(end+forward*.008f-up*.004f,.024f,.001f,body,tint);
                            last=Ring(end+forward*.008f,k==0?.028f:.037f,k==0?.005f:.013f,body,tint,last);
                        }
                    }
                }
                if(cut==Cut104.Rain||Hat){
                    bool hood=cut==Cut104.Rain;
                    Vector3 at=skull.center;at.y=brow.y;
                    float w=skull.extents.x+.021f,d=skull.extents.z+.019f;
                    float h=Mathf.Max(.092f,skull.max.y-at.y+.033f);
                    var tint=hood?dye:Ink(4);
                    int a=Ring(at-up*.016f,w-.017f,d-.012f,cap,tint,-1,0,-.018f);
                    a=Ring(at-up*.021f,w,d,cap,tint,a,-.35f,-.018f);
                    a=Ring(at+up*.021f,w+.002f,d+.002f,cap,tint,a,.18f,-.014f);
                    a=Ring(at+up*(h*.64f),w*.89f,d*.9f,cap,tint,a,.6f);
                    a=Ring(at+up*(h*.89f),w*.58f,d*.61f,cap,tint,a,1);
                    int tip=Add(at+up*h,up,tint,cap);
                    for(int i=0;i<Sides;i++)Face(a+i,a+(i+1)%Sides,tip);
                    if(hood){
                        int prev=-1;
                        for(int k=0;k<3;k++){
                            int first=points.Count;
                            for(int i=0;i<=14;i++){
                                float angle=.82f+i*(2*Mathf.PI-1.64f)/14;
                                var dir=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                                var q=Vector3.Lerp(c,at,k*.5f)+new Vector3(dir.x*(w+.009f),0,dir.z*(d+.01f));
                                Add(q,dir,tint,k==0?body:cap);
                                if(k>0&&i>0){
                                    Face(prev+i-1,prev+i,first+i-1);Face(prev+i,first+i,first+i-1);
                                }
                            }
                            prev=first;
                        }
                    }
                }
                for(int s=0;s<2;s++){
                    var center=ankle[s];var boot=Ink(0);
                    float widthBoot=Mathf.Clamp(foot[s].extents.x*.74f,.054f,.082f);
                    Vector3 toe=foot[s].center;toe.y=foot[s].max.y-.022f;
                    int a=Ring(toe,widthBoot,foot[s].extents.z*.76f,On(footBone[s]),boot);
                    var instep=new BoneWeight{boneIndex0=footBone[s],weight0=.55f,boneIndex1=shin[s],weight1=.45f};
                    a=Ring(center+up*.027f,widthBoot,.078f,instep,boot,a);
                    center=Vector3.Lerp(center,knee[s],.24f)-up*.1f;
                    a=Ring(center+up*.104f,widthBoot+.007f,.082f,On(shin[s]),boot,a);
                    a=Ring(center+up*.119f,widthBoot+.009f,.085f,On(shin[s]),boot,a,.4f);
                    Ring(center+up*.124f,widthBoot-.007f,.071f,On(shin[s]),boot,a,1);
                }
            }
            readonly int[] thigh=new int[2],footBone=new int[2],shin=new int[2];
            bool Hat=>cut==Cut104.Knit;
#if AMHERST_TESTS
            internal List<(int body,int cloth)> Samples105(){
                var result=new List<(int,int)>();
                for(int i=0;i<p.Length;i++){
                    int s=p[i].x<0?0:1;
                    Sample(Panel.Arm,wrist[s],elbow[s]);
                    if(cut!=Cut104.Skirt)Sample(Panel.Leg,ankle[s],knee[s]);
                    void Sample(Panel panel,Vector3 start,Vector3 end){
                        var axis=end-start;
                        float t=Vector3.Dot(p[i]-start,axis)/axis.sqrMagnitude;
                        if(t<.12f||t>.93f||Vector3.Cross(p[i]-start,axis.normalized).sqrMagnitude>.0121f)return;
                        int id=index[(int)panel,i];
                        if(id!=0||index[(int)Panel.Skin,i]!=0)result.Add((i,index[(int)Panel.Skin,i]!=0?-1:id-1));
                    }
                }
                return result;
            }
#endif
            internal Mesh Make(Cut104 style){
                cut=style;
                lift=cut switch{
                    Cut104.Apron or Cut104.Flannel=>.006f,Cut104.Knit or Cut104.Skirt=>.010f,
                    Cut104.Hoodie=>.014f,Cut104.Puffer=>.026f,_=>.020f
                };
                points.Clear();normals.Clear();tangents.Clear();joints.Clear();tex.Clear();
                cloth.Clear();skin.Clear();System.Array.Clear(index,0,index.Length);
                for(int i=0;i<tri.Length;i+=3){
                    Panel part=panel[i/3];
                    if(part==Panel.Skip||part==Panel.Hair&&(Hat||cut==Cut104.Rain))continue;
                    if(cut==Cut104.Skirt){
                        if(part==Panel.Shorts)continue;
                        if(part==Panel.Leg){
                            if(p[tri[i]].y>knee[0].y+.075f)continue;
                            part=Panel.Skin;
                        }
                    }
                    int a=Vertex(tri[i],part),b=Vertex(tri[i+1],part),c=Vertex(tri[i+2],part);
                    if(part==Panel.Skin||part==Panel.Hair){skin.Add(a);skin.Add(b);skin.Add(c);continue;}
                    Face(a,b,c);
                }
                Edges();Details();
                for(int i=0;i<points.Count;i++){
                    points[i]=local.MultiplyPoint3x4(points[i]);
                    normals[i]=local.MultiplyVector(normals[i]).normalized;
                    var t=tangents[i];Vector3 along=local.MultiplyVector(t).normalized;
                    tangents[i]=new Vector4(along.x,along.y,along.z,t.w);
                }
                var m=new Mesh{name="Fall "+rig+" "+cut};
                m.SetVertices(points);m.SetNormals(normals);m.SetUVs(0,tex);m.SetTangents(tangents);
                m.bindposes=bind;m.boneWeights=joints.ToArray();
                m.subMeshCount=2;m.SetTriangles(skin,0,false);m.SetTriangles(cloth,1,false);
                m.RecalculateBounds();
                return m;
            }
        }

        // The baked poses have no bone stream. Pack directions and UVs once for all distances.
        sealed class Pose105 {
            struct Packed {
                internal Vector3 point;
                internal uint normal,tangent,uv;
            }
            static readonly VertexAttributeDescriptor[] format={
                new(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
                new(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4),
                new(VertexAttribute.TexCoord0,VertexAttributeFormat.UNorm16,2)
            };
            static uint Direction(Vector3 v){
                static uint Pack(float f)=>(uint)Mathf.RoundToInt(f*127)&255;
                return Pack(v.x)|(Pack(v.y)<<8)|(Pack(v.z)<<16);
            }
            readonly int[] skin,fabric;
            readonly Packed[] data;
            readonly List<Vector3> points,normals;
            readonly List<Vector4> tangents;
            internal readonly Mesh source;
            internal Pose105(Mesh mesh){
                source=mesh;
                skin=mesh.GetTriangles(0);fabric=mesh.GetTriangles(1);
                data=new Packed[mesh.vertexCount];
                points=new(data.Length);normals=new(data.Length);tangents=new(data.Length);
                var uv=mesh.uv;
                for(int i=0;i<data.Length;i++)
                    data[i].uv=(uint)Mathf.RoundToInt(uv[i].x*65535)|((uint)Mathf.RoundToInt(uv[i].y*65535)<<16);
            }
            internal Mesh Bake(SkinnedMeshRenderer view,Mesh scratch){
                view.sharedMesh=source;view.BakeMesh(scratch,true);
                scratch.GetVertices(points);scratch.GetNormals(normals);scratch.GetTangents(tangents);
                var matrix=view.transform.localToWorldMatrix;
                for(int i=0;i<data.Length;i++){
                    data[i].point=matrix.MultiplyPoint3x4(points[i]);
                    data[i].normal=Direction(matrix.MultiplyVector(normals[i]).normalized);
                    var t=tangents[i];
                    data[i].tangent=Direction(matrix.MultiplyVector(t).normalized)|(t.w<0?0x81000000u:0x7f000000u);
                }
                var mesh=new Mesh{name="Fall pose"};
                mesh.SetVertexBufferParams(data.Length,format);
                mesh.SetVertexBufferData(data,0,0,data.Length);
                mesh.subMeshCount=2;
                mesh.SetTriangles(skin,0,false);mesh.SetTriangles(fabric,1,false);
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                return mesh;
            }
        }
        static Mesh Reduce105(Mesh mesh,out int count){
            var p=mesh.vertices;var uv=mesh.uv;
            var subs=new[]{mesh.GetTriangles(0),mesh.GetTriangles(1)};
            float size=.105f;
            FolkLooks.Reduction reduction;
            do{
                reduction=new FolkLooks.Reduction(p,uv,subs,new[]{size,size},5);
                size*=1.12f;
            }while(reduction.TriangleCount>930);
            count=reduction.TriangleCount;
            return reduction.Skin105(mesh);
        }
        const int Shapes105=3;
        static Cut104 Base105(int shape)=>shape==1?Cut104.Rain:shape==2?Cut104.Skirt:Cut104.Hoodie;
        System.Collections.IEnumerable Sew105(CastRig person,int rig,Pose105[] reduced){
            var w=wardrobe105;
            double start=Time.realtimeSinceStartupAsDouble;
            var tailor=new Tailor105(person,rig);
            for(int look=0;look<folk9Looks;look++){
                Fabric105(rig*folk9Looks+look);
                w.seconds+=Time.realtimeSinceStartupAsDouble-start;
                yield return null;
                start=Time.realtimeSinceStartupAsDouble;
            }
            for(int k=(int)Cut104.Hoodie;k<=(int)Cut104.Skirt;k++){
                if((Cut104)k is Cut104.Office or Cut104.Safety){
                    w.close[rig,k]=w.close[rig,(int)Cut104.Denim];
                    continue;
                }
                var mesh=w.close[rig,k]=tailor.Make((Cut104)k);
#if AMHERST_TESTS
                if(Valley.Has("-looks104Probe"))sampleMap105[mesh]=tailor.Samples105();
#endif
                w.Keep(folkLooks,mesh);
                w.nearMax=Mathf.Max(w.nearMax,(int)(mesh.GetIndexCount(0)+mesh.GetIndexCount(1))/3);
                w.seconds+=Time.realtimeSinceStartupAsDouble-start;
                yield return null;
                start=Time.realtimeSinceStartupAsDouble;
            }
            for(int s=0;s<Shapes105;s++){
                if(s==2&&folk9Female[rig]==0)continue;
                reduced[s]=new Pose105(Reduce105(w.close[rig,(int)Base105(s)],out int count));
                w.farMax=Mathf.Max(w.farMax,count);
                w.seconds+=Time.realtimeSinceStartupAsDouble-start;
                yield return null;
                start=Time.realtimeSinceStartupAsDouble;
            }
        }
        void Bake105(int rig,int frame,SkinnedMeshRenderer view,Pose105[] reduced,Mesh scratch){
            var w=wardrobe105;
            double t=Time.realtimeSinceStartupAsDouble;
            var source=view.sharedMesh;
            for(int s=0;s<Shapes105;s++){
                if(reduced[s]==null||s==2&&frame>=FolkLooks.FirstSit)continue;
                var mesh=reduced[s].Bake(view,scratch);
                w.poses[rig,s,frame]=mesh;w.Keep(folkLooks,mesh);
            }
            view.sharedMesh=source;
            w.seconds+=Time.realtimeSinceStartupAsDouble-t;
        }
    }
}
