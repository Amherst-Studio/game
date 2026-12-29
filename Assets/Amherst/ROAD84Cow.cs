using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        sealed class CowRoad84:TripRoad84
        {
            internal override string Id=>"cow";
            internal override string Title=>"Duchess";
            protected override Vector2 Corner=>new(886.7f,5135);
            protected override bool NeedCar=>false;
            protected override int Intro=>12;
            protected override string Offer=>"{Use} Take the $100 bet";
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?35:100;
            Vector2 gate,axis,urge;
            float whistle,stubborn;
            int honks;
            Manners22Vehicles coach;
            protected override void Setup(Homecoming g,float face){
                g.RoadNear(Corner,out var lane);
                axis=Forward(lane.heading);
                if(axis.y>0)axis=-axis;
                float yaw=WorldData.Heading(axis);
                var side=Right(yaw);
                var cow=lane.point+side*1.3f;
                gate=cow+axis*56;
                if(g.RoadNear(new Vector2(889.6f,5079.1f),out var home))gate=home.point+side*(home.width+.6f);
                H.Events16PropAdd(20,cow,yaw);
                H.Events16PropAdd(21,cow+axis*93-side*3.4f,yaw+Mathf.PI);
                H.Events16PropAdd(27,gate,yaw);
                honks=0;whistle=stubborn=0;
            }
            protected override void Accept(Homecoming g){
                Say(13);Goal(Prop(0).at,"Get behind Duchess");
            }
            internal override bool Reach(Homecoming g)=>Phase==0?base.Reach(g):Phase<30&&Near(g.Events16Player,Prop(0).at,17);
            internal override string Prompt(Homecoming g)=>Phase==0?Offer:Reach(g)?Timed(Phase==2?"{Use} Call her away from the bus":honks>=8?"Easy! More noise costs you":"{Use} Honk or call from behind"):"";
            internal override void Use(Homecoming g){
                if(Phase==0){base.Use(g);return;}
                if(!Reach(g)||whistle>.8f)return;
                Help(g);urge=g.Events16Player;whistle=1.5f;honks++;
                if(!g.Events16Walking){g.Events20PlayHorn();}
            }
            protected override void Meet(Homecoming g,float dt)=>Traffic(g,dt);
            void Traffic(Homecoming g,float dt){
                ref var bus=ref Prop(1);
                var f=Forward(bus.face);
                float left=Vector2.Dot(Prop(0).at-bus.at,f);
                float want=Phase<2?Mathf.Clamp((left-48)*.35f,0,7):left>0&&left<12?3:8;
                bus.speed=Mathf.MoveTowards(bus.speed,want,dt*3);
                if(bus.speed<.01f||left< -60)return;
                float step=bus.speed*dt;
                bus.steer79.Lane79(ref bus.at,ref f,bus.at-axis*step,-axis,step,Cars18.BoxTruck,dt,g);
                bus.face=WorldData.Heading(f);
            }
            protected override void Play(Homecoming g,float dt){
                ref var c=ref Prop(0);
                Traffic(g,dt);
                var p=g.DriverRoad84;
                var diff=c.at-p;
                if(g.DrivingRoad84&&Mathf.Abs(Vector2.Dot(diff,Right(g.Events16Heading)))<1.4f&&
                   Mathf.Abs(Vector2.Dot(diff,Forward(g.Events16Heading)))<3.1f){
                    Finish(Prize.None,16);return;
                }
                if(Phase==1&&Near(c.at,gate,36)){
                    Phase=2;Say(14);stubborn=7;whistle=0;
                }
                whistle-=dt;stubborn-=dt;
                var away=whistle>0?c.at-urge:diff;
                float push=Vector2.Dot(away.normalized,axis);
                bool press=whistle>0||diff.sqrMagnitude<(g.Events16Walking?20:61);
                Vector2 target=gate;
                if(Phase==2){
                    if(whistle>0&&push>.15f||stubborn<=0)Phase=3;
                    else target=Prop(1).at;
                }
                float want=Phase==2?.32f:press&&push>.15f?(whistle>0?2.4f:1.05f):0;
                var course=(target-c.at).normalized;
                if(Phase!=2)course=(course+away.normalized*.28f).normalized;
                c.speed=Mathf.MoveTowards(c.speed,want,dt*1.6f);
                c.face+=Mathf.Clamp(Events16Angle(c.face,WorldData.Heading(course)),-dt*1.6f,dt*1.6f)*Mathf.Clamp01(c.speed*3);
                var step=Forward(c.face)*(c.speed*dt);
                if(Dry(g,c.at+step))c.at+=step;
                Goal(gate,Phase==2?"Call her back!":"Herd her to the farm stand");
                if(Near(c.at,gate,3))Finish(honks>10?Prize.Keep:Prize.Complete,15);
            }
            internal override void Draw(Homecoming g,WorldData data){
                base.Draw(g,data);
                ref var c=ref Prop(0);
                g.YieldRoad84(c.at,c.at+Forward(c.face)*c.speed);
                var body=Matrix4x4.TRS(data.World(c.at,0),Quaternion.Euler(0,c.face*Mathf.Rad2Deg,0),Vector3.one);
                var cream=H.events16CoatD;var dark=H.events16CoatC;
                void Round(Material mat,float x,float y,float z,float w,float h,float length,float tilt=0){
                    H.Events16Put(H.events16Ball,mat,body*Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(tilt,0,0),new Vector3(w,h,length)));
                }
                float gait=Vector2.Dot(c.at-Start,Forward(.05236f))*4;
                Round(cream,0,.99f,0,.83f,.92f,1.81f);
                Round(dark,0,1.06f,-.43f,.84f,.87f,.97f);
                Round(dark,0,1.14f,.63f,.68f,.72f,.88f,-32);
                Round(cream,0,1.3f,1.02f,.44f,.54f,.63f,32);
                Round(H.events16CoatB,0,1.15f,1.27f,.41f,.24f,.24f);
                Round(dark,0,.77f,-.93f,.055f,.82f,.055f);
                Round(H.events16Apple,0,1.28f,.76f,.7f,.69f,.09f,-32);
                for(int s=-1;s<=1;s+=2){
                    Round(dark,s*.19f,1.34f,1.12f,.096f,.09f,.08f);
                    Round(dark,s*.28f,1.47f,.93f,.29f,.11f,.16f);
                    Round(dark,s*.1f,1.17f,1.38f,.06f,.04f,.03f);
                    for(int k=-1;k<=1;k+=2){
                        float swing=Mathf.Sin(gait)*s*k*.125f;
                        Round(k==s?dark:cream,s*.235f,.53f,k*.53f+swing*.5f,.18f,.95f,.21f,-swing*60);
                        Round(dark,s*.235f,.09f,k*.53f+swing,.19f,.18f,.24f);
                    }
                }
                var fence=Matrix4x4.TRS(data.World(Prop(2).at,0),Quaternion.Euler(0,Prop(2).face*Mathf.Rad2Deg,0),Vector3.one);
                for(int side=-1;side<=1;side+=2){
                    Box(fence,H.events16Wood,new Vector3(0,.64f,2.6f*side),new Vector3(.17f,1.28f,.17f));
                    Box(fence,H.events16CoatD,new Vector3(0,1.25f,2.6f*side),new Vector3(.2f,.13f,.2f));
                }
                ref var bus=ref Prop(1);
                coach??=new Manners22Vehicles();
                coach.Begin();
                float busTravel=Vector2.Dot(bus.at-Start,Forward(bus.face));
                coach.Add(-84,2,Matrix4x4.TRS(data.World(bus.at,.01f),data.Orientation(bus.at,bus.face),Vector3.one),busTravel,0);
                coach.Draw();
            }
            internal override void Cleared(){base.Cleared();coach?.Dispose();coach=null;}
        }
    }
}
