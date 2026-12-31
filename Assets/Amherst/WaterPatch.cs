using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Math = System.Math;
namespace Amherst
{
    internal sealed class WaterPatch
    {
        internal readonly List<Vector3> positions=new();
        internal readonly List<int> triangles=new();
        readonly List<Vector2> uv=new();
        readonly List<Vector3> normals140=new(),baseNormals140=new(),waveNormals140=new();
        readonly List<Vector4> tangents140=new(),baseTangents140=new(),waveTangents140=new();
        readonly List<Vector3> rest=new(), frame=new();
        readonly List<Vector2> tex=new();
        readonly List<int> faces=new(), active=new();
        readonly Dictionary<(Vector3,Vector2),int> roots=new();
        readonly Dictionary<(int,int),int> splits=new();
        Vector2 focus;
        Mesh mesh,spare140;
        internal void Read140(Mesh source){
            source.GetVertices(positions);
            source.GetUVs(0,uv);
            source.GetNormals(normals140);
            source.GetTangents(tangents140);
            source.GetTriangles(triangles,0);
        }
        static Vector2 Map(Vector3 p)=>new Vector2(p.x,-p.z);
        static double Cross(Vector2 a,Vector2 b)=>(double)a.x*b.y-(double)a.y*b.x;
        int Add(Vector3 p,Vector2 t,Vector3 normal,Vector4 tangent)
        {
            int i=rest.Count;
            rest.Add(p);
            tex.Add(t);baseNormals140.Add(normal);baseTangents140.Add(tangent);
            if((Map(p)-focus).sqrMagnitude<=121)active.Add(i);
            return i;
        }
        // Atlas faces can repeat every corner. Keep UV seams separate.
        int Root(int i)
        {
            var key=(positions[i],uv[i]);
            if(!roots.TryGetValue(key,out int index))roots.Add(key,index=Add(positions[i],uv[i],normals140[i],tangents140[i]));
            return index;
        }
        // Use distance to the whole segment. Its endpoints can both be kilometres away.
        double Score(int i,int j)
        {
            var a=Map(rest[i])-focus;
            var b=Map(rest[j])-focus;
            var d=b-a;
            double q=(double)d.x*d.x+(double)d.y*d.y;
            if(q<=.13*.13)return 0;
            double r;
            if(Vector2.Dot(a,d)>=0)r=a.sqrMagnitude;
            else if(Vector2.Dot(b,d)<=0)r=b.sqrMagnitude;
            else { double h=Cross(a,b); r=h*h/q; }
            if(r>=10.95*10.95)return 0;
            r=Math.Sqrt(r);
            double edge=.13+.0425*Math.Max(0,r-3)+.25*Math.Max(0,r-7);
            return q>edge*edge?q:0;
        }
        int Split(int i,int j)
        {
            // Canonical direction also makes independent batches agree bit for bit.
            var a=rest[i];var b=rest[j];
            if(a.x>b.x || (a.x==b.x && a.z>b.z))return Split(j,i);
            if(splits.TryGetValue((i,j),out int index))return index;
            double t=.5;
            // Clamp the midpoint to the local chord. The small gap to the score
            // cutoff keeps either exterior tail terminal even after float rounding.
            if((Map((a+b)*.5f)-focus).sqrMagnitude>10.98f*10.98f){
                double x=(double)a.x-focus.x,z=(double)a.z+focus.y;
                double u=(double)b.x-a.x,v=(double)b.z-a.z,q=u*u+v*v;
                double s=-(x*u+z*v)/q;
                x+=s*u;z+=s*v;
                double h=Math.Sqrt(Math.Max(0,(10.98*10.98-x*x-z*z)/q));
                t=Math.Max(s-h,Math.Min(s+h,t));
            }
            var p=new Vector3((float)(a.x+t*((double)b.x-a.x)),(float)(a.y+t*((double)b.y-a.y)),
                (float)(a.z+t*((double)b.z-a.z)));
            index=Add(p,Vector2.LerpUnclamped(tex[i],tex[j],(float)t),
                Vector3.LerpUnclamped(baseNormals140[i],baseNormals140[j],(float)t),
                Vector4.LerpUnclamped(baseTangents140[i],baseTangents140[j],(float)t));
            splits.Add((i,j),index);
            return index;
        }
        // Bisect the longest eligible edge. Each child inherits the decision on
        // its unchanged side, independent of what the adjacent triangle does.
        void Refine(int a,int b,int c,double ab,double bc,double ca)
        {
            if(ab==0 && bc==0 && ca==0){
                Finish(a,b,c);
                return;
            }
            if(bc>ab && bc>=ca){ (a,b,c)=(b,c,a);(ab,bc,ca)=(bc,ca,ab); }
            else if(ca>ab){ (a,b,c)=(c,a,b);(ab,bc,ca)=(ca,ab,bc); }
            if(bc==0 && ca>0 && (rest[b]-rest[c]).sqrMagnitude<1){ Strip(a,b,c,a);return; }
            if(ca==0 && bc>0 && (rest[c]-rest[a]).sqrMagnitude<1){ Strip(b,c,a,b);return; }
            int m=Split(a,b);
            double mc=Score(m,c);
            Refine(a,m,c,Score(a,m),mc,ca);
            Refine(m,b,c,Score(m,b),bc,mc);
        }
        // Advance both sides of narrow sectors together to avoid sliver fans.
        void Strip(int a,int b,int c,int d)
        {
            int m=Split(a,b),n=Split(d,c);
            Quad(a,m,n,d);
            Quad(m,b,c,n);
        }
        void Quad(int a,int b,int c,int d)
        {
            double ab=Score(a,b),bc=Score(b,c),cd=Score(c,d),da=Score(d,a);
            if(ab>0 && cd>0 && bc+da==0){ Strip(a,b,c,d);return; }
            double ac=Score(a,c);
            Refine(a,b,c,ab,bc,ac);
            if(a!=d)Refine(a,c,d,ac,cd,da);
        }
        void Finish(int a,int b,int c)
        {
            // An entire focus disk may fit inside one coarse lake triangle.
            if((Map(rest[a])-focus).sqrMagnitude>100){
                var x=Map(rest[a])-focus;var y=Map(rest[b])-focus;var z=Map(rest[c])-focus;
                double u=Cross(y,z),v=Cross(z,x),w=Cross(x,y);
                if(u*v>0 && v*w>0){
                    double sum=u+v+w;
                    float height=(float)((rest[a].y*u+rest[b].y*v+rest[c].y*w)/sum);
                    int m=Add(new Vector3(focus.x,height,-focus.y),
                        tex[a]*(float)(u/sum)+tex[b]*(float)(v/sum)+tex[c]*(float)(w/sum),
                        baseNormals140[a]*(float)(u/sum)+baseNormals140[b]*(float)(v/sum)+baseNormals140[c]*(float)(w/sum),
                        baseTangents140[a]*(float)(u/sum)+baseTangents140[b]*(float)(v/sum)+baseTangents140[c]*(float)(w/sum));
                    double am=Score(a,m),bm=Score(b,m),cm=Score(c,m);
                    Refine(a,b,m,0,bm,am);
                    Refine(b,c,m,0,cm,bm);
                    Refine(c,a,m,0,am,cm);
                    return;
                }
            }
            if(Cross(Map(rest[b])-Map(rest[a]),Map(rest[c])-Map(rest[a]))==0)return;
            faces.Add(a);faces.Add(b);faces.Add(c);
        }
        public void Focus(Vector2 centre)
        {
            baseNormals140.Clear();baseTangents140.Clear();
            focus=centre;
            rest.Clear();tex.Clear();faces.Clear();active.Clear();roots.Clear();splits.Clear();
            for(int i=0;i<triangles.Count;i+=3){
                int a=Root(triangles[i]),b=Root(triangles[i+1]),c=Root(triangles[i+2]);
                Refine(a,b,c,Score(a,b),Score(b,c),Score(c,a));
            }
            frame.Clear();frame.AddRange(rest);
            waveNormals140.Clear();waveNormals140.AddRange(baseNormals140);
            waveTangents140.Clear();waveTangents140.AddRange(baseTangents140);
        }
        // Sample the same slope across seams. At rest retain the source shading.
        internal void Waves140(WaterField field,LiveReach.Snapshot reach=null){
            const float d=WaterField.Dx;
            var dx=new Vector2(d,0);var dy=new Vector2(0,d);
            foreach(int i in active){
                var p=rest[i];var q=Map(p);
                p.y+=field.Sample(q)+(reach?.Sample(q)??0);
                frame[i]=p;
                float x=(field.Sample(q+dx)-field.Sample(q-dx))/(2*d);
                float z=(field.Sample(q-dy)-field.Sample(q+dy))/(2*d);
                var n=baseNormals140[i];var t=baseTangents140[i];
                n.x-=x*n.y;n.z-=z*n.y;t.y+=x*t.x+z*t.z;
                waveNormals140[i]=n;waveTangents140[i]=t;
            }
        }
        // Only a hidden mesh may be left half uploaded between frames.
        internal bool Upload140(bool rebuild,int channel){
            if(rebuild&&channel==0){
                if(!spare140){
                    spare140=new Mesh{name="Local water",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    spare140.MarkDynamic();
                }
                spare140.Clear();
                spare140.indexFormat=rest.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16;
            }
            var target=rebuild?spare140:mesh;
            if(channel==0)target.SetVertices(frame,0,frame.Count,MeshUpdateFlags.DontRecalculateBounds);
            if(!rebuild||channel==1)target.SetNormals(waveNormals140);
            if(!rebuild||channel==2)target.SetTangents(waveTangents140);
            if(channel==3)target.SetUVs(0,tex);
            if(channel==4)target.SetTriangles(faces,0,false);
            return !rebuild||channel==4;
        }
        internal void Publish140(MeshFilter filter,Bounds bounds){
            (mesh,spare140)=(spare140,mesh);
            bounds.Expand(new Vector3(0,.26f,0));
            mesh.bounds=bounds;
            filter.sharedMesh=mesh;
        }
        internal void Release140(){
            if(mesh)Object.Destroy(mesh);
            if(spare140)Object.Destroy(spare140);
        }
    }
}
