using System.Collections.Generic;
using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    // Candido, the fourth traveler (id 3).
    //
    // He is not playable at the start: he stands outside the CVS by day, and playing his scene
    // there unlocks him and his phone calls.
    // Test runs have him unlocked unless -candidoLock is given. Probe: CandidoProbe.cs.
    public sealed partial class Homecoming
    {
        bool candidoHello;
        int CandidoTravelers(){
            if(Valley.Failed("candido"))return 3;
            // Player posing keeps one slot per traveler; with only three, a
            // fourth would throw on every frame.
            if(folk9Travelers.Length<4||m10RestKnown.Length<4||m10RestTurn.Length<4){
                Debug.LogWarning("AMHERST candido needs four traveler slots in Folk9Player.cs and Move10Anim.cs");
                return 3;
            }
            return 4;
        }
        void CandidoChosen()=>candidoHello=traveler==3;
        // Said on the next frame, over the number the traveler key shows.
        void CandidoGreet(float dt){
            if(!candidoHello||dt<=0)return;
            candidoHello=false;
            Tell("Candido");
        }

        // ---------------------------------------------------------------- the lock
        const string CandidoKey="amherst.candido.v1";
        int CandidoSaved=>int.TryParse(U4Save.Get(CandidoKey),out int state)?state:0;
        void CandidoSave(int state){
            U4Save.Set(CandidoKey,state.ToString(System.Globalization.CultureInfo.InvariantCulture));
            U4Save.Flush();
        }
        // Test runs save nothing, except the unlock probe, whose point it is.
        bool CandidoSaves=>!testing||Valley.Probe("-candidoProbe");
        // The sidewalk at the door of the CVS downtown (North Pleasant Street).
        static readonly Vector2 CandidoSpot=new Vector2(-419.5f,1453f),CandidoKerb=new Vector2(-408.2f,1447f);
        bool candidoLocked=true,candidoSeen;
        // How many travelers the N key goes round.
        int CandidoRoster=>travelers.Length>3&&candidoLocked?3:travelers.Length;

        void CandidoStart(){
            candidoLocked=travelers.Length>3&&!coop16ServerOn;
#if AMHERST_TESTS
            if(testing&&!Valley.Probe("-candidoLock"))candidoLocked=false;
            if(candidoLocked&&testing&&CandidoSaves&&!Valley.Probe("-candidoKeep"))CandidoSave(0);
#endif
            candidoSeen=false;
            if(candidoLocked&&CandidoSaves){
                int saved=CandidoSaved;
                candidoSeen=saved>0;candidoLocked=saved<2;
            }
            if(candidoLocked)missions13.Can.Remove("candido");
            CandidoProbeStart();
        }
        partial void CandidoProbeStart();
        // A game from before the lock: whoever had done one of his jobs, or was him, keeps him.
        void CandidoLoaded(){
            if(!candidoLocked||U4Save.Get(CandidoKey)!=null)return;
            bool had=traveler==3;
            for(int i=0;i<missions13Book.Activities.Length;i++)
                had|=missions13.Times[i]>0&&missions13Book.Activities[i].Id.StartsWith("vega_",System.StringComparison.Ordinal);
            if(had)CandidoOpen();
        }
        // Message 1, ride bit 7. Borrow only the permission, never the save.
        bool Coop29HasCandido=>!candidoLocked;
        void Coop29Candido(bool session){
            if(!candidoLocked||missions13==null||coop16Client)return;
            bool available=false;
            if(session)for(int i=1;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(g.here&&g.heard&&(g.ride&128)!=0){available=true;break;}
            }
            if(available){
                if(missions13.Can.Add("candido")&&CandidoSaves&&U4Save.Get(CandidoKey)==null)CandidoSave(0);
            }else missions13.Can.Remove("candido");
        }
        void CandidoOpen(){
            candidoLocked=false;
            missions13.Can.Add("candido");
            if(CandidoSaves)CandidoSave(2);
        }

        // ---------------------------------------------------------------- the scene
        enum CandidoBeat{Waiting,Hello,Carts,Bag,Return,Start,Push,Runaway,Burning}
        CandidoBeat candidoBeat;
        Missions13Actor candidoMan,candidoRide,candidoBag;
        readonly Missions13Actor[] candidoCarts=new Missions13Actor[3];
        readonly Queue<(string who,string text)> candidoLines=new Queue<(string,string)>();
        float candidoLineLeft,candidoClock,candidoNag;
        int candidoGusts;
        Vector2 candidoBagTo,candidoStood;

        void CandidoSay(string text,string who="Candido Vega")=>candidoLines.Enqueue((who,text));
        const string Cine132CandidoHello="Finally. Candido Vega. Twelve years in Los Angeles. You've heard of me or you're lying.";
        const string Cine132CandidoEnd="New plan. You drive now. Your car. I'll call you. You're welcome.";
        bool candidoAsk278,freeCandido278;
        bool CandidoTalking=>candidoLines.Count>0||candidoLineLeft>0;
        Missions13Actor CandidoThing(string model,Vector2 at,float facing){
            return new Missions13Actor{id=40,kind=A13.Stuff.Thing,here=true,at=at,target=at,facing=facing,body=Missions13Thing(model)};
        }
        string CandidoGoal=>candidoBeat switch{
            CandidoBeat.Carts=>"Shove the three carts away from Candido's car",
            CandidoBeat.Bag=>"Catch the garment bag",
            CandidoBeat.Return=>"Take the bag back to Candido",
            CandidoBeat.Start=>Pad16.Text("Start the car ({Use} at the driver's door)"),
            CandidoBeat.Push=>"Push the car. Walk into the back of it",
            CandidoBeat.Runaway=>Pad16.Text("Catch the car ({Use})"),
            _=>""
        };
        // The scene goes on for a few lines after he has been won.
        bool CandidoOn=>candidoLocked||candidoBeat==CandidoBeat.Burning;
        bool CandidoHere=>CandidoOn&&!Valley.Failed("candido")&&missions13.State==A13.State.Idle&&
            (candidoBeat!=CandidoBeat.Waiting||Valley.Hour>=7&&Valley.Hour<20);
        // He waits three meters from the CVS door: the button belongs to whichever is closer.
        internal bool CandidoBefore(Vector2 door)=>CandidoTalkable&&(player-candidoMan.at).sqrMagnitude<(player-door).sqrMagnitude;
        bool CandidoBusy=>candidoMan!=null&&candidoBeat!=CandidoBeat.Waiting&&(player-CandidoSpot).sqrMagnitude<60*60;
        bool CandidoTurn=>CandidoTalkable&&string.IsNullOrEmpty(Rooms19Host.Live?.Prompt);
        bool CandidoTalkable=>candidoBeat==CandidoBeat.Waiting&&candidoMan!=null&&walking&&!aboard14&&rooms19Room==null&&Vector2.Distance(player,candidoMan.at)<=3.5f;

        void CandidoClear(){
            if(candidoMan!=null)Missions13Destroy(candidoMan.body);
            if(candidoBag!=null)Missions13Destroy(candidoBag.body);
            for(int i=0;i<candidoCarts.Length;i++){if(candidoCarts[i]!=null)Missions13Destroy(candidoCarts[i].body);candidoCarts[i]=null;}
            candidoAsk278=false;
            candidoMan=candidoRide=candidoBag=null;
            candidoBeat=CandidoBeat.Waiting;candidoLines.Clear();candidoLineLeft=0;
            missions13Fires.RemoveAll(f=>f.on=="");
        }
        void CandidoDispose(){
            if(missions13!=null)CandidoClear();
        }
        void CandidoTick(float dt){
            if(QuestOn84){
                if(CandidoTalkable&&I1Tap(Cmd.Interact))RefuseOdd84(LaneOdd84.Candido);
                return;
            }
            if(!CandidoOn||dt<=0){
                if(candidoMan!=null&&!CandidoOn)CandidoClear();
                return;
            }
            float far=Vector2.Distance(player,CandidoSpot);
            if(!CandidoHere||far>(candidoBeat==CandidoBeat.Waiting?170:220)){
                if(candidoMan!=null)CandidoClear();
                return;
            }
            if(candidoMan==null){
                if(far>150)return;
                candidoMan=new Missions13Actor{id=40,kind=A13.Stuff.Person,here=true,name="Candido Vega",at=CandidoSpot,target=CandidoSpot,
                    facing=WorldData.Heading(Vector2.right),body=Missions13Person("man_cardigan","candido"),order=A13.Order.Stand};
            }
            if(!candidoSeen&&far<60){
                candidoSeen=true;
                if(CandidoSaves)CandidoSave(1);
                Missions13Sign("SOMEBODY AT THE CVS IS YELLING");
            }
            candidoLineLeft-=dt;
            if(candidoLineLeft<=0&&candidoLines.Count>0){
                var line=candidoLines.Dequeue();
                candidoLineLeft=A13.Engine.Reading(line.text);
                Missions13Said(line.who,line.text,candidoLineLeft);missions13Heading1=line.who;
                candidoLineLeft=missions13SaidLeft;
            }
            // E also turns the view on foot: give that turn back when E means talk.
            bool wants=CandidoTalkable||candidoBeat==CandidoBeat.Start||candidoBeat==CandidoBeat.Runaway;
            if(wants&&walking&&!inspecting&&!Swim21Swimming&&I1Held(Cmd.Interact))heading-=Time.deltaTime*2;
            candidoClock+=dt;candidoNag+=dt;
            CandidoStep(dt);
            candidoStood=player;
        }
        void CandidoNext(CandidoBeat beat){candidoBeat=beat;candidoClock=0;candidoNag=0;Missions13Chime();}
        void CandidoNagged(string text){
            if(candidoNag<13||CandidoTalking)return;
            candidoNag=0;CandidoSay(text);
        }
        // Where the wind takes the bag: as near to 'way' as open ground allows, never through or into a wall.
        Vector2 CandidoBlow(Vector2 from,Vector2 way){
            float aim=WorldData.Heading(way),reach=way.magnitude;
            foreach(float part in new[]{1f,.6f})for(int k=0;k<8;k++){
                var d=WorldData.Direction(aim+(k+1)/2*(k%2==0?-.785f:.785f))*reach*part;
                bool open=true;
                for(float t=1;open&&t>.1f;t-=.5f/(reach*part))open=Missions13Free(from+d*t);
                if(open)return from+d;
            }
            return from;
        }
        // Walking into something of this scene shoves it.
        bool CandidoShoves(Vector2 at,float reach){
            var rel=at-player;float far=rel.magnitude;
            return walking&&far<reach&&far>.01f&&Vector2.Dot(WorldData.Direction(heading),rel/far)>.2f&&(pace>.05f||I1Held(Cmd.Forward));
        }
        // His car and the carts need the space in front of the shop, and the first yards of its way.
        static bool CandidoInWay(Vector2 at)=>Mathf.Abs(at.x-CandidoKerb.x)<5.5f&&at.y>CandidoKerb.y-7&&at.y<CandidoKerb.y+13;
        bool CandidoBoxed(){
            if(CandidoInWay(parked))return true;
            if(coop16On)for(int k=0;k<coop16Guests.Length;k++){
                var g=coop16Guests[k];
                if(g!=null&&g.here&&g.heard&&(g.flags&F16Parked)!=0&&CandidoInWay(g.parkedMap))return true;
            }
            return false;
        }
        void CandidoStep(float dt){
            var man=candidoMan;bool e=walking&&I1Tap(Cmd.Interact);
            if(!walking&&(player-man.at).sqrMagnitude<25&&I1Tap(Cmd.Interact))Hint132Notice(Hint132Walk);
            if(candidoBeat==CandidoBeat.Waiting){
                var v=player-man.at;
                if(v.sqrMagnitude<64)man.facing+=Mathf.Clamp(Angle(man.facing,WorldData.Heading(v)),-3*dt,3*dt);
                if(!candidoAsk278&&candidoDay278!=Day278&&v.sqrMagnitude<14*14&&candidoNag>9&&!CandidoTalking){candidoNag=0;CandidoSay("HEY. You. Yeah, you with the legs. Get over here, this is a fashion emergency.");}
                bool accepting278=candidoAsk278;
                if(!candidoAsk278){
                    if(!CandidoTurn||!e||missions13Offer>=0)return;
                }else{
                    int answer=Pick278(2);
                    if(answer<0&&v.sqrMagnitude<=64)return;
                    candidoAsk278=false;
                    if(answer!=0){
                        if(missions13Said1==Cine132CandidoHello)Silence278();
                        IntroShotEnd();return;
                    }
                }
                if(!accepting278){candidoLines.Clear();candidoLineLeft=0;}
                if(CandidoBoxed()){
                    candidoNag=0;
                    CandidoSay("Whose car is that? In front of the shop? That is HER spot. Move it, then we talk.");
                    return;
                }
                if(!accepting278){
                    freeCandido278=false;candidoAsk278=true;marked278=stick278=0;
                    Open278(Candido278,man.body.rig,man.body.root.transform.position);
                    if(candidoDay278!=Day278){
                        candidoDay278=Day278;
                        Missions13Said(man.name,Cine132CandidoHello,A13.Engine.Reading(Cine132CandidoHello));
                        missions13Heading1=man.name;candidoLineLeft=missions13SaidLeft;
                    }
                    return;
                }
                var south=WorldData.Heading(Vector2.up);
                candidoRide=new Missions13Actor{id=41,kind=A13.Stuff.Vehicle,here=true,at=CandidoKerb,target=CandidoKerb,facing=south,shape=0,paint=9};
                for(int i=0;i<3;i++)candidoCarts[i]=CandidoThing("cart",CandidoKerb+(i==0?new Vector2(-2.2f,-1.2f):i==1?new Vector2(-2.2f,1.3f):new Vector2(-.3f,3.4f)),south+i*.7f);
                CandidoSay("See that? Vintage. A collector's piece. Some animal boxed her in with shopping carts.");
                CandidoSay("I'd move 'em myself, but this suit is dry clean only and so are my hands.");
                CandidoSay("Carts. Off. Go. Gently near the paint, she's older than your mom.");
                CandidoNext(CandidoBeat.Hello);
                if(!freeCandido278)Cine132Queue(Cine132Find("cvs"),false,man.at);
                return;
            }
            // He follows, at the pace of a man who will not crease.
            var spot=candidoBeat==CandidoBeat.Runaway||candidoBeat==CandidoBeat.Burning?candidoRide.at+new Vector2(-3.6f,-2):CandidoSpot;
            if(Vector2.Distance(man.at,spot)>.6f)Missions13Walk(man,spot,candidoBeat==CandidoBeat.Burning?2.2f:1.1f,dt);
            else{man.speed=0;man.facing+=Mathf.Clamp(Angle(man.facing,WorldData.Heading(player-man.at)),-3*dt,3*dt);}
            switch(candidoBeat){
                case CandidoBeat.Hello:
                    if(candidoLines.Count<2)CandidoNext(CandidoBeat.Carts);
                    break;
                case CandidoBeat.Carts:{
                    int gone=0;
                    foreach(var cart in candidoCarts){
                        if(CandidoShoves(cart.at,1.5f)){
                            var away=(cart.at-player).normalized;
                            if(cart.speed<1){Missions13Chime();if(!CandidoTalking)CandidoSay(candidoClock<8?"Not INTO her! Away! Away is the other one!":"Yeah! Show that cart who pays rent!");}
                            cart.speed=5.5f;cart.path=null;cart.endFacing=WorldData.Heading(away);
                        }
                        if(cart.speed>0){
                            var next=cart.at+WorldData.Direction(cart.endFacing)*cart.speed*dt;
                            if(Missions13Free(next))cart.at=next;else cart.endFacing+=2.4f;
                            cart.facing+=cart.speed*dt;cart.speed=Mathf.Max(0,cart.speed-4*dt);
                        }
                        if(Vector2.Distance(cart.at,candidoRide.at)>5.2f)gone++;
                    }
                    CandidoNagged("Those carts aren't gonna bully themselves, superstar.");
                    if(gone<3)break;
                    candidoBag=CandidoThing("garment_bag",CandidoSpot+new Vector2(1.6f,1),0);
                    candidoBagTo=CandidoBlow(candidoBag.at,new Vector2(2,13));candidoGusts=0;
                    candidoLines.Clear();
                    CandidoSay("Beautiful. A natural. You've got the hands of a man who's been fired a lot.");
                    CandidoSay("WIND. The bag! That's my other suit! I can't run, running wrinkles!");
                    CandidoNext(CandidoBeat.Bag);
                }break;
                case CandidoBeat.Bag:{
                    var bag=candidoBag;
                    var to=candidoBagTo-bag.at;float left=to.magnitude;
                    if(left>.2f){bag.at+=to/left*Mathf.Min(left,7.5f*dt);bag.facing+=9*dt;bag.liftIn=0;}
                    else if(Vector2.Distance(player,bag.at)<2.4f&&walking){
                        if(candidoGusts<2){
                            var from=(bag.at-player).normalized;
                            candidoBagTo=CandidoBlow(bag.at,from*(candidoGusts==0?11:9)+new Vector2(-from.y,from.x)*4);
                            CandidoSay(candidoGusts==0?"Bro it's RIGHT THERE. It's mocking you!":"Dive! What are your knees for? DIVE!");
                            candidoGusts++;
                        }else{
                            Missions13Destroy(bag.body);candidoBag=null;
                            candidoLines.Clear();CandidoSay("Got it! Now bring it here. Carry it like a baby. A rich baby.");
                            CandidoNext(CandidoBeat.Return);
                        }
                    }
                    CandidoNagged("That suit's out there alone and it has never been alone.");
                }break;
                case CandidoBeat.Return:
                    if(Vector2.Distance(player,man.at)>3.2f){CandidoNagged("Over here. The handsome one.");break;}
                    CandidoSay("You checked the pockets? You checked the pockets. Unbelievable. There was a mint in there.");
                    CandidoSay("Fine. Start her up. Listen to that engine and weep.");
                    CandidoNext(CandidoBeat.Start);
                    break;
                case CandidoBeat.Start:
                    // A cart that was pushed aside can stand between the player and the door.
                    if(e&&Vector2.Distance(player,candidoRide.at)<=4.4f){
                        Missions13Bit13(data.World(candidoRide.at,.5f),new Vector3(0,.8f,0),.9f,2.5f,new Color(.1f,.1f,.1f),false,-.6f,.5f,true);
                        candidoLines.Clear();
                        CandidoSay("Hrrk. Hrrk. Pfff.","The car");
                        CandidoSay("She's shy. That's a shy engine. Very European.");
                        CandidoSay("Get behind her and push. I'll narrate.");
                        CandidoNext(CandidoBeat.Push);
                    }else CandidoNagged("Driver's door. The one that still closes.");
                    break;
                case CandidoBeat.Push:{
                    var ride=candidoRide;
                    if(CandidoShoves(ride.at,3.3f)&&player.y<ride.at.y-1)ride.speed=2.2f;
                    else ride.speed=Mathf.Max(0,ride.speed-2.5f*dt);
                    CandidoRoll(dt);
                    if(ride.speed>0)ride.wait+=dt;
                    if(ride.wait>2&&ride.stuck<1){ride.stuck=1;CandidoSay("Look at those lines. Italian designers cried over those lines.");CandidoSay("Harder. You push like somebody's assistant.");}
                    CandidoNagged("From the BACK. Walk into the back of her. Science.");
                    if(ride.at.y-CandidoKerb.y<9)break;
                    candidoLines.Clear();
                    CandidoSay("SHE'S ROLLING! Listen to her! You can't teach that!");
                    CandidoSay("...Who's steering? Nobody's steering. Why is nobody steering?!");
                    CandidoNext(CandidoBeat.Runaway);
                }break;
                case CandidoBeat.Runaway:{
                    var ride=candidoRide;
                    ride.speed=Mathf.Min(3.6f,1.8f+candidoClock*.25f);
                    CandidoRoll(dt);
                    bool caught=e&&Vector2.Distance(player,ride.at)<4;
                    CandidoNagged("Run! You're allowed! You're wearing garbage already!");
                    if(!caught&&ride.at.y-CandidoKerb.y<42)break;
                    ride.speed=0;
                    var at=data.World(ride.at,.6f);
                    missions13TrickAct=null;missions13Fires.Add(("",at,26));Missions13Bang(at,false);
                    candidoLines.Clear();
                    CandidoSay(caught?"You got her! Look at that. Not a scratch. A classic. They don't build 'em like...":"She stopped on her own. See? Trained. A classic. They don't build 'em like...");
                    CandidoSay("Is that warmth? That's warmth. That's a heated exterior. Premium feature.");
                    CandidoSay("...Okay, she's on fire. She's on fire and she's STILL the best looking thing on this street.");
                    CandidoSay(Cine132CandidoEnd);
                    CandidoNext(CandidoBeat.Burning);
                    Cine132Queue(Cine132Find("cvs"),true,man.at);
                    CandidoOpen();
                    Missions13Sign("CANDIDO UNLOCKED");
                    Tell(Pad16.Text(Pad16Hints.Either("Candido unlocked  /  HOLD {Traveler} TO CHOOSE  /  he'll phone","Candido unlocked  /  {Wheel} + {Look}: Switch  /  he'll phone")),9);
                }break;
                case CandidoBeat.Burning:
                    if(CandidoTalking)break;
                    missions13Leaving.Add(new Missions13Actor{id=40,kind=A13.Stuff.Person,at=man.at,facing=man.facing,body=man.body});
                    man.body=null;
                    CandidoClear();
                    break;
            }
        }
        void CandidoRoll(float dt){
            var ride=candidoRide;
            ride.at.y+=ride.speed*dt;ride.at.x+=ride.speed*dt*.045f;ride.travel+=ride.speed*dt;
        }
        // After the town's cars are listed for this frame.
        void CandidoLate(float dt){
            if(!CandidoOn)return;
            if(candidoRide!=null&&!cleanFrame)Missions13Car(candidoRide);
            if(candidoMan!=null&&candidoMan.body!=null){
                Missions13Show(candidoMan,dt);
                if(candidoBeat==CandidoBeat.Waiting){
                    if((player-candidoMan.at).sqrMagnitude<64)Wave31(candidoMan.body.rig,candidoMan.body.wave+=dt);
                    else candidoMan.body.wave=0;
                }
            }
            if(candidoBag!=null)Missions13Show(candidoBag,dt);
            foreach(var cart in candidoCarts)if(cart!=null){cart.liftIn=0;Missions13Show(cart,dt);}
        }
        void CandidoHud(){
            if(!CandidoOn||candidoMan==null)return;
            var goal=CandidoGoal;
            if(goal.Length>0){
                Task46();
                Fill(26,90,330,66,missions13Shade);Fill(26,90,3,66,Mint);
                Text("THE VINTAGE",42,94,306,20,12,Mint,bold);
                Text(goal,42,114,304,40,15,Milk,bold,TextAnchor.UpperLeft,true);
            }
            if(CandidoTurn&&!candidoAsk278){
                Fill(W*.5f-150,H-160,300,30,missions13Shade);
                Center(Pad16.Text("{Use}   Talk to Candido"),W*.5f-150,H-160,300,30,15,Gold,bold);
            }
        }
        bool CandidoMapVisible=>candidoLocked&&candidoSeen&&Valley.Hour>=7&&Valley.Hour<20;
    }
}
