#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -street13Probe (with -amherstTest -detail): the crime loop, played by script.
// "PROBE PASS <what>" or "PROBE FAIL <what> <numbers>", then the player quits.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int street13Fails;

        void Street13Check(bool ok,string what,string numbers){
            if(!ok)street13Fails++;
            Debug.Log(ok?"PROBE PASS "+what:"PROBE FAIL "+what+" "+numbers);
        }
        IEnumerator Street13Tap(Key key){
            castTaps.Add(key);yield return null;castTaps.Remove(key);yield return null;
        }
        static IEnumerator Street13Wait(float seconds){
            for(float t=0;t<seconds;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
        }
        // The probe runs on its own object, so that stopping the stock test drive does not stop it.
        sealed class Street13Runner:MonoBehaviour{
            public void Begin(Homecoming game)=>StartCoroutine(game.Street13Probe());
        }
        partial void Street13ProbeBegin()=>gameObject.AddComponent<Street13Runner>().Begin(this);
        IEnumerator Street13Probe(){
            float t;
            while(!ready)yield return null;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;

            // The longest straight stretch of a through road, level and off the bridges.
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
            var across=new Vector2(-along.y,along.x);
            var spot=from+along*8+across*1.6f;
            Teleport(from-along*2,Heading(along));
            yield return Street13Wait(3);

            // 1. Take a parked car and drive it 100 m.
            var slot=new ParkedSlot{map=spot,forward=along,type=2,paint=3,roll=0,length=Valley.CarLength[2],width=Valley.CarWidth[2],
                pose=Matrix4x4.TRS(data.spans.Position(spot,null,.012f),data.spans.Rotation(spot,Heading(along),null),Vector3.one)};
            street13Left.Add(slot);
            var own=player-along*14;
            ParkPhysics();parked=own;parkedHeading=Heading(along);
            walking=true;player=lastPose=spot+across*(slot.width*.5f+.8f);speed=0;
            yield return Street13Wait(.5f);
            own=parked;
            yield return Street13Tap(Key.F);
            Street13Check(StreetInOtherCar&&!walking,"took a parked car",$"other={street13Other} walking={walking}");
            float driven=0,time=0;var last=player;
            while(driven<100&&time<60){
                traffic.Clear();
                float ahead=Vector2.Dot(player-from,along);
                var aim=from+along*(ahead+14)+across*1.6f;
                float off=Angle(heading,Heading(aim-player));
                castHeld.Clear();
                if(speed<9)castHeld.Add(Key.W);
                if(off>.03f)castHeld.Add(Key.D);else if(off<-.03f)castHeld.Add(Key.A);
                yield return null;
                time+=Mathf.Min(.066f,Time.deltaTime);driven+=Vector2.Distance(player,last);last=player;
                street13Health=Street13MaxHealth;
            }
            Street13Check(driven>=100,"drove the taken car 100 m",$"driven={driven:F0} time={time:F0} road={longest:F0}");
            castHeld.Clear();castHeld.Add(Key.Space);
            for(t=0;t<10&&Mathf.Abs(speed)>.5f;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            castHeld.Clear();
            yield return Street13Tap(Key.F);
            yield return Street13Wait(.5f);
            Street13Check(walking&&!StreetInOtherCar&&(parked-own).sqrMagnitude<1,"left it, own car where it was",
                $"walking={walking} other={street13Other} moved={Vector2.Distance(parked,own):F1}");

            // 2. A witnessed jab staggers the target and earns one star.
            StreetSetStars(0);
            for(t=0;t<8&&!(folkReady&&Rag10On);t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            Folk victim=null;
            if(folkReady){
                var face=Direction(bodyAngle);
                for(int i=0;i<folks.Length;i++)if(folks[i].alive&&(folks[i].map-player).sqrMagnitude<64)FolkRemove(i);
                int a=FolkSlot();
                if(a>=0){victim=FolkMake(a,player+face*1.1f,bodyAngle+Mathf.PI);victim.pinned=true;victim.jogger=false;victim.wear&=unchecked((ushort)~Child22);}
                int b=FolkSlot();
                if(b>=0){var witness=FolkMake(b,player-face*9,bodyAngle);witness.pinned=true;}
            }
            yield return Street13Wait(.4f);
            int id=victim!=null?victim.id:-1;
            yield return Street13Tap(Key.Z);
            yield return Street13Wait(.5f);
            bool caught=victim!=null&&victim.alive&&victim.id==id&&victim.rag==null&&victim.hit132!=null;
            Street13Check(caught,"a punch makes the person stagger",$"folk={folkReady} ragdoll={Rag10On}");
            Street13Check(StreetStars==1,"seen punch is one star",$"stars={StreetStars}");

            // 3. Police arrive within 40 s at two stars.
            StreetSetStars(2);
            float arrive=-1,closest=1e9f;
            int arrests=street13Arrests;
            // Game seconds, as the police get them: a slow frame moves them .066 s at most.
            for(t=0;t<40&&arrive<0;t+=Mathf.Min(.066f,Time.deltaTime)){
                yield return null;
                street13Health=Street13MaxHealth;
                foreach(var c in street13Cops)if(c.on)closest=Mathf.Min(closest,Vector2.Distance(c.map,player));
                if(closest<30||street13Arrests>arrests)arrive=t;
            }
            Street13Check(arrive>=0,"police arrive within 40 s",$"closest={closest:F0}");

            // 4. Stand still: arrest, stars cleared.
            var before=player;
            for(t=0;t<45&&street13Arrests==arrests;t+=Mathf.Min(.066f,Time.deltaTime)){yield return null;street13Health=Street13MaxHealth;}
            for(t=0;t<6&&street13Outcome!=0;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            int officers=0;foreach(var o in street13Officers)if(o.on)officers++;
            Street13Check(street13Arrests>arrests&&StreetStars==0,"arrest clears the stars",
                $"arrests={street13Arrests-arrests} stars={StreetStars} officers={officers} moved={Vector2.Distance(before,player):F0}");

            // 5. Knocked out: woken at the clinic, poorer.
            Teleport(from+along*20,Heading(along));
            yield return Street13Wait(1);
            StreetPay(1000,"probe");
            before=player;
            int cash=StreetCash,outs=street13KnockOuts;
            street13Health=0;
            for(t=0;t<8&&(street13KnockOuts==outs||street13Outcome!=0);t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            float moved=Vector2.Distance(before,player);
            float near=Vector2.Distance(player,Street13Nearest(street13Clinics));
            Street13Check(street13KnockOuts==outs+1&&walking&&moved>30&&near<80&&street13Health>0&&StreetCash<cash,
                "knocked out wakes you at the clinic",$"moved={moved:F0} clinic={near:F0} walking={walking} health={street13Health:F0} cash={StreetCash}/{cash}");

            Debug.Log($"AMHERST street13 probe finished, {street13Fails} failed");
            Application.Quit(street13Fails==0?0:3);
        }
    }
}
#endif
