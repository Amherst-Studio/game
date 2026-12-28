#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -guns30Coop (host and guest): the guest buys a shotgun and a box at the store, leaves, draws, aims,
// shoots the host and an officer; the host says what it sees. Then the guest's weapons are saved and loaded,
// and the host draws a bat for the guest to see. Pictures go to AMHERST_OUTPUT.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator Guns30CoopShot(string name){
            yield return new WaitForEndOfFrame();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/coop-"+name+".png");
            yield return null;yield return null;
        }
        // The friend from two sides, as this player's screen has them.
        IEnumerator Guns30Friend(int seat,string name){
            var g=coop16Guests[seat];
            var right=Vector3.Cross(Vector3.up,new Vector3(guns27Along.x,0,-guns27Along.y)).normalized;
            HoldCamera(g.at+right*2.4f+Vector3.up*1.45f,g.at+Vector3.up*1.15f,42);
            yield return Coop16Wait(.5f);
            yield return Guns30CoopShot(name);
            ReleaseCamera();
        }
        // One shot from where the gun is at a point in the world, as Coop29TestAim does at a friend.
        void Guns30Fire(Vector3 at){
            var eye=Guns27Muzzle;var camera=lens.transform;
            var old=camera.position;var turn=camera.rotation;
            camera.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye));
            guns27Aiming=true;arms29Bloom=0;
            try{Guns27Shoot(.016f);}
            finally{camera.SetPositionAndRotation(old,turn);guns27Aiming=false;}
        }
        IEnumerator Guns30CoopProbe(){
            bool host=Coop29Host;
            int other=Coop16Other();
            const int shotgun=9;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            guns27Mouse=InputSystem.AddDevice<Mouse>();guns27Raw=true;
            Coop16OnRoad(coop16Town,0);
            var origin=player;
            guns27Along=Direction(heading);
            var side=new Vector2(-guns27Along.y,guns27Along.x);
            yield return Coop16Wait(3);
            if(host){
                Valley.RequestHour(13,true);
                Guns27Empty();Guns27NoCars();
                guns27Spot=origin+guns27Along*14;Guns27Stand();parked=player-side*30;
            }
            yield return Coop16Wait(2);
            yield return Coop16Stage(2);

            // ---- the guest buys
            if(!host){
                Store30TestEmpty();Store30TestCash(3000);
                yield return Rooms19Host.Live.Guns30Buy(shotgun);
                Coop16Check(Arms29Owns(shotgun)&&arms29Rounds[shotgun]==2*Arms29.Rows[shotgun].pickup,"guest owns the shotgun and a box",
                    $"owned {Arms29Owns(shotgun)} rounds {arms29Rounds[shotgun]} cash {StreetCash}");
                Coop16OnRoad(coop16Town,0);
                guns27Spot=origin;Guns27Stand();parked=player-guns27Along*25;
                yield return Coop16Wait(3);
                Arms29Draw(shotgun);
                yield return Coop16Wait(1);
                Coop16Check(arms29Held==shotgun&&Guns27Out,"guest draws it","held "+arms29Held);
            }
            yield return Coop16Stage(3,400);

            // ---- lowered, as the host sees it
            yield return Coop16Wait(2);
            if(host){
                var p=coop16Guests[other].pose;
                Coop16Check(p.held==Arms29.Rows[shotgun].wire&&p.pose==5&&coop29Aimed[other]<.05f,"host sees the shotgun carried low",
                    $"held {p.held} pose {p.pose} aimed {coop29Aimed[other]:F2}");
                yield return Guns30Friend(other,"host-sees-lowered");
            }
            yield return Coop16Stage(4);

            // ---- aimed
            if(!host)Guns27Buttons(true,false);
            yield return Coop16Wait(2);
            if(host){
                Coop16Check(coop29Aimed[other]>.95f,"host sees it aimed",$"aimed {coop29Aimed[other]:F2} pose {coop16Guests[other].pose.pose}");
                yield return Guns30Friend(other,"host-sees-aim");
            }else{
                yield return Guns30CoopShot("guest-aims");
            }
            yield return Coop16Stage(5);
            if(!host)Guns27Buttons(false,false);

            // ---- the guest shoots the host
            int flashes=coop29TestFlashes,knocked=street13KnockOuts,signs=coop29TestSigns;
            if(host){street13Health=100;}
            yield return Coop16Wait(5);         // grace after the walk back from the store
            yield return Coop16Stage(6);
            if(!host){
                Arms29Give(shotgun,0);
                Coop29TestAim(other,false);
            }
            yield return Coop16Wait(.25f);
            if(host)yield return Guns30CoopShot("host-is-shot");
            yield return Coop16Wait(1);
            yield return Coop16Stage(7);
            if(host){
                Coop16Check(street13Health<100||street13KnockOuts>knocked,"the guest's shot hurts the host",$"health {street13Health:F0} knockouts {street13KnockOuts-knocked}");
                Coop16Check(coop29TestFlashes>flashes,"host sees the flash",(coop29TestFlashes-flashes).ToString());
            }else Coop16Check(coop29TestSigns>signs,"guest gets the hit sign",(coop29TestSigns-signs).ToString());

            // ---- and an officer
            Street13Officer cop=null;
            if(host){
                yield return Coop16Until(()=>street13Outcome==0,15);
                guns27Spot=origin+guns27Along*14+side*9;Guns27Stand();street13Health=100;
                coop16Guests[other].stars=1;coop16Heat[other]=1;
                cop=Guns27Cop(0,origin+guns27Along*7);
            }
            yield return Coop16Wait(3);
            yield return Coop16Stage(8);
            if(!host){
                Street13Officer seen=null;
                yield return Coop16Until(()=>{foreach(var o in street13Officers)if(o!=null&&o.on)seen=o;return seen!=null;},8);
                Coop16Check(seen!=null,"guest sees the officer");
                Coop16Check(arms29Held==shotgun,"guest still holds the shotgun",$"held {arms29Held} body {m10State}");
                if(seen!=null){
                    arms29Mag[shotgun]=Arms29.Rows[shotgun].magazine;
                    Guns30Fire(seen.rig.pelvis.position+Vector3.up*.25f);
                }
            }
            yield return Coop16Wait(2);
            yield return Coop16Stage(9);
            if(host){
                Coop16Check(cop!=null&&(cop.guns27Hurt>0||cop.guns27Dead),"the guest's shot counts on the officer",
                    cop==null?"":$"hurt {cop.guns27Hurt:F0} dead {cop.guns27Dead}");
                coop16Guests[other].stars=0;coop16Heat[other]=0;
                Guns27Empty();Guns27NoCars();
            }

            // ---- the guest's save and load
            if(!host){
                int own=arms29Own,rounds=arms29Rounds[shotgun];
                var store=new Valley.Store();
                Knife20Save(store);Guns27Save(store);
                Store30TestEmpty();
                Knife20Load(store);Guns27Load(store);
                Coop16Check(arms29Own==own&&Arms29Owns(shotgun)&&arms29Rounds[shotgun]==rounds,"guest saves and loads the shotgun",
                    $"own {arms29Own}/{own} rounds {arms29Rounds[shotgun]}/{rounds}");
            }
            yield return Coop16Stage(10);

            // ---- the host's bat, as the guest sees it
            if(host){
                guns27Spot=origin+guns27Along*5;Guns27Stand();parked=player-side*30;
                Arms29Give(2,0);Arms29Draw(2);
            }
            yield return Coop16Wait(3);
            if(!host){
                var p=coop16Guests[other].pose;
                Coop16Check(p.held==Arms29.Rows[2].wire,"guest sees the host's bat","held "+p.held);
                yield return Guns30Friend(other,"guest-sees-bat");
            }
            yield return Coop16Stage(11);
            Coop16Done();
        }
    }

    sealed partial class Rooms19Host
    {
        // In on foot by the door, the shotgun and one box at the counter's screen, out again.
        internal IEnumerator Guns30Buy(int row){
            int i=Index(Store30.Room);
            float end=Time.realtimeSinceStartup+40;
            while(Time.realtimeSinceStartup<end&&!Shops15Host.Store30Ready)yield return null;
            yield return ToDoor(i,0);
            yield return Calls();
            yield return Seconds(1);
            yield return Press(Key.E);
            yield return Settle();
            if(inside==null){Debug.Log("PROBE FAIL coop16 guest walks into the store "+Prompt);yield break;}
            yield return Seconds(2);
            var r=book.rooms[i];
            Act(System.Array.FindIndex(r.actions,a=>a.service=="guns"));
            yield return Seconds(1);
            if(!Shops15Host.Store30Up){Debug.Log("PROBE FAIL coop16 the clerk's screen opens for the guest");yield break;}
            Shops15Host.Store30Submit("buy-"+row);
            yield return Seconds(.3f);
            Debug.Log("AMHERST guns30 clerk: "+Shops15Host.Store30Said);
            Shops15Host.Store30Submit("ammo-"+row);
            yield return Seconds(.3f);
            Debug.Log("AMHERST guns30 clerk: "+Shops15Host.Store30Said);
            yield return Guns30Picture();
            Shops15Host.Rooms19Close();
            yield return Seconds(.6f);
            Leave();
            yield return Settle();
            yield return Seconds(1);
        }
        IEnumerator Guns30Picture(){
            yield return new WaitForEndOfFrame();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/coop-guest-counter.png");
            yield return null;yield return null;
        }
    }
}
#endif
