using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Save slot 3 keeps the starter separate from kept street cars (own = -1).
        int OwnModel78 {get;set;}=-1;
        int OwnSlot78=>TitleFor124(OwnModel78)?.damageKey??Slot124(OwnModel78);
        [System.Serializable]
        sealed class Title124 {
            public int id,paint,wear,damageKey,paid;
            [System.NonSerialized] internal string dealer126Damage;
        }
        const int Capacity124=12;
        readonly System.Collections.Generic.List<Title124> titles124=new(Capacity124){
            new Title124{id=-1,paint=3,damageKey=3}
        };
        readonly System.Collections.Generic.List<Title124> dealer126Away=new();
        bool Dealer126Full=>OwnCount78+dealer126Away.Count>=Capacity124;
        Title124 Dealer126Stored(int id){
            foreach(var title in dealer126Away)if(title.id==id)return title;
            return null;
        }
        System.Collections.Generic.List<Title124> Dealer126Save(){
            if(dealer126Away.Count==0)return titles124;
            var all=new System.Collections.Generic.List<Title124>(titles124);
            all.AddRange(dealer126Away);
            return all;
        }
        int previous78,loanWear124;
        bool loaned78,loanManual124;
        int SavedModel78=>loaned78?previous78:OwnModel78;
        Title124 TitleFor124(int model){
            foreach(var title in titles124)if(title.id==model)return title;
            return null;
        }
        bool Owned78(int model)=>TitleFor124(model)!=null;
        int OwnCount78=>titles124.Count;
        int ModelAt78(int row)=>(uint)row<titles124.Count?titles124[row].id:-1;
        int OwnRow78 {
            get{
                for(int i=1;i<OwnCount78;i++)if(ModelAt78(i)==SavedModel78)return i;
                return 0;
            }
        }
        static int Slot124(int id)=>id>=100?id-100+4:id<0?3:id;
        static int ModelOfSlot124(int slot)=>slot==3?-1:slot>=4?100+slot-4:slot;
        static string NameOf78(int model)=>model<0?"Club hatch":model<3?Models78[model]:StreetName124(model-100);
        string OwnName78=>NameOf78(OwnModel78);
        bool FleetOwn78=>ShapeOf78(OwnModel78)>=0;
        int OwnShape78=>FleetOwn78?ShapeOf78(OwnModel78):Cars18.Hatchback;
        int Wear124=>loaned78?loanWear124:TitleFor124(OwnModel78)?.wear??0;
        void RecordPaint124(){
            if(!loaned78&&TitleFor124(OwnModel78) is Title124 title)title.paint=enamel;
        }
        int Paint124(int id)=>TitleFor124(id)?.paint??(id==0?0:id==1?1:3);
        void Grant124(int id,int paint,int wear){
            titles124.Add(new Title124{id=id,paint=Mathf.Clamp(paint,0,5),wear=Mathf.Clamp(wear,0,90),damageKey=Slot124(id)});
        }
        float OwnWidth78=>FleetOwn78?Cars18.Body(OwnShape78).width*2:touring?1.98f:2.03f;
        float OwnLength78=>FleetOwn78?Cars18.Body(OwnShape78).length*2:touring?4.46f:4.22f;
        float OwnOffset78=>FleetOwn78?0:touring?.17f:.075f;
        static int ShapeOf78(int model)=>model>=100?model-100:model<0?Cars18.Hatchback:model==2?Cars18.Muscle:-1;
        internal const int Faded124=6+Shops15Places.Paints,PaintCount78=Faded124+6;
        int OwnTint124=>spray78>0?5+spray78:enamel+(Wear124>0?Faded124:0);
        internal static int BodyPaint78(int finish)=>10920+finish;
        internal static bool FleetFinish78(int paint,out int index){
            index=paint>=11600?paint-11600:paint>=10800&&paint<10806?paint-10800:paint-10920;
            return (uint)index<PaintCount78;
        }
        internal static Color32 GarageColor78(int index){
            if(index>=Faded124)return Color32.Lerp(GarageColor78(index-Faded124),new Color32(166,157,141,255),.36f);
            if(index>=6)return Shops15Places.Paint[index-6];
            ColorUtility.TryParseHtmlString("#"+finishes[index],out var tint);
            return tint;
        }
        internal int GarageSlot78=>loaned78?-1:OwnSlot78;
        internal int spray78;
        static int FleetPaint78(int paint)=>paint switch {0=>5,1=>7,2=>3,3=>8,4=>10,_=>1};
        void LoadCar78(Appearance style){
            titles124.Clear();dealer126Away.Clear();
            var old=style.paints78;
            int Paint(int i)=>old!=null&&i<old.Length?old[i]:Paint124(i);
            Grant124(-1,Paint(3),0);
            if(style.titles124!=null&&style.titles124.Count>0){
                foreach(var entry in style.titles124){
                    if(entry==null)continue;
                    if(entry.id==-1){titles124[0].paint=Mathf.Clamp(entry.paint,0,5);continue;}
                    if(!Dealer126Model(entry.id)||Owned78(entry.id)||Dealer126Stored(entry.id)!=null)continue;
                    if(OwnCount78>=Capacity124||!Salable124(entry.id)){
                        entry.damageKey=Slot124(entry.id);
                        dealer126Away.Add(entry);
                        continue;
                    }
                    Grant124(entry.id,entry.paint,entry.wear);
                    TitleFor124(entry.id).paid=Mathf.Clamp(entry.paid,0,List124(entry.id));
                }
            }else for(int i=0;i<3;i++)if((style.owned78&(1<<i))!=0)Grant124(i,Paint(i),0);
            // Fit the saved parts before the first drive, even if the shop hasn't opened.
            var records=Upgrades20Book.cars;
            for(int i=records.Count-1;i>=0;i--){
                int slot=records[i].own;
                if(slot<4)continue;
                int id=ModelOfSlot124(slot);
                if(!Owned78(id)&&Dealer126Stored(id)==null)records.RemoveAt(i);
            }
            int model=style.selection78-1;
            SelectOwn78(Owned78(model)?model:-1);
            PrepareStored78();
        }
        void Deliver78(int model,int paint,Vector2 location,float heading,bool purchase,int wear=0,bool manual=false){
            if(!Salable124(model)||loaned78||purchase&&(Owned78(model)||Dealer126Stored(model)!=null||Dealer126Full))return;
            previous78=OwnModel78;
            loaned78=!purchase;loanWear124=wear;loanManual124=manual;
            if(purchase){
                Grant124(model,paint,wear);ClaimModel78(model);PrepareStored78();
                if(manual)Upgrades20Own(Slot124(model)).manual=1;
            }
            if(purchase)ClearDamage124(Slot124(model),wear);
            else Dealer126Condition(Dealer126LoanKey(Coop16Me,model),ShapeOf78(model),wear);
            SelectOwn78(model,paint);
            parked=location;parkedHeading=heading;parkFloor=data.spans.Enter(location,WorldData.Direction(heading));
            boltwoodParked=false;Pose(1);
        }
        void RestoreCar78(){
            if(!loaned78)return;
            Wreck31Forget(Dealer126LoanKey(Coop16Me,OwnModel78));
            loaned78=false;loanManual124=false;loanWear124=0;
            SelectOwn78(previous78);
            knife20OwnFlat=(byte)(Wreck31Current?.Flats??0);
            Pose(1);
        }

        // Interpolation moves the visible car after the wreck tick.
        void Wreck127Submit(Vector3 at){
            if(!coop16ServerOn&&wreck31.TryGetValue(Wreck31Active,out var r)&&
                (r.damage.Dead||r.damage.Flats!=0||r.deform124!=null))
                wreck31Look[Coop16CarKey(Move10Map(at))]=r;
        }
        float travel78;
        void SubmitOwn78(float dt){
            if(!FleetOwn78||missions13Lent||!car.gameObject.activeInHierarchy)return;
            if(street13Other){
                if((street13OwnMap-player).sqrMagnitude<400*400)
                    town.passing.Add(new Neighborhood.PassingCar{type=OwnShape78,paint=BodyPaint78(OwnTint124),cars128Id=Cars128Own(Coop16Me,OwnShape78),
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
            Wreck127Submit(pose.GetPosition());
            town.passing.Add(new Neighborhood.PassingCar{type=OwnShape78,paint=BodyPaint78(OwnTint124),cars128Id=Cars128Own(Coop16Me,OwnShape78),
                braking=!still&&braking,parked=still,travel=travel78,pose=pose,lift=Upgrades20Body,
                flat=(byte)(Wreck31Current?.Flats??0)});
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
                int refund=Refund78(Upgrades20Book,shop,(Owned78(0)?1:0)|(Owned78(1)?2:0)|(Owned78(2)?4:0));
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
