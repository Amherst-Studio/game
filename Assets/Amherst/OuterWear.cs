using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Short, flush details only. Anchors are east, south and radians
        // from east. Survey footprints, MassGIS 2025 imagery and the
        // streamed ground pages constrain the positions. Wear is inferred.
        enum Finish { Apron,Lane,Gravel }
        readonly struct WearMark {
            internal readonly Vector2 point;
            internal readonly float angle;
            internal readonly Finish finish;
            internal WearMark(Vector2 p,float a,Finish f){point=p;angle=a;finish=f;}
        }
        static readonly Dictionary<Vector2Int,List<WearMark>> outerMarks=IndexMarks();
        static Dictionary<Vector2Int,List<WearMark>> IndexMarks(){
            var map=new Dictionary<Vector2Int,List<WearMark>>();
            void Add(float east,float south,float angle,Finish kind){
                var p=new Vector2(east,south);
                var key=WorldData.Cell(p);
                if(!map.TryGetValue(key,out var marks))map[key]=marks=new List<WearMark>();
                marks.Add(new WearMark(p,angle,kind));
            }
            Add(-1478.45f,-2789.80f,2.8223f,Finish.Gravel);
            Add(-1194.37f,-3854.08f,-3.0937f,Finish.Apron);
            Add(-982.30f,-2271.63f,-1.7079f,Finish.Gravel);
            Add(-236.89f,-1952.82f,-2.0234f,Finish.Apron);
            Add(455.23f,-3376.20f,2.7862f,Finish.Apron);
            Add(537.74f,-2434.79f,2.5936f,Finish.Apron);
            Add(1899.82f,-3172.91f,1.7735f,Finish.Apron);
            Add(-47.65f,-1407.25f,-0.0769f,Finish.Apron);
            Add(715.37f,-1797.68f,-2.9656f,Finish.Apron);
            Add(922.83f,-2065.74f,-0.3445f,Finish.Gravel);
            Add(-1082.91f,982.03f,1.2230f,Finish.Apron);
            Add(-805.15f,1406.59f,2.8630f,Finish.Apron);
            Add(-180.40f,963.66f,0.2742f,Finish.Apron);
            Add(-725.04f,1453.90f,2.8426f,Finish.Apron);
            Add(54.63f,562.18f,1.7321f,Finish.Apron);
            Add(62.55f,728.83f,-1.6457f,Finish.Apron);
            Add(447.47f,1687.31f,1.6470f,Finish.Apron);
            Add(834.94f,349.72f,-1.2265f,Finish.Apron);
            Add(1386.15f,1467.39f,1.7308f,Finish.Apron);
            Add(2499.45f,1660.87f,2.1919f,Finish.Apron);
            Add(-1247.14f,1936.43f,0.1635f,Finish.Apron);
            Add(-1257.54f,2452.68f,0.9504f,Finish.Gravel);
            Add(-1126.12f,4257.83f,-1.5579f,Finish.Apron);
            Add(-586.29f,1904.83f,-0.2385f,Finish.Apron);
            Add(-583.46f,2543.23f,-2.0759f,Finish.Apron);
            Add(-477.38f,3737.52f,0.0216f,Finish.Apron);
            Add(1016.75f,2576.79f,0.1670f,Finish.Apron);
            Add(899.66f,3360.82f,1.6291f,Finish.Gravel);
            Add(2183.88f,4333.96f,1.8312f,Finish.Apron);
            Add(2872.14f,2910.45f,1.5273f,Finish.Gravel);
            Add(-1232.29f,5725.25f,1.4856f,Finish.Apron);
            Add(-436.06f,4905.05f,0.0932f,Finish.Apron);
            Add(-103.56f,5569.71f,2.9661f,Finish.Apron);
            Add(-796.54f,5917.59f,1.5512f,Finish.Gravel);
            Add(-771.82f,7483.28f,-1.5174f,Finish.Apron);
            Add(-1695.27f,8300.18f,2.9715f,Finish.Apron);
            Add(255.88f,4718.62f,1.7197f,Finish.Gravel);
            Add(2808.56f,4454.92f,-1.5090f,Finish.Apron);
            Add(3186.35f,4562.77f,-2.7198f,Finish.Apron);
            Add(323.83f,6452.33f,1.7182f,Finish.Gravel);
            Add(801.12f,7293.71f,-1.4946f,Finish.Apron);
            Add(1596.49f,8122.46f,0.1358f,Finish.Gravel);
            Add(3325.40f,8288.96f,0.0371f,Finish.Apron);
            Add(-1433.70f,-2296.02f,1.1867f,Finish.Gravel);
            Add(-801.92f,-3037.72f,3.0255f,Finish.Lane);
            Add(-498.68f,-2372.30f,-0.6479f,Finish.Lane);
            Add(-1285.01f,-2000.16f,2.9667f,Finish.Apron);
            Add(-1110.77f,-1920.07f,2.7184f,Finish.Gravel);
            Add(-1085.65f,-974.91f,2.9166f,Finish.Lane);
            Add(556.90f,-2681.69f,0.3007f,Finish.Gravel);
            Add(829.41f,-2885.82f,-0.6388f,Finish.Apron);
            Add(189.06f,-876.85f,0.0286f,Finish.Gravel);
            Add(590.12f,-1848.22f,-0.6832f,Finish.Lane);
            Add(1395.97f,-1104.58f,-0.0550f,Finish.Gravel);
            Add(-824.44f,1216.05f,-0.2310f,Finish.Apron);
            Add(-241.94f,311.57f,2.7750f,Finish.Lane);
            Add(-679.74f,799.61f,-1.9608f,Finish.Lane);
            Add(-775.97f,1477.24f,-1.7863f,Finish.Lane);
            Add(4.30f,653.72f,0.1572f,Finish.Lane);
            Add(260.54f,1301.12f,0.1209f,Finish.Lane);
            Add(299.71f,1507.59f,-1.4511f,Finish.Lane);
            Add(1040.93f,256.20f,0.0787f,Finish.Lane);
            Add(1097.69f,1506.91f,1.2731f,Finish.Apron);
            Add(1510.77f,-169.00f,3.0708f,Finish.Apron);
            Add(2109.93f,1509.08f,1.6069f,Finish.Lane);
            Add(-937.75f,2029.73f,1.2747f,Finish.Lane);
            Add(-962.97f,2657.11f,1.2808f,Finish.Apron);
            Add(-1541.03f,4189.36f,1.4904f,Finish.Gravel);
            Add(736.67f,1910.59f,1.6196f,Finish.Gravel);
            Add(-139.67f,2495.30f,-0.1015f,Finish.Lane);
            Add(684.10f,4340.12f,-1.4163f,Finish.Lane);
            Add(1109.65f,2298.52f,0.0464f,Finish.Lane);
            Add(1402.11f,3034.04f,0.3688f,Finish.Gravel);
            Add(2554.74f,2746.10f,-0.7716f,Finish.Apron);
            Add(-1619.97f,5656.39f,0.0178f,Finish.Lane);
            Add(-115.78f,5114.56f,-0.1055f,Finish.Lane);
            Add(-588.10f,5158.36f,0.0292f,Finish.Apron);
            Add(-1476.15f,5922.34f,-1.6600f,Finish.Lane);
            Add(-693.69f,6367.86f,-0.0273f,Finish.Lane);
            Add(-1771.31f,7741.25f,1.5009f,Finish.Apron);
            Add(142.58f,5429.96f,1.5317f,Finish.Lane);
            Add(2683.06f,4612.22f,0.7760f,Finish.Lane);
            Add(1033.36f,5856.91f,0.1503f,Finish.Gravel);
            Add(958.44f,7974.71f,-1.4371f,Finish.Gravel);
            Add(1528.85f,7763.04f,-0.0327f,Finish.Lane);
            Add(3244.75f,8271.58f,-0.2634f,Finish.Lane);
            return map;
        }

        sealed partial class LaneMesh {
            internal void Weather(WearMark mark,WorldData.Tile tile){
                var p=mark.point;
                var local=p-WorldData.Origin(tile.cell);
                if(!Groundwork.Owns(tile.ground,local,out int k)||tile.ground[k+1]>=128)return;
                bool gravel=mark.finish==Finish.Gravel;
                if(tile.ground[k+(gravel?2:0)]<128)return;
                Vector2 u=new Vector2(Mathf.Cos(mark.angle),Mathf.Sin(mark.angle));
                var v=new Vector2(-u.y,u.x);
                float Noise(int i)=>Valley.Hash01(p.x,p.y,647+i);
                if(gravel){
                    // Leave the underlying gravel texture visible. Scatter dark,
                    // tapered chips in the two wheel paths, fading at both ends.
                    for(int side=-1;side<=1;side+=2){
                        var start=p+v*(.76f*side);
                        for(int i=0;i<160;i++){
                            int seed=100+(side+1)*800+i*10;
                            float along=(Noise(seed)-.5f)*7;
                            if(Mathf.Abs(along)>2.4f+Noise(seed+1)*1.1f)continue;
                            float across=(Noise(seed+2)+Noise(seed+3)-1)*.15f;
                            var c=start+u*along+v*across;
                            var d=u*(.018f+.066f*Noise(seed+4));
                            var e=v*(.008f+.023f*Noise(seed+5));
                            float lift=.008f+.003f*Noise(seed+6);
                            int tint=Noise(seed+7)<.45f?0x756957:0x8b7d6e;
                            Quad(data.World(c-d-e*.25f,lift),data.World(c-e,lift),
                                data.World(c+d+e*.3f,lift),data.World(c+e-d*.24f,lift),tint);
                        }
                    }
                    return;
                }
                // Tar along an apron joint or the side of a utility repair.
                bool apron=mark.finish==Finish.Apron;
                Vector2 axis=apron?v:u,sideways=apron?u:v;
                float span=apron?1.12f:1.45f+Noise(2);
                Vector2 from=p-axis*span;
                for(int i=1;i<=12;i++){
                    Vector2 to=p+axis*(span*(i/6f-1))+sideways*(Noise(i+10)-.5f)*.16f;
                    if(Noise(i+26)>.12f)Line(from,to,.023f+.028f*Noise(i+42),dark,.013f,true);
                    if(i==5&&Noise(1)>.45f){
                        var fork=to+sideways*.3f+axis*.18f;
                        Line(to,fork,.028f,iron,.012f,true);
                        Line(fork,fork+sideways*(.15f+.25f*Noise(7)),.016f,iron,.012f,true);
                    }
                    from=to;
                }
                if(!apron&&Noise(3)>.44f){
                    var a=p-u*.62f-v*.36f;
                    Line(a,a+u*1.24f,.42f,0x393836,.010f);
                    Line(a+v*.23f,a+u*1.24f+v*.23f,.041f,dark,.012f,true);
                }
            }
        }
    }
}
