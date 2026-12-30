using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public static partial class Cars18
    {
        // Preserve the other hand-placed cars and the dimensions of compact parking spaces.
        internal static int Ordinary78(int type)=>type==Muscle?Sedan:type;
    }

    public sealed partial class Homecoming
    {
        // Alternate independent of frame rate, population density and the number of guests.
        struct Schedule78 {
            internal int seed78,turn78;
            internal float remaining78;
            internal bool Parking78=>(turn78&1)!=0;
            internal void Start78(int seed){
                seed78=seed;turn78=Valley.Hash01(seed,779)<.5f?0:1;
                remaining78=60*45*Valley.Hash01(seed,780);
            }
            internal void Next78(){
                remaining78=60*(30+15*Valley.Hash01(seed78,781+(++turn78)));
            }
        }
        Schedule78 rareSchedule78;
        float rareStep78,rareAge78;
        bool rareDriveDue78,rarePhoto78;
        int rareWitness78=-1,rareShooter78;
        int rareLot78=-1,rareBayNumber78,rareCarNumber78,rareUid78,rareTry78;
        ParkedSlot rareSlot78;
        bool RareClue78=>heat21CarKnown&&heat21CarWas/1000==10+Cars18.Muscle;
        float RareMemory78=>RareClue78?Heat21CircleTime*2:Heat21CircleTime;
        bool RareBusy78(){
            if(street13Other&&street13Type==Cars18.Muscle||rareLot78>=0)return true;
            foreach(var c in traffic)if(c.type==Cars18.Muscle)return true;
            foreach(var s in street13Left)if(s.type==Cars18.Muscle&&s.garage==0)return true;
            foreach(var s in crash8Cars)if(s!=null&&s.active&&s.type==Cars18.Muscle)return true;
            if(coop16On)foreach(int held in coop29HeldCar)if(((held-1)&255)==Cars18.Muscle)return true;
            return false;
        }
        void RareTick78(float dt){
            if(trafficNone)return;
            rareSchedule78.remaining78-=dt;
            if(rareLot78>=0)rareAge78+=dt;
            if((rareStep78-=dt)>0)return;
            rareStep78=.35f;
            if(rareLot78>=0){
                if(coop16On&&Coop29Index(rareCarNumber78)<0)RareClear78();
                else if(rareAge78>1200&&RareDistance78(rareSlot78.map)>480*480)RareClear78();
                else RareWatch78(rareSlot78.map,0);
            }
            if(rareUid78!=0){
                int uid=rareUid78;rareUid78=0;
                foreach(var c in traffic)if(c.uid==uid&&c.type==Cars18.Muscle){
                    RareWatch78(c.lane,uid);rareUid78=uid;break;
                }
            }
            if(rareSchedule78.remaining78>0||rareDriveDue78||RareBusy78())return;
            if(rareSchedule78.Parking78)RarePark78();
            else rareDriveDue78=true;
        }
        // Keep a rare body in the appearance byte when a driver leaves it or a friend takes it.
        int RareFinish78()=>RareFinish78(rareSchedule78);
        static int RareFinish78(Schedule78 draw)=>8+Mathf.Min(2,(int)(3*Valley.Hash01(draw.seed78,3401+draw.turn78)));
        internal static int RareModel78(int type,int paint){
            if(type!=Cars18.Muscle)return -1;
            if(paint>=11004&&paint<11016)paint-=11004;
            return paint==8?0:paint==9?1:-1;
        }
        sealed class StreetBody78 {
            internal Transform root78;
            internal readonly Transform[] wheels78=new Transform[4];
            internal readonly System.Collections.Generic.List<MeshRenderer> views78=new();
            internal int model78,blur129Key;
            internal Material paint133Coat;
            internal bool used78,burnt78;
        }
        readonly System.Collections.Generic.List<StreetBody78> bodies78=new();
        internal void BeginBodies78(){
            foreach(var item in bodies78)item.used78=false;
        }
        internal void EndBodies78(){
            foreach(var item in bodies78)if(!item.used78&&item.root78.gameObject.activeSelf)item.root78.gameObject.SetActive(false);
        }
        internal Transform[] StreetModel78(int model,in Matrix4x4 pose,in Motion18 motion,float travel,bool burned,int key129,Vector4 film133,out Transform root){
            StreetBody78 item=null;
            foreach(var entry in bodies78)if(!entry.used78&&entry.model78==model){item=entry;break;}
            if(item==null){
                item=new StreetBody78{model78=model};
                var coat=item.paint133Coat=new Material(model==0?coachwork[14]:finish[11]);
                coat.SetVector(Paint133.Shape,Paint133.Sport(model));
                ownedSite78.Add(coat);
                coat.SetColor("_BaseColor",GarageColor78(model==0?0:2));
                Flaked18(coat,model==0?0:2);
                item.root78=CopyBody78(model,transform,coat,item.wheels78,0,item.views78);
                Blur129.Track(item.root78);
                bodies78.Add(item);
            }
            if(item.blur129Key!=key129&&item.root78.TryGetComponent<Blur129>(out var history))history.Blur129Restart();
            film133.z=model==0?.93f:.86f;
            item.paint133Coat.SetVector(Paint133.State,film133);
            item.blur129Key=key129;
            item.used78=true;
            if(burned!=item.burnt78)Wreck31Char(item.views78,item.burnt78=burned);
            if(!item.root78.gameObject.activeSelf)item.root78.gameObject.SetActive(true);
            item.root78.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);
            for(int i=0;i<4;i++){
                var at=model==0?sockets[i]:Original(i);
                var turn=Quaternion.Euler(0,i<2?motion.steer:0,0);
                var spin=Quaternion.Euler(travel/at.y*Mathf.Rad2Deg+motion.slip[i],0,0);
                item.wheels78[i].SetLocalPositionAndRotation(at+Vector3.up*motion.lift[i],
                    turn*spin*Quaternion.Euler(0,model==1&&i<2?30:0,0));
            }
            root=item.root78;
            return item.wheels78;
        }
        float RareDistance78(Vector2 at)=>coop16On?Coop16Nearest2(at):(at-player).sqrMagnitude;
        void RareDrive78(Neighbor car,Vector2 toPlayer){
            if(coop16Client||car.manners22.job!=Job22.Car||car.road.type<2||car.deck!=null||
               Vector2.Dot(car.forward,toPlayer)<40||RareDistance78(car.lane)<70*70||RareBusy78())return;
            car.type=Cars18.Muscle;car.color=RareFinish78();
            car.factor=1;
            ref var m=ref car.manners22;
            m.driver=Driver22.Careful;m.headway71=1.8f;
            m.reckless71=m.forget71=m.late71=m.seeking=car.driver.rolls71=false;
            car.driver.reaction71=.45f;
            rareUid78=car.uid;rarePhoto78=rareDriveDue78=false;
            rareSchedule78.Next78();
        }
        // Try one surveyed tile at a time. A lot vacancy and an ordinary parked car
        // are already replicated to late joiners and can be claimed through the usual lock.
        void RarePark78(){
            var lots=town.RareLots78;
            if(lots==null||coop16On&&coop29Count>coop29Things.Length-2)return;
            int n=++rareTry78;
            Vector2 anchor=n%4==0?new Vector2(-310,1600):player;
            if(coop16On&&n%4!=0&&Coop16Away(1+n%(coop16Guests.Length-1),out var guest))anchor=guest;
            Vector2 target=anchor+Direction(6.283185f*Valley.Hash01(n,782))*(140+220*Valley.Hash01(n,783));
            if(!lots.tiles.TryGetValue(Lots10.At(target),out var ids))return;
            foreach(int id in ids){
                var r=lots.records[id];
                if(r.kind!=Lots10.Kind.Car||lots.gone.Contains(id)||Lots10.Type(r)==Cars18.WhiteSedan||
                   DistrictOf(r.p) is not (Valley.District.Downtown or Valley.District.College or Valley.District.Campus)||
                   RareDistance78(r.p)<120*120||(r.p-parked).sqrMagnitude<36||Wreck31Dead(Wreck31Park(r.p)))continue;
                if(!Valley.Headless&&Valley.Visible(data.World(r.p,1),4))continue;
                bool blocked=false;
                foreach(var s in street13Left)if((s.map-r.p).sqrMagnitude<9){blocked=true;break;}
                if(blocked)continue;
                var face=Lots10.U(r.a);float yaw=Heading(face);
                int paint=RareFinish78();
                if(coop16On){
                    rareBayNumber78=Coop29ThingAdd(9,r.p,0,0,id);
                    if(rareBayNumber78==0)return;
                    rareCarNumber78=Coop29ThingAdd(1,r.p,.012f,yaw,Coop29Paint(Cars18.Muscle,paint));
                    if(rareCarNumber78==0){Coop29ThingGone(rareBayNumber78);return;}
                }else{
                    town.Coop29Lot(r.p,id,true);Street13Unsolid(r.p);
                }
                rareSlot78=new ParkedSlot{map=r.p,forward=face,type=Cars18.Muscle,paint=paint,
                    width=Valley.CarWidth[Cars18.Muscle],length=Valley.CarLength[Cars18.Muscle],
                    pose=Matrix4x4.TRS(data.World(r.p,.012f),data.Orientation(r.p,yaw),Vector3.one)};
                rareLot78=id;rareAge78=0;rarePhoto78=false;
                rareSchedule78.Next78();
                return;
            }
        }
        void RareTaken78(Vector2 at){
            if(!coop16On&&rareLot78>=0&&Coop16CarKey(rareSlot78.map)==Coop16CarKey(at))rareLot78=-1;
        }
        void RareClear78(){
            if(rareLot78<0)return;
            if(rareCarNumber78!=0){
                if(Coop29Index(rareCarNumber78)>=0){
                    Coop29ThingGone(rareCarNumber78);
                    Coop29ThingGone(rareBayNumber78);
                }
            }else town.Coop29Lot(rareSlot78.map,rareLot78,false);
            rareLot78=-1;rareCarNumber78=rareBayNumber78=0;
        }
        void RareWatch78(Vector2 at,int uid){
            if(!Life21Local||folks==null||RareDistance78(at)>180*180)return;
            if(rarePhoto78&&uid!=0&&rareWitness78>=0){
                ref var w=ref life21Witnesses[rareWitness78];
                if(w.id==rareShooter78&&!w.leaving&&Life21OwnWitness(w,out var person)){
                    if((person.map-at).sqrMagnitude>40*40)w.leave=w.age;
                    else{w.at=at;Life21Face(w.actor,at);}
                }
            }
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.life21LookRest>0||(f.map-at).sqrMagnitude>20*20||!Life21CanStop(f)||Protected22(i,f)||!Street13Line(f.map,at))continue;
                f.life21LookRest=20;
                Life21Look(f,uid==0?Life21Focus.Scene:Life21Focus.Car,at,1.6f,uid);
                if(rarePhoto78||folkWalks.Kind(f.map)!=FolkWalks.Walk)continue;
                for(int j=0;j<life21Witnesses.Length;j++){
                    if(life21Witnesses[j].role!=0)continue;
                    int actor=Life21Take(i,4,0);
                    if(actor<0)break;
                    Life21Face(actor,at);
                    life21Witnesses[j]=new Life21Witness{slot=i,id=f.id,actor=actor,role=2,at=at,spot=f.map,arrived=true,leave=4};
                    rarePhoto78=true;rareWitness78=j;rareShooter78=f.id;break;
                }
            }
        }
#if AMHERST_TESTS
        bool RareProbe78(out int driving78,out int parked78){
            var test=new Schedule78();test.Start78(78);
            driving78=parked78=0;
            bool clean=true;int standing=0,moving=0;
            for(int i=0;i<5000;i++){
                clean&=Cars18.Pick(i)!=Cars18.Muscle&&Cars18.PickParked(i)!=Cars18.Muscle&&Cars18.Ordinary78(i%6)!=Cars18.Muscle;
                test.remaining78-=60;
                if(test.remaining78>0)continue;
                int finish=RareFinish78(test);
                int variant=RareModel78(Cars18.Muscle,finish);
                clean&=variant==RareModel78(Cars18.Muscle,11004+finish)&&
                    Coop29Colour(Coop29Paint(Cars18.Muscle,finish))==finish;
                int bit=1<<(variant<0?2:variant);
                if(test.Parking78){parked78++;standing|=bit;}else{driving78++;moving|=bit;}
                test.Next78();
            }
            return clean&&moving==7&&standing==7&&driving78>=55&&driving78<=84&&parked78>=55&&parked78<=84;
        }
#endif
    }
}
