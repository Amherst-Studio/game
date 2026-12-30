using System;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        double coop29SignUntil,coop29ThreatAt,coop29ScareAt;
        int coop29Sequence;
        // Retain the first lethal hit through the clinic fade, even when the
        // victim was already prone. Scene consumes the friend flag separately.
        int coop29KnockedBy=255;
        void Coop29Knockout(int by){
            if(street13Health>0||coop29KnockedBy!=255||by==255)return;
            coop29KnockedBy=by;coop29FriendDown=true;
        }
        readonly double[] coop29HeardAt=new double[Net16Session.MaxPeers];
        Coop29Shot coop29BatchShot=new Coop29Shot{rays=new Coop29Ray[8]};
        readonly Guns27Hit[] coop29Hits=new Guns27Hit[8];
        readonly float[] coop29Damage=new float[8];

        partial void Coop29ShotsBegin(bool client){
            coop29BatchShot.n=coop29Sequence=0;coop29KnockedBy=255;
            coop29SignUntil=coop29ThreatAt=coop29ScareAt=0;
            for(int i=0;i<coop29HeardAt.Length;i++)Coop29ShotsJoined(i);
        }
        partial void Coop29ShotsJoined(int seat){
            coop29DropRate[seat]=default;coop29NpcFlashAt[seat]=0;
            coop29HeardAt[seat]=fight30Next[seat]=0;
        }
        partial void Coop29ShotsGone(int seat){
            if(guns27Shooter.foe==seat)Guns27Release();
            Coop29ShotsJoined(seat);
        }
        partial void Coop29ShotsEnd(bool guest){
            coop29BatchShot.n=coop29Sequence=0;coop29SignUntil=0;
            Guns27Release();
            Coop29ClearDrops();
            coop29DropHead=coop29DropCount=0;coop29KnockedBy=255;
        }
        partial void Coop29ShotsTick(float dt){
            if(street13Health>0&&street13Outcome==0)coop29KnockedBy=255;
            if(dt<=0||!street13On)return;
            Coop29WorldTick();
            if(Coop29Host&&!coop16ServerOn)Guns27Corpses();
            if(!Coop29OwnCrowd){if(guns27Shooter.state!=0)Guns27Release();return;}
            Street13PeopleTick(dt);
            if(guns27Shooter.state!=0){
                int foe=guns27Shooter.foe;
                if(foe==Coop16Me)Guns27ShooterTick(dt);
                else{
                    var kept=Coop29As(foe);
                    try{if(kept.active)Guns27ShooterTick(dt);else Guns27Release();}
                    finally{Coop29Back(kept);}
                }
            }
            bool scare=Coop16Now>=coop29ScareAt,threat=Coop16Now>=coop29ThreatAt;
            if(!scare&&!threat)return;
            if(scare)coop29ScareAt=Coop16Now+.25;
            if(threat)coop29ThreatAt=Coop16Now+.1;
            for(int i=1;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i==Coop16Me||!g.here||!g.heard||(g.flags&(F16Down|F16Indoors|F16Riding))!=0||
                    (Coop29Host?Coop29Keeper(i)!=255:Coop29Keeper(i)!=Coop16Me))continue;
                if((g.flags&F16Walking)!=0){
                    if(!scare)continue;
                    float radius=g.pose.Gun?9.5f:Arms29.Rows[Arms29.OfWire(g.pose.held)].scare;
                    if(radius<=0)continue;
                    var kept=Coop29As(i);
                    try{if(kept.active)Knife20ScareFolk(radius);}
                    finally{Coop29Back(kept);}
                }else if(threat){
                    float quick=Mathf.Abs(g.speed);
                    var dir=Direction(g.heading)*(g.speed<-.5f?-1:1);
                    if((g.flags&F16Horn)!=0)Rag10Threat(g.map,dir,quick,26,3.6f);
                    else if(quick>4.5f)Rag10Threat(g.map,dir,quick,quick*1.6f+3,1.65f);
                }
            }
        }

        // Only the victim's machine knows its remaining health. Never debit the
        // host while the host is borrowing the attacker's player fields.
        bool Coop29Exposed(int seat){
            if(!Coop29PlayerSeat(seat)||Coop29Safe(seat))return false;
            if(seat==Coop16Me)return walking||TriumphRiding||Bike29Riding;
            int flags=coop16Guests[seat].flags;
            return (flags&(F16Walking|F16Triumph))!=0&&(flags&F16Riding)==0;
        }
        bool Coop29HurtPlayer(int seat,float damage,int how,int by,float yaw,bool head){
            if(seat==by||damage<=0||(how==Fight30Kick?!Coop29Prone(seat):!Coop29Exposed(seat)))return false;
            bool knock=how==1||how==2||how==3||how==34||how==35;
            var h=new Coop29Hurt{seat=seat,by=by,how=how,amount=damage/Street13Tough,yaw=yaw,bits=(head?2:0)|(knock?1:0)};
            if(seat==Coop16Me){
                if(coop29Away||street13Health<=0)return false;
                Street13Hurt(h.amount,BlowCause76(h.how));
                if(street13Health<=0)coop29FriendDown=by!=255;
                Coop29Felt(h);
            }else{
                var w=Coop16Begin16(C16Hurt);h.Write(w);
                coop16.Send(Coop29Host?seat:0,w.Data,w.Length,true);
            }
            return true;
        }
        partial void Coop29Felt(in Coop29Hurt h){
            if(h.amount>0&&h.by!=255&&Coop29Row(h.how)>=0)Street13Thump(player,h.how);
            if(h.amount>0&&coop29FriendDown)Coop29Knockout(h.by);
            if(h.amount<=0||!Move10Active||!Feet13||Move10Limp||street13Outcome!=0)return;
            var d=Direction(h.yaw);
            if(traveler!=Danny14&&h.how!=4)
                Wound80(walker.position+Vector3.up*((h.bits&2)!=0?1.64f:1.18f),new Vector3(d.x,0,-d.y),BlowCause76(h.how)=="shot");
            if(street13Health<=0&&Rag10On&&
                Move10Knock(new Vector3(d.x,.55f,-d.y)*2.6f,default,default,"blow"))return;
            if(m10State!=M10.Ground&&m10State!=M10.Stagger)return;
            if(Street13Hit36||hit132Mine!=null&&hit132Mine.age<.5f)return;
            m10State=M10.Stagger;m10Time=0;m10Length=.26f;m10Impact=1;m10Vel=d*.85f;
            Hit132Begin(null,null,Hit132World(d),(h.bits&1)!=0?1.65f:1.05f,(h.bits&2)!=0?1.6f:h.how==3?1.05f:1.3f);
        }
        static int Coop29Shown(Coop16Track track)=>(int)Math.Round(track.Shown*1000);
        void Coop29TracePlayers(Vector3 from,Vector3 dir,float least,ref float best,ref Guns27Hit hit){
            for(int i=0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i==Coop16Me||!Coop29Exposed(i)||!g.track.Sample(Coop16Now,out var at,out _))continue;
                bool head=Guns27Ball(from,dir,at+Vector3.up*1.62f,.17f,least,ref best);
                if(head||Guns27Post(from,dir,at,.28f,1.5f,least,ref best))hit=new Guns27Hit{kind=5,index=i,head=head};
            }
        }
        int Coop29Victim(int id){
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(f.alive&&(f.id&65535)==id&&!Factions28Member(f))return i;
            }
            return -1;
        }
        bool Coop29Swing(Vector2 dir,int how,float reach,int other){
            if(!coop16On)return false;
            int seat=-1;
            float best=other<0?reach*reach:(folks[other].map-player).sqrMagnitude;
            for(int i=0;i<coop16Guests.Length;i++){
                if(i==Coop16Me||!Coop29Exposed(i))continue;
                if(!coop16Guests[i].track.Sample(Coop16Now,out var foot,out _))continue;
                var rel=Move10Map(foot)-player;
                if(rel.sqrMagnitude>=best||Vector2.Dot(rel.normalized,dir)<.2f||!Fix126Reach(walker.position,foot,reach))continue;
                best=rel.sqrMagnitude;seat=i;
            }
            if(seat<0)return false;
            Coop29HitFriend(seat,how,dir);
            return true;
        }
        void Coop29HitFriend(int seat,int how,Vector2 dir){
            var g=coop16Guests[seat];
            Street13Thump(g.map,how);
            if(coop16Client){
                g.track.Sample(Coop16Now,out _,out _);
                Coop29SendBlow(5,seat,how,Heading(dir),0,Coop29Shown(g.track));
            }
            else Coop29PlayerBlow(seat,how,Coop16Me,Heading(dir));
        }
        static int Coop29Row(int how)=>how switch{0 or 1 or Fight30Kick=>0,2=>2,3=>1,>=32 and <=35=>Arms29.OfWire(how),_=>-1};
        void Coop29PlayerBlow(int seat,int how,int actor,float angle){
            int row=Coop29Row(how);
            if(row<0)return;
            float harm=how==Fight30Kick?Fight30StompHarm:how==1?Arms29.Rows[0].thirdHarm:Arms29.Rows[row].harm;
            if(!Coop29HurtPlayer(seat,harm,how,actor,angle,false))return;
            var kept=Coop29As(actor);
            try{if(kept.active&&Street13Witnessed(player,-1))Street13Crime(Street13HeatPunch,1);}
            finally{Coop29Back(kept);}
            Coop29Broadcast(new Coop29Fired{index=actor,what=5,hit=seat,verdict=1});
        }
        partial void Coop29HearBlow(int from,in Coop29Blow blow){
            int seat=blow.seat,kind=blow.how,row=Coop29Row(kind);
            var g=coop16Guests[seat];
            bool carHit=kind==4,kick=kind==Fight30Kick;
            bool rolling70=carHit&&g.bailKind70!=0;
            if(!g.here||!g.heard||seat==Coop16Me||!carHit&&row<0||
                !rolling70&&((g.flags&(F16Down|F16Indoors|F16Riding))!=0||((g.flags&F16Walking)!=0)==carHit)||
                g.pose.pose==Lake27BoatPose||!carHit&&!kick&&g.pose.held!=Arms29.Rows[row].wire)return;
            if(coop16Client&&(from!=0||!Coop29OwnCrowd||blow.target!=1||blow.serial!=coop29Serial))return;
            if(!carHit&&Coop16Now<fight30Next[seat])return;
            if(blow.target==1&&Coop29Host&&Coop29IsKeeper(Coop29Keeper(seat))){
                var w=Coop16Begin16(C16Punch);blow.Write(w);coop16.Send(Coop29Keeper(seat),w.Data,w.Length,true);return;
            }
            if(!Coop29Where(blow.target,blow.index,blow.seen,out var at,out _))return;
            var rel=Move10Map(at)-(rolling70?g.bailMap70:g.map);
            var dir=Direction(blow.yaw);
            if(carHit?rel.sqrMagnitude>36:!kick&&Vector2.Dot(rel,dir)<-.25f)return;
            int slot=blow.target==1?Coop29Victim(blow.index):-1;
            if(!carHit){
                var officer=blow.target==2?street13Officers[blow.index]:null;
                bool down=kick||slot>=0&&(folks[slot].rag!=null||folks[slot].coop29Down>0)||
                    officer!=null&&(officer.rag!=null||officer.coop29Down>0);
                if(!Fix126Reach(Fix126GuestFeet(seat),at,kick?3.2f:Arms29.Rows[row].range,down))return;
            }
            double next=carHit?0:Coop16Now+(kick?.65:Arms29.Rows[row].swing*.7);
            if(blow.target==5){
                if(carHit||seat==blow.index||(kick?!Coop29Prone(blow.index):!Coop29Exposed(blow.index)))return;
                fight30Next[seat]=next;
                Coop29PlayerBlow(blow.index,kind,seat,blow.yaw);
                return;
            }
            var kept=Coop29As(seat);
            try{
                if(!kept.active)return;
                if(blow.target==2){
                    var o=street13Officers[blow.index];
                    if(carHit||o==null||!o.on||o.guns27Dead||kick&&(o.rag==null||o.rag.rising)&&o.coop29Down<=0)return;
                    fight30Next[seat]=next;
                    Coop29StrikeOfficer(o,row,kind,dir);
                    return;
                }
                if(slot<0)return;
                var f=folks[slot];
                if(Guns27Dead(f))return;
                if(carHit){
                    float impact=Mathf.Min(blow.speed*.2f,Mathf.Abs(rolling70?g.bailSpeed70:g.speed)+3);
                    if(impact<=.15f||f.rag!=null||f.coop29Down>0||(f.wear&Child22)!=0)return;
                    var outward=Hit132World(dir);
                    if(impact<=Rag10HitSpeed){
                        if(!Guns27Kept(f)&&!Assigned22(f)&&f.spared<=Valley.Time){
                            Rag10Bump(f,outward,impact);f.spared=Valley.Time+.22f;
                        }
                        return;
                    }
                    street13Counted[slot]=f.id;
                    // Rag10Free clears the current activity. Check protection before the fall.
                    bool spared=Guns27Kept(f)||Assigned22(f);
                    if(!Rag10Hit(slot,outward*Mathf.Min(2.6f,impact*.38f),impact))return;
                    var way80=Direction(g.heading);
                    if(!spared)FolkHit80(f,impact,new Vector3(way80.x,0,-way80.y));
                    PatrolImpact76(seat,true);
                    if(spared||!Guns27Harm(slot,Guns27CarHarm(impact),true,default,"runover"))Street13Crime(Street13HeatRunOver,1,f.id);
                    return;
                }
                if(kind==3){
                    if(f.rag!=null||f.coop29Down>0)return;
                    fight30Next[seat]=next;
                    Coop29Knife(slot,dir);
                    return;
                }
                // A scene protects health through Guns27Spared. It does not prevent a fall.
                if((f.wear&Child22)!=0||kick&&(f.rag==null||f.rag.rising)&&f.coop29Down<=0)return;
                fight30Next[seat]=next;
                Coop29Strike(slot,row,kind,dir);
            }finally{Coop29Back(kept);}
        }

        // Each trigger sends one muzzle. Only simultaneous pellets share it.
        static float Coop29Azimuth(Vector3 v)=>Mathf.Atan2(v.x,v.z);
        static float Coop29Elevation(Vector3 v)=>Mathf.Atan2(v.y,Mathf.Sqrt(v.x*v.x+v.z*v.z));
        void Coop29RayAt(int row,Vector3 muzzle,Vector3 dir,Guns27Hit hit){
            ref var s=ref coop29BatchShot;
            int weapon=Arms29.Rows[row].wire;
            if(s.n==0){
                s.seat=Coop16Me;s.serial=coop29Serial;s.weapon=weapon;
                s.x=muzzle.x;s.y=muzzle.y;s.z=muzzle.z;s.yaw=Coop29Azimuth(dir);s.pitch=Coop29Elevation(dir);
            }
            int what=hit.kind,index=hit.index,seen=0;
            if(what==1){
                if(Factions28Member(folks[index])){
                    what=Fix126Gang;index=folks[index].faction28-1;
                    seen=Coop29Shown(factions28NetTracks[index]);
                    if(seen==0)seen=factions28NetStamp[index/6];
                }else{
                    seen=Coop29OwnCrowd?Coop16Stamp:Coop29Shown(coop16FolkTracks[index]);
                    index=folks[index].id&65535;
                }
            }else if(what==3||what==4)index=Net124Material(hit);
            else if(what==2)seen=Coop29Shown(coop29MenTrack[index]);
            else if(what==5)seen=Coop29Shown(coop16Guests[index].track);
            else if(what==6)seen=fleet73[index].seen73;
            var delta=hit.kind==0?dir*Arms29.Rows[row].range:hit.point-muzzle;
            s.rays[s.n++]=new Coop29Ray{what=what|(hit.head?8:0),index=index,seen=seen,
                distance=Mathf.RoundToInt(delta.magnitude*100),
                yaw=Mathf.RoundToInt(Mathf.DeltaAngle(s.yaw*Mathf.Rad2Deg,Coop29Azimuth(delta)*Mathf.Rad2Deg)*100),
                pitch=Mathf.RoundToInt((Coop29Elevation(delta)-s.pitch)*Mathf.Rad2Deg*100)};
        }
        void Coop29FlushShots(){
            ref var s=ref coop29BatchShot;
            if(s.n==0)return;
            if(coop16Client&&(s.serial==coop29Serial||Fix128HostTarget(s))){
                s.seq=coop29Sequence=s.NextSequence(coop29Sequence);
                // Keep the firing time and shot together even if later movement arrives first.
                Coop16SendPlayers(true);
                var w=Coop16Begin16(C29Shot);s.Write(w);Coop16Send(w);
            }
            s.n=0;
        }
        void Coop29Noise(int seat,int row){
            guns27FiredAt=Valley.Time;
            if(Coop16Now<coop29HeardAt[seat])return;
            coop29HeardAt[seat]=Coop16Now+Arms29.HeardInterval;
            float saved=arms29Heard;
            try{arms29Heard=Arms29.Rows[row].heard;Guns27ShotHeard();}
            finally{arms29Heard=saved;}
        }
        bool Coop29Rewind(in Coop29Ray ray,Vector3 muzzle,Vector3 dir,float range,bool local,out Guns27Hit hit){
            hit=default;
            int kind=ray.what&~8,index=ray.index;
            if(kind!=1&&kind!=2&&kind!=5&&kind!=Fix126Gang||ray.distance>range*100||kind==5&&!Coop29Exposed(index))return false;
            float scale=1,wide=1;
            int slot=index;
            Vector3 foot;
            bool down=false;
            if(kind==Fix126Gang){
                if((uint)index>=12||Factions28FightOff||Factions28NetOff)return false;
                var m=factions28Members[index];
                if(!m.present||m.dead||!factions28NetTracks[index].Coop29At(index,ray.seen,Coop16Now,out foot,out _))return false;
                scale=wide=factions28Scale[index];down=m.down;
            }else if(local&&kind==1){
                slot=Coop29Victim(index);
                if(slot<0)return false;
                foot=data.World(folks[slot].map,folks[slot].lift);
            }else if(!Coop29Where(kind,index,ray.seen,out foot,out _)){
#if AMHERST_TESTS
                if(testing)Debug.Log($"AMHERST coop29 shot refused: kind {kind} seen {Coop16Stamp-ray.seen} ms ago, frame {Time.unscaledDeltaTime*1000:F0} ms");
#endif
                return false;
            }
            if(kind==1){
                if(!local)slot=Coop29Victim(index);
                if(slot<0)return false;
                var f=folks[slot];
                if(Guns27Spared(slot,f)||Guns27Dead(f))return false;
                scale=f.scale;wide=f.wide;down=f.rag!=null||f.coop29Down>0;
            }else if(kind==2){
                var o=street13Officers[index];
                if(o==null||!o.on||o.guns27Dead)return false;
                scale=wide=o.rig.stature;down=o.rag!=null||o.coop29Down>0;
            }
            float best=range;
            bool head=!down&&(ray.what&8)!=0&&Guns27Ball(muzzle,dir,foot+Vector3.up*((kind==2?1.64f:1.62f)*scale),.17f*scale+.15f,0,ref best);
            if(!head&&!Guns27Post(muzzle,dir,foot,.28f*wide+Coop29BodyMargin,down?.9f:1.8f*scale,0,ref best))return false;
            if(Mathf.Abs(best-ray.distance*.01f)>1.5f)return false;
            float distance=Mathf.Min(range,Mathf.Max(best,ray.distance*.01f));
            if(Guns27Block(muzzle,dir,Mathf.Max(0,distance-.5f),true,true).kind!=0)return false;
            hit=new Guns27Hit{kind=kind,index=slot,point=muzzle+dir*distance,distance=distance,head=head};
            return true;
        }
        partial void Coop29HearShot(int from,in Coop29Shot s){
            int row=Arms29.OfWire(s.weapon),seat=s.seat;
            if(row<Arms29.FirstGun||!Guns27Live||!Coop29PlayerSeat(seat))return;
            ref readonly var gun=ref Arms29.Rows[row];
            if(s.n!=gun.pellets)return;
            var muzzle=new Vector3(s.x,s.y,s.z);
            bool self=seat==Coop16Me;
            int keeper=Coop29Keeper(seat);
            bool current=coop16Client?s.serial==coop29Serial:s.serial==coop29Serials[seat];
            bool remote=current&&Coop29Host&&Coop29IsKeeper(keeper);
            if(coop16Client){
                if(from!=0||!Coop29OwnCrowd||coop29Keeper!=Coop16Me||!current)return;
            }else if(self)return;
            if(!self&&Coop29Host){
                var g=coop16Guests[seat];
                if(!g.here||!g.heard||Coop16Now<coop29OutUntil[seat]||coop16.ReliableId<0||coop16.ReliableId!=g.shotId34||
                    g.shotWeapon34!=s.weapon||!g.track.Shooter34(g.shotStamp34,s.weapon,Coop16Now,muzzle)){
                    if(remote)coop29ExpectedShots[seat*256+s.seq]=default;
                    return;
                }
            }
            var fired=new Coop29Fired{index=seat,weapon=s.weapon,seq=s.seq,x=s.x,y=s.y,z=s.z,yaw=s.yaw,pitch=s.pitch,
                distance=Math.Min(s.rays[0].distance,(int)(gun.range*100))};
            int count=0,yards=0;
            bool crowd=false;
            for(int i=0;i<s.n;i++){
                var ray=s.rays[i];int kind=ray.what&~8;
                // Only crowd IDs depend on the keeper that supplied the snapshot.
                if(kind==1){
                    if(!current)continue;
                    crowd=true;
                }
                var dir=Quaternion.Euler(-s.pitch*Mathf.Rad2Deg-ray.pitch*.01f,s.yaw*Mathf.Rad2Deg+ray.yaw*.01f,0)*Vector3.forward;
                if(Coop29Host){
                    bool impact=kind!=0&&ray.distance<=gun.range*100;
                    yards=Factions28Shot(muzzle,dir,Mathf.Min(gun.range,ray.distance*.01f),impact,yards,seat);
                }
                if(remote&&kind==1||coop16Client&&kind!=1||kind==5&&seat==ray.index)continue;
                if(kind==7&&Coop29Host){RemoteHit81(ray.index,seat,muzzle,dir,gun.range);continue;}
                if(kind==6&&Coop29Host){
                    if(RewindHeli73(ray,muzzle,dir,gun.range,out var air73)&&Hit73(air73,row,seat))
                        Coop29Confirm(ref fired,air73);
                    continue;
                }
                if(kind==3&&Coop29Host){
                    var target=Guns27Block(muzzle,dir,Mathf.Min(gun.range,ray.distance*.01f+2),true);
                    if(target.kind==3&&Mathf.Abs(target.distance-ray.distance*.01f)<2)Wreck31Shoot(target,row,seat);
                    continue;
                }
                if(!Coop29Rewind(ray,muzzle,dir,gun.range,self,out var hit))continue;
                int k=count;
                if(gun.pellets>1){
                    for(k=0;k<count;k++)if(coop29Hits[k].kind==kind&&coop29Hits[k].index==hit.index)break;
                }
                if(k==count){coop29Hits[k]=hit;coop29Damage[k]=0;count++;}
                coop29Hits[k].head|=hit.head;
                coop29Damage[k]+=Arms29.Harm(row,hit.distance,hit.head);
            }
            var kept=Coop29As(seat);
            try{
                if(!kept.active)return;
                Coop29Noise(seat,row);
                for(int i=0;i<count;i++){
                    var hit=coop29Hits[i];
                    if(hit.kind==5||hit.kind==Fix126Gang)continue;
                    Guns27Land(hit,(hit.point-muzzle).normalized,Mathf.Min(Arms29.ShotLimit,coop29Damage[i]),row);
                    Coop29Confirm(ref fired,hit);
                }
            }finally{Coop29Back(kept);}
            for(int i=0;i<count;i++){
                var hit=coop29Hits[i];
                if(hit.kind==Fix126Gang){
                    var how=hit.head?Faction28Hit.Head:Faction28Hit.Bullet;
                    int harm=Mathf.RoundToInt(Mathf.Min(Arms29.ShotLimit,coop29Damage[i]));
                    if(harm>0)Factions28Struck(hit.index,how,seat,Move10Map(hit.point-muzzle).normalized,0,true,harm);
                }
                if(hit.kind==5&&Coop29HurtPlayer(hit.index,Mathf.Min(Arms29.ShotLimit,coop29Damage[i]),gun.how,seat,
                    Heading(Move10Map(hit.point-muzzle)),hit.head))Coop29Confirm(ref fired,hit);
            }
            if(remote){
                // Let the keeper run hearing and crowd harm. The host alone
                // decides hits outside that crowd, including mixed pellet hits.
                var w=Coop16Begin16(C29Shot);s.Write(w);coop16.Send(keeper,w.Data,w.Length,true);
                if(crowd){
                    if(fired.verdict!=0)Coop29Broadcast(new Coop29Fired{index=seat,seq=s.seq,what=fired.what,hit=fired.hit,verdict=fired.verdict});
                    return;
                }
            }
            if(remote)coop29ExpectedShots[seat*256+s.seq]=default;
            if(fired.verdict==0)for(int i=0;i<s.n;i++){
                var ray=s.rays[i];int kind=ray.what&7;
                if(kind!=3&&kind!=4||ray.index>1||ray.distance>gun.range*100)continue;
                fired.what=kind;fired.hit=ray.index;fired.distance=ray.distance;
                fired.yaw+=ray.yaw*.01f*Mathf.Deg2Rad;fired.pitch+=ray.pitch*.01f*Mathf.Deg2Rad;
                break;
            }
            if(Coop29Host||crowd)Coop29Broadcast(fired);
        }
        void Coop29Confirm(ref Coop29Fired result,Guns27Hit hit){
            int verdict=hit.head?3:1;
            int id=hit.index;
            if(hit.kind==1){
                var f=folks[id];id=f.id&65535;
                if(Guns27Dead(f))verdict|=12;else if(f.rag!=null||f.coop29Down>0)verdict|=4;
            }else if(hit.kind==2){
                var o=street13Officers[id];
                if(o.guns27Dead)verdict|=12;else if(o.rag!=null||o.coop29Down>0)verdict|=4;
            }
            if(verdict<=result.verdict)return;
            result.what=hit.kind;result.hit=id;result.verdict=verdict;result.distance=Mathf.RoundToInt(hit.distance*100);
        }
        void Coop29Broadcast(in Coop29Fired fired,int except=-1){
            if(!coop16On)return;
            var w=Coop16Begin16(C29Fired);fired.Write(w);
            if(coop16Client){Coop16Send(w);return;}
            var at=new Vector2(fired.x,-fired.z);
            bool silent=fired.weapon==0;
            for(int i=1;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i!=except&&g.here&&g.heard&&(fired.shooter==0&&i==fired.index||!silent&&(g.map-at).sqrMagnitude<=250*250))
                    coop16.Send(i,w.Data,w.Length,true);
            }
            if(!coop16ServerOn&&(fired.shooter==0&&fired.index==Coop16Me||!silent&&(Coop29Home-at).sqrMagnitude<=250*250))
                Coop29HearFired(0,fired);
        }
        partial void Coop29HearFired(int from,in Coop29Fired fired){
            // The keeper already played its own result in Guns27Harm.
            if(fired.what==1&&(fired.verdict&1)!=0&&fired.weapon!=0&&!Coop29OwnCrowd){
                int slot76=Coop29Victim(fired.hit);
                if(slot76>=0){
                    var f76=folks[slot76];
                    if((f76.wear&Child22)==0){
                        var wound80=f76.rag!=null?f76.rag.doll.hips.position:data.World(f76.map,f76.lift+1.4f*f76.scale);
                        Wound80(wound80,(wound80-new Vector3(fired.x,fired.y,fired.z)).normalized,true);
                    }
                    if((f76.wear&Child22)==0)HitBody76(f76.id,(fired.verdict&8)!=0?"dying":"shot",
                        f76.rag!=null?f76.rag.doll.hips.position:data.World(f76.map,f76.lift+1.4f*f76.scale));
                }
            }
            if(fired.shooter==0&&fired.index==Coop16Me){
                if((fired.verdict&1)!=0){
                    CrossConfirm70(fired.verdict);
#if AMHERST_TESTS
                    if(testing)coop29TestSigns++;
#endif
                }
                return;
            }
            int row=Arms29.OfWire(fired.weapon);
            if(row<Arms29.FirstGun)return;
            if(fired.shooter==0&&(uint)fired.index<coop16Guests.Length)coop16Guests[fired.index].firedAt77=Valley.Time;
            var at=new Vector3(fired.x,fired.y,fired.z);
            Guns27Flash(at);
            if(row==Arms29.Carbine81&&fired.shooter==1)OfficerReport81(fired.index,at);else Report76(row,at);
            var turn=Quaternion.Euler(-fired.pitch*Mathf.Rad2Deg,fired.yaw*Mathf.Rad2Deg,0);
            if(fired.shooter==0&&fired.distance>0){
                var dir76=turn*Vector3.forward;
                if(fired.verdict==0&&fired.what is 3 or 4&&fired.hit<=1&&fired.distance<=Arms29.Rows[row].range*100)
                    Net124Impact(fired.what,fired.hit,at+dir76*(fired.distance*.01f),dir76);
                var ear76=Valley.CamPos;
                float along76=Vector3.Dot(ear76-at,dir76);
                var closest76=at+dir76*along76;
                if(along76>1&&along76<fired.distance*.01f&&(closest76-ear76).sqrMagnitude<1.5f*1.5f)
                    Fx76("pass",closest76);
            }
            if(fired.shooter==0&&row!=8&&row!=9){
                Case70(row,at+turn*(chamber70[row]-muzzle70[row]),turn,1);
            }
#if AMHERST_TESTS
            if(testing)coop29TestFlashes++;
#endif
        }

        // Seen supplies its live car poses and Thing list. Shots owns no parallel
        // list and cannot grant an item before the host publishes it.
        struct Coop29ShotCar {
            public Vector2 map,forward;
            public Vector3 at,size;
            public float speed;
            public int seat;
        }
        partial void Coop29ReadCar(int index,ref Coop29ShotCar car,ref bool found);
        bool Coop29CarAt(int index,out Coop29ShotCar car){
            car=default;bool found=false;
            Coop29ReadCar(index,ref car,ref found);
            return found;
        }
        partial void Coop29ReadThings(ref Coop29Item[] items,ref int count);
        partial void Coop29AddDrop(in Coop29Item item,ref int number);
        partial void Coop29ExpireDrop(int number);

        // A keeper requests publication through 35. Sub 13 already serializes
        // world placements. Kinds 5 and 7 carry the keeper generation in index.
        readonly Coop29Item[] coop29DropsWaiting=new Coop29Item[32];
        int coop29DropHead,coop29DropCount;
        readonly Coop29Rate[] coop29DropRate=new Coop29Rate[Net16Session.MaxPeers];
        readonly double[] coop29NpcFlashAt=new double[Net16Session.MaxPeers];
        void Coop29Drop(int kind,Vector2 at,float lift,float turn,int value){
            var item=new Coop29Item{kind=kind,x=at.x,y=at.y,lift=lift,yaw=turn,data=value};
            if(Coop29Host){int number=0;Coop29AddDrop(item,ref number);return;}
            if(coop29Keeper!=Coop16Me||coop29DropCount==coop29DropsWaiting.Length)return;
            item.number=coop29Serial;
            coop29DropsWaiting[(coop29DropHead+coop29DropCount++)%coop29DropsWaiting.Length]=item;
        }
        void Coop29SendDrops(){
            if(!coop16Client||coop29Pending[Coop29LeaveCar].open)return;
            while(coop29DropCount>0){
                var t=coop29DropsWaiting[coop29DropHead];
                bool current=coop29Keeper==Coop16Me&&coop29Serial==t.number;
                if(current&&!Coop29Ask(Coop29LeaveCar,t.kind,t.number,new Vector2(t.x,t.y),t.data,null))return;
                coop29DropHead=(coop29DropHead+1)%coop29DropsWaiting.Length;coop29DropCount--;
                if(current)return;
            }
        }
        bool Coop29NearKeeper(int seat,int serial,Vector2 point,float radius){
            if(!Coop29Host||!Coop29IsKeeper(seat)||coop29Serials[seat]!=serial)return false;
            for(int i=1;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(g.here&&g.heard&&Coop29Keeper(i)==seat&&(g.map-point).sqrMagnitude<=radius*radius)return true;
            }
            return false;
        }
        bool Coop29KeeperDrop(in Coop29Request q){
            var at=new Vector2(q.x,q.y);
            if(q.sub!=Coop29LeaveCar||!Coop29NearKeeper(q.seat,q.index,at,135))return false;
            bool gun=q.kind==5;
            if(gun?q.value!=Coop29Item.Gun(Guns27FolkRounds,7):
                q.kind!=7||q.value<Street13DropLeast||q.value>Street13DropMost)return false;
            if(!coop29DropRate[q.seat].Take(Coop16Now))return false;
            int number=0;
            Coop29AddDrop(new Coop29Item{kind=q.kind,x=q.x,y=q.y,lift=town.WalkLift(at)+(gun?.025f:.04f),data=q.value},ref number);
            return number!=0;
        }
        // NPC flashes have no player shot to match. Their seq carries the
        // keeper generation. They never carry damage or a hit verdict.
        bool Coop29KeeperFlash(int from,in Coop29Fired shot){
            if(shot.shooter!=2||shot.weapon!=2||shot.verdict!=0||shot.what!=0||shot.hit!=0||
                !Coop29NearKeeper(from,shot.seq,new Vector2(shot.x,-shot.z),50))return false;
            if(Coop16Now<coop29NpcFlashAt[from]||!Coop16MayPassOn(from,Coop29Channel.News))return true;
            coop29NpcFlashAt[from]=Coop16Now+.25;
            if(coop16.ReliableId>=0)fix128KeeperFire[from]=(shot,(ushort)(coop16.ReliableId+1));
            Coop29Broadcast(shot,from);
            return true;
        }
        readonly double[] coop29Expiry=new double[256];
        readonly int[] coop29DropNumber=new int[256];
        double coop29DropAt;
        void Coop29ClearDrops(){
            for(int i=0;i<guns27Drops.Length;i++)if(guns27Drops[i].number!=0)guns27Drops[i]=default;
            for(int i=0;i<street13Drops.Length;i++)if(street13Drops[i].number!=0)street13Drops[i]=default;
            Array.Clear(coop29DropNumber,0,coop29DropNumber.Length);coop29DropAt=0;
        }
        void Coop29WorldTick(){
            Coop29SendDrops();
            if(Coop16Now<coop29DropAt)return;
            coop29DropAt=Coop16Now+.1;
            for(int i=0;i<guns27Drops.Length;i++)if(guns27Drops[i].number!=0)guns27Drops[i].on=false;
            for(int i=0;i<street13Drops.Length;i++)if(street13Drops[i].number!=0)street13Drops[i].on=false;
            int gun=0,cash=0,count=0;
            Coop29Item[] items=null;
            Coop29ReadThings(ref items,ref count);
            for(int i=0;i<count;i++){
                ref var t=ref items[i];
                if(t.kind!=5&&t.kind!=7&&t.kind!=3)continue;
                if(t.kind!=3&&Coop29Host){
                    int slot=t.number&255;
                    if(coop29DropNumber[slot]!=t.number){
                        coop29DropNumber[slot]=t.number;
                        coop29Expiry[slot]=Coop16Now+(t.kind==5?Guns27DropStays:60);
                    }else if(Coop16Now>=coop29Expiry[slot]){Coop29ExpireDrop(t.number);count--;i--;continue;}
                }
                var map=new Vector2(t.x,t.y);
                float d=(map-Coop29Home).sqrMagnitude;
                if(t.kind==3){if(d<100*100)Coop29Flat(map,(byte)t.Tyres);continue;}
                if(coop16ServerOn||d>120*120)continue;
                var at=data.World(map,t.lift);
                if(t.kind==5&&gun<guns27Drops.Length)
                    guns27Drops[gun++]=new Guns27Drop{on=true,map=map,at=at,rounds=t.Rounds,row81=t.Row==Arms29.Carbine81?Arms29.Carbine81:7,yaw=t.yaw*Mathf.Rad2Deg,number=t.number};
                if(t.kind==7&&cash<street13Drops.Length)
                    street13Drops[cash++]=new Street13Drop{on=true,map=map,at=at,amount=t.data,number=t.number};
                if(d>1.3f*1.3f||!Feet13||Move10Limp||street13Outcome!=0||coop29Pending[Coop29Pickup].open)continue;
                int row81=t.Row==Arms29.Carbine81?Arms29.Carbine81:7;
                if(t.kind==5&&Arms29Owns(row81)&&arms29Rounds[row81]>=Arms29.Rows[row81].most)continue;
                Coop29Ask(Coop29Pickup,t.kind,t.number,map,0,t.kind==5?Coop29GunPicked:Coop29Paid);
                break;
            }
        }
        void Coop29GunPicked(bool yes,int value){if(yes)Guns27Give(value&255,(value>>8)==Arms29.Carbine81?Arms29.Carbine81:7);}
        void Coop29Paid(bool yes,int value){if(yes)StreetPay(value,"picked up");}
        // A combat fall can be followed by a stomp. A knockout, a protected
        // activity and the post-recovery grace period never advertise this pose.
        const int Coop29PronePose=34; // 32 stomp, 33 boat
        bool Coop29Prone(int seat){
            if(!coop16On||!Coop29PlayerSeat(seat)||Coop16Now<coop29Grace[seat])return false;
            if(seat!=Coop16Me){
                var g=coop16Guests[seat];
                return g.here&&g.heard&&(g.flags&(F16Walking|F16Down|F16Indoors|F16Riding))==(F16Walking|F16Down)&&g.pose.pose==Coop29PronePose;
            }
            return m10Doll!=null&&!m10Doll.rising&&m10LastKnock=="blow"&&street13Health>0&&street13Outcome==0&&
                page==0&&!typing&&!Shops15Host.Pad16MenuUp&&!window16&&!coop16Menu&&!cleanFrame&&rooms19Room==null&&!aboard14&&
                !Heist29Fades()&&missions13FadeLeft<=0&&(Events16Host.Live==null||!Events16Host.Live.Events16TakesPart);
        }
        void Coop29WeaponPose(ref Coop29Pose p){
            if(Coop29Prone(Coop16Me)){p.pose=Coop29PronePose;p.held=0;return;}
            if(!walking||Move10Limp||street13Outcome!=0||p.pose==28)return;
            int row=arms29Held;
            if(row!=0)p.held=Arms29.Rows[row].wire;
            if(fight30Stomp>=0)return;
            if(Guns27Out&&!Move10Busy){
                p.pose=guns27Reload>0?7:Valley.Time-guns27FiredAt<.15f?6:5;
                // Reloading: how far. Else how it is held: 255 aimed, 128 running, 0 lowered.
                p.phase=guns27Reload>0?Mathf.RoundToInt(255*Mathf.Clamp01(1-guns27Reload/Arms29.Rows[row].reload))
                    :guns27Aiming?255:guns27Speed>2.8f?128:0;
                p.aim=90;
                if(lens&&guns27Aiming)p.aim=90+Mathf.RoundToInt(Mathf.Asin(lens.transform.forward.y)*Mathf.Rad2Deg);
            }else if(street13Swing>=0){
                p.pose=Knife20Drawn?4:Arms29Tool?3:street13Combo==3?2:1;
                // A bat has no aim pitch. Mark a surface contact until the next pose samples arrive.
                if(row==2&&street13Landed&&bat132Surface&&street13Swing<.42f)p.aim=91;
                p.phase=Mathf.RoundToInt(255*Mathf.Clamp01(street13Swing/(Knife20Drawn?Knife20SlashTime:Arms29SwingTime)));
            }else if(m10State==M10.Stagger){p.pose=28;p.phase=Mathf.RoundToInt(255*Mathf.Clamp01(m10Time/.26f));}
        }
        readonly float[] coop29Aimed=new float[Net16Session.MaxPeers],coop29Ran=new float[Net16Session.MaxPeers];
        // A friend's hold goes from one to the other in the time one's own does.
        void Coop29Ready(in Coop29Pose p,int seat,float speed77,float kick,out float aimed,out float run){
            bool gun=p.pose>=5&&p.pose<=7,shown=p.pose==5||p.pose==6;
            coop29Aimed[seat]=Mathf.MoveTowards(coop29Aimed[seat],gun&&(shown&&p.phase>=192||kick>0)?1:0,Time.deltaTime*6);
            bool running=shown?p.phase>=64&&p.phase<192:!gun&&speed77>2.8f;
            coop29Ran[seat]=Mathf.MoveTowards(coop29Ran[seat],running?1:0,Time.deltaTime*5);
            aimed=coop29Aimed[seat];run=coop29Ran[seat];
        }
        // Fill the frames between 20 Hz samples. Never predict past one missing packet.
        static float Progress77(Coop16Guest guest,in Coop29Pose p,int row,float dt){
            float sample=p.phase/255f;
            if(guest==null)return sample;
            float duration=p.pose==7?Arms29.Rows[row].reload:p.pose==3||p.pose==4?Arms29.Rows[row].swing:0;
            if(duration>0&&guest.motion77==p.pose&&p.phase>=guest.sample77){
                float next=guest.progress77+dt/duration;
                guest.progress77=Mathf.Clamp(next,sample,Mathf.Min(1,sample+.05f/duration));
            }else guest.progress77=sample;
            guest.motion77=p.pose;guest.sample77=p.phase;
            return guest.progress77;
        }
        // A peer sends the held row and swing phase. Solve against the receiving rig.
        bool Coop29WeaponPeer(in Coop29Pose p,CastRig rig,int seat,Coop16Guest guest77=null,float dt77=0){
            float kick=guest77==null?0:Mathf.Clamp01(1-(Valley.Time-guest77.firedAt77)/.18f);
            Coop29Ready(p,seat,guest77?.speed??0,kick,out float aimed,out float run);
            if(p.pose==7)ReloadSound76(seat,Arms29.OfWire(p.held),p.phase/255f,rig.right.wrist.position);
            else reloadPhase76[seat]=0;
            int row=Arms29.OfWire(p.held);
            if(row==0||p.pose==Fight30StompPose||p.pose==28)return false;
            float progress=Progress77(guest77,p,row,dt77);
            float reload=p.pose==7?progress:0;
            Matrix4x4 pose;
            if(row<Arms29.FirstGun){
                float swing=p.pose==3||p.pose==4?progress:-1;
                pose=Arms29HoldTool(rig,row,swing,row==2?Mathf.Abs(guest77?.speed??0):run);
            }else{
                if(guest77!=null)Idle133Track(rig).gunCheck=p.pose==5&&p.phase<64?p.phase/63f:0;
                var aim=Quaternion.AngleAxis(90-p.aim,rig.body.right)*rig.body.forward;
                pose=row<=8?Arms29HoldShort(rig,row,aim,reload,aimed,kick,run):Arms29HoldLong(rig,row,aim,aimed,run,reload,kick);
            }
            if(guest77!=null)Idle133Weapon(rig,row,dt77,ref pose,p.pose==3||p.pose==4?progress:-1,reload);
            if(row>=Arms29.FirstGun)OpenCases70(seat,row,pose,reload,Arms29.Rows[row].magazine);
            // Friends render after the local pool has reset its write cursor.
            Wheels32Put(coop16KnifeProps,row,pose,reload,0,kick);
            return true;
        }
    }
}
