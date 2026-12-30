#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using static Amherst.WorldData;

// -heat21Probe (with -amherstTest -detail): the callers, the clues, the circle and giving up,
// played with the keys the player has and once with a pad. "PROBE PASS <what>" or
// "PROBE FAIL <what> <numbers>", then the player quits. Pictures go to AMHERST_SHOTS_DIR.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int heat21Fails,heat21Picture;
        Vector2 heat21Spot,heat21Along;

        void Heat21Check(bool ok,string what,string numbers){
            if(!ok)heat21Fails++;
            Debug.Log(ok?"PROBE PASS heat21 "+what:"PROBE FAIL heat21 "+what+" "+numbers);
        }
        string Heat21State()=>$"stars={street13Stars} calls={Heat21Count()} look={heat21LookTrue} car={heat21CarTrue} circle={heat21Circle} give={heat21Give} prompt={heat21Prompt} sighted={heat21Sighted}";
        int Heat21Count()=>(heat21Calls[0].on?1:0)+(heat21Calls[1].on?1:0);
        IEnumerator Heat21Shot(string name){
            string folder=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(folder))yield break;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(folder+"/heat21-"+(heat21Picture++)+"-"+name+".png");
            yield return null;
        }
        void Heat21ClearFolk(){
            if(!folkReady)return;
            for(int i=0;i<folks.Length;i++)if(folks[i].alive&&(folks[i].map-player).sqrMagnitude<70*70)FolkRemove(i);
        }
        Folk Heat21Person(Vector2 at){
            int slot=FolkSlot();
            if(slot<0)return null;
            var f=FolkMake(slot,at,Heading(player-at));
            f.pinned=true;f.jogger=false;
            return f;
        }
        // Nobody wanted, nobody about, standing on the same spot facing up the road.
        IEnumerator Heat21Fresh(){
            castHeld.Clear();castTaps.Clear();
            StreetSetStars(0);
            Teleport(heat21Spot,Heading(heat21Along));
            walking=true;speed=0;player=lastPose=heat21Spot;bodyAngle=heading=Heading(heat21Along);
            parked=heat21Spot-heat21Along*30;parkedHeading=heading;
            street13Health=Street13MaxHealth;street13Spawn=0;
            yield return Street13Wait(3.6f);
            Heat21ClearFolk();
        }
        // A punch with the key, seen by whoever stands at these distances behind.
        IEnumerator Heat21Punch(params float[] witnesses){
            Heat21ClearFolk();
            var face=Direction(bodyAngle);
            var victim=Heat21Person(player+face*1.1f);
            foreach(float d in witnesses)Heat21Person(player-face*d);
            yield return null;
            yield return Street13Tap(Key.Z);
            yield return Street13Wait(.6f);
        }
        // A car beside the walker, taken with F.
        ParkedSlot Arrest125Slot(int type,int paint){
            var across=new Vector2(-heat21Along.y,heat21Along.x);
            var at=player-across*(Valley.CarWidth[type]*.5f+.8f);   // the side away from a car just left
            return new ParkedSlot{map=at,forward=heat21Along,type=type,paint=paint,length=Valley.CarLength[type],width=Valley.CarWidth[type],
                pose=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,Heading(heat21Along),null),Vector3.one)};
        }
        IEnumerator Heat21TakeCar(int type,int paint){
            street13Left.Add(Arrest125Slot(type,paint));
            yield return Street13Wait(.4f);
            yield return Street13Tap(Key.F);
            yield return Street13Wait(.4f);
        }
        Street13Cop Heat21PoliceAt(Vector2 at){
            var c=street13Cops[0];
            c.on=true;c.sent=false;c.map=at;c.forward=(player-at).normalized;c.speed=0;c.route=null;c.goal=at;c.repath=30;
            Collide16Drop(0);
            Street13Place(c);
            return c;
        }
        // The stars run out with nobody looking.
        IEnumerator Heat21RunOut(){
            for(float t=0;t<25&&street13Stars>0;t+=.3f){
                Street13PoliceClear();
                street13Spawn=1e9f;street13Alert=0;street13Searching=true;street13Hidden=999;street13Look_=0;
                yield return Street13Wait(.3f);
            }
            street13Spawn=0;
        }
        // A punch, phoned in. One star and two seconds of quiet after.
        IEnumerator Heat21Reported(){
            yield return Heat21Fresh();
            yield return Heat21Punch(9);
            yield return Street13Wait(Heat21CallTime+.3f);
        }

        // Read the painted labels. A correct decision alone can't catch a second strip.
        IEnumerator Arrest125Frame(string name,Arrest125Cue cue,bool take=false){
            yield return null;
            yield return new WaitForEndOfFrame();
            int hold=0,cuffs=0,cars=0,strip=0;
            string button=Actions.Label(Pad16.UsingPad?Cmd.Board:Cmd.EnterExit);
            string use=Actions.Label(Pad16.UsingPad?Cmd.Talk:Cmd.Interact);
            bool fit=true,buttons=true;
            foreach(var label in Icons29Texts()){
                var line=label.text;
                if(line.Contains(" CAR     ")&&line.Contains(" MAP"))strip++;
                if(line.EndsWith(" TO GIVE UP")){hold++;buttons&=line=="HOLD "+use+" TO GIVE UP";}
                else if(line.EndsWith(" TO BREAK FREE")){cuffs++;buttons&=line=="MASH "+use+" TO BREAK FREE";}
                else if(line.Contains("   TAKE CAR")||line.EndsWith("   GET IN")){cars++;buttons&=line.StartsWith(button+"   TAKE CAR");}
                else continue;
                var r=label.worldBound;
                fit&=r.xMin>=0&&r.xMax<=W+1&&r.yMin>=0&&r.yMax<=H+1&&Hud.Measure(line,label.resolvedStyle.fontSize,true).x<=r.width+1;
            }
            bool giving=cue is Arrest125Cue.Offer or Arrest125Cue.Hold;
            Heat21Check(arrest125Cue==cue&&fit&&buttons&&hold==(giving?1:0)&&cuffs==(cue==Arrest125Cue.Cuffs?1:0)&&
                cars==(take?1:0)&&strip==(cue==Arrest125Cue.None?1:0),"arrest125 "+name,
                $"{Screen.width}x{Screen.height} cue={arrest125Cue} hold={hold} cuffs={cuffs} cars={cars} strip={strip} fit={fit} buttons={buttons} "+Heat21State());
            string folder=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/arrest125-"+Screen.width+"-"+name+".png");
        }

        void Arrest133Rides(){
            var saved=(Coop16Guest[])coop16Guests.Clone();
            long key=Wreck31Taken(1);
            try{
                for(int i=0;i<coop16Guests.Length;i++)coop16Guests[i]=new Coop16Guest();
                var near=coop16Guests[1];var far=coop16Guests[2];
                near.here=near.heard=far.here=far.heard=true;
                near.flags=F16Other;near.loan=-1;
                near.map=player+Vector2.right;far.map=player+Vector2.right*3;
                Wreck31Get(new Wreck31Car(key,default,Quaternion.identity)).damage.engine=Wreck31Damage.Breakdown;
                coop16On=true;
                bool offered=Arrest125Ride(100),closer=Arrest125Ride(4);
                far.here=false;
                bool disabled=Arrest125Ride(100);
                coop16On=false;
                Heat21Check(offered&&!closer&&!disabled,"escape hint skips disabled driver",Heat21State());
            }finally{
                coop16On=false;
                Wreck31Forget(key);
                saved.CopyTo(coop16Guests,0);
            }
        }
        void Arrest125Cost(){
            long bytes=0,start=0;
            for(int i=-2;i<32;i++){
                if(i==0){start=System.Diagnostics.Stopwatch.GetTimestamp();bytes=System.GC.GetAllocatedBytesForCurrentThread();}
                if(Arrest125Decision()==Arrest125Cue.Offer)Pad16.Text(Arrest125Car());
            }
            bytes=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency/32;
            Heat21Check(bytes==0,$"arrest125 warm offer {ms:F4} ms each, {bytes} B over 32 reads",Heat21State());
        }

        IEnumerator Arrest125Devices(){
            var host=Pad16.Host;
            Heat21Check(Pad16.On,"arrest125 controller ready",Heat21State());
            if(!Pad16.On)yield break;
            host.Heat21Pad(true);
            var pad=host.pad16Virtual;
            var sense=InputSystem.AddDevice<DualSenseGamepadHID>();
            try{
                yield return Arrest125Frame("xbox",Arrest125Cue.Offer,true);
                Heat21Check(Pad16.UsingPad&&Actions.Label(Cmd.Board)==PadGlyph.All["xb_y"],"arrest125 north button",Heat21State());
                host.pad16Virtual=sense;
                yield return Arrest125Frame("dualsense",Arrest125Cue.Offer,true);
                Heat21Check(Pad16.UsingPad&&Actions.Label(Cmd.Board)==PadGlyph.All["ps_triangle"],"arrest125 triangle",Heat21State());
            }finally{
                host.pad16Virtual=pad;
                InputSystem.RemoveDevice(sense);
                host.Heat21Pad(false);
            }
            try{
                Actions.Override(Cmd.EnterExit,"<Keyboard>/j");
                yield return Arrest125Frame("rebound",Arrest125Cue.Offer,true);
                Heat21Check(!Pad16.UsingPad&&Actions.Label(Cmd.EnterExit)==PadGlyph.All["key_j"],"arrest125 rebound cap",Heat21State());
            }finally{Actions.Standard();}
            yield return Arrest125Frame("keys",Arrest125Cue.Offer,true);
        }

        IEnumerator Heat21Probe(){
            float t;
            while(!ready)yield return null;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            Vector2 from=default,along=default;float longest=0;
            foreach(var road in data.roads){
                if(road.type<2)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float length=Vector2.Distance(a,b);
                    if(length<=longest||length>600||(a-new Vector2(0,500)).sqrMagnitude>2500*2500||data.spans.At((a+b)*.5f)!=null)continue;
                    longest=length;from=a;along=(b-a)/length;
                }
            }
            heat21Along=along;heat21Spot=from+along*Mathf.Min(60,longest*.5f)+new Vector2(-along.y,along.x)*1.6f;
            Teleport(heat21Spot,Heading(along));
            for(t=0;t<30&&!(folkReady&&Rag10On);t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            Heat21Check(folkReady&&Rag10On&&Heat21Live,"ready",$"folk={folkReady} ragdoll={Rag10On} live={Heat21Live}");

            // 1. A witness phones: no star for six seconds, then one, with the report said.
            yield return Heat21Fresh();
            yield return Heat21Punch(9);
            bool phoning=false;
            foreach(var call in heat21Calls)if(call.on){var f=Heat21Caller(call);phoning=f!=null&&f.act==Doing.Phone;}
            Heat21Check(street13Stars==0&&Heat21Count()==1&&phoning,"a witness calls, no star yet",Heat21State());
            yield return Heat21Shot("calling");
            yield return Street13Wait(Heat21CallTime);
            Heat21Check(street13Stars==1&&Heat21Count()==0&&toast.StartsWith("Caller"),"the call ends in a star and a line",Heat21State()+" toast="+toast);
            Heat21Check(heat21LookTrue&&!heat21CarTrue&&Heat21Hollow,"a report on foot: LOOK only, stars hollow",Heat21State());
            yield return Heat21Shot("reported");

            // 2. Reach the caller and press E.
            yield return Heat21Fresh();
            yield return Heat21Punch(9);
            foreach(var call in heat21Calls)if(call.on){
                var f=Heat21Caller(call);
                if(f!=null){player=lastPose=f.map+Direction(bodyAngle)*1.3f;}
            }
            yield return Street13Wait(.3f);
            Heat21Check(heat21Prompt==1,"the prompt beside a caller",Heat21State());
            Heat21Check(Heat21HoldsE,"doors and events leave the button alone",Heat21State());
            yield return Heat21Shot("talk");
            yield return Street13Tap(Key.E);
            yield return Street13Wait(Heat21CallTime+.5f);
            Heat21Check(street13Stars==0&&Heat21Count()==0&&!heat21Tracked,"talked out of it: no star",Heat21State());

            // A teleport in the middle of a call: the report still names the place of the crime.
            yield return Heat21Fresh();
            yield return Heat21Punch(9);
            var scene=player;
            bool dialing=Heat21Calling;
            Teleport(heat21Spot+heat21Along*200,Heading(heat21Along));
            street13Spawn=1e9f;
            yield return Street13Wait(.3f);
            Heat21Check(dialing&&street13Stars==1&&(street13LastSeen-scene).sqrMagnitude<25,"a teleport delivers the report where it happened",
                Heat21State()+$" off={Vector2.Distance(street13LastSeen,scene):F0}");

            // 3. Three witnesses, the nearest two call.
            yield return Heat21Fresh();
            yield return Heat21Punch(8,14,22);
            float far=0;
            foreach(var call in heat21Calls)if(call.on)far=Mathf.Max(far,Vector2.Distance(call.map,player));
            Heat21Check(Heat21Count()==2&&far<18,"only the nearest two call",Heat21State()+$" far={far:F0}");

            // 3b. Somebody near enough, with a house between: no call. The same person in the open: a call.
            // Only what is near the player is loaded, so go to town and look for a house there.
            Vector2 hidden=default,open=default,house=default,centre=new Vector2(-350,1650);float nearest=1e9f;
            Teleport(centre,0);walking=true;speed=0;
            yield return Street13Wait(3);
            for(float x=-250;x<=250;x+=4)for(float y=-250;y<=250;y+=4){
                var at=centre+new Vector2(x,y);
                if((at-centre).sqrMagnitude>=nearest||!town.InBuilding(at))continue;
                for(int k=0;k<8;k++){
                    var way=Direction(k*Mathf.PI*.25f);
                    Vector2 a=at-way*16,b=at+way*16,c=a-way*14;
                    if(town.InBuilding(a)||town.InBuilding(b)||town.InBuilding(c)||Street13Line(b,a)||!Street13Line(c,a))continue;
                    nearest=(at-centre).sqrMagnitude;house=a;hidden=b;open=c;break;
                }
            }
            StreetSetStars(0);
            int behind=-1,front=-1;
            if(nearest<1e9f){
                Teleport(house,0);walking=true;speed=0;player=lastPose=house;
                yield return Street13Wait(.4f);
                Heat21ClearFolk();Heat21Person(hidden);
                Street13Crime(1,1);behind=Heat21Count();
                Heat21ClearFolk();Heat21Person(open);
                Street13Crime(1,1);front=Heat21Count();
            }
            Heat21Check(behind==0&&front==1,"a house in the way: nobody saw it",$"behind={behind} front={front} at={house}");

            // 4. An officer in sight: the star at once.
            yield return Heat21Fresh();
            street13Spawn=1e9f;
            Heat21PoliceAt(player+heat21Along*25);
            yield return Heat21Punch(9);
            Heat21Check(street13Stars>=1&&Heat21Count()==0&&!Heat21Hollow,"an officer sees it: star at once, solid",Heat21State());

            // 5. LOOK: the traveler switch is locked, a new haircut does.
            yield return Heat21Reported();
            int before=traveler;
            yield return Street13Tap(Key.N);
            yield return Street13Wait(.5f);
            Heat21Check(traveler==before&&heat21LookTrue,"wanted blocks a traveler switch",Heat21State()+$" traveler={before}>{traveler}");
            bool shops=Shops15Host.Heat21ProbeHair(traveler);
            yield return Street13Wait(.5f);
            Heat21Check(shops&&!heat21LookTrue,"a barber puts LOOK out",Heat21State()+" shops="+shops);

            // 6. With nothing left the officer beside you goes back to his car and it drives on.
            var across=new Vector2(-heat21Along.y,heat21Along.x);
            player=lastPose=heat21Spot+across*5;
            Street13PoliceClear();street13Spawn=1e9f;
            ResetTraffic();              // the probe has stood in this road for minutes: a queue nobody can drive out of
            var near=Heat21PoliceAt(heat21Spot+heat21Along*14);near.forward=heat21Along;
            // Give the patrol a straight route so a random turn cannot outlast the stars.
            near.goal=near.map+heat21Along*45;
            Street13Deploy(near,0);
            Street13Officer officer=null;
            foreach(var o in street13Officers)if(o.on&&o.cop==0){officer=o;break;}
            if(officer!=null)officer.map=player+heat21Along*2;
            float from0=Vector2.Distance(near.map,player),farthest=from0;
            int caught=street13Arrests;
            bool prompted=false,unknown57=Heat21Unknown,seen57=street13Seen;
            for(t=0;t<14&&(officer!=null&&officer.on||farthest<from0+10);t+=Mathf.Min(.066f,Time.deltaTime)){
                yield return null;
                unknown57&=Heat21Unknown;
                seen57|=street13Seen;
                prompted|=heat21Prompt==2;
                if(!near.on)break;
                farthest=Mathf.Max(farthest,Vector2.Distance(near.map,player));
            }
            Heat21Check(officer!=null&&!officer.on&&farthest>=from0+10&&street13Arrests==caught&&!prompted&&unknown57&&!seen57,
                "no clue left: they drive past",Heat21State()+$" deployed={officer!=null} active={officer?.on} unknown={Heat21Unknown} seen={street13Seen} alwaysUnknown={unknown57} everSeen={seen57} carOn={near.on} car={from0:F0}>{farthest:F0} arrests={street13Arrests-caught} prompted={prompted}");
            yield return Heat21Shot("drive-past");

            // 7. CAR from the player's own car: the free paint keeps it, the other car and a respray do not.
            yield return Heat21Fresh();
            street13Spawn=1e9f;
            parked=player+across*2;parkedHeading=heading;
            yield return Street13Wait(.2f);
            yield return Street13Tap(Key.F);
            yield return Street13Wait(.6f);
            Heat21ClearFolk();Heat21Person(player-Direction(heading)*12);
            yield return null;
            Street13Crime(Street13HeatTake,1);
            yield return Street13Wait(Heat21CallTime+.5f);
            Heat21Check(!walking&&!StreetInOtherCar&&heat21CarTrue&&heat21LookTrue,"a report from your own car holds CAR and LOOK",Heat21State()+" walking="+walking);
            yield return Heat21Shot("car-clue");
            yield return Street13Tap(Key.K);
            yield return Street13Wait(.4f);
            Heat21Check(heat21CarTrue,"the free paint keeps CAR",Heat21State());
            yield return Street13Tap(Key.B);
            yield return Street13Wait(.4f);
            bool swapped=!heat21CarTrue;
            yield return Street13Tap(Key.B);
            yield return Street13Wait(.4f);
            Heat21Check(swapped&&heat21CarTrue,"your other car is another car",Heat21State()+" swapped="+swapped);
            yield return Street13Tap(Key.F);
            yield return Street13Wait(.4f);
            StreetPay(1000,"probe");
            bool sprayed=Shops15Host.Heat21ProbeRespray();
            yield return Street13Wait(.3f);
            Heat21Check(sprayed&&!heat21CarTrue&&heat21LookTrue&&street13Stars==1,"a respray puts CAR out, the stars stay for LOOK",Heat21State()+" shops="+sprayed);
            Shops15Host.Heat21ProbeHair(traveler);
            yield return Street13Wait(.3f);
            Shops15Host.Heat21ProbeRespray();
            yield return Street13Wait(.3f);
            Heat21Check(!heat21LookTrue&&street13Stars==0,"a respray with no clue left clears the stars",Heat21State());

            // A car taken with F: a respray of your own does not touch it, another car does.
            yield return Heat21Fresh();
            street13Spawn=1e9f;
            yield return Heat21TakeCar(2,3);
            Heat21ClearFolk();Heat21Person(player-Direction(heading)*12);
            yield return null;
            Street13Crime(Street13HeatTake,1);      // as Street13Take does for a car with a driver
            yield return Street13Wait(Heat21CallTime+.5f);
            Heat21Check(heat21CarKnown&&heat21CarTrue&&StreetInOtherCar,"a report from a taken car holds CAR",Heat21State()+" other="+street13Other);
            yield return Street13Tap(Key.F);
            yield return Street13Wait(.4f);
            StreetPay(1000,"probe");
            Shops15Host.Heat21ProbeRespray();
            yield return Street13Wait(.3f);
            bool walkedAway=walking&&heat21CarTrue;
            Heat21Check(walkedAway,"spraying your own car leaves the taken one described",Heat21State()+" walking="+walking);
            // New hair, on foot: known beside the car, not down the road from it.
            Shops15Host.Heat21ProbeHair(traveler);
            yield return Street13Wait(.4f);
            bool beside=walking&&!heat21LookTrue&&heat21CarTrue&&!Heat21Unknown;
            var stood=player;
            player=lastPose=stood+heat21Along*30;
            yield return Street13Wait(.4f);
            Heat21Check(beside&&heat21CarTrue&&Heat21Unknown,"on foot the car gives you away only beside it",Heat21State()+$" beside={beside}");
            player=lastPose=stood;
            yield return Street13Wait(.3f);
            yield return Heat21TakeCar(0,1);
            Heat21Check(walkedAway&&!heat21CarTrue,"another car puts CAR out",Heat21State()+" walked="+walkedAway);
            yield return Street13Tap(Key.F);

            // 8. Stars run out with LOOK still true: the circle, and a patrol that knows you.
            yield return Heat21Reported();
            StreetPay(1,"probe");
            street13Stars=3;street13Heat=3;
            yield return Street13Wait(.2f);
            yield return Heat21RunOut();
            Heat21Check(street13Stars==0&&heat21Circle&&heat21CircleLevel==1&&Heat21CircleOn,"the circle after losing them",Heat21State()+" level="+heat21CircleLevel);
            yield return Street13Tap(Key.M);
            for(int n=0;n<30;n++)yield return null;        // the game stands still behind the map: no seconds pass
            yield return Heat21Shot("circle-map");
            yield return Street13Tap(Key.M);
            player=lastPose=heat21CircleAt;
            for(t=0;t<25&&!street13Cops[0].on&&heat21Circle;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            Heat21Check(street13Cops[0].on||!heat21Circle,"a patrol comes round",Heat21State());
            if(heat21Circle)Heat21PoliceAt(player+heat21Along*20);
            yield return Street13Wait(Heat21Stare+.6f);
            Heat21Check(street13Stars==1&&!heat21Circle,"seen inside it: two stars fewer come back",Heat21State());

            yield return Heat21Reported();
            street13Stars=2;street13Heat=2;yield return Street13Wait(.2f);      // one star leaves no circle
            yield return Heat21RunOut();
            bool round1=heat21Circle;
            Shops15Host.Heat21ProbeHair(traveler);
            yield return Street13Wait(.5f);
            Heat21Check(round1&&!heat21Circle,"clearing the clue ends the circle",Heat21State()+" before="+round1);
            yield return Heat21Reported();
            street13Stars=2;street13Heat=2;yield return Street13Wait(.2f);      // one star leaves no circle
            yield return Heat21RunOut();
            bool round2=heat21Circle;
            heat21CircleLeft=.3f;
            yield return Street13Wait(.8f);
            Heat21Check(round2&&!heat21Circle&&!heat21Tracked,"waiting ends the circle",Heat21State()+" before="+round2);

            // 9. Giving up: half the fine and the bat stays; mashing breaks free with a star more.
            var originalSize=new Vector2Int(Screen.width,Screen.height);
            var originalMode=Screen.fullScreenMode;
            for(int round=0;round<2;round++){
                var size=round==0?new Vector2Int(1280,720):new Vector2Int(3440,1440);
                Screen.SetResolution(size.x,size.y,false);
                yield return Heat21Fresh();
                Heat21Check(Screen.width==size.x&&Screen.height==size.y,"arrest125 resolution "+size,$"{Screen.width}x{Screen.height}");
                // Leave the cars from the clue tests behind. Keep the framing across the decision.
                player=lastPose=heat21Spot+heat21Along*24;
                var slot=Arrest125Slot(2,3);
                street13Left.Add(slot);Coop29List(slot);
                var eye=data.World(player-heat21Along*4+across*2,1.5f);
                HoldCamera(eye,data.World(player+heat21Along*1.5f,1.5f),42);
                yield return Street13Wait(.35f);
                if(round==0)yield return Arrest125Frame("approach",Arrest125Cue.None,true);
                StreetPay(1000,"probe");
                StreetSetStars(2);street13Spawn=1e9f;street13Bat=true;
                Street13Deploy(Heat21PoliceAt(player+heat21Along*6),0);
                yield return Street13Wait(.2f);
                Heat21Check(heat21Prompt==2,"the prompt to give up",Heat21State());
                if(round==0){
                    yield return Arrest125Frame("give-up",Arrest125Cue.Offer,true);
                    Arrest125Cost();
                    Arrest133Rides();
                    castTaps.Add(Key.E);
                    yield return Arrest125Frame("tap",Arrest125Cue.Hold);
                    castTaps.Remove(Key.E);
                    yield return Arrest125Frame("release",Arrest125Cue.Offer,true);
                    var wreck=Wreck31Standing(slot.pose,slot.type);
                    Wreck31Get(wreck).damage.engine=Wreck31Damage.Breakdown;
                    yield return Arrest125Frame("dead-engine",Arrest125Cue.Offer);
                    yield return Street13Tap(Key.F);
                    Heat21Check(walking&&street13CarNear,"arrest125 dead car in reach stays parked",Heat21State());
                    Wreck31Forget(wreck.key);
                }
                yield return Arrest125Devices();
                int cash=StreetCash,arrests=street13Arrests;
                var controller=round==1&&Pad16.On?Pad16.Host:null;
                if(controller!=null){controller.Heat21Pad(true);controller.Heat21Press(true);}
                else{castTaps.Add(Key.E);castHeld.Add(Key.E);}
                yield return null;
                castTaps.Remove(Key.E);
                yield return Street13Wait(.22f);
                yield return Arrest125Frame("holding",Arrest125Cue.Hold);
                Heat21Check(heat21GiveClock>0&&heat21GiveClock<Heat21GiveHold,"arrest125 partial hold",Heat21State());
                for(t=0;t<2&&heat21Give!=2;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
                if(controller!=null)controller.Heat21Press(false);
                castHeld.Remove(Key.E);
                Heat21Check(heat21Give==2,"holding the button starts the cuffs",Heat21State());
                yield return Arrest125Frame(round==0?"cuffing":"before-escape",Arrest125Cue.Cuffs);
                ReleaseCamera();
                if(round==0){
                    Street13Unlist(slot.map);street13Left.Remove(slot);
                    for(t=0;t<6&&street13Arrests==arrests;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
                    for(t=0;t<8&&street13Outcome!=0;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
                    Heat21Check(street13Arrests==arrests+1&&cash-StreetCash==Street13ArrestPerStar&&street13Bat&&street13Stars==0,
                        "giving up costs half and keeps the rest",$"fine={cash-StreetCash} bat={street13Bat} "+Heat21State());
                }else{
                    for(int i=0;i<Heat21Mashes;i++){
                        if(controller==null){yield return Street13Tap(Key.E);continue;}
                        controller.Heat21Press(true);yield return null;
                        controller.Heat21Press(false);yield return null;
                    }
                    if(controller!=null)controller.Heat21Pad(false);
                    Heat21Check(street13Stars==3&&heat21Give==0&&street13Arrests==arrests&&street13Outcome==0,
                        "mashing breaks free and adds a star",$"arrests={street13Arrests-arrests} "+Heat21State());
                    yield return Arrest125Frame("free",Arrest125Cue.Offer,true);
                    var besideCar=player;
                    player=lastPose=besideCar-heat21Along*14;
                    yield return Street13Wait(.3f);
                    yield return Arrest125Frame("departure",Arrest125Cue.None);
                    player=lastPose=besideCar;
                    yield return Arrest125Frame("return",Arrest125Cue.Offer,true);
                    yield return Street13Tap(Key.F);
                    Heat21Check(!walking&&StreetInOtherCar&&street13Type==slot.type&&heat21Give==0,
                        "arrest125 the offered car drives away",Heat21State());
                    StreetSetStars(0);
                    yield return Street13Wait(2);
                    if(!walking)yield return Street13Tap(Key.F);
                    yield return Street13Wait(2);
                    Street13Unlist(slot.map);street13Left.Remove(slot);
                }
            }
            Screen.SetResolution(originalSize.x,originalSize.y,originalMode);
            yield return Heat21Fresh();
            StreetSetStars(2);street13Spawn=1e9f;
            yield return Street13Tap(Key.Z);
            yield return Street13Wait(.6f);
            Street13Deploy(Heat21PoliceAt(player+heat21Along*7),0);
            yield return Street13Wait(.2f);
            Heat21Check(heat21Prompt!=2,"no giving up right after a punch",Heat21State());

            // Cuffing stops a ready pistol, even after the warning has expired.
            yield return Heat21Fresh();
            StreetSetStars(4);street13Spawn=1e9f;
            var guard=Guns27Cop(0,player+heat21Along*6);
            guard.guns27Warned=true;guard.guns27Cool=0;
            int shots=guns27CopShots;
            heat21Give=2;heat21GiveClock=0;
            Guns27Officer(guard,.016f,player-guard.map,6);
            Heat21Check(guns27CopShots==shots&&guard.guns27Cool<=0,"no shot during cuffing",Heat21State());
            heat21Give=0;
            Guns27Officer(guard,.016f,player-guard.map,6);
            Heat21Check(guns27CopShots==shots+1,"same officer can fire outside cuffing",Heat21State());
            for(int attack=0;attack<2;attack++){
                StreetSetStars(2);heat21Give=2;heat21GiveClock=0;
                if(attack==0)fight30Stomp=0;else guns27FiredAt=Valley.Time;
                Heat21CuffTick(.016f,false);
                Heat21Check(heat21Give==0&&street13Stars==3&&!Heat21MayGive&&!heat21Gave,
                    "stomping or firing breaks surrender",$"attack={attack} "+Heat21State());
                fight30Stomp=-1;guns27FiredAt=-99;heat21Grace=0;
            }

            // 10. The same context button on a pad: D-pad right talks a caller out of it.
            yield return Heat21Fresh();
            yield return Heat21Punch(9);
            foreach(var call in heat21Calls)if(call.on){
                var f=Heat21Caller(call);
                if(f!=null){player=lastPose=f.map+Direction(bodyAngle)*1.3f;}
            }
            bool pad=Pad16.Host!=null&&Pad16.On;
            if(pad){
                Pad16.Host.Heat21Pad(true);
                yield return Street13Wait(.3f);
                yield return Heat21Shot("talk-pad");
                Pad16.Host.Heat21Press(true);
                yield return null;yield return null;
                Pad16.Host.Heat21Press(false);
                yield return Street13Wait(.3f);
                Pad16.Host.Heat21Pad(false);
            }
            Heat21Check(pad&&Heat21Count()==0&&street13Stars==0,"D-pad right talks them out of it",Heat21State()+" pad="+pad);

            Debug.Log($"AMHERST heat21 probe finished, {heat21Fails} failed");
            Application.Quit(heat21Fails==0?0:3);
        }
    }

    public sealed partial class Shops15Host
    {
        // What a NEXT on the hair row does, without the bill.
        internal static bool Heat21ProbeHair(int who){
            var h=shops15Live;
            if(h==null||!h.shops15Ready)return false;
            h.shops15Hair[who]=(byte)((h.shops15Hair[who]+1)%Shops15Places.Hair.Length);
            h.shops15Styled=true;h.Shops15ApplyLook(who);
            return true;
        }
        // The garage's own RESPRAY button.
        internal static bool Heat21ProbeRespray(){
            var h=shops15Live;
            if(h==null||!h.shops15Ready)return false;
            h.Shops15Respray();
            return true;
        }
    }

    public sealed partial class Pad16Host
    {
        // A virtual pad for the length of one press.
        internal void Heat21Pad(bool on){
            if(on){
                pad16ProbeStarted=true;pad16Probe=true;          // its own probe stays where it is
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                pad16Virtual=InputSystem.AddDevice<Gamepad>();
                pad16UsingPad=true;
            }else{
                if(pad16Virtual!=null)InputSystem.RemoveDevice(pad16Virtual);
                pad16Virtual=null;pad16Probe=false;pad16UsingPad=false;pad16Device=-1;pad16Lost=false;
            }
        }
        internal void Heat21Press(bool down)=>Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,down?1:0,0);
    }
}
#endif
