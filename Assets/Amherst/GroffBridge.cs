using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Fort River at the Groff Park path. Center and bearing follow groundedge.bin.
        // Civil Engineering Practice, Spring/Summer 2005, fig. 13: 60 ft, four panels,
        // 8 ft deep. Widths, finishes and rail spacing estimated from Nathan Holth's
        // 2019 west elevation and portal views at HistoricBridges.org (Fort River).
        internal static readonly Vector2 GroffCentre=new(-462.94f,3819.42f);
        internal static readonly Vector2 GroffAlong=new Vector2(.618f,.786f).normalized;
        static readonly Vector2 GroffSide=new(-GroffAlong.y,GroffAlong.x);
        const float GroffEnd=9.144f,GroffRail=1.46f,GroffJoin=18;
        static Vector2 GroffMap(float t,float w)=>GroffCentre+GroffAlong*t+GroffSide*w;
        static bool GroffLocal(Vector2 p,out float t,out float w){
            Vector2 diff=p-GroffCentre;
            t=w=0;
            if(diff.sqrMagnitude>441)return false;
            t=Vector2.Dot(diff,GroffAlong);w=Vector2.Dot(diff,GroffSide);
            return Mathf.Abs(t)<=GroffJoin;
        }
        // The river cut also removed the approach embankments. Match the sampled
        // ground at both ends and leave an open channel beneath the iron span.
        float GroffHeight(float t,float w){
            float y=-48.12f+.009f*t;
            float a=Mathf.Abs(t);
            if(a<=GroffEnd)return y;
            float ground=Data.Height(GroffMap(t,w))+.045f;
            return Mathf.Lerp(Mathf.Max(y,ground),ground,Mathf.SmoothStep(0,1,(a-14)/4));
        }
        void GroffCrossing(Block block){
            if(Valley.Headless||block.tile.cell!=WorldData.Cell(GroffCentre))return;
            block.grove.RemoveAll(tree=>{
                var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                return GroffLocal(p,out _,out var w)&&Mathf.Abs(w)<3.25f;
            });
            // Keep the path open, with canopy and low cover off the shoulders.
            void Bank(float t,float side,int id,float scale){
                Vector2 p=GroffMap(t,side);
                var root=Data.World(p,-.15f);
                if(FortWater(p,out float level)&&root.y<level)return;
                var pose=Matrix4x4.TRS(root,Quaternion.Euler(0,t*57,0),Vector3.one*scale);
                block.grove.Add(new Tree(id,pose,shrub:id>=24?Rhodo13:0));
            }
            Bank(-13.3f,-4.9f,8,1.17f);
            Bank(-10.8f,4.3f,7,1.09f);
            Bank(12.4f,4.1f,11,1.14f);
            foreach(int edge in new[]{-1,1}){
                Bank(12.5f,edge*3.4f,25,.22f);
                Bank(14.2f,edge*3.6f,24,.16f);
                Bank(-12,edge*3.5f,25,.23f);
                Bank(-14.6f,edge*3.4f,24,.2f);
            }
            var iron=new FortBatch();var rail=new FortBatch();var road=new FortBatch();
            var stone=new FortBatch();var dark=new FortBatch();
            Vector3 At(float t,float w,float lift=0)=>FortPoint(GroffMap(t,w),GroffHeight(t,w)+lift);
            var up=Vector3.up;
            var across=new Vector3(GroffSide.x,0,-GroffSide.y);
            const float end=GroffEnd, bay=end/2;
            // Vertical beams use the transverse direction as the guide.
            void Post(FortBatch m,float t,float w,float low,float high,float size,float width){
                m.Beam(At(t,w,low),At(t,w,high),size,width,across);
            }
            for(int i=-2;i<=2;i++){
                float t=i*bay;
                dark.Beam(At(t,-1.97f,-.35f),At(t,1.97f,-.35f),.21f,.26f,up);
                dark.Beam(At(-end,i*.68f,-.23f),At(end,i*.68f,-.23f),.12f,.16f,up);
            }
            road.Beam(At(-end,0,-.09f),At(end,0,-.09f),3.36f,.18f,up);
            foreach(int sign in new[]{-1,1}){
                float t=sign*end,side=sign*1.76f;
                stone.Beam(At(t,-2.06f,-2.94f),At(t,2.06f,-2.94f),1.15f,5.12f,up);
                stone.Beam(At(t,-2.16f,-.3f),At(t,2.16f,-.3f),1.32f,.32f,up);
                // Filled shoulders under a paved ramp. Follow the terrain on both sides.
                for(int i=0;i<36;i++){
                    float a=sign*Mathf.Lerp(end,GroffJoin,i/36f),b=sign*Mathf.Lerp(end,GroffJoin,(i+1)/36f);
                    for(int j=-4;j<4;j++){
                        float l=sign*j*.42f,r=sign*(j+1)*.42f;
                        road.Face(At(a,l),At(b,l),At(b,r),At(a,r));
                    }
                    foreach(int edge in new[]{-1,1}){
                        float w=edge*1.68f;
                        Vector3 Toe(float s)=>Data.World(GroffMap(s,w+edge*.52f),-.1f);
                        float from=sign==edge?a:b,to=sign==edge?b:a;
                        stone.Face(At(from,w),At(to,w),Toe(to),Toe(from));
                    }
                }
                // Straight rails inside the lens-shaped trusses.
                float line=sign*GroffRail;
                stone.Beam(At(-end,line,.05f),At(end,line,.05f),.18f,.1f,up);
                foreach(float h in new[]{.18f,1.11f})
                    rail.Beam(At(-end,line,h),At(end,line,h),.055f,.055f,up);
                for(int i=1;i<144;i++){
                    float size=i%12==0?.05f:.02f;
                    Post(rail,Mathf.Lerp(-end,end,i/144f),line,.09f,1.11f,size,size);
                }
                // Guard the raised portion of both landings as well.
                foreach(int bank in new[]{-1,1}){
                    for(int j=0;j<36;j++){
                        float a=bank*(end+j*.125f),b=a+bank*.125f;
                        Post(rail,a,line,-.04f,1.11f,j%12==0?.05f:.02f,.025f);
                        foreach(float h in new[]{.16f,1.11f})
                            rail.Beam(At(a,line,h),At(b,line,h),.048f,.048f,up);
                    }
                    Post(rail,bank*(end+4.5f),line,-.04f,1.11f,.05f,.05f);
                }
                float High(int i)=>2.24f-.28f*i*i;
                float Low(int i)=>High(i)-2.4384f*(1-i*i*.25f);
                for(int i=-2;i<=2;i++){
                    float s=i*bay,h=High(i),l=Low(i);
                    if(Mathf.Abs(i)==2)Post(iron,s,side,-.36f,h,.32f,.32f);
                    else{
                        foreach(int k in new[]{-1,1})
                            Post(iron,s+k*.107f,side,l,h,.048f,.118f);
                        int count=Mathf.RoundToInt((h-l)/.25f);
                        for(int j=0;j<count;j++){
                            float p=Mathf.Lerp(l,h,j/(float)count),q=Mathf.Lerp(l,h,(j+1f)/count);
                            foreach(int k in new[]{-1,1})
                                iron.Beam(At(s-.1f*k,side,p),At(s+.1f*k,side,q),.032f,.025f,up);
                        }
                        Post(iron,s,side,-.42f,l+.05f,.108f,.11f);
                    }
                    Post(iron,s,side,h-.15f,h+.14f,.21f,.29f);
                    iron.Beam(At(s,side-.19f,h),At(s,side+.19f,h),.095f,.095f,up);
                    if(i==2)continue;
                    float next=s+bay;
                    iron.Beam(At(s,side,h),At(next,side,High(i+1)),.226f,.216f,up);
                    iron.Beam(At(s,side,h+.117f),At(next,side,High(i+1)+.117f),.274f,.025f,up);
                    foreach(float offset in new[]{-.045f,.045f})
                        iron.Beam(At(s,side+offset,l),At(next,side+offset,Low(i+1)),.028f,.065f,up);
                    if(i==-1||i==0){
                        iron.Beam(At(s,side,h),At(next,side,Low(i+1)),.032f,.032f,up);
                        iron.Beam(At(s,side,l),At(next,side,High(i+1)),.032f,.032f,up);
                    }
                }
            }
            void Attach(FortBatch part,string name,string texture,Color tint){
                var mat=Lit(Resources.Load<Texture2D>(texture),.26f);
                mat.SetColor("_BaseColor",tint);
                (block.fortMaterials??=new System.Collections.Generic.List<Material>()).Add(mat);
                part.Attach(block,"Groff Park · "+name,mat);
            }
            road.MapTrail();
            Attach(road,"walk","worn_asphalt_Diffuse",new Color(.70f,.76f,.82f));
            Attach(iron,"silver trusses","CampusConcrete",new Color(.67f,.695f,.73f));
            Attach(rail,"railings","PavementGrain",new Color(.16f,.15f,.15f));
            Attach(dark,"floor beams","PavementGrain",new Color(.37f,.29f,.25f));
            Attach(stone,"abutments","CampusConcrete",new Color(.63f,.63f,.61f));
        }
    }
}
