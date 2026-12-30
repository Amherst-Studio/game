using UnityEngine;
using static Amherst.WorldData;
using V2=System.Numerics.Vector2;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Weight134Body Weight134Motion;
        Weight134Ground Weight134Floor;
        Vector2 Weight134Rounding,Weight134Sample,Weight134Ahead;
        float Weight134Stick,Weight134TurnGoal,Weight134Stride;
        int Weight134Traveler,Weight134Plant;
        bool Weight134Look,Weight134Below;
        float Weight134Noise=>Weight134OnFoot?Weight134Floor.Shoe.Noise:1;
        bool Weight134OnFoot=>Move10Active&&m10State==M10.Ground&&Weight134Motion.Mass>0&&rooms19Room==null;

        static V2 Weight134Map(Vector2 p)=>new V2(p.x,p.y);
        static Vector2 Weight134World(V2 p)=>new Vector2(p.X,p.Y);

        void Weight134Reset(){
            Weight134Motion=default;
            Weight134Stride=0;
            Weight134Rounding=default;
            Weight134Look=false;
            Weight134Plant=-1;
        }

        void Weight134Begin(){
            // Use the same scale as the retargeted legs. Mass is estimated from build and stature.
            float scale=traveler==0||activePerson==null?1:activePerson.stepSize48/Stature27.HeroImport;
            float height=Mathf.Clamp(Stature27.Hero*scale,1.52f,1.99f);
            float mass=(activePerson!=null&&activePerson.person.female?22.8f:24f)*height*height;
            Weight134Traveler=traveler;
            int foot=folk9Right.Planted&&!folk9Left.Planted?1:-1;
            Weight134Motion.Reset(bodyAngle,Weight134Map(m10Vel),mass,height,foot);
            Weight134Plant=-1;
            Weight134Rounding=default;
        }

        Weight134Surface Weight134Under(Vector2 p){
            if(rooms19Room!=null)return Home80(rooms19Room.room)?Weight134Surface.Wood:Weight134Surface.Tile;
            if(BoltwoodBelow||floor!=null)return Weight134Surface.Concrete;
            if(FrontDeck(p)>.02f||Neighborhood.AtFootbridge(p)||Shelter28Lift(p)>.02f)return Weight134Surface.Wood;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.source!=Solid8Source.Car&&s.source!=Solid8Source.Rail)continue;
                if(Move10Near56(s,p,.08f)&&s.Distance(p,out _)<=.08f&&Mathf.Abs(Move10Height(s,p)-m10Y)<.09f)
                    return Weight134Surface.Metal;
            }
            bool wet=Valley.Wet>=.45f||season22!=null&&season22.water>=.45f;
            return GroundKind(p) switch{
                Valley.Ground.Concrete=>Weight134Surface.Concrete,
                Valley.Ground.Wood=>Weight134Surface.Wood,
                Valley.Ground.Grass=>wet?Weight134Surface.WetGrass:Weight134Surface.Grass,
                Valley.Ground.Forest=>Weight134Surface.Forest,
                Valley.Ground.Dirt=>wet?Weight134Surface.Mud:Weight134Surface.Gravel,
                Valley.Ground.Sand=>Weight134Surface.Sand,
                Valley.Ground.Water=>Weight134Surface.Water,
                _=>wet?Weight134Surface.WetAsphalt:Weight134Surface.Asphalt
            };
        }

        void Weight134SampleGround(Vector2 way){
            ref var body=ref Weight134Motion;
            if(Weight134Plant==body.Steps&&Weight134Below==BoltwoodBelow&&
                (player-Weight134Sample).sqrMagnitude<.22f*.22f&&Vector2.Dot(Weight134Ahead,way)>.95f)return;
            Weight134Sample=player;
            Weight134Ahead=way;
            Weight134Plant=body.Steps;
            Weight134Below=BoltwoodBelow;
            // Probe both halves of the upcoming step to distinguish a curb from an even grade.
            float span=Mathf.Clamp(.38f+body.Speed*.07f,.38f,.78f);
            float mid=Move10Top(player+way*(span*.5f),m10Y,m10Y+M10Step,.04f)-m10Y;
            float rise=Move10Top(player+way*span,m10Y,m10Y+M10Step,.04f)-m10Y;
            bool edge=mid<-.46f||rise<-.46f;
            float grade=edge?0:Mathf.Clamp(rise/span,-.42f,.42f);
            float lip=edge||Mathf.Abs(mid*2-rise)<.035f?0:Mathf.Clamp(Mathf.Max(mid,rise-mid),-.22f,.26f);
            var shoe=player+Vector2.ClampMagnitude(Weight134World(body.Anchor-body.Center),.43f);
            Weight134Floor=new Weight134Ground(Weight134Under(shoe),Weight134Map(way*grade),lip,edge);
        }

        Vector2 Weight134Move(float dt,Vector2 input,bool pushing){
            ref var body=ref Weight134Motion;
            if(body.Mass==0||traveler!=Weight134Traveler||Weight134World(body.Velocity)!=m10Vel)Weight134Begin();
            // Aiming and scripted actions may already have turned the chest toward a target.
            if(Mathf.Abs(Angle(body.Yaw,bodyAngle))>.0001f){body.Yaw=bodyAngle;body.YawRate=0;}
            float radius=move10Scripted?(input.sqrMagnitude<.9999f?input.magnitude:0):Weight134Stick;
            float demand=m10InRun?M10SprintSpeed*Skills16.SprintBoost:m10InJog||radius>0?M10JogSpeed:M10WalkSpeed;
            if(radius>0)demand*=radius;
            bool fighting=street13Swing>=0||fight30Stomp>=0||street13SinceSwing<.65f;
            bool strafe=guns27Aiming||fighting;
            if(guns27Aiming)demand=Mathf.Min(demand,Gun132Pace);
            if(fighting)demand=Mathf.Min(demand,M10JogSpeed);
            demand=Hoops21Host.Hoops21Speed(demand*shelter28Pace)*Swim21Drag();
            bool turn=Weight134Look&&!pushing&&!strafe&&!Anim125Directed;
            Weight134Look=false;
            float goal=pushing?Heading(input):turn?Weight134TurnGoal:bodyAngle;
            Vector2 way=body.Speed>.65f?m10Vel.normalized:Direction(goal);
            Weight134SampleGround(way);
            var request=new Weight134Request(goal,pushing?demand:0,strafe,turn);
            int steps=body.Steps;
            float phase=body.Phase;
            Vector2 delta=Weight134World(body.Advance(dt,request,Weight134Floor));
            Weight134Stride=Mathf.Max(0,body.Steps-steps+body.Phase-phase)*.5f;
            m10Vel=Weight134World(body.Velocity);
            bodyAngle=body.Yaw;
            return delta.sqrMagnitude>0?delta+Weight134Rounding:default;
        }

        void Weight134Resolve(Vector2 move,Vector2 actual,float dt,bool hit){
            // Store submillimeter map rounding only. Never spend lost wall travel on the next frame.
            Weight134Rounding=hit||move==default?default:Vector2.ClampMagnitude(move-actual,.001f);
            if(!hit)return;
            Weight134Motion.React(Weight134Map(move),Weight134Map(actual),dt);
            m10Vel=Weight134World(Weight134Motion.Velocity);
            Weight134Plant=-1;
        }

        float Weight134Lift(int foot,float grip){
            ref var b=ref Weight134Motion;
            if(!b.Active||b.Support==foot)return 0;
            float swing=Mathf.Sin(b.Phase*Mathf.PI);
            return (1-grip)*swing*swing*Mathf.Min(.11f,b.Lift);
        }

        Vector3 Weight134Hip(Transform root){
            // Keep the new weight shift out of the previous clip's handoff error.
            return root.right*Weight134Motion.Shift-Vector3.up*Weight134Motion.Drop;
        }

        void Weight134Load(CastRig rig,Transform root,ref Move132Load load){
            ref var body=ref Weight134Motion;
            // The grade is already included in the body's pitch.
            load.lean=body.Lean-load.grade*(load.grade>0?16:10);
            Quaternion bank=Quaternion.AngleAxis(-body.Bank*.55f,root.forward);
            rig.spine.rotation=bank*rig.spine.rotation;
            rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(bank),.8f)*rig.head.rotation;
            if(body.Spread>.001f&&!Anim125Directed){
                rig.left.upper.rotation=Quaternion.AngleAxis(-body.Spread*44,root.forward)*rig.left.upper.rotation;
                rig.right.upper.rotation=Quaternion.AngleAxis(body.Spread*44,root.forward)*rig.right.upper.rotation;
            }
        }

        bool Weight134HoldEdge(Vector2 part){
            if(!Weight134OnFoot||m10Vel.sqrMagnitude>=2.2f*2.2f)return false;
            // Deliberate movement can still lower to a ledge or enter the water.
            return m10InDir.sqrMagnitude<=.01f||Vector2.Dot(m10InDir.normalized,part.normalized)<.65f;
        }
    }
}
