using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // One skeleton per variety. LOD only changes how finely its limbs are
    // swept and how many secondary twigs are drawn, never their placement.
    static class Canopy
    {
        public static readonly float[] Heights=new float[18];
        public static readonly float[] Radius=new float[18];
        public static (Mesh wood,Mesh leaves) Grow(int variety,bool distant=false,bool horizon=false,bool pruned=false,bool stair=false,float lift=0){
            var rand=new System.Random(13337+variety*9423);
            bool pine=variety>=15,street=variety>=9&&!pine;
            float R()=>(float)rand.NextDouble();
            Vector3 up=Vector3.up;
            Vector3 Radial(float a)=>new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            float height=9+R()*5,spread=pine?3.15f:4.03f+R()*2.33f;
            float phase=R()*6.28f,baseRadius=pine?.19f:.199f+.091f*R();
            Radius[variety]=baseRadius;
            var lean=Radial(phase)*(pine?.37f:.65f+R()*.88f);
            // For trees beside wires, +X faces the open strip. Keep roots
            // fixed and grow a longer leader on the other side.
            if(pruned)lean.x=-Mathf.Abs(lean.x)-.23f;
            var curve=Radial(phase+1.57f)*(pine?.14f:.33f);
            // A mature street tree bends towards the light early, then
            // recovers its vertical growth. The root always stays at the survey point.
            float hook=pine?.14f:.38f+.33f*R();
            Vector3 Leader(float t)=>up*(height*t)+lean*(.55f*t+.45f*t*t)+curve*(
                Mathf.Sin(t*6.2f)*t+hook*(Mathf.Sin(phase+10*t)-Mathf.Sin(phase))+
                .22f*Mathf.Sin(18.71f*t));
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var normals=new List<Vector3>();
            var indices=new List<int>();
            Mesh Finish(){
                // The cut branches grow short upright shoots. Turn their
                // outermost tips gradually, keeping the cap below 1.5 m.
                if(pruned)for(int i=0;i<vertices.Count;i++){
                    var p=vertices[i];if(p.x<.64f)continue;
                    float extra=p.x-.64f;
                    p.x=.64f+.85f*extra/(.85f+extra);
                    p.y+=extra*.19f;
                    vertices[i]=p;
                }
                // 4623, stair 7761. Its +v axis in pine 17's planted frame
                // after the recorded spin. Pull only the low stair-facing
                // branch ends in, with identical mapping in all three LODs.
                if(stair){
                    var across=new Vector3(-.87814417f,0,.47839608f);
                    for(int j=0;j<vertices.Count;j++){
                        var p=vertices[j];
                        float reach=Vector3.Dot(p,across)-.54f;
                        if(reach<=0||p.y>=4.75f)continue;
                        float keep=Mathf.SmoothStep(0,1,(4.75f-p.y)/1.08f);
                        vertices[j]=p-across*(keep*reach*reach/(.58f+reach));
                    }
                }
                var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(indices,0);
                m.SetNormals(normals);m.RecalculateBounds();m.UploadMeshData(true);
                vertices.Clear();uv.Clear();normals.Clear();indices.Clear();
                return m;
            }
            void Quad(int a,int b,int c,int d){
                indices.Add(a);indices.Add(b);indices.Add(c);
                indices.Add(c);indices.Add(d);indices.Add(a);
            }
            // Connected rings, including a fluted root flare below the soil.
            void Stem(Vector3[] path,float[] radius,int sides,bool bole=false){
                Vector3 axis=Vector3.forward;
                float v=path[0].y*.32f;
                for(int j=0;j<path.Length;j++){
                    if(j>0)v+=Vector3.Distance(path[j],path[j-1])*.32f;
                    Vector3 d=(path[Mathf.Min(path.Length-1,j+1)]-path[Mathf.Max(0,j-1)]).normalized;
                    if(Mathf.Abs(Vector3.Dot(axis,d))>.985f)axis=Vector3.right;
                    var second=Vector3.Cross(d,axis).normalized;
                    axis=Vector3.Cross(second,d);
                    float foot=bole?Mathf.Clamp01(1-path[j].y*1.19f):0;
                    for(int k=0;k<=sides;k++){
                        float a=k*Mathf.PI*2/sides;
                        Vector3 n=Mathf.Cos(a)*axis+Mathf.Sin(a)*second;
                        float rib=.5f+.26f*Mathf.Sin(a*5+phase)+.24f*Mathf.Sin(a*3-phase);
                        float width=radius[j]*(1+foot*(rib*rib*.89f-.15f));
                        int id=vertices.Count;
                        if(j>0&&k>0)Quad(id-sides-2,id-sides-1,id,id-1);
                        vertices.Add(path[j]+n*width);
                        normals.Add((n+up*(foot*.4f*rib)).normalized);
                        uv.Add(new Vector2(k/(float)sides,v));
                    }
                }
            }
            var trunk=new List<Vector3>();
            var radii=new List<float>();
            foreach(float t in new[]{-.065f,.014f,.045f,.105f,.19f,.28f,.36f,.45f,.55f,.66f,.77f,.89f,.95f}){
                if(horizon&&t>0&&t<.95f&&t!=.45f)continue;
                if(distant&&t>0&&(t<.19f||t==.28f||t==.45f||t==.66f||t==.89f))continue;
                trunk.Add(Leader(t));
                radii.Add(baseRadius*(1-.97f*t)*(1+.072f*Mathf.Sin(t*30))*(t<.04f?1.28f:1));
            }
            Stem(trunk.ToArray(),radii.ToArray(),horizon?3:distant?6:12,true);
            if(!distant){
                // Root shoulders return below the surface on a sloping lot.
                for(int k=0;k<6;k++){
                    var v=Radial(phase+1.0472f*k);
                    float radius=baseRadius*(.78f+.17f*Mathf.Sin(k*3.7f));
                    var foot=Leader(.017f)+v*(baseRadius*.91f);
                    Stem(new[]{Leader(.049f),foot,foot+v*(baseRadius*1.06f)-up*.215f,
                                foot+v*(baseRadius*2.03f)-up*.57f},
                        new[]{radius*.51f,radius,radius*.72f,.023f},5);
                }
            }
            // Resolve the whole scaffold before picking a mesh resolution.
            // No LOD branch changes the stream of random numbers.
            var tips=new List<(Vector3 p,Vector3 dir,float size,float roll,int col)>();
            bool bare=false;
            void Spray(Vector3 root,Vector3 dir,float span){
                int col=pine?6+rand.Next(2):variety%6;
                if(!pine&&col!=4&&R()<.13f)col=col==1?3:col==2?0:5;
                float roll=R()*171f;int tile=col+8*rand.Next(2);
                if(!bare)tips.Add((root,dir.normalized,span,roll,tile));
            }
            int count=pine?38:12+rand.Next(5);
            float start=pine?.145f:street?.333f+.043f*R():.174f+R()*.093f;
            float habit=R(),sweep=R();
            for(int i=0;i<count;i++){
                float f=(i+R()*.78f)/count;
                float y=Mathf.Lerp(start,.882f,f);
                var a=Leader(y);
                float angle=phase+i*2.4f+R()*.8f;
                var dir=Radial(angle);
                var cross=Vector3.Cross(up,dir);
                float reach=spread*(.77f+R()*.39f)*(pine?1-.86f*f:
                    (.87f+.245f*Mathf.Sin(f*4.22f)-f*f*.52f)*(1+.135f*Mathf.Cos(phase-angle)));
                if(pruned&&dir.x>.08f)reach=Mathf.Min(reach,(1.04f-a.x)/dir.x);
                float rise=pine?.23f-R()*.81f:(.43f+R()*1.57f+habit*1.04f)*(1-.37f*f);
                float arch=pine?-.22f:.27f+.73f*sweep;
                float s=(R()-.5f)*1.43f;
                var shoulder=a+dir*reach*.126f+up*(rise*.36f+arch*.55f)+cross*(s*.19f);
                var elbow=a+dir*reach*.39f+up*(rise*.71f+arch*.45f)+cross*(s*.64f);
                var joint=a+dir*reach*.66f+up*(rise*.85f+arch*.12f)+cross*(s*.9f+(R()-.5f)*.54f);
                var end=a+dir*reach+up*rise+cross*(s*.37f);
                // An owner's saw: a pine bough whose needles would hang under
                // the lift height goes whole. The random stream is unchanged.
                bare=pine&&lift>0&&Mathf.Min(elbow.y,end.y)-(reach*.55f+1.24f)*.3f<lift;
                float w=pine?.059f:(1-.61f*f)*(.096f+R()*.049f);
                if(!distant){
                    if(pine){if(!bare)Stem(new[]{a,elbow,joint,end},new[]{w,w*.76f,w*.46f,.009f},3);}
                    else Stem(new[]{a,shoulder,elbow,joint,end},new[]{w,w*.91f,w*.71f,w*.44f,.011f},5);
                }else if(!bare&&!horizon&&(!pine||i%2==0)){
                    Stem(new[]{a,elbow,end},new[]{w,w*.63f,.012f},3);
                }
                if(pine){
                    float size=reach*.55f+1.24f;
                    Spray(elbow,end-elbow+up*.43f,size);
                    if(i%3!=0){
                        var lateral=dir*(reach*.36f)+cross*((i%2==0?1:-1)*size*.37f)-up*.17f;
                        Spray(elbow,lateral,size*.79f);
                    }
                    continue;
                }
                float len=2.32f+R()*.94f;
                Spray(joint,end-joint+up*(.15f+.55f*R()),len*.87f);
                // Opposite sweeps on a crooked lateral, with smaller twig forks
                // breaking the silhouette. Avoid a bare cylinder below the crown.
                for(int side=-1;side<=1;side+=2){
                    var origin=side<0?Vector3.Lerp(shoulder,elbow,.73f):Vector3.Lerp(elbow,joint,.66f);
                    var fork=dir*(.14f+R()*.85f)+up*(.46f+R()*1.42f)+side*cross*(.57f+R()*.94f);
                    var bend=origin+fork*.46f+up*(R()*.53f-.143f)-dir*.18f;
                    var tip=origin+fork;
                    var spur=tip+dir*(.44f+R()*.72f)+up*(R()-.27f)+cross*(R()-.5f);
                    if(!distant)Stem(new[]{origin,bend,tip,spur},new[]{w*.61f,w*.48f,w*.23f,.009f},3);
                    Spray(bend,tip-bend+up*.37f,len*(.65f+R()*.24f));
                    if((i+side)%3!=0)Spray(tip,spur-tip,len*(.51f+R()*.19f));
                }
                if(i%2==0)Spray(shoulder,up*1.8f+cross*(R()*1.8f-.9f)+dir*.58f,len*.89f);
            }
            var wood=Finish();
            bare=false;
            Spray(Leader(.81f),up,pine?2.6f:3f);
            int index=0;
            foreach(var tip in tips){
                int layers=horizon?1:distant?(index%3==0?2:1):2;
                float roll=tip.roll;
                var tangent=Quaternion.AngleAxis(roll,tip.dir)*Vector3.Cross(tip.dir,
                    Mathf.Abs(tip.dir.y)>.93f?Vector3.forward:up).normalized;
                Vector3 top=tip.p+tip.dir*tip.size;
                for(int side=0;side<layers;side++){
                    int col=side==0?tip.col:tip.col^8;
                    var width=(side==0?tangent:Vector3.Cross(tip.dir,tangent))*(pine?.394f:.494f)*tip.size;
                    var fold=Vector3.Cross(width,tip.dir)*.264f;
                    int steps=distant?1:2;
                    int first=vertices.Count;
                    for(int j=0;j<=steps;j++){
                        float u=j/(float)steps;
                        Vector3 shift=width*(2*u-1);
                        for(int k=0;k<2;k++){
                            // Ribs twist apart towards their tips. A crease runs
                            // through the rachis, with a slight droop at each edge.
                            var v=(k==0?tip.p:top)+shift;
                            v+=fold*((u-.5f)*(k==0?-.72f:.96f)-Mathf.Abs(u-.5f)*1.3f);
                            v-=up*(Mathf.Abs(u-.5f)*tip.size*.128f);
                            vertices.Add(v);
                            var crown=(v-Leader(pine?.47f:.52f)).normalized;
                            var spray=(v-(tip.p+top)*.5f).normalized;
                            normals.Add((crown*.59f+spray*.32f+up*(pine?.39f:.42f)).normalized);
                            uv.Add(new Vector2((col%4+.002f+u*.996f)*.25f,1-(col/4+(k==0?.998f:.002f))*.25f));
                        }
                        if(j>0){int id=first+2*j;Quad(id-2,id,id+1,id-1);}
                    }
                }
                index++;
            }
            var leaves=Finish();
            if(!distant&&!pruned&&!stair&&lift==0)Heights[variety]=leaves.bounds.max.y;
            return (wood,leaves);
        }
    }
}
