using System;
using System.Collections.Generic;
using UnityEngine;
using A13=Amherst.Activities;
using Object=UnityEngine.Object;

// The small tricks an activity file can ask for. All of them hang off what the step says, so a
// guest in co-op, which only knows the activity and its step, shows the same.
//   "set": {"candido":"roof"|"hood"|"bed"}  rides on the outside of the vehicle, sways, falls off
//   "set": {"car":"push:place"}             a dead vehicle that moves when it is shoved
//   "sign": "WORDS"                         a cardboard sign on the player's vehicle
//   cargo "show": "pumpkin"                 loose pieces in the bed or on the roof that bounce out
//   actor "wear": "wig"                     a disguise
//   "fire"/"bang": actor or place           flames, or one big bang
//   "toss": true                            what is carried flies off
//   "mirror": true                          the steering is the wrong way round
//   "wanted": 2 and {"is":"wanted"}         the police; {"is":"air"} a jump
// A thing hit by the car falls over and counts as "arrived".
namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Missions13Bit { public Vector3 at,velocity; public float life,size,floor,drag,gravity; public Color colour; public bool glow,ball; }
        readonly List<Missions13Bit> missions13Bits=new List<Missions13Bit>(400);
        readonly List<(string on,Vector3 at,float left)> missions13Fires=new List<(string,Vector3,float)>(4);
        A13.Activity missions13TrickAct;
        A13.State missions13TrickState;
        int missions13TrickStep=-1,missions13CargoShown,missions13Arrested,missions13FireTick;
        float missions13RideHeight=.5f,missions13AirTime,missions13Landed,missions13SwayClock;
        bool missions13MirrorOn,missions13HotStars,missions13Tossed,missions13FellNow;
        string missions13SignWords="";
        AudioSource missions13Boom;AudioClip missions13BoomClip;

        // ---------------------------------------------------------------- what the engine hears
        void Missions13Sense(float dt){
            var w=missions13.In;
            int stars=StreetStars;
            if(coop16On)for(int id=1;id<coop16Guests.Length;id++){var g=coop16Guests[id];if(g.here&&g.heard)stars=Mathf.Max(stars,g.stars);}
            // Set on a friend: theirs are the ones to lose.
            if(coop16On&&missions13.State==A13.State.Running)stars=missions13HotGuest>0?coop16Guests[missions13HotGuest].stars:StreetStars;
            if(Valley.Failed("wanted"))stars=0;
            w.Wanted=stars;
            int arrests=street13Arrests+street13KnockOuts;
            // The host's own arrest or knock-out ends no job whose stars were set on a friend.
            if(arrests!=missions13Arrested){
                if(missions13HotGuest==0&&!coop29FriendDown)w.Busted=true;
                coop29FriendDown=false;missions13Arrested=arrests;
            }
            if(coop16On&&missions13.State==A13.State.Running&&Coop29EveryoneDown())w.Busted=true;
            if(heist29Taken){w.Busted=true;heist29Taken=false;}
            if(coop16On)missions13.Coop29Taken();
            float landed=Missions13AirSense(dt);
            if(landed>0)w.Air=landed;else if(missions13Landed>0)w.Air=missions13Landed;
            missions13Landed=0;
            w.Fell=missions13FellNow;missions13FellNow=false;
        }
        // Seconds in the air, told once on landing.
        float Missions13AirSense(float dt){
            bool air=false;
            // A pause is no landing, and whoever got out in the air has not landed the car.
            if(dt<=0)return 0;
            if(walking){missions13AirTime=0;return 0;}
            if(car!=null){
                int grounded=0;for(int i=0;i<4;i++)if(Valley.WheelGrounded[i])grounded++;
                float lift=car.position.y-data.Height(player);
                if(grounded>=2||lift<missions13RideHeight+.08f)missions13RideHeight=Mathf.Lerp(missions13RideHeight,lift,.25f);
                air=grounded==0&&Mathf.Abs(speed)>6&&lift>missions13RideHeight+.18f;
            }
            if(air){missions13AirTime+=dt;return 0;}
            float was=missions13AirTime;missions13AirTime=0;
            return was>.2f?was:0;
        }

        // ---------------------------------------------------------------- the police a step asks for
        // In a method of their own: a dedicated server has no sign, cargo or fire to show, but it has police.
        A13.Activity missions13StarAct;
        A13.State missions13StarState;
        int missions13StarStep=-1;
        void Missions13Stars(){
            var e=missions13;
            var now=e.State==A13.State.Idle?null:e.Now;
            if(e.State==A13.State.Running&&(e.StepIndex!=missions13StarStep||now!=missions13StarAct||missions13StarState!=A13.State.Running)){
                bool again=now!=missions13StarAct||missions13StarState!=A13.State.Running;
                missions13StarAct=now;missions13StarStep=e.StepIndex;
                if(!coop16Client&&!Valley.Failed("wanted")){
                    var steps=now.Steps;int at=e.StepIndex;var step=steps[at];
                    int wanted=e.WantedNow(step);
                    if(again)for(int i=at;i>=0&&wanted<0;i--)wanted=e.WantedNow(steps[i]);
                    if(wanted>=0){Missions13Heat(wanted);missions13HotStars=wanted>0;}
                    // "ease": at most so many stars from here on, never more than now.
                    if(step.Ease>=0&&Missions13Stars13()>step.Ease){Missions13Heat(step.Ease);missions13HotStars=step.Ease>0;}
                }
            }else if(e.State!=A13.State.Running&&(missions13StarState==A13.State.Running||now==null&&missions13StarState!=A13.State.Idle)){
                // Lost, left or done: the police go.
                if(missions13HotStars&&!coop16Client){Missions13Heat(0);missions13HotStars=false;}
                if(now==null){missions13StarAct=null;missions13StarStep=-1;}
            }
            missions13StarState=e.State;
        }

        // ---------------------------------------------------------------- each frame, host and guest
        void Missions13TricksTick(float dt){
            var e=missions13;
            Missions13Stars();
            var now=e.State==A13.State.Idle?null:e.Now;
            if(e.State==A13.State.Running&&(e.StepIndex!=missions13TrickStep||now!=missions13TrickAct||missions13TrickState!=A13.State.Running)){
                bool again=now!=missions13TrickAct||missions13TrickState!=A13.State.Running;
                missions13TrickAct=now;missions13TrickStep=e.StepIndex;
                Missions13TrickEnter(again);
            }else if(e.State!=A13.State.Running&&(missions13TrickState==A13.State.Running||now==null&&missions13TrickState!=A13.State.Idle)){
                // Lost, left or done: once nothing is left to retry, the sign and the fires go.
                missions13MirrorOn=false;
                if(now==null){missions13SignWords="";missions13TrickAct=null;missions13TrickStep=-1;missions13Fires.Clear();missions13Bits.Clear();}
            }
            missions13TrickState=e.State;
            missions13SwayClock+=dt;
            Missions13CargoTick();
            Missions13FxTick(dt);
            Missions13SignDraw();
            missions13Props.Finish();
        }
        void Missions13TrickEnter(bool again){
            var steps=missions13TrickAct.Steps;int at=missions13TrickStep;var step=steps[at];
            if(again){missions13Fires.Clear();missions13CargoShown=0;missions13Tossed=false;}
            missions13SignWords="";
            for(int i=0;i<=at;i++)if(steps[i].Sign!=null)missions13SignWords=steps[i].Sign;
            missions13MirrorOn=step.Mirror&&!Valley.Failed("mirror");
            if(step.Cargo>0){missions13Tossed=false;missions13CargoShown=0;}
            if(step.Toss)Missions13Toss();
            if(step.Fire!=null&&!Valley.Failed("bang")&&Missions13SpotOf(step.Fire,out var fire))missions13Fires.Add((step.Fire,fire,70));
            if(step.Bang!=null&&!Valley.Failed("bang")&&Missions13SpotOf(step.Bang,out var bang))Missions13Bang(bang,true);
        }
        // The police, on whoever is doing the job: in co-op that may be a friend.
        // Coop16Taken compares this seat on receipt of outcomes 1 and 2.
        // Until the mission assigns heat it is the starter, never the transient subject.
        int missions13HotGuest;
        bool Coop29EveryoneDown(){
            if(!coop16ServerOn&&street13Outcome==0&&!Move10Limp)return false;
            int players=coop16ServerOn?0:1;
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard)continue;
                if((g.flags&F16Down)==0)return false;
                players++;
            }
            return players>0;
        }
        // The stars of whoever Missions13Heat would set them on.
        int Missions13Stars13(){
            int guest=coop16On?missions13HotStars?missions13HotGuest:coop16Subject:0;
            return guest>0?coop16Guests[guest].stars:StreetStars;
        }
        void Missions13Heat(int stars){
            int guest=coop16On?missions13HotStars?missions13HotGuest:coop16Subject:0;
            if(coop16ServerOn&&guest<=0)guest=Coop16ServerFirst();
            missions13HotGuest=stars>0?guest:coop29Starter;
            if(guest>0){
                coop16Guests[guest].stars=stars;coop16Heat[guest]=stars;
                return;
            }
            StreetSetStars(stars);
            if(stars>0){street13LastSeen=player;street13Searching=false;}
        }
        // An actor where it is now, or a place.
        bool Missions13SpotOf(string name,out Vector3 at){
            var actors=missions13TrickAct.Actors;
            for(int k=0;k<actors.Length;k++)if(actors[k].Id==name){
                var a=missions13Actors[k];at=data.World(a.here?a.at:player,a.here?a.lift:0);return a.here;
            }
            int place=missions13Book.FindPlace(name);
            if(place<0){at=default;return false;}
            var p=missions13Book.Places[place];at=data.World(new Vector2(p.StandX,p.StandY),0);return true;
        }

        // ---------------------------------------------------------------- particles
        static readonly Color[] missions13Sparks={new Color(1,.45f,.05f),new Color(1,.8f,.1f),new Color(1,.12f,.05f),new Color(.2f,.6f,1),new Color(.3f,1,.3f),new Color(1,.3f,.8f)};
        float Missions13Rand()=>UnityEngine.Random.value;
        Vector3 Missions13Scatter()=>UnityEngine.Random.insideUnitSphere;
        void Missions13Bit13(Vector3 at,Vector3 velocity,float size,float life,Color colour,bool glow,float gravity,float drag=.4f,bool ball=false){
            if(missions13Bits.Count>=400)missions13Bits.RemoveAt(0);
            float floor=data.Height(new Vector2(at.x,-at.z))+size*.5f;
            missions13Bits.Add(new Missions13Bit{at=at,velocity=velocity,size=size,life=life,colour=colour,glow=glow,gravity=gravity,drag=drag,floor=floor,ball=ball});
        }
        void Missions13Bang(Vector3 at,bool rockets){
            for(int i=0;i<70;i++){
                var v=Missions13Scatter()*11;v.y=Mathf.Abs(v.y)+2+Missions13Rand()*5;
                Missions13Bit13(at+Vector3.up*.6f,v,.1f+.18f*Missions13Rand(),.7f+1.3f*Missions13Rand(),missions13Sparks[i%3],true,7);
            }
            for(int i=0;i<22;i++)Missions13Bit13(at+Vector3.up,Missions13Scatter()*3+Vector3.up*2,.7f+Missions13Rand(),2+2*Missions13Rand(),new Color(.09f,.08f,.08f),false,-1.2f,1.4f,true);
            if(rockets)for(int r=0;r<6;r++){
                var high=at+new Vector3((Missions13Rand()-.5f)*16,6+r*1.8f,(Missions13Rand()-.5f)*16);
                var colour=missions13Sparks[r%missions13Sparks.Length];
                for(int i=0;i<28;i++)Missions13Bit13(high,Missions13Scatter().normalized*7,.12f,1.1f+Missions13Rand(),colour,true,3,1.2f);
            }
            Missions13BoomPlay(Vector3.Distance(at,Valley.CamPos));
        }
        void Missions13BoomPlay(float far){
            if(mute||far>250)return;
            if(missions13BoomClip==null){
                const int rate=22050;var samples=new float[rate*2];float low=0;var random=new System.Random(13);
                for(int i=0;i<samples.Length;i++){float t=(float)i/rate;low+=((float)random.NextDouble()*2-1-low)*.09f;samples[i]=Mathf.Clamp(low*3.2f*Mathf.Exp(-t*2.6f),-1,1);}
                missions13BoomClip=AudioClip.Create("Activity bang",samples.Length,1,rate,false);missions13BoomClip.SetData(samples,0);
                missions13Boom=new GameObject("Activity bang").AddComponent<AudioSource>();missions13Boom.playOnAwake=false;missions13Boom.spatialBlend=0;
            }
            missions13Boom.PlayOneShot(missions13BoomClip,Mathf.Clamp01(1-far/260));
        }
        void Missions13Flames(Vector3 at){
            for(int i=0;i<3;i++)Missions13Bit13(at+new Vector3((Missions13Rand()-.5f)*1.2f,.5f+Missions13Rand()*.6f,(Missions13Rand()-.5f)*1.6f),
                new Vector3(0,1.4f+Missions13Rand(),0),.18f+.2f*Missions13Rand(),.35f+.4f*Missions13Rand(),missions13Sparks[i%2],true,-1,.4f);
            if(++missions13FireTick%3==0)Missions13Bit13(at+Vector3.up*1.7f,new Vector3(.3f,1.6f,.2f)+Missions13Scatter()*.4f,.6f+.5f*Missions13Rand(),2.4f,new Color(.07f,.065f,.06f),false,-.4f,.3f,true);
        }
        void Missions13FxTick(float dt){
            for(int i=missions13Fires.Count-1;i>=0;i--){
                var f=missions13Fires[i];
                if(missions13TrickAct!=null&&Missions13SpotOf(f.on,out var now))f.at=now;
                f.left-=dt;
                if(f.left<=0){missions13Fires.RemoveAt(i);continue;}
                missions13Fires[i]=f;
                if(dt>0&&(f.at-Valley.CamPos).sqrMagnitude<160*160)Missions13Flames(f.at);
            }
            for(int i=missions13Bits.Count-1;i>=0;i--){
                var b=missions13Bits[i];
                b.life-=dt;
                if(b.life<=0){missions13Bits[i]=missions13Bits[missions13Bits.Count-1];missions13Bits.RemoveAt(missions13Bits.Count-1);continue;}
                b.velocity.y-=b.gravity*dt;b.velocity*=Mathf.Max(0,1-b.drag*dt);
                b.at+=b.velocity*dt;
                if(b.at.y<b.floor&&b.gravity>0){b.at.y=b.floor;b.velocity.y=-b.velocity.y*.45f;b.velocity.x*=.7f;b.velocity.z*=.7f;}
                missions13Bits[i]=b;
                float size=b.size*Mathf.Min(1,b.life*2.5f);
                Missions13Draw(b.ball?missions13Ball:missions13Cube,b.colour,b.at,Quaternion.Euler(b.life*200,b.life*130,0),Vector3.one*size,b.glow);
            }
        }
        readonly Street20Props missions13Props=new();
        void Missions13Draw(Mesh mesh,Color colour,Vector3 at,Quaternion turn,Vector3 size,bool glow=false){
            missions13Props.Put(mesh,Missions13Ink(colour,glow),Matrix4x4.TRS(at,turn,size));
        }

        // ---------------------------------------------------------------- the vehicle and what is on it
        // Where the player's vehicle is, and which fleet shape it has.
        int Missions13Shape13=>Mathf.Max(0,Missions13Kind);
        // The fleet's kind of the vehicle the player is in, or -1 for the own coupe.
        int Missions13Kind=>missions13LoanActor>=0?missions13LoanShape:street13Other?street13Type:-1;
        // Where one can sit, stand or lie on it: height and place along the car of the roof, the
        // hood and the back (bed, boot lid or rear roof), measured from the fleet's meshes.
        struct Missions13Top { public float roof,roofZ,hood,hoodZ,back,backZ; }
        static Missions13Top Missions13T(float roof,float roofZ,float hood,float hoodZ,float back,float backZ)=>
            new Missions13Top{roof=roof,roofZ=roofZ,hood=hood,hoodZ=hoodZ,back=back,backZ=backZ};
        static readonly Missions13Top missions13CoupeTop=Missions13T(1.06f,-.95f,.88f,1.3f,1f,-1.7f);
        static readonly Missions13Top[] missions13Tops={
            Missions13T(1.48f,-.35f,.95f,1.45f,1.14f,-1.75f),   // sedan
            Missions13T(1.35f,-.6f,.9f,1.5f,1.34f,-1.5f),       // wagon
            Missions13T(1.44f,-.5f,.88f,1.35f,1.4f,-1.25f),     // hatchback
            Missions13T(1.65f,.45f,1.18f,1.75f,1.26f,-1.55f),   // pickup
            Missions13T(1.33f,-.25f,.94f,1.4f,.93f,-1.8f),      // muscle
            Missions13T(1.52f,-.5f,1.04f,1.5f,1.49f,-1.45f),    // suv
            Missions13T(1.91f,0,1.25f,2.15f,1.91f,-1.5f)};      // van
        Missions13Top Missions13On=>Missions13Of(Missions13Kind);
        Missions13Top Missions13Of(int kind){
            if(kind<0)return missions13CoupeTop;
            if(kind<missions13Tops.Length)return missions13Tops[kind];
            var b=Cars18.Body(kind);
            return Missions13T(b.height,0,b.height*.6f,b.length-.8f,b.height,-b.length+.8f);
        }
        static readonly Color missions13Cardboard=new Color(.38f,.25f,.11f);

        static int Missions13Pieces(string show)=>show=="beet"?24:show=="pie"?6:show=="firework"?16:show=="pumpkin"?14:12;
        Vector3 Missions13Slot(int i,string show,bool roof,int shape){
            var on=Missions13On;
            if(roof){
                if(show=="pie")return new Vector3((i%2)*.5f-.25f,on.roof+.06f+(i/4)*.1f,on.roofZ+(i/2%2)*.5f-.25f);
                return new Vector3((i%3)*.36f-.36f,on.roof+.12f+(i/6)*.25f,on.roofZ+(i/3%2)*.45f-.2f);
            }
            return new Vector3((i%3)*.44f-.44f,on.back+.12f+(i/9)*.24f,on.backZ+(i/3%3)*.4f-.4f);
        }
        void Missions13Piece(string show,Vector3 at,Quaternion turn,float life,Vector3 velocity){
            Color c=show=="beet"?new Color(.22f,.02f,.1f):show=="pie"?new Color(.75f,.45f,.14f):show=="firework"?new Color(.7f,.05f,.04f):missions13Orange;
            if(life>0){Missions13Bit13(at,velocity,show=="pie"?.32f:show=="pumpkin"?.34f:.2f,life,c,false,9.8f,.2f,show!="firework");return;}
            if(show=="pie"){
                Missions13Draw(missions13Can,c,at,turn,new Vector3(.42f,.045f,.42f));
                Missions13Draw(missions13Can,new Color(.5f,.08f,.03f),at+turn*new Vector3(0,.045f,0),turn,new Vector3(.3f,.02f,.3f));
            }else if(show=="firework"){
                Missions13Draw(missions13Can,c,at,turn*Quaternion.Euler(78,0,(at.x*97)%20),new Vector3(.11f,.34f,.11f));
                Missions13Draw(missions13Cube,missions13GoldLeaf,at+turn*new Vector3(0,.07f,.34f),turn,new Vector3(.12f,.12f,.06f));
            }else Missions13Draw(missions13Ball,c,at,turn,show=="beet"?new Vector3(.22f,.24f,.22f):new Vector3(.36f,.3f,.36f));
        }
        void Missions13CargoTick(){
            var a=missions13TrickAct;
            if(a==null||a.Cargo==null||a.Cargo.Show==null||Valley.Failed("cargoshow")||car==null)return;
            string show=a.Cargo.Show;bool roof=a.Cargo.Roof;int shape=Missions13Shape13;
            var turn=car.rotation;var at=car.position;
            int count=missions13.Cargo>=0&&!missions13Tossed?Mathf.CeilToInt(missions13.Cargo*Missions13Pieces(show)):0;
            if(count<missions13CargoShown&&!missions13Tossed&&missions13.Cargo>=0)
                for(int i=count;i<missions13CargoShown;i++)
                    Missions13Piece(show,at+turn*Missions13Slot(i,show,roof,shape),turn,3.5f,
                        turn*new Vector3((Missions13Rand()-.5f)*4,2.5f+Missions13Rand()*2,speed*.6f));
            missions13CargoShown=count;
            if((at-Valley.CamPos).sqrMagnitude<90*90)for(int i=0;i<count;i++)Missions13Piece(show,at+turn*Missions13Slot(i,show,roof,shape),turn,0,default);
        }
        void Missions13Toss(){
            var a=missions13TrickAct;
            if(a.Cargo?.Show==null||missions13CargoShown==0||car==null)return;
            var turn=car.rotation;
            for(int i=0;i<missions13CargoShown;i++)
                Missions13Piece(a.Cargo.Show,car.position+turn*Missions13Slot(i,a.Cargo.Show,a.Cargo.Roof,Missions13Shape13),turn,6,
                    turn*new Vector3((Missions13Rand()-.5f)*6,3+Missions13Rand()*4,8+Missions13Rand()*7));
            missions13Tossed=true;missions13CargoShown=0;
        }
        void Missions13SignDraw(){
            if(missions13SignWords.Length==0||car==null||Valley.Failed("signs")||(car.position-Valley.CamPos).sqrMagnitude>70*70)return;
            int shape=Missions13Shape13;float side=Valley.CarWidth[shape]*.5f+.01f;
            for(int s=-1;s<=1;s+=2)
                Missions13Draw(missions13Cube,missions13Cardboard,car.position+car.rotation*new Vector3(s*side,.82f,shape==3?.45f:0),
                    car.rotation*Quaternion.Euler(0,0,s*4),new Vector3(.035f,.46f,1.3f));
        }
        // The writing, on whichever side faces the camera.
        void Missions13SignHud(){
            if(missions13SignWords.Length==0||car==null||lens==null||Valley.Failed("signs"))return;
            int shape=Missions13Shape13;float side=Valley.CarWidth[shape]*.5f+.06f;
            var right=car.rotation*Vector3.right;
            float s=Vector3.Dot(Valley.CamPos-car.position,right)>0?1:-1;
            var at=car.position+car.rotation*new Vector3(s*side,.82f,shape==3?.45f:0);
            float far=Vector3.Distance(Valley.CamPos,at);
            var p=lens.WorldToScreenPoint(at);
            if(p.z<=0||far>30)return;
            float x=p.x/scale,y=H-p.y/scale;
            int size=Mathf.Clamp(Mathf.RoundToInt(150/Mathf.Max(3,far)),9,30);
            float wide=size*missions13SignWords.Length*.72f+14;
            Fill(x-wide*.5f,y-size*.75f,wide,size*1.5f,missions13Cardboard);
            Center(missions13SignWords,x-wide*.5f,y-size*.75f,wide,size*1.5f,size,Ink,bold);
        }
        void Missions13MirrorInput(ref float turn){
            if(missions13!=null&&missions13MirrorOn&&!walking)turn=-turn;
        }

        // ---------------------------------------------------------------- disguises
        void Missions13Wear13(Missions13Body body,string wear){
            if(wear==null||body.rig==null||Valley.Failed("wear"))return;
            var root=body.root.transform;
            Vector3 h=root.InverseTransformPoint(body.rig.head.position),s=root.InverseTransformPoint(body.rig.spine.position);
            Vector3 top=h+new Vector3(0,.18f,.01f),front=new Vector3(0,s.y,.17f);
            void Head(Mesh m,Vector3 at,Vector3 size,Color c)=>Missions13Wear(body,body.rig.head,m,at,size,c);
            void Chest(Vector3 at,Vector3 size,Color c,float lean=0)=>Missions13Wear(body,body.rig.spine,missions13Cube,at,size,c,new Vector3(0,0,lean));
            switch(wear){
                case "wig":
                    Head(missions13Ball,top+new Vector3(0,.01f,-.02f),new Vector3(.34f,.2f,.34f),missions13Dark);
                    Head(missions13Cube,h+new Vector3(0,.09f,.125f),new Vector3(.17f,.035f,.02f),missions13Dark);
                    Chest(front,new Vector3(.11f,.66f,.03f),missions13White,-38);break;
                case "bucket":
                    Head(missions13Can,top+Vector3.up*.03f,new Vector3(.27f,.06f,.27f),new Color(.75f,.95f,.05f));
                    Head(missions13Can,top+Vector3.down*.02f,new Vector3(.4f,.008f,.4f),new Color(.75f,.95f,.05f));
                    Chest(front,new Vector3(.36f,.44f,.015f),new Color(.95f,.25f,.45f));
                    for(int i=0;i<6;i++)Chest(front+new Vector3((i%2)*.18f-.09f,(i/2)*.13f-.13f,.012f),Vector3.one*.06f,new Color(.1f,.8f,.55f),45);break;
                case "box":
                    Chest(front+new Vector3(0,-.12f,.19f),new Vector3(.42f,.06f,.42f),missions13Cardboard);
                    Chest(front+new Vector3(0,-.085f,.19f),new Vector3(.2f,.008f,.07f),missions13Red);break;
                case "placard":
                    Chest(front+new Vector3(0,-.08f,.04f),new Vector3(.52f,.4f,.02f),missions13Cardboard);break;
                case "vest":
                    Chest(front,new Vector3(.34f,.46f,.02f),new Color(.9f,.9f,.05f));
                    Head(missions13Ball,top,new Vector3(.3f,.17f,.3f),missions13Orange);break;
                case "pumpkin":
                    Head(missions13Ball,h+new Vector3(0,.1f,0),new Vector3(.42f,.38f,.42f),missions13Orange);break;
            }
        }
        // Who stands in for Candido while the player is Candido: somebody who has committed.
        bool Missions13PlayerIsCandido(){
            if(traveler==3)return true;
            if(coop16On)for(int id=0;id<coop16Guests.Length;id++){var g=coop16Guests[id];if(id!=Coop16Me&&g.here&&g.heard&&g.person==3)return true;}
            return false;
        }

        // ---------------------------------------------------------------- riders on the outside
        void Missions13Mounted(Missions13Actor a,int k,float dt){
            if(a.fallen>0){
                a.fallen-=dt;
                if(a.fallen<=0)a.wait=0;
                return;
            }
            if(a.aboard){
                // Whoever carries them shakes them.
                float lean=missions13Lean,fast=Mathf.Abs(speed),hit=missions13HitNow;Vector2 at=player;float way=heading;bool afoot=walking;var seat=parked;
                if(coop16On&&!coop16Client&&Coop16Read(coop16Carrier[k],out var c)&&coop16Carrier[k]!=0){
                    lean=c.lean;fast=c.speed;at=c.map;way=c.heading;afoot=c.walking;seat=c.parked;hit=coop16Guests[coop16Carrier[k]].hit;
                }
                a.at=afoot?seat:at;a.facing=afoot?parkedHeading:way;
                if(afoot||Valley.Failed("riders")){a.wobble=0;return;}
                if(a.order==A13.Order.Roof&&lean>.34f)a.wobble+=(lean-.34f)*3.2f*dt;
                else if(lean>.42f)a.wobble+=(lean-.42f)*2.6f*dt;
                if(fast>20)a.wobble+=(fast-20)*.035f*dt;
                if(hit>2)a.wobble+=hit*.22f;
                a.wobble=Mathf.Max(0,a.wobble-.22f*dt);
                if(a.wobble>=1&&fast>3){
                    var side=WorldData.Direction(way+Mathf.PI*.5f)*(UnityEngine.Random.value<.5f?-1:1);
                    var forward=WorldData.Direction(way);
                    a.aboard=false;a.wobble=0;a.fallen=6;a.at=Missions13Spot(at+side*2.6f-forward*2);
                    var v=forward*Mathf.Min(fast,9)*.6f+side*3;
                    a.flung=new Vector3(v.x,2.5f,-v.y);
                    missions13FellNow=true;
                }
                return;
            }
            // Back on: they walk to a vehicle that has stopped.
            if(aboard14)return;
            var to=walking?parked:player;
            if((walking||Mathf.Abs(speed)<1)&&(to-a.at).sqrMagnitude<80*80){
                a.wait+=dt;
                bool there=Missions13Walk(a,Missions13Door(),2.4f,dt);
                if(there||(a.at-to).sqrMagnitude<8||a.wait>14){a.aboard=true;a.at=to;a.wobble=0;if(coop16On)coop16Carrier[k]=0;}
            }
        }
        // Where the rider is drawn. True when this did the drawing.
        bool Missions13ShowRider(Missions13Actor a,float dt){
            var body=a.body;
            if(body==null)return false;
            if(body.doll!=null){
                var doll=body.doll;
                if(!doll.used){Missions13Unflop(body);return false;}
                var hips=doll.rising?doll.doll.hips.position:doll.doll.now[0];
                a.at=new Vector2(hips.x,-hips.z);
                if(!doll.rising&&a.fallen<3&&Rag10Resting(doll))Rag10Rise(doll);
                else if(doll.rising&&Rag10Risen(doll)||a.fallen<=0){
                    a.facing=doll.rising?doll.yaw*Mathf.Deg2Rad:a.facing;
                    Rag10End(doll);Missions13Unflop(body);
                }
                return true;
            }
            if(a.fallen>0&&a.flung!=default&&body.rig!=null){
                // Thrown from where they were drawn.
                body.doll=Rag10Start(body.rig,body.female,a.flung,default,default);
                a.flung=default;
                if(body.doll!=null)return true;
            }
            if(!a.aboard||!A13.Engine.Perched(a.order))return false;
            if(!body.root.activeSelf)body.root.SetActive(true);
            var root=body.root.transform;
            Missions13Top on;
            // The vehicle that carries them, where it is drawn here; else our own, or a coupe.
            if(Heist29Carrier(a.id,out Vector3 at,out Quaternion turn,out int shape))on=Missions13Of(shape);
            else{
                bool mine=!coop16On||coop16Carrier[a.id]==0&&!coop16Client||coop16Client&&(a.at-(walking?parked:player)).sqrMagnitude<9;
                if(mine&&car!=null){at=car.position;turn=car.rotation;on=Missions13On;}
                else{at=data.World(a.at,.02f);turn=Quaternion.Euler(0,a.facing*Mathf.Rad2Deg,0);on=missions13CoupeTop;}
            }
            bool sits=a.order!=A13.Order.Bed;
            // Sitting, the hips are a hand above what they sit on; standing, the soles are on it.
            Vector3 spot=a.order==A13.Order.Roof?new Vector3(0,on.roof+.11f,on.roofZ):
                a.order==A13.Order.Hood?new Vector3(0,on.hood+.11f,on.hoodZ):new Vector3(0,on.back,on.backZ);
            float sway=Mathf.Sin(missions13SwayClock*8)*(2+a.wobble*24);
            var lean=turn*Quaternion.Euler(0,0,sway);
            root.SetPositionAndRotation(at+turn*spot,lean);
            body.clock+=dt;
            var rig=body.rig;
            if(rig==null)return true;
            rig.body.localPosition=Vector3.zero;rig.body.localRotation=Quaternion.identity;
            if(sits||body.candido){
                var track=sits?rig.seat:rig.idle;
                track.Apply(Mathf.Repeat(body.clock/track.duration,1));
                if(sits)rig.body.position+=root.position-rig.pelvis.position;
            }else Missions13Pose(body,0,Missions13Speaking(a.name),dt);
            return true;
        }
        void Missions13Unflop(Missions13Body body){
            body.doll=null;
            if(body.rig!=null){body.rig.body.localPosition=Vector3.zero;body.rig.body.localRotation=Quaternion.identity;}
        }
        // Before a body with a rag doll of its own is destroyed.
        void Missions13Forget(Missions13Body body){
            if(body.doll!=null){Rag10End(body.doll);body.doll=null;}
            if(body.rig!=null&&rag10Dolls.TryGetValue(body.rig,out var had)){if(had.holder)Object.Destroy(had.holder);rag10Dolls.Remove(body.rig);}
        }

        // ---------------------------------------------------------------- a dead vehicle
        // Moves while somebody shoves it, along the road to where it has to get, and not very straight.
        void Missions13Pushed(Missions13Actor a,float dt){
            if(a.arrived||a.path==null)return;
            float push=0;
            void From(Vector2 map,float way,float fast,bool afoot){
                var rel=a.at-map;float far=rel.magnitude;
                if(far<.01f)return;
                float facing=Vector2.Dot(WorldData.Direction(way),rel/far);
                if(afoot){if(far<3.1f&&fast>.05f&&facing>.2f)push=Mathf.Max(push,2.8f);}
                else if(far<(Valley.CarLength[0]+Valley.CarLength[a.shape])*.5f+1.3f&&facing>.55f&&fast>.3f)push=Mathf.Max(push,fast*1.12f+.6f);
            }
            if(!coop16On){
                if(!aboard14)From(player,heading,walking?Mathf.Max(pace,I1Held(Cmd.Forward)?1:0):speed,walking);
            }else for(int id=0;id<coop16Guests.Length;id++)
                if(Coop16Read(id,out var who))From(who.map,who.heading,who.speed,who.walking);
            if(push>0&&!Valley.Failed("push"))a.wait=Mathf.MoveTowards(a.wait,Mathf.Min(push,10),dt*14);
            else a.wait=Mathf.MoveTowards(a.wait,0,dt*1.8f);
            a.speed=a.wait;
            if(a.speed<=0)return;
            while(a.pathAt<a.path.Count-1&&(a.path[a.pathAt]-a.at).sqrMagnitude<9)a.pathAt++;
            var to=a.path[a.pathAt]-a.at;float left=to.magnitude;
            if(a.pathAt>=a.path.Count-1&&left<3.5f){a.arrived=true;a.speed=a.wait=0;return;}
            a.travel+=a.speed*dt;
            float swerve=Mathf.Sin(a.travel*.19f)*Mathf.Min(.3f,left*.02f);
            float want=WorldData.Heading(to)+swerve;
            a.facing+=Mathf.Clamp(Angle(a.facing,want),-1.8f*dt,1.8f*dt);
            a.at+=WorldData.Direction(want)*Mathf.Min(left,a.speed*dt);
        }
        void Missions13TricksDispose(){
            missions13Props.Dispose();
            missions13Bits.Clear();missions13Fires.Clear();
            if(missions13Boom)Object.Destroy(missions13Boom.gameObject);
            if(missions13BoomClip)Object.Destroy(missions13BoomClip);
            missions13BoomClip=null;missions13Boom=null;
        }
    }
}
