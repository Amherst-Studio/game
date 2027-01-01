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
            void Corner(Vector3 a){
                var offset=new Vector2(a.x,-a.z)-centrePoint;
                float h=a.y-a.x*.0625f-a.z*.03125f;
                if(!(h>.006f&&h<.019f))throw new Exception("Casting outside surface band");
                if(round?offset.magnitude>.3502f:Math.Abs(offset.x)>.3602f||Math.Abs(offset.y)>.2702f)
                    throw new Exception("Outside former footprint");
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int colour){
                float Face(Vector3 v,Vector3 w)=>v.z*w.x-v.x*w.z;
                Corner(a);Corner(b);Corner(c);Corner(d);
                if(!(Face(b-a,c-a)>1e-6f&&Face(c-a,d-a)>1e-6f))
                    throw new Exception("Degenerate or inverted face");
                if(colour<0||colour>0xffffff)throw new Exception("Invalid palette value");
                faces+=2;
            }
            internal void Test(Vector2 p,bool cover){
                centrePoint=p;faces=0;round=cover;
                if(cover)InspectionCover(p.x,p.y);else Inlet(p.x,p.y);
                if(faces==0||faces>(cover?180:64))throw new Exception("Face budget");
                Console.WriteLine($"{(cover?"Cover":"Inlet")} {faces} triangles");
            }
        }
        static void Main(){
            if(!BackLane.CastInMesh(27,BackLane.westLid)||
               !BackLane.CastInMesh(26,BackLane.northInlet)||
               !BackLane.CastInMesh(26,BackLane.southInlet)||
               BackLane.CastInMesh(27,BackLane.southInlet)||
               BackLane.CastInMesh(26,BackLane.northInlet+Vector2.right*.02f)||
               BackLane.CastInMesh(32,BackLane.westLid))
                throw new Exception("Decal exclusion");
            var m=new LaneMesh();
            m.Test(new Vector2(-590.2f,1471.4f),false);
            m.Test(new Vector2(-192.6f,1732.5f),false);
            m.Test(new Vector2(-457.8f,1548),true);
        }
    }
    static class Valley {
        public static float Hash01(float x,float s,int seed)=>x< -300?0f:1f;
    }
}
