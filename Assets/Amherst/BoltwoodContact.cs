using System;
using System.Numerics;
using System.Collections.Generic;

namespace Amherst
{
    // Unregistered contact data only. No scene objects, colliders or changes to upper terrain.
    // #416 profile and wall rows use [east,south]. Output vertices use [east,height,-south].
    internal sealed class BoltwoodContact
    {
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);

        internal static BoltwoodContact Build(
            BoltwoodSupport support,float[][] profile,float[][] walls,Func<float,float,float> terrain)
        {
            if(terrain==null)throw new ArgumentNullException(nameof(terrain));
            if(profile==null||profile.Length!=2||walls==null||walls.Length<7)
                throw new ArgumentException("Missing ramp profile or walls");
            foreach(var row in profile)
                if(row==null||row.Length!=3)throw new ArgumentException("Invalid ramp profile");
            for(int i=0;i<7;i++)
                if(walls[i]==null||walls[i].Length!=4)throw new ArgumentException("Invalid wall");
            float x=profile[0][0], mouth=profile[0][1], toe=profile[1][1];
            float west=walls[0][2], east=walls[1][0], south=walls[2][1];
            float left=walls[5][2], right=walls[6][0], throat=walls[5][3];
            const float seam=-288f; // Shared edge of (-3,10) and (-2,10).
            if(!(left==-313.5148f&&right==-305.2852f&&mouth==1471.14f&&toe==1494f&&
                 west==-347.0428f&&east==-278.4628f&&south==1530.8808f&&
                 throat==1494.3048f&&x==-309.4f&&
                 west<left&&left<x&&x<right&&right<seam&&seam<east&&
                 mouth<toe&&toe<throat&&throat<south&&walls[6][3]==throat&&
                 profile[1][0]==x&&Finite(west)&&Finite(east)&&Finite(south)))
                throw new ArgumentException("Unexpected Boltwood footprint");

            // Sample strictly inside the opening. The mathematical contact boundary
            // reaches the wall face, but a driving pose on that face is invalid.
            float Height(BoltwoodSupport.Level level,float s){
                if(!support.TrySample(level,x,s,float.NaN,out var p)||!Finite(p.Height))
                    throw new InvalidOperationException("Missing Boltwood support");
                return p.Height;
            }
            float top=Height(BoltwoodSupport.Level.Ramp,mouth);
            float floor=Height(BoltwoodSupport.Level.Lower,toe);
            if(top!=profile[0][2]||floor!=profile[1][2]||
               Math.Abs(Height(BoltwoodSupport.Level.Ramp,(mouth+toe)/2)-(top+floor)/2)>.00002f)
                throw new ArgumentException("Unexpected Boltwood grade");

            // First full 3 m row inside the #416 five-metre reserved apron.
            // Keep the design mouth and toe. Only the approach replaces upper support.
            float north=3*(float)Math.Ceiling((mouth-5)/3);
            if(!(north<mouth))throw new ArgumentException("No apron");
            var xs=new List<float>{left};
            for(float u=3*(float)Math.Floor(left/3)+3;u<right;u+=3)xs.Add(u);
            xs.Add(right);
            var lip=new Vector3[xs.Count];
            for(int i=0;i<lip.Length;i++){
                float u=xs[i], a=3*(float)Math.Floor(u/3), t=(u-a)/3;
                // Endpoints are on original terrain edges, not rounded map queries.
                float h=terrain(a,north)*(1-t)+terrain(a+3,north)*t;
                if(!Finite(h))throw new ArgumentException("Nonfinite crest");
                lip[i]=new Vector3(u,h,-north);
            }

            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            void Strip(int a,int b,int count){
                for(int i=0;i<count-1;i++,a++,b++){
                    triangles.Add(a);triangles.Add(a+1);triangles.Add(b);
                    triangles.Add(b);triangles.Add(a+1);triangles.Add(b+1);
                }
            }
            int n=lip.Length;
            vertices.AddRange(lip);
            // Approximate a monotone easing to the fixed crest. This is a proposed
            // approach, not a surveyed vertical curve. Do not move #134's ramp.
            const int steps=8;
            for(int i=1;i<=steps;i++){
                float t=(float)i/steps, s=i==steps?mouth:north+(mouth-north)*t;
                int row=vertices.Count;
                foreach(var p in lip)
                    vertices.Add(new Vector3(p.X,top+(p.Y-top)*(1-t)*(1-t),-s));
                Strip(row-n,row,n);
            }
            int baseRow=vertices.Count;
            foreach(float u in xs)vertices.Add(new Vector3(u,floor,-toe));
            Strip(baseRow-n,baseRow,n);
            var columns=new List<float>{west};
            columns.AddRange(xs);
            columns.Add(seam);columns.Add(east);
            int first=vertices.Count;
            foreach(float s in new[]{throat,south})
                foreach(float u in columns)vertices.Add(new Vector3(u,floor,-s));
            Strip(baseRow,first+1,n);
            Strip(first,first+columns.Count,columns.Count);
            return new BoltwoodContact(vertices.ToArray(),triangles.ToArray(),n,baseRow-n,toe);
        }

        internal readonly Vector3[] Vertices;
        internal readonly int[] Indices;
        internal readonly float Left,Right,North,Toe;
        internal readonly int LipCount;
        readonly int apronEnd;
        BoltwoodContact(Vector3[] vertices,int[] indices,int count,int last,float toe){
            apronEnd=last;
            Vertices=vertices;Indices=indices;LipCount=count;Toe=toe;
            Left=vertices[0].X;Right=vertices[count-1].X;North=-vertices[0].Z;
        }

        // Pass this value as the upper argument to #134 while on the apron.
        internal float Approach(float x,float south,float original){
            if(!(x>=Left&&x<=Right&&south>=North&&south<=-Vertices[apronEnd].Z))return original;
            int i=0;
            while(i+1<LipCount-1&&Vertices[i+1].X<x)i++;
            while(i+LipCount<apronEnd&&-Vertices[i+LipCount].Z<south)i+=LipCount;
            var a=Vertices[i];var b=Vertices[i+1];
            var c=Vertices[i+LipCount];var d=Vertices[i+LipCount+1];
            float u=(x-a.X)/(b.X-a.X),t=(south+a.Z)/(a.Z-c.Z);
            return u+t<=1?b.Y*u+c.Y*t+a.Y*(1-u-t):b.Y*(1-t)+c.Y*(1-u)+d.Y*(u+t-1);
        }

        // Position-only scratch clipper. Apply to the upper surface only. The first
        // LipCount vertices are shared by contact, paving and the replacement apron.
        internal void RetainUpper(Vector3 a,Vector3 b,Vector3 c,List<Vector3> output){
            if(Math.Max(a.X,Math.Max(b.X,c.X))<Left||Math.Min(a.X,Math.Min(b.X,c.X))>Right||
               Math.Max(a.Z,Math.Max(b.Z,c.Z))< -Toe||Math.Min(a.Z,Math.Min(b.Z,c.Z))> -North){
                output.Add(a);output.Add(b);output.Add(c);return;
            }
            var poly=new List<Vector3>(8){a,b,c};
            var remain=new List<Vector3>(8);
            var outside=new List<Vector3>(8);
            float Distance(Vector3 p,int side)=>side switch {
                0=>p.X-Left,1=>Right-p.X,2=>-North-p.Z,_=>p.Z+Toe
            };
            Vector3 Weld(Vector3 p){
                if(p.Z!=-North||p.X<Left||p.X>Right)return p;
                for(int j=0;j<LipCount;j++)if(Vertices[j].X==p.X)return Vertices[j];
                p.Y=Approach(p.X,North,p.Y);
                return p;
            }
            for(int side=0;side<4&&poly.Count>=3;side++){
                remain.Clear();outside.Clear();
                var p=poly[poly.Count-1];
                foreach(var q in poly){
                    float d=Distance(p,side),e=Distance(q,side);
                    if(d*e<0){
                        // Always interpolate from the same side of a shared edge.
                        var cut=d>0?Vector3.Lerp(p,q,d/(d-e)):Vector3.Lerp(q,p,e/(e-d));
                        if(side<2)cut.X=side==0?Left:Right;
                        else cut.Z=side==2?-North:-Toe;
                        if(p.Z==q.Z)cut.Z=p.Z;
                        if(p.X==q.X)cut.X=p.X;
                        outside.Add(cut);remain.Add(cut);
                    }
                    if(e>=0)remain.Add(q);
                    if(e<=0)outside.Add(q);
                    p=q;
                }
                for(int j=2;j<outside.Count;j++){
                    output.Add(Weld(outside[0]));output.Add(Weld(outside[j-1]));output.Add(Weld(outside[j]));
                }
                (poly,remain)=(remain,poly);
            }
        }
    }
}
