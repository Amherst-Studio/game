using UnityEngine;

// Downtown corner block (MassGIS toa-9611, 1928). The shell stands near the street's level, but the 6 m
// survey rises 2 m along its south side, so the paved ground buried the wall and the shop fronts in a
// hump. Cut the ground there to a walkable grade up from the floor. It only ever lowers, the road and the
// buildings' own data are untouched, and the shells follow because they stand on this height. -nosite13.
namespace Amherst {
    public static class Site13 {
        static readonly bool on=!Valley.Has("-nosite13");
        // The block in map metres and the ground beside its wall. The ground may climb away from it
        // gently to the east, and faster to the south, where the next street really is 2 m higher: the
        // south sidewalk, the west street and their kerbs stay as surveyed.
        const float X0=-438,X1=-419,Y0=1520,Y1=1546,Level=2.35f,Grade=.09f,Climb=.17f;
        // Where the cut applies, and the metres over which it fades out on each side.
        const float West=-438,East=-400,North=1515,South=1558,Fade=6,BackFade=6;
        public static float Cut(int i,int j,float height){
            int x=i*3-10800,y=j*3-9300;
            if(x<=West-BackFade||x>=East+Fade||y<=North-Fade||y>=South+Fade||!on)return height;
            float w=Mathf.Clamp01((x-(West-BackFade))/BackFade)*Mathf.Clamp01((East+Fade-x)/Fade)
                   *Mathf.Clamp01((y-(North-Fade))/Fade)*Mathf.Clamp01((South+Fade-y)/Fade);
            float dx=Mathf.Max(0,Mathf.Max(X0-x,x-X1)),dy=Mathf.Max(0,Y0-y);
            float cap=Level+Grade*Mathf.Sqrt(dx*dx+dy*dy)+Climb*Mathf.Max(0,y-Y1);
            return height>cap?height-(height-cap)*w:height;
        }

        // The paving here is baked at the survey's heights, so it has to come down with the ground or it
        // stays up as a hollow hump. Flat faces lying on the old ground move; walls and roofs stay.
        internal static WorldData data;
        public static void Settle(Vector3[] v,int count){
            if(!on||data==null)return;
            for(int i=0;i+2<count;i+=3){
                Vector3 a=v[i],b=v[i+1],c=v[i+2];
                float x=(a.x+b.x+c.x)/3,y=-(a.z+b.z+c.z)/3;
                if(x<=West-BackFade||x>=East+Fade||y<=North-Fade||y>=South+Fade)continue;
                var n=Vector3.Cross(b-a,c-a);
                if(Mathf.Abs(n.y)<.7f*n.magnitude||!Lies(a)||!Lies(b)||!Lies(c))continue;
                for(int j=i;j<i+3;j++)v[j].y-=Drop(new Vector2(v[j].x,-v[j].z));
            }
        }
        static bool Lies(Vector3 p)=>Mathf.Abs(p.y-data.Uncut(new Vector2(p.x,-p.z)))<.45f;
        static float Drop(Vector2 p)=>data.Uncut(p)-data.Height(p);
    }
}
