#if AMHERST_TESTS
using System.Collections;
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

        IEnumerator Dealers124Probe(){
            yield return Settle(10);
            var old=new Appearance{owned78=7,selection78=3,paints78=new[]{1,2,4,5}};
            LoadCar78(old);
            Check78(OwnCount78==4&&OwnModel78==2&&Paint124(-1)==5&&Paint124(0)==1&&Paint124(1)==2&&enamel==4,
                "dealers124 legacy paints and selection");
            LoadCar78(new Appearance());
            Valley.RequestHour(12,true);
            for(int index=0;index<dealers124.Length;index++){
                var shop=dealers124[index];
                yield return PreparePlace31(shop.Pin,"dealers124");
                Place(BayAt85(0,index),shop.yaw);
                walking=true;Store30TestStand(shop.Desk+shop.front,shop.yaw+Mathf.PI);
                Store30TestCash(350000);
                yield return Settle(45);
                dealer124=index;
                bool ready=Ready124(index)&&Count124>=4&&Count124<=10;
                Check78(ready,$"dealers124 {shop.name} ready={ready} cars={Count124}");
                if(!ready)continue;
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
                    counter78.ProbeSubmit("drive78");
                    Check78(loaned78&&StreetCash==cash-Deposit78&&OwnCount78==1,"dealers124 test drive");
                    if(!loaned78)yield break;
                    EndDrive78();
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
                if(index==1){
                    int replacement=Id124(0),net=Price124(0)-offer;
                    int cash=StreetCash;
                    counter78.ProbeSubmit("buy78");
                    Check78(!DealerUp78&&StreetCash==cash-net&&!Owned78(model)&&Owned78(replacement)&&OwnCount78==2,"dealers124 trade");
                    if(DealerUp78)yield break;
                    model=replacement;cost+=net;
                    OpenDealer78(0);counter78.ProbeSubmit("trade124");offer=Credit124();
                }
                counter78.ProbeSubmit("sell124");
                Check78(Owned78(model)&&offer>0&&offer<cost,"dealers124 confirm "+shop.name);
                counter78.ProbeSubmit("sell124");
                CloseDealer78();
                Check78(OwnCount78==1&&!Owned78(model)&&StreetCash==before-cost+offer&&Reload124(-1,Paint124(-1),0)&&!Owned78(model),
                    $"dealers124 {shop.name} sale={offer} cash={StreetCash}");
            }
        }
    }
}
#endif
