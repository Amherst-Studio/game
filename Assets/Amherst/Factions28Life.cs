using UnityEngine;

// Factions28: daily life. Who is there, where they stand, how they walk and what they say. Host only.
// Pure code like the rules: the world is asked through Factions28Solid and Factions28Sight, spoken lines leave
// through Factions28Voice (all in Factions28.cs).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // ------------------------------------------------------------ places (DESIGN.md, sections 2 and 5)
        enum Faction28Do:byte{Stand,Talk,Sit,Phone,Crouch,Point}
        // a,b: metres along the yard's road and towards it. fa,fb: where they look; for Phone the other end of the pacing.
        readonly struct Faction28Spot {
            public readonly float a,b,fa,fb;public readonly Faction28Do does;
            public Faction28Spot(Faction28Do does,float a,float b,float fa,float fb){this.does=does;this.a=a;this.b=b;this.fa=fa;this.fb=fb;}
        }
        static Faction28Spot Factions28Stands(float a,float b,float fa,float fb)=>new Faction28Spot(Faction28Do.Stand,a,b,fa,fb);
        static Faction28Spot Factions28Talks(float a,float b,float fa,float fb)=>new Faction28Spot(Faction28Do.Talk,a,b,fa,fb);
        static Faction28Spot Factions28Sits(float a,float b,float fa,float fb)=>new Faction28Spot(Faction28Do.Sit,a,b,fa,fb);
        // yard, part of the day (morning, day, afternoon, evening, rain), six places.
        static readonly Faction28Spot[][][] factions28Places={
            new[]{
                Factions28OverduesDay(),Factions28OverduesDay(),
                new[]{Factions28Sits(4.8f,-2,6,-2),Factions28Sits(7.2f,-2,6,-2),Factions28Stands(6,-3.6f,6,-2),
                    Factions28Stands(0,-3.5f,0,10),Factions28Talks(-6.9f,3,-6,3),Factions28Talks(-5.1f,3,-6,3)},
                new[]{Factions28Talks(-6.9f,3,-6,3),Factions28Talks(-5.1f,3,-6,3),Factions28Talks(-6,3.9f,-6,3),Factions28Talks(-6,2.1f,-6,3),
                    new Faction28Spot(Faction28Do.Phone,11,5,11,-4),Factions28Stands(0,-3.5f,0,10)},
                // rain: close to the van
                new[]{Factions28Stands(-5.8f,-6.6f,-2,-7),Factions28Stands(-3.8f,-4.7f,-3.8f,4),Factions28Talks(-2.4f,-4.7f,-1,-4.7f),
                    Factions28Talks(-1,-4.7f,-2.4f,-4.7f),Factions28Stands(.4f,-4.7f,.4f,4),Factions28Stands(1.8f,-6.8f,-2,-7)}},
            new[]{
                new[]{Factions28Sits(-4.75f,-6,-4,-6),Factions28Sits(-3.25f,-6,-4,-6),Factions28Stands(-1.6f,-4.4f,-4,-6),
                    Factions28Stands(0,3.5f,0,16),Factions28Stands(2,-4,0,3.5f),Factions28Stands(3,8.6f,1.5f,7)},
                new[]{Factions28Stands(0,3.5f,0,16),new Faction28Spot(Faction28Do.Crouch,-5.6f,6.6f,-4.5f,7),
                    new Faction28Spot(Faction28Do.Point,-6.4f,8.2f,-4.5f,7),Factions28Stands(-2,-4,-4,-6),
                    Factions28Sits(-4.75f,-6,-4,-6),Factions28Sits(-3.25f,-6,-4,-6)},
                new[]{Factions28Sits(4.9f,-6,6.1f,-6),Factions28Sits(7.3f,-6,6.1f,-6),Factions28Stands(6.1f,-7.7f,6.1f,-6),
                    Factions28Stands(0,3.5f,0,16),Factions28Talks(-1.6f,-1,.2f,-1),Factions28Talks(.2f,-1,-1.6f,-1)},
                // evening: whoever is not in the circle stands by the bikes, so that twins can be apart
                new[]{Factions28Stands(-6,7.4f,-4.5f,7),Factions28Talks(-.9f,-1,0,-1),Factions28Talks(.9f,-1,0,-1),
                    Factions28Stands(3,8.6f,1.5f,7),Factions28Talks(0,-.1f,0,-1),Factions28Talks(0,-1.9f,0,-1)},
                // rain: nobody sits
                new[]{Factions28Stands(0,3.5f,0,16),Factions28Talks(-.9f,-1,.9f,-1),Factions28Talks(.9f,-1,-.9f,-1),
                    Factions28Stands(3,8.6f,1.5f,7),Factions28Stands(-5,1,0,3),Factions28Stands(6,1,0,3)}}};
        // 11:00 to 16:00: two talk by the van, one on the phone.
        static Faction28Spot[] Factions28OverduesDay()=>new[]{
            Factions28Talks(-2.8f,-4.6f,-1.4f,-4.6f),Factions28Talks(-1.4f,-4.6f,-2.8f,-4.6f),new Faction28Spot(Faction28Do.Phone,11,5,11,-4),
            Factions28Sits(4.8f,-2,6,-2),Factions28Sits(7.2f,-2,6,-2),Factions28Stands(6,-3.6f,6,-2)};
        // Where a member who is out of the fight goes: the two lawn chairs, then places of their own beside the crate.
        static readonly Vector2[][] factions28OutPlaces={          // a, b
            new[]{new Vector2(4.8f,-2),new Vector2(7.2f,-2),new Vector2(6,-.5f),new Vector2(4.7f,-.7f),new Vector2(7.3f,-.7f),new Vector2(7.6f,-3.5f)},
            new[]{new Vector2(4.9f,-6),new Vector2(7.3f,-6),new Vector2(6.1f,-4.5f),new Vector2(4.8f,-4.7f),new Vector2(7.4f,-4.7f),new Vector2(7.7f,-7.5f)}};
        static Vector2 Factions28OutPlace(int yard,int k)=>Factions28Point(yard,factions28OutPlaces[yard][k].x,factions28OutPlaces[yard][k].y);
        static Vector2 Factions28Crate(int yard)=>yard==0?Factions28Point(0,6,-2):Factions28Point(1,6.1f,-6);

        readonly int[] factions28At=new int[12],factions28Order=new int[6];
        readonly int[] factions28Round=new int[2],factions28Key={-1,-1};
        readonly float[] factions28Change={300,420},factions28Chat={8,12},factions28Stood=new float[12],factions28Hands=new float[12];
        readonly float[] factions28Side={1,-1,1,-1,1,-1,1,-1,1,-1,1,-1},factions28Stroll=new float[12];
        readonly bool[] factions28Back=new bool[12],factions28Stale={true,true};
        readonly int[,] factions28Line3={{-1,-1,-1},{-1,-1,-1}};            // who forms the line, or searches
        readonly int[] factions28Out=new int[12];           // 1 + the place of one who is out, 0: none
        bool factions28Entering;Vector2 factions28Into;     // walking to a place of one's own: a seat may lie in a solid thing
        readonly float[][] factions28Verge={new float[41],new float[41]};     // b of the verge at a = -200..200
        int factions28Tickno=1;

        // ------------------------------------------------------------ the verge: the yard's side of the road
        void Factions28Verges(){
            for(int y=0;y<2;y++){
                var verge=factions28Verge[y];
                for(int way=-1;way<=1;way+=2){
                    float last=32;
                    for(int k=20;k>=0&&k<=40;k+=way){
                        float a=-200+k*10;
                        for(float b=20;b<=70;b+=.5f)if(Factions28Road(Factions28Point(y,a,b),y)){last=b-1.5f;break;}
                        verge[k]=last;
                    }
                }
            }
        }
        float Factions28VergeAt(int yard,float a){
            float x=Mathf.Clamp((a+200)/10,0,39.999f);int k=(int)x;
            return Mathf.Lerp(factions28Verge[yard][k],factions28Verge[yard][k+1],x-k);
        }

        // ------------------------------------------------------------ players
        bool Factions28Anyone(int yard,float reach){
            for(int p=0;p<Factions28Seats;p++){
                var w=factions28Who[p];
                if(w.here&&(w.map-factions28Centre[yard]).sqrMagnitude<reach*reach)return true;
            }
            return false;
        }
        float Factions28Nearest(Vector2 at){
            float best=1e18f;
            for(int p=0;p<Factions28Seats;p++){
                var w=factions28Who[p];
                if(w.here)best=Mathf.Min(best,(w.map-at).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }
        // Whose business the yard is minding: the worst state of any player.
        static int Factions28Rank(Faction28State s)=>s switch{
            Faction28State.Hostile=>6,Faction28State.Searching=>5,Faction28State.Last=>4,Faction28State.First=>3,
            Faction28State.Calming=>2,Faction28State.Watching=>1,_=>0};
        int Factions28Urgent(int yard){
            int who=-1,rank=0;
            for(int p=0;p<Factions28Seats;p++){
                int r=Factions28Rank(factions28Mood[yard,p].state);
                if(factions28Who[p].here&&r>rank){rank=r;who=p;}
            }
            return who;
        }

        // ------------------------------------------------------------ the routine
        void Factions28Routine(float dt){
            for(int y=0;y<2;y++)Factions28Live(y,dt);
            factions28Tickno++;
        }
        int Factions28Part()=>factions28Wet?4:factions28RuleHour>=19||factions28RuleHour<6?3:factions28RuleHour>=16?2:factions28RuleHour>=12?1:0;
        bool Factions28Twins(int yard,int i,int j)=>factions28Names[yard*6+i]==factions28Names[yard*6+j];
        int Factions28TooClose(int yard,Faction28Spot[] spots,int n){
            int bad=0;
            for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
                if(!Factions28Twins(yard,i,j))continue;
                var a=spots[factions28Order[i]];var b=spots[factions28Order[j]];
                if((a.a-b.a)*(a.a-b.a)+(a.b-b.b)*(a.b-b.b)<6.5f*6.5f)bad++;
            }
            return bad;
        }
        // The first n places of the hour, handed round. Two copies of one body never stand within 6 m.
        void Factions28Assign(int yard,int part,int n){
            var spots=factions28Places[yard][part];
            for(int k=0;k<6;k++)factions28Order[k]=k<n?(k+factions28Round[yard])%n:k;
            int bad=Factions28TooClose(yard,spots,n);
            for(int pass=0;pass<3&&bad>0;pass++)
                for(int i=0;i<n&&bad>0;i++)for(int j=i+1;j<n&&bad>0;j++){
                    (factions28Order[i],factions28Order[j])=(factions28Order[j],factions28Order[i]);
                    int now=Factions28TooClose(yard,spots,n);
                    if(now<bad)bad=now;
                    else (factions28Order[i],factions28Order[j])=(factions28Order[j],factions28Order[i]);
                }
            for(int k=0;k<6;k++)factions28At[yard*6+k]=factions28Order[k];
        }
        Faction28Spot Factions28SpotOf(Faction28Member m)=>factions28Places[m.yard][Factions28Part()][factions28At[m.index]];
        static float Factions28Heading(Vector2 v)=>Mathf.Atan2(v.x,-v.y);      // as WorldData.Heading
        static void Factions28Face(Faction28Member m,Vector2 at,float dt){
            m.face=at;
            var d=at-m.map;
            if(d.sqrMagnitude<.01f)return;
            m.heading=Mathf.MoveTowardsAngle(m.heading*Mathf.Rad2Deg,Factions28Heading(d)*Mathf.Rad2Deg,240*dt)*Mathf.Deg2Rad;
        }
        // Straight to their place: nobody is there to see it.
        void Factions28Settle(Faction28Member m){
            var s=Factions28SpotOf(m);
            m.map=m.goal=Factions28Point(m.yard,s.a,s.b);
            m.face=Factions28Point(m.yard,s.fa,s.fb);
            m.heading=Factions28Heading(m.face-m.map);
            m.seated=s.does==Faction28Do.Sit&&Sit215Yard(m.map);m.pace=0;m.onFoot=false;
            m.pose=s.does==Faction28Do.Crouch?Life21Pose.Crouch:s.does==Faction28Do.Phone?Life21Pose.Film:Life21Pose.None;   // Film: the phone
        }

        void Factions28Live(int yard,float dt){
            bool near=Factions28Anyone(yard,200);
            // A walker on the verge can be in sight of a player who is far from the yard.
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                near|=m.present&&m.onFoot&&Factions28Nearest(m.map)<100;
            }
            int part=Factions28Part(),want=factions28Want[yard];
            if(near&&(factions28Change[yard]-=dt)<=0){
                factions28Round[yard]++;
                factions28Change[yard]=240+(factions28Round[yard]*97+yard*131)%300;      // every 4 to 9 minutes
            }
            int key=part+want*8+(factions28Round[yard]%360)*64;
            if(want>0&&key!=factions28Key[yard]){factions28Key[yard]=key;Factions28Assign(yard,part,want);}
            Factions28Presence(yard);
            if(!near){factions28Stale[yard]=true;return;}        // nobody within 200 m: nobody moves
            int who=Factions28Urgent(yard);
            var state=who<0?Faction28State.Unaware:factions28Mood[yard,who].state;
            bool jump=factions28Stale[yard];factions28Stale[yard]=false;
            bool armed=state==Faction28State.Last||state==Faction28State.Hostile||state==Faction28State.Searching;
            if(state==Faction28State.Last||state==Faction28State.Searching)Factions28Choose(yard,who);
            else if(state!=Faction28State.Hostile)factions28Line3[yard,0]=factions28Line3[yard,1]=factions28Line3[yard,2]=-1;
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if(!m.present||!m.outOfFight)factions28Out[i]=0;
                if(!m.present||Factions28Fights(m))continue;            // the fight moves its own
                m.pace=0;
                if(jump&&!m.onFoot&&!m.down&&!m.outOfFight)Factions28Settle(m);
                if(m.down)continue;
                bool bat=factions28Owns[i]==Faction28Arm.Bat;
                if(!armed||m.outOfFight)m.arm=Faction28Arm.None;
                else if(bat&&m.arm==Faction28Arm.None)m.arm=Faction28Arm.Bat;
                // The roles of a fight end with it.
                if(m.role!=Faction28Role.Leave){m.role=Faction28Role.None;m.target=-1;}
                if(m.onFoot){Factions28Transit(m,dt);continue;}
                if(m.outOfFight){Factions28Retire(m,dt);continue;}
                factions28Hands[i]=0;
                if(state==Faction28State.Hostile)continue;                       // the fight's own
                if(state==Faction28State.First||state==Faction28State.Last)Factions28Warned(m,who,state,dt);
                else if(state==Faction28State.Searching&&Factions28Picked(m)>=0)Factions28Look(m,who,dt);
                else if(i%6==0&&state==Faction28State.Watching&&Factions28Caller(yard,out var caller))Factions28Meet(m,caller,dt);
                else Factions28Daily(m,dt);
            }
            if(state<=Faction28State.Watching)Factions28Idle(yard,dt);
        }

        // ------------------------------------------------------------ coming and going
        static bool Factions28Fights(Faction28Member m)=>m.role>=Faction28Role.Attack&&m.role<=Faction28Role.Cover;
        void Factions28Presence(int yard){
            int want=factions28Want[yard];
            bool fresh=factions28Fresh[yard],close=!fresh&&Factions28Anyone(yard,130);
            if(fresh&&factions28Counted)factions28Fresh[yard]=false;
            for(int i=0;i<6;i++){
                var m=factions28Members[yard*6+i];
                if(m.dead){m.present=m.onFoot=false;continue;}
                if(i<want){
                    if(!m.present){
                        var s=Factions28SpotOf(m);
                        if(!close&&(fresh||Factions28Nearest(Factions28Point(yard,s.a,s.b))>95)){
                            m.present=true;m.role=Faction28Role.None;m.down=m.outOfFight=false;
                            Factions28Settle(m);
                        }else if(Factions28Appear(yard,i,out var from)){
                            m.present=m.onFoot=true;m.role=Faction28Role.None;m.seated=m.down=m.outOfFight=false;
                            m.pose=Life21Pose.None;m.map=from;m.heading=Factions28Heading(factions28Centre[yard]-from);
                        }
                    }else if(m.role==Faction28Role.Leave)m.role=Faction28Role.None;      // turns back
                }else if(m.present&&!Factions28Fights(m)){
                    // At once only where nobody can see them: it is the member that counts, not the yard.
                    if(fresh||Factions28Nearest(m.map)>95){m.present=m.onFoot=false;m.role=Faction28Role.None;}
                    else if(m.role!=Faction28Role.Leave){
                        m.onFoot=true;m.role=Faction28Role.Leave;m.seated=false;m.arm=Faction28Arm.None;
                        // along the verge, away from whoever is nearest
                        factions28Stroll[m.index]=Factions28Nearest(Factions28Point(yard,100,Factions28VergeAt(yard,100)))>
                            Factions28Nearest(Factions28Point(yard,-100,Factions28VergeAt(yard,-100)))?1:-1;
                    }
                }
            }
        }
        // A spot on the verge over 95 m from every player, the nearer end first.
        bool Factions28Appear(int yard,int i,out Vector2 p){
            for(float a=100+i*2;a<=200;a+=5)for(int way=-1;way<=1;way+=2){
                p=Factions28Point(yard,a*way,Factions28VergeAt(yard,a*way));
                if(Factions28Nearest(p)>97&&!Factions28Solid(p,yard))return true;
            }
            p=default;return false;
        }
        void Factions28Transit(Faction28Member m,float dt){
            int y=m.yard;
            var d=m.map-factions28Centre[y];
            float a=Vector2.Dot(d,factions28U[y]),b=Vector2.Dot(d,factions28V[y]);
            m.pose=Life21Pose.None;m.seated=false;
            Vector2 goal;
            if(m.role==Faction28Role.Leave){
                if(Factions28Nearest(m.map)>95&&!Factions28Inside(m.map,y,0)){m.present=m.onFoot=false;m.role=Faction28Role.None;return;}
                float verge=Factions28VergeAt(y,a),next=a+factions28Stroll[m.index]*6;
                goal=b<verge-1.5f?Factions28Point(y,a,verge):Factions28Point(y,next,Factions28VergeAt(y,next));
            }else{
                if(Factions28Inside(m.map,y,-1)){m.onFoot=false;return;}
                var s=Factions28SpotOf(m);
                float off=a-s.a,next=a-Mathf.Sign(off)*6;
                goal=Mathf.Abs(off)>6&&b>Factions28VergeAt(y,a)-3?Factions28Point(y,next,Factions28VergeAt(y,next)):Factions28Point(y,s.a,s.b);
            }
            m.goal=goal;
            Factions28Walk(m,goal,1.5f,dt);
        }
        // To a place of one's own: round whatever is in the way, also when it is close (m.pace 0: held up).
        void Factions28Approach(Faction28Member m,Vector2 goal,Vector2 place,float speed,float dt){
            factions28Entering=true;factions28Into=place;
            Factions28Walk(m,goal,speed,dt);
            factions28Entering=false;
        }
        // Onto a seat without a jump: walk to just in front of it, turn to what it faces, then slide back onto it while
        // the sit pose blends in. True: sitting, or on the way down.
        bool Factions28SitDown(Faction28Member m,Vector2 seat,Vector2 look,float speed,float dt){
            if(m.seated&&(seat-m.map).sqrMagnitude<1){
                m.map=Vector2.MoveTowards(m.map,seat,.75f*dt);m.pace=0;          // .3 m in .4 s
                Factions28Face(m,look,dt);
                return true;
            }
            m.seated=false;
            var ahead=(look-seat).normalized;
            var front=seat+ahead*.3f;
            if((front-m.map).sqrMagnitude>.01f){
                Factions28Approach(m,front,seat,speed,dt);
                if(m.pace>0||(seat-m.map).sqrMagnitude>.81f)return false;        // on the way, or held up
            }
            m.pace=0;
            if(Factions28Treads(m.map,seat))return false;                        // a player stands there
            float turn=Factions28Heading(ahead)*Mathf.Rad2Deg;
            m.heading=Mathf.MoveTowardsAngle(m.heading*Mathf.Rad2Deg,turn,240*dt)*Mathf.Deg2Rad;
            m.seated=Mathf.Abs(Mathf.DeltaAngle(m.heading*Mathf.Rad2Deg,turn))<10;
            return m.seated;
        }
        // Somebody is on the seat, or one who is out has it for theirs.
        bool Factions28Taken(Faction28Member m,Vector2 seat){
            for(int i=m.yard*6;i<m.yard*6+6;i++){
                var o=factions28Members[i];
                if(o==m||!o.present)continue;
                if((o.map-seat).sqrMagnitude<.36f)return true;
                if(factions28Out[i]>0&&(Factions28OutPlace(m.yard,factions28Out[i]-1)-seat).sqrMagnitude<.36f)return true;
            }
            return false;
        }
        // The first place nobody has and nobody is on: the chairs first.
        int Factions28Claim(Faction28Member m){
            for(int k=0;k<6;k++){
                var at=Factions28OutPlace(m.yard,k);bool free=true;
                for(int i=m.yard*6;i<m.yard*6+6&&free;i++){
                    var o=factions28Members[i];
                    free=o==m||!o.present||factions28Out[i]!=k+1&&(o.map-at).sqrMagnitude>=.36f;
                }
                if(free)return k;
            }
            return 2+m.index%4;
        }
        // Out of the fight: hands up for a moment, then slowly to a chair, or bent over beside the crate.
        void Factions28Retire(Faction28Member m,float dt){
            int i=m.index;
            // A fourth one down has no rag doll left: bent over on the spot until the time is up.
            if(m.downFor>0){m.seated=false;m.pose=Life21Pose.Crouch;return;}
            if(m.pose==Life21Pose.HandsUp&&(factions28Hands[i]+=dt)<3){m.seated=false;return;}
            if(factions28Out[i]==0)factions28Out[i]=Factions28Claim(m)+1;
            int k=factions28Out[i]-1;
            var spot=Factions28OutPlace(m.yard,k);
            m.goal=spot;
            if(k<2){
                if(Factions28SitDown(m,spot,Factions28Crate(m.yard),.8f,dt)){m.pose=Life21Pose.Winded;return;}
                // on the way, or turning to sit
                if(m.pace>0||(spot-m.map).sqrMagnitude<=.81f){m.pose=Life21Pose.None;return;}
            }else if((spot-m.map).sqrMagnitude>.04f){
                m.seated=false;
                Factions28Approach(m,spot,spot,.8f,dt);
                if(m.pace>0){m.pose=Life21Pose.None;return;}
            }
            // there, or held up short of it: winded where they are
            m.seated=false;m.pace=0;
            Factions28Face(m,Factions28Crate(m.yard),dt);
            m.pose=Life21Pose.Crouch;
        }
        void Factions28Daily(Faction28Member m,float dt){
            var s=Factions28SpotOf(m);
            var at=Factions28Point(m.yard,s.a,s.b);
            if(s.does==Faction28Do.Phone){
                var goal=factions28Back[m.index]?Factions28Point(m.yard,s.fa,s.fb):at;
                if((goal-m.map).sqrMagnitude<.5f)factions28Back[m.index]=!factions28Back[m.index];
                m.seated=false;m.pose=Life21Pose.Film;m.goal=goal;
                Factions28Walk(m,goal,.8f,dt);
                return;
            }
            float far=(at-m.map).sqrMagnitude;
            m.goal=at;
            // A seat that one who is out has: stand by it.
            if(s.does==Faction28Do.Sit&&Sit215Yard(at)&&(m.seated||!Factions28Taken(m,at))){
                m.pose=Life21Pose.None;
                Factions28SitDown(m,at,Factions28Point(m.yard,s.fa,s.fb),1.1f,dt);
                return;
            }
            if(far>.09f){
                m.seated=false;m.pose=Life21Pose.None;
                Factions28Walk(m,at,1.1f,dt);
                if(m.pace>0||(at-m.map).sqrMagnitude>2.25f)return;      // stopped close by: that will do
            }
            m.pace=0;
            Factions28Face(m,Factions28Point(m.yard,s.fa,s.fb),dt);
            m.seated=false;
            switch(s.does){
                case Faction28Do.Talk:m.pose=((int)(factions28Played/3)+m.index)%3==0?Life21Pose.Speak:Life21Pose.Listen;break;
                case Faction28Do.Crouch:m.pose=Life21Pose.Crouch;break;
                case Faction28Do.Point:m.pose=((int)(factions28Played/4)&1)==0?Life21Pose.Point:Life21Pose.Shake;break;
                default:m.pose=m.index%6==0?Life21Pose.Hips:Life21Pose.None;break;
            }
        }

        // Somebody who stands just outside, empty handed, wants a word: the lead walks over, near enough for GREET.
        bool Factions28Caller(int yard,out int who){
            for(who=0;who<Factions28Seats;who++){
                var w=factions28Who[who];
                if(!w.here||!w.foot||w.armed||w.vel.sqrMagnitude>1)continue;
                float o=Factions28Outside(w.map,yard);
                if(o>0&&o<=8)return true;
            }
            return false;
        }
        void Factions28Meet(Faction28Member m,int who,float dt){
            var at=factions28Who[who].map;
            var d=at-factions28Centre[m.yard];
            var goal=factions28Centre[m.yard]+new Vector2(Mathf.Clamp(d.x,1.5f-Factions28HalfX,Factions28HalfX-1.5f),
                Mathf.Clamp(d.y,1.5f-Factions28HalfY,Factions28HalfY-1.5f));
            m.seated=false;m.goal=goal;
            if((goal-m.map).sqrMagnitude>1){
                m.pose=Life21Pose.None;
                Factions28Walk(m,goal,1.4f,dt);
                if(m.pace>0)return;
            }
            m.pose=Life21Pose.None;
            Factions28Face(m,at,dt);
        }

        // ------------------------------------------------------------ warnings and searching
        // Three: the warner and the two nearest.
        void Factions28Choose(int yard,int who){
            var at=factions28Who[who].map;
            for(int k=0;k<3;k++){
                int now=factions28Line3[yard,k];
                if(now>=0&&Factions28Able(factions28Members[now])&&(k>0||now==factions28Mood[yard,who].warner||factions28Mood[yard,who].warner<0))continue;
                int best=-1;float near=1e18f;
                if(k==0&&factions28Mood[yard,who].warner>=0&&Factions28Able(factions28Members[factions28Mood[yard,who].warner]))
                    best=factions28Mood[yard,who].warner;
                else for(int i=yard*6;i<yard*6+6;i++){
                    var m=factions28Members[i];
                    if(!Factions28Able(m)||m.onFoot||i==factions28Line3[yard,0]||i==factions28Line3[yard,1]||i==factions28Line3[yard,2])continue;
                    float d=(m.map-at).sqrMagnitude;
                    if(d<near){near=d;best=i;}
                }
                // no one place twice
                for(int j=0;j<3;j++)if(j!=k&&factions28Line3[yard,j]==best)factions28Line3[yard,j]=-1;
                factions28Line3[yard,k]=best;
            }
        }
        int Factions28Picked(Faction28Member m){
            for(int k=0;k<3;k++)if(factions28Line3[m.yard,k]==m.index)return k;
            return -1;
        }
        // The inner side of the player, well away from the way out.
        Vector2 Factions28Inner(int yard,int who){
            var at=factions28Who[who].map;
            var out_=(factions28Mood[yard,who].exit-at).normalized;
            var to=factions28Centre[yard]-at;
            var inner=to.sqrMagnitude>1?to.normalized:-out_;
            return Vector2.Dot(inner,out_)>.17f?-out_:inner;          // 80 degrees: a line of three stays beyond 60
        }
        void Factions28Warned(Faction28Member m,int who,Faction28State state,float dt){
            var mood=factions28Mood[m.yard,who];
            var at=factions28Who[who].map;
            var inner=Factions28Inner(m.yard,who);
            var side=new Vector2(-inner.y,inner.x);
            int place=state==Faction28State.Last?Factions28Picked(m):m.index==mood.warner?0:-1;
            m.seated=false;
            Vector2 goal;float pace;
            if(place>=0){
                goal=state==Faction28State.First?at+inner*3.5f:at+inner*4+side*(place==0?0:place==1?-1.3f:1.3f);
                pace=state==Faction28State.First?1.6f:1.8f;
                m.role=state==Faction28State.First?Faction28Role.Warn:Faction28Role.Line;
            }else{
                // Nobody stands in the way out.
                var from=m.map-at;
                var way=(mood.exit-at).normalized;
                if(from.sqrMagnitude<8*8&&Vector2.Dot(from.normalized,way)>.5f){
                    goal=at+inner*6+side*((m.index%6-2.5f)*.9f);pace=1.6f;
                }else{goal=m.map;pace=0;}
            }
            m.goal=goal;
            bool there=(goal-m.map).sqrMagnitude<.09f;
            if(!there&&pace>0){
                m.pose=Life21Pose.None;factions28Stood[m.index]=0;
                Factions28Walk(m,goal,pace,dt);
                if(m.pace>0)return;
            }
            m.pace=0;
            Factions28Face(m,at,dt);
            factions28Stood[m.index]+=dt;
            m.pose=place<0?Life21Pose.None:state==Faction28State.Last?Life21Pose.Guard
                :factions28Stood[m.index]<2?Life21Pose.Point:Life21Pose.Speak;
        }
        void Factions28Look(Faction28Member m,int who,float dt){
            int place=Factions28Picked(m);
            var seen=factions28Case[m.yard,who].seen;
            var toYard=(factions28Centre[m.yard]-seen).normalized;
            var goal=seen+new Vector2(-toYard.y,toYard.x)*((place-1)*1.6f);
            m.role=Faction28Role.Search;m.seated=false;m.goal=goal;
            if((goal-m.map).sqrMagnitude>.36f){
                Factions28Walk(m,goal,2,dt);
                if(m.pace>0){m.pose=Life21Pose.None;return;}
            }
            m.pace=0;m.pose=Life21Pose.Look;
        }

        // ------------------------------------------------------------ walking: the only mover
        static readonly float[] factions28Bends={0,35,70,100,135};
        static Vector2 Factions28Bend(Vector2 v,float degrees){
            float r=degrees*Mathf.Deg2Rad,c=Mathf.Cos(r),s=Mathf.Sin(r);
            return new Vector2(v.x*c-v.y*s,v.x*s+v.y*c);
        }
        // A step that ends within half a metre of a player on foot only ever leads away from them; .8 m of a rider.
        bool Factions28Treads(Vector2 from,Vector2 to){
            for(int p=0;p<Factions28Seats;p++){
                var w=factions28Who[p];
                if(!w.here||!w.foot&&!w.saddle||w.down)continue;
                float near=(to-w.map).sqrMagnitude;
                if(near<(w.saddle?.64f:.25f)&&near<(from-w.map).sqrMagnitude)return true;
            }
            return false;
        }
        // Moves one step towards goal and returns the new place (also written to m.map). m.pace: 0..1 of a walk, 0: blocked
        // or there. Never onto the road, past the leash (unless coming or going on foot), into a solid thing or a car,
        // within .6 m of another member or within .5 m of a player on foot.
        Vector2 Factions28Walk(Faction28Member m,Vector2 goal,float speed,float dt){
            var d=goal-m.map;float far=d.magnitude;
            if(m.down||m.dead||dt<=0||far<.05f){m.pace=0;return m.map;}
            float step=Mathf.Min(far,speed*dt),side=factions28Side[m.index];
            var straight=d/far;
            for(int turn=0;turn<2;turn++)for(int k=turn;k<factions28Bends.Length;k++){
                var way=Factions28Bend(straight,factions28Bends[k]*(turn==0?side:-side));
                var to=m.map+way*step;
                if(!Factions28May(m,to)){
                    // close enough: no circling round a taken spot
                    if(k==0&&turn==0&&far<1.2f&&!factions28Entering){m.pace=0;return m.map;}
                    continue;
                }
                if(turn==1)factions28Side[m.index]=-side;
                m.map=to;m.pace=Mathf.Clamp01(step/dt/1.4f);
                m.heading=Mathf.MoveTowardsAngle(m.heading*Mathf.Rad2Deg,Factions28Heading(way)*Mathf.Rad2Deg,540*dt)*Mathf.Deg2Rad;
                return to;
            }
            m.pace=0;return m.map;
        }
        bool Factions28May(Faction28Member m,Vector2 to){
            var from=m.map;int y=m.yard;
            float gap=Factions28RoadGap(to,y);
            if(gap<=0&&gap<=Factions28RoadGap(from,y))return false;              // already on it: only off it
            if(!m.onFoot){
                float o=Factions28Outside(to,y);
                if(o>Factions28Leash&&o>Factions28Outside(from,y))return false;
            }
            if(Factions28Solid(to,y)&&!Factions28Solid(from,y)
                &&!(factions28Entering&&(to-factions28Into).sqrMagnitude<.49f))return false;
            if(Factions28Treads(from,to))return false;
            for(int i=y*6;i<y*6+6;i++){
                var g=factions28Members[i];
                if(g==m||!g.present)continue;
                float near=(to-g.map).sqrMagnitude;
                if(near<.36f&&near<(from-g.map).sqrMagnitude)return false;
            }
            return true;
        }

        // ------------------------------------------------------------ lines
        static readonly string[] factions28Situations={"idle","notice","first","last","stay","struck","bike","shot","car","hurt",
            "flee","leave","again","accident","insult","police","greet","pay","refuse","won","beaten"};
        static readonly string[] factions28Tags={"eve","day","lead","old","car","foot","bike","sit","rain"};
        readonly string[][] factions28Text=new string[42][];                 // yard*21 + situation
        readonly int[][] factions28Marks=new int[42][];
        readonly int[] factions28Recent=new int[12],factions28RecentAt=new int[2];   // the last six of each yard
        // At load: the lines of one yard and situation in file order, "text|tag". The order numbers them on every machine.
        void Factions28SetLines(int yard,int situation,string[] raw){
            var text=new string[raw.Length];var marks=new int[raw.Length];
            for(int i=0;i<raw.Length;i++){
                var part=(raw[i]??"").Split('|');
                text[i]=part[0].Length>0&&part[0].Length<=46?part[0]:null;      // the bubble holds 46
                for(int k=1;k<part.Length;k++){
                    int tag=System.Array.IndexOf(factions28Tags,part[k].Trim());
                    if(tag>=0)marks[i]|=1<<tag;else text[i]=null;
                }
            }
            factions28Text[yard*21+situation]=text;factions28Marks[yard*21+situation]=marks;
        }
        // The text of line number 'line' of a yard and situation, as sent. null: no such line.
        string Factions28Line(int yard,byte situation,byte line){
            if((uint)yard>1||situation>=21)return null;
            var text=factions28Text[yard*21+situation];
            return text!=null&&line<text.Length?text[line]:null;
        }
        bool Factions28Fits(Faction28Member m,int tags){
            if(tags==0)return true;
            bool evening=factions28RuleHour>=17||factions28RuleHour<5;
            if((tags&1)!=0&&!evening||(tags&2)!=0&&evening)return false;
            if((tags&4)!=0&&m.index%6!=0)return false;
            if((tags&8)!=0&&m.index!=6&&m.index!=7&&m.index!=10)return false;      // Walter or Sunita
            if((tags&48)!=0){
                int who=m.target;
                if(who<0){
                    float near=1e18f;
                    for(int p=0;p<Factions28Seats;p++){
                        var w=factions28Who[p];
                        if(w.here&&(w.map-m.map).sqrMagnitude<near){near=(w.map-m.map).sqrMagnitude;who=p;}
                    }
                }
                if(who<0)return false;
                if((tags&16)!=0&&factions28Who[who].foot||(tags&32)!=0&&!factions28Who[who].foot)return false;
            }
            if((tags&64)!=0){
                bool bike=false;
                for(int i=0;i<factions28Bikes.Length;i++)bike|=(factions28Bikes[i].map-m.map).sqrMagnitude<36;
                if(!bike)return false;
            }
            if((tags&128)!=0){
                int sitting=0;
                for(int i=m.yard*6;i<m.yard*6+6;i++)if(factions28Members[i].present&&factions28Members[i].seated)sitting++;
                if(sitting<2)return false;
            }
            return (tags&256)==0||factions28Wet;
        }
        bool Factions28Heard(int yard,int key){
            for(int i=0;i<6;i++)if(factions28Recent[yard*6+i]==key)return true;
            return false;
        }
        // Host. Picks a line that fits and was not among the last six of that yard.
        void Factions28Say(int member,string situation){
            if(!Factions28Host||(uint)member>11)return;
            var m=factions28Members[member];
            int s=System.Array.IndexOf(factions28Situations,situation);
            if(!m.present||m.dead||s<0)return;
            int y=m.yard;
            var text=factions28Text[y*21+s];var marks=factions28Marks[y*21+s];
            if(text==null)return;
            int n=0;
            for(int l=0;l<text.Length&&l<256;l++)if(text[l]!=null&&Factions28Fits(m,marks[l])&&!Factions28Heard(y,s*256+l+1))n++;
            if(n==0)return;
            int pick=(int)((uint)(factions28Tickno*7919+member*31+s*131+factions28RecentAt[y]*17)%(uint)n);
            for(int l=0;l<text.Length&&l<256;l++){
                if(text[l]==null||!Factions28Fits(m,marks[l])||Factions28Heard(y,s*256+l+1)||pick-->0)continue;
                factions28Recent[y*6+factions28RecentAt[y]]=s*256+l+1;
                factions28RecentAt[y]=(factions28RecentAt[y]+1)%6;
                Factions28Voice(member,(byte)s,(byte)l,text[l]);
                return;
            }
        }
        // Now and then somebody says something to nobody, while a player is near enough to hear it.
        void Factions28Idle(int yard,float dt){
            if((factions28Chat[yard]-=dt)>0)return;
            factions28Chat[yard]=18+(factions28Tickno%23);
            int first=factions28Tickno%6;
            for(int k=0;k<6;k++){
                var m=factions28Members[yard*6+(first+k)%6];
                if(!m.present||m.down||m.outOfFight||m.onFoot||m.pace>0||Factions28Nearest(m.map)>15)continue;
                Factions28Say(m.index,"idle");
                return;
            }
        }
    }
}
