using UnityEngine;
#if AMHERST_TESTS
using System.Collections;
#endif

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Opposite the six bays, clear of the drivers and their path to the grid.
        internal static readonly Vector2 Organizer30At=Circuit23.Paddock+WorldData.Direction(Circuit23.BayBearing)*4.4f;
        internal static readonly Color Organizer30Gold=new Color(1,.83f,.16f);
        internal bool Organizer30Open=>live23!=null&&live23.Organizer&&live23.Now==Live23.State.Card;

        void Organizer30Map(in Valley.MapView view,Vector2 arch){
            var p=view.Project(Organizer30At);
            bool circuit=view.Inside(arch,-6),desk=view.Inside(p,-6);
            bool together=circuit&&desk&&(p-arch).sqrMagnitude<140*140;
            if(circuit)I5aDot(arch,8,Live23.Blue,together?"Bay Road circuit / Marge":live23.MapTitle30());
            if(desk)I5aDot(p,together?5:7,Organizer30Gold,together?null:"Marge - race organizer");
        }

        void Organizer30Space(ref Vector2 at){
            if(live23==null||!live23.Built)return;
            Vector2 d=at-Organizer30At;
            if(d.sqrMagnitude<4)at=Organizer30At+(d.sqrMagnitude<.001f?Vector2.up:d.normalized)*2;
        }

        sealed partial class Live23
        {
            public bool Organizer;
            public int StagePick=-1;
            bool arrivedWalking;
            int mapPeriod=-1;
            string mapTitle;
            public string MapTitle30(){
                int period=Mathf.FloorToInt(Valley.Hour*30);
                if(period!=mapPeriod){mapPeriod=period;mapTitle="Circuit: "+Status();}
                return mapTitle;
            }
            Light deskLight;
            Material bulb;
            public bool Offer30=>Built&&Now==State.Idle&&act==0&&fade<=0&&Near30();
            bool Near30()=> (g.player-Organizer30At).sqrMagnitude<(g.walking?12.25f:36f)
                &&(g.walking||Mathf.Abs(g.speed)<2)&&!g.up14&&!g.inspecting&&!g.typing
                &&g.page==0&&!g.Move10Limp&&g.street13Outcome==0&&!g.Bike29Riding;

            bool Organizer30Allowed(){
                string reason=g.Busy21();
                if(reason==null)return true;
                g.Tell(reason,3);
                return false;
            }

            bool Organizer30Look(){
                if(!Offer30)return false;
                if(g.I1Phone(Cmd.Interact)&&Organizer30Allowed()){
                    // A new card would stop the pictures of the race a friend is still driving, and the host would close it.
                    if(coop29Number!=0&&g.coop29Bay!=null&&g.coop29Bay.number==coop29Number){g.Tell("Your race is still running",3);return true;}
                    Organizer=true;arrivedWalking=g.walking;
                    Choice=!g.walking&&Rally21.Is(g.Body21)?0:Rally21.Vetta-Rally21.Pippin+1;
                    Timed=false;StagePick=-1;SaidLeft=0;Now=State.Card;CardStamp++;
                    Entry();
                }
                return true;
            }

            void Organizer30Card(){
                if(!Near30()||arrivedWalking!=g.walking||!Organizer30Allowed()||g.I1Phone(Cmd.LeaveRace)){
                    Now=State.Idle;return;
                }
                if(g.I1Phone(Cmd.SignalRight)){
                    if(StagePick>=0)StagePick=-1;
                    else if(Timed){Timed=false;StagePick=0;}
                    else Timed=true;
                    CardStamp++;
                }
                if(g.I1Phone(Cmd.SignalLeft)){
                    if(StagePick>=0)StagePick=(StagePick+1)%Rally21.Stages.Length;
                    else {Choice=(Choice+1)%4;if(Choice==0&&g.walking)Choice=1;}
                    CardStamp++;
                }
                if(!g.I1Phone(Cmd.Interact))return;
                if(StagePick<0){Act(1);return;}
                var stage=Rally21.Stages[StagePick];
                g.previewPin=g.pin=g.data.Pin(stage.Point(stage.start),stage.name);
                g.Navigate(PinId);
                Now=State.Idle;
                if(g.target==PinId)g.Tell("Route to "+stage.name,4);
            }

            void Organizer30Desk(){
                var m=new Shape();
                m.Box(new Vector3(0,.78f,0),new Vector3(1.32f,.065f,.68f),Ink.Wood);
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                    m.Box(new Vector3(.56f*i,.37f,.26f*j),new Vector3(.045f,.78f,.045f),Ink.Grey);
                m.Box(new Vector3(0,.59f,-.32f),new Vector3(1.28f,.31f,.045f),Ink.Blue);
                m.Words("SIGN IN",new Vector3(0,.59f,-.346f),1.1f,.17f,Ink.White);
                m.Box(new Vector3(.15f,.83f,0),new Vector3(.25f,.025f,.32f),Ink.White);
                m.Box(new Vector3(.26f,.85f,0),new Vector3(.015f,.015f,.18f),Ink.Red);
                var baseAt=new Vector3(-.46f,.84f,0);
                m.Box(baseAt,new Vector3(.22f,.055f,.22f),Ink.Black);
                m.Box(baseAt+Vector3.up*.29f,new Vector3(.035f,.58f,.035f),Ink.Black);
                m.Ball(baseAt+Vector3.up*.6f,new Vector3(.18f,.09f,.18f),Ink.Yellow);
                var desk=Stand("Race entries",Keep(m.Mesh("Entry table")),Organizer30At+
                    WorldData.Direction(Circuit23.ArchBearing)*1.08f,Circuit23.BayBearing);
                var glass=new Shape();
                glass.Ball(Vector3.zero,new Vector3(.095f,.09f,.095f),Ink.White);
                var lamp=new GameObject("Desk lamp");
                lamp.transform.SetParent(desk.transform,false);
                lamp.transform.localPosition=baseAt+Vector3.up*.50f;
                lamp.AddComponent<MeshFilter>().sharedMesh=Keep(glass.Mesh("Desk bulb"));
                bulb=Glow(new Color(1,.84f,.55f),12);
                lamp.AddComponent<MeshRenderer>().sharedMaterial=bulb;
                deskLight=lamp.AddComponent<Light>();
                deskLight.type=LightType.Point;deskLight.range=6;
                deskLight.shadows=LightShadows.None;deskLight.color=new Color(1,.83f,.62f);
            }

            void Organizer30Drop(){
                if(bulb)Object.Destroy(bulb);
                deskLight=null;bulb=null;
            }

            // A circuit performer has no street combat or damage slot. Attach the vest
            // in world space after the first pose so imported bone axes don't matter.
            void Organizer30Vest(Person p){
                var m=new Shape();
                m.Ball(Vector3.zero,new Vector3(.213f,.295f,.155f),Ink.Yellow);
                for(int side=-1;side<=1;side+=2){
                    m.Box(new Vector3(.103f*side,.105f,0),new Vector3(.086f,.31f,.227f),Ink.Yellow);
                    m.Box(new Vector3(.103f*side,.123f,.119f),new Vector3(.039f,.27f,.024f),Ink.White);
                }
                for(int i=0;i<2;i++){
                    float y=-.14f+i*.095f;
                    float r=Mathf.Sqrt(1-y*y/(.295f*.295f));
                    m.Ball(new Vector3(0,y,0),new Vector3(.224f*r,.046f,.165f*r),Ink.White);
                }
                var vest=Stand("High visibility vest",Keep(m.Mesh("Marshal vest")),p.at,p.face);
                vest.transform.position=Vector3.Lerp(p.rig.pelvis.position,p.rig.head.position,.47f);
                vest.transform.SetParent(p.rig.spine,true);
            }

            void Organizer30Pose(float dt){
                float level=Mathf.Max(NightRig.Lamps,NightRig.Ramp(.65f,.9f,Valley.Dusk));
                deskLight.enabled=level>.01f;
                if(deskLight.enabled)deskLight.intensity=LampLight(2200)*level;
                var p=people[Marge30];
                if(p.body==null||(p.at-g.player).sqrMagnitude>10000)return;
                p.talked=g.Organizer30Open?1:0;
                float face=Offer30||g.Organizer30Open?WorldData.Heading(g.player-p.at):p.face;
                p.yaw=Mathf.MoveTowardsAngle(p.yaw*Mathf.Rad2Deg,face*Mathf.Rad2Deg,dt*160)*Mathf.Deg2Rad;
                Put(p,dt);
            }
        }

        sealed partial class Live23Hud
        {
            int hint30=-1;
            void Organizer30Hint(){
                int key=Actions.Revision*4+(Pad16.UsingPad?2:0)+(g.walking?1:0);
                if(subStamp==-2&&hint30==key)return;
                subStamp=-2;hint30=key;
                who.text="MARGE";
                string talk=Pad16.UsingPad?(g.walking?Actions.Label(Cmd.Talk,"D-pad right"):Actions.Label(Cmd.Horn,"L-stick click")):Actions.Label(Cmd.Interact,"E");
                said.text=talk+"   Talk to the race organizer";
            }
            string Organizer30Keys(){
                string option=e.StagePick>=0?"stage":"car",accept=e.StagePick>=0?"guide":"start";
                if(Pad16.UsingPad){
                    string mode=g.walking?Actions.Label(Cmd.Jump,"L-stick click"):Actions.Label(Cmd.IndicateRight,"D-pad right");
                    string use=g.walking?Actions.Label(Cmd.Talk,"D-pad right"):Actions.Label(Cmd.Horn,"L-stick click");
                    return Actions.Label(Cmd.IndicateLeft,"D-pad left")+" "+option+"   "+mode+" mode   "+use+" "+accept+
                        "   "+Actions.Label(g.walking?Cmd.Cancel:Cmd.View,"B")+" close";
                }
                return Actions.Label(Cmd.SignalLeft,",")+" "+option+"     "+Actions.Label(Cmd.SignalRight,".")+
                    " mode     "+Actions.Label(Cmd.Interact,"E")+" "+accept+"     "+Actions.Label(Cmd.LeaveRace,"9")+" close";
            }
        }

#if AMHERST_TESTS
        sealed partial class Live23
        {
            public bool Organizer30Visible=>people[Marge30]?.body!=null&&people[Marge30].root.gameObject.activeInHierarchy;
            public bool Organizer30Light=>deskLight&&deskLight.enabled&&deskLight.intensity>0;
        }

        IEnumerator Organizer30Probe(Live23 e){
            int failures=0;
            void Check(bool ok,string label){
                if(!ok)failures++;
                Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"organizer30 "+label+" at "+Valley.Hour.ToString("0.00")+" "+e.Now);
            }
            float deadline=Time.realtimeSinceStartup+90;
            while((Pad16.Host==null||town==null||town.Tile(player)==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            var pad=Pad16.Host;
            if(pad==null||town==null){Check(false,"setup");Application.Quit();yield break;}
            pad.Probe21();
            yield return new WaitForSeconds(3);
            Pad16Board();
            dayRate=0;
            Vector2 toward=WorldData.Direction(Circuit23.BayBearing);
            Vector2 across=WorldData.Direction(Circuit23.ArchBearing);
            IEnumerator Press(Cmd cmd,bool controller){
                if(controller){
                    bool stick=walking?cmd==Cmd.SignalRight:cmd==Cmd.Interact;
                    pad.Drive21(0,0,stick,false,stick?0:cmd==Cmd.SignalLeft?-1:1);
                }else castTaps.Add(Actions.Legacy(cmd));
                yield return null;
                castTaps.Clear();
                pad.Drive21(0,0,false,false,0);
                yield return null;yield return null;
            }
            IEnumerator Visit(float hour,bool foot){
                Valley.RequestHour(hour,true);
                SetPlace21(Organizer30At-toward*4.8f,Circuit23.BayBearing);
                if(foot)OnFoot23(Organizer30At-toward*2.6f,Circuit23.BayBearing);
                yield return new WaitForSeconds(2);
                Check(e.Built&&e.Organizer30Visible&&e.Offer30&&walking==foot&&Mathf.Abs(Valley.Hour-hour)<.2f,"ready "+(foot?"walking":"driving"));
            }
            IEnumerator StartRun(bool timed,bool controller){
                var previous=e.race;
                yield return Press(Cmd.Interact,controller);
                Check(e.Hud.CardOnScreen&&Organizer30Open,"card");
                if(timed)yield return Press(Cmd.SignalRight,controller);
                if(walking)yield return Press(Cmd.SignalLeft,controller);
                else for(int i=0;i<4&&e.Choice!=0;i++)yield return Press(Cmd.SignalLeft,controller);
                bool loan=walking;
                Check(e.Timed==timed&&(loan?e.Choice>0:e.Choice==0),"mode and car");
                yield return Press(Cmd.Interact,controller);
                float until=Time.realtimeSinceStartup+20;
                while(e.Now!=Live23.State.Run&&Time.realtimeSinceStartup<until&&e.Now!=Live23.State.Idle)yield return null;
                yield return new WaitForSeconds(.45f);
                Check(!walking&&e.Now==Live23.State.Run&&e.Clock>0&&!Rally21.Held&&
                    (loan?Lent21>=0:Lent21<0)&&(timed?e.race==null:e.race!=null&&e.race!=previous&&e.race.Time>0),
                    timed?"timed laps running":"new race running");
                if(loan){
                    int lit=0;
                    foreach(var c in e.cars)if(c.lamps.enabled)lit++;
                    Check(lampHeadOn&&e.Organizer30Light&&lit>=5,"night lights");
                }
                if(!timed){Shot23("organizer30-start");yield return null;yield return null;}
                yield return Press(Cmd.LeaveRace,false);
                Check(e.Now==Live23.State.Idle&&!Rally21.Held&&Lent21<0&&e.Ended=="Race left","leave");
            }

            yield return Visit(8,false);
            Check(Icons21==4&&Live23Mark,"markers");
            yield return Close23(e,pad,GroundPoint(Organizer30At-toward*3.1f+across*.55f,1.48f),
                GroundPoint(Organizer30At+across*.5f,1),43,"organizer30-day");
            street13Stars=1;street13Heat=1;street13Spawn=1e9f;street13Alert=30;
            yield return Press(Cmd.Interact,false);
            Check(e.Now==Live23.State.Idle&&street13Stars>0&&toast=="Lose the police first","wanted refusal");
            street13Stars=0;street13Heat=0;street13Alert=0;street13Searching=false;
            yield return Press(Cmd.Interact,false);
            yield return Press(Cmd.SignalRight,false);
            yield return Press(Cmd.SignalRight,false);
            yield return Press(Cmd.SignalLeft,false);
            Check(e.StagePick==1,"stage selector");
            yield return Press(Cmd.Interact,false);
            Check(e.Now==Live23.State.Idle&&target==PinId&&pin.name==Rally21.Stages[1].name&&route.Count>0,"stage guidance");
            yield return StartRun(true,true);

            Valley.RequestHour(9.25f,true);
            SetPlace21(e.StartSpot,WorldData.Heading(e.Way(e.L-34)));
            yield return new WaitForSeconds(1);
            Check(e.Hud.CardOnScreen&&!Organizer30Open,"scheduled grid entry");
            SetPlace21(Organizer30At-toward*4.8f,Circuit23.BayBearing);
            yield return null;yield return null;
            yield return Visit(10,false);
            Check(e.phase==Meet23.Phase.Race&&e.race!=null&&!e.race.Over&&e.race.Time>0,"watched race in progress");
            yield return StartRun(false,false);

            yield return Visit(23,true);
            yield return Close23(e,pad,GroundPoint(Organizer30At-toward*3+across*1.9f,1.55f),
                GroundPoint(Organizer30At+across*.45f,1),43,"organizer30-night");
            yield return Press(Cmd.Interact,true);
            yield return Press(Cmd.SignalRight,true);
            Check(e.Timed&&Organizer30Open,"walking pad mode");
            yield return Press(Cmd.LeaveRace,false);
            yield return StartRun(false,true);
            Debug.Log("PROBE organizer30 done failures="+failures);
            Application.Quit();
        }
#endif
    }
}
