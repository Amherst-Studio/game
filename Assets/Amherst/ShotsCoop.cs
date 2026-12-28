using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const double Coop29RewindSeconds=.6;
        const float Coop29BodyMargin=.25f;

#if AMHERST_TESTS
        int coop29TestSigns,coop29TestFlashes;
        void Coop29TestAim(int seat,bool head){
            var g=coop16Guests[seat];
            if(!g.track.Sample(Coop16Now,out var foot,out _)){Coop16Check(false,"victim has a track");return;}
            var eye=Guns27Muzzle;
            var camera=lens.transform;
            var old=camera.position;var turn=camera.rotation;
            camera.SetPositionAndRotation(eye,Quaternion.LookRotation(foot+Vector3.up*(head?1.62f:1.1f)-eye));
            guns27Aiming=true;arms29Bloom=0;
            try{Guns27Shoot(.016f);}
            finally{camera.SetPositionAndRotation(old,turn);guns27Aiming=false;}
        }
        // All peers, including a headless authority, use the same barriers. A
        // third player observes from the side and must never receive the harm.
        IEnumerator Coop29ShotsProbe(bool lead){
            bool body=!coop16ServerOn;
            bool victim=body&&!lead&&(coop16Duo>0||Coop16Me<2);
            int other=body?Coop16Other():-1;
            int stage=2;
            if(body){
                Coop16OnRoad(coop16Town,0);
                guns27Along=Direction(heading);
                guns27Spot=player+guns27Along*(lead?0:victim?8:-15);
                yield return Coop16Wait(3);
                Guns27Stand();parked=player-guns27Along*25;
                Arms29Give(7,60);
                if(lead)Arms29Draw(7);else Arms29Draw(0);
                street13Health=100;
            }
            yield return Coop16Wait(4);
            yield return Coop16Stage(stage++);
            if(body)Coop16Check(Guns27Live&&Feet13&&(!lead||Guns27Out),"on foot with live weapons");
            int cash=StreetCash,own=arms29Own,knocked=street13KnockOuts;
            int signs=coop29TestSigns,flashes=coop29TestFlashes;
            if(victim)coop16Menu=true;
            yield return Coop16Wait(.6f);
            yield return Coop16Stage(stage++);
            if(lead)Coop29TestAim(other,false);
            yield return Coop16Wait(.7f);
            yield return Coop16Stage(stage++);
            if(body)Coop16Check(street13Health==100&&coop29TestSigns==signs,"menu protects victim, no sign");
            if(victim)coop16Menu=false;
            yield return Coop16Wait(.8f);
            for(int i=1;i<=3;i++){
                yield return Coop16Stage(stage++);
                if(lead)Coop29TestAim(other,false);
                yield return Coop16Wait(.6f);
                yield return Coop16Stage(stage++);
                if(lead)Coop16Check(coop29TestSigns==signs+i,"confirmed body shot "+i,"signs "+(coop29TestSigns-signs));
                if(victim){
                    Coop16Check(i<3?Mathf.Abs(street13Health-(100-i*40))<1:street13KnockOuts==knocked+1&&coop29KnockedBy==other,
                        "pistol health after "+i,street13Health.ToString("F1"));
                    Coop16Check(coop29TestFlashes>=flashes+i,"remote flash "+i);
                }else if(body)Coop16Check(street13Health==100,"no collateral damage");
            }
            if(victim){
                yield return Coop16Until(()=>street13Outcome==0,10);
                Coop16Check(coop16Waited&&street13Health==100&&arms29Own==own&&
                    StreetCash==cash-Mathf.Min(Street13KoMost,Mathf.RoundToInt(cash*Street13KoShare)),
                    "clinic, normal fee, kept weapons","cash "+StreetCash);
                Guns27Stand();
            }
            if(lead)Coop16Check(StreetCash==cash,"shooter receives no money");
            yield return Coop16Stage(stage++);
            yield return Coop16Wait(.6f);
            signs=coop29TestSigns;
            if(lead)Coop29TestAim(other,true);
            yield return Coop16Wait(.6f);
            if(body)Coop16Check(street13Health==100&&coop29TestSigns==signs,"protected after waking");
            yield return Coop16Wait(3);
            yield return Coop16Stage(stage++);
            if(lead)Coop29TestAim(other,true);
            yield return Coop16Wait(.7f);
            if(victim)Coop16Check(street13KnockOuts==knocked+2,"one head shot");
            if(lead)Arms29Draw(0);
            yield return Coop16Wait(6);
            // At four metres even the outer shotgun pellets land on the torso.
            // The receiver checks actual damage and one knockout per lethal shot.
            if(victim)guns27Spot-=guns27Along*4;
            foreach(int row in new[]{8,11,9,10}){
                if(victim){
                    yield return Coop16Until(()=>street13Outcome==0&&!Coop29Safe(Coop16Me),18);
                    Coop16Check(coop16Waited,"ready for "+Arms29.Rows[row].name);
                    Guns27Stand();street13Health=100;
                }
                if(lead){Arms29Give(row,Arms29.Rows[row].pickup);Arms29Draw(row);}
                yield return Coop16Stage(stage++);
                yield return Coop16Wait(.8f);
                signs=coop29TestSigns;knocked=street13KnockOuts;
                if(lead){
                    Coop16Check(arms29Held==row,"draw "+Arms29.Rows[row].name);
                    if(arms29Held==row)Coop29TestAim(other,false);
                }
                yield return Coop16Wait(.8f);
                if(lead)Coop16Check(coop29TestSigns==signs+1,"one verdict for "+Arms29.Rows[row].name);
                if(victim){
                    float harm=Arms29.Harm(row,4,false)*Arms29.Rows[row].pellets;
                    Coop16Check(harm>=100?street13KnockOuts==knocked+1:Mathf.Abs(100-street13Health-harm)<1,
                        "body damage from "+Arms29.Rows[row].name,"health "+street13Health);
                }
                yield return Coop16Stage(stage++);
            }
            if(victim){
                yield return Coop16Until(()=>street13Outcome==0&&!Coop29Safe(Coop16Me),18);
                guns27Spot-=guns27Along*2.8f;Guns27Stand();
            }
            yield return Coop16Stage(stage++);
            yield return Coop16Wait(2);
            foreach(int row in new[]{0,3,4,2,1,5,6}){
                if(lead){Arms29Give(row,0);Arms29Draw(row);}
                if(victim){Guns27Stand();street13Health=100;}
                yield return Coop16Wait(.75f);
                yield return Coop16Stage(stage++);
                if(lead){bodyAngle=Heading(coop16Guests[other].map-player);street13Combo=1;Street13Land();}
                yield return Coop16Wait(.65f);
                if(victim)Coop16Check(Mathf.Abs(100-street13Health-Arms29.Rows[row].harm)<1,
                    "melee row "+row,"health "+street13Health);
                yield return Coop16Stage(stage++);
                if(victim){
                    yield return Coop16Until(()=>!Move10Limp&&!Coop29Safe(Coop16Me),18);
                    Coop16Check(coop16Waited,"stood up and eligible again");
                }
                yield return Coop16Stage(stage++);
            }
            if(body)Arms29Draw(0);
        }
#endif
    }
}
