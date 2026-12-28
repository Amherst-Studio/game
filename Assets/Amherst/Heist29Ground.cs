using UnityEngine;

namespace Amherst
{
    // Map metres. U follows the lane and V points towards it. Workers only read these tables.
    internal static class Heist29Page
    {
        internal static readonly Vector2 Centre=new Vector2(1760,-520),U=new Vector2(.9993f,.0368f),V=new Vector2(-.0368f,.9993f),Half=new Vector2(20,15);
        internal static Vector2 At(float a,float b)=>Centre+U*a+V*b;
        internal static readonly Vector2 Gate=At(-15,15),Machine=At(-15.5f,-2);
        internal static readonly Vector2[] Props={At(-17.2f,15),At(-20,18),At(-10.5f,13),At(-9.55f,13)};
        internal static readonly float[] Radius={.15f,.35f,.36f,.32f},Height={.95f,1,.88f,.58f};
        static readonly Vector2 heist29Min=Centre-new Vector2(23,18),heist29Max=Centre+new Vector2(23,31);
        internal static bool Touches(Vector2Int cell){
            var lo=WorldData.Origin(cell)-Vector2.one;
            var hi=lo+Vector2.one*(WorldData.Size+2);
            return lo.x<=heist29Max.x&&lo.y<=heist29Max.y&&hi.x>=heist29Min.x&&hi.y>=heist29Min.y;
        }
        internal static byte[] Blank(Vector2Int cell,byte[] reuse){
            if(!Touches(cell))return null;
            var page=reuse??new byte[Aprons.Bytes];
            System.Array.Clear(page,0,page.Length);
            return page;
        }
        static Vector2 Heist29Local(Vector2 p)=>new Vector2(Vector2.Dot(p-Centre,U),Vector2.Dot(p-Centre,V));
        static float Heist29Floor(Vector2 q){
            float edge=.35f+.65f*Mathf.PerlinNoise(117+q.x*.35f,73+q.y*.35f);
            float yard=Mathf.Min(Half.x-Mathf.Abs(q.x),Half.y-Mathf.Abs(q.y))+edge;
            float drive=Mathf.Min(2.25f-Mathf.Abs(q.x+15),Mathf.Min(29-q.y,q.y-13));
            return Mathf.Max(yard,drive);
        }
        internal static bool Clear(Vector2 p)=>(p-Centre).sqrMagnitude>36*36||Heist29Floor(Heist29Local(p))< -1;
        // Test the nearest point on each lane segment, including its varying shoulder width.
        static bool Heist29Road(Vector2 p,WorldData.Road[] roads,int[] ids){
            foreach(int id in ids){
                var road=roads[id];
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],d=road.points[i]-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.000001f,d.sqrMagnitude));
                    float width=.15f+WorldData.HalfRoad(road,i,t);
                    if((p-a-d*t).sqrMagnitude<=width*width)return true;
                }
            }
            return false;
        }
        internal static void Stamp(Vector2Int cell,byte[] page,WorldData.Road[] roads,int[] ids,Vector2 origin){
            if(!Touches(cell))return;
            const int side=Aprons.Side;
            int x0=Mathf.Max(0,Mathf.FloorToInt((heist29Min.x-origin.x)*2)),x1=Mathf.Min(side-1,Mathf.CeilToInt((heist29Max.x-origin.x)*2)+1);
            int z0=Mathf.Max(0,Mathf.FloorToInt((heist29Min.y-origin.y)*2)),z1=Mathf.Min(side-1,Mathf.CeilToInt((heist29Max.y-origin.y)*2)+1);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                var p=origin+new Vector2((x-.5f)*.5f,(z-.5f)*.5f);
                var q=Heist29Local(p);
                float into=Heist29Floor(q);
                if(into< -1||Heist29Road(p,roads,ids))continue;
                int k=4*(z*side+x);
                byte gravel=(byte)Mathf.Clamp(128+into*60,0,255);
                if(page[k+3]<128){page[k]=page[k+1]=0;page[k+2]=gravel;}
                else page[k+2]=(byte)Mathf.Max(page[k+2],gravel);
                if(into>=0&&page[k]<128&&page[k+1]<128){
                    float centre=-15-.5f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(15,-2,q.y));
                    float rut=Mathf.Abs(Mathf.Abs(q.x-centre)-.72f);
                    page[k]=(byte)(38*Mathf.Clamp01(1-rut*2.6f)*Mathf.Clamp01(q.y+2));
                    page[k+1]=(byte)(50*Mathf.Clamp01(1-into));
                }
                page[k+3]=232;
            }
        }
    }
}
