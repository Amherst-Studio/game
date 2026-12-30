using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        sealed class StuntRoad84:TripRoad84
        {
            internal override string Id=>"stunt";
            internal override string Title=>"One More Take";
            protected override Vector2 Corner=>new(-409.8f,1370.1f);
            protected override int Intro=>23;
            // Leave 90 game minutes for the full three-minute take before dusk.
            protected override bool Open(float hour)=>hour>=7.5f&&hour<16.5f;
            protected override bool CanStart(Homecoming g)=>Open(Valley.Hour)&&base.CanStart(g);
            protected override void Meet(Homecoming g,float dt){
                if(!Open(Valley.Hour))H.Events16Clear("wrap");
            }
            protected override string Offer=>"{Use} Film the stunt";
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?65:300;
            Vector2 ramp,bed;
            float air,launch;
            bool fast;
            protected override void Setup(Homecoming g,float face){
                air=launch=0;fast=false;
                ramp=new(-402.6f,1660);
                ramp=g.TownData.Pin(ramp,Title).position;
                ramp.x-=1.6f;
                bed=ramp+Vector2.up*91;
                H.Events16PropAdd(24,ramp,Mathf.PI);
                H.Events16PropAdd(25,bed,Mathf.PI);
            }
            protected override void Play(Homecoming g,float dt){
                if(Phase==1){
                    if(!Load(g,dt,true))return;
                    Say(24);
                }
                if(Phase==5){
                    Actor(0).act84=(byte)Mathf.Min(29,12+(int)(elapsed*16));
                    if(elapsed>=1.2f)Finish(Prize.Complete,26);
                    return;
                }
                if(!Ride(g))return;
                var p=g.DriverRoad84;
                float speed=g.Events16Speed;
                fast|=speed>=26.8224f;
                if(Phase==2){
                    if(Near(p,ramp,65)&&!Street(g,ramp)){H.Events16FailKind(g,"blocked ramp");return;}
                    Goal(ramp,fast?"Jump south at over 43 mph":"South   Reach 60 mph");
                    if(Near(p,ramp,7)&&fast&&speed>19&&Forward(g.Events16Heading).y>.8f)launch=.9f;
                    launch-=dt;
                    bool airborne=g.Events20Airborne();
#if AMHERST_TESTS
                    airborne|=H.events20ProbeAir;H.events20ProbeAir=false;
#endif
                    if(launch>0&&airborne)air+=dt;
                    if(air>.095f)Phase=3;
                    else if(p.y>ramp.y+38)Finish(Prize.None,27);
                    return;
                }
                float left=bed.y-p.y;
                if(Phase==3){
                    Goal(bed,"Hold straight. Wait for the cue");
                    if(left<=Mathf.Max(24,speed*speed/16+speed*.45f)){
                        Phase=4;Say(25);
                    }
                    return;
                }
                Goal(bed,"Brake! Stop just short of the bed");
                if(left< -5||speed<1&&left>16){Finish(Prize.None,27);return;}
                if(speed>6||left>9)return;
                var gap=bed-p;
                if(left<1||Mathf.Abs(gap.x)>2.2f||Forward(g.Events16Heading).y<.8f){
                    Finish(Prize.Keep,28);return;
                }
                if(!Street(g,bed)){Finish(Prize.None,27);return;}
                Phase=5;Actor(0).act84=12;
                Goal(bed,"Cut!");
            }
            internal override void Draw(Homecoming g,WorldData data){
                base.Draw(g,data);
                if(H.events16PropN<2)return;
                var wedge=Prop(0);
                if(H.events20RampGo==null&&Near(g.Events16Player,wedge.at,170)&&Street(g,wedge.at))H.Events20PlaceRamp(g,wedge.at,wedge.face);
                if(H.events20RampGo){
                    var t=H.events20RampGo.transform;
                    H.Events16Put(H.events20RampMesh,H.events20RampMat,t.localToWorldMatrix);
                }
                var pos=data.World(Prop(1).at,.24f);
                var rot=data.Orientation(Prop(1).at,Prop(1).face);
                var bedFrame=Matrix4x4.TRS(pos,rot,Vector3.one);
                Box(bedFrame,H.events16CoatC,Vector3.down*.07f,new Vector3(4.53f,.32f,3.22f));
                Box(bedFrame,H.events16CoatD,Vector3.up*.05f,new Vector3(4.62f,.18f,3.31f));
                for(int i=-3;i<=3;i++){
                    var at=pos+rot*new Vector3(0,0,i*.44f);
                    H.Events16Put(H.events16Ball,H.events16CoatD,Matrix4x4.TRS(at,rot,new Vector3(4.8f,.53f,1.08f)));
                }
            }
        }
    }
}
