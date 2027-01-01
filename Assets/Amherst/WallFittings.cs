using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        sealed partial class LaneMesh {
            // Surveyed wall planes, in east/south map metres. Small equipment
            // is inferred and fits closed strips of the near Fabric shells.
            // Group the two western pieces with the neighbouring court mesh
            // to keep the same renderer count. The ring extends three cells.
            internal void WallFittings(Vector2Int key){
                if(key.y==9&&key.x==-4){
                    new Mount(this,-550.41679f,1348.37214f,.197845f,.980233f).Lamp(0x42483f);
                    new Mount(this,-551.93578f,1348.67948f,.197845f,.980233f).Meter(0x707770);
                    new Mount(this,-539.57039f,1316.06482f,.981109f,-.193458f).Lamp(0x674d38);
                    new Mount(this,-612.01659f,1368.61703f,-.977391f,.211441f).Lamp(0x363e44);
                }
                if(key.y==9&&key.x==-2){
                    new Mount(this,-275.11368f,1351.77798f,-.013639f,-.999907f).Meter(0x536467);
                    new Mount(this,-171.26783f,1316.56733f,-.408846f,-.912603f).Conduit();
                }
                if(key.y==12&&key.x==-4)
                    new Mount(this,-581.35394f,1746.18985f,.218711f,.975790f).Conduit();
            }

            readonly struct Mount {
                readonly LaneMesh mesh;
                readonly Vector3 ground,right,normal;
                internal Mount(LaneMesh source,float x,float south,float eastward,float southward){
                    mesh=source;
                    ground=new Vector3(x,source.data.Height(new Vector2(x,south)),-south);
                    normal=new Vector3(eastward,0,-southward);
                    right=new Vector3(-southward,0,-eastward);
                }

                // Back against the wall or case. Omit the hidden rear face.
                void Plate(float x,float y,float width,float height,float back,float front,int paint){
                    var a=ground+right*(x-width*.5f)+Vector3.up*(y-height*.5f)+normal*front;
                    var b=a+right*width;
                    var c=b+Vector3.up*height;
                    var d=a+Vector3.up*height;
                    var inset=normal*(back-front);
                    mesh.Quad(a,b,c,d,paint);
                    mesh.Quad(a,a+inset,b+inset,b,paint);
                    mesh.Quad(b,b+inset,c+inset,c,paint);
                    mesh.Quad(c,c+inset,d+inset,d,paint);
                    mesh.Quad(d,d+inset,a+inset,a,paint);
                }

                // A shallow rolled rim with an octagonal inset. The lamp
                // uses the same housing stretched vertically, with dull glass.
                void Bezel(float y,float rx,float ry,float seat,float front,int frame,int face){
                    Vector3 centre=ground+Vector3.up*y;
                    Vector3 horizontal=right*rx,vertical=Vector3.up*ry,axis=normal;
                    Vector3 Point(int i,bool inner){
                        float angle=((i&7)+.5f)*Mathf.PI*.25f;
                        return centre+axis*(inner?front:seat)+(horizontal*Mathf.Cos(angle)+vertical*Mathf.Sin(angle))*(inner?.79f:1f);
                    }
                    for(int i=0;i<8;i++)
                        mesh.Quad(Point(i,false),Point(i+1,false),Point(i+1,true),Point(i,true),frame);
                    for(int i=1;i<=5;i+=2)
                        mesh.Quad(Point(0,true),Point(i,true),Point(i+1,true),Point(i+2,true),face);
                }

                // Stamped socket, separate access panel, sealed register.
                internal void Meter(int enamel){
                    Plate(0,1.49f,.226f,.52f,-.007f,.047f,enamel);
                    Plate(0,1.746f,.236f,.024f,.002f,.063f,steel);
                    Plate(0,1.355f,.196f,.19f,.045f,.057f,iron);
                    Plate(0,1.355f,.18f,.17f,.055f,.062f,enamel);
                    Plate(.067f,1.36f,.029f,.054f,.06f,.076f,steel);
                    Bezel(1.594f,.098f,.098f,.045f,.082f,dark,0xc3c3af);
                    Plate(0,1.611f,.092f,.025f,.081f,.087f,dark);
                    Plate(0,1.56f,.04f,.012f,.081f,.086f,0x936346);
                }

                // Guard rails land on the side of a compact bulkhead.
                // Opaque palette colours only. No light or glow.
                internal void Lamp(int enamel){
                    Plate(0,2.43f,.166f,.326f,-.007f,.042f,enamel);
                    Bezel(2.43f,.087f,.164f,.04f,.093f,iron,0xc6b796);
                    Plate(0,2.593f,.184f,.028f,.002f,.125f,enamel);
                    for(int i=-1;i<=1;i+=2){
                        float x=i*.071f;
                        Plate(x,2.43f,.015f,.239f,.04f,.101f,enamel);
                        Plate(0,2.43f+i*.053f,.155f,.018f,.098f,.112f,enamel);
                    }
                }

                internal void Conduit(){
                    Plate(0,1.705f,.034f,1.30f,-.006f,.031f,steel);
                    for(int i=0;i<2;i++)
                        Plate(0,1.24f+i*.944f,.101f,.035f,-.006f,.043f,iron);
                    Plate(0,1.72f,.149f,.273f,-.006f,.056f,iron);
                    Plate(0,1.72f,.133f,.252f,.055f,.064f,0x697577);
                    Plate(0,1.769f,.099f,.054f,.063f,.071f,0xb6b19b);
                    Plate(0,1.669f,.077f,.031f,.063f,.074f,0x664736);
                }
            }
        }
    }
}
