using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Main-thread work per arrival is one vertex upload, a shared topology
        // and a bounds assignment. Each reader owns its scratch between loans.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        internal struct StreetPoint {
            public Vector3 p,normal;
            public Vector4 tangent;
            public Vector2 uv;
        }
        static readonly VertexAttributeDescriptor[] groundLayout={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.Float32,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2)
        };
        bool checkGrid;
        int checkedGrids;
        // Weight the triangle's +U by the angle it subtends at the vertex.
        // A vertex beside a ditch can have different slopes on each of its
        // six incident triangles. Orthogonalize after combining all faces.
        static void AddCorner(ref StreetPoint corner, Vector3 a,Vector3 b,Vector3 east){
            float weight=Mathf.Acos(Mathf.Clamp(Vector3.Dot(a,b)/Mathf.Sqrt(a.sqrMagnitude*b.sqrMagnitude),-1,1));
            corner.tangent.x+=east.x*weight;corner.tangent.y+=east.y*weight;corner.tangent.z+=east.z*weight;
        }
        void PrepareGrid(ReadBuffers b){
            var src=b.terrain;var dst=b.grid;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            for(int i=0;i<src.Length;i++){
                var p=src[i];
                low=Mathf.Min(low,p.y);high=Mathf.Max(high,p.y);
                dst[i]=new StreetPoint{p=p,uv=gridUV[i]};
            }
            // The two triangles of a 3 m square share the NE-SW diagonal.
            // Sum unnormalized cross products, including the shorter boundary
            // fans. The projection is due east and south everywhere.
            for(int j=0;j<48;j++)for(int i=0;i<48;i++){
                int a=j*49+i,r=a+1,d=a+49,e=d+1;
                var n0=new Vector3(src[a].y-src[r].y,3,src[d].y-src[a].y);
                var n1=new Vector3(src[d].y-src[e].y,3,src[e].y-src[r].y);
                dst[a].normal+=n0;dst[e].normal+=n1;
                var both=n0+n1;
                dst[r].normal+=both;dst[d].normal+=both;
            }
            for(int i=0;i<src.Length;i++)dst[i].normal.Normalize();
            for(int j=0;j<48;j++)for(int i=0;i<48;i++){
                int a=j*49+i,r=a+1,d=a+49,e=d+1;
                var u=src[r]-src[a];var v=src[d]-src[a];var across=src[d]-src[r];
                var east=u.normalized;
                AddCorner(ref dst[a],u,v,east);
                AddCorner(ref dst[r],across,-u,east);
                AddCorner(ref dst[d],-v,-across,east);
                u=src[e]-src[d];v=src[e]-src[r];
                east=u.normalized;
                AddCorner(ref dst[d],-across,u,east);
                AddCorner(ref dst[r],v,across,east);
                AddCorner(ref dst[e],-u,-v,east);
            }
            for(int i=0;i<src.Length;i++){
                Vector3 east=dst[i].tangent;
                var n=dst[i].normal;
                dst[i].tangent=(east-n*Vector3.Dot(n,east)).normalized;dst[i].tangent.w=1;
            }
            var bounds=new Bounds();
            bounds.SetMinMax(new Vector3(src[0].x,low,src[src.Length-1].z),new Vector3(src[src.Length-1].x,high,src[0].z));
            b.gridBounds=bounds;
        }
        // Sum all six incident triangle normals rather than just the two
        // or three visible to this tile. Use the same diagonal as Height.
        // Both readers compute the same value, regardless of load order.
        internal void ShareBorderNormals(StreetPoint[] grid,Vector2 origin){
            void Edge(int i,int j){
                var p=origin+new Vector2(i*3,j*3);
                int k=j*49+i;
                if(Mathf.Abs(grid[k].p.y-Data.Height(p))>.001f)return; // lowered bridge bed
                float w=Data.Height(p+new Vector2(-3,0)),e=Data.Height(p+new Vector2(3,0));
                float n=Data.Height(p+new Vector2(0,-3)),s=Data.Height(p+new Vector2(0,3));
                float ne=Data.Height(p+new Vector2(3,-3)),sw=Data.Height(p+new Vector2(-3,3));
                grid[k].normal=new Vector3(2*(w-e)+n-s+sw-ne,18,2*(s-n)+e-w+sw-ne).normalized;
            }
            for(int i=0;i<=48;i++){Edge(i,0);Edge(i,48);}
            for(int j=1;j<48;j++){Edge(0,j);Edge(48,j);}
        }
        Mesh PublishGrid(ReadBuffers b,bool modified){
            if(modified){
                // Mill Street cuts the visible bed below a separate road
                // deck after the read. Its near-vertical faces require the
                // original tangent solver on the actual post-cut positions.
                var bed=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=b.terrain,uv=gridUV,triangles=gridIndices};
                bed.RecalculateNormals();bed.RecalculateTangents();bed.RecalculateBounds();
                if(checkGrid){
                    VerifyGrid(bed,b.terrain);
                    Debug.Log("AMHERST verified bridge bed after cut");
                }
                return bed;
            }
            const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
            var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            m.SetVertexBufferParams(b.grid.Length,groundLayout);
            m.SetVertexBufferData(b.grid,0,0,b.grid.Length,0,flags);
            m.SetTriangles(gridIndices,0,false);
            m.bounds=b.gridBounds;
            // Leave the terrain CPU-readable. Tyre contact may be requested
            // after this reader has already started a different street.
            if(checkGrid)VerifyGrid(m,b.terrain);
            return m;
        }
        void VerifyGrid(Mesh mesh,Vector3[] source){
            var original=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=source,uv=gridUV,triangles=gridIndices};
            original.RecalculateNormals();original.RecalculateTangents();original.RecalculateBounds();
            var p=mesh.vertices;var uv=mesh.uv;var tri=mesh.triangles;
            var n=mesh.normals;var t=mesh.tangents;
            var reference=original.normals;var expected=original.tangents;
            float nErr=0,tErr=0;
            if(!tri.AsSpan().SequenceEqual(gridIndices)||p.Length!=source.Length||
                (mesh.bounds.min-original.bounds.min).sqrMagnitude>.000001f||
                (mesh.bounds.max-original.bounds.max).sqrMagnitude>.000001f)
                throw new InvalidOperationException("Terrain bounds or topology changed");
            for(int i=0;i<p.Length;i++){
                if(!p[i].Equals(source[i])||!uv[i].Equals(gridUV[i])||t[i].w!=expected[i].w)
                    throw new InvalidOperationException("Terrain vertices or tangent sign changed");
                nErr=Mathf.Max(nErr,(n[i]-reference[i]).magnitude);
                tErr=Mathf.Max(tErr,(t[i]-expected[i]).magnitude);
            }
            Destroy(original);
            if(!(nErr<.00002f&&tErr<.00002f)){
                Application.Quit(1);
                throw new InvalidOperationException($"Terrain direction error {nErr} {tErr} at {source[0]}");
            }
            Debug.Log($"AMHERST street grid {++checkedGrids} {source[0]} normal={nErr:G5} tangent={tErr:G5}");
        }
    }
}
