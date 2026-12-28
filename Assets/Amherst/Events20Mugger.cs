using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;
using Object=UnityEngine.Object;

// Rare easter-egg encounter: a hooded mugger sprints up from behind with a folding knife
// and says "Wallet and phone." Comply to keep the phone (he roasts it and hands it back)
// with 60 s to chase your cash back; refuse or fight to knock him out in self-defence
// and claim his folding knife once (or $12 cash on repeat encounters).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void Mugger20Tell(string message,float seconds)=>Tell(message,seconds);
        internal bool Mugger20InConversation=>
            missions13Offer>=0||missions13SaidLeft>0||(missions13!=null&&missions13.Question!=null)
            ||(live14&&(ride14.OnCall||sayTime14<sayLong14))||up14;
        internal bool Mugger20InWater=>Skills16InWater||Valley.OnSurface==Valley.Ground.Water;
#if AMHERST_TESTS
        internal bool Mugger20PhoneUsable=>!live14||CanHold14;
#endif
        internal float Mugger20PlayerHealth=>street13Health;
#if AMHERST_TESTS
        internal void Mugger20SetHealth(float hp){street13Health=Mathf.Clamp(hp,0,Street13MaxHealth);}
#endif
        internal bool Mugger20WindowJustOpened=>window16&&window16Frame==Time.frameCount;
        internal void Mugger20ShutWindow(){Window16Shut();}
        internal void Mugger20DismissOffer(){if(missions13Offer>=0)missions13Offer=-1;}
#if AMHERST_TESTS
        internal void Events20ProbeSetSpeed(float v){speed=v;}
#endif

        internal int Mugger20NearbyCrowd(float radius){
            if(!folkReady)return 0;
            float r2=radius*radius;int n=0;
            for(int i=0;i<folks.Length;i++)
                if(folks[i].alive&&folks[i].rag==null&&(folks[i].map-player).sqrMagnitude<r2)n++;
            return n;
        }

        internal void Mugger20StabPlayer(int damage,float bearing){
            Street13Blow32(damage,bearing);
            Street13Thump(player);
        }

        // A man with cropped hair, so that nothing shows through the cap, and not the player's own body.
        internal int Mugger20Body(){
            var all=people20.source.people;
            for(int i=0;i<all.Length;i++)if(all[i].prefab.name=="Jorge")return i;
            return People20Body(1,false);
        }
        // The navy outfit (the last on each sheet) is the only one dark from collar to shoes.
        static void Mugger20Dress(CastRig cr){
            var looks=cr.person.looks;
            if(looks==null||looks.Length==0||cr.person.skin.sharedMaterial==looks[looks.Length-1])return;
            cr.person.Wear(looks.Length-1);
            Mugger20Hair(cr,false);      // under the cap
        }
        static void Mugger20Hair(CastRig cr,bool on){
            foreach(var part in cr.body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if(part.name.EndsWith("_hair",StringComparison.Ordinal))part.enabled=on;
        }
        // A knit cap: a smooth dome over the vertices that follow the head, 12 mm outside the skull and hair,
        // down to the brow in front, over the tops of the ears, and to the nape behind. In the head bone's space.
        static Mesh Mugger20BuildCap(CastRig cr){
            var skin=cr.person.skin;var shared=skin.sharedMesh;var head=cr.head;var body=cr.body;
            var bones=skin.bones;var binds=shared.bindposes;var vertices=shared.vertices;var weights=shared.boneWeights;
            var toWorld=new Matrix4x4[bones.Length];var follows=new bool[bones.Length];
            for(int i=0;i<bones.Length;i++){
                if(bones[i]==null)continue;
                follows[i]=bones[i]==head||bones[i].IsChildOf(head);
                if(follows[i])toWorld[i]=bones[i].localToWorldMatrix*binds[i];
            }
            var points=new List<Vector3>(8192);                    // right, up and forward of the head bone
            float top=0;
            for(int i=0;i<vertices.Length;i++){
                var w=weights[i];int bone=w.boneIndex0;
                // A face has dozens of bones under the head: it is their sum that says whether a point goes with it.
                float on=(follows[w.boneIndex0]?w.weight0:0)+(follows[w.boneIndex1]?w.weight1:0)
                    +(follows[w.boneIndex2]?w.weight2:0)+(follows[w.boneIndex3]?w.weight3:0);
                if(!follows[bone]||on<.5f)continue;
                var d=toWorld[bone].MultiplyPoint3x4(vertices[i])-head.position;
                var p=new Vector3(Vector3.Dot(d,body.right),Vector3.Dot(d,body.up),Vector3.Dot(d,body.forward));
                points.Add(p);top=Mathf.Max(top,p.y);
            }
            float size=cr.WorldSize;
            var centre=new Vector3(0,top-.11f*size,0);
            float low=float.MaxValue,high=float.MinValue;
            foreach(var p in points)if(Mathf.Abs(p.y-centre.y-.03f*size)<.02f*size){low=Mathf.Min(low,p.z);high=Mathf.Max(high,p.z);}
            if(high>low)centre.z=(low+high)*.5f;
            for(int i=0;i<points.Count;i++)points[i]-=centre;
            const int round=40,rings=12;
            var radius=new float[rings+1,round];
            Vector3 Toward(int ring,int step){
                float turn=step*Mathf.PI*2/round;                                   // 0 is the face
                float down=(98-28*Mathf.Cos(turn))*Mathf.Deg2Rad*ring/rings;        // from the crown to the rim
                return new Vector3(Mathf.Sin(down)*Mathf.Sin(turn),Mathf.Cos(down),Mathf.Sin(down)*Mathf.Cos(turn));
            }
            for(int ring=0;ring<=rings;ring++)for(int step=0;step<round;step++){
                var way=Toward(ring,step);float far=.085f*size;
                foreach(var p in points){
                    float along=Vector3.Dot(p,way);
                    if(along>far&&along*along>.955f*p.sqrMagnitude)far=along;
                }
                radius[ring,step]=Mathf.Min(far,.135f*size);
            }
            // Smoothed without ever going inside what was measured.
            for(int pass=0;pass<3;pass++){
                var was=(float[,])radius.Clone();
                for(int ring=1;ring<=rings;ring++)for(int step=0;step<round;step++)
                    radius[ring,step]=Mathf.Max(was[ring,step],(was[ring-1,step]+was[Mathf.Min(rings,ring+1),step]
                        +was[ring,(step+1)%round]+was[ring,(step+round-1)%round])*.25f);
            }
            var back=Quaternion.Inverse(head.rotation)*body.rotation;
            var v=new List<Vector3>((rings+4)*round);var t=new List<int>((rings+4)*round*6);
            void Ring(int ring,float out_){
                for(int step=0;step<round;step++)v.Add(back*(centre+Toward(ring,step)*(radius[ring,step]+out_)));
            }
            for(int ring=0;ring<=rings;ring++)Ring(ring,.012f);
            Ring(rings-2,.018f);Ring(rings,.018f);Ring(rings,.006f);                 // the folded-up band
            int count=v.Count/round;
            for(int r=0;r<count-1;r++){
                if(r==rings)continue;                                               // the band starts its own strip
                for(int step=0;step<round;step++){
                    int a=r*round+step,b=r*round+(step+1)%round,c=a+round,d=b+round;
                    t.Add(a);t.Add(c);t.Add(b);t.Add(b);t.Add(c);t.Add(d);
                }
            }
#if AMHERST_TESTS
            Debug.Log(FormattableString.Invariant($"AMHERST mugger20 cap: {points.Count} points of the head, top {top:0.000} m over its bone"));
#endif
            var mesh=new Mesh{name="mugger20 cap",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }

        // Pose the mugger's right arm (held forward, wind-up raised back, or stabbing lunge),
        // draw the dark hood over his head, and draw the folding knife in his right hand.
        internal void Mugger20DrawCast(Street20Props props,int folk,int state,float windup,float lunge,bool down,ref Mesh capMesh,Material capMat){
            if(events16Cast==null)return;
            Events16Rig rig=null;
            for(int i=0;i<events16Cast.Length;i++)if(events16Cast[i]!=null&&events16Cast[i].folk==folk){rig=events16Cast[i];break;}
            if(rig==null||rig.root==null||!rig.root.activeSelf)return;
            var root=rig.root.transform;
            if(rig.held is CastRig cr&&cr.body!=null){
                // Dark clothes, and a knit cap fitted once to his own head.
                Mugger20Dress(cr);
                if(capMat!=null&&cr.head!=null){
                    if(capMesh==null)capMesh=Mugger20BuildCap(cr);
                    props.Put(capMesh,capMat,Matrix4x4.TRS(cr.head.position,cr.head.rotation,Vector3.one),cast:true);
                }
                // Right arm pose + knife held forward (unless already down/looted).
                if(!down&&cr.right!=null&&cr.right.upper!=null&&cr.right.lower!=null&&cr.right.wrist!=null){
                    Vector3 f=cr.body.forward,r=cr.body.right,u=Vector3.up;
                    bool glint=false;
                    if(windup>0){
                        // Visible 0.4 s wind-up: arm pulled high and back so player can dodge or interrupt.
                        float p=Mathf.Clamp01(1f-windup/.4f);
                        var up=Vector3.Slerp(f*.45f+r*.45f+u*.15f,r*.95f-f*.35f+u*.85f,p);
                        var fore=Vector3.Slerp(f*.9f+u*.15f,r*.35f-f*.1f+u*1.05f,p);
                        Street13Bend(cr.right.upper,cr.right.lower,up,.95f);
                        Street13Bend(cr.right.lower,cr.right.wrist,fore,.95f);
                        glint=true;
                    }else if(lunge>0){
                        // Stabbing lunge forward.
                        float p=Mathf.Clamp01(1f-lunge/.22f);
                        var up=Vector3.Slerp(r*.6f+u*.45f,f*1.1f-r*.1f+u*.05f,p);
                        var fore=Vector3.Slerp(f*.5f+u*.5f,f*1.25f-r*.15f,p);
                        Street13Bend(cr.right.upper,cr.right.lower,up,.98f);
                        Street13Bend(cr.right.lower,cr.right.wrist,fore,.98f);
                    }else if(state!=2){
                        // Approach & Holdup & Fight stance: knife held clearly forward.
                        Street13Bend(cr.right.upper,cr.right.lower,(f*.55f+r*.25f-u*.35f).normalized,.85f);
                        Street13Bend(cr.right.lower,cr.right.wrist,(f*.98f-r*.08f+u*.12f).normalized,.92f);
                    }
                    Knife20DrawInRig(props,cr,lunge>0,lunge>0?1f-lunge/.22f:0,glint);
                }
            }
        }
    }

    public sealed partial class Events16Host
    {
        internal const int Events20Mugger=19;
        internal const byte Events20RoleMugger=17;
        internal const float Mugger20Cooldown=2400f;          // at most once in 40 minutes of play
        internal const float Mugger20ApproachTime=30f;
        internal const float Mugger20HoldupTime=6f;
        internal const float Mugger20ChaseTime=60f;           // runs only while he is out of Mugger20CloseBehind
        internal const float Mugger20CloseBehind=40f;
        const string Mugger20OwedKey="amherst.mugger20.owed.v1";
        internal const float Mugger20FightTime=60f;
        internal const float Mugger20OutrunDist=60f;
        internal const float Mugger20StabInterval=1.6f;
        internal const float Mugger20WindupTime=.4f;
        internal const float Mugger20StabReach=1.75f;
        internal const int Mugger20MaxHp=9;
        internal const int Mugger20RepeatCash=12;
#if AMHERST_TESTS
        internal const string Mugger20ForceSwitch="-forceMugger20";
#endif
        static readonly string Mugger20DropCashPrompt="{Use} Pick up $"+Mugger20RepeatCash;

        // Mugger states: 0 Approach, 1 Holdup, 2 FleeingWithCash, 3 Fighting, 4 DownLoot.
        internal const int Mugger20Approach=0,Mugger20Holdup=1,Mugger20Flee=2,Mugger20Fight=3,Mugger20Down=4;

        static readonly string[] Mugger20PhoneLines={
            "Keep the phone. Screen's cracked worse than Pleasant Street.",
            "Keep it—214 unread messages from Candido? I'm not touching that.",
            "Three percent battery and a spiderweb screen? Nah, you keep it.",
            "Keep the phone. Half your contacts are 'Do Not Answer'—I'm not inheriting that."
        };
        static readonly string[] Mugger20WheezeLines={
            "*wheeze*... keep it... cardio is a scam...",
            "*hack*... run all you want... my knees hate me...",
            "*gasp*... alright, track star... catch you next Tuesday..."
        };

#if AMHERST_TESTS
        internal bool mugger20ProbeOff;
        bool mugger20ForcedDone;
#endif
        float mugger20LastAt=-9999f;
        int mugger20State,mugger20Folk=-1,mugger20Hp,mugger20Stolen,mugger20Owed,mugger20Interrupts,mugger20Stabs,mugger20GoalSec=-1;
        float mugger20Clock,mugger20AttackCool,mugger20Windup,mugger20Lunge,mugger20Stagger,mugger20StepClock,mugger20HoldLeft;
        Vector2 mugger20DropAt;
        bool mugger20DropIsKnife,mugger20DropTaken;
        string mugger20LastPhoneLine="";
        Mesh mugger20HoodMesh;
        Material mugger20HoodMat;
        AudioSource mugger20StepSrc;
        AudioClip mugger20StepClip;

        internal bool Mugger20Disabled=>Valley.Failed("mugger20")
#if AMHERST_TESTS
            ||mugger20ProbeOff
#endif
            ;
#if AMHERST_TESTS
        internal int Mugger20StateNow=>events16LiveOn&&events16Kind==Events20Mugger?mugger20State:-1;
        internal int Mugger20HpNow=>mugger20Hp;
#endif
        internal int Mugger20StolenNow=>mugger20Stolen;
        internal int Mugger20OwedNow=>mugger20Owed;
        internal string Mugger20GoalNow=>events16GoalLine;
#if AMHERST_TESTS
        internal int Mugger20InterruptsNow=>mugger20Interrupts;
        internal int Mugger20StabsNow=>mugger20Stabs;
        internal bool Mugger20DropIsKnifeNow=>mugger20DropIsKnife;
        internal Vector2 Mugger20DropAtNow=>mugger20DropAt;
        internal string Mugger20LastPhoneLine=>mugger20LastPhoneLine;
        internal float Mugger20WindupNow=>mugger20Windup;
#endif

        // ------------------------------------------------------------ assets
        void Mugger20MakeAssets(){
            mugger20HoodMat=Valley.NewMaterial("Lit");
            if(mugger20HoodMat!=null){
                mugger20HoodMat.SetColor("_BaseColor",new Color(.025f,.028f,.036f));
                mugger20HoodMat.SetFloat("_Smoothness",.08f);
            }
            mugger20StepClip=Mugger20MakeStepClip();
            var go=new GameObject("Mugger20 steps");
            go.transform.SetParent(transform,false);
            mugger20StepSrc=go.AddComponent<AudioSource>();
            mugger20StepSrc.playOnAwake=false;mugger20StepSrc.spatialBlend=1;
            mugger20StepSrc.minDistance=2.5f;mugger20StepSrc.maxDistance=24f;
            mugger20StepSrc.rolloffMode=AudioRolloffMode.Linear;
        }

        void Mugger20DropAssets(){
            Events16Drop(ref mugger20HoodMat);
            Events16DropMesh(ref mugger20HoodMesh);
            if(mugger20StepClip){Object.Destroy(mugger20StepClip);mugger20StepClip=null;}
            if(mugger20StepSrc){Object.Destroy(mugger20StepSrc.gameObject);mugger20StepSrc=null;}
        }

        static AudioClip Mugger20MakeStepClip(){
            const int rate=22050;
            var s=new float[(int)(rate*.09f)];
            uint rng=0x7F4A7C15u;
            float lp=0;
            for(int i=0;i<s.Length;i++){
                rng=rng*1664525u+1013904223u;
                float n=((rng>>9)&0xFFFF)/32768f-1f;
                float t=(float)i/rate;
                float thud=Mathf.Sin(t*2*Mathf.PI*(140f-t*650f))*Mathf.Exp(-t*42f);
                lp+=(n-lp)*.22f;
                float scuff=lp*Mathf.Exp(-t*32f)*.45f;
                s[i]=Mathf.Clamp((thud*.75f+scuff)*.7f,-1,1);
            }
            var c=AudioClip.Create("Mugger20 step",s.Length,1,rate,false);
            c.SetData(s,0);return c;
        }

        // ------------------------------------------------------------ gating & rarity (~1 in 25, mostly night)
        internal bool Mugger20Eligible(Homecoming game){
            if(Mugger20Disabled||game==null)return false;
            if(!game.Events16Afoot||game.Events16Server)return false;
            if(game.Events16MissionBusy||Side15Host.Events16SideBusy)return false;
            if(Shops15Host.Pad16MenuUp||Homes16Host.Pad16MenuUp)return false;
            if(game.Mugger20InConversation||game.Mugger20InWater)return false;
            if(game.StreetCash<20||game.StreetStars>0)return false;
            if(!game.Events16FolkReady)return false;
            if(mugger20LastAt>-5000f&&Valley.Time-mugger20LastAt<Mugger20Cooldown)return false;
            // Away from the busiest streets (Downtown/Commercial/College band 0) and crowds.
            int band=Events16PlaceBand(game,game.Events16Player);
            if(band==0)return false;
            if(game.Mugger20NearbyCrowd(20f)>=6)return false;
            return true;
        }

#if AMHERST_TESTS
        bool Mugger20Force(Homecoming game){
            if(mugger20ForcedDone||!Valley.Probe(Mugger20ForceSwitch)||Mugger20Disabled||
                !game.Events16Afoot||game.Events16Server||!game.Events16FolkReady||!game.Events16Resident(game.Events16Player))return false;
            if(!Mugger20FindSpotBehind(game,out var spot,out float facing))return false;
            mugger20ForcedDone=true;
            return Events16Begin(game,Events20Mugger,spot,facing,true);
        }
#endif
        int Mugger20Roll(){
            bool night=Valley.Hour>=20f||Valley.Hour<5f;
            return Valley.HashInt(Valley.Frame*31+events16Rep*7+97,night?20:120);
        }

        internal bool Mugger20DirectorTry(Homecoming game,int roll){
            if(roll!=0||events16LiveOn||!Mugger20Eligible(game))return false;
            if(!Mugger20FindSpotBehind(game,out var spot,out float facing))return false;
            return Events16Begin(game,Events20Mugger,spot,facing,false);
        }

        static readonly float[] distances67={13.5f,12.5f,14.5f,12.2f,15f};
        static readonly float[] offsets67={0f,1.4f,-1.4f,2.6f,-2.6f};
        internal bool Mugger20FindSpotBehind(Homecoming game,out Vector2 spot,out float face){
            if(game==null){spot=default;face=0;return false;}
            spot=game.Events16Player;face=game.Events16Heading;
            var me=game.Events16Player;
            var back=-WorldData.Direction(game.Events16Heading);
            var side=new Vector2(-back.y,back.x);
            foreach(float distance in distances67)foreach(float offset in offsets67){
                var guess=me+back*distance+side*offset;
                if(Foot42(game,guess)){
                    float d=Vector2.Distance(me,guess);
                    if(d>=11.5f&&d<=16f){spot=guess;face=WorldData.Heading(me-guess);return true;}
                }
            }
            var fallback=me+back*13.5f;
            if(Events20SafeFootSpot(game,fallback,fallback,out var safe)){
                spot=safe;face=WorldData.Heading(me-safe);return true;
            }
            spot=fallback;face=WorldData.Heading(me-fallback);
            return game.Events16Resident(spot);
        }

        // ------------------------------------------------------------ spawn, reset, clear
        void Mugger20ResetState(bool force){
            if(!force)mugger20LastAt=Valley.Time;
            mugger20State=Mugger20Approach;
            mugger20Folk=-1;
            mugger20Hp=Mugger20MaxHp;
            mugger20Stolen=0;
            mugger20Clock=Mugger20ApproachTime;
            mugger20GoalSec=-1;
            mugger20AttackCool=.65f;
            mugger20Windup=0;
            mugger20Lunge=0;
            mugger20Stagger=0;
            mugger20StepClock=.12f;
            mugger20HoldLeft=Mugger20HoldupTime;
            mugger20Interrupts=0;
            mugger20Stabs=0;
            mugger20DropAt=default;
            mugger20DropIsKnife=false;
            mugger20DropTaken=false;
            mugger20LastPhoneLine="";
        }

        void Mugger20Spawn(Homecoming game,Vector2 at,float face){
            // Place 12..15 m behind player if the caller handed an arbitrary spot.
            float d=Vector2.Distance(game.Events16Player,at);
            if(d<10f||d>18f)Mugger20FindSpotBehind(game,out at,out face);
            mugger20Folk=Events16FolkAdd(Events20RoleMugger,at,WorldData.Heading(game.Events16Player-at),new Color(.07f,.075f,.09f));
            if(mugger20Folk>=0){
                events16Folk[mugger20Folk].goal=game.Events16Player;
                events16Folk[mugger20Folk].pace=4.9f;
            }
            events16At=at;events16Home=at;events16Mark=at;events16Goal=at;
            events16Joined=true;             // active from the moment footsteps start
            events16MarkOn=false;            // surprise from behind until close/chasing
            events16Phase=Mugger20Approach;
            mugger20Clock=Mugger20ApproachTime;
        }

        void Mugger20Clear(string why){
            if(mugger20Stolen>0){
                // He got away with it: it is still on him when he comes back.
                if(why=="mugger escaped"||why=="player lost"||why=="fled fight")Mugger20Owe(mugger20Owed+mugger20Stolen);
                else if(events16Game!=null)events16Game.StreetPay(mugger20Stolen,"recovered");
            }
            mugger20Folk=-1;
            mugger20State=Mugger20Approach;
            mugger20Windup=0;
            mugger20Lunge=0;
            mugger20Stagger=0;
            mugger20Stolen=0;
            mugger20GoalSec=-1;
            mugger20DropTaken=false;
            if(mugger20StepSrc!=null&&mugger20StepSrc.isPlaying)mugger20StepSrc.Stop();
        }

        // ------------------------------------------------------------ prompts & input
        bool Mugger20IsAsking()=>events16LiveOn&&events16Kind==Events20Mugger&&mugger20State==Mugger20Holdup;

        string Mugger20NearText(){
            if(mugger20State==Mugger20Down&&!mugger20DropTaken)
                return mugger20DropIsKnife?"{Use} Pick up knife":Mugger20DropCashPrompt;
            return "";
        }

        bool Mugger20Reach(Homecoming game){
            if(game==null||mugger20State!=Mugger20Down||mugger20DropTaken)return false;
            return (game.Events16Player-mugger20DropAt).sqrMagnitude<3.6f*3.6f;
        }

        bool Mugger20ReadInput(Homecoming game,float dt){
            if(events16Kind!=Events20Mugger)return false;
            if(mugger20State==Mugger20Holdup){
                if(Events16HeldUse(game))game.Events16UndoTurn(dt);
#if AMHERST_TESTS
                if(events20ProbeChoice>=0){
                    int c=events20ProbeChoice;events20ProbeChoice=-1;
                    Mugger20Choose(game,c);
                    return true;
                }
#endif
                // Choice 1 (Comply): 1 or E / D-pad right.
                if(game.Events16Tap(Cmd.Answer1)||Events16TapUse(game)){
                    Mugger20Choose(game,0);
                    return true;
                }
                // Choice 2 (Refuse): 2 or attack/punch.
                if(game.Events16Tap(Cmd.Answer2)||game.Events20PunchedNow){
                    Mugger20Choose(game,1);
                    return true;
                }
                return true;
            }
            if(mugger20State==Mugger20Down&&!mugger20DropTaken&&Mugger20Reach(game)){
                if(Events16HeldUse(game))game.Events16UndoTurn(dt);
                if(Events16TapUse(game)){
                    Mugger20PickupLoot(game);
                    return true;
                }
            }
            return false;
        }

        internal void Mugger20Choose(Homecoming game,int choice){
            if(mugger20State!=Mugger20Holdup)return;
            events20Asking=false;
            events16AskQ="";events16Ask0=events16Ask1=events16Ask2="";
            if(choice==0){
                // Comply: lose ALL cash in wallet; bank, stocks, property and phone stay intact.
                mugger20Stolen=game.StreetCash;
                if(mugger20Stolen>0)game.StreetPay(-mugger20Stolen,"mugged");
                string roast=Mugger20PhoneLines[Valley.HashInt(Valley.Frame*17+mugger20Stolen+3,Mugger20PhoneLines.Length)];
                mugger20LastPhoneLine=roast;
                Events20BubbleSay(mugger20Folk,roast,4.2f);
                Events16Say("Mugger",roast,4.4f);
                mugger20State=Mugger20Flee;
                events16Phase=Mugger20Flee;
                mugger20Clock=Mugger20ChaseTime;
                mugger20GoalSec=-1;
                events16MarkOn=true;
                Mugger20ChaseLine(0);
            }else{
                Mugger20EnterFight(game,"Wrong answer!");
            }
        }

        void Mugger20Owe(int dollars){
            mugger20Owed=Mathf.Max(0,dollars);
            Homecoming.U4Save.Set(Mugger20OwedKey,mugger20Owed>0?mugger20Owed.ToString(System.Globalization.CultureInfo.InvariantCulture):null);
        }
        void Mugger20LoadOwed(){
            mugger20Owed=int.TryParse(Homecoming.U4Save.Get(Mugger20OwedKey),System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,out int owed)?Mathf.Max(0,owed):0;
        }
        // seconds: how long he may stay out of reach before he is gone; 0 while the player is close behind.
        void Mugger20ChaseLine(int seconds){
            if(seconds==mugger20GoalSec)return;
            mugger20GoalSec=seconds;
            events16GoalLine="Take him down to get your $"+(mugger20Stolen+mugger20Owed)+" back"+(seconds>0?" ("+seconds+" s)":"");
        }

        void Mugger20EnterFight(Homecoming game,string line){
            events20Asking=false;
            events16AskQ="";events16Ask0=events16Ask1=events16Ask2="";
            mugger20State=Mugger20Fight;
            events16Phase=Mugger20Fight;
            mugger20Clock=Mugger20FightTime;
            mugger20AttackCool=.6f;
            mugger20Windup=0;
            mugger20Lunge=0;
            mugger20Stagger=0;
            events16MarkOn=true;
            events16GoalLine="Fight back or dodge the wind-up";
            if(!string.IsNullOrEmpty(line)){
                Events20BubbleSay(mugger20Folk,line,2.4f);
                Events16Say("Mugger",line,2.4f);
            }
        }

        // Returns true if the mugger is live and close enough to auto-face on punch/slash.
        internal bool Mugger20AimAt(Vector2 playerAt,out Vector2 mugAt){
            mugAt=default;
            if(!events16LiveOn||events16Kind!=Events20Mugger||mugger20State==Mugger20Down)return false;
            if(mugger20Folk<0||!events16Folk[mugger20Folk].on)return false;
            mugAt=events16Folk[mugger20Folk].at;
            return (mugAt-playerAt).sqrMagnitude<=2.4f*2.4f;
        }

        // ------------------------------------------------------------ player hits mugger (punches, knife, car)
        // Returns true if the player's swing hit the mugger. Always self-defence (zero stars).
        internal bool Mugger20OnPlayerHit(Homecoming game,Vector2 dir,bool isKnife,int damage,out Vector2 hitAt){
            hitAt=default;
            if(!events16LiveOn||events16Kind!=Events20Mugger)return false;
            if(mugger20Folk<0||!events16Folk[mugger20Folk].on||mugger20State==Mugger20Down)return false;
            var at=events16Folk[mugger20Folk].at;
            var rel=at-game.Events16Player;
            float reach=isKnife?Homecoming.Knife20Reach+.2f:2.1f;
            if(rel.sqrMagnitude>reach*reach)return false;
            if(rel.sqrMagnitude>.09f&&Vector2.Dot(rel.normalized,dir)<.1f)return false;
            hitAt=at;
            if(coop29Mirror>=0){game.Coop29Assist(coop29Mirror,5,isKnife?1:damage>1?2:0);return true;}
            // Interrupting the visible 0.4 s wind-up cancels the stab and staggers him.
            if(mugger20State==Mugger20Fight&&mugger20Windup>0){
                mugger20Windup=0;
                mugger20AttackCool=Mugger20StabInterval;
                mugger20Stagger=.5f;
                mugger20Interrupts++;
                Events20BubbleSay(mugger20Folk,"Gah—!",1.1f);
            }else if(mugger20State==Mugger20Holdup||mugger20State==Mugger20Approach){
                Mugger20EnterFight(game,"Hey—!");
            }else if(mugger20State==Mugger20Flee){
                // Caught up during the 60 s chase: turns to fight (or goes down if low HP).
                mugger20State=Mugger20Fight;
                events16Phase=Mugger20Fight;
                mugger20Clock=Mugger20FightTime;
                mugger20AttackCool=.9f;
                mugger20Stagger=.35f;
            }
            mugger20Hp-=Mathf.Max(1,damage);
            if(mugger20Hp<=0){
                Mugger20KnockDown(game);
            }else{
                // Push back slightly on non-fatal hit.
                var push=at+(rel.sqrMagnitude>.01f?rel.normalized:dir)*.45f;
                if(game.Events16Clear(push))events16Folk[mugger20Folk].at=push;
            }
            return true;
        }

        internal void Mugger20KnockDown(Homecoming game){
            if(mugger20Folk<0||!events16Folk[mugger20Folk].on)return;
            mugger20State=Mugger20Down;
            events16Phase=Mugger20Down;
            mugger20Hp=0;
            mugger20Windup=0;
            mugger20Lunge=0;
            events20Asking=false;
            events16AskQ="";events16Ask0=events16Ask1=events16Ask2="";
            events16Folk[mugger20Folk].down=true;
            events16Folk[mugger20Folk].pace=0;
            // Return stolen wallet cash immediately if he took it earlier.
            bool before=mugger20Owed>0;
            if(mugger20Stolen+mugger20Owed>0){
                game.StreetPay(mugger20Stolen+mugger20Owed,"recovered");
                mugger20Stolen=0;
                if(before)Mugger20Owe(0);
            }
            // Place knife (once only) or his own $12 beside him.
            var right=WorldData.Direction(events16Folk[mugger20Folk].face+Mathf.PI*.5f);
            mugger20DropAt=events16Folk[mugger20Folk].at+right*.65f;
            if(!game.Events16Clear(mugger20DropAt))mugger20DropAt=events16Folk[mugger20Folk].at;
            mugger20DropIsKnife=!game.Knife20Owned&&!game.Knife20Off;
            mugger20DropTaken=false;
            mugger20Clock=90f;
            events16Mark=mugger20DropAt;
            events16MarkOn=true;
            events16GoalLine=mugger20DropIsKnife?"Pick up the dropped knife ({Use})":"Pick up his $"+Mugger20RepeatCash+" ({Use})";
            Events20BubbleSay(mugger20Folk,"Ugh... alright, I'm done...",3f);
            Events16Say("Mugger",before?"Ugh... fine. That's last time's money, too.":"Ugh... keep the wallet. Keep everything.",3.2f);
        }

        void Mugger20PickupLoot(Homecoming game){
            if(mugger20DropTaken)return;
            mugger20DropTaken=true;
            if(mugger20DropIsKnife){
                game.Knife20Give();
                Events16Say("PARTING GIFT","He won't be needing a folding knife where he's limping. Press {Draw} to draw.",4.8f);
                game.Mugger20Tell("PARTING GIFT  /  {Draw} to draw knife",4.5f);
            }else{
                game.StreetPay(Mugger20RepeatCash,"mugger's cash");
                Events16Say("Mugger","Twelve bucks and a bruised ego. Fair trade.",3.2f);
            }
            Events16Clear("mugger looted");
        }

        // ------------------------------------------------------------ tick
        void Mugger20Tick(Homecoming game,float dt){
            if(mugger20Folk<0||!events16Folk[mugger20Folk].on){Events16Clear("mugger gone");return;}
            // Keep mugger exempt from busy/far auto-cancels in Events16LiveTick by updating events16At.
            ref var m=ref events16Folk[mugger20Folk];
            var me=game.Events16Player;
            var toMe=me-m.at;
            float dist=toMe.magnitude;
            events16At=m.at;
            events16Mark=mugger20State==Mugger20Down?mugger20DropAt:m.at;

            // Car or bike ramming him down at speed knocks him out in any active state!
            if(mugger20State!=Mugger20Down&&!game.Events16Afoot&&Mathf.Abs(game.Events16Speed)>3.5f&&dist<1.9f){
                game.Events20CrashSound(m.at);
                Mugger20KnockDown(game);
                return;
            }

            switch(mugger20State){
                case Mugger20Approach:{
                    mugger20Clock-=dt;
                    if(dist>Mugger20OutrunDist||mugger20Clock<=0){
                        string insult=Mugger20WheezeLines[Valley.HashInt(Valley.Frame+7,Mugger20WheezeLines.Length)];
                        Events16Say("Mugger",insult,3.6f);
                        Events16Clear(dist>Mugger20OutrunDist?"outrun":"mugger gave up");
                        return;
                    }
                    // Run up behind the player with audible spatial quick footsteps.
                    m.goal=me;
                    m.pace=4.9f;
                    mugger20StepClock-=dt;
                    if(mugger20StepClock<=0&&mugger20StepSrc!=null&&mugger20StepClip!=null&&!Valley.Muted&&game.TownData!=null){
                        mugger20StepClock=.25f;
                        mugger20StepSrc.transform.position=game.TownData.World(m.at,.1f);
                        mugger20StepSrc.PlayOneShot(mugger20StepClip,.8f*Mathf.Max(.3f,MixBus.AmbienceVolume));
                    }
                    if(dist<=1.55f){
                        // Stop at ~1.3 m behind/facing player and hold them up.
                        if(dist>.01f&&dist<1.25f)m.at=me-toMe/dist*1.3f;
                        m.pace=0;
                        m.face=WorldData.Heading(me-m.at);
                        game.Mugger20DismissOffer();
                        mugger20State=Mugger20Holdup;
                        events16Phase=Mugger20Holdup;
                        mugger20HoldLeft=Mugger20HoldupTime;
                        events20Asking=true;
                        events16AskQ="Wallet and phone.";
                        events16Ask0="Hand it over";
                        events16Ask1="Refuse";
                        events16Ask2="";
                        events16GoalLine="";
                        Events20BubbleSay(mugger20Folk,"Wallet and phone.",Mugger20HoldupTime);
                    }
                    break;
                }
                case Mugger20Holdup:{
                    m.pace=0;
                    if(dist>.05f)m.face=WorldData.Heading(me-m.at);
                    // Keep pace if player tries to back away before answering; if they run far, attack.
                    if(dist>4.5f){Mugger20EnterFight(game,"Hey, get back here!");return;}
                    mugger20HoldLeft-=dt;
                    if(mugger20HoldLeft<=0){
                        Mugger20EnterFight(game,"Too slow!");
                    }
                    break;
                }
                case Mugger20Flee:{
                    // Nobody vanishes with the player at his heels.
                    if(dist>Mugger20CloseBehind)mugger20Clock-=dt;else mugger20Clock=Mugger20ChaseTime;
                    Mugger20ChaseLine(dist>Mugger20CloseBehind?Mathf.Max(1,Mathf.CeilToInt(mugger20Clock)):0);
                    var away=m.at-me;
                    if(away.sqrMagnitude<.1f)away=WorldData.Direction(m.face);
                    m.goal=m.at+away.normalized*20f;
                    m.pace=4.4f;
                    if(mugger20Clock<=0||dist>140f){
                        Events16Say("Mugger","Gone with the cash. At least you kept the phone.",3.5f);
                        Events16Clear("mugger escaped");
                    }
                    break;
                }
                case Mugger20Fight:{
                    mugger20Clock-=dt;
                    if(dist>75f){
                        Events16Say("Mugger","Yeah, keep running!",2.8f);
                        Events16Clear("fled fight");
                        return;
                    }
                    if(mugger20Clock<=0){
                        string insult=Mugger20WheezeLines[Valley.HashInt(Valley.Frame+11,Mugger20WheezeLines.Length)];
                        Events16Say("Mugger",insult,3.6f);
                        Events16Clear("mugger gave up");
                        return;
                    }
                    if(mugger20Stagger>0){
                        mugger20Stagger-=dt;
                        m.pace=0;
                        if(dist>.05f)m.face=WorldData.Heading(me-m.at);
                        return;
                    }
                    if(mugger20Lunge>0)mugger20Lunge-=dt;
                    if(mugger20Windup>0){
                        m.pace=0;
                        if(dist>.05f)m.face=WorldData.Heading(me-m.at);
                        mugger20Windup-=dt;
                        if(mugger20Windup<=0){
                            // Execute stab: 20..25 health if player didn't step back out of reach.
                            mugger20Lunge=.22f;
                            mugger20AttackCool=Mugger20StabInterval;
                            if(dist<=Mugger20StabReach&&game.Events16Afoot){
                                int dmg=20+Valley.HashInt(Valley.Frame*23+mugger20Stabs*13+5,6);
                                mugger20Stabs++;
                                game.Mugger20StabPlayer(dmg,m.face);
                                if(game.Mugger20PlayerHealth<=0){
                                    // Losing the fight: normal clinic outcome handles KO; any cash already taken stays lost.
                                    Events16Say("Mugger","Should've just handed it over.",3.4f);
                                    Events16Clear("player lost");
                                    return;
                                }
                            }
                        }
                        return;
                    }
                    mugger20AttackCool-=dt;
                    if(dist>1.35f){
                        m.goal=me;
                        m.pace=3.6f;
                    }else{
                        m.pace=0;
                        if(dist>.05f)m.face=WorldData.Heading(me-m.at);
                    }
                    if(mugger20AttackCool<=0&&dist<=2.0f&&game.Events16Afoot){
                        mugger20Windup=Mugger20WindupTime;
                        Events20BubbleSay(mugger20Folk,"Hold still!",.5f);
                    }
                    break;
                }
                case Mugger20Down:{
                    m.pace=0;m.down=true;
                    mugger20Clock-=dt;
                    if(mugger20Clock<=0||dist>85f)Events16Clear("mugger left");
                    break;
                }
            }
        }

        // ------------------------------------------------------------ world & HUD drawing
        void Mugger20DrawWorld(WorldData data){
            if(!events16LiveOn||events16Kind!=Events20Mugger||events16Game==null)return;
            if(mugger20Folk>=0&&events16Folk[mugger20Folk].on){
                events16Game.Mugger20DrawCast(events20Props,mugger20Folk,mugger20State,mugger20Windup,mugger20Lunge,
                    events16Folk[mugger20Folk].down,ref mugger20HoodMesh,mugger20HoodMat);
            }
            if(mugger20State==Mugger20Down&&!mugger20DropTaken){
                var at=data.World(mugger20DropAt,events16Game.TownView!=null?events16Game.TownView.WalkLift(mugger20DropAt)+.04f:.04f);
                if(!Valley.Visible(at,2f))return;
                if(mugger20DropIsKnife){
                    var pose=Matrix4x4.TRS(at,Quaternion.Euler(0,Valley.Time*35f,88f),Vector3.one);
                    events16Game.Knife20RenderMesh(events20Props,pose,true);
                }else{
                    events20Props.Put(events16Wallet,events16CoatB,Matrix4x4.TRS(at,Quaternion.Euler(0,Valley.Time*45f,0),Vector3.one),cast:true);
                }
            }
        }

        // Countdown bar under "Wallet and phone." during the 6 s holdup choice.
        void Mugger20DrawHudBar(float top){
            if(!Mugger20IsAsking())return;
            float frac=Mathf.Clamp01(mugger20HoldLeft/Mugger20HoldupTime);
            float left=Hud.W*.5f-290;
            Events16Fill(left,top+28,580,3,Events16Shade);
            Events16Fill(left,top+28,580*frac,3,frac<.35f?new Color(.95f,.32f,.22f):Events16Gold);
        }

#if AMHERST_TESTS
        // ------------------------------------------------------------ probe helpers
        internal void Mugger20ProbeAdvanceWindup(float sec){mugger20Windup=Mathf.Max(0,mugger20Windup-sec);}
        internal void Mugger20ProbeAdvanceClock(float sec){mugger20Clock-=sec;}
        internal void Mugger20ProbeStartWindup(){mugger20AttackCool=0;mugger20Windup=Mugger20WindupTime;}
        internal void Mugger20ProbeExpireHoldup(){mugger20HoldLeft=.01f;}
        internal void Mugger20ProbeResetCooldown(){mugger20LastAt=-9999f;}
        internal float Mugger20LastAtNow=>mugger20LastAt;
        internal Vector2 Mugger20FolkPos=>mugger20Folk>=0&&events16Folk[mugger20Folk].on?events16Folk[mugger20Folk].at:events16At;
        internal void Mugger20ProbeSnapToHoldup(Homecoming game){
            if(!events16LiveOn||events16Kind!=Events20Mugger||mugger20Folk<0)return;
            var back=-WorldData.Direction(game.Events16Heading);
            events16Folk[mugger20Folk].at=game.Events16Player+back*1.3f;
        }
#endif
    }

#if AMHERST_TESTS
    public sealed partial class Shops15Host
    {
        internal static bool Mugger20BankOpen=>shops15Live!=null&&shops15Live.shops15Ready;
        internal static int Mugger20BankNow=>shops15Live!=null?shops15Live.shops15Bank:0;
        internal static void Mugger20SetBankForProbe(int v){if(shops15Live!=null)shops15Live.shops15Wallet.RestoreBank(v);}
        internal static void Mugger20SetNearForProbe(int near){if(shops15Live!=null)shops15Live.shops15Near=near;}
    }
#endif
}
