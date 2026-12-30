using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The cap and the ribbing have separate islands on both crowd atlases.
        static bool Collar175Band(Vector2 u)=>u.x>.5f&&u.x<.745f&&u.y>.903f&&u.y<.915f;
        void Collar175Fit(int rig,CastRig person){
            Mesh Open(Mesh source,bool cards){
                // Keep the imported vertices, weights and expression indices intact.
                var mesh=Instantiate(source);
                folkLooks.Own(mesh);
                var uv=mesh.uv;
                for(int s=0;s<mesh.subMeshCount;s++){
                    var faces=mesh.GetTriangles(s);
                    int count=0;
                    for(int i=0;i<faces.Length;i+=3){
                        var u=uv[faces[i]];
                        if(u.x>.779f&&u.x<.828f&&u.y>.565f&&u.y<.607f)continue;
                        // Jorge's solid distant hair pierces the fringe on the close mesh.
                        if(cards&&u.x>.75f&&u.y>.25f&&u.y<.5f)continue;
                        for(int j=0;j<3;j++)faces[count++]=faces[i+j];
                    }
                    if(count!=faces.Length)mesh.SetTriangles(faces,0,count,s,false);
                }
                return mesh;
            }
            bool fringe=folk9Prefabs[rig].name=="Jorge";
            var near=Open(person.person.skin.sharedMesh,fringe);
            var mid=Open(person.person.mid.sharedMesh,false);
            Material hair=null;
            if(fringe&&wardrobe105!=null){
                // Only Jorge uses the four long rows with this fringe.
                hair=Instantiate(wardrobe105.hair[rig*folkRigsPerPerson].sharedMaterial);
                hair.SetFloat("_Rows",4);
                folkLooks.Own104(hair);
            }
            for(int i=0;i<folkRigsPerPerson;i++){
                if(hair)wardrobe105.hair[rig*folkRigsPerPerson+i].sharedMaterial=hair;
                var body=folkPool[rig*folkRigsPerPerson+i].person;
                body.skin.sharedMesh=near;
                body.mid.sharedMesh=mid;
            }
        }
        // Lock both copies of a UV seam before the 10 cm crowd grid merges them.
        static bool[] Collar175Pins(Vector3[] p,Vector2[] uv){
            var seam=new HashSet<Vector3Int>();
            var band=new Bounds();
            for(int i=0;i<p.Length;i++)if(Collar175Band(uv[i])){
                if(seam.Count==0)band.center=p[i];
                band.Encapsulate(p[i]);
                seam.Add(Vector3Int.RoundToInt(p[i]*10000));
            }
            // A collapsed neck can open a gap even when the shirt stays round.
            band.Expand(new Vector3(.032f,.064f,.032f));
            var pins=new bool[p.Length];
            for(int i=0;i<p.Length;i++)pins[i]=uv[i].x<.5f&&uv[i].y>.5f
                ?band.Contains(p[i]):seam.Contains(Vector3Int.RoundToInt(p[i]*10000));
            return pins;
        }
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
            readonly bool[] collar175;
            readonly Vector3[] shift,seamNormal;
            readonly List<int>[] adjacent;
            readonly Panel[] panel;
            readonly int head,chest,hips;
            Vector3 brow;
            readonly Vector3 neck,waist;
            readonly Vector3[] elbow=new Vector3[2],wrist=new Vector3[2],knee=new Vector3[2],ankle=new Vector3[2];
            readonly Bounds[] foot=new Bounds[2];
            Bounds skull,seat,collar,shirt;
            readonly float density;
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
                seat=new Bounds(waist,Vector3.zero);
                collar=new Bounds(neck,Vector3.zero);
                shirt=new Bounds(neck,Vector3.zero);
                next=new int[p.Length];
                index=new int[9,p.Length];original=new int[2*p.Length+1500];
                seamNormal=new Vector3[p.Length];adjacent=new List<int>[p.Length];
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
                collar175=Collar175Pins(p,uv);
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
                        part=Collar175Band(u)?Panel.Shirt:count<90?Panel.Skip:count<200?Panel.Sleeve:Panel.Shirt;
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
                        if(part==Panel.Shirt)shirt.Encapsulate(v);
                        if(part==Panel.Shirt&&v.y>neck.y&&Mathf.Abs(v.x)<.108f)collar.Encapsulate(v);
                    }
                }
                density=Mathf.Min(1459,Mathf.Min(976/shirt.size.y,712/shirt.size.x));
                for(int i=0;i<p.Length;i++)smooth[i].Normalize();
                for(int i=0;i<loops.Length;i++)loops[i]=new List<int>();
            }
            readonly List<int> distantHead=new(2400);
            readonly Vector3[] crown=new Vector3[5*Sides];
            // Sample the forehead and crown before the first animation changes the bones.
            internal Mesh Head106(SkinnedMeshRenderer view){
                var source=view.sharedMesh;
                var v=source.vertices;var u=source.uv;var faces=source.triangles;
                var transform=view.transform.localToWorldMatrix;
                var keep=new List<int>(4800);
                var scalp=new List<Vector3>();
                float top=float.MinValue;
                for(int i=0;i<faces.Length;i+=3){
                    var q=(u[faces[i]]+u[faces[i+1]]+u[faces[i+2]])/3;
                    if(!(q.x<.5f&&q.y>.5f||q.x>.5f&&q.x<.75f&&q.y<.25f))continue;
                    for(int j=i;j<i+3;j++){
                        keep.Add(faces[j]);
                        if(q.y<=.5f)continue;
                        var pt=transform.MultiplyPoint3x4(v[faces[j]]);
                        top=Mathf.Max(top,pt.y);
                        scalp.Add(pt);
                    }
                }
                skull=new Bounds(new Vector3(0,top,brow.z),Vector3.zero);
                foreach(var pt in scalp)if(pt.y>=top-.116f)skull.Encapsulate(pt);
                var center=skull.center;
                center.y=skull.max.y-.094f;
                brow=center;
                for(int i=0;i<Sides;i++){
                    float a=i*2*Mathf.PI/Sides;
                    var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    float bottom=.023f*(dir.z-1);

                    for(int k=0;k<5;k++){
                        float angle=k*Mathf.PI/10;
                        var ray=dir*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle);
                        var origin=center+Vector3.up*(bottom*(1-k*.25f));
                        float radius=0;
                        // Intersect the skin itself so sparse vertices don't flatten the crown.
                        for(int j=0;j<scalp.Count;j+=3){
                            var p0=scalp[j];
                            if(p0.y<origin.y&&scalp[j+1].y<origin.y&&scalp[j+2].y<origin.y)continue;
                            var e=scalp[j+1]-p0;var f=scalp[j+2]-p0;
                            var h=Vector3.Cross(ray,f);
                            float det=Vector3.Dot(e,h);
                            if(Mathf.Abs(det)<1e-9f)continue;
                            float x=Vector3.Dot(origin-p0,h)/det;
                            if(x<0||x>1)continue;
                            var cross=Vector3.Cross(origin-p0,e);
                            float y=Vector3.Dot(ray,cross)/det;
                            if(y>=0&&x+y<=1)radius=Mathf.Max(radius,Vector3.Dot(f,cross)/det);
                        }
                        if(radius==0)foreach(var pt in scalp){
                            var delta=pt-origin;
                            radius=Mathf.Max(radius,Vector3.Dot(delta,ray)-Vector3.Cross(delta,ray).sqrMagnitude*12);
                        }
                        crown[k*Sides+i]=origin+ray*(radius+.008f);
                    }
                }
                return Subset106(source,v,keep);
            }
            static Mesh Subset106(Mesh source,Vector3[] p,List<int> faces){
                var map=new int[p.Length];var indices=new int[faces.Count];
                var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<Vector4>();
                var u=new List<Vector2>();var bones=new List<BoneWeight>();
                var ns=source.normals;var ts=source.tangents;var us=source.uv;var ws=source.boneWeights;
                for(int i=0;i<indices.Length;i++){
                    int j=faces[i];
                    if(map[j]==0){
                        v.Add(p[j]);n.Add(ns[j]);t.Add(ts[j]);u.Add(us[j]);bones.Add(ws[j]);map[j]=v.Count;
                    }
                    indices[i]=map[j]-1;
                }
                var mesh=new Mesh{name=source.name+" fall"};
                mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetTangents(t);mesh.SetUVs(0,u);
                mesh.bindposes=source.bindposes;mesh.boneWeights=bones.ToArray();mesh.triangles=indices;
                return mesh;
            }
            // Keep connected strips intact. Give lashes and brows first pick, then broad coverage.
            internal void Cards106(SkinnedMeshRenderer view,Wardrobe105 w,int budget,bool collar175Fringe){
                var source=w.locks[rig]=view.sharedMesh;
                var v=source.vertices;var faces=source.triangles;
                var world=view.transform.localToWorldMatrix;var local=world.inverse;
                var parent=new int[v.Length];
                for(int i=0;i<v.Length;i++){parent[i]=i;v[i]=world.MultiplyPoint3x4(v[i]);}
                int Root(int a){
                    while(parent[a]!=a){parent[a]=parent[parent[a]];a=parent[a];}
                    return a;
                }
                for(int i=0;i<faces.Length;i+=3){
                    int a=Root(faces[i]);
                    parent[Root(faces[i+1])]=a;parent[Root(faces[i+2])]=a;
                }
                var score=new float[v.Length];var count=new int[v.Length];var roots=new List<int>();
                var high=new float[v.Length];var facial=new bool[v.Length];
                for(int i=0;i<faces.Length;i+=3){
                    int j=Root(faces[i]);var a=v[faces[i]];var b=v[faces[i+1]];var c=v[faces[i+2]];
                    if(count[j]++==0)roots.Add(j);
                    score[j]+=Vector3.Cross(b-a,c-a).magnitude;
                    high[j]=Mathf.Max(high[j],Mathf.Max(a.y,Mathf.Max(b.y,c.y)));
                    if(a.y<brow.y+.008f&&a.y>brow.y-.072f&&a.z>brow.z+.052f&&Mathf.Abs(a.x)<.064f)facial[j]=true;
                }
                foreach(int j in roots){
                    score[j]/=count[j];
                    if(facial[j]&&high[j]<brow.y+.018f)score[j]+=1;
                    else if(collar175Fringe&&facial[j])score[j]*=1.6f;
                }
                roots.Sort((a,b)=>score[b].CompareTo(score[a]));
                var selected=new bool[v.Length];
                foreach(int j in roots)if(count[j]<=budget){budget-=count[j];selected[j]=true;}
                var keep=new List<int>();
                for(int i=0;i<faces.Length;i++)if(selected[Root(faces[i])])keep.Add(faces[i]);
                var fitted=new Vector3[v.Length];
                for(int mode=0;mode<3;mode++){
                    for(int i=0;i<v.Length;i++){
                        var pt=v[i];var delta=pt-brow;
                        if(mode!=0){
                            float a=Mathf.Atan2(delta.x,delta.z);
                            int sector=(Mathf.RoundToInt(a*Sides/(2*Mathf.PI))+Sides)%Sides;
                            if(pt.y>=crown[sector].y-.004f)
                                pt=brow+Vector3.ClampMagnitude(delta,.062f);
                            else if(mode==2&&Mathf.Abs(a)>.78f){
                                var flat=new Vector3(delta.x,0,delta.z);
                                pt+=Vector3.ClampMagnitude(flat,.073f)-flat;
                            }
                        }
                        fitted[i]=local.MultiplyPoint3x4(pt);
                    }
                    w.cards[rig,mode]=Subset106(source,fitted,keep);
                }
            }
            static Vector2 Ink(int color)=>new(.5f+(color*8+4)/128f,.952f);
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
                    float x=Mathf.Clamp(.5f+v.x*1.9f,.035f,.965f);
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
                    float row=24+960*y;
                    if(part==Panel.Shirt){
                        // Equal texels per meter keep checks square on both panels.
                        x=.5f+v.x*density/BoltWidth106;
                        row=24+(v.y-shirt.min.y)*density;
                    }
                    bool buttons=front[j]&&cut is Cut104.Flannel or Cut104.Denim;
                    u=new Vector2(.5f+.5f*x,((buttons?0:1024)+row)/BoltHeight106);
                    if(part==Panel.Leg||part==Panel.Shorts){
                        amount=part==Panel.Shorts?.006f:Mathf.Lerp(.021f,.011f,Mathf.InverseLerp(ankle[s].y,knee[s].y,v.y));
                        u=new Vector2(.5f+.5f*x,(2080+64*Mathf.InverseLerp(ankle[s].y,waist.y,v.y))/BoltHeight106);
                    }
                    if(part==Panel.Shoe){amount=.001f;u=Ink(0);}
                    v+=normal*amount;
                    if(part==Panel.Shirt&&cut==Cut104.Skirt){
                        float tuck=Mathf.InverseLerp(seat.max.y+.064f,seat.max.y,v.y);
                        v.x*=1-.22f*tuck;
                        v.z=Mathf.Lerp(v.z,seat.center.z,.24f*tuck);
                    }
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
                (adjacent[x]??=new List<int>(6)).Add(b);
                (adjacent[y]??=new List<int>(6)).Add(a);
                var key=x<y?(x,y):(y,x);
                if(!border.Remove(key))border.Add(key,(a,b,part));
            }
            void Face(int a,int b,int c){
                cloth.Add(a);cloth.Add(b);cloth.Add(c);
            }
            readonly List<int>[] cuffs={new(),new()};
            void Edges(){
                cuffs[0].Clear();cuffs[1].Clear();
                System.Array.Clear(shift,0,shift.Length);System.Array.Clear(seamNormal,0,seamNormal.Length);
                foreach(var loop in loops)loop.Clear();
                foreach(var edge in border.Values){
                    var part=edge.part;
                    int a=index[(int)part,edge.a]-1,b=index[(int)part,edge.b]-1;
                    if(a<0||b<0)continue;
                    Vector3 q=(points[a]+points[b])*.5f;
                    int s=q.x<0?0:1;
                    if(part==Panel.Leg&&q.y<knee[s].y){
                        cuffs[s].Add(a);
                        next[weld[original[a]]]=weld[original[b]];
                        continue;
                    }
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
                    // A tucked hem ends inside the waistband. Returning to the old hem exposes it.
                    if(cut==Cut104.Skirt&&part==Panel.Shirt&&q.y<seat.max.y+.025f)continue;
                    // Fold the exposed edges back to the exact weighted skin seam.
                    int Rim(int i){
                        int j=original[i];
                        if(collar175[j]){
                            // Roll the lip toward the neck with the same weights as the band.
                            var inward=Vector3.ProjectOnPlane(collar.center-p[j],Vector3.up).normalized;
                            return Add(p[j]+inward*.003f-Vector3.up*.003f,inward,tex[i],weight[j],j);
                        }
                        return Add(p[j],-normals[i],tex[i],weight[j]);
                    }
                    int c=Rim(a),d=Rim(b);
                    Face(b,a,c);Face(b,c,d);
                }
                for(int i=0;i<8;i+=2)Join(loops[i],loops[i+1]);
                for(int s=0;s<2;s++){
                    bool boot=cut==Cut104.Rain;
                    var center=ankle[s];center.y=foot[s].max.y+(boot?.055f:-.006f);
                    float width=boot?.057f:.066f;
                    var cuff=cuffs[s];
                    foreach(int i in cuff){
                        var dir=points[i]-center;dir.y=0;dir.Normalize();
                        int j=weld[original[i]];
                        shift[j]=center+new Vector3(dir.x*width,0,dir.z*(width+.008f))-points[i];
                        seamNormal[j]=dir;
                    }
                    // Roll the trouser edge inward onto the shoe.
                    foreach(int i in cuff){
                        int a=weld[original[i]],b=next[a];
                        foreach(int k in cuff)if(weld[original[k]]==b){
                            int inner=Add(center+seamNormal[a]*.039f,Vector3.down,tex[i],joints[i]);
                            int end=Add(center+seamNormal[b]*.039f,Vector3.down,tex[k],joints[k]);
                            Face(k,i,inner);Face(k,inner,end);break;
                        }
                    }
                }
                // UV splits must move together or the stitch opens at the side seam.
                for(int i=0;i<points.Count;i++)if(original[i]>=0){
                    int j=weld[original[i]];
                    points[i]+=shift[j];
                    if(seamNormal[j]!=Vector3.zero)normals[i]=seamNormal[j];
                }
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
                // Fit both sides of the old hem to the neighboring cross sections.
                float gap=Mathf.Max(0,Vector3.Dot(cb-ca,up)+.022f);
                float Neighbor(int id,Vector3 center,Panel part,float sign){
                    float reach=.003f;
                    float radius=Vector3.ProjectOnPlane(points[id]-center,up).magnitude;
                    foreach(int k in adjacent[weld[original[id]]]){
                        int other=index[(int)part,k]-1;
                        if(other<0)continue;
                        float along=Vector3.Dot(points[other]-points[id],up)*sign;
                        if(along<=reach)continue;
                        reach=along;
                        radius=Vector3.ProjectOnPlane(points[other]-center,up).magnitude;
                    }
                    return radius;
                }
                void Blend(List<int> loop,List<int> opposite,Vector3 center,Vector3 across,Panel part,Panel other,float sign){
                    foreach(int id in loop){
                        int j=weld[original[id]];
                        var radial=Vector3.ProjectOnPlane(points[id]-center,up);
                        float old=radial.magnitude;
                        radial.Normalize();
                        int match=opposite[0];
                        float best=-2;
                        foreach(int k in opposite){
                            float dot=Vector3.Dot(radial,Vector3.ProjectOnPlane(points[k]-across,up).normalized);
                            if(dot>best){match=k;best=dot;}
                        }
                        float target=Mathf.Lerp(Neighbor(id,center,part,sign),Neighbor(match,across,other,-sign),.45f);
                        var offset=radial*(target-old)+up*(sign>0?gap:0);
                        // Keep the weighted skin inside when elbows bend.
                        var normal=smooth[j];
                        float clearance=Vector3.Dot(points[id]+offset-p[j],normal);
                        if(sign<0&&clearance<.004f)offset+=normal*(.004f-clearance);
                        shift[j]=offset;
                        seamNormal[j]=radial;
                    }
                }
                bool arm=ca.y>waist.y;
                var upper=arm?Panel.Sleeve:Panel.Shorts;
                var lower=arm?Panel.Arm:Panel.Leg;
                Blend(a,b,ca,cb,upper,lower,1);
                Blend(b,a,cb,ca,lower,upper,-1);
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
                var pants=new Vector2(.75f,.905f);
                var c=collar.center;
                c.y=Mathf.Max(neck.y+.045f,c.y);
                float width=Mathf.Max(.084f,collar.extents.x),depth=Mathf.Max(.086f,collar.extents.z);
                var body=On(chest);var cap=On(head);
                if(cut==Cut104.Skirt){
                    var h=On(hips);
                    var center=seat.center;
                    float w=seat.extents.x+.027f,d=seat.extents.z+.036f;
                    float length=(seat.center.y-knee[0].y)*1.28f;
                    int edge=Ring(center-up*(length-.012f),w+.075f,d+.067f,h,pants);
                    Drape(edge,.64f);
                    edge=Ring(center-up*length,w+.088f,d+.08f,h,pants,edge,-.45f);
                    Drape(edge,.64f);
                    edge=Ring(center-up*(length*.42f),w+.042f,d+.038f,h,pants,edge);
                    Drape(edge,.38f);
                    edge=Ring(center,w,d,h,pants,edge);
                    edge=Ring(center+up*seat.extents.y,w-.013f,d-.010f,h,pants,edge,.3f);
                    Ring(center+up*(seat.extents.y+.006f),w*.68f,d*.65f,h,pants,edge,1);
                }
                if(cut==Cut104.Apron){
                    // Project each row past the shirt, with straight edges shared by both panels.
                    float belt=waist.y+.012f,top=c.y-.126f;
                    float widthBib=.096f;
                    int limit=points.Count;
                    float Front(float y){
                        float z=seat.center.z;
                        for(int i=0;i<limit;i++){
                            var pt=points[i];
                            if(Mathf.Abs(pt.x)<.15f&&Mathf.Abs(pt.y-y)<.058f)z=Mathf.Max(z,pt.z);
                        }
                        return z+.014f;
                    }
                    int prev=-1;
                    for(int k=0;k<=10;k++){
                        float t=Mathf.Clamp01((k-3)/7f);
                        float y=k<3?belt-.25f+k*.08333f:Mathf.Lerp(belt,top,t);
                        float w=Mathf.Lerp(seat.extents.x*.93f,widthBib,t);
                        float z=Front(y);
                        int first=points.Count;
                        for(int i=0;i<=8;i++){
                            float x=i*.25f-1;
                            var pt=new Vector3(x*w,y,z-.026f*x*x);
                            var joint=new BoneWeight{boneIndex0=hips,weight0=1-t,boneIndex1=chest,weight1=t};
                            if(k<3){
                                float follow=(3-k)*.15f;
                                joint=new BoneWeight{boneIndex0=hips,weight0=1-follow,boneIndex1=thigh[0],
                                    weight1=follow*(1-x)*.5f,boneIndex2=thigh[1],weight2=follow*(1+x)*.5f};
                            }
                            Add(pt,new Vector3(x*.26f,0,1).normalized,Ink(1),joint);
                            if(i==0||prev<0)continue;
                            Face(prev+i-1,prev+i,first+i-1);Face(prev+i,first+i,first+i-1);
                        }
                        prev=first;
                    }
                    var at=seat.center;at.y=belt;at.z=(Front(belt)+seat.min.z-.025f)*.5f;
                    float d=Front(belt)-at.z+.008f;
                    int band=Ring(at,seat.extents.x+.014f,d,On(hips),Ink(2));
                    Ring(at+up*.026f,seat.extents.x+.014f,d,On(hips),Ink(2),band);
                    for(int side=0;side<=1;side++){
                        int sign=side*2-1;
                        var start=points[prev+side*8];
                        var end=c+new Vector3(sign*.084f,.014f,-.046f);
                        int last=-1;
                        for(int k=0;k<=5;k++){
                            var pt=Vector3.Lerp(start,end,k/5f);
                            pt.y+=.047f*Mathf.Sin(k*Mathf.PI/5);
                            if(k==1)pt.z=Front(pt.y);
                            var normal=new Vector3(0,k,5-k).normalized;
                            int first=Add(pt-Vector3.right*.011f,normal,Ink(2),body);
                            Add(pt+Vector3.right*.011f,normal,Ink(2),body);
                            if(last>=0){
                                Face(last,last+1,first);Face(last+1,first+1,first);
                            }
                            last=first;
                        }
                    }
                }
                if(cut==Cut104.Hoodie){
                    var back=c-forward*depth;
                    int a=Ring(back-up*.205f-forward*.043f,.043f,.017f,body,dye);
                    a=Ring(back-up*.14f-forward*.048f,.13f,.048f,body,dye,a);
                    a=Ring(back-up*.05f,.17f,.084f,body,dye,a);
                    Ring(back,.125f,.053f,body,dye,a,.8f);
                }
                if(cut==Cut104.Knit){
                    var tint=Ink(4);
                    float thick=.022f;
                    int a=Ring(c-up*.045f,width,depth,body,tint,-1,0,.024f);
                    a=Ring(c-up*.034f,width+thick,depth+thick,body,tint,a,-.55f,.023f);
                    a=Ring(c+up*thick,width+.012f,depth+.018f,body,tint,a,.35f,.019f);
                    Ring(c+up*(thick+.006f),width-.01f,depth-.01f,body,tint,a,1,.019f);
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
                if(cut==Cut104.Rain||Hat){
                    bool hood=cut==Cut104.Rain;
                    var at=brow;
                    float w=skull.extents.x+.008f,d=skull.extents.z+.008f;
                    var tint=hood?dye:Ink(4);
                    int a=-1,brim=-1;
                    for(int k=-1;k<5;k++){
                        int first=points.Count;
                        if(k==0)brim=first;
                        for(int i=0;i<=Sides;i++){
                            var pt=crown[Mathf.Max(k,0)*Sides+i%Sides];
                            var normal=(pt-at).normalized;
                            if(k<0)pt-=normal*.012f;
                            if(hood)pt+=normal*.009f;
                            var knit=new Vector2(.53f+.44f*i/Sides,.976f+.004f*k);
                            Add(pt,normal,hood?tint:knit,cap);
                            if(i==0||a<0)continue;
                            Face(a+i-1,a+i,first+i-1);Face(a+i,first+i,first+i-1);
                        }
                        a=first;
                    }
                    int tip=Add(new Vector3(at.x,skull.max.y+(hood?.017f:.008f),at.z),up,tex[a],cap);
                    for(int i=0;i<Sides;i++)Face(a+i,a+i+1,tip);
                    if(hood){
                        // Sew the opening to the same weighted vertices as the crown.
                        int prev=-1;
                        for(int k=0;k<3;k++){
                            int first=points.Count;
                            for(int i=2;i<=Sides-2;i++){
                                float angle=i*2*Mathf.PI/Sides;
                                var dir=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                                int j=i-2;
                                if(k==2)first=brim+2;
                                else{
                                    var q=Vector3.Lerp(c,at,k*.5f)+new Vector3(dir.x*w,0,dir.z*d);
                                    Add(q,dir,tint,k==0?body:cap);
                                }
                                if(k>0&&j>0){
                                    Face(prev+j-1,prev+j,first+j-1);Face(prev+j,first+j,first+j-1);
                                }
                            }
                            prev=first;
                        }
                    }
                }
                for(int s=0;s<2;s++){
                    if(cut==Cut104.Skirt)continue;
                    var center=ankle[s];var boot=Ink(0);
                    center.y=foot[s].max.y;
                    var instep=new BoneWeight{boneIndex0=footBone[s],weight0=.55f,boneIndex1=shin[s],weight1=.45f};
                    int a=Ring(center-up*.045f,.047f,.059f,On(footBone[s]),boot);
                    a=Ring(center,.048f,.057f,instep,boot,a);
                    if(cut==Cut104.Rain)
                        Ring(center+up*.065f,.049f,.056f,On(shin[s]),boot,a);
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
            internal Mesh Far106(Mesh mesh,out int count){
                var pins=new bool[points.Count];
                for(int i=0;i<pins.Length;i++)pins[i]=original[i]>=0&&collar175[original[i]];
                return Reduce105(mesh,skin.ToArray(),distantHead.ToArray(),pins,out count);
            }
            internal Mesh Make(Cut104 style){
                cut=style;
                lift=cut switch{
                    Cut104.Apron or Cut104.Flannel=>.006f,Cut104.Knit or Cut104.Skirt=>.010f,
                    Cut104.Hoodie=>.014f,Cut104.Puffer=>.026f,_=>.020f
                };
                points.Clear();normals.Clear();tangents.Clear();joints.Clear();tex.Clear();
                cloth.Clear();skin.Clear();distantHead.Clear();System.Array.Clear(index,0,index.Length);
                for(int i=0;i<tri.Length;i+=3){
                    Panel part=panel[i/3];
                    if(part==Panel.Skip||part==Panel.Hair&&cut!=Cut104.Hoodie&&cut!=Cut104.Skirt)continue;
                    bool face=false;
                    if(part==Panel.Hair||part==Panel.Skin){
                        var q=(uv[tri[i]]+uv[tri[i+1]]+uv[tri[i+2]])/3;
                        face=part==Panel.Hair||q.y>.5f||q.x>.5f;
                        if(face&&cut!=Cut104.Hoodie&&cut!=Cut104.Skirt&&cut!=Cut104.Rain)continue;
                    }
                    if(cut==Cut104.Skirt){
                        if(part==Panel.Shorts)continue;
                        if(part==Panel.Leg){
                            if(p[tri[i]].y>knee[0].y+.075f)continue;
                            part=Panel.Skin;
                        }
                    }
                    int a=Vertex(tri[i],part),b=Vertex(tri[i+1],part),c=Vertex(tri[i+2],part);
                    if(part==Panel.Skin||part==Panel.Hair){
                        var list=face?distantHead:skin;
                        list.Add(a);list.Add(b);list.Add(c);continue;
                    }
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
                m.subMeshCount=2;m.SetTriangles(cloth,0,false);m.SetTriangles(skin,1,false);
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
            readonly int[] triangles,body;
            readonly Packed[] data;
            readonly List<Vector3> points,normals;
            readonly List<Vector4> tangents;
            internal readonly Mesh source;
            internal Pose105(Mesh mesh){
                source=mesh;
                triangles=mesh.triangles;
                int visible=(int)(mesh.GetIndexCount(0)+mesh.GetIndexCount(1));
                body=new int[visible];
                System.Array.Copy(triangles,body,visible);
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
                mesh.SetTriangles(triangles,0,false);
                mesh.SetTriangles(body,1,false);
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                return mesh;
            }
        }
        static Mesh Reduce105(Mesh mesh,int[] skin,int[] head,bool[] collar175,out int count){
            var p=mesh.vertices;var uv=mesh.uv;
            var subs=new[]{skin,mesh.GetTriangles(0),head};
            var bare=new bool[uv.Length];
            foreach(int j in skin)bare[j]=true;
            foreach(int j in head)bare[j]=true;
            for(int j=0;j<uv.Length;j++)if(bare[j])uv[j].x*=.5f;
            float size=.105f;
            FolkLooks.Reduction reduction;
            do{
                reduction=new FolkLooks.Reduction(p,uv,subs,new[]{size,size,size},5,collar175);
                size*=1.12f;
            }while(reduction.TriangleCount>930&&size<2);
            count=reduction.TriangleCount;
            return reduction.Skin105(mesh);
        }
        const int Shapes105=3;
        static Cut104 Base105(int shape)=>shape==1?Cut104.Rain:shape==2?Cut104.Skirt:Cut104.Hoodie;
        System.Collections.IEnumerable Sew105(CastRig person,int rig,Pose105[] reduced){
            var w=wardrobe105;
            double start=Time.realtimeSinceStartupAsDouble;
            if(rig==0)for(int pattern=0;pattern<2;pattern++){
                foreach(var step in Weave106(pattern)){
                    w.seconds+=Time.realtimeSinceStartupAsDouble-start;
                    yield return null;
                    start=Time.realtimeSinceStartupAsDouble;
                }
            }
            var tailor=new Tailor105(person,rig);
            var view=person.person.skin;
            w.full[rig]=view.sharedMesh;
            var strands=w.hair[rig*folk9PerBody];
            w.toHead[rig,0]=person.head.worldToLocalMatrix*view.transform.localToWorldMatrix;
            w.toHead[rig,1]=person.head.worldToLocalMatrix*strands.transform.localToWorldMatrix;
            w.Keep(folkLooks,w.face[rig]=tailor.Head106(view));
            int largest=0;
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
                largest=Mathf.Max(largest,(int)(mesh.GetIndexCount(0)+mesh.GetIndexCount(1))/3);
                int shape=Shape105((Cut104)k);
                if((Cut104)k==Base105(shape)&&(shape!=2||folk9Female[rig]!=0)){
                    reduced[shape]=new Pose105(tailor.Far106(mesh,out int count));
                    w.farMax=Mathf.Max(w.farMax,count);
                }
                w.seconds+=Time.realtimeSinceStartupAsDouble-start;
                yield return null;
                start=Time.realtimeSinceStartupAsDouble;
            }
            int total=largest+(int)w.face[rig].GetIndexCount(0)/3;
            tailor.Cards106(strands,w,6500-total,folk9Prefabs[rig].name=="Jorge");
            for(int mode=0;mode<3;mode++)w.Keep(folkLooks,w.cards[rig,mode]);
            total+=(int)w.cards[rig,0].GetIndexCount(0)/3;
            w.nearMax=Mathf.Max(w.nearMax,total);
            w.seconds+=Time.realtimeSinceStartupAsDouble-start;
        }
        void Bake105(int rig,int frame,SkinnedMeshRenderer view,Pose105[] reduced,Mesh scratch){
            var w=wardrobe105;
            double t=Time.realtimeSinceStartupAsDouble;
            var source=view.sharedMesh;
            w.headPose[rig,frame]=folkPool[rig*folk9PerBody].head.localToWorldMatrix;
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
