using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The "Upgrades" page of every garage and the manual cars the tuning shop sells (Upgrades20Shop.cs has the numbers).
// Mouse, keyboard and controller move over the buttons as on every shop page.
namespace Amherst
{
    public sealed partial class Shops15Host
    {
        int upgrades20Car,upgrades20Part=-1,upgrades20Value;
        readonly List<Homecoming.Listed20> upgrades20Cars=new List<Homecoming.Listed20>();
        readonly List<(int type,int paint)> upgrades20Sale=new List<(int,int)>();
        readonly string[] upgrades20Text=new string[8];
        static readonly string[] upgrades20Figure={"Power","0 to 100 km/h","100 to 0 km/h","Height"};
        VisualElement upgrades20Rows,upgrades20Numbers;

        void Upgrades20Menu(bool tuning){
            var root=i3Shop.Root;
            var open=i3Shop.Bind("upgrades",()=>Upgrades20Page(1));
            var sale=i3Shop.Bind("for-sale",()=>Upgrades20Page(2));
            I3Menu.Show(open,Upgrades20.On);I3Menu.Show(sale,Upgrades20.On&&tuning);
            i3Shop.Bind("tune-prev",()=>Upgrades20Turn(-1));
            i3Shop.Bind("tune-next",()=>Upgrades20Turn(1));
            i3Shop.Bind("tune-back",()=>Upgrades20Page(0));
            i3Shop.Bind("sales-back",()=>Upgrades20Page(0));
            upgrades20Rows=root.Q("tune-rows");
            for(int part=0;part<Upgrades20.Parts;part++){
                int p=part;
                var row=new VisualElement();row.AddToClassList("tune-row");upgrades20Rows.Add(row);
                row.Add(new Label(Upgrades20.Label[p]));
                var value=new Label();value.AddToClassList("value");row.Add(value);
                row.Add(i3Shop.Bind(new Button{name="tune-look-"+p,text="NEXT"},()=>Upgrades20Look(p)));
                var buy=new Button{name="tune-buy-"+p};buy.AddToClassList("primary");buy.AddToClassList("buy");
                row.Add(i3Shop.Bind(buy,()=>Upgrades20Buy(p,upgrades20Value)));
                var sell=new Button{name="tune-sell-"+p};sell.AddToClassList("sell");
                row.Add(i3Shop.Bind(sell,()=>Upgrades20Sell(p)));
            }
            upgrades20Numbers=root.Q("tune-figures");
            for(int i=-1;i<upgrades20Figure.Length;i++){
                var row=new VisualElement();row.AddToClassList("figure");upgrades20Numbers.Add(row);
                row.Add(new Label(i<0?"":upgrades20Figure[i]));
                var now=new Label(i<0?"Now":"");now.AddToClassList("now");row.Add(now);
                var then=new Label();then.AddToClassList("then");row.Add(then);
            }
        }
        // 0 the garage's own page, 1 upgrades, 2 cars for sale.
        internal void Upgrades20Page(int page){
            var root=i3Shop.Root;
            if(page==1){
                shops15Game.Upgrades20List(upgrades20Cars,Shops15Places.All[shops15Near].park);
                upgrades20Car=Mathf.Clamp(shops15Game.Shops15Touring?0:1,0,upgrades20Cars.Count-1);
                upgrades20Part=-1;Upgrades20Count();
            }
            if(page==2)Upgrades20Sales();
            I3Menu.Show(root.Q("garage"),page==0);
            I3Menu.Show(root.Q("tune"),page==1);
            I3Menu.Show(root.Q("sales"),page==2);
            if(page==1)Upgrades20Fill();
            var first=page==1?root.Q<Button>("tune-look-0"):page==2?root.Q("sale-rows").Q<Button>():root.Q<Button>("upgrades");
            if(first!=null)I3Menu.FocusShown(first);
        }
        void Upgrades20Sales(){
            Homecoming.Manual20Stock(upgrades20Sale);
            var rows=i3Shop.Root.Q("sale-rows");
            rows.Clear();
            foreach(var (type,paint) in upgrades20Sale){
                var row=new VisualElement();row.AddToClassList("sale");rows.Add(row);
                row.Add(new Label(Manual20.Name(Homecoming.Lean20Kind(type))));
                var price=new Label("$"+Skills16.ShopPrice(Homecoming.Manual20Price));price.AddToClassList("price");row.Add(price);
                var buy=new Button{text="BUY"};buy.AddToClassList("primary");
                row.Add(i3Shop.Bind(buy,()=>{
                    int cost=Skills16.ShopPrice(Homecoming.Manual20Price);
                    if(shops15Game.StreetCash<cost)shops15Game.Shops15Tell("Not enough cash");
                    else if(!shops15Game.Manual20Deliver(type,paint,Shops15Places.All[shops15Near].park))shops15Game.Shops15Tell("No room outside");
                    else{Shops15Pay(cost,"car");shops15Game.Shops15Tell("It is outside");}
                }));
            }
        }
        // Writes the whole page; after each press, not each frame.
        void Upgrades20Fill(){
            var root=i3Shop.Root;
            var listed=upgrades20Cars[upgrades20Car];
            var c=listed.car;
            root.Q<Label>("tune-car").text=Homecoming.Upgrades20Title(listed);
            root.Q<Label>("tune-count").text=(upgrades20Car+1)+" / "+upgrades20Cars.Count;
            bool sold=listed.type>=0&&Manual20.Trim(listed.type,listed.paint);
            for(int part=0;part<Upgrades20.Parts;part++){
                var row=upgrades20Rows[part];
                int have=c==null?0:Upgrades20.Get(c,part);
                bool picked=part==upgrades20Part,built=part==Upgrades20.Manual&&sold;
                int show=picked?upgrades20Value:have;
                row.EnableInClassList("selected",picked);
                var value=(Label)row[1];
                value.text=built?"Built that way":Upgrades20.Name(part,show);
                value.EnableInClassList("changed",show!=have);
                var next=(Button)row[2];var buy=(Button)row[3];var sell=(Button)row[4];
                bool can=picked&&show!=have&&show>0;
                if(can)buy.text="BUY  $"+Skills16.ShopPrice(Upgrades20.Price(part,show));
                if(have>0)sell.text="SELL  $"+Skills16.ShopPrice(Upgrades20.Price(part,have))/2;
                // A button that goes away hands the controller's place to NEXT of its row.
                var focus=root.focusController?.focusedElement;
                if(!can&&focus==buy||have<=0&&focus==sell)next.Focus();
                I3Menu.Show(next,!built);I3Menu.Show(buy,can);I3Menu.Show(sell,have>0&&!built);
            }
            for(int i=-1;i<upgrades20Figure.Length;i++){
                var row=upgrades20Numbers[i+1];
                ((Label)row[2]).text=upgrades20Part<0?"":i<0?"With this":upgrades20Text[i+4];
                if(i>=0)((Label)row[1]).text=upgrades20Text[i];
            }
        }
        void Upgrades20Turn(int by){
            upgrades20Car=(upgrades20Car+by+upgrades20Cars.Count)%upgrades20Cars.Count;
            upgrades20Part=-1;Upgrades20Count();Upgrades20Fill();
        }
        internal void Upgrades20Look(int part){
            var car=upgrades20Cars[upgrades20Car].car;
            int have=car==null?0:Upgrades20.Get(car,part);
            int from=upgrades20Part==part?upgrades20Value:have;
            // The engine comes a step at a time.
            upgrades20Value=part==Upgrades20.Engine?(from==have&&have<Upgrades20.Choices(part)-1?have+1:have):(from+1)%Upgrades20.Choices(part);
            upgrades20Part=part;Upgrades20Count();Upgrades20Fill();
        }
        internal bool Upgrades20Buy(int part,int value){
            var listed=upgrades20Cars[upgrades20Car];
            if(value<=0||!shops15Game.Coop29CanFit(listed))return false;
            int price=Skills16.ShopPrice(Upgrades20.Price(part,value));
            if(!Shops15Pay(price,"upgrade"))return false;
            var c=shops15Game.Upgrades20Keep(listed,0);
            int old=Upgrades20.Get(c,part);
            // What is taken off to make room goes back at half. A further engine stage keeps the ones before.
            if(old>0&&part!=Upgrades20.Engine)shops15Game.StreetPay(Skills16.ShopPrice(Upgrades20.Price(part,old))/2,"old part");
            Upgrades20.Set(c,part,value);c.spent+=price;
            listed.car=c;upgrades20Cars[upgrades20Car]=listed;
            Upgrades20Done();
            shops15Game.Shops15Tell(Upgrades20.Label[part]+": "+Upgrades20.Name(part,value));
            return true;
        }
        internal void Upgrades20Sell(int part){
            var listed=upgrades20Cars[upgrades20Car];
            var c=listed.car;
            if(c==null||!shops15Game.Coop29CanFit(listed))return;
            int have=Upgrades20.Get(c,part);
            if(have<=0)return;
            shops15Game.StreetPay(Skills16.ShopPrice(Upgrades20.Price(part,have))/2,"sold part");
            Upgrades20.Set(c,part,part==Upgrades20.Engine?have-1:0);
            Upgrades20Done();
        }
        void Upgrades20Done(){
            upgrades20Part=-1;
            shops15Game.Coop29Fit(upgrades20Cars[upgrades20Car]);
            shops15Game.Upgrades20Refit();
            shops15Game.Upgrades20Save();
            Upgrades20Count();Upgrades20Fill();
        }
        void Upgrades20Count(){
            var listed=upgrades20Cars[upgrades20Car];
            var c=listed.car??new Car20{type=listed.type,paint=listed.paint};
            var stock=shops15Game.Upgrades20Stock(listed.car,listed.type);
            Upgrades20Write(0,shops15Game.Upgrades20Figures(stock,c));
            if(upgrades20Part<0)return;
            var tried=JsonUtility.FromJson<Car20>(JsonUtility.ToJson(c));
            Upgrades20.Set(tried,upgrades20Part,upgrades20Value);
            Upgrades20Write(4,shops15Game.Upgrades20Figures(stock,tried));
        }
        void Upgrades20Write(int at,in Figures20 f){
            upgrades20Text[at]=Mathf.RoundToInt(f.horsepower)+" hp";
            upgrades20Text[at+1]=f.sprint.ToString("0.0")+" s";
            upgrades20Text[at+2]=f.braking.ToString("0")+" m";
            int cm=Mathf.RoundToInt(f.height*100);
            upgrades20Text[at+3]=cm==0?"stock":(cm>0?"+":"")+cm+" cm";
        }
    }
}
