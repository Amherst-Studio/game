using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// Swimming (Sprint 21). Wading slows with the depth; from 1.2 m the player floats and
// swims: Shift sprints while the wind lasts, hold E (pad D-pad right) or Left Ctrl to dive,
// Space (pad A) comes up or climbs out. Breath, October cold and wet clothes.
// Nothing is saved: all of it is over within a minute or two of leaving the water.
// Test switches: -swim21Probe (the rules) and -swim30Probe (the motion), with -amherstTest -detail.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Swim21Float=1.2f,Swim21Stand=1.05f;
        float Swim21Body=>1.35f*PlayerSize;
        const float Swim21Slow=1.3f,Swim21Fast=2.1f,Swim21Under=1f;
        const float Swim21Lungs=25,Swim21Complain=90,Swim21Hurting=180,Swim21Ledge=1.2f;
        struct Swim21Ring { public Vector2 at;public float level,born;public bool foot; }
        readonly Swim21Ring[] swim21Rings=new Swim21Ring[10];
        int swim21Next,swim21Splashes,swim21Lines,swim21Hops;
        float swim21Surf,swim21Dive,swim21Breath=Swim21Lungs,swim21Wind=12,swim21Cold,swim21Wet,swim21Clock;
        float swim21Stuck,swim21Barred,swim21Offer,swim21Look,swim21Stroke,swim21Drown,swim21Chill,swim21Since;
        bool swim21Known,swim21Live,swim21Rising,swim21CanClimb,swim21Said,swim21Gasping,swim21Jumped;
        // For Skills16: rises with every rescue, which is not ground the player covered.
        internal int Swim21Hops=>swim21Hops;

        bool Swim21On{get{
            if(!swim21Known){swim21Known=true;swim21Live=!testing||Valley.Has("-swim21Probe")||Valley.Has("-swim30Probe")||Valley.Has("-lake27Probe")||Valley.Has("-seenCoop");}
            return swim21Live&&Move10On&&town!=null;
        }}
        bool Swim21Swimming=>Move10Active&&m10State==M10.Swim;
        // For Skills16: metres through water count from shin depth.
        internal bool Swim21Counts=>Swim21On;
        internal bool Swim21Wading=>Swim21Immersion()>.15f;
        // The surface over p, where there is water to speak of.
        bool Swim21Level(Vector2 p,out float level){level=0;return Swim21On&&town.Swim21Surface(p,out level);}
        // How far up the player's body the water comes.
        float Swim21Immersion()=>walking&&Move10Active&&!aboard14&&floor==null&&Swim21Level(player,out float l)?Mathf.Max(0,l-m10Y):0;
        float Swim21Depth(Vector2 p)=>Swim21Level(p,out float l)?l-town.FortGround(p):0;
        // For police and fighters: water nobody follows into. Measured from what they would stand on,
        // so the footbridge and the fishing deck are not water; only asked near water.
        bool Swim21Holds(Vector2 p){
            if(!Swim21On||data.spans.At(p)!=null)return false;
            float deep=Swim21Depth(p);
            return deep>.35f&&deep-town.WalkLift(p)>.35f;
        }
        // Is whoever the police are after out of their reach in the water? In co-op the host runs the
        // pursuit of a guest with the guest's position swapped in, so its own swim state says nothing.
        bool Swim21Refuge=>coop16PoliceFor>0?Swim21Holds(player):Swim21Swimming;
        // Wading: the deeper, the slower.
        float Swim21Drag()=>Mathf.Lerp(1,.34f,Mathf.InverseLerp(.15f,Swim21Float,Swim21Immersion()));
        float Swim21WindMost=>12*(1+(Skills16.SprintBoost-1)*4);

        void Swim21Reset(){
            swim21Dive=swim21Stuck=swim21Barred=swim21Offer=0;swim21Rising=swim21CanClimb=swim21Gasping=false;
        }
        void Swim21Enter(float dive){
            m10State=M10.Swim;m10Time=0;m10Vy=0;m10Buffer=0;m10Vel*=.55f;m10Impact=0;
            Swim21Reset();swim21Dive=dive;swim21Since=0;
        }
        // Falling in. Deep water takes the whole fall; between 1.2 and 1.5 m it takes two metres of it.
        bool Swim21Plunge(){
            if(m10Vy>0||floor!=null||!Swim21Level(player,out float level)||m10Y>level-.9f)return false;
            float depth=level-town.FortGround(player);
            if(depth<Swim21Float)return false;
            float fall=m10Peak-level;
            if(depth<1.5f&&fall>2){m10Fall=m10LastLandFall=fall-2;}
            else m10Fall=0;
            Swim21Splash(player,level,Mathf.Clamp(Mathf.RoundToInt(8+fall*4),8,40),.3f);
            swim21Surf=level;
            Swim21Enter(Mathf.Clamp(fall*.18f,0,Mathf.Max(0,depth-.45f)));
            swim21Rising=true;                     // a fall bobs back up by itself
            return true;
        }
        // After every step of the mover on its own feet: does the water take over?
        void Swim21Watch(float dt){
            if(!Swim21On||m10State!=M10.Ground&&m10State!=M10.Land&&m10State!=M10.Stagger&&m10State!=M10.Roll)return;
            float deep=Swim21Immersion();
            bool river=deep>.045f&&deep<Swim21Float&&town.FortWater(player,out _);
            FortSteps(dt,river?deep:0,m10Y+deep);
            if(river||deep<=.08f)return;
            float level=m10Y+deep;
            if(deep>=Swim21Float){swim21Surf=level;Swim21Enter(0);Swim21Splash(player,level,8,.3f);return;}
            float speed=m10Vel.magnitude;
            if(speed<.25f)return;
            swim21Stroke+=dt*Mathf.Max(.8f,speed);
            if(swim21Stroke>.8f){swim21Stroke=0;Swim21Splash(player,level,deep<.5f?5:3,.18f);}
        }
        void Swim21Splash(Vector2 at,float level,int count,float reach,bool foot=false){
            swim21Splashes++;
            swim21Rings[swim21Next]=new Swim21Ring{at=at,level=level,born=swim21Clock,foot=foot};
            swim21Next=(swim21Next+1)%swim21Rings.Length;
            if(Valley.Headless)return;
            if(!foot&&kitSpray18!=null&&OnSpray18)kitSpray18.Swim21Splash(new Vector3(at.x,level,-at.y),count,count>10?.3f:.14f,reach);
            // Wading sounds follow the planted shoe, swimming follows the splash.
            if(!foot&&reach>=.2f)townAudio?.Swim21Step(at.x,at.y,count>10?9:-2);
        }

        // ------------------------------------------------------------ swimming
        void Swim21Swim(float dt){
            if(floor!=null||!Swim21Level(player,out float level)){Swim21Out();return;}
            swim21Surf=level;swim21Since+=dt;
            float bed=Move10Base(player),depth=level-bed;
            if(depth<Swim21Stand&&swim21Dive<.25f){Swim21Out();return;}
            // Down while the button is held, up on Space, and otherwise a slow drift upwards.
            bool down=I1Held(Cmd.Interact)||I1Held(Cmd.Dive);
            // Out of air (or out cold): up, and the dive key counts for nothing until it has been let go.
            if(!down)swim21Gasping=false;
            if(street13Outcome!=0||swim21Breath<=-4)swim21Gasping=true;
            if(swim21Gasping){down=false;swim21Rising=true;}
            else if(down)swim21Rising=false;
            float most=Mathf.Clamp(depth-.35f,0,1.8f);
            swim21Dive=Mathf.Clamp(swim21Dive+dt*(down?.9f:swim21Rising?-1.3f:-.12f),0,most);
            if(swim21Dive<=0)swim21Rising=false;
            float want=Mathf.Max(bed,level-Swim21Body-swim21Dive);
            m10Y=Mathf.Max(bed,Mathf.MoveTowards(m10Y,want,dt*1.6f));
            // Across, after the camera like walking.
            var input=m10InDir;
            bool pushing=input.sqrMagnitude>.01f;
            bool sprint=pushing&&m10InRun&&swim21Dive<=.35f&&swim21Wind>0;
            float speed=!pushing?0:swim21Dive>.35f?Swim21Under:sprint?Swim21Fast:Swim21Slow;
            if(sprint)swim21Wind=Mathf.Max(0,swim21Wind-dt);
            m10Vel=Vector2.MoveTowards(m10Vel,input*speed,dt*(pushing?2.4f:1.6f));
            if(pushing)bodyAngle+=Angle(bodyAngle,Heading(input))*Mathf.Min(1,dt*5);
            float moved=Swim21Travel(m10Vel*dt,level,out bool barred);
            swim21Barred=barred?.6f:swim21Barred-dt;
            swim21Stuck=pushing&&moved<speed*dt*.15f?swim21Stuck+dt:0;
            swim21Offer-=dt;
            // Is there a bank or a dock within reach?
            swim21Look-=dt;
            if(swim21Look<=0){
                swim21Look=.3f;
                swim21CanClimb=swim21Dive<.1f&&Swim21Climb(pushing?input:Direction(bodyAngle),out _,out _,out _,out _);
            }
            if(swim21Stuck>1.5f){
                swim21Stuck=0;
                if(!Swim21Climb(input,out _,out _,out _,out _))swim21Offer=5;
            }
            if(m10Buffer>0){
                m10Buffer=0;
                if(swim21Dive>.08f)swim21Rising=true;
                else if(Swim21Climb(pushing?input:Direction(bodyAngle),out var f,out var edge,out var to,out float top)){
                    Swim21Splash(player,level,12,.35f);
                    Move10Start(M10.Mantle,f,edge,top,to,top,1.45f,.3f);m10Mantles++;
                    return;
                }else if(swim21Offer>0){Swim21Scramble();return;}
                else if(swim21Barred>0)swim21Offer=5;
            }
            // Ripples from the arms, or from treading.
            swim21Stroke+=dt*(pushing?sprint?1.7f:1.2f:.55f);
            if(swim21Stroke>1){swim21Stroke=0;if(swim21Dive<.35f)Swim21Splash(player,level,pushing?sprint?7:3:0,.55f);}
        }
        float Swim21Travel(Vector2 move,float level,out bool barred){
            barred=false;
            float length=move.magnitude,covered=0;
            if(length<1e-5f)return 0;
            int n=Mathf.Max(1,Mathf.CeilToInt(length/.05f));
            var part=move/n;
            for(int k=0;k<n;k++){
                bool moved=false;
                for(int a=0;a<5&&!moved;a++){
                    var way=a==0?part:Move10Turn(part,m10Rounds[a])*Mathf.Cos(m10Rounds[a]);
                    var p=Move10Slide(player,way,Mathf.Max(m10Y,level-Swim21Stand),M10Step,out bool hit);
                    if(hit&&a==0)barred=true;
                    if((p-player).sqrMagnitude<part.sqrMagnitude*.02f)continue;
                    // A bank that stands out of the water, a dock, a wall of the town.
                    if(Move10Base(p)>level+.05f||!Move10Legal(p,m10Y)||Move10House(p,.16f)){barred=true;continue;}
                    covered+=(p-player).magnitude;player=p;moved=true;
                }
                if(!moved)break;
            }
            return covered;
        }
        // Back on the feet: shallow enough to stand.
        void Swim21Out(){
            m10State=M10.Ground;m10Time=0;m10Vy=0;
            m10Y=Move10Top(player,Move10Base(player),Move10Base(player)+.3f,.05f);
            Swim21Reset();
        }
        // Something up to 1.2 m above the water, within an arm's reach and a bit, with room to stand on it.
        bool Swim21Climb(Vector2 face,out Vector2 f,out Vector2 edge,out Vector2 to,out float top){
            f=face.sqrMagnitude>.01f?face.normalized:Direction(bodyAngle);edge=to=player;top=0;
            float level=swim21Surf;
            var ahead=f;
            for(int turn=0;turn<3;turn++){
                f=Move10Turn(ahead,m10Rounds[turn]*1.3f);
                for(float d=.2f;d<=1.5f;d+=.1f){
                    var q=player+f*d;
                    if(Move10Wall(q,level-.2f)||Move10Base(q)>level+Swim21Ledge+.02f)break;
                    float h=Move10Top(q,level,level+Swim21Ledge+.02f,.05f);
                    if(h<level-.3f)continue;
                    for(float inset=.4f;inset>=.19f;inset-=.1f){
                        var b=player+f*(d+inset);
                        float y=Move10Top(b,level,level+Swim21Ledge+.02f,.04f);
                        if(y<level-.3f||!Move10Room(b,y)||!Move10Path(player,b,level-.2f))continue;
                        edge=q;to=b;top=y;
                        return true;
                    }
                    break;
                }
            }
            f=ahead;
            return false;
        }
        // Never trapped: the nearest dry place a person can stand.
        bool Swim21Dry(out Vector2 at,out float y){
            var from=player;
            for(float r=1.5f;r<600;r+=r<40?1.5f:6){
                int n=r<10?16:r<60?32:64;
                for(int k=0;k<n;k++){
                    var p=from+Direction(k*Mathf.PI*2/n)*r;
                    if(town.Tile(p)==null||Swim21Depth(p)>.02f)continue;
                    Move10Gather(p,4);
                    float h=Move10Base(p);
                    if(h-data.Height(p)>1.5f||data.spans.At(p)!=null||!Move10Room(p,h)||!Move10Open(p,h,.5f))continue;
                    at=p;y=h;Move10Gather(from,5);
                    return true;
                }
            }
            Move10Gather(from,5);
            at=from;y=m10Y;
            return false;
        }
        // A jump of position, not a swim: the mover's step ends here (Move10Step10) and Skills16 skips it.
        void Swim21Scramble(){
            swim21Offer=0;
            if(!Swim21Dry(out var at,out float y)){Tell(Pad16Hints.Either("No dry spot in reach. {Recover} puts you back on the road.","No dry spot in reach. Use Recover on the {Wheel} wheel."),4);return;}
            player=at;
            Move10Begin();
            m10Y=m10ViewY=m10CamY=y;pace=runWeight=0;swim21Jumped=true;swim21Hops++;
            Tell("\"We will never speak of how I got here.\"",3.5f);
        }

        // ------------------------------------------------------------ every frame: breath, cold, wet clothes
#if AMHERST_TESTS
        bool swim21Probed;
#endif
        void Swim21Tick(float dt){
#if AMHERST_TESTS
            if(!swim21Probed){swim21Probed=true;if(testing&&Valley.Has("-swim21Probe"))StartCoroutine(Swim21Probe());else if(testing&&Valley.Has("-swim30Probe"))StartCoroutine(Swim30Probe());}
#endif
            if(!Swim21On||dt<=0)return;
            swim21Clock+=dt;
            float deep=Swim21Immersion();
            bool swimming=Swim21Swimming,under=swimming&&swim21Dive>.35f;
            if(!(swimming&&m10InRun&&m10InDir.sqrMagnitude>.01f))swim21Wind=Mathf.Min(Swim21WindMost,swim21Wind+dt*(swimming?.6f:2));
            bool hurt=street13On&&street13Outcome==0&&walking;
            if(under)swim21Breath-=dt;
            else swim21Breath=Mathf.Min(Swim21Lungs,Mathf.Max(0,swim21Breath)+dt*10);
            if(under&&swim21Breath<=0){
                swim21Drown-=dt;
                if(swim21Drown<=0){swim21Drown=1;if(hurt)Street13Hurt(20,"drowning");}
            }else swim21Drown=0;
            swim21Cold=deep>.6f?swim21Cold+dt:Mathf.Max(0,swim21Cold-dt*3);
            if(swim21Cold<30){swim21Said=false;}
            if(deep>.6f&&swim21Cold>=Swim21Complain&&!swim21Said){
                swim21Said=true;swim21Lines++;
                Tell("\"Mid-October. Whose idea was mid-October?\"",4.5f);
            }
            if(deep>.6f&&swim21Cold>=Swim21Hurting){
                swim21Chill-=dt;
                if(swim21Chill<=0){
                    swim21Chill=3;swim21Lines++;
                    if(swim21Lines%5==2)Tell("\"I can't feel my opinions. Getting out.\"",4);
                    // Mild: a point every three seconds, and the cold alone never finishes anyone off.
                    if(hurt&&street13Health>15){street13Health-=1;street13Calm=0;}
                }
            }else swim21Chill=0;
            Swim21Clothes(deep,dt);
        }

        // Wet clothes are darker, the way wet road is, and dry over a minute and a half.
        SkinnedMeshRenderer swim21Skin;Color[] swim21Tints;bool[] swim21Tinted;MaterialPropertyBlock swim21Block;
        int swim21Shade,swim21Dressed=-1;
        void Swim21Clothes(float deep,float dt){
            swim21Wet=deep>.4f?1:Mathf.Max(0,swim21Wet-dt/90);
            int shade=Mathf.CeilToInt(swim21Wet*8);
            if(shade==swim21Shade&&(shade==0||swim21Dressed==traveler)||activePerson==null)return;
            var skin=activePerson.person.skin;
            if(skin==null)return;
            if(skin!=swim21Skin){
                if(swim21Skin!=null)Swim21Tint(0);
                swim21Skin=skin;
                var materials=skin.sharedMaterials;
                swim21Tints=new Color[materials.Length];swim21Tinted=new bool[materials.Length];
                for(int i=0;i<materials.Length;i++)if(materials[i]!=null&&materials[i].HasProperty("_BaseColor")){
                    swim21Tinted[i]=true;swim21Tints[i]=materials[i].GetColor("_BaseColor");
                }
            }
            swim21Shade=shade;swim21Dressed=traveler;
            Swim21Tint(shade/8f);
        }
        void Swim21Tint(float wet){
            swim21Block??=new MaterialPropertyBlock();
            for(int i=0;i<swim21Tints.Length;i++){
                if(!swim21Tinted[i])continue;
                if(wet<=0){swim21Skin.SetPropertyBlock(null,i);continue;}
                swim21Block.SetColor("_BaseColor",swim21Tints[i]*Color.Lerp(Color.white,new Color(.66f,.70f,.74f),wet));
                swim21Skin.SetPropertyBlock(swim21Block,i);
            }
        }

        // ------------------------------------------------------------ HUD
        void Swim21Hud(){
            if(!Swim21On||!walking||inspecting)return;
            bool swimming=Swim21Swimming;
            if(swimming&&lens.transform.position.y<swim21Surf)Fill(0,0,W,H,new Color(.02f,.11f,.12f,.55f));
            // Rings spreading on the surface.
            for(int i=0;i<swim21Rings.Length;i++){
                var ring=swim21Rings[i];
                float age=swim21Clock-ring.born;
                if(ring.born<=0||age>1.4f||age<0)continue;
                if(ring.foot&&age>1)continue;
                var c=Milk;c.a=ring.foot?.29f*(1-age):.42f*(1-age/1.4f);
                float radius=ring.foot?.11f+.52f*age:.62f+.8f*age;
                // From outside the shoulders: this is drawn over the swimmer.
                for(int k=0;k<60;k++){
                    float a=k*(2*Mathf.PI/60);
                    var p=ring.at+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                    if(ring.foot&&town.FortGround(p)>=ring.level)continue;
                    Circle(SkipPixel(p,ring.level+.012f),.9f,c,dot);
                }
            }
            if(!swimming)return;
            if(swim21Breath<Swim21Lungs-.05f){
                float part=Mathf.Clamp01(swim21Breath/Swim21Lungs);
                Fill(W*.5f-102,H-91,204,9,Ink);
                Fill(W*.5f-100,H-89,200*part,5,part<.25f?Gold:Mint);
            }
            string prompt=swim21Offer>0?Pad16Hints.Either("{JumpBrake} Climb out at the nearest dry spot","{Jump} Climb out at the nearest dry spot"):
                swim21Dive>.08f?Pad16Hints.Either("{JumpBrake} Come up","{Jump} Come up"):
                swim21CanClimb?Pad16Hints.Either("{JumpBrake} Climb out","{Jump} Climb out"):
                swim21Since<7?Pad16Hints.Either("Hold {Interact} Dive","Hold {Talk} Dive"):null;
            if(prompt==null)return;
            Fill(W*.5f-190,H-135,380,36,Ink);Fill(W*.5f-190,H-135,3,36,Gold);
            Center(Pad16.Text(prompt),W*.5f-190,H-135,380,36,15,Milk,bold);
        }
    }
}
