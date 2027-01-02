using System;
using UnityEngine;
using Amherst.Net16;

// Payloads exclude the message kind. Array fields are reusable buffers. Read on
// a scratch value and publish only after success. Distances on the wire are cm.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte C29Shot=33,C29Fired=34,C29Ask=35,C29Say=36,C29Scene=37,C29Throw=38,C29Thing=39,C29Look=40,C29Bump=41,C31Damage=45;
        // Smoke1: rear axle. Smoke2: front axle.
        const int F16Safe=8192,F16Smoke1=16384,F16Smoke2=32768;
        const int Coop29Pickup=1,Coop29Call=2,Coop29GiveUp=3,Coop29Escape=4,Coop29Hold=5,Coop29Release=6,
            Coop29Insult=7,Coop29Night=8,Coop29StartScene=9,Coop29FinishScene=10,Coop29Tyre=11,Coop29Break=12,
            Coop29LeaveCar=13,Coop29TakeCar=14,Coop29BoardBus=15,Coop29Stock85=16,Coop29Study85=17,Coop29Skip85=18,Coop29Bay85=19,Coop29Sleep85=20,Coop29AskCount=Coop29Sleep85;
        static bool Coop29Done(Net16Reader r,bool valid=true)=>r.Ok=r.Ok&&valid&&r.Left==0;
        static bool Coop29Seat(int s)=>s>=0&&s<Net16Session.MaxPeers;
        static bool Coop29Optional(int s)=>s==255||Coop29Seat(s);
        static bool Coop29Target(int kind,int index)=>kind<=6&&(kind!=2||index<Street13OfficerCount)&&(kind<5||Coop29Seat(index));
        static int Coop29GunRange(int held)=>held switch {2=>90,36=>110,37=>45,38=>130,39=>100,40=>125,41=>130,_=>0};
        static bool Coop29Weapon(int w)=>w<=2||w>=32&&w<=63;
        static float Coop29Limit(float value,float min,float max)=>float.IsNaN(value)?0:Math.Clamp(value,min,max);
        static float Coop29Coord(float value)=>Coop29Limit(value,-Coop16Edge,Coop16Edge);
        static float Coop29Yaw(float value)=>Math.Abs(value)<=3.1416f?value:(float)Math.IEEERemainder(value,Math.PI*2);
        static float Coop29Pitch(float value)=>Coop29Limit(value,-1.5708f,1.5708f);
        static float Coop29Amount(float value)=>Coop29Limit(value,0,300);
        static float Coop29Coord(Net16Reader r)=>r.Fixed32(100,Coop16Edge);
        static float Coop29Angle(Net16Reader r,bool pitch=false){
            float a=r.Fixed16(10000);
            if(Math.Abs(a)>(pitch?1.5709f:3.1417f))r.Ok=false;
            return a;
        }
        struct Coop29Pose {
            public int pose,phase,held,aim,lamps,carsClear,menClear;
            internal bool crouch511;
            internal byte reset536;
            internal bool CanCrouch536=>pose is 0 or 5 or 6 or 7;
            public bool Gun=>held==2||held>=36&&held<=41;
            public void Write(Net16Writer w){
                w.Byte(pose);w.Byte(phase);w.Byte(held);w.Byte(Math.Clamp(aim,0,180));
                w.Byte((lamps&15)|(crouch511?16:0)|(reset536<<5));w.Byte(carsClear);w.Byte(menClear);
            }
            public bool Read(Net16Reader r,bool player85=false){
                pose=r.Byte();phase=r.Byte();held=r.Byte();aim=r.Byte();lamps=r.Byte();carsClear=r.Byte();menClear=r.Byte();
                reset536=(byte)(lamps>>5);
                if(player85)lamps&=31;
                // Leave the full weapon phase, aim and stride available.
                crouch511=CanCrouch536&&(lamps&16)!=0;
                if(crouch511)lamps&=~16;
                // Future poses and held items are legal. Draw unknown ones as empty.
                return r.Ok=r.Ok&&aim<=180&&lamps<16&&(player85||r.Left==0);
            }
        }
        struct Path85 {
            internal float ax85,ay85,bx85,by85,x85,y85,down85;
            internal void Write85(Net16Writer w){
                w.Fixed16(ax85,100);w.Fixed16(ay85,100);w.Fixed16(bx85,100);w.Fixed16(by85,100);
                w.Fixed16(x85,100);w.Fixed16(y85,100);w.Byte((int)Math.Clamp(down85*100,0,255));
            }
            internal void Read85(Net16Reader r){
                ax85=r.Fixed16(100);ay85=r.Fixed16(100);bx85=r.Fixed16(100);by85=r.Fixed16(100);
                x85=r.Fixed16(100);y85=r.Fixed16(100);down85=r.Byte()*.01f;
                if(Math.Abs(ax85)>250||Math.Abs(ay85)>250||Math.Abs(bx85)>250||Math.Abs(by85)>250||
                    Math.Abs(x85)>250||Math.Abs(y85)>250)r.Ok=false;
            }
        }
        partial struct Coop29Player {
            internal bool echo85,back85;
            internal float ex85,ey85,turn85,clock85;
            internal int gait85,step85,seed85,state85,count85;
            internal Path85 first85,second85,third85,fourth85,fifth85;
            internal Path85 Route85(int i)=>i switch {0=>first85,1=>second85,2=>third85,3=>fourth85,_=>fifth85};
            internal void SetRoute85(int i,Path85 path){
                switch(i){
                    case 0:first85=path;break;
                    case 1:second85=path;break;
                    case 2:third85=path;break;
                    case 3:fourth85=path;break;
                    default:fifth85=path;break;
                }
            }
            partial void Coop29LocalSight();
            public int seat,stamp,flags,person,finish,type,paint,loan,ride,pace,run,stride,lean,race,gate;
            public float x,y,z,mapX,mapY,yaw,pitch,roll,speed,steer,parkX,parkY,parkYaw;
            public Coop29Pose pose;
            internal int cars128Id;
            internal Vector2 palm511;
            internal bool ExplicitPalm511=>pose.pose==10&&pose.aim==Palm536;
            // The walker can reach a ledge while the empty car still rolls.
            internal float coastSpeed536,coastDoor536;
            internal int Coast536=>(flags&(F16Walking|F16Riding|F16Indoors|F16Triumph))==F16Walking&&
                ((flags&F16Parked)!=0||loan>0)?ride&48:0;
            public void Write(Net16Writer w){
                w.Byte(seat);w.I32(stamp);w.U16(flags);w.Byte(person);w.Byte(finish);w.Byte(type);w.Byte(paint);
                w.Byte(loan);w.Byte(ride);
                w.Fixed32(x,200);w.Fixed32(y,200);w.Fixed32(z,200);w.Fixed32(mapX,200);w.Fixed32(mapY,200);
                w.Fixed16(Coop29Yaw(yaw),10000);w.Fixed16(pitch,100);w.Fixed16(roll,100);w.Fixed16(speed,200);w.Fixed16(steer,100);
                w.Byte(pace);w.Byte(run);w.Byte(stride);w.Fixed32(parkX,200);w.Fixed32(parkY,200);w.Fixed16(parkYaw,10000);
                w.Byte(lean);w.Byte(race);w.Byte(gate);Coop29LocalSight();pose.Write(w);
                if(ExplicitPalm511){
                    w.Byte(128+Mathf.RoundToInt(palm511.x*100));w.Byte(128+Mathf.RoundToInt(palm511.y*100));
                }
                if(Coast536!=0){w.Fixed16(coastSpeed536,100);w.Byte(Coop29Phase(coastDoor536));}
                if(cars128Id!=0){w.Byte(128);w.I32(cars128Id);}
                if(!echo85&&count85==0)return;
                w.Byte(85);w.Byte(count85|(echo85?8:0));
                if(echo85){
                    w.Fixed16(ex85,100);w.Fixed16(ey85,100);w.Fixed16(Coop29Yaw(turn85),10000);
                    w.Byte(gait85);w.Byte(step85);
                }
                if(count85==0)return;
                w.I32(seed85);w.Byte(state85|(back85?8:0));w.U16((int)Math.Clamp(clock85*100,0,65535));
                for(int i=0;i<count85;i++)Route85(i).Write85(w);
            }
            public bool Read(Net16Reader r){
                seat=r.Byte();stamp=r.I32();flags=r.U16();person=r.Byte();finish=r.Byte();type=r.Byte();paint=r.Byte();
                loan=r.Byte();ride=r.Byte();
                x=r.Fixed32(200,Coop16Edge);y=r.Fixed32(200,Coop16Edge);z=r.Fixed32(200,Coop16Edge);
                mapX=r.Fixed32(200,Coop16Edge);mapY=r.Fixed32(200,Coop16Edge);
                yaw=Coop29Angle(r);pitch=r.Fixed16(100);roll=r.Fixed16(100);speed=r.Fixed16(200);steer=r.Fixed16(100);
                pace=r.Byte();run=r.Byte();stride=r.Byte();parkX=r.Fixed32(200,Coop16Edge);parkY=r.Fixed32(200,Coop16Edge);
                parkYaw=Coop29Angle(r);lean=r.Byte();race=r.Byte();gate=r.Byte();
                pose=default;echo85=false;count85=0;
                if(r.Left>0&&!pose.Read(r,true))return false;
                palm511=default;
                if(ExplicitPalm511){
                    palm511=new Vector2(r.Byte()-128,r.Byte()-128)*.01f;
                    if(palm511.x<-.19f||palm511.x>.43f||palm511.y< -1||palm511.y>.61f)return r.Ok=false;
                }
                coastSpeed536=coastDoor536=0;
                if(Coast536!=0){coastSpeed536=r.Fixed16(100);coastDoor536=r.Byte()/255f;}
                cars128Id=0;
                if(r.Left>0&&r.Data[r.At]==128){r.Byte();cars128Id=r.I32();}
                if(r.Left>0){
                    if(r.Byte()!=85)return r.Ok=false;
                    int kinds=r.Byte();
                    count85=kinds&7;echo85=(kinds&8)!=0;
                    if(kinds==0||kinds>=16||count85>5)return r.Ok=false;
                    if(echo85){
                        ex85=r.Fixed16(100);ey85=r.Fixed16(100);turn85=Coop29Angle(r);
                        gait85=r.Byte();step85=r.Byte();
                        if(ex85*ex85+ey85*ey85>120*120)return r.Ok=false;
                    }
                    if(count85!=0){
                        seed85=r.I32();int mode=r.Byte();back85=(mode&8)!=0;state85=mode&7;
                        clock85=r.U16()*.01f;
                        if(mode>=16||state85>4)return r.Ok=false;
                        for(int i=0;i<count85;i++){Path85 path=default;path.Read85(r);SetRoute85(i,path);}
                    }
                }
                return Coop29Done(r,Coop29Seat(seat)&&stamp>=0&&paint<12&&
                    (type<Cars18.Loaded||type==Bike29Type&&(flags&(F16Triumph|F16Other))==F16Triumph&&(ride&64)==0)&&
                    loan<=Activities.Book.MaxActors&&(ride&15)<=Net16Session.MaxPeers&&
                    (ride&48)!=48&&race<=6&&Math.Abs(pitch)<=180&&Math.Abs(roll)<=180);
            }
        }
        struct Coop29Person {
            internal const int Lawn=(int)Doing.Bus+1;
            public int slot,id,rig,look,state,act,flags,pace,phase,scale,wide,wear,coat,trim;
            public float x,y,yaw,lift;
            public void Write(Net16Writer w){
                // Bit six is spare between the held and pursuit flags.
                w.Byte(slot&255);w.U16(id);w.Byte(rig);w.Byte(look);w.Byte(state|((slot>>8)&1)<<6);w.Byte(act);w.Byte(flags);
                w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Fixed16(Coop29Yaw(yaw),10000);
                w.Byte(pace);w.Byte(phase);w.Byte(scale);w.Byte(wide);w.Fixed16(lift,100);
                w.U16(wear);w.Byte(coat);w.Byte(trim);
            }
            public void Read(Net16Reader r){
                slot=r.Byte();id=r.U16();rig=r.Byte();look=r.Byte();state=r.Byte();act=r.Byte();flags=r.Byte();
                x=Coop29Coord(r);y=Coop29Coord(r);yaw=Coop29Angle(r);
                pace=r.Byte();phase=r.Byte();scale=r.Byte();wide=r.Byte();lift=r.Fixed16(100);
                wear=r.U16();coat=r.Byte();trim=r.Byte();
                slot|=(state&64)<<2;state&=~64;
                if(slot>=FolkCapacity||rig>=FolkLooks.Rigs||look>=FolkLooks.PerRig||(state&71)>4||act>Lawn||
                    act==Lawn&&(coat>=48||coat>=16&&coat%16>=13||trim>=230))r.Ok=false;
            }
        }
        const int Coop29FolkLimit=(Net16Session.Part-9)/28; // kind, stamp, local, count, keeper, serial
        struct Coop29Folk {
            public int stamp,n,keeper,serial,group;
            public bool local;
            public Coop29Person[] people;
            public void Write(Net16Writer w){
                if((uint)n>Coop29FolkLimit){w.Ok=false;return;}
                w.I32(stamp);w.Bool(local);w.Byte(n);
                for(int i=0;i<n;i++)people[i].Write(w);
                w.Byte(keeper);w.Byte(serial);
                if(group!=0){w.Byte(29);w.Byte(group);}
            }
            public bool Read(Net16Reader r){
                stamp=r.I32();int flag=r.Byte();local=flag==1;n=r.Byte();
                if(flag>1||n>Coop16FolkMost||r.Left+7>Net16Session.Part)return r.Ok=false;
                Span<ulong> slots=stackalloc ulong[(FolkCapacity+63)/64];
                slots.Clear();
                for(int i=0;i<n&&r.Ok;i++){
                    people[i].Read(r);int slot=people[i].slot;
                    if(!r.Ok)return false; // includes slot >= FolkCapacity
                    ref ulong used=ref slots[slot>>6];
                    ulong bit=1UL<<(slot&63);if((used&bit)!=0)return r.Ok=false;used|=bit;
                }
                keeper=255;serial=0;
                if(r.Left>0){keeper=r.Byte();serial=r.Byte();}
                group=0;if(r.Left>0){if(r.Byte()!=29)return r.Ok=false;group=r.Byte();}
                return Coop29Done(r,stamp>=0&&Coop29Optional(keeper)&&group<32);
            }
        }
        struct Coop29Heat {
            public int bits,radius,n,id0,clock0,id1,clock1;
            // Optional Police30 tail: tracked, seen, searching, cuffed, own car mask and last sighting.
            public int status,own;
            public float lastX,lastY;
            public float x,y;
            public void Write(Net16Writer w){
                w.Byte(Math.Clamp(n,0,2));w.Byte(bits&15);
                if((bits&8)!=0){w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.U16(Math.Clamp(radius,0,65535));}
                if(n>0){w.U16(id0);w.Byte(Math.Clamp(clock0,0,255));}if(n>1){w.U16(id1);w.Byte(Math.Clamp(clock1,0,255));}
                if(status!=0){
                    w.Byte(status);w.Byte(own);w.Fixed32(Coop29Coord(lastX),100);w.Fixed32(Coop29Coord(lastY),100);
                }
            }
            public bool Read(Net16Reader r,bool more73=false){
                this=default;n=r.Byte();bits=r.Byte();
                if((bits&8)!=0){x=Coop29Coord(r);y=Coop29Coord(r);radius=r.U16();}
                if(n>0){id0=r.U16();clock0=r.Byte();}if(n>1){id1=r.U16();clock1=r.Byte();}
                if(r.Left>0){
                    status=r.Byte();own=r.Byte();lastX=Coop29Coord(r);lastY=Coop29Coord(r);
                    if(status<16||status>31||own>=64)return r.Ok=false;
                }
                if(bits>=16||n>2)return r.Ok=false;
                return more73?r.Ok:Coop29Done(r);
            }
        }
        struct Coop29Unit {
            public float x,y,yaw;
            public int cop;
            public void Write(Net16Writer w){w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Fixed16(Coop29Yaw(yaw),10000);}
            public void Read(Net16Reader r){x=Coop29Coord(r);y=Coop29Coord(r);yaw=Coop29Angle(r);}
        }
        struct AirWire73 {
            internal int flags73,hits73;
            internal float x73,y73,z73,bx73,by73,bz73,pitch73,yaw73,roll73;
            internal void Write73(Net16Writer w){
                w.Byte(flags73);w.Byte(hits73);
                w.Fixed32(x73,100);w.Fixed32(y73,100);w.Fixed32(z73,100);
                w.Fixed32(bx73,100);w.Fixed32(by73,100);w.Fixed32(bz73,100);
                w.Fixed16(pitch73,80);w.Fixed16(yaw73,80);w.Fixed16(roll73,80);
            }
            internal void Read73(Net16Reader r){
                flags73=r.Byte();hits73=r.Byte();
                x73=Coop29Coord(r);y73=Coop29Coord(r);z73=Coop29Coord(r);
                bx73=Coop29Coord(r);by73=Coop29Coord(r);bz73=Coop29Coord(r);
                pitch73=r.Fixed16(80);yaw73=r.Fixed16(80);roll73=r.Fixed16(80);
                if(flags73>=32||(flags73&6)==6)r.Ok=false;
            }
        }
        struct Coop29Police {
            internal AirWire73[] air73;
            internal int mask73;
            public int stamp,stars,mask,men;
            public Coop29Unit[] cars,officers;
            public Coop29Heat heat;
            public void Write(Net16Writer w){
                w.I32(stamp);w.Byte(Math.Clamp(stars,0,5));w.Byte(mask&((1<<Street13CopCount)-1));
                for(int i=0;i<Street13CopCount;i++)if((mask>>i&1)!=0)cars[i].Write(w);
                w.Byte(men&((1<<Street13OfficerCount)-1));
                for(int i=0;i<Street13OfficerCount;i++)if((men>>i&1)!=0){officers[i].Write(w);w.Byte((officers[i].cop&248)|Math.Min(officers[i].cop&7,Street13CopCount-1));}
                heat.Write(w);
                if(mask73!=0){
                    w.Byte(73);w.Byte(mask73);
                    for(int i=0;i<Net16Session.MaxPeers;i++)if((mask73&(1<<i))!=0)air73[i].Write73(w);
                }
            }
            public bool Read(Net16Reader r){
                stamp=r.I32();stars=r.Byte();mask=r.Byte();
                for(int i=0;i<Street13CopCount;i++)if((mask>>i&1)!=0)cars[i].Read(r);
                men=r.Byte();
                for(int i=0;i<Street13OfficerCount;i++)if((men>>i&1)!=0){
                    officers[i].Read(r);int c=officers[i].cop=r.Byte();
                    if((c&7)>=Street13CopCount)r.Ok=false;
                }
                heat=default;if(r.Left>0)heat.Read(r,true);
                mask73=0;
                if(r.Left>0){
                    if(heat.status==0||air73==null||r.Byte()!=73)return r.Ok=false;
                    mask73=r.Byte();
                    if(mask73==0||mask73>=1<<Net16Session.MaxPeers)return r.Ok=false;
                    for(int i=0;i<Net16Session.MaxPeers;i++)if((mask73&(1<<i))!=0)air73[i].Read73(r);
                }
                return Coop29Done(r,stamp>=0&&stars<=5&&mask<1<<Street13CopCount&&men<1<<Street13OfficerCount);
            }
        }
        // 32..40 are assigned to Arms29. Reserve the last extension code for the boot.
        const int Fight30Kick=63;
        partial void Coop29Contact(in Coop29Blow blow,int slot,ref bool fall);
        struct Coop29Blow {
            public int seat,serial,target,index,how,speed,seen;
            public float yaw;
            public void Write(Net16Writer w){
                w.Byte(seat);w.Byte(serial);w.Byte(target);w.U16(index);w.Byte(how);w.Fixed16(Coop29Yaw(yaw),10000);w.Byte(Math.Clamp(speed,0,255));w.I32(Math.Max(0,seen));
            }
            public bool Read(Net16Reader r){
                seat=r.Byte();serial=r.Byte();target=r.Byte();index=r.U16();how=r.Byte();yaw=Coop29Angle(r);speed=r.Byte();seen=r.I32();
                return Coop29Done(r,Coop29Seat(seat)&&(target==1||target==2||target==5)&&Coop29Target(target,index)&&(how<=4||how>=32&&how<=63)&&seen>=0);
            }
        }
        struct Coop29Crime {
            public float weight,least;
            public int seat,victim,bits,serial,callers,id0,id1;
            public void Write(Net16Writer w){w.F32(weight);w.F32(least);w.Byte(seat);w.U16(victim);w.Byte(bits);
                if(callers>0){w.Byte(serial);w.Byte(callers);w.U16(id0);if(callers==2)w.U16(id1);}
            }
            public bool Read(Net16Reader r,int from=0){
                weight=r.F32(0,6);least=r.F32(0,6);seat=from;victim=65535;bits=0;
                if(r.Left>0){seat=r.Byte();victim=r.U16();bits=r.Byte();}
                callers=serial=id0=id1=0;
                if(r.Left>0){
                    serial=r.Byte();callers=r.Byte();id0=r.U16();if(callers==2)id1=r.U16();
                    if(bits!=1||callers<1||callers>2)return r.Ok=false;
                }
                return Coop29Done(r,Coop29Seat(seat)&&bits<=1);
            }
        }
        struct Coop29Outcome {
            public int what;
            public void Write(Net16Writer w)=>w.Byte(what);
            public bool Read(Net16Reader r){what=r.Byte();return Coop29Done(r,what<=3);}
        }
        struct Coop29Hurt {
            public float amount,yaw;
            public int seat,how,by,bits;
            public void Write(Net16Writer w){
                w.F32(Coop29Amount(amount));w.Byte(seat);w.Byte(how);w.Byte(by);w.Fixed16(Coop29Yaw(yaw),10000);w.Byte(bits&3);
            }
            public bool Read(Net16Reader r){
                this=default;amount=r.F32(0,300);seat=by=255;
                if(r.Left>0){seat=r.Byte();how=r.Byte();by=r.Byte();yaw=Coop29Angle(r);bits=r.Byte();}
                return Coop29Done(r,Coop29Optional(seat)&&Coop29Optional(by)&&(how<=6||how>=32&&how<=63)&&bits<4);
            }
        }
        struct Coop29Arrest {
            public int bits;
            public void Write(Net16Writer w)=>w.Byte(bits);
            public bool Read(Net16Reader r){bits=r.Left>0?r.Byte():0;return Coop29Done(r,bits<=1);}
        }
        struct Coop29Finish { public int seat;public float time; }
        struct Coop29Race {
            public int sub,race,starter,n;
            public float seconds;
            public Coop29Finish[] finishers;
            public void Write(Net16Writer w){
                w.Byte(sub);w.Byte(race);w.Byte(starter);if(sub!=0)w.F32(seconds);
                if(sub==2){w.Byte(n);for(int i=0;i<n;i++){w.Byte(finishers[i].seat);w.F32(finishers[i].time);}}
            }
            public bool Read(Net16Reader r){
                sub=r.Byte();race=r.Byte();starter=r.Byte();seconds=sub==0?0:r.F32(0,float.MaxValue);n=sub==2?r.Byte():0;
                if(n>Net16Session.MaxPlayers)return r.Ok=false;
                int mask=0;
                for(int i=0;i<n;i++){
                    int s=finishers[i].seat=r.Byte();finishers[i].time=r.F32(0,float.MaxValue);
                    if(!Coop29Seat(s)||(mask>>s&1)!=0)return r.Ok=false;
                    mask|=1<<s;
                }
                return Coop29Done(r,sub<=2&&race<6&&Coop29Seat(starter));
            }
        }
        struct Coop29Ray {
            public int what,index,distance,yaw,pitch,seen;
            public void Write(Net16Writer w){
                w.Byte(what);w.U16(index);w.U16(Math.Clamp(distance,0,65535));
                // Offsets are signed hundredths of a degree, relative to the packet muzzle.
                w.I16(yaw);w.I16(pitch);w.I32(Math.Max(0,seen));
            }
            public void Read(Net16Reader r){
                what=r.Byte();index=r.U16();distance=r.U16();yaw=r.I16();pitch=r.I16();seen=r.I32();
                if(what>=32||!((what&7)==7?index<2:Coop29Target(what&7,index))||seen<0)r.Ok=false;
            }
        }
        struct Coop29Shot {
            public int seat,serial,seq,weapon,n;
            public float x,y,z,yaw,pitch;
            public Coop29Ray[] rays;
            // Weapon 39 packs consecutive bullets. Shotgun pellets share one trigger.
            public int Bullets=>weapon==39?Math.Clamp(n,1,8):1;
            public int NextSequence(int previous)=>(previous+Bullets)&255;
            public void Write(Net16Writer w){
                w.Byte(seat);w.Byte(serial);w.Byte(seq);w.Byte(weapon);
                w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Fixed32(Coop29Coord(z),100);w.Fixed16(Coop29Yaw(yaw),10000);w.Fixed16(Coop29Pitch(pitch),10000);
                int count=Math.Clamp(n,0,8);w.Byte(count);for(int i=0;i<count;i++)rays[i].Write(w);
            }
            public bool Read(Net16Reader r){
                seat=r.Byte();serial=r.Byte();seq=r.Byte();weapon=r.Byte();
                x=Coop29Coord(r);y=Coop29Coord(r);z=Coop29Coord(r);yaw=Coop29Angle(r);pitch=Coop29Angle(r,true);
                n=r.Byte();if(n>8)return r.Ok=false;
                for(int i=0;i<n;i++)rays[i].Read(r);
                return Coop29Done(r,Coop29Seat(seat)&&Coop29Weapon(weapon));
            }
        }
        // Sequence is the last bullet in the batch. Charge pellets once, automatic
        // bullets individually, with room for the interval spent collecting a batch.
        struct Coop29Cadence {
            bool started;
            int last;
            double at,credit;
            public bool Take(in Coop29Shot shot,double now){
                int bullets=shot.Bullets;
                if(started){
                    int delta=(shot.seq-last)&255;
                    if(delta<bullets||delta>127)return false;
                }
                // A rejected burst must not lock out the next in-order packet.
                last=shot.seq;
                double rate=shot.weapon switch {36=>2,37=>2.5,38=>.75,39=>9,40=>10,41=>5,_=>3};
                double left=started?Math.Min(2+rate*(shot.weapon==39?.34:0),credit+(now-at)*rate):Math.Max(2,bullets);
                if(left+.000001<bullets)return false;
                credit=left-bullets;at=now;started=true;
                return true;
            }
        }
        struct Coop29Fired {
            public int shooter,index,weapon,distance,what,hit,verdict,seq;
            public float x,y,z,yaw,pitch;
            public void Write(Net16Writer w){
                w.Byte(shooter);w.U16(index);w.Byte(weapon);
                w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Fixed32(Coop29Coord(z),100);w.Fixed16(Coop29Yaw(yaw),10000);w.Fixed16(Coop29Pitch(pitch),10000);
                w.U16(Math.Clamp(distance,0,65535));w.Byte(what);w.U16(hit);w.Byte(verdict&(what==5?3:15));w.Byte(seq);
            }
            public bool Read(Net16Reader r){
                shooter=r.Byte();index=r.U16();weapon=r.Byte();
                x=Coop29Coord(r);y=Coop29Coord(r);z=Coop29Coord(r);yaw=Coop29Angle(r);pitch=Coop29Angle(r,true);
                distance=r.U16();what=r.Byte();hit=r.U16();verdict=r.Byte();seq=r.Byte();
                return Coop29Done(r,shooter<=2&&(shooter!=0||Coop29Seat(index))&&(shooter!=1||index<Street13OfficerCount)
                    &&Coop29Weapon(weapon)&&Coop29Target(what,hit)&&verdict<(what==5?4:16));
            }
        }
        // Message 34 has no serial. Bind a keeper's reply to the original 33
        // instead of trusting a sequence from a previous keeper or seat occupant.
        struct Coop29ExpectedShot {
            int keeper,serial,seq,weapon,seat;
            float x,y,z;
            double until;
            public void Remember(in Coop29Shot shot,int who,double now){
                keeper=who;serial=shot.serial;seq=shot.seq;weapon=shot.weapon;seat=shot.seat;
                x=shot.x;y=shot.y;z=shot.z;until=now+15;
            }
            public bool queued;
            public readonly bool Matches(in Coop29Fired f,int from,int current,int generation,double now){
                if(keeper<=0||keeper!=from||keeper!=current||serial!=generation||now>until||
                    f.shooter!=0||f.index!=seat||f.seq!=seq||f.weapon!=weapon||
                    Math.Abs(f.x-x)>.02f||Math.Abs(f.y-y)>.02f||Math.Abs(f.z-z)>.02f)return false;
                return true;
            }
        }
        static bool Coop29CrowdAsk(int sub)=>sub==Coop29Call||sub>=Coop29Hold&&sub<=Coop29Insult;
        struct Coop29Request {
            public int seat,sub,seq,serial,kind,index,value;
            internal int cars128Id;
            public bool answer,yes;
            public float x,y;
            public void Write(Net16Writer w){
                w.Bool(answer);w.Byte(seat);w.Byte(sub);w.Byte(seq);w.Byte(serial);
                if(answer)w.Bool(yes);
                else{w.Byte(kind);w.U16(index);w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);}
                w.I32(value);
                if(!answer&&sub==Coop29LeaveCar&&kind==3&&cars128Id!=0)w.I32(cars128Id);
                if(!answer&&sub==Coop29Bay85)w.Byte(cars128Id);      // the model the buyer sees
            }
            public bool Read(Net16Reader r){
                this=default;int op=r.Byte();answer=op==1;seat=r.Byte();sub=r.Byte();seq=r.Byte();serial=r.Byte();
                if(answer){int b=r.Byte();if(b>1)return r.Ok=false;yes=b!=0;}
                else{kind=r.Byte();index=r.U16();x=Coop29Coord(r);y=Coop29Coord(r);}
                value=r.I32();
                if(!answer&&sub==Coop29LeaveCar&&kind==3&&r.Left==4)cars128Id=r.I32();
                if(!answer&&sub==Coop29Bay85)cars128Id=r.Byte();
                if(answer&&yes){
                    if(sub==Coop29Sleep85&&value!=0||sub==Coop29Bay85&&(uint)value>=3||sub==Coop29Skip85&&(uint)value>=256||sub>=Coop29Stock85&&sub<Coop29Skip85&&value!=0)return r.Ok=false;
                    if(sub==Coop29TakeCar&&(!Coop29Fleet(value&65535)||(uint)value>>16>=Coop29Item.BuildCount)||sub==Coop29Pickup&&(uint)value>65535)return r.Ok=false;
                    if(sub==Coop29StartScene&&((value&255)==0||value>255&&
                        (!Coop29Seat((value>>8)&15)||(value>>12)<2||(value>>12)>5)||value<0))return r.Ok=false;
                }else if(!answer){
                    if(sub==Coop29Sleep85&&(kind>1||(uint)value>=24)||sub==Coop29Bay85&&(kind>=180||index>=6||(uint)value>1)||sub==Coop29Stock85&&(kind>=3||index>=6||value!=0)||
                        sub==Coop29Study85&&value!=0||sub==Coop29Skip85&&(kind!=0||value!=0))return r.Ok=false;
                    if(sub==Coop29Tyre&&(value<=0||value>255)||sub==Coop29Break&&(uint)value>(int)Solid8Source.Transit||
                        sub==Coop29LeaveCar&&kind==1&&!Coop29Fleet(value&65535))return r.Ok=false;
                }
                return Coop29Done(r,op<=1&&Coop29Seat(seat)&&sub>=1&&sub<=Coop29AskCount);
            }
        }
        struct Coop29Say {
            public int speaker,index,tenths;
            // The keeper or dispatcher knows who asked. Zero means no assigned listener.
            internal int Face315Audience;
            public string text;
            public void Write(Net16Writer w){w.Byte(speaker|(Face315Audience<<2));w.U16(index);w.Byte(tenths);w.Text(text,120);}
            public bool Read(Net16Reader r){
                speaker=r.Byte();Face315Audience=speaker>>2;speaker&=3;
                index=r.U16();tenths=r.Byte();text=r.Text(120);
                bool valid=Face315Audience==0||speaker==1&&Face315Audience<=Net16Session.MaxPeers+1||
                    speaker==2&&Face315Audience<=Net16Session.MaxPeers;
                return Coop29Done(r,valid&&Coop29Target(speaker==3?5:speaker,index));
            }
        }
        // Scene numbers and part lengths are common. Part 1 uses the same 14-byte
        // record for people and props. Text and reward data belong to the scene.
        struct Coop29Picture {
            public int body,tint,pose,speed;
            public float x,y,face;
            public void Write(Net16Writer w){
                w.Byte(body);w.Byte(tint);w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Fixed16(face,10000);w.Byte(pose);w.Byte(speed);
            }
            public void Read(Net16Reader r){
                body=r.Byte();tint=r.Byte();x=Coop29Coord(r);y=Coop29Coord(r);face=Coop29Angle(r);pose=r.Byte();speed=r.Byte();
            }
        }
        struct Coop29Mark { public float x,y; }
        struct Coop29FieldCar { public int x,y;public float yaw; }
        struct Coop29Scene {
            public int leader,number,part,stamp,kind,phase,n,props,marks,seat,key,how,reward;
            public float x,y;
            public string text;
            public Coop29Picture[] pictures;
            public Coop29Mark[] points;
            public Coop29FieldCar[] field;
            public void Write(Net16Writer w){
                w.Byte(leader);w.Byte(number);w.Byte(part);w.I32(stamp);
                switch(part){
                    case 1:
                        w.Byte(kind);w.Byte(phase);w.Byte(n);
                        for(int i=0;i<n;i++)pictures[i].Write(w);
                        w.Byte(props);for(int i=0;i<props;i++)pictures[12+i].Write(w);
                        w.Byte(marks);for(int i=0;i<marks;i++){w.Fixed32(points[i].x,100);w.Fixed32(points[i].y,100);}
                        break;
                    case 2:w.Text(text);break;
                    case 3:w.Byte(seat);w.Byte(key);w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Byte(how);break;
                    case 4:w.I32(reward);break;
                    case 5:break;
                    case 6:for(int i=0;i<6;i++){w.I16(field[i].x);w.I16(field[i].y);w.Fixed16(field[i].yaw,10000);}break;
                    default:w.Ok=false;break;
                }
            }
            public bool Read(Net16Reader r){
                if(r.Left>399)return r.Ok=false;
                leader=r.Byte();number=r.Byte();part=r.Byte();stamp=r.I32();
                switch(part){
                    case 1:
                        kind=r.Byte();phase=r.Byte();n=r.Byte();if(n>12)return r.Ok=false;
                        for(int i=0;i<n;i++)pictures[i].Read(r);
                        props=r.Byte();if(props>12)return r.Ok=false;
                        for(int i=0;i<props;i++){
                            ref var p=ref pictures[12+i];p.Read(r);
                            if(p.pose==32?p.body>=Events16Host.Events20Causes.Length:
                                (p.pose&8)!=0&&(p.tint>=12||!Coop29Fleet(p.body|(p.tint<<8))))return r.Ok=false;
                        }
                        marks=r.Byte();if(kind>=Events16Host.Events20TotalKinds||marks!=4)return r.Ok=false;
                        for(int i=0;i<marks;i++){points[i].x=Coop29Coord(r);points[i].y=Coop29Coord(r);}
                        break;
                    case 2:
                        text=r.Text(255);
                        if(text.StartsWith("@",StringComparison.Ordinal)&&!Coop29ReadRoster(text,leader,out _))return r.Ok=false;
                        break;
                    case 3:
                        seat=r.Byte();key=r.Byte();x=Coop29Coord(r);y=Coop29Coord(r);how=r.Byte();
                        if(!Coop29Seat(seat)||key>5||key!=5&&how>2)r.Ok=false;break;
                    case 4:
                        reward=r.I32();
                        if(reward< -(int)Events16Host.Prize.Crate5||reward==0||reward>5000)r.Ok=false;
                        break;
                    case 5:break;
                    case 6:for(int i=0;i<6;i++){field[i].x=r.I16();field[i].y=r.I16();field[i].yaw=Coop29Angle(r);}break;
                    default:return r.Ok=false;
                }
                return Coop29Done(r,Coop29Seat(leader)&&number>0&&stamp>=0);
            }
        }
        struct Coop29SceneClock {
            bool active;
            int leader,stamp;
            double lastPicture,endedUntil;
            public bool Scene128Closed=>!active&&endedUntil>0;
            public bool LedBy(int seat,double now)=>active&&leader==seat&&now-lastPicture<5;
            public void Leave(int seat,double now){
                if(active&&leader==seat)End(now);
            }
            void End(double now){active=false;endedUntil=now+60;}
            public bool Accept(in Coop29Scene scene,double now){
                if(now<endedUntil||active&&leader!=scene.leader)return false;
                if(scene.part==5){End(now);return true;}
                endedUntil=0;
                // A helper's stamp belongs to another clock. Reliable text and
                // rewards must also survive overtaking by unreliable pictures.
                if(scene.part!=1&&scene.part!=6)return true;
                if(active&&unchecked((scene.stamp-stamp)<<1)<=0)return false;
                leader=scene.leader;stamp=scene.stamp;active=true;lastPicture=now;
                return true;
            }
        }
        struct Coop29Throw {
            public int seat,what,extra,stamp;
            public float x,y,z,vx,vy,vz;
            public void Write(Net16Writer w){
                w.Byte(seat);w.Byte(what);w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Fixed32(Coop29Coord(z),100);
                w.Fixed16(vx,100);w.Fixed16(vy,100);w.Fixed16(vz,100);w.Byte(extra);w.I32(stamp);
            }
            public bool Read(Net16Reader r){
                seat=r.Byte();what=r.Byte();x=Coop29Coord(r);y=Coop29Coord(r);z=Coop29Coord(r);
                vx=r.Fixed16(100);vy=r.Fixed16(100);vz=r.Fixed16(100);extra=r.Byte();stamp=r.I32();
                return Coop29Done(r,Coop29Seat(seat)&&what>=1&&what<=3&&stamp>=0);
            }
        }
        struct Coop29Item {
            // Only numbered cars carry these words. No cash, prices or progress on the wire.
            public const int BuildCount=4*2*2*3*2*2*2*5*3;
            public int kind,number,data,build,garage;
            internal int cars128Id;
            public int Tyres=>data&15;
            public int Windows=>(data>>4)&15;
            public int Rounds=>data&255;
            public int Row=>(data>>8)&255;
            public static int Damage(int tyres,int windows)=>(tyres&15)|((windows&15)<<4);
            public static int Gun(int rounds,int row)=>Math.Clamp(rounds,0,255)+256*Math.Clamp(row,0,255);
            public float x,y,lift,yaw;
            public void Write(Net16Writer w){
                if(kind<1||kind==6||kind>9){w.Ok=false;return;}
                w.Byte(kind);w.U16(number);w.Fixed32(Coop29Coord(x),100);w.Fixed32(Coop29Coord(y),100);w.Fixed16(lift,100);w.Fixed16(Coop29Yaw(yaw),10000);w.U16(Math.Clamp(data,0,65535));
                if(Coop29Car(this)){w.U16(build);w.U16(garage);}
            }
            public void Read(Net16Reader r){
                kind=r.Byte();number=r.U16();x=Coop29Coord(r);y=Coop29Coord(r);lift=r.Fixed16(100);yaw=Coop29Angle(r);data=r.U16();
                build=garage=cars128Id=0;
                if(Coop29Car(this)){
                    build=r.U16();garage=r.U16();
                    if(build>=BuildCount||garage!=0&&garage!=65535&&(!Coop29Seat(garage>>13)||(garage&8191)==0))r.Ok=false;
                }
                if(number==0||kind<1||kind==6||kind>9||
                    kind==1&&!Coop29Fleet(data)||
                    kind==2&&!Coop29Fleet(data)&&((data>>8)<240||(data>>8)>242||(data&255)>Net16Session.MaxPeers)||
                    kind==3&&data>255||kind==4&&data>(int)Solid8Source.Transit&&!Coop29Post(data))r.Ok=false;
            }
        }
        struct Coop29Thing {
            public int op,n;
            public Coop29Item[] items;
            public void Write(Net16Writer w){
                if((uint)n>58){w.Ok=false;return;}
                w.Byte(op);w.Byte(n);for(int i=0;i<n;i++)items[i].Write(w);
                // Leave old records intact. Only cars that moved need their original number.
                for(int i=0;i<n;i++)if(Coop29Car(items[i])&&items[i].cars128Id!=0){
                    w.Byte(128);
                    for(int j=0;j<n;j++)if(Coop29Car(items[j]))w.I32(items[j].cars128Id);
                    break;
                }
            }
            public bool Read(Net16Reader r){
                op=r.Byte();n=r.Byte();if(n>58)return r.Ok=false;
                for(int i=0;i<n;i++)items[i].Read(r);
                if(r.Left>0){
                    if(r.Byte()!=128)return r.Ok=false;
                    int cars=0;
                    for(int i=0;i<n;i++)if(Coop29Car(items[i])){items[i].cars128Id=r.I32();cars++;}
                    if(cars==0)return r.Ok=false;
                }
                return Coop29Done(r,op<=3);
            }
        }
        struct Coop29Look {
            public int seat,hair,coat,trousers,band,pin,paint,finish,glass,wheels,spare0,spare1;
            public uint dents;
            public void Write(Net16Writer w){
                w.Byte(seat);w.Byte(hair);w.Byte(coat);w.Byte(trousers);w.Byte(band);w.Byte(pin);w.Byte(paint);
                w.Byte(finish);w.Byte(glass);w.Byte(wheels);w.Byte(spare0);w.Byte(spare1);w.U32(dents);
            }
            public bool Read(Net16Reader r){
                seat=r.Byte();hair=r.Byte();coat=r.Byte();trousers=r.Byte();band=r.Byte();pin=r.Byte();paint=r.Byte();
                finish=r.Byte();glass=r.Byte();wheels=r.Byte();spare0=r.Byte();spare1=r.Byte();dents=r.U32();
                return Coop29Done(r,Coop29Seat(seat)&&hair<Shops15Places.Hair.Length&&coat<Shops15Places.Cloth.Length&&
                    trousers<Shops15Places.Cloth.Length&&band<Shops15Places.Cloth.Length&&pin<=1&&paint<=Shops15Places.Paints&&
                    finish<=2&&glass<=3&&wheels<Shops15Places.Cloth.Length);
            }
        }
        struct Coop29Bump {
            public int uid,whereX,whereZ,stamp;
            public float x,z,turn;
            public void Write(Net16Writer w){
                w.U16(uid);w.Fixed16(x,100);w.Fixed16(z,100);w.Fixed16(turn,100);w.Byte(whereX);w.Byte(whereZ);w.I32(stamp);
            }
            public bool Read(Net16Reader r){
                uid=r.U16();x=r.Fixed16(100);z=r.Fixed16(100);turn=r.Fixed16(100);whereX=r.Byte();whereZ=r.Byte();stamp=r.I32();
                return Coop29Done(r,stamp>=0);
            }
        }

        // A timeout restores the prompt, never cancels the callback. Reuse the
        // original request verbatim, including its identity and position.
        struct Coop29Rate {
            double start;
            int count;
            public bool Take(double now){
                if(count==0||now-start>=1){start=now;count=0;}
                if(count>=5)return false;
                count++;return true;
            }
        }
        Coop29Rate coop29Asking;
        struct Coop29Pending {
            public bool open;
            public double sent;
            public Coop29Request request;
            public Action<bool,int> done;
        }
        struct Coop29Grant {
            public Coop29Request request;
            public int value;
            public ushort until;
        }
        readonly Coop29Pending[] coop29Pending=new Coop29Pending[Coop29AskCount+1];
        readonly Coop29Request[] coop29Answers=new Coop29Request[Coop29AskCount*Net16Session.MaxPeers];
        // A receipt is separate from the last answer for each seat and sub-code.
        readonly Coop29Grant[] coop29Grants=new Coop29Grant[Net16Session.MaxPeers*Coop29AskCount];
        readonly byte[] coop29Seq=new byte[Coop29AskCount+1];
        partial void Decide85(in Coop29Request request,ref bool yes,ref int value);
        partial void Dealer126RemoteProp(Vector2 at,ref Solid8Shape prop);
        partial void Coop29RemoteBin(in Coop29Request q,Vector2 at,float distance,ref bool yes);
        partial void Coop29AskSeen(in Coop29Request request,ref bool yes,ref int value);
        partial void Coop29AskLaw(in Coop29Request request,ref bool yes,ref int value);
        partial void Coop29AskScene(in Coop29Request request,ref bool yes,ref int value);
        // Seen restores a grant on disconnect or returns an unusable late yes
        // (13 for cars, replacement Thing otherwise).
        partial void Coop29ReturnSeen(in Coop29Request request,int value);
        bool Coop29Waiting(int sub)=>coop29Pending[sub].open&&Coop16Now-coop29Pending[sub].sent<2;
        bool Coop29Ask(int sub,int kind,int index,Vector2 at,int value,Action<bool,int> done,int cars128Id=0){
            if(!coop16On||coop16ServerOn||sub<1||sub>Coop29AskCount||Coop29Waiting(sub))return false;
            if(!Coop29Host&&!coop29Asking.Take(Coop16Now))return false;
            ref var p=ref coop29Pending[sub];
            if(!p.open){
                p.request=new Coop29Request{cars128Id=cars128Id,seat=Coop16Me,sub=sub,seq=unchecked(++coop29Seq[sub]),
                    serial=Coop29CrowdAsk(sub)?coop29Serial:0,kind=kind,index=index,x=at.x,y=at.y,value=value};
                p.open=true;p.done=done;
            }else if(done!=null&&p.request.kind==kind&&p.request.index==index&&p.request.value==value&&
                p.request.x==at.x&&p.request.y==at.y)p.done=done; // never bind a different pickup to the open ask
            p.sent=Coop16Now;
            if(Coop29Host)Coop29Decide(p.request);
            else{var w=Coop16Begin16(C29Ask);p.request.Write(w);Coop16Send(w);}
            return true;
        }
        void Coop29Decide(Coop29Request request){
            int seat=request.seat;
            int slot=seat*Coop29AskCount+request.sub-1;
            var old=coop29Answers[slot];
            if(old.answer&&old.seq==request.seq){Coop29Reply(old);return;}
            bool yes=false;int value=0;
#if AMHERST_TESTS
            if(testing&&coop29Testing&&request.kind==254&&request.sub==7){yes=true;value=++coop29GrantsTest;}
            else
#endif
            if(request.sub>=Coop29Stock85)Decide85(request,ref yes,ref value);
            else if(request.sub==Coop29BoardBus)yes=Bus30Approve(request);
            else if(request.sub==1||request.sub>=11)Coop29AskSeen(request,ref yes,ref value);
            else if(request.sub<=7)Coop29AskLaw(request,ref yes,ref value);
            else Coop29AskScene(request,ref yes,ref value);
            var reply=request;reply.answer=true;reply.yes=yes;reply.value=value;
            coop29Answers[slot]=reply;
            if(yes&&seat!=Coop16Me&&(request.sub==Coop29Pickup||request.sub==Coop29TakeCar)){
                var peer=coop16.Peers[seat];
                coop29Grants[slot]=new Coop29Grant{request=request,value=value,until=unchecked((ushort)(peer.sendNext+1))};
            }
            Coop29Reply(reply);
        }
        void Coop29Reply(Coop29Request reply){
            if(!coop16Client&&reply.seat==Coop16Me){Coop29Complete(reply);return;}
            var w=Coop16Begin16(C29Ask);reply.Write(w);
            coop16.Send(coop16Client?0:reply.seat,w.Data,w.Length,true);
        }
        void Coop29Complete(in Coop29Request reply){
            ref var p=ref coop29Pending[reply.sub];
            if(!p.open||p.request.seq!=reply.seq||p.request.serial!=reply.serial||p.request.seat!=reply.seat)return;
            var done=p.done;var request=p.request;p=default;
            if(reply.yes&&(reply.sub==Coop29Pickup||reply.sub==Coop29TakeCar)&&(street13Outcome!=0||!Feet13||Move10Limp)){
                Coop29ReturnSeen(request,reply.value);done?.Invoke(false,reply.value);return;
            }
            done?.Invoke(reply.yes,reply.value);
        }
        void Coop29ForgetAnswers(int seat){
            Array.Clear(coop29Answers,seat*Coop29AskCount,Coop29AskCount);
            Array.Clear(coop29Grants,seat*Coop29AskCount,Coop29AskCount);
        }
        void Coop29Reap(int seat,Net16Session.Peer peer,bool leaving){
            for(int i=seat*Coop29AskCount;i<(seat+1)*Coop29AskCount;i++){
                ref var g=ref coop29Grants[i];
                if(g.request.sub==0)continue;
                if(unchecked((short)(peer.sendBase-g.until))>=0)g=default;
                else if(leaving){Coop29ReturnSeen(g.request,g.value);g=default;}
            }
        }
        void Coop29ClearAsks(){
            coop29Asking=default;
            Array.Clear(coop29Pending,0,coop29Pending.Length);Array.Clear(coop29Seq,0,coop29Seq.Length);
            for(int i=0;i<Net16Session.MaxPeers;i++)Coop29ForgetAnswers(i);
        }
    }
}
