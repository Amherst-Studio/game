using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Midpoints between the light stone edges in spring 2025 MassGIS
    // imagery. Coordinates are in the same local metres as the OSM junctions.
    internal static class Winsor
    {
        internal const int Road=1282;
        internal const float Edge=4.58f;
        internal static readonly Vector2 Circle=new Vector2(14413.5f,11535.45f);
        internal static readonly Vector2[] Line={
            new(13922.6f,12130.7f),new(13923.7f,12127.4f),new(13929.53f,12119.08f),
            new(13958.73f,12077.54f),new(13987.98f,12036.04f),new(14017.28f,11994.56f),
            new(14046.48f,11953.02f),new(14075.68f,11911.48f),new(14093.13f,11886.72f),
            new(14132.86f,11830.18f),new(14161.2f,11789.84f),new(14189.58f,11749.53f),
            new(14217.97f,11709.23f),new(14246.3f,11668.89f),new(14257.89f,11652.94f),
            new(14269.86f,11637.95f),new(14282.22f,11624.27f),new(14295.09f,11611.11f),
            new(14301.61f,11605.13f),new(14309.54f,11598.05f),new(14317.64f,11591.21f),
            new(14325.97f,11584.65f),new(14334.48f,11578.34f),new(14342.82f,11572.48f),
            new(14351.37f,11566.75f),new(14360.1f,11561.4f),new(14368.94f,11556.27f),
            new(14377.92f,11551.41f),new(14387.02f,11546.82f),new(14396.23f,11542.44f),
            new(14406,11539.2f)
        };
        // Preserve both junctions and every existing ID. Only add samples
        // between the five two-neighbour stations, before spatial indexing.
        internal static void Register(WorldData.Road road,JArray nodes){
            int[] keep={50778,50820,50862,50901,50939,50975,51010};
            int[] at={0,1,8,15,18,23,30};
            var ids=new int[Line.Length];
            if(road.name!="Winsor Dam Road"||road.points.Length!=keep.Length)
                throw new InvalidDataException("Review Winsor alignment");
            for(int i=0;i<keep.Length;i++){
                ids[at[i]]=keep[i];
                var q=nodes[keep[i]];
                if(Vector2.Distance(new Vector2((float)q[0],(float)q[1]),road.points[i])>.02f||
                   (i!=0&&i<keep.Length-1&&(q is not JArray row||row.Count!=4||
                     !((int)row[2]==keep[i-1]&&(int)row[3]==keep[i+1]||(int)row[3]==keep[i-1]&&(int)row[2]==keep[i+1]))))
                    throw new InvalidDataException("Review Winsor junctions");
            }
            for(int i=1;i<Line.Length-1;i++)if(ids[i]==0){ids[i]=nodes.Count;nodes.Add(new JArray());}
            for(int i=1;i<Line.Length-1;i++)nodes[ids[i]]=new JArray(Line[i].x,Line[i].y,ids[i-1],ids[i+1]);
            int finish=keep[keep.Length-1];
            for(int j=2;j<((JArray)nodes[finish]).Count;j++)
                if((int)nodes[finish][j]==keep[keep.Length-2])nodes[finish][j]=ids[ids.Length-2];
            road.points=Line;
            road.widths=new float[Line.Length];Array.Fill(road.widths,2*Edge);
        }
        internal static bool Near(Vector2 p)=>p.x>13894&&p.x<14440&&p.y>11506&&p.y<12156;
        internal static float Offset(Vector2 p,out int nearest,out float axis){
            nearest=0;axis=0;
            float best=float.PositiveInfinity;
            for(int i=1;i<Line.Length;i++){
                Vector2 a=Line[i-1],v=Line[i]-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);
                var d=p-(a+t*v);
                if(d.sqrMagnitude>=best)continue;
                best=d.sqrMagnitude;nearest=i;
                axis=v.x*d.y-v.y*d.x;
            }
            return Mathf.Sqrt(best);
        }
        internal static float Grade(int x,int z,float y){
            if(x<13905||x>14414||z<11517||z>12146)return y;
            float d=Offset(new Vector2(x,z),out _,out _);
            if(d>=13)return y;
            float level=70.95f-.16f*Mathf.SmoothStep(0,1,(x-14146)/245f);
            float blend=Mathf.SmoothStep(1,0,(d-6.6f)/6.4f)*Mathf.SmoothStep(0,1,(12130-z)/16f)*Mathf.SmoothStep(0,1,(14412-x)/14f);
            return Mathf.Lerp(y,level,blend);
        }
        internal static bool Barrier(Vector2 p,float r){
            if(!Near(p))return false;
            if((p-Circle).sqrMagnitude<Mathf.Pow(1.58f+r,2))return true;
            if(p.x<13933-r||p.x>14400+r)return false;
            float d=Offset(p,out _,out _);
            return Mathf.Abs(d-Edge)<.26f+r;
        }
    }

    public sealed partial class Neighborhood
    {
        readonly List<Mesh> wallParts=new();
        readonly Vector4[] crestVectors=new Vector4[32];
        void WallProfile(Vector2 origin){
            int n=0;
            if(origin.x>13744&&origin.x<14436&&origin.y>11364&&origin.y<12166){
                for(int i=1;i<Winsor.Line.Length;i++){
                    Vector2 a=Winsor.Line[i-1]-origin,b=Winsor.Line[i]-origin;
                    if(Mathf.Max(a.x,b.x)<-54||Mathf.Min(a.x,b.x)>198||Mathf.Max(a.y,b.y)<-54||Mathf.Min(a.y,b.y)>198)continue;
                    crestVectors[n++]=new Vector4(a.x,a.y,b.x-a.x,b.y-a.y);
                }
                if(n>0)groundMix.SetVectorArray("_WallAxis",crestVectors);
            }
            groundMix.SetInt("_WallCount",n);
        }
        // A course of large dressed stone with separately chamfered coping
        // and dark expansion joints. Break the mesh into culled lengths.
        void BuildCrest(){
            var random=new System.Random(1622);
            float R()=>(float)random.NextDouble();
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            void Put(string name,Material m){
                if(v.Count==0)return;
                var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=v.ToArray(),uv=uv.ToArray(),triangles=tris.ToArray()};
                mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
                wallParts.Add(mesh);
                var go=Make(transform,name,mesh,m);
                go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.On;
                v.Clear();uv.Clear();tris.Clear();
            }
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u,float t,float du,float dt){
                int k=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                uv.Add(new Vector2(u,t));uv.Add(new Vector2(u+du,t));uv.Add(new Vector2(u+du,t+dt));uv.Add(new Vector2(u,t+dt));
                tris.Add(k);tris.Add(k+2);tris.Add(k+1);tris.Add(k+2);tris.Add(k);tris.Add(k+3);
            }
            // uv patches taken from the existing original mineral atlas
            void Course(Vector3 a,Vector3 b,Vector3 left,Vector3 right,float lo,float hi,float width,float bevel,int swatch){
                var up=Vector3.up;
                var lower=a+up*lo;var end=b+up*lo;
                var high=a+up*(hi-bevel);var top=b+up*(hi-bevel);
                // Unity samples from the bottom of the atlas. Row one
                // contains the unmarked mineral swatches.
                float u=swatch%4*.25f+.02f+R()*.034f,t=.27f+R()*.08f;
                float w=.171f,h=Mathf.Min(.125f,(hi-lo)*.13f);
                Vector3 p=high+up*bevel,q=top+up*bevel;
                // left points to the traveler's right in the Unity x,z plane.
                var A=left*width;var B=right*width;var C=left*(width-bevel);var D=right*(width-bevel);
                Face(lower+A,end+B,top+B,high+A,u,t,w,h);
                Face(end-B,lower-A,high-A,top-B,u,t,w,h);
                Face(high+A,top+B,q+D,p+C,u,t,w,.01f);
                Face(top-B,high-A,p-C,q-D,u,t,w,.01f);
                Face(p+C,q+D,q-D,p-C,u,t,w,.057f);
                Face(lower-A,lower+A,high+A,high-A,u,t,.061f,h);
                Face(end+B,end-B,top-B,top+B,u,t,.061f,h);
            }
            Vector2 Side(int i){
                var d=(Winsor.Line[Math.Min(i+1,Winsor.Line.Length-1)]-Winsor.Line[Math.Max(i-1,0)]).normalized;
                return new Vector2(-d.y,d.x);
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=3;j<Winsor.Line.Length;j++){
                    var a=Winsor.Line[j-1];var b=Winsor.Line[j];
                    Vector2 m=Side(j-1),n=Side(j);
                    float start=j==3?.163f:0,end=j==Winsor.Line.Length-1?.37f:1;
                    var ca=Vector2.Lerp(a,b,start)+Vector2.Lerp(m,n,start)*side*Winsor.Edge;
                    var cb=Vector2.Lerp(a,b,end)+Vector2.Lerp(m,n,end)*side*Winsor.Edge;
                    float length=(cb-ca).magnitude;
                    int count=Mathf.Max(1,Mathf.RoundToInt(length/2.38f));
                    float high=side<0?.768f:.44f;
                    for(int i=0;i<count;i++){
                        float f=i/(float)count,g=(i+1f)/count;
                        Vector3 p=Data.World(Vector2.Lerp(ca,cb,f)),q=Data.World(Vector2.Lerp(ca,cb,g));
                        Vector3 tangent=(q-p).normalized;
                        // Rotate section corners continuously across curve knots.
                        Vector3 Axis(float t){
                            var s=Vector2.Lerp(m,n,Mathf.Lerp(start,end,t)).normalized;
                            return new Vector3(s.x,0,-s.y);
                        }
                        Vector3 f1=Axis(f),g1=Axis(g);
                        Course(p-tangent*.003f,q+tangent*.003f,f1,g1,-.48f,high-.151f,.223f,.008f,10);
                        Course(p+tangent*.008f,q-tangent*.008f,f1,g1,high-.155f,high,.267f,.023f,8+random.Next(4));
                    }
                    if(v.Count>960||j==Winsor.Line.Length-1)Put("Winsor Dam · stone parapet",northStone);
                }
            }
            for(int i=0;i<24;i++){
                Vector2 A=WorldData.Direction(i*Mathf.PI/12),B=WorldData.Direction((i+1)*Mathf.PI/12);
                var p=Data.World(Winsor.Circle+A*1.53f);var q=Data.World(Winsor.Circle+B*1.53f);
                Course(p,q,new Vector3(A.x,0,-A.y),new Vector3(B.x,0,-B.y),-.17f,.185f,.13f,.021f,8+i%4);
            }
            Put("Winsor Dam · turnaround curb",northStone);
        }
    }
}
