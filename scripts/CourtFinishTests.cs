// Compile outside Assets with CourtFinishes.cs and UnityEngine.CoreModule.
// Exercise the actual terrain-following quads on graded ground.
using System;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        sealed partial class LaneMesh {
            const int dark=0x222522;
            sealed class Ground {
                public Vector3 World(Vector2 p,float h)=>new Vector3(p.x,p.x*.0625f-p.y*.03125f+h,-p.y);
            }
            readonly Ground data=new Ground();
            Vector2 centrePoint;
            int faces;
            bool round;
            // Independent expected centres and radii. Count faces per cover
            // to catch missing or repeated construction on either active tile.
            readonly Vector2[] expected={
                new Vector2(-457.8f,1548),new Vector2(-333.112f,1381.889f),
                new Vector2(-406.743f,1350.916f),new Vector2(-492.904f,1574.336f)
            };
            readonly int[] counts=new int[4];
            readonly float[] outer=new float[4];
            float Radius(int i)=>i==0?.35f:.42f;
            void Corner(Vector3 a){
                var offset=new Vector2(a.x,-a.z)-centrePoint;
                float h=a.y-a.x*.0625f-a.z*.03125f;
                if(!(h>.006f&&h<.019f))throw new Exception("Casting outside surface band");
                if(round){
                    for(int i=0;i<expected.Length;i++){
                        float r=(offset-expected[i]).magnitude;
                        if(r>Radius(i)+.0002f)continue;
                        outer[i]=Math.Max(outer[i],r);
                        counts[i]++;
                        return;
                    }
                    throw new Exception("Outside cover footprint");
                }
                if(Math.Abs(offset.x)>.3602f||Math.Abs(offset.y)>.2702f)
                    throw new Exception("Outside inlet footprint");
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int colour){
                float Face(Vector3 v,Vector3 w)=>v.z*w.x-v.x*w.z;
                Corner(a);Corner(b);Corner(c);Corner(d);
                if(!(Face(b-a,c-a)>1e-6f&&Face(c-a,d-a)>1e-6f))
                    throw new Exception("Degenerate or inverted face");
                if(colour<0||colour>0xffffff)throw new Exception("Invalid palette value");
                faces+=2;
            }
            internal void TestInlet(Vector2 p){
                centrePoint=p;faces=0;round=false;
                Inlet(p.x,p.y);
                if(faces==0||faces>64)throw new Exception("Inlet budget");
                Console.WriteLine($"Inlet {faces} triangles");
            }
            internal void TestCovers(){
                centrePoint=Vector2.zero;round=true;
                for(int x=-5;x<=-2;x++)for(int y=9;y<=12;y++){
                    var key=new Vector2Int(x,y);
                    Array.Clear(counts,0,counts.Length);
                    InspectionCovers(key);
                    for(int i=0;i<expected.Length;i++){
                        var p=expected[i];
                        bool here=WorldData.Cell(p)==key;
                        if(!here&&counts[i]!=0)throw new Exception("Wrong tile");
                        if(!here)continue;
                        if(counts[i]==0||counts[i]>360||Math.Abs(outer[i]-Radius(i))>.0002f)
                            throw new Exception("Cover dispatch, budget or radius");
                        if(!BackLane.CastInMesh(27,p)||BackLane.CastInMesh(26,p)||
                           BackLane.CastInMesh(27,p+Vector2.right*.02f)||BackLane.CastInMesh(32,p))
                            throw new Exception("Cover decal exclusion");
                        Console.WriteLine($"Cover {i}, {counts[i]/2} triangles");
                    }
                }
            }
        }
        static void Main(){
            if(!BackLane.CastInMesh(26,BackLane.northInlet)||
               !BackLane.CastInMesh(26,BackLane.southInlet)||
               BackLane.CastInMesh(27,BackLane.southInlet)||
               BackLane.CastInMesh(26,BackLane.northInlet+Vector2.right*.02f))
                throw new Exception("Decal exclusion");
            var m=new LaneMesh();
            m.TestInlet(new Vector2(-590.2f,1471.4f));
            m.TestInlet(new Vector2(-192.6f,1732.5f));
            m.TestCovers();
        }
    }
    static class WorldData {
        public static Vector2Int Cell(Vector2 p)=>Vector2Int.FloorToInt(p/144);
    }
    static class Valley {
        public static float Hash01(float x,float s,int seed)=>x< -300?0f:1f;
    }
}
