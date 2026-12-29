using UnityEngine;

// Factions28: where the two yards are, and their floor of packed gravel in the ground page. Both yards were meadow with
// waist-high grass. The page is written as a rally stage writes it (Rally21Track.cs), so the grass keeps off by itself.
// Data only: it runs on the tile workers.
namespace Amherst
{
    internal static class Factions28Page
    {
        // Map metres. The trespass rectangle is axis aligned; U and V turn the yard's things, V looks at the road.
        internal static readonly Vector2[] Centre={new Vector2(-2068,4548),new Vector2(-1960,-5312)},
            U={new Vector2(.848f,-.530f),new Vector2(.604f,-.797f)},
            V={new Vector2(.530f,.848f),new Vector2(-.797f,-.604f)};
        internal static readonly Vector2 Half=new Vector2(24,20);
        internal static Vector2 At(int yard,float a,float b)=>Centre[yard]+U[yard]*a+V[yard]*b;

        const float Drive=2.25f,DriveFrom=16,Corner=2.5f;
        // Metres along V to the middle of the road each drive ends on.
        static readonly float[] road={48.8f,49.25f};
        // Wheel lines to the van or bikes and round to the workshop. Each bend is in yard metres.
        static readonly Vector2[][] ruts={
            new[]{new Vector2(0,50),new Vector2(0,14),new Vector2(1.6f,1),new Vector2(.6f,-5.6f)},
            new[]{new Vector2(0,14),new Vector2(-5,4),new Vector2(-6.6f,-2),new Vector2(-4.8f,-6)},
            new[]{new Vector2(0,14),new Vector2(2,7),new Vector2(6,1),new Vector2(6.25f,-8)},
            new[]{new Vector2(0,50),new Vector2(0,19),new Vector2(-3,12),new Vector2(-3,8.6f)},
            new[]{new Vector2(0,19),new Vector2(3,12),new Vector2(3,8.6f)},
            new[]{new Vector2(0,14),new Vector2(0,5),new Vector2(4,0),new Vector2(6.25f,-4),new Vector2(6.25f,-8)},
        };

        internal static bool Touches(Vector2Int cell){
            Vector2 lo=WorldData.Origin(cell)-Vector2.one,hi=WorldData.Origin(cell)+Vector2.one*(WorldData.Size+1);
            for(int y=0;y<2;y++){
                Bounds(y,out var min,out var max);
                if(min.x<=hi.x&&max.x>=lo.x&&min.y<=hi.y&&max.y>=lo.y)return true;
            }
            return false;
        }
        // A cell without a page gets an empty one.
        internal static byte[] Blank(Vector2Int cell,byte[] reuse){
            if(!Touches(cell))return null;
            var page=reuse??new byte[Aprons.Bytes];
            System.Array.Clear(page,0,page.Length);
            return page;
        }
        // Everything a yard paints: the rectangle, one metre around it and the drive.
        static void Bounds(int yard,out Vector2 min,out Vector2 max){
            Vector2 c=Centre[yard],a=At(yard,0,DriveFrom),b=At(yard,0,road[yard]),pad=Vector2.one*2.5f,edge=Half+Vector2.one*2;
            min=Vector2.Min(c-edge,Vector2.Min(a,b)-pad);
            max=Vector2.Max(c+edge,Vector2.Max(a,b)+pad);
        }
        static float Segment(Vector2 p,Vector2 a,Vector2 b){
            var ab=b-a;
            return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude))).magnitude;
        }
        // Metres into the gravel of a yard, above zero on it. The edge wanders .2 to 1 m outside the rectangle, so that
        // no blade is left inside it and the player still sees where the yard begins.
        static float Floor(int yard,Vector2 p){
            var q=p-Centre[yard];
            float wander=Mathf.PerlinNoise(p.x*.19f+311,p.y*.19f+127);
            float out_=Mathf.Lerp(.2f,1,Mathf.InverseLerp(.25f,.75f,wander));
            // At the corners the edge stands further out: the rounding would otherwise cut into the rectangle.
            float corner=Mathf.Clamp01((Mathf.Min(Mathf.Abs(q.x)-Half.x,Mathf.Abs(q.y)-Half.y)+6)/2);
            out_=Mathf.Max(out_,corner);
            var d=new Vector2(Mathf.Abs(q.x),Mathf.Abs(q.y))-(Half+Vector2.one*(out_-Corner));
            float sd=Vector2.Max(d,Vector2.zero).magnitude+Mathf.Min(Mathf.Max(d.x,d.y),0)-Corner;
            return Mathf.Max(-sd,Drive-Segment(p,At(yard,0,DriveFrom),At(yard,0,road[yard])));
        }
        static float Rut(int yard,Vector2 p){
            var local=new Vector2(Vector2.Dot(p-Centre[yard],U[yard]),Vector2.Dot(p-Centre[yard],V[yard]));
            float rut=0;
            for(int r=yard*3;r<yard*3+3;r++){
                float d=1e9f;
                for(int i=1;i<ruts[r].Length;i++)d=Mathf.Min(d,Segment(local,ruts[r][i-1],ruts[r][i]));
                rut=Mathf.Max(rut,Mathf.Clamp01((.52f-Mathf.Abs(d-.7f))*2.5f));      // two lines 1.4 m apart
            }
            return rut;
        }
        // Road segments near a yard: x,z of both ends and the half widths, six numbers each.
        [System.ThreadStatic] static float[] near;
        static int Roads(WorldData.Road[] roads,int[] ids,Vector2 min,Vector2 max){
            var into=near??=new float[6*96];
            int n=0;
            foreach(int id in ids){
                var road_=roads[id];
                for(int s=1;s<road_.points.Length&&n<96;s++){
                    Vector2 a=road_.points[s-1],b=road_.points[s];
                    float h0=road_.widths==null?WorldData.HalfRoad(road_,s,0):.5f*road_.widths[s-1];
                    float h1=road_.widths==null?h0:.5f*road_.widths[s];
                    float reach=Mathf.Max(h0,h1)+1;
                    if(Mathf.Min(a.x,b.x)-reach>max.x||Mathf.Max(a.x,b.x)+reach<min.x||
                        Mathf.Min(a.y,b.y)-reach>max.y||Mathf.Max(a.y,b.y)+reach<min.y)continue;
                    int k=6*n++;
                    into[k]=a.x;into[k+1]=a.y;into[k+2]=b.x;into[k+3]=b.y;into[k+4]=h0;into[k+5]=h1;
                }
            }
            return n;
        }
        // Signed distance into a carriageway, above zero on it (the rally's test).
        static float Carriage(int count,Vector2 p){
            float into=-9;
            for(int i=0;i<count;i++){
                int k=6*i;
                float ax=near[k],az=near[k+1],bx=near[k+2]-ax,bz=near[k+3]-az;
                float t=Mathf.Clamp01(((p.x-ax)*bx+(p.y-az)*bz)/Mathf.Max(1e-6f,bx*bx+bz*bz));
                float dx=p.x-ax-bx*t,dz=p.y-az-bz*t;
                into=Mathf.Max(into,Mathf.Lerp(near[k+4],near[k+5],t)-Mathf.Sqrt(dx*dx+dz*dz));
            }
            return into;
        }
        // Tile worker, after the rally's stamp.
        internal static void Stamp(Vector2Int cell,byte[] page,WorldData.Road[] roads,int[] ids,Vector2 origin){
            if(!Touches(cell))return;
            const int side=Aprons.Side;
            for(int y=0;y<2;y++){
                Bounds(y,out var min,out var max);
                int x0=Mathf.Max(0,Mathf.FloorToInt((min.x-origin.x)*2)),x1=Mathf.Min(side-1,Mathf.CeilToInt((max.x-origin.x)*2)+1);
                int z0=Mathf.Max(0,Mathf.FloorToInt((min.y-origin.y)*2)),z1=Mathf.Min(side-1,Mathf.CeilToInt((max.y-origin.y)*2)+1);
                if(x0>x1||z0>z1)continue;
                int count=Roads(roads,ids,min,max);
                for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                    var p=origin+new Vector2((x-.5f)*.5f,(z-.5f)*.5f);
                    float into=Floor(y,p);
                    if(into<-1||Carriage(count,p)>-.15f)continue;
                    int k=4*(z*side+x);
                    byte gravel=(byte)Mathf.Clamp(128+into*60,0,255);
                    bool owned=page[k+3]>=128;
                    if(!owned){page[k]=page[k+1]=0;page[k+2]=gravel;}
                    else page[k+2]=(byte)Mathf.Max(page[k+2],gravel);
                    if(into>=0&&page[k]<128&&page[k+1]<128){
                        // Keep the compacted tracks below the 128 threshold for pavement.
                        page[k]=(byte)(88*Rut(y,p));
                        page[k+1]=(byte)(50*Mathf.Clamp01(1-into));
                    }
                    page[k+3]=232;
                }
            }
        }
    }
}
