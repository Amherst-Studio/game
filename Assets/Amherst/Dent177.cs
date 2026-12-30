using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using S=Amherst.Dent177Solver;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Dent177Frame {
            internal S solver;
            internal Dent177Steel steel;
            internal bool reset=true,clear=true;
            internal Vector3[] points,delta;
            internal int[] parent;

            internal Dent177Frame(Crash8Shape_ body,int count){
                var box=body.parts[0].bounds;
                foreach(var part in body.parts)box.Encapsulate(part.bounds);
                solver=new S{
                    bounds=box,
                    nodes=new NativeArray<S.Node>(S.Count,Allocator.Persistent),
                    links=new NativeArray<S.Link>(1200,Allocator.Persistent),
                    offsets=new NativeArray<Vector3>(S.Count,Allocator.Persistent),
                    result=new NativeArray<S.Result>(1,Allocator.Persistent)
                };
                steel=new Dent177Steel{width=body.gt?.99f:.94f,length=box.extents.z,height=box.max.y,
                    lampY=.57f,arch=body.gt?1.486f:1.325f,radius=.37f,inner=.61f};
                points=new Vector3[count];delta=new Vector3[count];parent=new int[count];
            }
            internal void Dispose(){
                solver.nodes.Dispose();solver.links.Dispose();solver.offsets.Dispose();solver.result.Dispose();
            }
            int Root(int i){
                while(i!=parent[i]){parent[i]=parent[parent[i]];i=parent[i];}
                return i;
            }
            internal void Weld(Crash8Shape_ body){
                // Share displacements across material seams, never snap the positions.
                var same=new Dictionary<Vector3,int>(points.Length);
                int at=0;
                foreach(var part in body.parts){
                    part.dent177Start=at;
                    for(int i=0;i<part.rest.Length;i++,at++){
                        var p=points[at]=part.toBody.MultiplyPoint3x4(part.rest[i]);
                        if(!same.TryGetValue(p,out int id)){id=at;same.Add(p,id);}
                        parent[at]=id;
                    }
                    var tri=part.triangles;
                    for(int t=0;t<tri.Length;t++){
                        int a=part.dent177Start+tri[t],b=part.dent177Start+tri[t%3==2?t-2:t+1];
                        if((points[a]-points[b]).sqrMagnitude<.002f*.002f)parent[Root(b)]=Root(a);
                    }
                }
                for(int i=0;i<at;i++)parent[i]=Root(i);
            }
            // Blend the rail response with local travel so a pole leaves a narrow center.
            internal readonly Vector3[] travel=new Vector3[S.Count];
            Vector3 Sample(Vector3 p){
                var size=solver.bounds.size;
                var q=p-solver.bounds.min;
                float x=Mathf.Clamp01(q.x/size.x)*4,y=Mathf.Clamp01(q.y/size.y)*3,z=Mathf.Clamp01(q.z/size.z)*8;
                int a=Math.Min(3,(int)x),b=Math.Min(2,(int)y),c=Math.Min(7,(int)z);
                int i=a+5*b+20*c;
                return Vector3.Lerp(Sheet(i,x-a,y-b),Sheet(i+20,x-a,y-b),z-c);
            }
            Vector3 Sheet(int i,float u,float v)=>Vector3.Lerp(
                Vector3.Lerp(travel[i],travel[i+1],u),Vector3.Lerp(travel[i+5],travel[i+6],u),v);
            internal void Bend(Crash8Shape_ body){
                var box=solver.bounds;
                var lo=box.center-box.extents*1.19f;var hi=box.center+box.extents*1.19f;
                for(int i=0;i<points.Length;i++){
                    if(parent[i]!=i)continue;
                    var p=points[i];
                    var shift=Vector3.Lerp(steel.Dent177Shift(p),Sample(p),.32f);
                    shift=Crash8Hold(p,shift,body.gt);
                    var at=p+Vector3.ClampMagnitude(shift,Crash8MaxDent);
                    delta[i]=Vector3.Min(hi,Vector3.Max(lo,at))-p;
                }
                // Limit strain on thin trim before converting back to mesh space.
                for(int pass=0;pass<12;pass++){
                    bool changed=false;
                    foreach(var part in body.parts){
                        var tri=part.triangles;
                        for(int t=0;t<tri.Length;t++){
                            int i=part.dent177Start+tri[t],j=part.dent177Start+tri[t%3==2?t-2:t+1];
                            int a=parent[i],b=parent[j];
                            if(a==b)continue;
                            var edge=points[j]-points[i];
                            var bent=edge+(delta[b]-delta[a]);
                            float max=edge.sqrMagnitude*1.44f;
                            if(bent.sqrMagnitude<=max*1.0001f)continue;
                            var correction=bent*(.5f*(1-Mathf.Sqrt(max/bent.sqrMagnitude)));
                            delta[a]+=correction;delta[b]-=correction;changed=true;
                        }
                    }
                    if(!changed)break;
                }
                foreach(var part in body.parts){
                    for(int i=0;i<part.work.Length;i++){
                        int k=part.dent177Start+i;
                        var d=delta[parent[k]];var p=points[k]+d;
                        if(!(p.x>=lo.x&&p.x<=hi.x&&p.y>=lo.y&&p.y<=hi.y&&p.z>=lo.z&&p.z<=hi.z
                            &&d.sqrMagnitude<=.33f*.33f))d=default;
                        var off=part.fromBody.MultiplyVector(d);
                        var next=part.rest[i]+off;
                        if(!float.IsFinite(next.sqrMagnitude))off=default;
                        if((off-part.off[i]).sqrMagnitude<1e-14f)continue;
                        part.off[i]=off;part.work[i]=part.rest[i]+off;part.dirty=true;
                        body.deepest=Mathf.Max(body.deepest,d.magnitude);
                    }
                }
            }
        }

        // Keep UVs and tangents resident when only the sheet moves.
        static void Dent177Streams(Crash8Part p){
            var m=p.copy;
            var uv=m.uv;var tangent=m.tangents;
            int n=p.rest.Length;
            m.SetVertexBufferParams(n,new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal,stream:1),
                new VertexAttributeDescriptor(VertexAttribute.Tangent,dimension:4,stream:2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,dimension:2,stream:3));
            m.SetVertexBufferData(p.rest,0,0,n,0);m.SetVertexBufferData(p.flat,0,0,n,1);
            if(tangent.Length==n)m.SetVertexBufferData(tangent,0,0,n,2);
            if(uv.Length==n)m.SetVertexBufferData(uv,0,0,n,3);
            m.triangles=p.triangles;m.bounds=p.local;
        }
        int dent177Cursor,dent177Frame=-1;
        double dent177Cost;
        bool Dent177Upload(Crash8Part p){
            int n=Math.Min(4096,p.work.Length-dent177Cursor);
            const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds;
            p.dent177Back.SetVertexBufferData(p.work,dent177Cursor,dent177Cursor,n,0,flags);
            p.dent177Back.SetVertexBufferData(p.normals,dent177Cursor,dent177Cursor,n,1,flags);
            dent177Cursor+=n;
            if(dent177Cursor<p.work.Length)return false;
            // Publish only whole panels. Never draw a partially updated seam.
            (p.copy,p.dent177Back)=(p.dent177Back,p.copy);
            dent177Cursor=0;return true;
        }

        JobHandle dent177Job;
        bool dent177Scheduled,dent177Discard;
        Crash8Blow dent177Hit;
        void Dent177Schedule(Crash8Shape_ body,Crash8Blow blow){
            var f=body.dent177;
            f.solver.clear=f.clear;f.clear=false;
            f.solver.hit=new Dent177Contact{point=blow.centre,inward=blow.inward,dv=blow.dv};
            dent177Hit=blow;
            dent177Job=f.solver.Schedule();
            dent177Scheduled=true;
        }
        void Dent177Worker(Crash8Shape_ body,Crash8Blow blow){
            bool reset=body.dent177.reset;
            if(reset){
                body.deepest=0;body.brokenLeft=body.brokenRight=false;
                body.dent177.reset=false;
            }
            crash8Task=System.Threading.Tasks.Task.Run(()=>{
                if(reset){
                    foreach(var p in body.parts){
                        Array.Clear(p.off,0,p.off.Length);
                        Array.Copy(p.rest,p.work,p.rest.Length);Array.Copy(p.flat,p.normals,p.flat.Length);
                        p.dirty=p.split=false;
                    }
                    body.scratch.Clear();body.screen.Clear();body.lamp.Clear();
                    Car10Clear(body);
                    body.hits=0;body.screenBroken=false;
                }
                Crash8Work(body,blow);
            });
        }
    }
}
