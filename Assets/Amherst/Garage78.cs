using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Save slot 3 keeps the starter separate from kept street cars (own = -1).
        int OwnModel78 {get;set;}=-1;
        int OwnSlot78=>OwnModel78<0?3:OwnModel78;
        int owned78,previous78;
        bool loaned78;
        int SavedModel78=>loaned78?previous78:OwnModel78;
        bool Owned78(int model)=>model==-1||(uint)model<3&&(owned78&(1<<model))!=0;
        int OwnCount78=>1+(owned78&1)+((owned78>>1)&1)+((owned78>>2)&1);
        int ModelAt78(int row){
            if(row>0)for(int i=0;i<3;i++)if(Owned78(i)&&--row==0)return i;
            return -1;
        }
        int OwnRow78 {
            get{
                for(int i=1;i<OwnCount78;i++)if(ModelAt78(i)==SavedModel78)return i;
                return 0;
            }
        }
        static string NameOf78(int model)=>model<0?"Club hatch":Models78[model];
        string OwnName78=>NameOf78(OwnModel78);
        bool FleetOwn78=>OwnModel78<0||OwnModel78==2;
        int OwnShape78=>OwnModel78==2?Cars18.Muscle:Cars18.Hatchback;
        float OwnWidth78=>FleetOwn78?Cars18.Body(OwnShape78).width*2:touring?1.98f:2.03f;
        float OwnLength78=>FleetOwn78?Cars18.Body(OwnShape78).length*2:touring?4.46f:4.22f;
        float OwnOffset78=>FleetOwn78?0:touring?.17f:.075f;
        static int ShapeOf78(int model)=>model<0?Cars18.Hatchback:model==2?Cars18.Muscle:-1;
        internal const int PaintCount78=6+Shops15Places.Paints;
        internal static int BodyPaint78(int finish)=>10920+finish;
        internal static bool FleetFinish78(int paint,out int index){
            index=paint>=11600?paint-11600:paint>=10800&&paint<10806?paint-10800:paint-10920;
            return (uint)index<PaintCount78;
        }
        internal static Color32 GarageColor78(int index){
            if(index>=6)return Shops15Places.Paint[index-6];
            ColorUtility.TryParseHtmlString("#"+finishes[index],out var tint);
            return tint;
        }
        internal int GarageSlot78=>loaned78?-1:OwnSlot78;
        internal int spray78;
        static int FleetPaint78(int paint)=>paint switch {0=>5,1=>7,2=>3,3=>8,4=>10,_=>1};
        void LoadCar78(Appearance style){
            owned78=style.owned78&7;
            if(style.paints78?.Length==selectedColors.Length)
                for(int i=0;i<selectedColors.Length;i++)selectedColors[i]=Mathf.Clamp(style.paints78[i],0,finishes.Length-1);
            int model=style.selection78-1;
            SelectOwn78(Owned78(model)?model:-1);
            PrepareStored78();
        }
        void Deliver78(int model,int paint,Vector2 location,float heading,bool purchase){
            if((uint)model>=3||loaned78)return;
            previous78=OwnModel78;
            loaned78=!purchase;
            if(purchase){owned78|=1<<model;ClaimModel78(model);PrepareStored78();}
            if(!Owned78(model)||purchase)Wreck31Forget(DamageKey78(Coop16Me,model));
            SelectOwn78(model,paint);
            parked=location;parkedHeading=heading;parkFloor=data.spans.Enter(location,WorldData.Direction(heading));
            boltwoodParked=false;Pose(1);
        }
        void RestoreCar78(){
            if(!loaned78)return;
            loaned78=false;SelectOwn78(previous78);Pose(1);
        }

        float travel78;
        void SubmitOwn78(float dt){
            if(!FleetOwn78||missions13Lent||!car.gameObject.activeInHierarchy)return;
            if(street13Other){
                if((street13OwnMap-player).sqrMagnitude<400*400)
                    town.passing.Add(new Neighborhood.PassingCar{type=OwnShape78,paint=BodyPaint78(spray78>0?5+spray78:enamel),
                        parked=true,travel=travel78,pose=Matrix4x4.TRS(data.spans.Position(street13OwnMap,street13OwnDeck,-.012f),
                            data.spans.Rotation(street13OwnMap,street13OwnHeading,street13OwnDeck),Vector3.one)});
                return;
            }
            bool still=walking&&!bailRoll70;
            if(still&&(parked-player).sqrMagnitude>400*400)return;
            var pose=Matrix4x4.TRS(car.position,car.rotation,Vector3.one);
            if(!still){
                travel78+=speed*dt;
                var motion=Tune18Motion(dt);
                Neighborhood.Motion18Give(in pose,in motion);
            }
            town.passing.Add(new Neighborhood.PassingCar{type=OwnShape78,paint=BodyPaint78(spray78>0?5+spray78:enamel),
                braking=!still&&braking,parked=still,travel=travel78,pose=pose,lift=Upgrades20Body,
                flat=(byte)(Wreck31Current?.DriveFlats??0)});
        }
        // The old shop stored one shared finish and the current tint and rims, without receipts.
        static int Refund78(Car20Book book,string[] shop,int bought){
            int refund=0;
            for(int i=book.cars.Count-1;i>=0;i--){
                var c=book.cars[i];
                if((uint)c.own>1||(bought&(1<<c.own))!=0)continue;
                refund+=Mathf.Max(0,c.spent);
                book.cars.RemoveAt(i);
            }
            if(shop!=null&&shop.Length>=8&&shop[7]=="2"&&bought==0){
                refund+=Shops15Places.ResprayPrice;
                if(shop[4]!="0")refund+=Shops15Places.GlassPrice;
                if(shop[5]!="0")refund+=Shops15Places.WheelPrice;
                shop[2]=shop[4]=shop[5]="0";shop[3]=shop[7]="1";
            }
            return refund;
        }
        void MigrateGarage78(bool returning){
            if(testing||Valley.Testing||coop16ServerOn||!Street13CanBank||U4Save.Get("garage78")!=null)return;
            if(returning){
                var shop=U4Save.Get(Shops15Host.Shops15Key)?.Split('|');
                int refund=Refund78(Upgrades20Book,shop,owned78);
                if(shop!=null)U4Save.Set(Shops15Host.Shops15Key,string.Join("|",shop));
                if(refund>0)StreetPay(refund,"Garage refund");
                Street13StageCash();
                U4Save.Set(Upgrades20Key,JsonUtility.ToJson(Upgrades20Book));
                PhoneNote78("Free sports cars replaced by a Club hatch. $"+refund+" refunded. Zbylut Motor Works sells them at 398 Northampton Rd.");
            }
            U4Save.Set("garage78","1");U4Save.Flush();
        }
#if AMHERST_TESTS
        bool MigrationCheck78(out int refund){
            var book=new Car20Book();
            book.cars.Add(new Car20{own=0,spent=200});
            book.cars.Add(new Car20{own=-1,spent=80});
            var shop="0|0|5|1|0|0||2".Split('|');
            refund=Refund78(book,shop,0);
            return refund==200+Shops15Places.ResprayPrice&&Refund78(book,shop,0)==0&&book.cars.Count==1&&book.cars[0].own==-1;
        }
#endif
    }
}
