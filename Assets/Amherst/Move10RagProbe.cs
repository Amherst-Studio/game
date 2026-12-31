#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    // -moveProbe -moveRag (-detail): falls of 9 m and hits by a real traffic car
    // with the player going limp. Every case must end standing on a legal spot
    // with the lens never inside anything. Films one hit and one fall.
    public sealed partial class Homecoming
    {
        int m10BadEye,m10LimpFrames;float m10WorstStep;string m10EyeWhy="";

        bool Move10InShape(Vector3 eye){
            var at=Move10Map(eye);
            if(!Move10EyeFree(eye)){m10EyeWhy="ground or house";return true;}
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.Distance(at,out _)<-.02f&&eye.y>s.y0&&eye.y<Move10Height(s,at)){m10EyeWhy=s.source.ToString();return true;}
            }
            return false;
        }
        // From the moment they are limp until they stand again.
        IEnumerator Move10Follow(string name,bool film,bool keys){
            float began=Valley.Time;
            for(int i=0;i<12&&!Move10Limp;i++)yield return null;
            bool went=Move10Limp;
            float thrown=0;var from=player;m10BadEye=0;m10LimpFrames=0;m10SpotShift=0;
            var last=lens.transform.position;float step=0;bool stayedOnFoot=true,hidden=false;
            if(film)Move10SheetBegin();
            var end=new WaitForEndOfFrame();
            int frame=0,after=0;
            while(frame<600&&after<30){
                street13Health=Street13MaxHealth;   // these throws are to be watched to the end, not from the clinic
                if(keys){
                    // Keys held and pressed all the way through: nothing may come of them.
                    castHeld.Clear();castTaps.Clear();
                    if(Move10Limp){castHeld.Add(Key.W);castHeld.Add(Key.LeftShift);if(frame%20==10){castTaps.Add(Key.F);castTaps.Add(Key.Space);}}
                }
                yield return end;
                if(film&&frame%(frame<24?4:17)==0&&move10Cell<Move10Across*2)Move10SheetAdd();
                var eye=lens.transform.position;
                if(went){
                    if(Move10InShape(eye))m10BadEye++;
                    step=Mathf.Max(step,(eye-last).magnitude);
                    if(Move10Limp){m10LimpFrames++;thrown=Mathf.Max(thrown,(player-from).magnitude);if(!walker.gameObject.activeSelf)hidden=true;}
                }
                last=eye;
                stayedOnFoot&=walking;
                if(!Move10Limp)after++;
                frame++;
                yield return null;
            }
            castHeld.Clear();castTaps.Clear();
            if(film)Move10SheetSave(name);
            Move10Gather(player,5);
            float head=activePerson.head.position.y-m10Y;
            bool legal=Move10Legal(player,m10Y)&&!Move10House(player,.1f)&&Move10Open(player,m10Y,.4f)&&!Move10Thin(player,m10Y)
                &&Mathf.Abs(m10Y-Move10Top(player,m10Y,m10Y+.1f,.05f))<.06f;
            bool standing=m10State==M10.Ground&&!Move10Limp&&head>1.3f&&Rag10Count()==0;
            Move10Line(went&&standing&&legal&&stayedOnFoot&&!hidden&&m10BadEye==0&&step<.8f,
                Move10F($"limp {name}: went {went}, thrown {thrown:F1} m, at rest after {m10RestAfter:F1} s, limp {m10LimpFrames/30f:F1} s, stood {standing} (head {head:F2} m) legal {legal}, spot moved {m10SpotShift:F2} m, lens inside something {m10BadEye} frames {(m10BadEye>0?m10EyeWhy:"")}, largest lens step {step:F2} m, on foot throughout {stayedOnFoot}"));
        }
        IEnumerator Move10Fall9(string name,Vector2 at,Vector2 toward,float drift,bool film,bool keys){
            Move10Put(at,Heading(toward));
            for(int i=0;i<20;i++)yield return null;
            int knocks=m10Knocks;
            street13Health=Street13MaxHealth;
            m10State=M10.Air;m10Time=0;m10Vy=0;m10Y+=9;m10Peak=m10Y;m10Vel=toward*drift;
            for(int i=0;i<90&&m10Knocks==knocks;i++)yield return null;
            yield return Move10Follow(name,film,keys);
            m10Vel=default;
        }
        // A lane car running straight and clear, near enough to be driven at will.
        Neighbor Move10LaneCar(){
            Neighbor best=null;float nearest=1e18f;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.deck!=null||c.crash8!=0||c.curving||c.gone||c.speed<2||c.planned&&ToNode(c)<35)continue;
                if(Move10House(c.lane+c.forward*8,1))continue;
                float d=(c.lane-player).sqrMagnitude;
                if(d<nearest){nearest=d;best=c;}
            }
            return best;
        }
        // Stand in front of a traffic car doing 'pace'. face: 0 looking at it, 1 side on, 2 back to it.
        IEnumerator Move10Struck(string name,float pace,int face,float ahead,bool film,Action<bool,Neighbor> done){
            Neighbor c=null;
            for(int tries=0;tries<600&&c==null;tries++){c=Move10LaneCar();if(c==null)yield return null;}
            if(c==null){done(false,null);yield break;}
            var f=c.forward.normalized;
            var p=c.lane+f*(BodyLength(c)*.5f+M10Radius+ahead);
            var looking=face==0?-f:face==1?new Vector2(-f.y,f.x):f;
            Move10Put(p,Heading(looking));m10Safe=p;
            town.Stream(p,true);Solid8Ensure(p,62);
            // Two frames for the town and the camera, with the car still behind them.
            c.speed=0;yield return null;yield return null;
            f=c.forward.normalized;p=c.lane+f*(BodyLength(c)*.5f+M10Radius+ahead);
            Move10Put(p,Heading(looking));m10Safe=p;
            int knocks=m10Knocks;
            c.speed=pace;m10HitWait=0;
            for(int i=0;i<3&&m10Knocks==knocks;i++){yield return null;if(m10Knocks==knocks)c.speed=pace;}
            done(m10Knocks>knocks,c);
        }
        IEnumerator Move10Rags(Vector2 lane,Vector2 way){
            var old=Valley.TrafficCap;
            yield return Move10Visit(lane);FolkClear();
            yield return Move10Fall9("fall 9 m",lane,way,1.5f,true,true);
            var wall=Move10Wall10();
            var shown=Move10ShowWall();
            yield return Move10Fall9("fall 9 m by a wall",wall.centre-wall.dir*.9f,wall.dir,2.5f,false,false);
            Destroy(shown);m10HasBlock=false;
            // Beside a house.
            bool found=false;
            for(int a=0;a<move10Areas.Length&&!found;a++){
                yield return Move10Visit(move10Areas[a]);
                Move10Gather(move10Areas[a],6);
                for(int i=0;i<3000&&!found;i++){
                    var p=move10Areas[a]+new Vector2((Valley.Hash01(i,a+51)-.5f)*80,(Valley.Hash01(i,a+57)-.5f)*80);
                    var dir=Direction(Valley.Hash01(i,a+61)*6.28f);
                    if(!Move10House(p+dir*.9f,0)||Move10House(p,.45f)||town.Blocked(p,.35f))continue;
                    found=true;
                    yield return Move10Fall9("fall 9 m next to a house",p,dir,2.5f,false,false);
                }
            }
            if(!found)Move10Line(false,"no house found to fall beside");
            found=false;
            for(int a=0;a<move10Areas.Length&&!found;a++){
                yield return Move10Visit(move10Areas[(a+2)%move10Areas.Length]);
                var centre=player;
                for(int i=0;i<4000&&!found;i++){
                    var p=centre+new Vector2((Valley.Hash01(i,a+71)-.5f)*120,(Valley.Hash01(i,a+73)-.5f)*120);
                    var down=new Vector2(data.Height(p-new Vector2(1,0))-data.Height(p+new Vector2(1,0)),data.Height(p-new Vector2(0,1))-data.Height(p+new Vector2(0,1)))*.5f;
                    if(down.magnitude<.18f||town.Blocked(p,.5f)||Move10House(p,1.5f))continue;
                    found=true;
                    Debug.Log(Move10F($"AMHERST move10 slope {down.magnitude:F2} m a metre at ({p.x:F0},{p.y:F0})"));
                    yield return Move10Fall9("fall 9 m on a slope",p,down.normalized,2,false,false);
                }
            }
            if(!found)Move10Line(false,"no slope found");
            // Traffic.
            Valley.TrafficCap=14;
            yield return Move10Visit(new Vector2(-389.5f,1575));FolkClear();
            for(int i=0;i<240;i++)yield return null;
            string[] faces={"front","side","rear"};
            foreach(float pace in new[]{8f,15f})for(int face=0;face<3;face++){
                bool hit=false;
                yield return Move10Struck("hit",pace,face,.25f,false,(h,c)=>hit=h);
                Move10Line(hit&&m10LastKnock=="car",Move10F($"traffic car at {pace:F0} m/s from the {faces[face]}: knocked down {hit}, closing {m10LastHit:F1} m/s"));
                if(hit)yield return Move10Follow(Move10F($"car {pace:F0} mps {faces[face]}"),pace==8&&face==1,false);
            }
            // A crawling car only shoves.
            {
                bool hit=true;int shoves=m10Shoves;Neighbor car=null;
                yield return Move10Struck("shove",1.8f,0,.04f,false,(h,c)=>{hit=h;car=c;});
                for(int i=0;i<45;i++)yield return null;
                Move10Line(!hit&&m10Shoves>shoves&&m10State==M10.Ground&&!Move10Limp,Move10F($"crawling car: shoved {m10Shoves-shoves} times, knocked down {hit}, state {m10State}"));
            }
            // Seen in good time, the car stops.
            {
                Neighbor c=null;
                for(int tries=0;tries<600&&(c==null||c.speed<6);tries++){c=Move10LaneCar();yield return null;}
                if(c!=null){
                    var f=c.forward.normalized;
                    var p=c.lane+f*24;
                    Move10Put(p,Heading(-f));
                    int knocks=m10Knocks;float began=c.speed,gap=99;
                    for(int i=0;i<150;i++){yield return null;gap=Mathf.Min(gap,Vector2.Dot(player-c.lane,c.forward)-BodyLength(c)*.5f);}
                    Move10Line(m10Knocks==knocks&&c.speed<.3f&&gap>1,Move10F($"seen 24 m ahead at {began:F1} m/s: car stopped {gap:F1} m short, speed {c.speed:F1}"));
                }else Move10Line(false,"no car to test braking with");
            }
            Valley.TrafficCap=0;
            yield return Move10Visit(lane);
            FolkClear();
            int original=traveler;
            for(int i=0;i<travelers.Length;i++){
                if(i==original)continue;
                Move10Line(travelers[i].steps48.move221Rise!=null,$"traveler {i} transfer ready before switch");
                ChooseTraveler(i);
                Move10Put(lane,Heading(way));
                yield return Move10Frames(20);
                street13Health=Street13MaxHealth;
                if(Move10Knock(Vector3.down,default,default,"fall"))
                    yield return Move10Follow($"traveler {i}",false,false);
                else Move10Line(false,$"traveler {i} could not go limp");
            }
            ChooseTraveler(original);
            Valley.TrafficCap=old;
            Move10Line(m10Forced==0,$"limp {m10Knocks} times, got up {m10Recovered}, shoves {m10Shoves}, staggers {m10Staggers}, spot moved {m10Moved}, held off walls {m10Fenced}, forced {m10Forced}");
        }
    }
}
#endif
