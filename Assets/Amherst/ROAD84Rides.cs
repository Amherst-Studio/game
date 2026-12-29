using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        sealed class RideRoad84:TripRoad84
        {
            internal override string Id=>"ride";
            internal override string Title=>"Wrong Ride";
            protected override Vector2 Corner=>new(-402.6f,1660);
            protected override int Intro=>0;
            protected override string Offer=>"{Use} Let the suit in";
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?260:p==Prize.Kick?40:140;
            float course,brake,peak;
            int turns;
            Vector2 previous;
            bool pursuit;
            Material dye;
            internal override void Cleared(){base.Cleared();Events16Drop(ref dye);}
            internal override void Draw(Homecoming g,WorldData data){
                base.Draw(g,data);
                if(Phase!=30||H.events16Say!=LinesRoad84[3].text)return;
                if(!dye){
                    dye=Valley.NewMaterial("Lit");
                    if(dye)dye.SetColor("_BaseColor",new Color(.025f,.15f,.9f));
                }
                var bills=Matrix4x4.TRS(data.World(Prop(1).at,.03f),Quaternion.Euler(0,Prop(1).face*Mathf.Rad2Deg,0),Vector3.one);
                for(int i=0;i<7;i++)
                    Box(bills,i%3==0?H.events16CoatD:dye,new Vector3(.13f*i,.015f,.27f*Mathf.Sin(i*4)),new Vector3(.16f,.045f,.085f));
            }
            protected override void Setup(Homecoming g,float face){
                H.Events16PropAdd(5,Start,face);
                H.Events16PropAdd(26,Start,face);
                pursuit=false;peak=brake=0;turns=0;
            }
            protected override void Meet(Homecoming g,float dt){
                if(CanStart(g)&&Near(g.DriverRoad84,Start,6)&&elapsed>1)Use(g);
            }
            protected override void Play(Homecoming g,float dt){
                if(Phase==1){
                    if(!Load(g,dt))return;
                    Say(1);course=g.Events16Heading;previous=g.DriverRoad84;
                }
                if(!Ride(g))return;
                Vector2 p=g.DriverRoad84;
                float speed=Mathf.Abs(g.Events16Speed);
                if(Phase==2){
                    Goal(turns==0?new(-346.4f,1587.8f):new(-275,1542.3f),turns==0?"Leader: make two turns":"One more turn");
                    if(Near(previous,p,17)||Mathf.Abs(Events16Angle(course,g.Events16Heading))<.94f)return;
                    previous=p;course=g.Events16Heading;
                    if(++turns<2)return;
                    if(!Route(g,g.StationRoad84,out var station))return;
                    Phase=3;Say(2);g.Events20CallPolice(2);
                    Goal(station,"Lose cops / stop at station / slam brakes");
                    return;
                }
                pursuit|=g.StreetStars>=1;
                if((Near(p,Mark,16)||g.HandoffRoad84()&&brake<=0)&&speed<3&&g.StreetStars>0){End(g,Prize.Complete,5);return;}
                peak=Mathf.Max(speed,peak-dt*3);
                if(g.BrakeRoad84&&peak>=10)brake=1.6f;
                brake-=dt;
                if(brake>0&&speed<1.5f){End(g,Prize.Kick,4);return;}
                if(!pursuit&&elapsed>10){H.Events16FailKind(g,"dispatch");return;}
                if(pursuit&&g.StreetStars==0&&elapsed>4){
                    Goal(p,"Lost them. Stop for your cut");
                    if(speed<1)End(g,Prize.Keep,3);
                }else Goal(Mark,"Lose cops / station / slam brakes");
            }
            void End(Homecoming g,Prize pay,int line){
                if(g.StreetStars is 1 or 2)g.StreetSetStars(0);
                ref var f=ref Actor(0);
                f.act84=0;f.at=g.DriverRoad84+Right(g.Events16Heading)*1.65f;
                if(!Dry(g,f.at))f.at=g.DriverRoad84-Right(g.Events16Heading)*1.65f;
                Prop(1).at=f.at;Prop(1).face=g.Events16Heading;
                f.goal=f.at+Forward(g.Events16Heading+1)*12;f.pace=pay==Prize.Complete?0:3;
                Finish(pay,line);
            }
        }

        sealed class LaborRoad84:TripRoad84
        {
            internal override string Id=>"labor";
            internal override string Title=>"Breathe, Honey";
            protected override Vector2 Corner=>new(1002.5f,1565.4f);
            protected override int Intro=>6;
            protected override int Duration=>150;
            protected override int Crowd=>2;
            protected override string Offer=>"{Use} Drive them to the clinic";
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?55:185;
            int strikes,hits;
            bool helped;
            internal override bool Reach(Homecoming g)=>Phase==0?base.Reach(g):
                Phase==4&&!helped&&strikes>0&&CloseToLeader(g);
            internal override string Prompt(Homecoming g)=>Phase==0?base.Prompt(g):
                Reach(g)?Timed("{Use} Reassure him   +1 calm"):"";
            internal override void Use(Homecoming g){
                if(Phase==0){base.Use(g);return;}
                if(!Reach(g))return;
                Help(g);helped=true;strikes--;
            }
            float previousY,settle;
            protected override void Accept(Homecoming g){
                helped=false;hits=g.Events16Impacts;strikes=0;settle=previousY=0;
            }
            protected override void Play(Homecoming g,float dt){
                if(Phase==1){
                    if(!Load(g,dt))return;
                    Say(7);
                    if(!Route(g,g.ClinicRoad84,out var clinic))return;
                    Goal(clinic,"Clinic   Calm 3/3");
                }
                if(!Ride(g))return;
                float y=Valley.PlayerVel.y;
                settle-=dt;
                if(settle<=0&&(hits!=g.Events16Impacts&&g.Events16LastDv>3||y-previousY>3.6f)){
                    strikes++;settle=1.2f;
                }
                hits=g.Events16Impacts;previousY=y;
                if(strikes>=3){Finish(Prize.None,11);return;}
                if(Phase==2&&(elapsed>12||strikes>0&&elapsed>4)){Say(8);Phase=3;}
                if(Phase==3&&elapsed>4){
                    Actor(0).act84=11;Say(9);Phase=4;
                }
                bool arrived=Near(g.DriverRoad84,Mark,17);
                Goal(Mark,arrived?"Stop here":strikes==0?"Clinic   Calm 3/3":strikes==1?"Clinic   Calm 2/3":"Easy!   Calm 1/3");
                if(arrived&&Mathf.Abs(g.Events16Speed)<1.6f&&Street(g,Mark))Finish(strikes==2?Prize.Keep:Prize.Complete,10);
            }
        }
    }
}
