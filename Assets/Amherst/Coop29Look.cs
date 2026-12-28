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
            uint dents=coop29Dents[touring?1:0];
            // Look's two spare bytes carry independent signed centimetres: the parked
            // personal car and the street car currently driven can both be visible.
            int own=styled?128:0;      // bit 7: somebody has dressed this traveler
            if(Upgrades20.On&&upgrades20Book!=null)foreach(var c in upgrades20Book.cars)
                if(c.own==(touring?0:1)){own|=Mathf.RoundToInt(Upgrades20.Lift(c)*100)&127;break;}
            int taken=Taken18?Mathf.RoundToInt(Upgrades20Lift*100)&255:0;
            if(prev.spare0==own&&prev.spare1==taken&&Coop29LookOf(seat,out int now)&&now==outfit&&prev.dents==dents&&
                (prev.paint|prev.finish<<8|prev.glass<<16|prev.wheels<<24)==paint)return;
            prev=new Coop29Look{seat=seat,hair=outfit&63,coat=outfit>>6&63,trousers=outfit>>12&63,band=outfit>>18&63,
                pin=outfit>>24&255,paint=paint&255,finish=paint>>8&255,glass=paint>>16&255,wheels=paint>>24&255,spare0=own,spare1=taken,dents=dents};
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
            if(old.paint!=look.paint||old.finish!=look.finish||old.glass!=look.glass||old.wheels!=look.wheels||old.dents!=look.dents)
                g.shellFinish=-1;
            if(old.hair!=look.hair||old.coat!=look.coat||old.trousers!=look.trousers||old.pin!=look.pin||old.band!=look.band||((old.spare0^look.spare0)&128)!=0)
            {
                g.coop29Style=false;
                // Back to their own clothes: the colors come only with a fresh figure.
                if(Coop29Plain(look)&&!Coop29Plain(old)){Coop29DropDoll(g);g.coop29Motion=null;g.rigPerson=-1;}
            }
            coop29Looks[id]=look;coop29Dressed[id]=true;
            if(coop16On&&Coop29Host)Coop29SendLook(look);
        }
        void Coop29ReleaseShell(Coop16Guest g){
            foreach(var m in g.coop29Meshes)if(m)Destroy(m);
            g.coop29Meshes.Clear();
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
            if(look.paint>0)foreach(var hub in g.hubs)if(hub)foreach(var r in hub.GetComponentsInChildren<MeshRenderer>(true)){
                if(!r.sharedMaterial)continue;
                if(!g.coop29Wheel){
                    g.coop29Wheel=new Material(r.sharedMaterial);
                    g.coop29Wheel.SetColor("_BaseColor",Shops15Places.Cloth[look.wheels]);
                }
                r.sharedMaterial=g.coop29Wheel;
            }
            // Replace local damage copies before applying the four remote zone depths.
            var shape=crash8Bodies[coupeNow?1:0];
            if(shape==null&&look.dents!=0){Crash8Prepare(coupeNow?1:0);shape=crash8Bodies[coupeNow?1:0];}
            if(shape==null)return;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true)){
                foreach(var part in shape.parts){
                    if(filter.sharedMesh!=part.stock&&filter.sharedMesh!=part.copy)continue;
                    filter.sharedMesh=part.stock;
                    if(look.dents==0)break;
                    var clone=Instantiate(part.copy);g.coop29Meshes.Add(clone);
                    var points=(Vector3[])part.rest.Clone();
                    var m=model.worldToLocalMatrix*filter.transform.localToWorldMatrix;var inverse=m.inverse;
                    for(int i=0;i<points.Length;i++){
                        var p=m.MultiplyPoint3x4(points[i]);
                        int zone=Mathf.Abs(p.z)>1.35f?(p.z>0?0:1):p.x<0?2:3;
                        float depth=((look.dents>>(zone*8))&255)*(.23f/255);
                        if(zone<2)p.z-=Mathf.Sign(p.z)*depth*Mathf.InverseLerp(1.35f,2.2f,Mathf.Abs(p.z));
                        else p.x-=Mathf.Sign(p.x)*depth*.45f*Mathf.InverseLerp(.6f,1,Mathf.Abs(p.x));
                        points[i]=inverse.MultiplyPoint3x4(p);
                    }
                    clone.vertices=points;clone.RecalculateBounds();filter.sharedMesh=clone;break;
                }
            }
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
            rig.body.gameObject.SetActive(true);rig.body.SetPositionAndRotation(g.at,turn);
            rig.body.localScale=Vector3.one*.9f;rig.seat.Apply(g.seatClock/rig.seat.duration,1,.32f);
            rig.body.position+=g.at+turn*new Vector3(-.36f,.39f,.11f)-rig.pelvis.position;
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
                    return;
                }
            }
            if(fight30Stomp>=0){p.pose=Fight30StompPose;p.phase=Coop29Phase(fight30Stomp/Fight30StompTime);}
            else if(Guns27Out){
                p.held=2;p.pose=guns27Reload>0?7:Valley.Time-guns27FiredAt<.15f?6:5;
                p.phase=Coop29Phase(1-guns27Reload/Guns27ReloadTime);
                if(lens&&guns27Aiming)p.aim=90+Mathf.RoundToInt(Mathf.Asin(lens.transform.forward.y)*Mathf.Rad2Deg);
            }else if(street13Swing>=0){
                p.pose=Knife20Drawn?4:street13Bat?3:street13Combo==3?2:1;
                p.phase=Coop29Phase(street13Swing/(Knife20Drawn?Knife20SlashTime:Street13PunchTime+(street13Bat?.16f:0)));
            }else if(up14){p.pose=8;p.held=4;p.phase=Coop29Phase(hold14);}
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
            var p=g.pose;var f=rig.body.forward;var r=rig.body.right;var u=Vector3.up;float t=p.phase/255f;
            Fight30Peer(g,rig,dt);                    // every frame: it runs on between two packets and ends itself
            if(p.pose==Lake27BoatPose){Coop29BoatPose(rig,rig.body,g.steer,g.at);return;}
            if((g.flags&F16Riding)!=0)return;
            if(Coop29WeaponPeer(p,rig))return;
            switch(p.pose){
                case 1:case 2:case 3:Street13Arm(rig,p.pose==1?1:p.pose==2?3:4,t);break;
                case 4:Knife20PoseSlash(rig,t);break;
                case 5:case 6:case 7:
                    var aim=Quaternion.AngleAxis(90-p.aim+(p.pose==7?35*Mathf.Sin(t*Mathf.PI):p.pose==6?-7:0),r)*f;
                    Guns27Pose(rig,aim);
                    if(guns27Mesh&&guns27Steel)Guns27InHand(rig,aim);
                    break;
                case 8:
                    if(!slab14)break;
                    if(!g.coop29Phone)g.coop29Phone=Instantiate(slab14,coop16Root);
                    g.coop29Phone.gameObject.SetActive(true);
                    Coop29HoldPhone(rig,rig.body,g.coop29Phone,t,true);break;
                case 9:case 10:case 28:
                    g.coop29Motion??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
                    var set=folk9Library.sets[g.coop29Motion.gender];
                    var clip=set[p.pose==9?"jump":p.pose==10?"vault":"hit"];
                    folk9Me.Begin(true);folk9Me.Add(clip,Mathf.Min(.98f,t),1);folk9Me.Apply(g.coop29Motion);break;
                case 11:case 12:case 13:case 27:
                    float h=p.pose==11?Mathf.Lerp(.98f,.04f,t):p.pose==13?Mathf.Lerp(.04f,.98f,t):.94f;
                    var ledge=rig.pelvis.position+u*h+f*(p.pose==27?.05f:.36f);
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
            if(p.held==1)Knife20DrawInRig(coop16KnifeProps,rig,p.pose==4,t,false);
            if(p.held==3&&street13Wood){
                var hand=rig.right;var fore=(hand.wrist.position-hand.lower.position).normalized;
                var axis=p.pose==3?(fore+f*.25f).normalized:(f*.8f-u*.45f).normalized;
                coop16KnifeProps.Put(street13BatMesh,street13Wood,Matrix4x4.TRS(hand.wrist.position+fore*.06f-axis*.08f,Quaternion.FromToRotation(u,axis),Vector3.one));
            }
        }
    }
}
