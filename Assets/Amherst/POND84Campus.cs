using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        sealed class CouchPond84:StoryPond84
        {
            internal override string Id=>"couch";
            internal override string Title=>"Security Deposit";
            protected override string Speaker=>"Fourth-floor walk-up";
            protected override int Hello=>11;
            protected override int Loss=>15;
            protected override Vector2 Center=>new(-470,430);
            readonly Vector2[] route=new Vector2[211];
            int last;
            float speed,distance;
            bool saved,split;
            Vector2 side;
            protected override bool Survey(Homecoming g,out Vector2 at,out float face){
                at=Center;face=0;
                // Follow the pavement at one-meter intervals, rejecting dead ends and uphill runs.
                for(int n=0;n<7;n++){
                    var seed=Center+Vector2.up*((n+1)/2*(n%2==0?3:-3));
                    if(!g.RoadNear(seed,out var road)||road.type>2||road.width<2.2f)continue;
                    for(int sign=-1;sign<=1;sign+=2){
                        var f=WorldData.Direction(road.heading)*sign;
                        var r=Right(f);
                        var start=road.point+r*(road.width+1.6f);
                        // The grass shoulder is safe here if all three people clear the asphalt.
                        if(g.TownView.Paving(start)==1||g.TownView.Paving(start-f*2)==1||g.TownView.Paving(start+f*2)==1)continue;
                        if(!host.Foot42(g,start)||!host.Foot42(g,start-f*2)||!host.Foot42(g,start+f*2))continue;
                        route[0]=road.point+r*1.1f;
                        var dir=f;
                        last=0;
                        float y=g.TownData.Height(route[0]),length=0;
                        while(last<210){
                            var next=route[last]+dir;
                            if(!g.RoadNear(next,out var m)||m.type>2||m.distance>m.width||!Dry(g,next))break;
                            var along=WorldData.Direction(m.heading);
                            if(Vector2.Dot(along,dir)<0)along=-along;
                            if(Vector2.Dot(along,dir)<.8f)break;
                            var pt=m.point+Right(along)*1.1f;
                            if(!Dry(g,pt)||!Dry(g,pt+Right(along))||!Dry(g,pt-Right(along)))break;
                            var step=pt-route[last];
                            if(Vector2.Dot(step.normalized,along)<.6f||step.sqrMagnitude<.25f||g.TownData.Height(pt)-g.TownData.Height(route[last])>.13f)break;
                            length+=step.magnitude;route[++last]=pt;dir=along;
                        }
                        if(length<95||y-g.TownData.Height(route[last])<1.5f)continue;
                        side=r;at=start;face=WorldData.Heading(f);return true;
                    }
                }
                return false;
            }
            protected override void Set(Homecoming g,Vector2 at,float face){
                speed=distance=0;saved=split=false;
                Home=route[0];Goal=route[last];
                var f=WorldData.Direction(face);
                host.Events16FolkAdd(21,at-f*2,face,Color.yellow);
                host.Events16FolkAdd(22,at+f*2,face,Color.blue);
            }
            internal override bool Reach(Homecoming g)=>base.Reach(g)||Phase==1&&Near(g.Events16Player,Home,4)
                ||Phase==3&&Near(g.Events16Player,Goal,5);
            protected override string ActionText(Homecoming g)=>Phase switch {
                0=>"{Use} Join the couch race",
                1=>Person(0).act84==0?"{Use} Push from the back":"{Use} Push again!",
                2=>"",
                3=>"{Use} Brace hay   Hold {Use} Let it split",
                _=>""
            };
            internal override bool HasAlt=>Phase==3;
            internal override void Alt(Homecoming g){
                if(Phase!=3)return;
                split=true;Phase=4;Mark(Home,"Stand back!");
            }
            internal override void Use(Homecoming g){
                if(Phase==0){
                    Join(125);Say(12);Mark(Home,"Push the couch twice");
                    Person(0).pace=1.8f;Person(0).goal=Home;
                }else if(Phase==1){
                    if(!Near(Person(0).at,Home,.3f))return;
                    if(Person(0).act84==0)Person(0).act84=2;
                    else{
                        Phase=2;speed=2.2f;Mark(Goal,"Run downhill with the couch");
                        Person(0).act84=1;
                    }
                }else if(Phase==3){
                    saved=true;Phase=4;Mark(Home,"Watch the landing");
                }
            }
            protected override void Run(Homecoming g,float dt){
                ref var rider=ref Person(0);
                if(Phase==1){
                    if(!Near(rider.at,Home,.25f)){
                        var v=Home-rider.at;
                        rider.face+=Mathf.Clamp(Events16Angle(rider.face,WorldData.Heading(v)),-dt*5,dt*5);
                        rider.at=Vector2.MoveTowards(rider.at,Home,dt*1.8f);
                        rider.goal=rider.at;
                    }else rider.pace=0;
                    return;
                }
                int k=Mathf.Min(last-1,(int)distance);
                var a=route[k];var b=route[k+1];
                float grade=(g.TownData.Height(a)-g.TownData.Height(b))/Mathf.Max(.2f,(a-b).magnitude);
                speed=Mathf.Clamp(speed+dt*(9.81f*grade-.012f*speed*speed-(Phase==2?.12f:0)),1.7f,6.2f);
                distance=Mathf.Min(last,distance+speed*dt/Mathf.Max(.35f,(b-a).magnitude));
                k=Mathf.Min(last-1,(int)distance);
                Home=Vector2.Lerp(route[k],route[k+1],distance-k);
                rider.at=Home;rider.goal=Home;rider.pace=.1f;rider.face=WorldData.Heading(b-a);
                for(int i=1;i<=2;i++){
                    ref var runner=ref Person(i);
                    var target=route[Mathf.Min(k+3,last)]+side*(i==1?1.3f:-1.3f);
                    runner.pace=Near(runner.at,target,.4f)?0:3.7f;
                    host.Events20WalkFoot(g,ref runner.at,ref runner.face,target,runner.pace,dt,true);
                    runner.goal=runner.at;
                }
                if(Phase==2&&distance>last*.4f){Phase=3;Say(13);Mark(Goal,"Beat it to the hay! {Use} Brace");}
                if(distance>=last){
                    if(!saved)rider.act84=3;
                    End(saved?14:split?16:15,saved?Prize.Complete:split?Prize.Keep:Prize.None);
                }
            }
            internal override int Reward(Prize p,int number)=>p==Prize.Complete?75:p==Prize.Keep?25:0;
        }

        sealed class GoosePond84:StoryPond84
        {
            internal override string Id=>"mascot";
            internal override string Title=>"Fowl Trouble";
            protected override string Speaker=>"The goose";
            protected override int Hello=>17;
            protected override int Loss=>21;
            protected override Vector2 Center=>new(-1719,1157);
            static readonly Vector2 gate=new(-1632,1405);
            Vector2 end,back;
            float tail,scare;
            protected override bool Survey(Homecoming g,out Vector2 at,out float face){
                at=Center;face=0;
                // Stay on the approaches to the east stands, clear of the stadium wall.
                for(int j=0;j<9;j++){
                    end=gate+Vector2.right*j*2;
                    if(!Dry(g,end))continue;
                    for(int i=0;i<17;i++){
                        back=WorldData.Direction(((i+1)/2)*(i%2==0?1:-1)*.07f);
                        int n=2;
                        for(;n<212;n++)if(!Dry(g,end+back*n))break;
                        for(int d=n-12;d>=100;d-=4){
                            var start=end+back*d;
                            if(!host.Foot42(g,start)||!host.Foot42(g,start+back*9))continue;
                            at=start;face=WorldData.Heading(-back);return true;
                        }
                    }
                }
                return false;
            }
            protected override void Set(Homecoming g,Vector2 at,float face){
                Goal=end;tail=scare=0;
                host.Events16FolkAdd(4,at+back*9,face,new Color(.47f,.32f,.15f));
            }
            internal override bool HasAlt=>Phase==2;
            internal override bool Reach(Homecoming g)=>base.Reach(g)||Phase is 1 or 2&&Near(g.Events16Player,Person(0).at,7);
            protected override string ActionText(Homecoming g)=>Phase switch {
                0=>"{Use} Escort him to halftime",
                1 or 2 when !g.Events16Walking=>"Leader: stop + {Use} for goose",
                1=>"To the stands   {Use} Shoo dog",
                2=>"{Use} Shoo   Hold {Use} Sacrifice tail",
                _=>""
            };
            internal override void Alt(Homecoming g){
                if(Phase==2){Person(0).act84=3;Phase=4;Person(1).pace=0;Mark(Goal,"Lead the tailless goose to halftime");}
            }
            internal override void Use(Homecoming g){
                if(Phase==0){Join(100);Say(18);Mark(Goal,"Lead him to the stands");return;}
                if(!g.Events16Walking&&!g.coop29Helper.HasValue){
                    if(Mathf.Abs(g.Events16Speed)>=1)return;
                    Phase=5;Mark(Person(0).at,"Stop for the goose");return;
                }
                scare=5;tail=0;
            }
            protected override void Run(Homecoming g,float dt){
                ref var goose=ref Person(0);ref var dog=ref Person(1);
                var p=g.Events16Player;
                if(Phase==5){
                    if(g.Events16Walking||!Near(p,goose.at,9)){Phase=2;Mark(Goal,"Lead him to the stands");}
                    else{
                        var seat=p+Right(WorldData.Direction(g.Events16Heading))*1.25f;
                        goose.pace=3.6f;
                        host.Events20WalkFoot(g,ref goose.at,ref goose.face,seat,goose.pace,dt,true);
                        goose.goal=goose.at;
                        if(!Near(goose.at,seat,1.15f))return;
                        goose.act84=2;Phase=3;Mark(Goal,"Leader drives to halftime");
                    }
                }
                if(Phase==3){
                    if(g.Events16Walking){
                        Phase=2;goose.act84=0;
                        goose.at+=Right(WorldData.Direction(goose.face))*1.35f;
                        Mark(Goal,"Lead him to the stands");
                    }
                    else{
                        goose.at=goose.goal=p;goose.face=g.Events16Heading;goose.pace=.1f;
                    }
                }
                if(Phase!=3){
                    goose.pace=Near(goose.at,p,1.7f)?0:4.5f;
                    if(goose.pace>0)host.Events20WalkFoot(g,ref goose.at,ref goose.face,p,goose.pace,dt,true);
                    goose.goal=goose.at;
                    if(Phase==1&&Near(goose.at,Goal,(Start-Goal).magnitude*.58f)){
                        Phase=2;Say(19);scare=0;Mark(Goal,"Keep the dog off his tail");
                    }
                }
                if(Phase!=4){
                    scare-=dt;
                    dog.goal=scare>0?dog.at+(dog.at-goose.at).normalized*5:goose.at;
                    dog.pace=scare>0?2:Phase==1?3.6f:5.6f;
                    host.Events20WalkFoot(g,ref dog.at,ref dog.face,dog.goal,dog.pace,dt,true);
                    dog.goal=dog.at;
                    if(Phase!=3&&scare<=0&&Near(dog.at,goose.at,1.65f)){
                        tail+=dt;if(tail>4){End(21);return;}
                    }else tail=0;
                }
                if(Near(goose.at,Goal,6)&&Near(p,Goal,7))End(Phase==4?22:20,Phase==4?Prize.Keep:Prize.Complete);
            }
            internal override int Reward(Prize p,int number)=>p==Prize.Complete?90:p==Prize.Keep?35:0;
        }

        sealed class RingPond84:StoryPond84
        {
            internal override string Id=>"ring";
            internal override string Title=>"In Stereo";
            protected override string Speaker=>"Newlywed";
            protected override int Hello=>23;
            protected override int Loss=>28;
            protected override Vector2 Center=>new(-916,60);
            Vector2 box;
            protected override bool Survey(Homecoming g,out Vector2 at,out float face){
                at=Center;face=0;
                for(int i=0;i<45;i++){
                    var p=Center+Vector2.up*(i%2==0?i:-i);
                    for(int j=0;j<68;j++){
                        var a=p+Vector2.left*j;
                        if(!Wet(g,a))continue;
                        int d=0;
                        while(d<76&&Wet(g,a+Vector2.left*d))d++;
                        if(d<28)break;
                        for(int k=6;k<14;k++){
                            var bank=a+Vector2.right*k;
                            if(!host.Foot42(g,bank)||!Dry(g,bank))continue;
                            bool clear=true;
                            for(int x=1;x<k;x++)if(!Bank(g,a+Vector2.right*x))clear=false;
                            if(!clear)continue;
                            at=bank;box=a+Vector2.left*(d-3);face=WorldData.Heading(Vector2.left);return true;
                        }
                        break;
                    }
                }
                return false;
            }
            protected override void Set(Homecoming g,Vector2 at,float face){Goal=box;}
            internal override bool HasAlt=>Phase==3;
            internal override bool Reach(Homecoming g)=>base.Reach(g)||Phase is 1 or 2&&Near(g.Events16Player,Goal,2.5f)
                ||Phase==3&&Near(g.Events16Player,Start,4);
            protected override string ActionText(Homecoming g)=>Phase switch{
                0=>"{Use} Retrieve her ring box",
                1 or 2=>"{Use} Open the floating box",
                3=>"{Use} Hand it over   Hold {Use} Drown it",
                _=>""
            };
            internal override void Use(Homecoming g){
                if(Phase==0){Join(155);Mark(Goal,"Swim to the floating box");}
                else if(Phase is 1 or 2){
                    Phase=3;Say(25);Mark(Start,"It's a wire! Return to shore");
                }else if(Phase==3)End(26,Prize.Complete);
            }
            internal override void Alt(Homecoming g){if(Phase==3)End(27,Prize.Keep);}
            protected override void Run(Homecoming g,float dt){
                if(Phase==1&&Near(g.Events16Player,Goal,(Goal-Start).magnitude*.65f)){
                    Phase=2;Say(24);
                    Mark(Goal,"Catch the drifting box");
                }
                if(Phase==2){
                    var drift=Goal+Vector2.up*(.46f*dt);
                    if(Near(drift,box,7)&&Wet(g,drift)){
                        Goal=drift;host.events16Mark=drift;
                    }
                }
            }
            internal override int Reward(Prize p,int number)=>p==Prize.Complete?80:p==Prize.Keep?15:0;
        }
    }
}
