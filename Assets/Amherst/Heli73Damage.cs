using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct AirPose73 {
            internal int stamp73;
            internal Vector3 at73;
            internal Quaternion turn73;
        }
        sealed partial class HeliState73 {
            internal readonly AirPose73[] history73=new AirPose73[24];
            internal int seen73,cursor73,sample73;
            internal Vector3 start73,landing73;
            internal float fallTime73,duration73,ash73,puff73;
            internal bool burst73;
        }

        void RecordHeli73(int stamp){
            var h=heli73;
            if(h.cursor73>0&&h.history73[(h.cursor73-1)%h.history73.Length].stamp73==stamp)return;
            h.history73[h.cursor73++%h.history73.Length]=new AirPose73{stamp73=stamp,at73=h.pos73,turn73=h.rot73};
        }
        void ResetDamage73(){
            var h=heli73;
            h.falling73=h.wreck73=h.broken73=false;
            h.damage73=h.spin73=h.fallTime73=h.duration73=h.ash73=0;
            h.cursor73=h.sample73=h.seen73=0;
            ClearEffects73();
        }
        // Test in cabin space so the searchlight and tail bank with the fuselage.
        static bool AirRay73(Vector3 at,Quaternion turn,Vector3 origin,Vector3 dir,float least,ref float best,out int part){
            var inv=Quaternion.Inverse(turn);
            var p=inv*(origin-at);
            var d=inv*dir;
            part=-1;
            if(Guns27Ball(p,d,new Vector3(0,-.13f,1.92f),.75f,least,ref best))part=0;
            if(Guns27Ball(p,d,new Vector3(0,0,1.16f),1.07f,least,ref best))part=0;
            if(Guns27Ball(p,d,new Vector3(0,.03f,.05f),1.13f,least,ref best))part=0;
            if(Guns27Ball(p,d,new Vector3(0,.18f,-1.03f),.97f,least,ref best))part=0;
            if(Guns27Ball(p,d,new Vector3(0,.81f,-.4f),.61f,least,ref best))part=0;
            float near=least,far=best;
            if(Guns27Slab(p.x,d.x,-.34f,.34f,ref near,ref far)&&
                Guns27Slab(p.y,d.y,-.14f,.78f,ref near,ref far)&&
                Guns27Slab(p.z,d.z,-6.2f,-1.64f,ref near,ref far)&&near<best){part=1;best=near;}
            if(Guns27Ball(p,d,new Vector3(0,.74f,-5.92f),.83f,least,ref best))part=1;
            near=least;far=best;
            if(Guns27Slab(p.x,d.x,-1.07f,1.07f,ref near,ref far)&&
                Guns27Slab(p.y,d.y,.47f,.59f,ref near,ref far)&&
                Guns27Slab(p.z,d.z,-5.01f,-4.55f,ref near,ref far)&&near<best){part=1;best=near;}
            if(Guns27Ball(p,d,new Vector3(0,-.85f,1.65f),.32f,least,ref best))part=2;
            return part>=0;
        }
        void TraceHeli73(Vector3 from,Vector3 dir,float least,ref float best,ref Guns27Hit hit){
            for(int i=0;i<fleet73.Length;i++){
                var h=fleet73[i];
                if(!h.active73||h.falling73||h.wreck73)continue;
                if(AirRay73(h.pos73,h.rot73,from,dir,least,ref best,out int part))
                    hit=new Guns27Hit{kind=6,index=i,part73=part};
            }
        }
        // The host checks the pose shown to the shooter. Never trust a reported part.
        bool RewindHeli73(in Coop29Ray ray,Vector3 muzzle,Vector3 dir,float range,out Guns27Hit hit){
            hit=default;
            var h=fleet73[ray.index];
            if(!h.active73||h.falling73||h.wreck73||ray.distance>range*100)return false;
            int n=Mathf.Min(h.cursor73,h.history73.Length);
            if(((Coop16Stamp-ray.seen)&int.MaxValue)>Coop29RewindSeconds*1000)return false;
            AirPose73 next=default;
            for(int i=0;i<n;i++){
                var pose=h.history73[(h.cursor73-1-i)%h.history73.Length];
                if(pose.stamp73>ray.seen){next=pose;continue;}
                if(pose.stamp73!=ray.seen){
                    if(i==0)return false;
                    float t=(ray.seen-pose.stamp73)/(float)(next.stamp73-pose.stamp73);
                    pose.at73=Vector3.Lerp(pose.at73,next.at73,t);
                    pose.turn73=Quaternion.Slerp(pose.turn73,next.turn73,t);
                }
                float best=range;
                if(!AirRay73(pose.at73,pose.turn73,muzzle,dir,0,ref best,out int part)||
                    Mathf.Abs(best-ray.distance*.01f)>1.5f||Guns27Block(muzzle,dir,best-.1f,true,true).kind!=0)return false;
                hit=new Guns27Hit{kind=6,index=ray.index,part73=part,point=muzzle+dir*best,distance=best};
                return true;
            }
            return false;
        }
        bool Hit73(Guns27Hit hit,int row,int seat=-1){
            if(!Lead73()||hit.kind!=6||row<Arms29.FirstGun||row>=Arms29.Count||hit.distance>Arms29.Rows[row].range)return false;
            var h=fleet73[hit.index];
            if(!h.active73||h.falling73||h.wreck73)return false;
            if(hit.part73==2&&!h.broken73){h.broken73=true;return true;}
            if(hit.part73==1)h.spin73=4;
            // A shotgun ray is one pellet, even in a guest's batched shot.
            int hits=row switch{7=>16,8=>10,9=>32,10=>6,_=>24};
            h.damage73+=1f/hits;
            if(h.damage73<.99999f)return true;
            h.damage73=1;
            h.falling73=h.broken73=true;h.seeing73=false;
            h.start73=h.pos73;
            if(coop16On)Coop16Raise(seat<0?Coop16Me:seat,1,1);
            else StreetSetStars(street13Stars+1);
            return true;
        }

        bool LandingClear73(Vector2 p){
            const float radius=6.8f;
            if(data.spans.At(p)!=null||town.Blocked(p,radius)||WildWall22(p,radius)||
                WildObstruction22(p,radius,data.Height(p),40))return false;
            var lo=WorldData.Cell(p-Vector2.one*radius);
            var hi=WorldData.Cell(p+Vector2.one*radius);
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                var key=new Vector2Int(x,y);
                if(town.Tile(WorldData.Origin(key)+Vector2.one)!=null&&town.WildTrunks22(key,p,p,radius))return false;
            }
            return true;
        }
        // Spread the expanding search across frames. A vertical final drop clears roofs.
        void ChooseLanding73(HeliState73 h){
            var origin=Move10Map(h.start73);
            for(int k=0;k<5;k++){
                int i=h.sample73++;
                var p=origin+WorldData.Direction(i*2.399963f)*(3.6f*Mathf.Sqrt(i)+i*.12f);
                var tile=town.Tile(p);
                if(tile==null){
                    // A distant chase on a server can be outside the resident town.
                    if(i!=0&&i<180)continue;
                    p=data.Snap(p);
                    if(town.Tile(p)!=null&&!LandingClear73(p))continue;
                }else{
                    var road=data.Nearest(tile,p);
                    if(!Neighborhood.WildField22(p)&&!(WildGreen22(tile.At(p))&&!Echo17Trees(p))){
                        if(road.distance>4+i*.16f)continue;
                        p=road.point;
                    }
                    if(!LandingClear73(p))continue;
                }
                var at=data.World(p,1.22f+town.WalkLift(p));
                float height=h.start73.y-at.y;
                if(height<16)continue;
                // Reject a glide path that would clip a ridge or tall structure.
                Vector3 path=at-h.start73;path.y=0;
                if(path.sqrMagnitude>.01f&&Physics.SphereCast(h.start73,7,path.normalized,out _,path.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                bool clear=true;
                for(int j=1;j<=6;j++){
                    var point=h.start73+path*(j/6f);
                    if(point.y-data.Height(Flat73(point))<25||AirSolid73(Flat73(point),point.y)){clear=false;break;}
                }
                if(!clear)continue;
                h.landing73=at;
                h.duration73=Mathf.Max(4,Mathf.Max(height/8,(p-origin).magnitude/10));
                return;
            }
        }
        void Fall73(float dt){
            var h=heli73;
            if(h.wreck73){
                h.ash73+=dt;
                if(h.ash73>=36)h.active73=false;
                return;
            }
            if(h.duration73==0){
                ChooseLanding73(h);
                if(h.duration73==0)return;
            }
            h.fallTime73+=dt;
            float t=Mathf.Min(1,h.fallTime73/h.duration73);
            var pos=Vector3.Lerp(h.start73,h.landing73,Mathf.SmoothStep(0,1,t*2));
            float descent=Mathf.Clamp01((t-.45f)/.55f);
            pos.y=Mathf.Lerp(h.start73.y,h.landing73.y,.055f*t+.945f*descent*descent);
            h.velocity73=(pos-h.pos73)/Mathf.Max(dt,.0001f);
            h.pos73=pos;
            float yaw=h.rot73.eulerAngles.y+dt*(h.spin73>0?179:17);
            h.rot73=Quaternion.Euler(Mathf.Lerp(10,-6,t),yaw,(h.spin73>0?22:10)*Mathf.Sin(t*4));
            if(h.pos73.y-data.Height(Flat73(h.pos73))<8&&Lead73())AirContact80(h);
            if(t<1)return;
            h.falling73=false;h.wreck73=true;h.velocity73=Vector3.zero;
            h.rot73=Quaternion.Euler(2,yaw,-9);
        }
        void ClearEffects73(){
            heli73.burst73=false;
            heli73.puff73=0;
        }
        void Effects73(float dt){
            var h=heli73;
            if(Valley.Headless||dt<=0||h.damage73<.24999f)return;
            if(h.wreck73&&!h.burst73&&h.ash73<.5f){
                // Use only the visual burst. Its shock wave would hit people inside homes.
                h.burst73=true;
                Wreck31Burst(h.pos73);
                if(OnSpray18)for(int i=0;i<22;i++)
                    Crash8Emit(Crash8Glassy,h.pos73,Vector3.up*4+Crash8Scatter()*6,.11f,2.5f);
            }
            if(!OnSpray18||h.ash73>24)return;
            h.puff73-=dt;
            if(h.puff73>0)return;
            h.puff73=h.wreck73?.04f:h.falling73?.035f:.085f;
            var at=h.pos73+h.rot73*new Vector3(0,.75f,-.65f)+Crash8Scatter()*.21f;
            if(h.wreck73&&h.ash73<16)
                kitSpray18.Wreck31Puff(at+Crash8Scatter()*.65f,Vector3.up*2,1.1f,.68f,true);
            kitSpray18.Wreck31Puff(at,Vector3.up*1.6f+Crash8Scatter()*.65f,h.falling73||h.wreck73?.98f:.52f,2.4f,false);
        }
    }
}
