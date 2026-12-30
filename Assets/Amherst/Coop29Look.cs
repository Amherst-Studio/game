using System;
using UnityEngine;
using Amherst.Net16;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly Coop29Look[] coop29Looks=new Coop29Look[Net16Session.MaxPeers];
        readonly bool[] coop29Dressed=new bool[Net16Session.MaxPeers];
        bool Coop29LookOf(int seat,out int look){
            look=0;if(!Coop29Seat(seat)||!coop29Dressed[seat])return false;
            var l=coop29Looks[seat];look=l.hair|l.coat<<6|l.trousers<<12|l.band<<18|l.pin<<24;
            return true;
        }
        void Coop29UpdateLook(){
            int seat=Coop16Me;if(!Coop29Seat(seat))return;
            Shops15Host.Coop29ReadStyle(traveler,out int outfit,out int paint,out bool styled);
            ref var prev=ref coop29Looks[seat];
#if AMHERST_TESTS
            if(coop29ProbeOutfit>=0){outfit=coop29ProbeOutfit;styled=true;}
#endif
            // Look's two spare bytes carry independent signed centimetres: the parked
            // personal car and the street car currently driven can both be visible.
            int own=styled?128:0;      // bit 7: somebody has dressed this traveler
            if(Summon124Moving)paint=dealer126Coat;
            else if(loaned78)paint=0;
            float lift=Summon124Moving?dealer126Lift:Upgrades20.On?Upgrades20.Lift(Dealer126Parts(GarageSlot78)):0;
            own|=Mathf.RoundToInt(lift*100)&127;
            int taken=Taken18?Mathf.RoundToInt(Upgrades20Lift*100)&255:0;
            if(prev.spare0==own&&prev.spare1==taken&&Coop29LookOf(seat,out int now)&&now==outfit&&
                (prev.paint|prev.finish<<8|prev.glass<<16|prev.wheels<<24)==paint)return;
            prev=new Coop29Look{seat=seat,hair=outfit&63,coat=outfit>>6&63,trousers=outfit>>12&63,band=outfit>>18&63,
                pin=outfit>>24&255,paint=paint&255,finish=paint>>8&255,glass=paint>>16&255,wheels=paint>>24&255,spare0=own,spare1=taken};
            coop29Dressed[seat]=true;Coop29SendLook(prev);
        }
#if AMHERST_TESTS
        int coop29ProbeOutfit=-1;
#endif
        // Without bit 7 of spare0 it is a traveler nobody has dressed: the own figure is then left as it was made, and so is the friend's.
        static bool Coop29Plain(in Coop29Look l)=>(l.spare0&128)==0;
        void Coop29SendLook(Coop29Look l,int to=-1){
            var w=Coop16Begin16(C29Look);l.Write(w);
            if(to>=0)coop16.Send(to,w.Data,w.Length,true);
            else if(coop16Client)Coop16Send(w);
            else coop16.SendAll(w.Data,w.Length,true,l.seat);
        }
        partial void Coop29HearLook(int from,in Coop29Look look){
            int id=look.seat;if(id==Coop16Me||!Coop29PlayerSeat(id))return;
            var old=coop29Looks[id];var g=coop16Guests[id];
            g.lift=Mathf.Clamp((sbyte)(look.spare0<<1)>>1,-5,8)*.01f;
            g.takenLift=Mathf.Clamp((sbyte)look.spare1,-5,8)*.01f;
            if(old.paint!=look.paint||old.finish!=look.finish||old.glass!=look.glass||old.wheels!=look.wheels)
            {
                g.shellFinish=-1;
                if(summon124Peers[id]!=null)summon124Peers[id].view.shellFinish=-1;
            }
            if(old.hair!=look.hair||old.coat!=look.coat||old.trousers!=look.trousers||old.pin!=look.pin||old.band!=look.band||((old.spare0^look.spare0)&128)!=0)
            {
                g.coop29Style=false;
                // Back to their own clothes: the colors come only with a fresh figure.
                if(Coop29Plain(look)&&!Coop29Plain(old)){Coop29DropDoll(g);g.rigPerson=-1;}
            }
            coop29Looks[id]=look;coop29Dressed[id]=true;
            if(coop16On&&Coop29Host)Coop29SendLook(look);
        }
        void Coop29ReleaseShell(Coop16Guest g){
            if(g.deform124Model)Deform124DropFriend(g.deform124Model);
            g.deform124Model=null;
            if(g.coop29Glass)Destroy(g.coop29Glass);
            if(g.coop29Wheel)Destroy(g.coop29Wheel);
        }
        void Coop29DisposeGuest(Coop16Guest g){
            Coop29ReleaseShell(g);Coop29DropDoll(g);
            if(g.coop29Driver!=null)Destroy(g.coop29Driver.body.gameObject);
            if(g.coop29Phone)Destroy(g.coop29Phone.gameObject);
            Coop29ForgetFlight(g.coop29Id);
        }
        void Coop29DropDoll(Coop16Guest g){
            Rag10End(g.coop29Fall);g.coop29Fall=null;
            if(g.rig!=null&&rag10Dolls.TryGetValue(g.rig,out var d)){
                if(d!=null&&d.holder)Destroy(d.holder);rag10Dolls.Remove(g.rig);
            }
        }
        void Coop29FinishCar(Coop16Guest g,Transform model,bool coupeNow){
            var look=coop29Dressed[g.coop29Id]?coop29Looks[g.coop29Id]:default;
            if(g.coop29Id==Coop16Me&&Summon124Moving){
                look.paint=dealer126Coat&255;look.finish=(dealer126Coat>>8)&255;
                look.glass=(dealer126Coat>>16)&255;look.wheels=(dealer126Coat>>24)&255;
            }
            if(look.paint>0){
                g.coat.SetColor("_BaseColor",Shops15Places.Paint[look.paint-1]);
                g.coat.SetFloat("_Smoothness",look.finish==0?.3f:.5f);
                g.coat.SetFloat("_Metallic",look.finish==2?.25f:0);
                g.coat.SetFloat("_ClearCoatMask",look.finish==0?0:1);
            }
            if(windshield){
                g.coop29Glass=new Material(windshield);
                if(look.glass>0)g.coop29Glass.SetColor("_BaseColor",new Color(.04f,.05f,.06f,.18f+look.glass*.18f));
                foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>(true)){
                    var mats=renderer.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)if(mats[i]==windshield||mats[i]&&mats[i].name.Contains("LitTransparent"))
                        mats[i]=g.coop29Glass;
                    renderer.sharedMaterials=mats;
                }
            }
            if(look.paint>0||look.wheels>0)foreach(var hub in g.hubs)if(hub)foreach(var r in hub.GetComponentsInChildren<MeshRenderer>(true)){
                if(!r.sharedMaterial)continue;
                if(!g.coop29Wheel){
                    g.coop29Wheel=new Material(r.sharedMaterial);
                    g.coop29Wheel.SetColor("_BaseColor",Shops15Places.Cloth[look.wheels]);
                    Blur129.MaterialPass(g.coop29Wheel);
                }
                r.sharedMaterial=g.coop29Wheel;
            }
            // A local delivery already cloned the owner's current panels and cut layers.
            if(g.coop29Id==Coop16Me){
                if(summon124Repair)Deform127Stock(model,coupeNow?1:0);
                return;
            }
            var delivery=summon124Peers[g.coop29Id];
            if(delivery?.view==g){
                if(delivery.packet.repair){Deform127Stock(model,coupeNow?1:0);return;}
                // Rebind the parked shell when the driver hands the car back.
                coop16Guests[g.coop29Id].shellFinish=-1;
            }
            g.deform124Model=model;
            Deform124Friend(g.dealer126Loan!=0?g.dealer126Loan:Wreck31Own(g.coop29Id,coupeNow),model,coupeNow?1:0);
        }
        void Coop29Driver(Coop16Guest g,bool visible,Quaternion turn,float dt){
            if(!visible){if(g.coop29Driver!=null)g.coop29Driver.body.gameObject.SetActive(false);return;}
            int id=g.pose.phase;
            bool danny=id==Danny14&&danny27Model!=null;
            if(!danny&&id>=CandidoRoster)id=(g.person+1)%CandidoRoster;
            if(g.coop29Driver==null||g.coop29DriverId!=id){
                if(g.coop29Driver!=null)Destroy(g.coop29Driver.body.gameObject);
                g.coop29Driver=danny?new CastRig(danny27Model,coop16Root,id):new CastRig(id,coop16Root);
                g.coop29DriverId=id;
            }
            var rig=g.coop29Driver;
            var seat=g.at+turn*new Vector3(-.36f,.39f,.11f);
            // A seat correction can reuse the same driver without a disable.
            float reach=Mathf.Max(1f,Mathf.Abs(g.speed)*dt+.5f);
            if(rig.body.gameObject.activeSelf&&((rig.pelvis.position-seat).sqrMagnitude>reach*reach||
                Quaternion.Angle(rig.body.rotation,turn)>45)&&rig.body.TryGetComponent<Blur129>(out var history))
                history.Blur129Restart();
            rig.body.gameObject.SetActive(true);rig.body.SetPositionAndRotation(g.at,turn);
            rig.body.localScale=Vector3.one*.9f;rig.seat.Apply(g.seatClock/rig.seat.duration,1,.32f);
            rig.body.position+=seat-rig.pelvis.position;
        }
        static int Coop29Phase(float f)=>Mathf.RoundToInt(Mathf.Clamp01(f)*255);
        partial void Coop29SendPose(ref Coop29Pose p){
            p.lamps=(lampHeadOn?1:0)|(lampHeadOn&&lampMode==LampOn?2:0)|
                (lampHazards||lampTurn<0?4:0)|(lampHazards||lampTurn>0?8:0);
            if(lake27Riding){p.pose=Lake27BoatPose;p.held=0;return;}
            if(!walking||TriumphRiding||Bike29Riding||aboard14||Coop16Riding){p.held=0;return;}
            if(Move10Active){
                p.pose=m10State switch{M10.Air=>9,M10.Vault=>10,M10.Mantle=>11,M10.Hang=>12,M10.Lower=>13,
                    M10.Swim=>swim21Dive>.35f?15:14,M10.Stagger=>28,_=>0};
                if(p.pose!=0){
                    p.held=0;p.phase=Coop29Phase(p.pose==9?m10Time/.85f:m10Time/Mathf.Max(.05f,m10Length));
                    if(p.pose==28)p.aim=0;
                    return;
                }
            }
            if(hit132Mine!=null&&hit132Mine.age<.26f&&m10State==M10.Ground){
                p.pose=28;p.held=arms29Held>0?Arms29.Rows[arms29Held].wire:0;p.aim=1+(hit132Mine.code&63);p.phase=Coop29Phase(hit132Mine.age/.26f);
                return;
            }
            if(fight30Stomp>=0){p.pose=Fight30StompPose;p.phase=Coop29Phase(fight30Stomp/Fight30StompTime);}
            else if(Selfie132Arm){p.pose=8;p.held=0;p.phase=Coop29Phase(selfie132Weight);p.aim=Mathf.RoundToInt(selfie132Extension*180);}
            else if(up14&&!Selfie132Filming||Talk132EarPose){p.pose=8;p.held=4;p.phase=(Talk132EarPose?128:0)|Mathf.RoundToInt(hold14*127);}
            else if(PondAiming||PondThrowTime>=0&&PondThrowTime<.6f){
                p.pose=19;p.held=PondThrowTime<StoneRelease?7:0;p.phase=Coop29Phase(PondThrowTime/.6f);
            }else if(Hoops21Host.hoops21Live!=null){
                var h=Hoops21Host.hoops21Live;
                bool held=h.hoops21State==Hoops21Host.Hoops21Ball.Held;
                if(held||h.hoops21Follow>0){
                    p.pose=h.hoops21Charge>0||!held?18:17;p.held=held?5:0;
                    p.phase=Coop29Phase(p.pose==17?h.Coop29Bounce:held?h.hoops21Charge/Hoops21Host.Hoops21Top:1);
                }
            }
            Coop29WeaponPose(ref p);
            if(p.pose==0&&p.held==0)Shelter28SendPose(ref p);
            if(heat21Gave){p.pose=27;p.held=0;}
            Idle133Send(ref p);
#if AMHERST_TESTS
            if(coop29ProbePose.pose!=0)p=coop29ProbePose;
#endif
        }
        partial void Coop29Dress(Coop16Guest g,CastRig rig,float dt){
            if(!g.coop29Style&&coop29Dressed[g.coop29Id]){
                var l=coop29Looks[g.coop29Id];
                if(!Coop29Plain(l))Shops15Host.Coop29Wear(rig.body,l.hair,l.coat,l.trousers,l.band,l.pin);
                g.coop29Style=true;
            }
            if(g.elapsed52>=0)return;
            var p=g.pose;var f=rig.body.forward;var r=rig.body.right;var u=Vector3.up;float t=p.phase/255f;
            if(p.pose==28||p.pose==0||p.pose is >=3 and <=7)Hit132Peer(g,rig);
            Fight30Peer(g,rig,dt);                    // every frame: it runs on between two packets and ends itself
            if(p.pose==Lake27BoatPose){Coop29BoatPose(rig,rig.body,g.steer,g.at);return;}
            if((g.flags&F16Riding)!=0)return;
            if(Coop29WeaponPeer(p,rig,g.coop29Id,g,dt))return;
            switch(p.pose){
                case 1:case 2:Street13Arm(rig,p.pose==1?1:3,t);break;
                case 8:
                    if(p.held==0){Selfie132Reach(rig,t,p.aim/180f);break;}
                    if(!slab14)break;
                    if(!g.coop29Phone)g.coop29Phone=Instantiate(slab14,coop16Root);
                    g.coop29Phone.gameObject.SetActive(true);
                    Coop29HoldPhone(rig,rig.body,g.coop29Phone,(p.phase&127)/127f,true,(p.phase&128)!=0||p.aim==91?1:p.aim==92?2:0);break;
                case 27:Idle133Surrender(rig);break;
                case 11:case 12:case 13:
                    float h=p.pose==11?Mathf.Lerp(.98f,.04f,t):p.pose==13?Mathf.Lerp(.04f,.98f,t):.94f;
                    var ledge=rig.pelvis.position+u*h+f*.36f;
                    Hoops21Arm(rig,ledge+r*.32f,1,ledge-r*.32f,1);break;
                case 14:case 15:break;                    // swimming: already posed (Swim30PeerPose, Swim21Pose.cs)
                case 16:if(!Shelter28GuestSeat(g,rig,t))rig.seat.Apply(t);break;
                case 17:case 18:
                    var ball=g.at+f*.36f+r*(p.pose==17?.4f:.1f)+u*(p.pose==17?.13f+Mathf.Pow(Mathf.Abs(Mathf.Sin(t*Mathf.PI*2)),.75f):1.2f+t*.83f);
                    Hoops21Arm(rig,ball+u*.09f,1,ball-r*.13f,p.pose==17?0:1);
                    if(p.held==5)Coop29Ball(g.coop29Id,ball);break;
                case 19:
                    var wrist=rig.right.upper.position+r*(.52f-t*.4f)+f*(t*1.12f-.31f)-u*.21f;
                    Hoops21Arm(rig,wrist,1,default,0);
                    if(p.held==7)Coop29Stone(rig.right.wrist.position+f*.06f);break;
            }
        }
    }
}
