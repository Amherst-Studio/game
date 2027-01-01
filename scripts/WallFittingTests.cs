// Standalone check of the production fitting geometry, linked against
// UnityEngine.CoreModule. Coordinates and envelopes come from the wall audit.
using System;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        sealed partial class LaneMesh {
            const int iron=0x373835, dark=0x222522, steel=0x84877e;
            sealed class Site {
                internal readonly Vector2 p;
                internal readonly Vector3 normal;
                internal readonly float half,depth,low,high,ground;
                internal int faces,fronts,reads;
                internal Site(float x,float s,float nx,float ns,float w,float d,float bottom,float top,float height){
                    p=new Vector2(x,s);
                    normal=new Vector3(nx,0,-ns);
                    half=w*.5f;depth=d;low=bottom;high=top;ground=height;
                }
            }
            sealed class Survey {
                internal readonly Site[] sites={
                    new(-275.113678f,1351.777979f,-.013639f,-.999907f,.24f,.09f,1.22f,1.78f,-5.5593f),
                    new(-550.416786f,1348.372141f,.197845f,.980233f,.19f,.13f,2.25f,2.62f,2.9197f),
                    new(-551.935778f,1348.679482f,.197845f,.980233f,.24f,.09f,1.22f,1.78f,2.9654f),
                    new(-539.570388f,1316.064824f,.981109f,-.193458f,.19f,.13f,2.25f,2.62f,.2964f),
                    new(-612.016585f,1368.61703f,-.977391f,.211441f,.19f,.13f,2.25f,2.62f,3.5452f),
                    new(-581.353943f,1746.189851f,.218711f,.97579f,.16f,.076f,1.05f,2.36f,-2.5872f),
                    new(-171.267831f,1316.56733f,-.408846f,-.912603f,.16f,.076f,1.05f,2.36f,-1.5857f)
                };
                internal Site active;
                internal Vector2Int key;
                internal float Height(Vector2 p){
                    foreach(var site in sites)if((site.p-p).sqrMagnitude<.000001f){
                        if(++site.reads!=1)throw new Exception("Duplicate fitting");
                        if(p.x<key.x*144-37||p.x>(key.x+1)*144||p.y<key.y*144||p.y>(key.y+1)*144)
                            throw new Exception("Outside resident court range");
                        active=site;
                        return site.ground;
                    }
                    throw new Exception("Unverified wall");
                }
            }
            readonly Survey data=new Survey();
            void Corner(Vector3 v){
                var s=data.active;
                var delta=v-new Vector3(s.p.x,s.ground,-s.p.y);
                float side=delta.x*s.normal.z-delta.z*s.normal.x;
                float outwards=Vector3.Dot(s.normal,delta);
                if(!(Math.Abs(side)<=s.half+.0003f&&outwards>=-.008f&&outwards<=s.depth+.0003f&&
                     delta.y>=s.low-.0003f&&delta.y<=s.high+.0003f))
                    throw new Exception("Fitting exceeds verified envelope");
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int colour){
                Corner(a);Corner(b);Corner(c);Corner(d);
                var first=Vector3.Cross(b-a,c-a);
                var second=Vector3.Cross(c-a,d-a);
                if(!(first.sqrMagnitude>1e-10f&&second.sqrMagnitude>1e-10f&&Vector3.Dot(first,second)>0))
                    throw new Exception("Degenerate or inverted triangle");
                foreach(var normal in new[]{first.normalized,second.normalized}){
                    float facing=Vector3.Dot(data.active.normal,normal);
                    if(facing<-.035f)throw new Exception("Reversed fitting face");
                    if(facing>.95f)data.active.fronts++;
                    data.active.faces++;
                }
                if(colour<0||colour>0xffffff)throw new Exception("Palette");
            }
            internal void Check(){
                for(int i=-5;i<=-2;i++)for(int j=9;j<=12;j++){
                    int before=0;
                    foreach(var s in data.sites)before+=s.reads;
                    WallFittings(data.key=new Vector2Int(i,j));
                    int count=0;
                    foreach(var s in data.sites)count+=s.reads;
                    int expected=i==-4&&j==9?4:i==-2&&j==9?2:i==-4&&j==12?1:0;
                    if(count-before!=expected)throw new Exception("Generated in wrong court");
                }
                int total=0;
                foreach(var s in data.sites){
                    if(s.reads!=1||s.fronts<8||s.faces>100)throw new Exception("Fitting missing or over budget");
                    total+=s.faces;
                }
                Console.WriteLine($"7 wall fits, 3 existing meshes, {total} triangles");
            }
        }
        static void Main()=>new LaneMesh().Check();
    }
}
