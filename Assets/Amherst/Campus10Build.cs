using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    // The visible flights: concrete treads and risers, side walls with a stone
    // cap and steel handrails. One mesh per cell, built once at load.
    public sealed partial class Neighborhood {
        sealed class Campus10Mesh{
            public readonly List<Vector3> v=new List<Vector3>(8192);
            public readonly List<Vector2> uv=new List<Vector2>(8192);
            public readonly List<int>[] tris={new List<int>(),new List<int>(),new List<int>()};
            // a,b,c,d round the face; 'out' is the side it is seen from.
            public void Quad(int sub,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward){
                var n=Vector3.Cross(b-a,c-a)+Vector3.Cross(c-a,d-a);
                if(n.sqrMagnitude<1e-10f)return;
                if(Vector3.Dot(n,outward)<0){var t=b;b=d;d=t;}
                int at=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                bool flat=Mathf.Abs(outward.y)>.7f;
                foreach(var p in new[]{a,b,c,d})
                    uv.Add((flat?new Vector2(p.x,p.z):new Vector2(Mathf.Abs(outward.x)>Mathf.Abs(outward.z)?p.z:p.x,p.y))/(sub==0?3.24f:1.6f));
                var list=tris[sub];
                list.Add(at);list.Add(at+1);list.Add(at+2);list.Add(at);list.Add(at+2);list.Add(at+3);
            }
            public void Bar(Vector3 a,Vector3 b,float half){
                var f=(b-a).normalized;
                var r=Vector3.Cross(f,Mathf.Abs(f.y)>.95f?Vector3.right:Vector3.up).normalized*half;
                var u=Vector3.Cross(r,f).normalized*half;
                Quad(2,a+r+u,b+r+u,b-r+u,a-r+u,u);Quad(2,a+r-u,b+r-u,b-r-u,a-r-u,-u);
                Quad(2,a+r+u,b+r+u,b+r-u,a+r-u,r);Quad(2,a-r+u,b-r+u,b-r-u,a-r-u,-r);
                Quad(2,a+r+u,a-r+u,a-r-u,a+r-u,-f);Quad(2,b+r+u,b-r+u,b-r-u,b+r-u,f);
            }
        }

        Vector3 Campus10World(Vector2 p,float y)=>new Vector3(p.x,y,-p.y);
        // The line through the nosings, which the side walls and rails follow.
        float Campus10Line(Campus10.Flight f,List<Vector2> nose,float s){
            int i=1;
            while(i<nose.Count-1&&nose[i].x<s)i++;
            return Mathf.Lerp(nose[i-1].y,nose[i].y,Mathf.InverseLerp(nose[i-1].x,nose[i].x,s));
        }

        void LoadCampus10(){
            if(!Campus10.On)return;
            // The pond-side trees were planted at recorded heights.
            if(campusTrees!=null)foreach(var t in campusTrees)t[6]+=Campus10.Offset(new Vector2(t[0],t[1]));
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var cells=new Dictionary<Vector2Int,Campus10Mesh>();
            int treads=0,posts=0;
            foreach(var f in Campus10.Flights){
                var key=WorldData.Cell(Campus10.At(f,f.length*.5f));
                if(!cells.TryGetValue(key,out var m))cells[key]=m=new Campus10Mesh();
                float half=f.width*.5f;
                // Treads and landings, with a riser wherever the next one starts higher.
                for(int k=0;k<f.segs.Length;k++){
                    var g=f.segs[k];
                    if(g.b-g.a<.001f)continue;
                    int cuts=g.tread?1:Mathf.Max(1,Mathf.CeilToInt((g.b-g.a)/.4f));
                    int lanes=g.tread?1:6;
                    for(int i=0;i<cuts;i++){
                        float a=Mathf.Lerp(g.a,g.b,i/(float)cuts),b=Mathf.Lerp(g.a,g.b,(i+1f)/cuts);
                        Campus10.Frame(f,a,out var p0,out var n0);Campus10.Frame(f,b,out var p1,out var n1);
                        for(int j=0;j<lanes;j++){
                            float u=Mathf.Lerp(-half,half,j/(float)lanes),w=Mathf.Lerp(-half,half,(j+1f)/lanes);
                            Vector2 q0=p0+n0*u,q1=p0+n0*w,q2=p1+n1*w,q3=p1+n1*u;
                            float Y(Vector2 q,float s)=>g.tread?g.za:Campus10.Surface(f,Mathf.Clamp(s,g.a+.001f,g.b-.001f),Data.Height(q));
                            m.Quad(0,Campus10World(q0,Y(q0,a)),Campus10World(q1,Y(q1,a)),Campus10World(q2,Y(q2,b)),Campus10World(q3,Y(q3,b)),Vector3.up);
                        }
                    }
                    if(!g.tread)continue;
                    treads++;
                    Campus10.Frame(f,g.a,out var p,out var n);
                    float below=Campus10.Surface(f,Mathf.Max(0,g.a-.005f),Data.Height(p))-.02f;
                    Vector2 l=p+n*half,r=p-n*half;
                    var back=Campus10.At(f,Mathf.Max(0,g.a-.3f))-p;
                    var face=new Vector3(back.x,0,-back.y);
                    m.Quad(0,Campus10World(l,below),Campus10World(r,below),Campus10World(r,g.za),Campus10World(l,g.za),face);
                    // A worn nosing strip, so each step reads from a distance.
                    Campus10.Frame(f,g.a+.055f,out var p5,out var n5);
                    m.Quad(1,Campus10World(l,g.za+.003f),Campus10World(r,g.za+.003f),Campus10World(p5-n5*half,g.za+.003f),Campus10World(p5+n5*half,g.za+.003f),Vector3.up);
                }
                var nose=new List<Vector2>{new Vector2(0,Data.Height(f.q[0])+.012f)};
                foreach(var g in f.segs)if(g.tread)nose.Add(new Vector2(g.a,g.za));
                nose.Add(new Vector2(f.length,Data.Height(f.q[f.q.Length-1])+.012f));
                int count=Mathf.Max(2,Mathf.CeilToInt(f.length/.32f));
                foreach(float side in new[]{1f,-1f}){
                    Vector3 pi=default,po=default,pib=default,pob=default;
                    for(int i=0;i<=count;i++){
                        float s=f.length*i/count;
                        Campus10.Frame(f,s,out var p,out var n);
                        Vector2 inner=p+n*(side*half),outer=p+n*(side*(half+.2f));
                        float gi=Data.Height(inner),go=Data.Height(outer);
                        float taper=Mathf.Clamp01(Mathf.Min(s,f.length-s)/.5f);
                        float top=Mathf.Max(Campus10Line(f,nose,s)+.13f*taper+.015f,go+.04f*taper+.015f);
                        float low=Mathf.Min(gi,go)-.35f;
                        var ti=Campus10World(inner,top);var to=Campus10World(outer,top);
                        var bi=Campus10World(inner,low);var bo=Campus10World(outer,low);
                        var outward=Campus10World(n*side,0);
                        if(i>0){
                            m.Quad(1,pi,po,to,ti,Vector3.up);
                            m.Quad(0,po,to,bo,pob,outward);
                            m.Quad(0,pi,ti,bi,pib,-outward);
                        }
                        if(i==0||i==count){
                            var tangent=Campus10.At(f,i==0?0:f.length)-Campus10.At(f,i==0?.4f:f.length-.4f);
                            m.Quad(1,ti,to,bo,bi,Campus10World(tangent,0));
                        }
                        pi=ti;po=to;pib=bi;pob=bo;
                    }
                    if(f.rise<.6f||f.lastNose<=f.firstNose)continue;
                    float from=Mathf.Max(.1f,f.firstNose-.15f),to_=Mathf.Min(f.length-.1f,f.lastNose+.45f);
                    int spans=Mathf.Max(1,Mathf.CeilToInt((to_-from)/1.5f));
                    Vector3 last=default;
                    int rails=Mathf.Max(spans,Mathf.CeilToInt((to_-from)/.48f));
                    for(int i=0;i<=spans;i++){
                        float s=Mathf.Lerp(from,to_,i/(float)spans);
                        Campus10.Frame(f,s,out var p,out var n);
                        var at=p+n*(side*(half+.1f));
                        float y=Campus10Line(f,nose,s);
                        m.Bar(Campus10World(at,y+.05f),Campus10World(at,y+.98f),.024f);posts++;
                    }
                    for(int i=0;i<=rails;i++){
                        float s=Mathf.Lerp(from,to_,i/(float)rails);
                        Campus10.Frame(f,s,out var p,out var n);
                        var at=Campus10World(p+n*(side*(half+.1f)),Campus10Line(f,nose,s)+.98f);
                        if(i>0)m.Bar(last,at,.028f);
                        last=at;
                    }
                }
            }
            var steel=Lit(Texture2D.whiteTexture,.45f);
            steel.SetColor("_BaseColor",new Color(.055f,.06f,.065f));steel.SetFloat("_Metallic",.5f);
            var mats=new[]{fronts[6],fronts[29],steel};
            int triangles=0;
            foreach(var pair in cells){
                var m=pair.Value;
                var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,indexFormat=m.v.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
                mesh.SetVertices(m.v);mesh.SetUVs(0,m.uv);
                var slots=UsedSlots(m.tris,m.tris.Length);
                mesh.subMeshCount=slots.Length;
                for(int i=0;i<slots.Length;i++){
                    var faces=m.tris[slots[i]];
                    mesh.SetTriangles(faces,i,false);triangles+=faces.Count/3;
                }
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                mesh.SetMipMetrics();
                var go=Make(transform,"Campus steps "+pair.Key,mesh,mats[slots[0]]);
                go.GetComponent<MeshRenderer>().sharedMaterials=System.Array.ConvertAll(slots,i=>mats[i]);
                campus10Meshes.Add(mesh);
            }
            Debug.Log($"AMHERST campus10 ready: {Campus10.Flights.Count} flights, {treads} steps, {posts} rail posts, {cells.Count} cells, {triangles} triangles, {watch.Elapsed.TotalMilliseconds:F1} ms");
        }
        readonly List<Mesh> campus10Meshes=new List<Mesh>();
    }
}
