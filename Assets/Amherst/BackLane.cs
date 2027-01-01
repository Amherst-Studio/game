using System.Collections.Generic;
using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst {
    // East drive and service passage. MassGIS 2025 orthos and the September
    // 2025 library photo survey (plates 16, 24-26). The public road ends
    // at the sidewalk. Retain the original height grid and its collider.
    internal static partial class BackLane {
        internal static bool Tile(Vector2 origin)=>origin.x>=-720&&origin.x<=-288&&origin.y>=1296&&origin.y<=1728;

        // Append after decoding. Existing car IDs and all occupancy,
        // interaction, collision and streaming rules stay with Lots10.
        internal static void Parking(Lots10 lots,int[] count){
            void Bay(float x,float s,float yaw,int paint,byte occupancy){
                Vector2 p=new Vector2(x,s);
                var key=WorldData.Cell(p);
                if(!lots.cells.TryGetValue(key,out var list))lots.cells[key]=list=new List<int>();
                foreach(int i in list){
                    var existing=lots.records[i];
                    if(existing.kind==Lots10.Kind.Car&&(existing.p-p).sqrMagnitude<16)return;
                }
                int id=lots.records.Count;
                lots.records.Add(new Lots10.Rec{kind=Lots10.Kind.Car,p=p,a=yaw,c=paint,v=occupancy});
                list.Add(id);
                var tile=Lots10.At(p);
                if(!lots.tiles.TryGetValue(tile,out var contents))lots.tiles[tile]=contents=new List<int>();
                contents.Add(id);
                count[(int)Lots10.Kind.Car]++;
            }
            Bay(-453.95f,1543.65f,-.603f,3,32);
            Bay(-453.95f,1550.55f,-.603f,0,103);
            Bay(-453.25f,1485.7f,0,1,98);
            Bay(-433.8f,1486.45f,Mathf.PI,2,40);
            foreach(var car in courtCars)Bay(car.x,car.s,car.yaw,car.paint,car.roll);
        }

        // Supply signed distances to GroundCut so paint and tyre surfaces
        // agree. Keep the existing asphalt overlap, walk and street curb.
        internal static void Pave(float x,float s,ref float road,ref float slab){
            CourtSurface(x,s,ref road,ref slab);
            if(s<1482||s>1565||x< -466||x> -416)return;
            float Pad(float l,float t,float r,float b)=>Mathf.Min(
                Mathf.Min(x-l,r-x),Mathf.Min(s-t,b-s));
            float apron=Pad(-460.8f,1490,-455.9f,1563.5f);
            float parking=Pad(-457,1540.8f,-451.7f,1558.2f);
            float loading=Pad(-455.9f,1521.3f,-449.4f,1539.6f);
            float lane=Pad(-460,1515.7f,-418,1519.7f);
            float yard=Pad(-458,1499.7f,-452,1515.9f);
            // Stop before the public walk, leaving the rear shed and
            // garden edge intact. The forecourt does not open a new street.
            float court=Pad(-459.6f,1484.25f,-421.9f,1496.9f);
            float service=Mathf.Max(Mathf.Max(apron,parking),Mathf.Max(loading,lane));
            road=Mathf.Max(road,Mathf.Max(service,Mathf.Max(yard,court)));
            slab=Mathf.Max(slab,Mathf.Max(Pad(-453.55f,1531,-450.8f,1538.7f),Pad(-453.7f,1524,-449.8f,1528.8f)));
        }
    }

    internal sealed partial class KerbsideProps {
        // Reserve these positions before ordinary street and yard placement.
        // Shared imported models supply their own draw ranges and hit shapes.
        void BackLaneFurniture(){
            void Put(Kind kind,float x,float s){
                Vector2 p=new Vector2(x,s);
                if(WorldData.Cell(p)==key)Stand(kind,p,Vector2.left,true,0);
            }
            Put(Kind.Cabinet,-452.22f,1534.6f);
            Put(Kind.Bollard,-453.37f,1533.2f);
            Put(Kind.Bollard,-453.37f,1536);
            Put(Kind.BinBlue,-451.6f,1525.86f);
            Put(Kind.BinGrey,-451.6f,1526.85f);
            Put(Kind.Bollard,-426.45f,1514.97f);
            Put(Kind.Bollard,-424.65f,1514.97f);
            foreach(var f in BackLane.courtFixtures)Put(f.kind,f.x,f.s);
        }
    }

    public sealed partial class Neighborhood {
        // Positions of the back-of-house equipment follow the downtown
        // placement plan. Heights, finishes and worn paint are inferred.
        // Use the same dimensions for the pooled vehicle and walk contacts.
        readonly struct LaneItem {
            internal readonly Vector2 p;
            internal readonly float width,depth,height;
            internal readonly string type;
            internal LaneItem(string kind,float x,float s,float w,float d,float h){
                type=kind;p=new Vector2(x,s);width=w;depth=d;height=h;
            }
        }
        static readonly LaneItem[] laneItems={
            new LaneItem("rail",-463.55f,1546.4f,.055f,7.4f,.92f),
            new LaneItem("permit",-451.95f,1556.1f,.068f,.068f,2.05f),
            new LaneItem("meter",-425.55f,1514.57f,1.24f,.33f,2.34f)
        };
        void LaneContacts(Solid8World w,Vector2Int cell,Solid8World.CellShapes into){
            if(!BackLane.Tile(WorldData.Origin(cell)))return;
            foreach(var item in laneItems){
                if(WorldData.Cell(item.p)!=cell)continue;
                float y=Data.Height(item.p);
                Solid8Rect(w,into,Solid8Source.Prop,item.p,Vector2.right,item.width*.5f,item.depth*.5f,y-.15f,y+item.height,.2f);
            }
        }

        // One mesh per resident tile. All hardware, plates and linework use
        // the existing point-sampled colour atlas and the town Lit material.
        sealed partial class LaneMesh {
            readonly WorldData data;
            readonly List<Vector3> points=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> faces=new List<int>();
            const int iron=0x373835, dark=0x222522, steel=0x84877e, brass=0xc69c51, chalk=0xbab7a6;
            internal LaneMesh(WorldData source){data=source;}
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int rgb){
                int k=points.Count;
                int n=((rgb>>19)&31)|(((rgb>>11)&31)<<5)|(((rgb>>3)&31)<<10);
                Vector2 sample=new Vector2(((n&255)+.5f)/256,((n>>8)+.5f)/128);
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                for(int i=0;i<4;i++)uv.Add(sample);
                faces.Add(k);faces.Add(k+1);faces.Add(k+2);
                faces.Add(k);faces.Add(k+2);faces.Add(k+3);
            }
            void Box(float x,float s,float y,float w,float d,float h,int rgb){
                Vector3 a=new Vector3(x-w/2,y,-s+d/2),b=a+Vector3.right*w,c=b+Vector3.back*d,e=a+Vector3.back*d,u=Vector3.up*h;
                Quad(a+u,b+u,c+u,e+u,rgb);Quad(e,c,b,a,rgb);
                Quad(a,b,b+u,a+u,rgb);Quad(b,c,c+u,b+u,rgb);
                Quad(c,e,e+u,c+u,rgb);Quad(e,a,a+u,e+u,rgb);
            }
            Vector3 At(float x,float s,float h)=>data.World(new Vector2(x,s),h);
            // Narrow ribbons sample the survey every 22 cm. The long
            // direction runs from a to b, with a perpendicular half-width.
            void Line(Vector2 a,Vector2 b,float width,int color,float lift=.011f,bool worn=false){
                Vector2 v=b-a,r=new Vector2(-v.y,v.x).normalized*(width*.5f);
                int n=Mathf.CeilToInt(v.magnitude/.22f);
                for(int i=0;i<n;i++){
                    var p=a+v*(i/(float)n);var q=a+v*((i+1f)/n);
                    float t=Valley.Hash01(p.x,p.y,531);
                    if(worn&&t<.08f)continue;
                    var edge=worn?r*(.65f+t*.35f):r;
                    Quad(data.World(p-edge,lift),data.World(q-edge,lift),data.World(q+edge,lift),data.World(p+edge,lift),color);
                }
            }
            internal void Yard(){
                // Four angled bays leave the travel lane clear.
                for(int i=0;i<5;i++){
                    float s=1542.2f+i*3.45f;
                    Line(new Vector2(-455.95f,s+1.05f),new Vector2(-452.1f,s-1.6f),.095f,chalk,.013f,true);
                }
                Line(new Vector2(-455.9f,1539.4f),new Vector2(-455.9f,1521.5f),.088f,brass,.012f,true);
                for(int i=0;i<6;i++){
                    float s=1523.1f+i*1.24f;
                    Line(new Vector2(-455.9f,s),new Vector2(-453.72f,s-1.72f),.095f,brass,.013f,true);
                }
                for(int i=0;i<4;i++){
                    float s=1532+i*1.85f;
                    Line(new Vector2(-453.52f,s),new Vector2(-450.82f,s),.021f,iron);
                }
                // Silt streaks at the existing inlet and a flush inspection cover.
                for(int i=0;i<15;i++){
                    float v=Valley.Hash01(i,1535,121);
                    float x=-459.6f+(v-.5f)*.68f;
                    Line(new Vector2(x,1535.92f),new Vector2(x+.16f,1536.1f+v*2),.018f,0x534b41,.009f,true);
                }
                InspectionCover(BackLane.westLid.x,BackLane.westLid.y);
                // Edges on the small parking court north of the shops.
                for(int k=0;k<3;k++){
                    float s=1484.24f+k*2.92f;
                    Line(new Vector2(-455.94f,s),new Vector2(-450.72f,s),.086f,chalk,.014f,true);
                }
                for(int k=0;k<3;k++){
                    float s=1485.08f+k*2.77f;
                    Line(new Vector2(-436.5f,s),new Vector2(-431.25f,s),.09f,chalk,.014f,true);
                }
                ServiceDoor(-441.8f,1520.35f);
            }
            internal void Court(){
                for(int k=0;k<3;k++){
                    float x=-431.05f+3.04f*k;
                    Line(new Vector2(x,1484.63f),new Vector2(x+2.3f,1489.02f),.088f,chalk,.015f,true);
                }
                // Service apron by the east wall of the alley. Keep paint
                // only at the meter bank, well clear of the sidewalk.
                Line(new Vector2(-426.93f,1515.31f),new Vector2(-424.14f,1515.31f),.08f,brass,.012f,true);
            }
            void ServiceDoor(float x,float s){
                float y=data.Height(new Vector2(x,s));
                Box(x,s,y-.1f,1.23f,.59f,2.37f,iron);
                Box(x,s-.30f,y,1.095f,.026f,2.185f,dark);
                Box(x,s-.315f,y,1.05f,.03f,2.16f,0x475753);
                // Folded kick plate, exposed hinge barrels and a return pull.
                Box(x,s-.34f,y+.05f,.96f,.03f,.28f,steel);
                for(int i=0;i<3;i++)
                    Box(x-.528f,s-.323f,y+.19f+i*.82f,.034f,.053f,.123f,steel);
                Box(x+.39f,s-.34f,y+.825f,.10f,.023f,.34f,iron);
                for(int i=0;i<2;i++)
                    Box(x+.39f,s-.366f,y+.86f+i*.235f,.038f,.049f,.035f,steel);
                Box(x+.39f,s-.39f,y+.85f,.038f,.03f,.29f,0xb4b5aa);
                // Kitchen exhaust louvres angle out at the bottom. The north
                // face of the door points along positive Unity Z.
                Box(x,s-.339f,y+1.375f,.59f,.022f,.32f,dark);
                for(int i=0;i<5;i++){
                    var a=new Vector3(x-.27f,y+1.398f+i*.055f,-s+.382f);
                    var b=a+Vector3.right*.54f;
                    var lip=new Vector3(0,.04f,-.032f);
                    Quad(a,b,b+lip,a+lip,0x687771);
                }
                Box(x,s-.37f,y+2.29f,1.53f,.63f,.075f,0x373e3b);
                Box(x,s-.671f,y+2.25f,1.51f,.025f,.045f,0x606862);
                Box(x,s-.39f,y+2.215f,.45f,.13f,.08f,iron);
                Box(x,s-.407f,y+2.206f,.39f,.114f,.045f,0xe1d4ae);
                Box(x,s-.32f,y-.075f,1.26f,.29f,.12f,steel);
            }
            // The south-facing meter socket sits against the existing case.
            // Its rounded bezel and register stay inside the former dial box.
            void MeterDial(float x,float s,float y){
                Vector3 Rim(int i,float r,float offset){
                    float a=((i&7)+.5f)*Mathf.PI*.25f;
                    return new Vector3(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,-s-offset);
                }
                Vector3 Face(int i)=>Rim(i,.065f,.249f);
                for(int i=0;i<8;i++){
                    var a=Rim(i,.08f,.24f);var b=Rim(i+1,.08f,.24f);
                    Quad(a,b,Rim(i+1,.08f,.212f),Rim(i,.08f,.212f),iron);
                    Quad(Face(i),Face(i+1),b,a,steel);
                }
                for(int i=7;i>=3;i-=2)
                    Quad(Face(0),Face(i),Face(i-1),Face(i-2),0xd2d0b8);
                var left=new Vector3(x-.039f,y+.006f,-s-.254f);
                var right=left+Vector3.right*.078f;
                var top=Vector3.up*.022f;
                Quad(left,left+top,right+top,right,dark);
            }
            internal void Item(LaneItem item){
                float x=item.p.x,s=item.p.y,y=data.Height(item.p),w=item.width,d=item.depth,h=item.height;
                void Piece(float a,float b,float z,float sx,float sz,float sy,int paint)=>Box(x+a,s+b,y+z,sx,sz,sy,paint);
                switch(item.type){
                    case "rail":
                        for(int i=0;i<=5;i++){
                            float z=s-d*.5f+d*i/5;
                            Box(x,z,At(x,z,-.06f).y,w,w,h+.06f,iron);
                            if(i==5)continue;
                            float end=z+d/5;
                            foreach(float lift in new[]{.43f,.89f}){
                                var a=At(x,z,lift);var b=At(x,end,lift);
                                var r=Vector3.right*.024f;var u=Vector3.up*.045f;
                                Quad(a-r,b-r,b-r+u,a-r+u,iron);
                                Quad(b+r,a+r,a+r+u,b+r+u,iron);
                                Quad(a-r+u,a+r+u,b+r+u,b-r+u,iron);
                            }
                        }
                        break;
                    case "permit":
                        Piece(0,0,-.06f,w,d,h,steel);
                        Piece(0,0,1.47f,.04f,.4f,.58f,0x33594b);
                        Piece(-.023f,0,1.5f,.01f,.345f,.51f,chalk);
                        for(int j=0;j<4;j++)Piece(-.032f,0,1.62f+.087f*j,.01f,.24f,.03f,0x33594b);
                        break;
                    case "meter":
                        Piece(0,0,-.08f,w,.12f,h,steel);
                        for(int k=-1;k<=1;k++){
                            float offset=k*.38f;
                            Piece(offset,.09f,.8f,.31f,.25f,.68f,0x606866);
                            Piece(offset,.217f,.835f,.26f,.015f,.236f,0x4e5553);
                            Piece(offset+.096f,.23f,.935f,.035f,.021f,.06f,steel);
                            MeterDial(x+offset,s,y+1.24f);
                            Piece(offset,.1f,1.46f,.057f,.055f,.88f,iron);
                            Piece(offset,.1f,1.479f,.08f,.078f,.062f,steel);
                            Piece(offset,.087f,2.067f,.105f,.10f,.042f,steel);
                        }
                        break;
                }
            }
            internal Mesh Build(){
                var m=new Mesh{name="Back lane",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                m.SetVertices(points);m.SetUVs(0,uv);m.SetTriangles(faces,0);
                m.RecalculateNormals();m.RecalculateBounds();
                return m;
            }
        }
        void AttachBackLane(Block block){
            var key=block.tile.cell;
            if(Valley.Headless)return;
            bool central=BackLane.Tile(WorldData.Origin(key));
            if(!outerMarks.TryGetValue(key,out var marks)&&!central)return;
            var mesh=new LaneMesh(Data);
            if(marks!=null)foreach(var mark in marks)mesh.Weather(mark,block.tile);
            if(central&&key.y==10){
                if(key.x==-4)mesh.Yard();
                if(key.x==-3)mesh.Court();
            }
            if(central)mesh.ServiceMarks(key);
            foreach(var item in laneItems)if(WorldData.Cell(item.p)==key)mesh.Item(item);
            if(mesh.Empty)return;
            block.laneMesh=mesh.Build();
            Make(block.root.transform,"Back lane",block.laneMesh,walls);
        }
    }
}
