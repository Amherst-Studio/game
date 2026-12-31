using UnityEngine;

// The Protest (10 silly local causes, signs, chants, counter-protester, suit bribe,
// honk cheers, join & march, brawl + police) and 8 short GTA-style street encounters.
namespace Amherst
{
    public sealed partial class Events16Host
    {
        internal readonly struct Events20Cause
        {
            public readonly string title,counterSign,counterQuip,suitPitch;
            public readonly string[] chants,signs;
            public Events20Cause(string title,string[] chants,string[] signs,string counterSign,string counterQuip,string suitPitch){
                this.title=title;this.chants=chants;this.signs=signs;
                this.counterSign=counterSign;this.counterQuip=counterQuip;this.suitPitch=suitPitch;
            }
        }

        // Ten silly, strictly local Amherst causes. No real politics, parties, persons or religions.
        internal static readonly Events20Cause[] Events20Causes={
            new Events20Cause("Free the Parking Spaces",
                new[]{"TWO HOURS IS NOT ENOUGH!","METERS ARE DAYLIGHT ROBBERY!","FREE THE SPOTS! FREE THE STREETS!"},
                new[]{"FREE PARKING NOW","NO MORE TICKETS","METERS ARE THEFT","5 MORE MINUTES"},
                "BUY A BIKE, COWARDS",
                "Walk two blocks, you'll survive.",
                "I own the parking garage. Scatter 'em for sixty bucks?"),
            new Events20Cause("Leaf Blowers Are Violence",
                new[]{"RAKE IT! DON'T WAKE IT!","SEVEN A.M. IS A CRIME SCENE!","SILENCE THE SCREAMING TUBES!"},
                new[]{"BAN LEAF BLOWERS","RAKES NOT RAGE","LET US SLEEP","90 DB OF HATE"},
                "MY YARD MY JET ENGINE",
                "I bought the backpack model just for today.",
                "I sell commercial blowers. Clear 'em out, sixty cash."),
            new Events20Cause("Justice for the Pleasant Street Pothole",
                new[]{"IT ATE MY AXLE! IT ATE MY SOUL!","PATCH THE PIT! STOP PAINTING IT!","PLEASANT STREET? NOTHING PLEASANT!"},
                new[]{"RIP MY FRONT TIRE","FIX THE CRATER","HAS ITS OWN ZIP","HONK IF IT ATE YOU"},
                "IT SLOWS SPEEDERS",
                "Best traffic calming this town ever built.",
                "I run the alignment shop. Sixty bucks to chase 'em off."),
            new Events20Cause("Bring Back the Old Ice Cream Flavor",
                new[]{"MAPLE WALNUT OR WE WALK!","WHO ASKED FOR LAVENDER BEET?!","GIVE US BACK THE GOOD SCOOP!"},
                new[]{"BRING BACK MAPLE","NO BEET SWIRL","SCOOP JUSTICE","MY CONE MY CALL"},
                "BEET SWIRL SLAPS",
                "You people are scared of root vegetables.",
                "I supply the creamery. Shut this down for sixty bucks."),
            new Events20Cause("Geese Pay No Taxes",
                new[]{"HONK LESS! PAY MORE!","THEY OWN THE POND! TAX THE BIRDS!","NO TAXATION WITHOUT MIGRATION!"},
                new[]{"TAX THE GEESE","FREELOADING BIRDS","HONK MAFIA OUT","AUDIT THE FLOCK"},
                "GEESE WERE HERE FIRST",
                "Try auditing a Canada goose. See who wins.",
                "My client is a bird sanctuary. Break it up, sixty cash."),
            new Events20Cause("Save the Crooked Bench",
                new[]{"LEANING LEFT IS CHARACTER!","HANDS OFF OUR WOBBLY WOOD!","LEVEL BENCHES HAVE NO SOUL!"},
                new[]{"SAVE THE BENCH","PROUDLY CROOKED","DO NOT LEVEL US","WOBBLE = HERITAGE"},
                "I FELL OFF IT TWICE",
                "My chiropractor agrees with the town.",
                "I won the new bench contract. Sixty bucks to clear 'em."),
            new Events20Cause("Too Many Roundabouts",
                new[]{"I'VE BEEN CIRCLING SINCE TUESDAY!","FOUR-WAY STOPS! SIMPLE LIVES!","LET US EXIT! LET US LIVE!"},
                new[]{"STOP THE CIRCLES","STILL IN THE LOOP","BRING BACK STOPS","DIZZY AND MAD"},
                "USE YOUR BLINKER",
                "It's a circle, Harold, not a labyrinth.",
                "I built the roundabout. Sixty cash if you clear the lawn."),
            new Events20Cause("Squirrels Stole My Wi-Fi",
                new[]{"CHEW ACORNS! NOT FIBER!","THREE BARS IS A HUMAN RIGHT!","EVICT THE ROOF RODENTS!"},
                new[]{"STOP CABLE RODENTS","NEED MY STREAM","NUTS NOT WIRES","WIFI RIGHT NOW"},
                "GO OUTSIDE ONCE",
                "The squirrels are doing you a huge favor.",
                "I'm with the cable outfit. Don't let 'em blame us. Sixty?"),
            new Events20Cause("Ban 8 AM Classes",
                new[]{"NO BRAIN BEFORE TEN!","COFFEE IS NOT A CURE!","SLEEPY MINDS! EMPTY DESKS!"},
                new[]{"BAN 8AM CLASSES","TOO EARLY TO THINK","TEN AM OR BUST","MY ALARM CRIES"},
                "IM ALREADY AT WORK",
                "Wait till you hear about seven a.m. shifts, kid.",
                "Dean's office sent me. Disperse 'em, sixty cash."),
            new Events20Cause("Keep the Old Streetlights",
                new[]{"WARM ORANGE! NOT DENTIST WHITE!","WE DON'T NEED TO GLOW FROM SPACE!","DIM THE BULBS! SAVE THE VIBES!"},
                new[]{"NO LED SUNS","WARM LIGHTS ONLY","MY EYES HURT","STOP THE GLARE"},
                "I LIKE SEEING FEET",
                "I tripped on three tree roots last week.",
                "I sold the town those LEDs. Clear the common, sixty?")
        };

        // Protest loop centers: North Common (before Town Hall) and Amherst Common lawn.
        static readonly Vector2[] Events20ProtestSpots={
            new Vector2(-355f,1648f),
            new Vector2(-362f,1712f)
        };

        // ------------------------------------------------------------ weights & spotting
        static int Events20Weight(Homecoming game,int kind,int band,float hour,int weather,int rep){
            bool day=hour>=7.5f&&hour<19.5f;
            bool wet=weather==2||weather==3;
            if(Quest84Of(kind) is Quest84 quest)return quest.Weight(game,band,hour,weather,rep);
            switch(kind){
                case Events20Protest:{
                    if(!day||wet)return 0;
                    var p=game.Events16Player;
                    bool nearCommon=(p-Events20ProtestSpots[0]).sqrMagnitude<240f*240f||(p-Events20ProtestSpots[1]).sqrMagnitude<240f*240f;
                    return nearCommon?12:0;
                }
                case Events20Dent:return band<=2?9:3;
                case Events20Influencer:return (!wet&&day&&band<=2)?8:1;
                case Events20Turkey:return (band==0||band==1||band==2)&&day?9:0;
                case Events20Tow:return band<=2?8:2;
                case Events20LostStudent:return (band<=1||hour>=18f||hour<4f)?9:2;
                case Events20Cousin:return band<=2?8:2;
                case Events20Proposal:return (!wet&&day&&band<=2)?7:0;
                case Events20Prophet:return band<=2?8:3;
                default:return 0;
            }
        }

        bool? ProtestSpot49(Homecoming game,ref Search49 q,long until){
            if(q.protest==0)q.protest=1+Valley.HashInt(Valley.Frame+events16Rep+11,Events20ProtestSpots.Length);
            while(q.tried<Events20ProtestSpots.Length){
                var c=Events20ProtestSpots[(q.protest-1+q.tried)%Events20ProtestSpots.Length];
                float d=Vector2.Distance(q.here,c);
                if(d>=45&&d<=240&&game.Events16Resident(c)){
                    var result=SafeFoot49(game,c,c,ref q.foot,until,out q.at);
                    if(!result.HasValue)return null;
                    if(result.Value){q.face=WorldData.Heading(q.here-q.at);return true;}
                }
                q.foot=default;q.tried++;
                if(System.Diagnostics.Stopwatch.GetTimestamp()>=until)return null;
            }
            return false;
        }

        float Events20IgnoreSeconds(){
            if(events16Kind<Events16KindCount)return Events16Ignore;
            if(Now84 is Quest84 quest)return quest.Ignore;
            switch(events16Kind){
                case Events20Protest:return 115f;
                case Events20Dent:return 40f;
                case Events20Turkey:return 36f;
                case Events20Tow:return 42f;
                case Events20Proposal:return 42f;
                case Events20Prophet:return 32f;
                default:return 65f;
            }
        }

        // ------------------------------------------------------------ greetings & prompts
        void Events20Greet(Homecoming game,int kind){
            Now84?.Greet(game);
            switch(kind){
                case Events20Protest:{
                    var c=Events20Causes[events20Cause];
                    Events16Say("Protester","Hey! Grab a sign—"+c.title+"!",3.4f);
                    break;
                }
                case Events20Dent:Events16Say("Driver A","Tell this lunatic my bumper was mint five minutes ago!",3.4f);break;
                case Events20Influencer:Events16Say("Influencer","Yo! Hit a jump for my feed—forty-five bucks, I'm live!",3.4f);break;
                case Events20Turkey:Events16Say("Clerk","Stop that psycho! He stole a twenty-pound frozen turkey!",3.4f);break;
                case Events20Tow:Events16Say("Owner","Hey! This crook's towing the wrong car! Help me out!",3.4f);break;
                case Events20LostStudent:Events16Say("Student","Phone died. Drive me home? Pretty sure my house is brick.",3.4f);break;
                case Events20Cousin:Events16Say("Stranger","DONNY! Don't act brand new! Where's my fifty bucks?!",3.4f);break;
                case Events20Proposal:Events16Say("Proposer","Psst! I'm proposing—HONK right when I kneel, please!",3.4f);break;
                case Events20Prophet:Events16Say("Prophet","Wait! Two idiots crash right there in seconds. Bet $20?",3.4f);break;
                case Events20Mugger:break;
            }
        }

        bool Events20NearSuit(Homecoming game){
            return events16Kind==Events20Protest&&events20SuitFolk>=0&&events16Folk[events20SuitFolk].on
                &&game!=null&&(game.Events16Player-events16Folk[events20SuitFolk].at).sqrMagnitude<5.5f*5.5f;
        }

        string Events20NearText(Homecoming game){
            if(Now84 is Quest84 quest)return events20Asking?Events16AnswerPrompt:quest.Prompt(game);
            switch(events16Kind){
                case Events20Protest:
                    if(events20Fought)return "Police are coming—everybody scattered!";
                    if(events20PlayerSign)return "March with your sign   (hold {Use} Drop it)";
                    if(game!=null&&!game.Events16Walking)return events20Honked?"Step out to join, or roll on":"{Use} Honk for cheers";
                    if(Events20NearSuit(game))return "{Use} Take bribe ($60)   hold {Use} Tell him off";
                    return "{Use} Join protest   hold {Use} Heckle";
                case Events20Dent:
                    if(events20Asking)return Events16AnswerPrompt;
                    return "{Use} Play judge   hold {Use} Egg them on";
                case Events20Influencer:
                    return events16Joined?"Hit the ramp and get air!":"{Use} Take the stunt ($45)   hold {Use} Ruin take";
                case Events20Turkey:
                    if(events16Phase>=2)return "{Use} Return the turkey   hold {Use} Keep the bird";
                    return events16Joined?"Catch the turkey thief!":"{Use} Help the clerk   hold {Use} Tip off thief";
                case Events20Tow:
                    return "{Use} Expose wrong plate   hold {Use} Side with tow";
                case Events20LostStudent:
                    return events16Joined?"Drive where they point   hold {Use} Kick out":"{Use} Give 'em a lift   hold {Use} Point to bus";
                case Events20Cousin:
                    if(events20Asking)return Events16AnswerPrompt;
                    return "{Use} Talk to him   hold {Use} Brush him off";
                case Events20Proposal:
                    if(events16Phase==2)return game!=null&&!game.Events16Walking?"{Use} Honk NOW!":"{Use} Cheer NOW!";
                    if(events16Joined)return "Wait for the kneel—don't honk early!";
                    return "{Use} Ready to cue   hold {Use} Ruin the vibe";
                case Events20Prophet:
                    if(events16Joined)return events16Phase==1?"Watch the road—or {Use} honk to warn!":"Wait for the crash...";
                    return "{Use} Bet $20 he's wrong   hold {Use} Tip $10 & watch";
                case Events20Mugger:return Mugger20NearText();
                default:return "";
            }
        }

        void Events20RefreshNear(Homecoming game){
            if(events16Kind<Events16KindCount)return;
            if(events16Kind>=Quest84First){if(!Events16KeyTaken(game)&&(events20Asking||Events20Reach(game)))events16Near=Events20NearText(game);return;}
            if(events16Kind==Events20Mugger&&!Events16KeyTaken(game))
                events16Near=Mugger20NearText();
            else if(events16Kind==Events20Protest&&game!=null&&(game.Events16Player-events16At).sqrMagnitude<30f*30f&&!Events16KeyTaken(game))
                events16Near=Events20NearText(game);
            else if(events16Kind==Events20Proposal&&events16Joined&&!Events16KeyTaken(game))
                events16Near=Events20NearText(game);
            else if(events16Kind==Events20Turkey&&events16Phase==2&&!Events16KeyTaken(game))
                events16Near=Events20NearText(game);
        }

        bool Events20IsAsking()=>events16LiveOn&&events20Asking&&(events16Kind==Events20Dent||events16Kind==Events20Cousin||events16Kind>=Quest84First)||Mugger20IsAsking();

        bool Events20Reach(Homecoming game){
            if(!events16LiveOn||game==null)return false;
            if(events16Kind==Events20Mugger)return Mugger20Reach(game);
            if(Now84 is Quest84 quest)return quest.Reach(game);
            var me=game.Events16Player;
            bool Within(Vector2 at,float r)=>(me-at).sqrMagnitude<r*r;
            switch(events16Kind){
                case Events20Protest:
                    if(events20Fought)return false;
                    if(events20PlayerSign)return true;
                    return Within(events16At,28f)||Events20NearSuit(game);
                case Events20Dent:
                    return !events16Joined&&Within(events16At,Events16Near);
                case Events20Influencer:
                    return !events16Joined&&Within(events16At,Events16Near);
                case Events20Turkey:
                    if(!events16Joined)return Within(events16At,Events16Near)||Within(events16Home,Events16Near);
                    return events16Phase==2&&(Within(events16Goal,Events16Near)||Within(events16At,8f));
                case Events20Tow:
                    return !events16Joined&&Within(events16At,Events16Near);
                case Events20LostStudent:
                    return !events16Joined?Within(events16At,Events16Near):true;
                case Events20Cousin:
                    return !events16Joined&&Within(events16At,Events16Near);
                case Events20Proposal:
                    return !events16Joined?Within(events16At,Events16Near):events16Phase==1||events16Phase==2;
                case Events20Prophet:
                    return !events16Joined?Within(events16At,Events16Near):events16Phase==1&&!events20Crashed;
                default:return false;
            }
        }

        bool Events20HasAlt(Homecoming game){
            if(!events16LiveOn)return false;
            if(Now84 is Quest84 quest)return quest.HasAlt;
            switch(events16Kind){
                case Events20Protest:return !events20Fought&&(game==null||game.Events16Walking);
                case Events20Dent:return !events16Joined;
                case Events20Influencer:return !events16Joined;
                case Events20Turkey:return !events16Joined||events16Phase==2;
                case Events20Tow:return !events16Joined;
                case Events20LostStudent:return true;
                case Events20Cousin:return !events16Joined;
                case Events20Proposal:return !events16Joined;
                case Events20Prophet:return !events16Joined;
                default:return false;
            }
        }

        // Handles 1/2/3 choices, car honk triggers, and protest brawls before standard E/hold-E handling.
        bool Events20ReadSpecial(Homecoming game,float dt){
            if(events16Kind<Events16KindCount)return false;
            if(events16Kind==Events20Mugger)return Mugger20ReadInput(game,dt);
            if(Events20IsAsking()){
#if AMHERST_TESTS
                if(events20ProbeChoice>=0){int c=events20ProbeChoice;events20ProbeChoice=-1;Events20Answer(game,c);return true;}
#endif
                for(int i=0;i<3;i++)if(game.Events16Tap(Cmd.Answer1+i)){Events20Answer(game,i);return true;}
                return true;
            }
            if(events16Kind==Events20Protest&&!events20Fought){
                // Punch on foot or plow into the crowd -> starts a fight everyone regrets.
                bool punched=(game.Events16Walking&&game.Events20PunchedNow&&Events20NearProtester(game,3.2f));
#if AMHERST_TESTS
                punched|=events20ProbeFight;events20ProbeFight=false;
#endif
                bool hit=game.Events16Impacts!=events16Hits;
                if(hit)events16Hits=game.Events16Impacts;
                bool rammed=!game.Events16Walking&&(
                    (hit&&game.Events16LastDv>3f&&Events20NearProtester(game,3.5f))
                    ||(Mathf.Abs(game.Events16Speed)>3.5f&&!Events20OnRoad(game,game.Events16Player)&&Events20NearProtester(game,1.4f)));
                if(punched||rammed){Events20StartProtestFight(game);return true;}
                // Honk from car -> cheers!
                bool honk=(!game.Events16Walking&&Events16TapUse(game)&&(game.Events16Player-events16At).sqrMagnitude<30f*30f);
#if AMHERST_TESTS
                honk|=events20ProbeHorn;events20ProbeHorn=false;
#endif
                if(honk){Events20ProtestHonk(game);return true;}
            }
            if(events16Kind==Events20Proposal&&events16Joined&&(events16Phase==1||events16Phase==2)){
                bool honk=Events16TapUse(game);
#if AMHERST_TESTS
                honk|=events20ProbeHorn;events20ProbeHorn=false;
#endif
                if(honk){Events20ProposalHorn(game);return true;}
            }
            if(events16Kind==Events20Prophet&&events16Joined&&events16Phase==1&&!events20Crashed){
                bool warn=Events16TapUse(game);
#if AMHERST_TESTS
                warn|=events20ProbeHorn;events20ProbeHorn=false;
#endif
                if(warn){Events20ProphetWarn(game);return true;}
            }
            return false;
        }

        bool Events20NearProtester(Homecoming game,float rad){
            float r2=rad*rad;
            var me=game.Events16Player;
            for(int i=0;i<Events16FolkMax;i++){
                if(!events16Folk[i].on||events16Folk[i].down)continue;
                byte r=events16Folk[i].role;
                if(r!=Events20RoleProtester&&r!=Events20RoleCounter)continue;
                if((events16Folk[i].at-me).sqrMagnitude<r2)return true;
            }
            return false;
        }

        // ------------------------------------------------------------ spawning all 9 new kinds
        void Events20SpawnKind(Homecoming game,int kind,Vector2 at,float face){
            Events20SafeFootSpot(game,at,at,out at);
            events16At=at;events16Home=at;events16Mark=at;events16Goal=at;
            if(Now84 is Quest84 quest){quest.Begin(game,at,face);return;}
            switch(kind){
                case Events20Protest:Events20SpawnProtest(game,at,face);break;
                case Events20Dent:Events20SpawnDent(game,at,face);break;
                case Events20Influencer:Events20SpawnInfluencer(game,at,face);break;
                case Events20Turkey:Events20SpawnTurkey(game,at,face);break;
                case Events20Tow:Events20SpawnTow(game,at,face);break;
                case Events20LostStudent:Events20SpawnLostStudent(game,at,face);break;
                case Events20Cousin:Events20SpawnCousin(game,at,face);break;
                case Events20Proposal:Events20SpawnProposal(game,at,face);break;
                case Events20Prophet:Events20SpawnProphet(game,at,face);break;
                case Events20Mugger:Mugger20Spawn(game,at,face);break;
            }
        }

        void Events20SpawnProtest(Homecoming game,Vector2 center,float face){
            events20Cause=Valley.HashInt(Valley.Frame*17+events16Rep*7+3,Events20Causes.Length);
            Events20BuildProtestSigns(events20Cause);
            events20Center=center;
            // Build an 8-point safe pedestrian loop on grass/sidewalk (never walls or lanes).
            for(int w=0;w<8;w++){
                float a=w*(Mathf.PI*2f/8f);
                var want=center+new Vector2(Mathf.Cos(a)*5.5f,Mathf.Sin(a)*7.5f);
                if(!Events20SafeFootSpot(game,want,center,out events20Loop[w]))events20Loop[w]=center;
            }
            Color[] coats={
                new Color(.62f,.24f,.2f),new Color(.24f,.48f,.36f),new Color(.28f,.38f,.64f),new Color(.68f,.52f,.22f),
                new Color(.48f,.28f,.56f),new Color(.26f,.52f,.52f),new Color(.58f,.34f,.24f),new Color(.38f,.46f,.26f)
            };
            // 8 marching protesters with signs.
            for(int i=0;i<8;i++){
                int next=(i+1)%8;
                float h=WorldData.Heading(events20Loop[next]-events20Loop[i]);
                int id=Events16FolkAdd(Events20RoleProtester,events20Loop[i],h,coats[i]);
                if(id>=0){
                    events20LoopNode[id]=next;
                    events16Folk[id].goal=events20Loop[next];
                    events16Folk[id].pace=1.25f;
                }
            }
            // 1 lonely counter-protester off to the side with a better sign.
            Events20SafeFootSpot(game,center+new Vector2(-9.5f,2f),center,out var counterAt);
            events20CounterFolk=Events16FolkAdd(Events20RoleCounter,counterAt,WorldData.Heading(center-counterAt),new Color(.32f,.32f,.36f));
            // 1 man in a suit hovering at the opposite edge ready to bribe.
            Events20SafeFootSpot(game,center+new Vector2(9.5f,-3f),center,out var suitAt);
            events20SuitFolk=Events16FolkAdd(Events20RoleSuit,suitAt,WorldData.Heading(center-suitAt),new Color(.12f,.13f,.16f));
            // 2 watching police officers standing peacefully nearby.
            var copTint=new Color(.1f,.13f,.26f);
            Events20SafeFootSpot(game,center+new Vector2(8.5f,7f),center,out var copA);
            Events20SafeFootSpot(game,center+new Vector2(10.2f,6.2f),copA,out var copB);
            Events16FolkAdd(Events20RoleOfficer,copA,WorldData.Heading(center-copA),copTint);
            Events16FolkAdd(Events20RoleOfficer,copB,WorldData.Heading(center-copB),copTint);
            events16At=center;events16Mark=center;events16Goal=center;
            events16Hits=game.Events16Impacts;
            events20ChantClock=.6f;
        }

        void Events20SpawnDent(Homecoming game,Vector2 at,float face){
            Vector2 carA=at,carB=at;float roadH=face;
            if(game.RoadNear(at,out var road)){
                roadH=road.heading;
                var dir=WorldData.Direction(roadH);
                var n=new Vector2(-dir.y,dir.x);
                if(Vector2.Dot(n,at-road.point)<0)n=-n;
                var curb=road.point+n*Mathf.Max(.4f,road.width-1.15f);
                carA=curb-dir*2.4f;carB=curb+dir*2.4f;
                Events20SafeFootSpot(game,road.point+n*(road.width+1.6f)-dir*.9f,at,out var dA);
                Events20SafeFootSpot(game,road.point+n*(road.width+1.6f)+dir*.9f,at,out var dB);
                Events16FolkAdd(0,dA,WorldData.Heading(dB-dA),new Color(.58f,.24f,.22f));
                Events16FolkAdd(Events20RoleOther,dB,WorldData.Heading(dA-dB),new Color(.24f,.38f,.58f));
                events16At=events16Mark=events16Home=(dA+dB)*.5f;
            }else{
                var side=WorldData.Direction(face+Mathf.PI*.5f);
                Events20SafeFootSpot(game,at-side*.9f,at,out var dA);
                Events20SafeFootSpot(game,at+side*.9f,at,out var dB);
                Events16FolkAdd(0,dA,WorldData.Heading(dB-dA),new Color(.58f,.24f,.22f));
                Events16FolkAdd(Events20RoleOther,dB,WorldData.Heading(dA-dB),new Color(.24f,.38f,.58f));
            }
            Events20CarAdd(1,4,carA,roadH,true);
            Events20CarAdd(0,9,carB,roadH+.14f,true);
            events20ChantClock=.5f;
        }

        void Events20SpawnInfluencer(Homecoming game,Vector2 at,float face){
            Events16FolkAdd(0,at,face,new Color(.75f,.34f,.62f));
            // Place a jumpable wooden ramp on the nearest clear road stretch ~28 m ahead.
            Vector2 rampAt=at+WorldData.Direction(face)*24f;
            float rampFace=face;
            if(game.RoadNear(at,out var road)){
                var dir=WorldData.Direction(road.heading);
                if(Vector2.Dot(dir,WorldData.Direction(game.Events16Heading))<0)dir=-dir;
                rampFace=WorldData.Heading(dir);
                rampAt=road.point+dir*26f;
                if(game.RoadNear(rampAt,out var r2)){
                    var d2=WorldData.Direction(r2.heading);
                    if(Vector2.Dot(d2,dir)<0)d2=-d2;
                    rampAt=game.TownData.LanePoint(r2.id,r2.point,d2);
                    rampFace=WorldData.Heading(d2);
                }
            }
            Events20PlaceRamp(game,rampAt,rampFace);
            events16Goal=rampAt;
            events20ChantClock=.8f;
        }

        void Events20SpawnTurkey(Homecoming game,Vector2 at,float face){
            var dir=WorldData.Direction(face);
            Events20SafeFootSpot(game,at,at,out var clerkAt);
            Events20SafeFootSpot(game,at+dir*7f,at,out var thiefAt);
            int clerk=Events16FolkAdd(0,clerkAt,face,new Color(.22f,.48f,.28f));
            int thief=Events16FolkAdd(1,thiefAt,face,new Color(.56f,.26f,.18f));
            if(thief>=0){
                events16Folk[thief].pace=3.4f;
                events16Folk[thief].goal=thiefAt+dir*45f;
            }
            if(clerk>=0){
                events16Folk[clerk].pace=2.9f;
                events16Folk[clerk].goal=thiefAt;
            }
            events16At=clerkAt;events16Mark=clerkAt;events16Home=clerkAt;
            events20ChantClock=.6f;
        }

        void Events20SpawnTow(Homecoming game,Vector2 at,float face){
            Vector2 truckAt=at,carAt=at;float roadH=face;
            if(game.RoadNear(at,out var road)){
                roadH=road.heading;
                var dir=WorldData.Direction(roadH);
                var n=new Vector2(-dir.y,dir.x);
                if(Vector2.Dot(n,at-road.point)<0)n=-n;
                var curb=road.point+n*Mathf.Max(.4f,road.width-1.15f);
                truckAt=curb+dir*2.8f;
                carAt=curb-dir*2.5f;
                Events20SafeFootSpot(game,road.point+n*(road.width+1.6f)+dir*1.1f,at,out var drvAt);
                Events20SafeFootSpot(game,road.point+n*(road.width+1.6f)-dir*1.1f,at,out var ownAt);
                Events16FolkAdd(0,drvAt,WorldData.Heading(ownAt-drvAt),new Color(.68f,.54f,.14f));
                Events16FolkAdd(Events20RoleOther,ownAt,WorldData.Heading(drvAt-ownAt),new Color(.26f,.42f,.62f));
                events16At=events16Mark=events16Home=ownAt;
            }else{
                var side=WorldData.Direction(face+Mathf.PI*.5f);
                Events20SafeFootSpot(game,at-side,at,out var drvAt);
                Events20SafeFootSpot(game,at+side,at,out var ownAt);
                Events16FolkAdd(0,drvAt,face,new Color(.68f,.54f,.14f));
                Events16FolkAdd(Events20RoleOther,ownAt,face,new Color(.26f,.42f,.62f));
            }
            Events20CarAdd(3,5,truckAt,roadH,true);
            Events20CarAdd(1,2,carAt,roadH+.06f,true);
            events20ChantClock=.6f;
        }

        void Events20SpawnLostStudent(Homecoming game,Vector2 at,float face){
            Events16FolkAdd(0,at,face,new Color(.34f,.42f,.68f));
            // Pick 3 distinct house/stop spots 70..220 m away: 2 wrong guesses + 1 real home.
            var baseA=Events16FindAddress(game,at);
            var dir0=WorldData.Direction(face);
            var side=new Vector2(-dir0.y,dir0.x);
            events20Stops[0]=baseA;
            events20Stops[1]=Events16FindAddress(game,at+side*110f);
            if((events20Stops[1]-events20Stops[0]).sqrMagnitude<35f*35f)events20Stops[1]=at+side*95f;
            events20Stops[2]=Events16FindAddress(game,at-side*110f+dir0*70f);
            if((events20Stops[2]-events20Stops[1]).sqrMagnitude<35f*35f)events20Stops[2]=at-side*90f+dir0*85f;
            events16Goal=events20Stops[0];
        }

        void Events20SpawnCousin(Homecoming game,Vector2 at,float face){
            int c=Events16FolkAdd(Events20RoleOther,at,face,new Color(.52f,.38f,.24f));
            if(c>=0){events16Folk[c].pace=1.4f;events16Folk[c].goal=game.Events16Player;}
            events20ChantClock=.7f;
        }

        void Events20SpawnProposal(Homecoming game,Vector2 at,float face){
            var side=WorldData.Direction(face+Mathf.PI*.5f);
            Events20SafeFootSpot(game,at-side*.9f,at,out var propAt);
            Events20SafeFootSpot(game,at+side*.9f,at,out var partAt);
            Events16FolkAdd(Events20RoleProposer,propAt,WorldData.Heading(partAt-propAt),new Color(.18f,.22f,.34f));
            Events16FolkAdd(Events20RolePartner,partAt,WorldData.Heading(propAt-partAt),new Color(.68f,.32f,.42f));
            events16At=events16Mark=events16Home=(propAt+partAt)*.5f;
            events20ChantClock=.8f;
        }

        void Events20SpawnProphet(Homecoming game,Vector2 at,float face){
            Events16FolkAdd(0,at,face,new Color(.38f,.22f,.48f));
            Vector2 crashAt=at+WorldData.Direction(face)*10f;
            float roadH=face;
            if(game.RoadNear(at,out var road)){
                crashAt=road.point;
                roadH=road.heading;
            }
            events20CrashAt=crashAt;
            var dir=WorldData.Direction(roadH);
            Events20CarAdd(0,1,crashAt-dir*36f,roadH,false);
            Events20CarAdd(2,6,crashAt+dir*36f,roadH+Mathf.PI,false);
            events20Cars[0].goal=crashAt-dir*2.3f;
            events20Cars[1].goal=crashAt+dir*2.3f;
            events20Cars[0].speed=0;events20Cars[1].speed=0;
            events20ChantClock=.6f;
        }

        // ------------------------------------------------------------ joining, help, alt, answers
        void Events20JoinKind(Homecoming game){
            if(events16Kind>=Quest84First){events16Joined=false;Now84?.Use(game);return;}      // Use decides who takes part
            switch(events16Kind){
                case Events20Protest:
                    if(!game.Events16Walking){Events20ProtestHonk(game);events16Joined=false;return;}
                    if(Events20NearSuit(game)){Events20ProtestBribe(game);return;}
                    // Join the protest and carry a sign!
                    events20PlayerSign=true;events20MarchClock=0;events20MarchSec=12;events16Phase=1;
                    events16GoalLine="March with the sign  12 s";
                    Events16Say("Protester","Hell yeah! Grab a sign and stay loud!",3f);
                    break;
                case Events20Dent:
                    events20Asking=true;events16Phase=1;
                    events16AskQ="Who caused the bumper dent?";
                    events16Ask0="Blame the hatchback";
                    events16Ask1="Blame the sedan";
                    events16Ask2="It's a tiny scratch—both chill";
                    events16GoalLine=Events16AnswerPrompt;
                    Events16Say("Driver A","Well?! Tell this maniac who's paying!",3.2f);
                    break;
                case Events20Influencer:
                    if(game.Events16Walking){Events16Say("Influencer","Hop in your car first, bro, I'm live!",2.6f);events16Joined=false;return;}
                    events16Phase=1;events16Play=0;events20AirClock=0;
                    events16Hits=game.Events16Impacts;
                    events16Mark=events20RampAt;events16Goal=events20RampAt;
                    events16GoalLine="Hit the jump ramp";
                    Events16Say("Influencer","Rolling! Hit that ramp and catch some air!",3f);
                    break;
                case Events20Turkey:
                    events16Phase=1;
                    events16GoalLine="Catch the turkey thief";
                    Events16Say("Clerk","Trip him! That's our last organic bird!",2.8f);
                    break;
                case Events20Tow:
                    Events16Say("Owner","You read the plate right! Hero—take thirty!",3f);
                    Events20BubbleSay(0,"Aw hell... dispatch screwed me again!",2.8f);
                    Events16Finish(game,Prize.Complete,8,"tow saved");
                    break;
                case Events20LostStudent:
                    if(game.Events16Walking){Events16Say("Student","My legs are decorative right now. Get a car.",2.6f);events16Joined=false;return;}
                    Events16BoardFolk(0);
                    events16Phase=1;events20SubStep=0;
                    events16Goal=events20Stops[0];events16Mark=events16Goal;
                    events16Limit=Events16RideLimit(game.Events16Player,events16Goal,95f)+40f;
                    events16GoalLine="Drive to guess 1";
                    Events16Say("Student","Uh, try that street? Big tree out front, maybe?",3f);
                    break;
                case Events20Cousin:
                    events20Asking=true;events16Phase=1;
                    events16AskQ="You borrowed $50 at Aunt Linda's, Donny!";
                    events16Ask0="Pay him $35 to shut up";
                    events16Ask1="Flip it: 'You owe ME $20!'";
                    events16Ask2="I'm not Donny, get glasses";
                    events16GoalLine=Events16AnswerPrompt;
                    Events16Say("Cousin","Don't squint at me, Donny! Pay up!",3.2f);
                    break;
                case Events20Proposal:
                    events16Phase=1;events20Timer=0;
                    events16GoalLine="Wait for the kneel";
                    Events16Say("Proposer","Awesome—wait till I kneel, then hit that horn!",3f);
                    break;
                case Events20Prophet:
                    events16Phase=1;events20Timer=0;
                    if(game.StreetCash>=20&&Events16Pay(game,-20,"Bet")){
                        events16Stake=20;
                        Events16Say("Prophet","Twenty down! Watch the road—five seconds!",3f);
                    }else{
                        events16Stake=0;
                        Events16Say("Prophet","Broke as their brakes! Watch for free, then!",3f);
                    }
                    events16GoalLine="Watch the crash (or {Use} warn)";
                    Events20LaunchProphetCars();
                    break;
            }
        }

        void Events20HelpKind(Homecoming game){
            if(Now84 is Quest84 quest){quest.Use(game);return;}
            if(events16Kind==Events20Turkey&&events16Phase==2)Events20ReturnTurkey(game);
            else if(events16Kind==Events20Protest&&Events20NearSuit(game)&&!events20Fought)Events20ProtestBribe(game);
        }

        void Events20AltKind(Homecoming game){
            if(Now84 is Quest84 quest){quest.Alt(game);return;}
            switch(events16Kind){
                case Events20Protest:
                    if(events20Fought)return;
                    if(events20PlayerSign){
                        events20PlayerSign=false;
                        Events16Say("Protester","Quitting already? Weak lungs, pal.",2.4f);
                        Events16Finish(game,0,-2,"protest quit");
                        return;
                    }
                    if(Events20NearSuit(game)){
                        Events16Say("Suit","Fine, waste your afternoon with the clowns.",2.6f);
                        Events16Finish(game,0,4,"refused bribe");
                        return;
                    }
                    // Heckle the protesters!
                    Events20BubbleSay(0,"BOO! PAID PLANT!",2.6f);
                    if(events20CounterFolk>=0)Events20BubbleSay(events20CounterFolk,"Best heckle all week!",2.6f);
                    Events16Say("Counter-protester","Best heckle all week! Coffee's on me—ten bucks.",3f);
                    Events16Finish(game,Prize.Heckle,-5,"heckled");
                    break;
                case Events20Dent:
                    if(events16Folk[1].on)events16Folk[1].down=true;
                    Events20BubbleSay(0,"THIS IS YOUR FAULT, INSTIGATOR!",2.6f);
                    Events16Say("Driver A","He dropped twenty-five bucks! Happy now, psycho?!",3f);
                    Events16Finish(game,Prize.Brawl,-6,"dent brawl");
                    break;
                case Events20Influencer:
                    Events16Say("Influencer","Bro, you just wrecked a live sponsor read! Dick!",3f);
                    Events16Finish(game,0,4,"ruined stream");
                    break;
                case Events20Turkey:
                    if(events16Phase==2){
                        game.Events20Heal(25f);
                        Events16Say("Clerk","You're keeping my turkey?! You're both banned!",3f);
                        Events16Finish(game,Prize.Keep,-8,"kept turkey");
                    }else{
                        Events20BubbleSay(1,"BLESS YOU, STRANGER!",2.4f);
                        Events16Say("Clerk","You told him to take the alley?! Unbelievable!",3f);
                        Events16Finish(game,Prize.HelpThief,-6,"helped turkey thief");
                    }
                    break;
                case Events20Tow:
                    Events20BubbleSay(1,"MY GROCERIES ARE IN THE TRUNK!",2.8f);
                    Events16Say("Tow Driver","Smart kid. Here's twenty-five for the assist.",3f);
                    Events16Finish(game,Prize.SideWithTow,-8,"sided with tow");
                    break;
                case Events20LostStudent:
                    if(events16Joined){
                        Events16Say("Student","Kicking me out?! Fine, I'll sleep in a bush!",2.8f);
                        Events16Finish(game,Prize.Kick,-4,"student kicked");
                    }else{
                        Events16Say("Student","Walk north till it smells like ramen? Genius.",2.8f);
                        Events16Finish(game,0,2,"student bus");
                    }
                    break;
                case Events20Cousin:
                    Events16Say("Cousin","Too big for family now?! Wait till Thanksgiving!",2.8f);
                    Events16Finish(game,0,-2,"brushed cousin");
                    break;
                case Events20Proposal:
                    Events20BubbleSay(1,"Excuse me?! Who invited this jerk?!",2.6f);
                    Events16Say("Proposer","Mind your damn business, man! You ruined it!",3f);
                    Events16Finish(game,0,-8,"ruined proposal");
                    break;
                case Events20Prophet:
                    if(game.StreetCash>=10)Events16Pay(game,-10,"Tip");
                    events16Joined=true;events16Phase=2;events20Timer=0;
                    events16GoalLine="Witness the prophecy";
                    Events16Say("Prophet","Wise soul. Stand back and behold the crunch!",3f);
                    Events20LaunchProphetCars();
                    break;
            }
        }

        internal void Events20Answer(Homecoming game,int pick){
            if(!events20Asking||events16Kind>=Quest84First&&(pick<0||pick>2||pick==2&&string.IsNullOrEmpty(events16Ask2)))return;
            events20Asking=false;
            events16AskQ="";events16Ask0=events16Ask1=events16Ask2="";
            if(Now84 is Quest84 quest){quest.Answer(game,pick);return;}
            if(events16Kind==Events20Dent){
                if(pick==0){
                    Events16Say("Driver B","Finally, someone with eyes! Here's twenty.",2.8f);
                    Events16Finish(game,Prize.Blame,2,"dent blame a");
                }else if(pick==1){
                    Events16Say("Driver A","Thank you! Take twenty, buy a dashcam.",2.8f);
                    Events16Finish(game,Prize.Blame,2,"dent blame b");
                }else{
                    Events16Say("Driver A","Damn... yeah, it'll buff out. Split fifteen?",2.8f);
                    Events16Finish(game,Prize.Complete,8,"dent calm");
                }
            }else if(events16Kind==Events20Cousin){
                if(pick==0){
                    if(!Events16Pay(game,-35,"Loan")){
                        Events16Say("Cousin","Not even thirty-five on you? Classic Donny.",2.8f);
                        Events16Finish(game,0,1,"cousin broke");
                        return;
                    }
                    Events16Say("Cousin","Knew you were solid, Don! Tell Aunt Barb hi!",3f);
                    Events16Finish(game,0,10,"paid cousin");
                }else if(pick==1){
                    Events16Say("Cousin","Wait, the pontoon boat? My bad, Donny. Here's $20.",3f);
                    Events16Finish(game,Prize.Complete,-4,"hustled cousin");
                }else{
                    Events16Say("Cousin","...Huh. Donny's uglier. My bad, forget this.",2.8f);
                    Events16Finish(game,0,4,"not donny");
                }
            }
        }

        // ------------------------------------------------------------ protest special actions
        void Events20ProtestHonk(Homecoming game){
            game.Events20PlayHorn();
            events20Honks++;
            Events20BubbleSay(0,"YEAH! HONK IT!",2.6f);
            Events20BubbleSay(2,"ONE OF US! ONE OF US!",2.6f);
            if(!events20Honked){
                events20Honked=true;
                Events16AddRep(5);
                Events16Say("Protester","Hell yeah! Thanks for the honk, driver!",2.8f);
            }else{
                Events16Say("Protester","Alright, you've got our vote! Drive safe!",2.6f);
                Events16Finish(game,0,2,"protest honk");
            }
        }

        void Events20ProtestBribe(Homecoming game){
            Events16Say("Suit","Pleasure doing business. Watch 'em bolt—sixty bucks.",3.2f);
            Events20BubbleSay(0,"WAIT—FREE PIZZA ON MAIN STREET?!",2.4f);
            if(events20CounterFolk>=0)Events20BubbleSay(events20CounterFolk,"...Seriously?",2.6f);
            Events16Finish(game,Prize.Complete,-10,"protest bribe");
        }

        void Events20StartProtestFight(Homecoming game){
            events20Fought=true;events16Joined=true;events20PlayerSign=false;events20EndClock=3.2f;
            events16GoalLine="Everybody regrets this";
            // Two protesters go down, the rest panic and scatter; watching cops call in stars!
            for(int i=0;i<Events16FolkMax;i++){
                if(!events16Folk[i].on)continue;
                if(i==0||i==1){events16Folk[i].down=true;events16Folk[i].pace=0;}
                else if(events16Folk[i].role==Events20RoleOfficer){
                    events16Folk[i].goal=game.Events16Player;events16Folk[i].pace=4.2f;
                }else{
                    var away=events16Folk[i].at-game.Events16Player;
                    if(away.sqrMagnitude<1f)away=WorldData.Direction(i*.9f);
                    events16Folk[i].goal=events16Folk[i].at+away.normalized*45f;
                    events16Folk[i].pace=4.4f;
                }
            }
            Events20BubbleSay(2,"WHO BRINGS FISTS TO A POTHOLE RALLY?!",3f);
            Events20BubbleSay(10,"Break it up! Calling backup!",3f);
            Events16Say("Officer","Hey! Violence on the Common! Units en route!",3.2f);
            game.Events20CallPolice(2);
            Events16AddRep(-12);
        }

        // ------------------------------------------------------------ per-frame ticks
        void Events20LiveTick(Homecoming game,float dt){
            Events20TickBubbles(dt);
            for(int i=0;i<Events20CarMax;i++){
                if(!events20Cars[i].on||events20Cars[i].parked||events20Cars[i].speed<=.05f)continue;
                var to=events20Cars[i].goal-events20Cars[i].at;
                float left=to.magnitude;
                float step=Mathf.Min(left,events20Cars[i].speed*dt);
                if(left>.05f){
                    ref var car=ref events20Cars[i];
                    var f=WorldData.Direction(car.face);
                    car.steer79.Lane79(ref car.at,ref f,car.at+to/left*step,to/left,step,car.type,dt,game);
                    car.face=WorldData.Heading(f);car.travel=car.steer79.travel79;
                }else events20Cars[i].speed=0;
            }
        }

        void Events20KindTick(Homecoming game,float dt){
            if(events16Kind>=Quest84First){Tick84(game,dt);return;}
            switch(events16Kind){
                case Events20Protest:Events20TickProtest(game,dt);break;
                case Events20Dent:Events20TickDent(game,dt);break;
                case Events20Influencer:Events20TickInfluencer(game,dt);break;
                case Events20Turkey:Events20TickTurkey(game,dt);break;
                case Events20Tow:Events20TickTow(game,dt);break;
                case Events20LostStudent:Events20TickLostStudent(game,dt);break;
                case Events20Cousin:Events20TickCousin(game,dt);break;
                case Events20Proposal:Events20TickProposal(game,dt);break;
                case Events20Prophet:Events20TickProphet(game,dt);break;
                case Events20Mugger:Mugger20Tick(game,dt);break;
            }
        }

        void Events20TickProtest(Homecoming game,float dt){
            if(events20Fought){
                events20EndClock-=dt;
                if(events20EndClock<=0)Events16Clear("protest fight");
                return;
            }
            // Keep the 8 protesters marching smoothly round the loop.
            for(int i=0;i<8;i++){
                if(!events16Folk[i].on||events16Folk[i].down)continue;
                int node=events20LoopNode[i];
                if((events16Folk[i].at-events20Loop[node]).sqrMagnitude<1.2f*1.2f){
                    node=(node+1)%8;
                    events20LoopNode[i]=node;
                    events16Folk[i].goal=events20Loop[node];
                }
            }
            // Chants over heads, in turns (plus occasional counter-protester quip).
            events20ChantClock-=dt;
            if(events20ChantClock<=0){
                events20ChantClock=2.8f;
                var cause=Events20Causes[events20Cause];
                int turn=events20ChantTurn++;
                if(turn%5==4&&events20CounterFolk>=0&&events16Folk[events20CounterFolk].on){
                    Events20BubbleSay(events20CounterFolk,cause.counterQuip,2.6f);
                }else{
                    int speaker=turn%8;
                    string chant=cause.chants[turn%cause.chants.Length];
                    Events20BubbleSay(speaker,chant,2.5f);
                }
            }
            // Suit calls out his pitch once if the player walks close.
            if(events20SuitFolk>=0&&events20SubStep==0&&!events20PlayerSign&&Events20NearSuit(game)){
                events20SubStep=1;
                var cause=Events20Causes[events20Cause];
                Events16Say("Suit",cause.suitPitch,3.6f);
            }
            // Player marching with a sign.
            if(events20PlayerSign){
                if(!game.Events16Walking){
                    events20PlayerSign=false;
                    Events16Say("Protester","Got back in the car? Fair enough, thanks!",2.6f);
                    Events16Finish(game,0,3,"protest car");
                    return;
                }
                if((game.Events16Player-events20Center).sqrMagnitude<18f*18f){
                    events20MarchClock+=dt;
                    int left=Mathf.CeilToInt(Mathf.Max(0,12f-events20MarchClock));
                    if(left!=events20MarchSec){
                        events20MarchSec=left;
                        events16GoalLine="March with the sign  "+left+" s";
                    }
                    if(events20MarchClock>=12f){
                        events20PlayerSign=false;
                        Events16Say("Protester","You've got lungs, pal! Best marcher out here.",3f);
                        Events16Finish(game,0,12,"protest march");
                    }
                }else{
                    if(events20MarchSec!=-2){events20MarchSec=-2;events16GoalLine="Stay near the march!";}
                    if(events16Play>60f){Events20FailKind(game,"protest left");return;}
                }
            }
        }

        static readonly string[] Events20DentYells={
            "YOU BACKED RIGHT INTO ME!","IT'S A LEASE, KEVIN!","THAT DENT WAS ALREADY THERE!","I HAVE DASHCAM, YOU PSYCHOPATH!"
        };
        void Events20TickDent(Homecoming game,float dt){
            if(events20Asking&&((game.Events16Player-events16At).sqrMagnitude>30f*30f||events16Play>25f)){
                Events16Say("Driver A","Forget it! You're as useless as this guy's blinker!",2.8f);
                Events16Clear("no answer");
                return;
            }
            events20ChantClock-=dt;
            if(events20ChantClock<=0&&!events20Asking){
                events20ChantClock=2.9f;
                int who=events20ChantTurn&1;
                Events20BubbleSay(who,Events20DentYells[events20ChantTurn%Events20DentYells.Length],2.5f,Face315Partner:true);
                events20ChantTurn++;
            }
        }

        void Events20TickInfluencer(Homecoming game,float dt){
            if(!events16Joined){
                events20ChantClock-=dt;
                if(events20ChantClock<=0){
                    events20ChantClock=3.6f;
                    Events20BubbleSay(0,"CHAT, WE NEED A STUNT DRIVER!",2.6f);
                }
                return;
            }
            if(game.Events16Impacts!=events16Hits&&game.Events16LastDv>6.5f){
                Events16Say("Influencer","Bro, you totaled the shot! Clip's cooked!",2.8f);
                Events16Finish(game,0,-2,"influencer crash");
                return;
            }
            bool nearRamp=(game.Events16Player-events20RampAt).sqrMagnitude<36f*36f;
            bool air=nearRamp&&game.Events20Airborne();
            bool fastOver=!game.Events16Walking&&(game.Events16Player-events20RampAt).sqrMagnitude<6.5f*6.5f&&Mathf.Abs(game.Events16Speed)>18f;
            if(air||fastOver)events20AirClock+=dt;
            else events20AirClock=Mathf.Max(0,events20AirClock-dt*2f);
#if AMHERST_TESTS
            if(events20ProbeAir){events20ProbeAir=false;events20AirClock=.22f;}
#endif
            if(events20AirClock>=.22f){
                Events16Say("Influencer","OH! CONTENT! GOING VIRAL! Here's forty-five!",3.2f);
                Events16Finish(game,Prize.Complete,7,"influencer jump");
                return;
            }
            if(events16Play>55f)Events20FailKind(game,"influencer late");
        }

        void Events20TickTurkey(Homecoming game,float dt){
            int clerk=Events16FindFolk(0);
            int thief=Events16FindFolk(1);
            if(thief<0)return;
            events20ChantClock-=dt;
            if(events20ChantClock<=0&&events16Phase<2){
                events20ChantClock=3.1f;
                if((events20ChantTurn++&1)==0)Events20BubbleSay(clerk,"DROP THE BUTTERBALL, ASSHOLE!",2.5f,Face315Partner:true);
                else Events20BubbleSay(thief,"THANKSGIVING IS A HUMAN RIGHT!",2.5f,Face315Partner:true);
            }
            if(events16Phase>=2){
                events16Mark=events16Goal;
                if(events16Play>65f)Events20FailKind(game,"turkey late");
                return;
            }
            var away=events16Folk[thief].at-game.Events16Player;
            if(away.sqrMagnitude<1f)away=WorldData.Direction(events16Folk[thief].face);
            events16Folk[thief].goal=events16Folk[thief].at+away.normalized*18f;
            events16Folk[thief].pace=events16Joined?3.9f:3.1f;
            if(clerk>=0){events16Folk[clerk].goal=events16Folk[thief].at;events16Folk[clerk].pace=2.8f;}
            events16At=events16Folk[thief].at;events16Mark=events16Folk[thief].at;
            if(!events16Joined)return;
            float reach=game.Events16Walking?3.2f:4.6f;
            if((game.Events16Player-events16Folk[thief].at).sqrMagnitude<reach*reach&&(game.Events16Walking||Mathf.Abs(game.Events16Speed)<6f)){
                events16Folk[thief].pace=0;events16Folk[thief].down=true;
                if(clerk>=0)events16Folk[clerk].pace=0;
                events16Phase=2;
                events16Goal=clerk>=0?events16Folk[clerk].at:events16Home;
                events16Mark=events16Goal;
                events16GoalLine="Return the frozen turkey";
                Events16Say("Thief","Ow! Cold! My shins! Take the bird!",2.6f);
            }
            if(events16Play>65f)Events20FailKind(game,"turkey gone");
        }

        void Events20ReturnTurkey(Homecoming game){
            int clerk=Events16FindFolk(0);
            var at=clerk>=0?events16Folk[clerk].at:events16Home;
            if((game.Events16Player-at).sqrMagnitude>6f*6f){Events16Say("Clerk","Over here with the bird!",2f);return;}
            Events16Say("Clerk","Hero! You saved the whole poultry aisle! Thirty bucks!",3f);
            Events16Finish(game,Prize.Complete,8,"turkey returned");
        }

        static readonly string[] Events20TowYells={
            "THAT'S NOT EVEN MY PLATE!","Hook's on, pal, sixty bucks to drop it!","I PAID THE METER!","Tell it to the impound yard!"
        };
        void Events20TickTow(Homecoming game,float dt){
            events20ChantClock-=dt;
            if(events20ChantClock<=0){
                events20ChantClock=3.0f;
                int who=(events20ChantTurn&1)==0?1:0;
                Events20BubbleSay(who,Events20TowYells[events20ChantTurn%Events20TowYells.Length],2.6f,Face315Partner:true);
                events20ChantTurn++;
            }
        }

        void Events20TickLostStudent(Homecoming game,float dt){
            if(!events16Joined||events16Phase<1)return;
            events16Mark=events16Goal;
            if(!game.Events16Walking&&(game.Events16Player-events16Goal).sqrMagnitude<13f*13f&&Mathf.Abs(game.Events16Speed)<4f){
                events20SubStep++;
                if(events20SubStep==1){
                    events16Goal=events20Stops[1];events16Mark=events16Goal;
                    events16GoalLine="Drive to guess 2";
                    Events16Say("Student","Wait, no, they have a scary dog. Try the next street!",3.2f);
                }else if(events20SubStep==2){
                    events16Goal=events20Stops[2];events16Mark=events16Goal;
                    events16GoalLine="Drive to real house";
                    Events16Say("Student","Nope! That's my ex's landlord! Floor it, one more!",3.2f);
                }else{
                    Events16Say("Student","YES! The crooked mailbox! Legend—take forty bucks!",3.2f);
                    Events16Finish(game,Prize.Complete,9,"lost student");
                    return;
                }
            }
            if(events16Play>events16Limit)Events20FailKind(game,"student lost late");
        }

        void Events20TickCousin(Homecoming game,float dt){
            int c=Events16FindFolk(Events20RoleOther);
            if(c<0)return;
            if(events20Asking&&((game.Events16Player-events16Folk[c].at).sqrMagnitude>30f*30f||events16Play>25f)){
                Events16Say("Cousin","Silent treatment, Donny?! Fine, I'm telling Aunt Linda!",2.8f);
                Events16Clear("no answer");
                return;
            }
            var to=game.Events16Player-events16Folk[c].at;
            if(to.sqrMagnitude>3.4f*3.4f&&to.sqrMagnitude<24f*24f&&!events20Asking){
                events16Folk[c].goal=game.Events16Player;
                events16Folk[c].pace=1.5f;
            }else events16Folk[c].pace=0;
            events16At=events16Folk[c].at;events16Mark=events16At;
            events20ChantClock-=dt;
            if(events20ChantClock<=0&&!events20Asking){
                events20ChantClock=3.6f;
                Events20BubbleSay(c,"YO! DONNY! DON'T IGNORE ME!",2.5f,Face315Partner:true);
            }
        }

        void Events20TickProposal(Homecoming game,float dt){
            if(!events16Joined){
                events20ChantClock-=dt;
                if(events20ChantClock<=0){
                    events20ChantClock=3.5f;
                    Events20BubbleSay(0,"Psst! Need a horn cue, buddy!",2.6f);
                }
                return;
            }
            events20Timer+=dt;
            if(events16Phase==1){
                if(events20SubStep==0&&events20Timer>=1.5f){
                    events20SubStep=1;
                    Events20BubbleSay(0,"Ever since you towed me out of that ditch...",2.8f,Face315Partner:true);
                }
                if(events20Timer>=4.5f){
                    events16Phase=2;events20Timer=0;
                    events16GoalLine="HONK NOW! ({Use})";
                    Events20BubbleSay(0,"Will you marry me?!",3.5f,Face315Partner:true);
                    Events16Say("Proposer","NOW! HIT THE HORN!",2.4f);
                }
            }else if(events16Phase==2&&events20Timer>=5.0f){
                Events16Say("Partner","I mean yes, obviously, even without the weird car.",3f);
                Events16Finish(game,0,2,"proposal missed");
            }
        }

        void Events20ProposalHorn(Homecoming game){
            if(!game.Events16Walking)game.Events20PlayHorn();
            if(events16Phase==1){
                Events20BubbleSay(1,"WHAT THE HELL WAS THAT?!",2.6f);
                Events16Say("Proposer","DUDE! Too early! You ruined the whole buildup!",3f);
                Events16Finish(game,0,-5,"proposal early");
            }else if(events16Phase==2){
                Events20BubbleSay(1,"OH MY GOD, YES!!",3f,Face315Partner:true);
                Events16Say("Proposer","PERFECT! She said yes! Take fifty bucks, legend!",3.2f);
                Events16Finish(game,Prize.Complete,10,"proposal hit");
            }
        }

        void Events20LaunchProphetCars(){
            if(events20Cars[0].on)events20Cars[0].speed=11f;
            if(events20Cars[1].on)events20Cars[1].speed=11f;
        }

        void Events20ProphetWarn(Homecoming game){
            if(events20Crashed||events20Prevented)return;
            if(!game.Events16Walking)game.Events20PlayHorn();
            events20Prevented=true;
            for(int i=0;i<2;i++)if(events20Cars[i].on){events20Cars[i].speed=0;events20Cars[i].braking=true;events20Cars[i].parked=true;}
            Events20BubbleSay(0,"IMPOSSIBLE! YOU BROKE THE TIMELINE!",3f);
            Events16Say("Prophet",events16Stake>0?"You stopped the crash?! Take forty bucks, time-witch!":"You stopped the crash?! No bet, no cash—still, respect, time-witch.",3.2f);
            Events16Finish(game,events16Stake>0?Prize.Complete:Prize.None,10,"prophet prevented");
        }

        void Events20TickProphet(Homecoming game,float dt){
            if(!events16Joined){
                events20ChantClock-=dt;
                if(events20ChantClock<=0){
                    events20ChantClock=3.4f;
                    Events20BubbleSay(0,"THE METAL BEASTS SHALL KISS!",2.6f);
                }
                return;
            }
            if(events20Prevented)return;
            events20Timer+=dt;
            if(!events20Crashed){
                // Cars collide when within 5.5 m of each other (or after 3.8 s).
                float sep=(events20Cars[0].at-events20Cars[1].at).magnitude;
                if(events20SubStep==0&&events20Timer>=1.2f){events20SubStep=1;Events20BubbleSay(0,"THREE... TWO... ONE...",2.2f);}
                if(sep<=5.5f||events20Timer>=3.8f){
                    events20Crashed=true;events20EndClock=2.4f;
                    events20Cars[0].speed=0;events20Cars[0].parked=true;
                    events20Cars[1].speed=0;events20Cars[1].parked=true;
                    game.Events20CrashSound(events20CrashAt);
                    Events20BubbleSay(0,"BEHOLD! THE TRAFFIC ORACLE NEVER MISSES!",3f);
                    if(events16Phase==1){
                        Events16Say("Prophet",events16Stake>0?"HAHA! Told you! Thanks for the twenty, skeptic!":"HAHA! Told you! Good thing you had no twenty to lose!",4.2f);
                    }else{
                        Events16Say("Prophet","Next Tuesday: a wagon hits a mailbox. Remember me.",4.2f);
                    }
                }
            }else{
                events20EndClock-=dt;
                if(events20EndClock<=0){
                    Events16Finish(game,0,events16Phase==2?8:4,events16Phase==2?"prophet watched":"prophet lost bet");
                }
            }
        }

        // ------------------------------------------------------------ fail & ignored short endings
        void Events20FailKind(Homecoming game,string why){
            Now84?.Failed(game,why);
            switch(events16Kind){
                case Events20Protest:Events16Say("Protester","Walked off the line? Fine, we'll chant louder.",2.8f);break;
                case Events20Dent:Events16Say("Driver A","Forget it! Talk to my cousin's lawyer!",2.8f);break;
                case Events20Influencer:Events16Say("Influencer","Too slow, stream's dead. Unsubscribing from you.",2.8f);break;
                case Events20Turkey:Events16Say("Clerk","He's gone. Turkey's probably thawed anyway.",2.8f);break;
                case Events20Tow:Events16Say("Owner","Wait! My cat's carrier is in the back seat!",2.8f);break;
                case Events20LostStudent:Events16Say("Student","Too long. Dropping me here is fine, whatever.",2.8f);break;
                case Events20Cousin:Events16Say("Cousin","Yeah, run, Donny! Everybody knows about the mower!",2.8f);break;
                case Events20Proposal:Events16Say("Proposer","Going acoustic then. Thanks for nothing.",2.8f);break;
                case Events20Prophet:Events16Say("Prophet","Walk away, mortal! You cannot outrun destiny!",2.8f);break;
            }
            Events16AddRep(events16Joined?-2:0);
            Events16Clear(why);
        }

        void Events20Ignored(Homecoming game){
            if(events16Kind<Events16KindCount)return;
            Now84?.Ignored(game);
            switch(events16Kind){
                case Events20Protest:Events16Say("Protester","Alright, same time Tuesday! Bring snacks!",2.8f);break;
                case Events20Dent:Events16Say("Driver B","Forget it! I'm calling insurance—and my mom!",2.8f);break;
                case Events20Influencer:Events16Say("Influencer","Chat says this town is dead anyway. Peace.",2.8f);break;
                case Events20Turkey:Events16Say("Clerk","Forget it... it's probably thawed by now anyway.",2.8f);break;
                case Events20Tow:Events16Say("Owner","Hey! Stop! My groceries are in that trunk!",2.8f);break;
                case Events20LostStudent:Events16Say("Student","Guess I live on this bench now. Cool.",2.8f);break;
                case Events20Cousin:Events16Say("Cousin","Keep walking, Donny! Wait till Mom hears!",2.8f);break;
                case Events20Proposal:Events16Say("Proposer","No horn then. Going acoustic—wish me luck!",2.8f);break;
                case Events20Prophet:
                    if(!events20Crashed){game.Events20CrashSound(events20CrashAt);events20Crashed=true;}
                    Events16Say("Prophet","CRUNCH! TOLD YOU SO, UNBELIEVER!",2.8f);
                    break;
            }
        }

#if AMHERST_TESTS
        // ------------------------------------------------------------ probe helpers
        internal void Events20ProbeSetHorn(){events20ProbeHorn=true;}
        internal void Events20ProbeSetFight(){events20ProbeFight=true;}
        internal void Events20ProbeSetAir(){events20ProbeAir=true;}
        internal void Events20ProbeSetChoice(int pick){events20ProbeChoice=pick;}
        internal void Events20ProbeAdvanceMarch(float sec){events20MarchClock+=sec;}
        internal void Events20ProbeAdvanceTimer(float sec){events20Timer+=sec;}
        internal void Events20ProbeAdvanceAge(float sec){events16Age+=sec;}
        internal void Events20ProbeAdvancePlay(float sec){events16Play+=sec;}
        internal Vector2 Events20SuitAt=>events20SuitFolk>=0&&events16Folk[events20SuitFolk].on?events16Folk[events20SuitFolk].at:events16At;
        internal bool Events20HasRamp=>events20RampGo!=null;
        internal int Events20FolkCountNow{
            get{int n=0;for(int i=0;i<Events16FolkMax;i++)if(events16Folk[i].on)n++;return n;}
        }
#endif
    }
}
