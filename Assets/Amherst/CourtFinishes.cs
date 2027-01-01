using UnityEngine;

namespace Amherst {
    internal static partial class BackLane {
        // Share locations between mesh dispatch and projector suppression.
        // Preserve the existing yard lid. The three road covers use the
        // shipped 84 cm diameter and map angles (radians from east).
        internal static readonly (Vector2 p,float radius,float angle)[] covers={
            (new Vector2(-457.8f,1548),.35f,0),
            (new Vector2(-333.112f,1381.889f),.42f,0),
            (new Vector2(-406.743f,1350.916f),.42f,4.701917f),
            (new Vector2(-492.904f,1574.336f),.42f,-.0174533f)
        };
        internal static readonly Vector2 southInlet=new Vector2(-428.4f,1711.3f);
        internal static readonly Vector2 northInlet=new Vector2(-427.4f,1683);
        internal static bool CastInMesh(int tile,Vector2 p){
            const float cm2=.0001f;
            if(tile==27){
                foreach(var cover in covers)if((p-cover.p).sqrMagnitude<cm2)return true;
                return false;
            }
            return tile==26&&((p-southInlet).sqrMagnitude<cm2||(p-northInlet).sqrMagnitude<cm2);
        }
    }

    public sealed partial class Neighborhood {
        // The downtown kit's drain and manhole, fitted to the existing court
        // marks. Use the lane palette and terrain at each corner. No collider.
        sealed partial class LaneMesh {
            void Casting(Vector2 p,Vector2 u,Vector2 v,float lift,int colour){
                Quad(data.World(p-u-v,lift),data.World(p+u-v,lift),
                     data.World(p+u+v,lift),data.World(p-u+v,lift),colour);
            }

            // One quadrant per quad. Offsets form a small octagon.
            void Fastener(Vector2 p,float h){
                Vector3 Rim(int i){
                    float a=i*Mathf.PI*.25f;
                    return data.World(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.018f,h);
                }
                var centre=data.World(p,h+.002f);
                for(int i=0;i<8;i+=2)
                    Quad(centre,Rim(i),Rim(i+1),Rim(i+2),0x928675);
            }

            void Inlet(float x,float s){
                var p=new Vector2(x,s);
                var u=Vector2.right;
                var v=Vector2.up;
                // Keep the existing 72 by 54 cm grate flush with the apron.
                // The cross brace and fixings sit above the ribs.
                int frame=Valley.Hash01(x,s,149)>.5f?0x554c42:0x484842;
                Casting(p,u*.30f,v*.22f,.007f,0x181817);
                for(int side=-1;side<=1;side+=2){
                    var edge=p+u*(side*.33f);
                    Casting(edge,u*.03f,v*.27f,.014f,frame);
                    Casting(p+v*(side*.245f),u*.3f,v*.025f,.014f,frame);
                    Fastener(edge,.016f);
                }
                for(int i=0;i<8;i++){
                    var a=p+u*((i-3.5f)*.075f);
                    Casting(a,u*.017f,v*.22f,.013f,0x605c53);
                    Casting(a-u*.013f,u*.004f,v*.22f,.015f,0x726958);
                }
                Casting(p,u*.30f,v*.019f,.018f,frame);
            }

            void InspectionCovers(Vector2Int key){
                foreach(var cover in BackLane.covers)
                    if(WorldData.Cell(cover.p)==key)InspectionCover(cover.p,cover.radius,cover.angle);
            }

            void InspectionCover(Vector2 p,float radius,float angle){
                float scale=radius/.35f;
                Vector3 Rim(int i,float radius,float height){
                    float a=angle+(i%24)*Mathf.PI/12;
                    return data.World(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(radius*scale),height);
                }
                // Cast lip, narrow seat shadow, then the face of the lid.
                for(int i=0;i<24;i++){
                    Quad(Rim(i,.35f,.013f),Rim(i+1,.35f,.013f),
                         Rim(i+1,.306f,.015f),Rim(i,.306f,.015f),0x574f47);
                    Quad(Rim(i,.306f,.015f),Rim(i+1,.306f,.015f),
                         Rim(i+1,.292f,.01f),Rim(i,.292f,.01f),dark);
                }
                var centre=data.World(p,.01f);
                for(int i=0;i<24;i+=2)
                    Quad(centre,Rim(i,.292f,.01f),Rim(i+1,.292f,.01f),Rim(i+2,.292f,.01f),0x45443f);
                for(int k=0;k<2;k++){
                    int count=k==0?8:16;
                    for(int i=0;i<count;i++){
                        float a=angle+(i+.5f)*2*Mathf.PI/count;
                        var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                        var v=new Vector2(-u.y,u.x);
                        Casting(p+u*((k==0?.1f:.226f)*scale),u*.017f,v*.023f,.016f,0x676157);
                    }
                }
                var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var across=new Vector2(-axis.y,axis.x);
                for(int side=-1;side<=1;side+=2){
                    var pocket=p+axis*(side*.157f*scale);
                    Casting(pocket,axis*.019f,across*.039f,.016f,0x7c705e);
                    Casting(pocket,axis*.011f,across*.032f,.018f,0x1d1c1c);
                }
            }
        }
    }
}
