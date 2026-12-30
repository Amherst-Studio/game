#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using Amherst.Net16;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Reload124(int id,int paint,int wear){
            U4Save.Finish();
            var file=new ProgressFile(U4Folder,U4Migrate,U4Validate,Debug.LogError);
            var json=file.Get(AppearanceKey);
            var extras124=file.Get(ExtrasKey);
            file.Close();
            if(json==null)return false;
            LoadCar78(JsonUtility.FromJson<Appearance>(json));
            if(extras124==null)return false;
            var store=new Valley.Store();
            store.FromJson(extras124);Wreck31Load(store);
            var damage=GarageDamage85(OwnSlot78);
            return OwnModel78==id&&Owned78(id)&&enamel==paint&&Wear124==wear&&OwnSlot78==Slot124(id)&&
                (wear==0||damage!=null&&Mathf.Abs(damage.wheel[0]-.01f*wear)<.005f);
        }

        IEnumerator Dealer126GarageProbe(){
            var legacy=new List<Car20>{new Car20{own=118,engine=2,manual=1},new Car20{own=22,coat78=257}};
            Dealer126Receipts(legacy);Dealer126Receipts(legacy);
            Check78(legacy.Count==1&&legacy[0].own==22&&legacy[0].engine==2&&legacy[0].manual==1&&legacy[0].coat78==257,
                "dealer126 split receipts merge once");

            var rally=Cars18.Rally21Head;
            try{
                Cars18.Rally21Head=null;
                var saved=new Appearance{selection78=114,titles124=new List<Title124>{
                    new Title124{id=113,paint=4,paid=4800},new Title124{id=113},new Title124{id=119}}};
                LoadCar78(saved);
                var store=new Valley.Store();
                string damage=new Wreck31Damage{engine=.32f}.Save();
                store.SetString(damageKeys78[Slot124(113)],damage);
                Wreck31Load(store);Wreck31Save(store);
                var copy=JsonUtility.FromJson<Appearance>(JsonUtility.ToJson(new Appearance{titles124=Dealer126Save()}));
                Check78(OwnModel78==-1&&!Owned78(113)&&copy.titles124.Count==2&&copy.titles124[1].paid==4800&&
                    copy.titles124[1].paint==4&&store.GetString(damageKeys78[Slot124(113)])==damage,"dealer126 missing rally preserved");
                Cars18.Rally21Head=rally;
                LoadCar78(copy);Wreck31Load(store);
                if(rally!=null)Check78(Owned78(113)&&GarageDamage85(Slot124(113))?.engine==.32f,"dealer126 rally restored");
            }finally{Cars18.Rally21Head=rally;}
            LoadCar78(new Appearance());Wreck31Load(new Valley.Store());
            var writer=new Net16Writer(Net16Session.MaxMessage);
            var reader=new Net16Reader();
            var keys=new HashSet<long>();
            bool valid=damageKeys78.Length==4+Cars18.Count;
            for(int slot=0;slot<damageKeys78.Length;slot++){
                int id=ModelOfSlot124(slot);
                valid&=Slot124(id)==slot;
                for(int seat=0;seat<Net16Session.MaxPeers;seat++)valid&=keys.Add(DamageKey78(seat,slot));
                if(id>=100&&!Dealer126Model(id))continue;
                var packet=new Summon124Packet{model=id,seat=1,stamp=5,paint=id>=100?Faded124+5:5};
                packet.Write(writer.Reset());
                var got=new Summon124Packet();
                valid&=got.Read(reader.Set(writer.Data,0,writer.Length))&&got.model==id&&got.paint==packet.paint&&
                    !got.Read(reader.Set(writer.Data,0,writer.Length-1));
            }
            Check78(valid,"dealer126 slot keys and delivery packets through last shape");
            foreach(int id in new[]{0,1,2,100,101,103,105,106,116,117,118})Grant124(id,id%6,id==118?40:0);
            var list=new List<Listed20>();Upgrades20List(list,player);
            var source=new Wreck31Damage[OwnCount78];
            var copy127=new Wreck31Damage[OwnCount78];
            for(int row=0;row<OwnCount78;row++){
                int id=ModelAt78(row),slot=Slot124(id);
                var c=list[row].car;
                c.engine=1+row%3;c.height=1;
                if(row==9)c.coat78=259;
                var damage=Wreck31Get(new Wreck31Car(DamageKey78(0,slot),default,Quaternion.identity,ShapeOf78(id))).damage;
                damage.engine=.01f*row;
                damage.deform124=new byte[Deform124Bytes];damage.deform124[0]=(byte)(row+1);
                damage.deform124[Deform124Bytes-1]=(byte)(row+3);
                source[row]=damage;
                copy127[row]=new Wreck31Damage{deform124=new byte[Deform124Bytes]};
                Dealer126Dispatch(id);SelectOwn78(id,summon124Paint);
                int top=Dealer126Top(row,OwnCount78);
                Check78(top<=row&&row<top+6&&summon124Paint==Paint124(id)&&dealer126Tint==OwnTint124&&
                    Wreck31Current==damage&&Summon124Key(0,id)==Wreck31Active&&dealer126Lift==.04f&&
                    Upgrades20Current==c&&c.own==slot&&Upgrades20Title(list[row])==NameOf78(id)&&
                    Upgrades20Stock(c,list[row].type)!=null,$"dealer126 call row={row} slot={slot} tint={dealer126Tint}");
            }
            Check78(Dealer126Full&&OwnCount78==12&&Dealer126Top(12,12)==7,"dealer127 full garage and last page");
            long start=System.GC.GetAllocatedBytesForCurrentThread();
            writer.Reset();
            for(int i=0;i<source.Length;i++)Deform124WriteGarage(writer,source[i]);
            reader.Set(writer.Data,0,writer.Length);
            for(int i=0;i<source.Length;i++)Deform124ReadGarage(reader,i);
            for(int i=0;i<source.Length;i++)Dealer127Copy(copy127[i],dealer127Rows[i],reader.Data);
            long allocated=System.GC.GetAllocatedBytesForCurrentThread()-start;
            bool intact=writer.Ok&&reader.Ok&&reader.Left==0&&writer.Length==12*(54+Deform124Bytes);
            for(int row=0;row<OwnCount78;row++){
                var d=copy127[row];
                // Compare transmitted bits against the stored float, including its rounding.
                bool same=System.BitConverter.SingleToInt32Bits(d.engine)==System.BitConverter.SingleToInt32Bits(.01f*row)&&
                    System.BitConverter.SingleToInt32Bits(d.engine)==System.BitConverter.SingleToInt32Bits(source[row].engine)&&
                    d.deform124?[0]==row+1;
                for(int i=0;same&&i<Deform124Bytes;i++)same=d.deform124[i]==source[row].deform124[i];
                if(!same)Check78(false,$"dealer127 snapshot row={row} engine={d.engine:R} offset={dealer127Rows[row].offset}");
                intact&=same;
            }
            Check78(intact&&allocated==0,$"dealer126 twelve garage snapshots bytes={writer.Length} allocated={allocated} left={reader.Left}");
            reader.Set(writer.Data,0,writer.Length-1);
            for(int i=0;i<source.Length;i++)Deform124ReadGarage(reader,i);
            Check78(!reader.Ok,"dealer127 truncated garage rejected");
            SelectOwn78(-1);
            foreach(var title in titles124)if(title.id!=118)Wreck31Forget(DamageKey78(0,title.damageKey));
            var last=GarageDamage85(Slot124(118));
            int errors=summon124Fails;
            yield return Stand14("dealer126 delivery",new Vector2(-380,1560),false);
            yield return Summon124Trip(118,false);
            Check78(summon124Fails==errors&&OwnModel78==118&&Wreck31Current==last&&enamel==4&&Wear124==40&&
                Upgrades20Current==list[11].car&&OwnTint124==Faded124+4,"dealer126 last row delivered with wear and parts");
            if(summon124Active)Summon124End("Test reset",false);
            Wreck31Forget(DamageKey78(0,Slot124(118)));
            Upgrades20Cars.RemoveAll(c=>c.own>=0);
            LoadCar78(new Appearance());
        }

        void Dealer126LotProbe(int index){
            var lot=lots124[index];var shop=dealers124[index];
            int tags=0,stops=0,lamps=0,desks=0;
            bool clear=true;
            foreach(var handle in lot.dealer126Props){
                var e=Props124.Dealer126Entry(handle);
                if(e==null){clear=false;continue;}
                if(e.kind==Props124.Kind.Sticker)tags++;
                if(e.kind==Props124.Kind.WheelStop)stops++;
                if(e.kind==Props124.Kind.Lamp)lamps++;
                if(e.kind==Props124.Kind.Desk)desks++;
                if(e.size.x<=0||DealerLot78.Inside78(e.map))continue;
                if(!shop.Sport||shop.InRow(e.map,3))clear&=Dealer126ClearAt(e.map,.2f);
                for(int i=0;i<3;i++)clear&=(e.map-BayAt85(i,index)).sqrMagnitude>1.44f;
            }
            Check78(clear&&tags==Count124&&stops==shop.count&&lamps>=2&&lot.dealer126Flags&&
                Props124.Dealer126Entry(lot.dealer126Sign)?.text==shop.name.ToUpperInvariant()&&desks==(shop.Sport||shop.dealer127Counter?1:0),
                $"dealer126 {shop.name} tags={tags} stops={stops} lamps={lamps} desks={desks} clear={clear} sign={(bool)lot.dealer126Sign}");
            int seen=0;
            for(int row=0;row<Count124;row++){
                int shape=Id124(row)-100;
                bool tagged=false;
                foreach(var handle in lot.dealer126Props)
                    if(handle.parent==DisplayBody78(row)&&Props124.Dealer126Entry(handle)?.text=="$"+Price124(row))tagged=true;
                Check78(tagged,$"dealer126 {shop.name} tag {row}");
                if(shape<Cars18.Juniper124)continue;
                seen|=1<<(shape-Cars18.Juniper124);
                Check78(Price124(row)==Cars18.Body(shape).price124&&(WearAt124(row)>0)==(shape==Cars18.Orchard124),
                    $"dealer126 {shop.name} factory price and wear {shape}");
            }
            int expected=shop.kind switch{Market124.New=>3,Market124.Work=>2,Market124.Used=>4,_=>0};
            Check78(seen==expected,"dealer126 specialty "+shop.name);
        }

        IEnumerator Dealers124Probe(){
            if(!Lord127Exclusive("-dealers124Probe"))yield break;
            yield return Settle(10);
            var old=new Appearance{owned78=7,selection78=3,paints78=new[]{1,2,4,5}};
            LoadCar78(old);
            Check78(OwnCount78==4&&OwnModel78==2&&Paint124(-1)==5&&Paint124(0)==1&&Paint124(1)==2&&enamel==4,
                "dealers124 legacy paints and selection");
            yield return Dealer126GarageProbe();
            var words=new HashSet<string>();
            foreach(var line in Dealers126Lines.Rows)if(!string.IsNullOrWhiteSpace(line))words.Add(line);
            Check78(Dealers126Lines.Rows.GetLength(0)==dealers124.Length&&Dealers126Lines.Rows.GetLength(1)>=6&&
                words.Count==Dealers126Lines.Rows.Length,"dealer126 unique recording cues "+words.Count);
            Valley.RequestHour(12,true);
            for(int index=0;index<dealers124.Length;index++){
                var shop=dealers124[index];
                yield return PreparePlace31(shop.Pin,"dealers124");
                Place(BayAt85(0,index),shop.yaw);
                walking=true;Store30TestStand(shop.Desk+shop.front*(index==5?1.96f:1),shop.yaw+Mathf.PI);
                Store30TestCash(350000);
                yield return Settle(45);
                dealer124=index;
                bool ready=Ready124(index)&&Count124>=4&&Count124<=10;
                Check78(ready,$"dealers124 {shop.name} ready={ready} cars={Count124}");
                if(!ready)continue;
                Dealer126LotProbe(index);
                if(index==5){
                    var face=lots124[index].dealer127Serve;
                    if(face!=default)Store30TestStand(shop.Desk+face*1.96f,WorldData.Heading(-face));
                    var aim=data.World((shop.Spot(0)+shop.Spot(shop.count-1))*.5f,2.5f);
                    yield return Picture78("north-fork",aim,new Vector3(shop.front.x*19,5,-shop.front.y*19));
                    if(face!=default)yield return Picture78("north-fork-desk",data.World(shop.Desk,1.1f),
                        new Vector3(face.x*4+face.y*2,.7f,-face.y*4+face.x*2));
                }
                if(index>0&&(player-dealers124[index-1].center).sqrMagnitude>185*185)
                    Check78(lots124[index-1]?.dealer126Props.Count==0,"dealer126 removed "+dealers124[index-1].name);
                for(int row=0;row<Count124;row++){
                    int id=Id124(row);
                    bool unique=true;
                    for(int j=0;j<row;j++)if(Id124(j)==id)unique=false;
                    Check78(unique&&Salable124(id)&&Price124(row)>0&&DisplayBody78(row)&&!town.InBuilding(Move10Map(DisplayBody78(row).position)),
                        $"dealers124 {shop.name} row={row} model={id} price={Price124(row)} wear={WearAt124(row)}");
                }
                OpenDealer78(0);
                Check78(DealerUp78,"dealers124 counter "+shop.name);
                if(!DealerUp78)continue;
                if(index==2){
                    int cash=StreetCash;
                    long home=Wreck31Active;
                    var saved=Wreck31Get(Wreck31Here()).damage;saved.engine=.22f;
                    var parts=Upgrades20Own(OwnSlot78);parts.engine=2;
                    counter78.ProbeSubmit("drive78");
                    Check78(loaned78&&StreetCash==cash-Deposit78&&OwnCount78==1,"dealers124 test drive");
                    if(!loaned78)yield break;
                    long loan=Wreck31Active;
                    Check78(loan!=home&&!GarageKey78(loan)&&Upgrades20Current==null&&GarageSlot78<0,"dealer126 separate loan");
                    var demo=Wreck31Get(Wreck31Here()).damage;demo.engine=1;demo.exploded=true;
                    EndDrive78();
                    Check78(Wreck31At(loan)==null&&Wreck31Current==saved&&saved.engine==.22f&&!saved.Dead&&Upgrades20Current==parts&&
                        parts.engine==2,"dealer126 wreck returned without touching title");
                    Wreck31Forget(home);Upgrades20Cars.Remove(parts);
                    Check78(!loaned78&&StreetCash==cash&&OwnModel78==-1,"dealers124 returned");
                    Store30TestStand(shop.Desk+shop.front,shop.yaw+Mathf.PI);
                    yield return Settle(6);OpenDealer78(0);
                    if(!DealerUp78){Check78(false,"dealers124 after drive");yield break;}
                }
                counter78.ProbeSubmit("compare124");counter78.ProbeSubmit("model78");
                counter78.ProbeSubmit("paint78");
                int model=Id124(choice78),color=finish78,wear=WearAt124(choice78);
                int before=StreetCash,cost=Price124(choice78);
                counter78.ProbeSubmit("buy78");
                yield return Settle(4);
                bool bought=!DealerUp78&&OwnCount78==2&&Owned78(model)&&StreetCash==before-cost;
                Check78(bought&&Reload124(model,color,wear),$"dealers124 {shop.name} reload id={model} cash={StreetCash}");
                if(!bought){CloseDealer78();yield break;}
                OpenDealer78(0);
                if(!DealerUp78){Check78(false,"dealers124 reopen "+shop.name);yield break;}
                counter78.ProbeSubmit("trade124");
                int offer=Credit124();
                if(shop.kind==Market124.Manual){
                    Check78(Manual20Car&&Upgrades20Current?.own==Slot124(model),"dealer126 manual purchase");
                    int replacement=Id124(0),net=Price124(0)-offer;
                    int cash=StreetCash;
                    counter78.ProbeSubmit("buy78");
                    Check78(!DealerUp78&&StreetCash==cash-net&&!Owned78(model)&&Owned78(replacement)&&OwnCount78==2,"dealers124 trade");
                    if(DealerUp78)yield break;
                    Check78(Dealer126Parts(Slot124(model))==null&&Manual20Car,"dealer126 trade clears parts");
                    model=replacement;cost+=net;
                    OpenDealer78(0);counter78.ProbeSubmit("trade124");offer=Credit124();
                }
                counter78.ProbeSubmit("sell124");
                Check78(Owned78(model)&&offer>0&&offer<cost,"dealers124 confirm "+shop.name);
                counter78.ProbeSubmit("sell124");
                CloseDealer78();
                Check78(Dealer126Parts(Slot124(model))==null&&OwnCount78==1&&!Owned78(model)&&StreetCash==before-cost+offer&&Reload124(-1,Paint124(-1),0)&&!Owned78(model),
                    $"dealers124 {shop.name} sale={offer} cash={StreetCash}");
            }
        }
    }
}
#endif
