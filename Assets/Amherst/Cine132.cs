using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The book owns the words, including substitutions and conditional endings.
        readonly struct Cine132Scene
        {
            internal readonly string id,start,finish;
            internal readonly bool step;
            internal Cine132Scene(string id,string start,string finish,bool step=false){
                this.id=id;this.start=start;this.finish=finish;this.step=step;
            }
        }
        static readonly Cine132Scene[] Cine132Book={
            new("overdue","cherry_bend","library_door"),
            new("couch","hobart_walk","fearing"),
            new("slice","pies_walk","pies",true),
            new("leaves","common_walk","common_walk"),
            new("railtrail","trail_flag","trail_end",true),
            new("gameday","stadium_gate","stadium_gate"),
            new("gourd","farm_walk","weigh"),
            new("hunt","chapel","kern"),
            new("longtable","cherry_bend","sight_table"),
            new("nightbus","bus_yard","bus_home"),
            new("professor","chapel","prof_end"),
            new("rides","fare_mullins","fare_college"),
            new("shine","school_walk","cover"),
            new("shortcut","mall","common_line"),
            new("squash","farm_walk","alley"),
            new("stuck","field_walk","hobart"),
            new("vega_arrival","fare_haigis","cover",true),
            new("vega_breakdown","cover","cover",true),
            new("vega_calendar","common_walk","cover",true),
            new("vega_grand_opening","cover","table_road",true),
            new("vega_hearing_run","cover","show_hall"),
            new("vega_parts","cover","cover"),
            new("vega_parts_dash","cover","show_hall",true),
            new("vega_petition","alley_walk","cover",true),
            new("vega_pie_rescue","pies_walk","cover"),
            new("vega_pitch","cover","cover",true),
            new("vega_shuttle","cover","common_line"),
            new("vega_stroll","common_walk","cover"),
            new("vega_survey","chapel","cover"),
            new("vega_tow","cover","cover",true),
            new("change_case","common_walk","cover"),
            new("change_hattie","lantern_1","common_east",true),
            new("change_ticket","lantern_3","change_taste",true),
            new("change_job","cover","cover"),
            new("cvs",null,null)
        };
        static int Cine132Find(string id){
            for(int i=0;i<Cine132Book.Length;i++)if(Cine132Book[i].id==id)return i;
            return -1;
        }

        int[] cine132Seen;
        int cine132Crew,cine132Row=-1,cine132Day;
        bool cine132End,cine132Online;
        Vector2 cine132Site;
        float cine132Wait;
        double cine132RemoteUntil;
        double cine136SnapshotAt;
        int cine136StartStamp=-1,cine136RemoteCrew;
        Vector2 cine136RemoteSite;
        int[] heard278;
        int candidoDay278;
        // Guests receive the weekday in the host clock, never the solo save's day.
        int Day278=>1+(coop16Client?routineGuestDay22:missions13Day);
        bool Heard278(int job)=>heard278!=null&&heard278[job]==Day278;

        // IDs survive book reordering and distinguish jobs offered by the same person.
        void Store278(Valley.Store store,bool save){
            if(!save){
                heard278=null;
                candidoDay278=store.Has("cine132.cvs.hello")?store.GetInt("cine132.cvs.hello"):0;
            }else store.SetInt("cine132.cvs.hello",candidoDay278);
            for(int i=0;i<missions13Book.Activities.Length;i++){
                if(save&&(heard278==null||heard278[i]==0))continue;
                string key="cine132."+missions13Book.Activities[i].Id+".offer";
                if(save)store.SetInt(key,heard278[i]);
                else if(store.Has(key)){
                    heard278??=new int[missions13Book.Activities.Length];
                    heard278[i]=store.GetInt(key);
                }
            }
        }
        internal bool Cine132Active=>cine132Body!=null;
        bool Cine132Safe=>coop29Away?Cine132Remote(Coop29Quarry):Cine132Active;
        bool Cine132Remote(int seat){
            if(!coop16On||seat==Coop16Me||Coop16Now>=cine132RemoteUntil||
                (cine132Crew&cine136RemoteCrew&(1<<seat))==0)return false;
            var g=coop16Guests[seat];
            return g!=null&&g.here&&g.heard&&Coop16Now-g.last<=1.5&&
                (g.flags&(F16Safe|F16Down|F16Indoors))==F16Safe&&(g.map-cine136RemoteSite).sqrMagnitude<=3600;
        }
        bool Cine132ProtectedCast(Missions13Actor actor){
            if(Cine132Active&&actor.body==cine132Body)return true;
            if(!coop16On||(actor.at-cine136RemoteSite).sqrMagnitude>400)return false;
            for(int i=0;i<coop16Guests.Length;i++)if(Cine132Remote(i))return true;
            return false;
        }
        bool Cine132Brake(Vector2 at,Vector2 way,float range){
            bool Ahead(Vector2 p){
                var d=p-at;
                float along=Vector2.Dot(d,way);
                return along>0&&along<range&&Mathf.Abs(d.x*way.y-d.y*way.x)<3.2f;
            }
            if(Cine132Active&&(Ahead(player)||Ahead(Move10Map(cine132Mark))))return true;
            if(!coop16On||cine132Crew==0||Coop16Now>=cine132RemoteUntil)return false;
            for(int i=0;i<coop16Guests.Length;i++){
                if(Cine132Remote(i)&&Ahead(coop16Guests[i].map))return true;
            }
            return false;
        }
        int Cine132Key=>2*cine132Row+(cine132End?1:0);
        void Cine132Store(Valley.Store store,bool save){
            Store278(store,save);
            if(save&&cine132Seen==null)return;
            if(!save)cine132Seen=null;
            for(int i=0;i<Cine132Book.Length;i++){
                if(save&&cine132Seen[2*i]==0&&cine132Seen[2*i+1]==0)continue;
                string key="cine132."+Cine132Book[i].id;
                if(save){
                    store.SetInt(key,cine132Seen[2*i]);
                    store.SetInt(key+".end",cine132Seen[2*i+1]);
                }else if(store.Has(key)){
                    cine132Seen??=new int[Cine132Book.Length*2];
                    cine132Seen[2*i]=store.GetInt(key);
                    cine132Seen[2*i+1]=store.GetInt(key+".end");
                }
            }
        }

        // Only a fresh start tags Goal. Retries also send a goal for step zero.
        // The reliable event can arrive before the guest has a mission snapshot.
        void Cine132Tag(ref A13.Event e,bool start){
            if(start&&e.Kind==A13.EventKind.Goal){
                int job=missions13.Now.Index;
                var at=missions13Starts[job];
                if(missions13.Now.Id=="rides"&&missions13.CastCount>0)
                    at=new Vector2(missions13.Cast[0].X,missions13.Cast[0].Y);
                cine132Crew=1<<coop29Starter;
                // Only the initiator borrows a camera. Nearby friends keep control.
                // Goal's spare slot uses the same host clock as mission snapshots.
                e.B=job+1;e.C=Coop16Stamp;e.X=at.x;e.Y=at.y;
            }else if(e.Kind==A13.EventKind.Done){
                e.X=missions13.In.X;e.Y=missions13.In.Y;
                cine132Crew=1<<coop16Subject;
            }else return;
            e.Heading=cine132Crew;
            if(start)e.Seconds=missions13Day+1;
        }
        void Cine132Event(in A13.Event e){
            bool end=e.Kind==A13.EventKind.Done;
            if(!end&&(e.Kind!=A13.EventKind.Goal||e.B<=0)){
                if(e.Kind==A13.EventKind.Goal){
                    cine132RemoteUntil=0;
                    if(cine136StartStamp>=0&&(!Cine132Active||coop16On))Cine132Stop();
                }
                if(e.Kind==A13.EventKind.Quit||e.Kind==A13.EventKind.Failed){
                    cine132RemoteUntil=0;Cine132Stop();
                }
                return;
            }
            cine132Crew=(int)e.Heading;
            cine136RemoteSite=new Vector2(e.X,e.Y);
            // A safe pose can also mean a menu. Allow five seconds to start and twelve to play.
            cine136RemoteCrew=cine132Crew;
            cine132RemoteUntil=Coop16Now+17;
            if(coop16ServerOn||Valley.Headless)return;
            Cine132Stop();
            int index=end?e.A:e.B-1;
            if((uint)index>=missions13Book.Activities.Length||(cine132Crew&(1<<Coop16Me))==0)return;
            if(!end){
                cine132Day=Mathf.Max(1,(int)e.Seconds);
                if(freedJob278==index){freedJob278=-1;return;}
            }
            Cine132Queue(Cine132Find(missions13Book.Activities[index].Id),end,cine136RemoteSite,end?-1:e.C);
        }
        void Cine132Queue(int row,bool end,Vector2 at,int startStamp=-1){
            if(row<0||coop16ServerOn||Valley.Headless)return;
            if(Cine132Active)Cine132Stop();
            cine132Row=row;cine132End=end;cine132Site=at;cine132Online=coop16On;
            cine136StartStamp=startStamp;
            cine132Wait=0;
            if(!coop16Client||cine132Day==0)cine132Day=missions13Day+1;
            if(cine132Seen!=null&&cine132Seen[Cine132Key]==cine132Day)cine132Row=-1;
            if(end&&(player-at).sqrMagnitude>3600)cine132Row=-1;
        }

        // A solo opening can span an automatic step change. Friends keep playing.
        float Cine136MissionDelta(float dt)=>!coop16On&&Cine132Active&&cine136StartStamp>=0?0:dt;

        bool Cine136OpeningReady(){
            if(cine136StartStamp<0)return true;
            if(coop16Client&&(!coop16MissionHeard||!Coop16Newer(coop16MissionStamp,cine136StartStamp)||
                Coop16Now-cine136SnapshotAt>1.5)){
                if(Cine132Active||cine132Wait>5)Cine132Stop();
                return false;
            }
            if(missions13.State==A13.State.Running&&missions13.Now.Id==Cine132Book[cine132Row].id&&
                (missions13.StepIndex==0||Cine132Active&&!coop16On))return true;
            Cine132Stop();return false;
        }

        // Never take the wheel from someone in motion. A distant call waits for the pickup.
        void Cine132Tick(float dt){
            if(cine132Row<0)return;
            if(!ready||!valleyOn||!lens||coop16On!=cine132Online||coop16ServerOn||Switch30Scene||
                active72||openingOn||Intro30Covers||street13Outcome!=0||Switch30Open||
                Cine132Active&&(page!=0||typing||inspecting||up14)||
                window16||cleanFrame||Move10Limp||RaceBusy23||QuestOn84){
                Cine132Stop();return;
            }
            if(!Cine132Active)cine132Wait+=dt;
            if(!Cine136OpeningReady())return;
            if(!Cine132Active){
                if(cine132End&&cine132Wait>5){Cine132Stop();return;}
                if(page!=0||typing||inspecting||(player-cine132Site).sqrMagnitude>3600||!walking&&(cruise||Mathf.Abs(speed)>1.5f)||
                    Bike29Riding||TriumphRiding||aboard14||Coop16Riding||Swim21Swimming||up14||
                    shotCamera&&!Intro278||missions13FadeLeft>0||!folk9On||folk9Library==null)return;
                if(Intro278)IntroShotEnd();
                if(returningTalk32){KeyOff36();speakerTalk32=null;}
                if(!Cine132Prepare()){Cine132Stop();return;}
                // The fight tick already ran. Clear the swing before publishing this pose.
                if(bat132Active)Bat132Cancel();
                cine132Seen??=new int[Cine132Book.Length*2];
                cine132Seen[Cine132Key]=cine132Day;
            }
            if(!Cine132Frame(dt))Cine132Stop();
        }
    }
}
