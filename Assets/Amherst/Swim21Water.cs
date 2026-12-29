using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

// Where the water is, at the very height the renderer draws it: the reservoirs'
// own levels, the two ponds' levels and the Mill River's own water triangles.
// Nothing else counts: wet roads, puddles and water drawn without a bed are not water here.
namespace Amherst
{
    public sealed partial class Reservoirs
    {
        // The level of the body whose page covers p. False off every page or where the page names no body.
        internal bool Swim21Level(Vector2 p,out float level){
            level=0;
            int i=(int)((p.x+10800)/3),j=(int)((p.y+9300)/3);
            if(Find(i,j)?.streamLevel!=null){
                level=StreamHeight(p);
                return true;
            }
            for(int k=0;k<4;k++){
                int x=i+(k&1),z=j+(k>>1);
                var page=Find(x,z);
                if(page==null)continue;
                int id=page.body!=0?page.body:page.coast[Offset(x,z)];
                if(id!=0){level=Level(id,p.y);return true;}
            }
            return false;
        }
    }
    public sealed partial class Neighborhood
    {
        // Set only while the player on foot asks what is solid (Move10Blocked). Cars and people never see it.
        internal bool swim21Pass;
        readonly List<Vector3> swim21Stream=new List<Vector3>();
        internal static float Swim21PondLevel(bool campus)=>campus?-29.08f:-28.96f;
        void Swim21Keep(Vector3[] v,int[] order){for(int i=0;i<order.Length;i++)swim21Stream.Add(v[order[i]]);}

        bool Swim21River(Vector2 p,out float level){
            level=float.MinValue;
            if(p.x< -520||p.x> -140||p.y< -2930||p.y> -2760)return false;
            float x=p.x,z=-p.y;
            for(int k=0;k+2<swim21Stream.Count;k+=3){
                var a=swim21Stream[k];var b=swim21Stream[k+1];var c=swim21Stream[k+2];
                float ux=b.x-a.x,uz=b.z-a.z,vx=c.x-a.x,vz=c.z-a.z,det=ux*vz-uz*vx;
                if(Mathf.Abs(det)<1e-6f)continue;
                float dx=x-a.x,dz=z-a.z,u=(dx*vz-dz*vx)/det,v=(ux*dz-uz*dx)/det;
                if(u<-.001f||v<-.001f||u+v>1.001f)continue;
                level=Mathf.Max(level,a.y+u*(b.y-a.y)+v*(c.y-a.y));
            }
            return level>float.MinValue;
        }
        static bool Swim21CampusBox(Vector2 p)=>p.x>=-1152&&p.x< -864&&p.y>=-144&&p.y<288;
        static bool Swim21PufferBox(Vector2 p)=>p.x> -520&&p.x< -8&&p.y> -3288&&p.y< -2808;
        // Signed distance to the Campus Pond's edge, positive in the water, off its 3 m survey.
        float Swim21Campus(Vector2 p){
            float x=Mathf.Clamp((p.x+1152)/3,0,95.999f),z=Mathf.Clamp((p.y+144)/3,0,143.999f);
            int i=(int)x,j=(int)z;float u=x-i,v=z-j;
            var c=Data.controls;int X=-1152+i*3,Z=-144+j*3;
            return Mathf.Lerp(Mathf.Lerp(c.CampusDepth(X,Z),c.CampusDepth(X+3,Z),u),Mathf.Lerp(c.CampusDepth(X,Z+3),c.CampusDepth(X+3,Z+3),u),v);
        }
        // A water surface above the ground at p, and its height.
        internal bool Swim21Surface(Vector2 p,out float level){
            float bed=Data.Height(p);
            if(p.y<Lake27Data.Seam){level=0;return Data.lake27!=null&&Data.lake27.Water(p,out level)&&level>bed;}
            if(FortSample(p,out level,out float bottom)&&level>bottom)return true;
            if(RiverAtlasLevel(p,out level)&&level>bed)return true;
            if(Swim21River(p,out level)&&level>bed)return true;
            if(Data.lakes.Nearby(WorldData.Cell(p)))
                return Data.lakes.Distance(p)>0&&Data.lakes.Swim21Level(p,out level)&&level>bed;
            if(Swim21CampusBox(p)){level=Swim21PondLevel(true);return level>bed&&Swim21Campus(p)>-1.5f;}
            if(Swim21PufferBox(p)){level=Swim21PondLevel(false);return level>bed&&Data.controls.Pond(p);}
            level=0;return false;
        }
        // The weir at Puffer's Pond with its footbridge (MillRiver.cs clips the pond to the same line): solid as it always was.
        // Without this a swimmer went through the stone and came out inside the falls.
        internal static bool Swim21Weir(Vector2 p)=>p.y< -2826&&p.y> -2872&&Mathf.Abs(p.x+352.3f-(2866.1f+p.y)*.08276f-2)<8;
        // The ponds' blue ground pixels are no wall to a swimmer, nor is the last step of their shore.
        bool Swim21Pondside(Vector2 p)=>!Swim21Weir(p)&&(Swim21CampusBox(p)?Swim21Campus(p)>-2:Swim21PufferBox(p)&&Data.controls.WaterDepth(p)>-2);
        // The banks of the river below the falls, within a few metres of its water. The bridge and its rails stay.
        bool Swim21Riverside(Vector2 p){
            if(p.x< -475||p.x> -346||Swim21Weir(p)||Mathf.Abs(p.x-MillX(p.y))<5.3f)return false;
            if(Swim21River(p,out _))return true;
            for(int k=0;k<8;k++)if(Swim21River(p+Direction(k*Mathf.PI/4)*4,out _))return true;
            return false;
        }
    }
    public sealed partial class TownAudio
    {
        internal void Swim21Step(float x,float y,float gain){if(Live)d.Once("step/wet",x,y,0,gain);}
    }
    internal sealed partial class Spray18
    {
        // The rain's own splash sprites, bigger and in a ring.
        internal void Swim21Splash(Vector3 at,int count,float size,float reach){
            Hold(splash,false);
            for(int k=0;k<count;k++){
                float a=Chance()*Mathf.PI*2,r=reach*Mathf.Sqrt(Chance());
                splash.Emit(new ParticleSystem.EmitParams{position=at+new Vector3(Mathf.Cos(a)*r,.01f,Mathf.Sin(a)*r),
                    velocity=Vector3.zero,startSize=size*(.6f+.8f*Chance()),startLifetime=.22f+.2f*Chance()},1);
            }
        }
    }
}
