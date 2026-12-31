using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Cine132Angle { Wide, Shoulder, Portrait }
        struct Cine132Shot {
            internal Cine132Angle angle;
            internal ViewTalk32 view;
            internal int take;
            internal bool crowded;
        }
        struct Cine351Zone {
            internal Vector2 center,lens,speaker,hero;
            internal float stripR,stripR2;
            internal bool hasHero;
        }
        readonly Cine351Zone[] cine351Zones=new Cine351Zone[Net16.Net16Session.MaxPeers];
        int cine351Count;
        bool cine351HadWait;
        const float Cine351StripR=.48f,Cine351StopMargin=.72f,Cine351Near2=25*25;

        static Vector2 Cine351Short(Vector2 from,Vector2 to){
            var d=to-from;float length=d.magnitude;
            return length>1?to-d*(.5f/length):to;
        }
        void Cine351AddZone(Vector2 lensMap,Vector2 speakerMap,bool hasHero,Vector2 heroMap,float stripR){
            if(cine351Count>=cine351Zones.Length)return;
            // End short of the people talking: who passes behind them is not in the way.
            speakerMap=Cine351Short(lensMap,speakerMap);
            if(hasHero)heroMap=Cine351Short(lensMap,heroMap);
            var mid=hasHero?(lensMap+speakerMap+heroMap)*(1f/3f):(lensMap+speakerMap)*.5f;
            cine351Zones[cine351Count++]=new Cine351Zone{
                center=mid,lens=lensMap,speaker=speakerMap,hero=heroMap,
                stripR=stripR,stripR2=stripR*stripR,hasHero=hasHero
            };
        }

        // Snapshot active conversation strips once per crowd tick so idle frames pay nothing.
        void Cine351Refresh(){
            cine351Count=0;
            if(!coop16ServerOn&&!Valley.Headless){
                if(Cine132Active&&cine132Count>0&&cine132Body.rig?.head!=null){
                    int cut=cine132Cut>=0&&cine132Cut<cine132Count?cine132Cut:0;
                    ref var shot=ref cine132Shots[cut];
                    var view=shot.view;
                    bool both=walking&&shot.angle!=Cine132Angle.Portrait&&
                        Vector3.Dot(view.turn*Vector3.forward,cine132Hero-view.eye)>0;
                    Cine351AddZone(Move10Map(view.eye),Move10Map(cine132Face),both,Move10Map(cine132Hero),Cine351StripR);
                }else if(Intro278&&lens!=null){
                    var view=lastTalk32.fov>0?lastTalk32:wideTalk32;
                    var face=speakerTalk32?.head!=null?EyesTalk32(speakerTalk32):data.World(introShotSite,1.1f);
                    var hero=walking?walker.position+Vector3.up*(1.62f*PlayerSize):data.World(player,1.2f);
                    bool both=walking&&Vector3.Dot(view.turn*Vector3.forward,hero-view.eye)>0;
                    Cine351AddZone(Move10Map(view.eye),Move10Map(face),both,Move10Map(hero),Cine351StripR);
                }
            }
            // Include remote guests whose crowd this game simulates, using only state already known here.
            if(coop16On&&cine132Crew!=0&&Coop16Now<cine132RemoteUntil){
                for(int i=0;i<coop16Guests.Length;i++){
                    if(i==Coop16Me||!Cine132Remote(i))continue;
                    if(coop16Client?!Coop29InGroup(i):Coop29Keeper(i)!=255)continue;
                    var g=coop16Guests[i];
                    var speaker=(g.map-cine136RemoteSite).sqrMagnitude<400?cine136RemoteSite:g.map;
                    var fwd=WorldData.Direction((g.pose.menClear>>4)*Mathf.PI/8);
                    bool both=(g.flags&F16Walking)!=0&&(g.map-speaker).sqrMagnitude>.25f&&(g.map-speaker).sqrMagnitude<256;
                    Cine351AddZone(speaker-fwd*5.2f,speaker,both,g.map,.85f);
                }
            }
            if(cine351Count==0&&cine351HadWait){
                cine351HadWait=false;
                if(folkReady)for(int i=0;i<folks.Length;i++)folks[i].cine132Wait=false;
            }
        }

        static float Cine351PointSeg2(Vector2 p,Vector2 a,Vector2 b,out Vector2 closest){
            var ab=b-a;
            float len2=ab.sqrMagnitude;
            float t=len2>1e-6f?Mathf.Clamp01(Vector2.Dot(p-a,ab)/len2):0;
            closest=a+ab*t;
            return (p-closest).sqrMagnitude;
        }

        static float Cine351SegSeg2(Vector2 p0,Vector2 p1,Vector2 q0,Vector2 q1){
            var dp=p1-p0;var dq=q1-q0;
            float denom=dp.x*dq.y-dp.y*dq.x;
            if(Mathf.Abs(denom)>1e-6f){
                var r=q0-p0;
                float u=(r.x*dq.y-r.y*dq.x)/denom;
                float v=(r.x*dp.y-r.y*dp.x)/denom;
                if(u>=0&&u<=1&&v>=0&&v<=1)return 0;
            }
            float best=Cine351PointSeg2(p0,q0,q1,out _);
            best=Mathf.Min(best,Cine351PointSeg2(p1,q0,q1,out _));
            best=Mathf.Min(best,Cine351PointSeg2(q0,p0,p1,out _));
            return Mathf.Min(best,Cine351PointSeg2(q1,p0,p1,out _));
        }

        static float Cine351ZoneDist2(in Cine351Zone z,Vector2 p,out Vector2 closest){
            float d2=Cine351PointSeg2(p,z.lens,z.speaker,out closest);
            if(z.hasHero){
                float dHero=Cine351PointSeg2(p,z.lens,z.hero,out var cHero);
                if(dHero<d2){d2=dHero;closest=cHero;}
            }
            return d2;
        }

        bool Cine351Inside(Vector2 p){
            for(int i=0;i<cine351Count;i++){
                ref readonly var z=ref cine351Zones[i];
                if((p-z.center).sqrMagnitude>Cine351Near2)continue;
                if(Cine351ZoneDist2(in z,p,out _)<z.stripR2)return true;
            }
            return false;
        }

        // Single test per nearby walker: let anyone already inside walk out, hold others a step short.
        bool Cine351Test(Vector2 p,Vector2 dir,float cruiseSpeed,bool waiting,out Vector2 guard){
            guard=default;
            float lead=Cine351StopMargin+cruiseSpeed*.28f+(waiting?.2f:0);
            var ahead=p+dir*lead;
            bool block=false;
            for(int i=0;i<cine351Count;i++){
                ref readonly var z=ref cine351Zones[i];
                if((p-z.center).sqrMagnitude>Cine351Near2)continue;
                float d2=Cine351ZoneDist2(in z,p,out var closest);
                if(d2<z.stripR2)return false;
                float hit2=Cine351SegSeg2(p,ahead,z.lens,z.speaker);
                if(z.hasHero)hit2=Mathf.Min(hit2,Cine351SegSeg2(p,ahead,z.lens,z.hero));
                if(hit2<z.stripR2)block=true;
                float edge=z.stripR+.3f;
                if(d2<edge*edge&&d2>1e-6f)guard=(p-closest)/Mathf.Sqrt(d2);
            }
            return block;
        }
        readonly Cine132Shot[] cine132Shots=new Cine132Shot[3];
        int cine132Count,cine132Cut;
        int cine134CutFrame=-2;

        void Cine134Cut(){
            cine134CutFrame=Time.frameCount;
            CutHistory();
        }
        float cine132Time,cine132Length,cine132Held;
        UnityEngine.InputSystem.Controls.ButtonControl cine132Button;
        Vector3 cine132Face,cine132Hero,cine132Axis,cine132Mark;
        Missions13Body cine132Body;
        bool cine132Own,cine132Camera;
        string cine132Who,cine132Title;

        Missions13Actor Cine132Actor(string who){
            if(candidoMan?.body?.rig!=null&&candidoMan.name==who)return candidoMan;
            foreach(var actor in missions13Actors)
                if(actor.here&&!actor.down&&actor.name==who&&actor.body?.rig!=null)return actor;
            for(int i=missions13Leaving.Count-1;i>=0;i--){
                var actor=missions13Leaving[i];
                if(actor.name==who&&actor.body?.rig!=null&&actor.body.doll==null)return actor;
            }
            foreach(var giver in missions13Givers)
                if(giver!=null&&giver.name==who&&giver.body?.rig!=null)return giver;
            return null;
        }

        bool Cine132Prepare(){
            var row=Cine132Book[cine132Row];
            int job=missions13Book.Find(row.id);
            var a=job>=0?missions13Book.Activities[job]:null;
            var line=cine132End?a?.Ending[0]:row.step?a.Steps[0].Lines[0]:null;
            A13.Person person=null;
            if(a!=null)person=missions13Book.People[line?.Who??a.Giver];
            // Tomas places the call for Jasper's timed run.
            if(a==null||!cine132End&&row.id=="vega_hearing_run"){
                string caller=a==null?"candido":"tomas";
                foreach(var p in missions13Book.People)if(p.Id==caller){person=p;break;}
            }
            if(person==null)return false;
            cine132Who=person.Name;
            cine132Title=a!=null?a.Texts[a.Title]:"The Vintage";
            var actor=Cine132Actor(cine132Who);
            Vector2 mark=cine132Site;
            int place=a!=null?missions13Book.FindPlace(cine132End?row.finish:row.start):-1;
            if(place>=0&&row.id!="rides"){
                var spot=Missions13Kerb(missions13Book.Places[place]);
                if((spot-mark).sqrMagnitude<18*18)mark=spot;
            }
            if(actor!=null&&(actor.at-mark).sqrMagnitude<20*20)mark=actor.at;
            else actor=null;
            if(!Cine132Stand(ref mark))return false;
            cine132Mark=StandingPoint(mark);
            var direction=player-mark;
            cine132Axis=new Vector3(direction.x,0,-direction.y).normalized;
            cine132Hero=walking?walker.position+Vector3.up*(1.62f*PlayerSize):data.World(player,1.2f);
            cine132Own=actor==null;
            string wear=null;
            if(a!=null)foreach(var def in a.Actors)
                if(def.Who>=0&&missions13Book.People[def.Who]==person){wear=def.Wear;break;}
            cine132Body=actor?.body??Missions13Person(person.Look,person.Id,wear);
            if(cine132Body?.rig?.head==null)return false;
            cine132Time=cine132Held=0;cine132Cut=-1;cine132Button=null;
            cine132Body.rig.steps48.Clear48();
            Cine132Pose(0);
            cine132Face=EyesTalk32(cine132Body.rig);
            Cine134Obstacles();
            cine132Count=0;
            Cine132Add(cine132End?Cine132Angle.Portrait:Cine132Angle.Wide);
            if(walking&&direction.sqrMagnitude>=1&&direction.sqrMagnitude<=16)
                Cine132Add(Cine132Angle.Shoulder);
            Cine132Add(cine132End?Cine132Angle.Wide:Cine132Angle.Portrait);
            if(cine132Count==0)return false;

            // Enter on the nearest clear angle. Keep the other angles for internal cuts.
            var start=returningTalk32?lastTalk32:new ViewTalk32(lens);
            float best=float.PositiveInfinity;
            int first=0;
            for(int i=0;i<cine132Count;i++){
                var view=cine132Shots[i].view;
                float travel=Mathf.Max(Vector3.Distance(start.eye,view.eye)/travelLimit278,Quaternion.Angle(start.turn,view.turn)/turnLimit278);
                if(travel>=best||!ClearTalk32(start.eye,view.eye))continue;
                first=i;best=travel;
            }
            if(first!=0)(cine132Shots[0],cine132Shots[first])=(cine132Shots[first],cine132Shots[0]);

            // The existing subtitle owns the voice, including any line already in progress.
            if(missions13SaidLeft>0&&missions13Speaker==cine132Who)face127MissionPending=true;
            float speech=line!=null?A13.Engine.Reading(a.Texts[line.Text]):0;
            cine132Length=Mathf.Clamp(Mathf.Max(speech,missions13SaidLeft)+1.9f,cine132Count==3?7.2f:5.8f,12);
            return true;
        }

        bool Cine132Stand(ref Vector2 at){
            float gap=walking?1.05f:3.2f;
            for(int i=-1;i<24;i++){
                var p=i<0?at:at+WorldData.Direction(i*Mathf.PI/4)*(gap+i/8);
                if((p-player).sqrMagnitude<gap*gap||town.Tile(p)==null||!Missions13Free(p)||ParkedAt(p,.46f))continue;
                if(Cine132Crowded(p,p,.58f))continue;
                at=p;return true;
            }
            return false;
        }

        // A pose belongs to the picture only. Orders, riders and network positions keep advancing.
        void Cine132Pose(float dt){
            var body=cine132Body;
            if(!body.root)return;
            body.root.SetActive(true);
            body.root.transform.SetPositionAndRotation(cine132Mark,Quaternion.LookRotation(cine132Axis));
            var rig=body.rig;
            Face315Address(rig,Coop16Me);
            bool speaking=Missions13Speaking(cine132Who);
            string clip=speaking?(cine132End?"gestic_talk_relaxed_01":"gestic_talk_neutral_01"):
                (cine132End?"gestic_listen_accept_02":"gestic_listen_neutral_01");
            body.clock+=dt;
            FolkSteps48(rig,body.clock,dt,0,folk9Library.sets[rig.person.female?1:0][clip],cadence59:1);
            body.outfit?.Hold(rig);
            body.outfit?.Show(1);
        }

        bool Cine132Crowded(Vector2 start,Vector2 end,float width){
            var delta=end-start;
            float len=Mathf.Max(.001f,delta.sqrMagnitude);
            bool InWay(Vector2 p){
                var v=p-start;
                return (v-delta*Mathf.Clamp01(Vector2.Dot(delta,v)/len)).sqrMagnitude<width*width;
            }
            if(folkReady)foreach(var f in folks)if(f.alive&&InWay(f.map))return true;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i!=Coop16Me&&g.here&&g.heard&&InWay(g.map))return true;
            }
            foreach(var o in street13Officers)if(o!=null&&o.on&&InWay(o.map))return true;
            foreach(var a in missions13Actors)
                if(a.here&&!a.aboard&&a.kind==A13.Stuff.Person&&a.name!=cine132Who&&InWay(a.at))return true;
            foreach(var a in missions13Leaving)
                if(a.kind==A13.Stuff.Person&&a.name!=cine132Who&&InWay(a.at))return true;
            foreach(var a in missions13Givers)
                if(a!=null&&a.name!=cine132Who&&InWay(a.at))return true;
            return false;
        }

        void Cine134Obstacles(){
            var mark=Move10Map(cine132Mark);
            town.NearObstacles(mark,Outlook+4,slideWalls,slidePosts);
            if(solid8==null)return;
            // Street furniture can have a narrow collider outside the camera's tree list.
            int count=solid8.Query(mark,9,solid8Found);
            for(int i=0;i<count;i++){
                var s=solid8Found[i];
                if(s.dead||(s.c-mark).sqrMagnitude>81||s.y1<cine132Face.y-.55f||s.y0>cine132Face.y+.25f)continue;
                if(s.source is Solid8Source.Pole or Solid8Source.Post||
                    s.source==Solid8Source.Prop&&s.Reach<.6f)
                    slidePosts.Add(new Vector3(s.c.x,s.c.y,s.Reach));
            }
        }

        bool Cine132Clear(in ViewTalk32 view,Cine132Angle angle,bool checkCrowd=true){
            if(!Heads160Clear(view,EyesTalk32(cine132Body.rig)))return false;
            var eye=view.eye;
            Vector2 from=Move10Map(eye),to=Move10Map(cine132Face);
            if(checkCrowd&&Cine132Crowded(from,to,.36f))return false;
            var delta=to-from;
            var near=from+delta*Mathf.Clamp01(Vector2.Dot(player-from,delta)/Mathf.Max(.01f,delta.sqrMagnitude));
            if((near-player).sqrMagnitude<(walking?.24f*.24f:1.36f*1.36f))return false;
            var edge=Vector3.Cross(Vector3.up,(cine132Face-eye).normalized)*.15f;
            if(!ClearTalk32(cine132Face,eye)||!Guns27Sight(eye-edge,cine132Face-edge)||
                !Guns27Sight(eye+edge,cine132Face+edge))return false;
            if(Screened(from,delta.normalized,delta.magnitude))return false;
            if(!walking||angle==Cine132Angle.Portrait)return true;
            if(Vector3.Dot(view.turn*Vector3.forward,cine132Hero-eye)<=0)return angle==Cine132Angle.Wide;
            // A thin pole can fall between all three rays.
            if(Posts36(view,cine132Face,cine132Hero,foreground:true)!=0)return false;
            var middle=(cine132Face+cine132Hero)*.5f;
            return (!checkCrowd||!Cine132Crowded(from,Move10Map(cine132Hero),.32f))&&
                ClearTalk32(cine132Hero,eye)&&ClearTalk32(middle,eye);
        }
        void Cine132Add(Cine132Angle angle){
            var shot=new Cine132Shot{angle=angle};
            if(Cine132Place(ref shot))cine132Shots[cine132Count++]=shot;
        }
        bool Cine132Place(ref Cine132Shot shot){
            // Match eyelines across the cut. Try the reverse side before tightening the frame.
            int fallbackTake=-1;
            ViewTalk32 fallbackView=default;
            for(;shot.take<12;shot.take++){
                float sign=((shot.take+cine132Row)&1)==0?1:-1;
                var side=Vector3.Cross(Vector3.up,cine132Axis)*sign;
                int pair=shot.take/2;
                ViewTalk32 view;
                if(shot.angle==Cine132Angle.Shoulder){
                    if(pair>0)break;
                    view=ShoulderView36(cine132Face,cine132Hero,side);
                }else{
                    bool wide=shot.angle==Cine132Angle.Wide;
                    int step=pair%3;
                    float distance=wide?5.1f-step*.9f:1.55f-step*.22f;
                    float degrees=wide?65+step*24:23+step*14;
                    if(pair>=3)degrees+=wide?-12:21;
                    var back=Quaternion.AngleAxis(degrees*sign,Vector3.up)*cine132Axis;
                    var eye=cine132Face+back*distance+Vector3.up*(wide?.32f:.025f);
                    var aim=cine132Face-Vector3.up*(wide?.62f:.13f)+cine132Axis*(wide?.55f:.1f);
                    view=new ViewTalk32(eye,Quaternion.LookRotation(aim-eye),wide?42+step*5:30+step*4);
                }
                if(Cine132Clear(view,shot.angle)){shot.view=view;shot.crowded=false;return true;}
                // Only the last resort, the portrait, may start with somebody walking out of it.
                if(fallbackTake<0&&shot.angle==Cine132Angle.Portrait&&Cine132Clear(view,shot.angle,false)){fallbackTake=shot.take;fallbackView=view;}
            }
            // If every clear angle already has someone in the strip, keep it while they walk out.
            if(fallbackTake>=0){shot.take=fallbackTake;shot.view=fallbackView;shot.crowded=true;return true;}
            return false;
        }

        bool Cine132Frame(float dt){
            if(!cine132Body.root||!cine132Body.rig.head)return false;
            if(cine132Cut>=0)Cine134Obstacles();
            var button=Actions.Cine132Held(Cmd.Cancel)??Actions.Cine132Held(Cmd.Phone);
            if(button!=cine132Button){cine132Button=button;cine132Held=0;}
            if(button!=null)cine132Held+=Time.unscaledDeltaTime;
            cine132Time+=dt;
            if(cine132Camera&&Escape278(dt))return false;
            if(cine132Held>=.8f){
                // The east button is also the driver's view control.
                StartCoroutine(Cine132Release(button));
                if(missions13Speaker==cine132Who)Silence278();
                return false;
            }
            if(cine132Time>=cine132Length||(player-cine132Site).sqrMagnitude>3600)return false;
            float t=cine132Time/cine132Length;
            int cut=cine132Count==1?0:cine132Count==2?(t<(cine132End?.58f:.36f)?0:1):
                t<(cine132End?.42f:.26f)?0:t<(cine132End?.68f:.56f)?1:2;
            ref var shot=ref cine132Shots[cut];
            bool changed=cut!=cine132Cut;
            if(shot.crowded&&Cine132Clear(shot.view,shot.angle))shot.crowded=false;
            if(!Cine132Clear(shot.view,shot.angle,!shot.crowded)){
                shot.take++;
                if(!Cine132Place(ref shot)){
                    shot.angle=Cine132Angle.Portrait;
                    shot.take=0;
                    cine132Face=EyesTalk32(cine132Body.rig);
                    if(!Cine132Place(ref shot))return false;
                }
                changed=true;
            }
            cine132Cut=cut;
            var v=shot.view;
            if(!cine132Camera)StartBlend278();
            else if(changed){Cine134Cut();lastTalk32=v;blendTime278=easeTalk32;}
            if(!Scene278(v,dt))return false;
            cine132Camera=true;
            FocusTalk32((v.eye-cine132Face).magnitude,shot.angle==Cine132Angle.Wide?0:.72f);
            return true;
        }

        System.Collections.IEnumerator Cine132Release(UnityEngine.InputSystem.Controls.ButtonControl button){
            var actions=Actions.Intro30SkipButton(button);
            while(button.device.added&&button.isPressed)yield return null;
            foreach(var action in actions)action.Enable();
        }

        void Cine132Stop(){
            cine132Row=-1;cine136StartStamp=-1;
            if(cine132Camera){
                Exit278();
                cine132Camera=false;
            }
            if(cine132Body==null)return;
            if(cine132Own)Missions13Destroy(cine132Body);
            else cine132Body.rig?.steps48.Clear48();
            cine132Body=null;
        }
    }
}
