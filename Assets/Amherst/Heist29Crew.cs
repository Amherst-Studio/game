#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void Heist29CrewBegin(){
            if(testing&&Valley.Has("-heist29Crew"))StartCoroutine(Heist29CrewRun());
        }
        IEnumerator Heist29CrewRun(){
            while(!ready)yield return null;
            yield return Missions13Frames(20);
            var e=missions13;
            if(heist29Activity==null){Debug.LogError("PROBE FAIL change_job not loaded");Application.Quit(3);yield break;}
            if(e.State!=A13.State.Idle){e.Quit();Missions13Drain();}
            foreach(int i in heist29Activity.After)e.Times[i]=1;
            int prep=missions13Book.Find("change_hattie");
            if(prep>=0){e.Times[prep]=1;e.When[prep]=0;}
            e.Times[heist29Activity.Index]=0;
            if(!Missions13Begin(heist29Activity.Index)){Debug.LogError("PROBE FAIL change_job start");Application.Quit(3);yield break;}
            Missions13Check(Heist29NoRide==null,"ride available at meet");
            int rock=Heist29Step("rock");
            e.TestEnter(rock);Missions13Drain();
            var w=missions13Actors[e.Now.Steps[rock].Looks.By];
            int box=e.Now.Steps[rock].Looks.At;
            var machine=missions13Actors[box];
            var crew=missions13Actors[heist29Candido];
            var truck=missions13Actors[heist29TruckId];
            // TestEnter skips the approach. Set up the actors where the tour starts.
            crew.at=heist29Wait;w.at=heist29Wait+Vector2.right*4;
            truck.at=truck.target=machine.at+Vector2.left*6;
            Teleport(heist29Wait+Vector2.left*7,Mathf.PI*.5f);
            e.TestSet(0,1,0,-1);
            yield return Missions13Frames(20);
            Missions13Report();
            e.Side(box,1,out float x,out float y);
            for(int n=0;n<360;n++)Heist29Turns(crew,heist29Candido,1f/60);
            Missions13Check(Vector2.Distance(crew.at,new Vector2(x,y))<.4f,"crew holds free post");
            Missions13Check(Heist29Bar("Wait")=="Loose"&&Heist29NoRide!=null,"post label and ride refusal");
            var start=w.at;int cursor=w.pathAt;
            w.facing=WorldData.Heading(machine.at-start)+Mathf.PI;
            e.TestSet(1,1,0,-1);
            float min=100;
            for(int n=0;n<120;n++){
                Heist29Turns(w,w.id,1f/60);Heist29Turns(crew,crew.id,1f/60);
                min=Mathf.Min(min,Vector2.Distance(crew.at,machine.at));
            }
            float error=Mathf.Abs(Angle(w.facing,WorldData.Heading(machine.at-w.at)))*Mathf.Rad2Deg;
            Missions13Check(error<10&&w.at==start&&w.pathAt==cursor,"turn in two seconds",error.ToString());
            Missions13Check(min>=A13.LookDef.Reach,"crew clear throughout turn",min.ToString());
            yield return null;
            Missions13Check(missions13SignText=="HE IS TURNING ROUND"&&missions13SignLeft>0,"turn sign");
            Missions13Picture13("heist29-turn");
            yield return null;
            e.TestSet(0,3,0,-1);
            for(int n=0;n<90;n++)Missions13Act(w,w.id,1f/60);
            Missions13Check(w.pathAt>=cursor&&Vector2.Distance(start,w.at)>.4f,"tour resumes");
            for(int n=0;n<420;n++)Heist29Turns(crew,crew.id,1f/60);
            Missions13Check(Vector2.Distance(crew.at,heist29Wait)<.4f,"both posts taken");

            e.TestEnter(heist29LoadStep);Missions13Drain();
            Missions13TakeWheel(heist29TruckId);
            e.TestEnter(heist29Call);Missions13Drain();Missions13Stars();
            e.TestSet(0,0,1,8);
            int stars=StreetStars;
            street13Hidden=7;street13LastSeen=truck.at+Vector2.up*80;
            crew.aboard=false;crew.fallen=0;crew.at=player+Vector2.right*250;
            Heist29Tick(0);
            Missions13Check(stars>0&&StreetStars==stars&&street13LastSeen==truck.at&&street13Hidden==0,"shout reports truck without adding stars");
            Missions13Check(Vector2.Distance(crew.at,heist29Garage)<1.5f&&Vector2.Distance(crew.at,missions13Actors[heist29Tomas].at)>1,"fallen crew at garage");
            Missions13Check(Heist29NoRide!=null&&Heist29NoRide.Contains("sirens"),"ride refused after call");
            Missions13Check(Heist29Accept(0)&&Heist29Accept(0)&&!Heist29Accept(0)&&e.In.Paid==2,"two dollars fit at eight seconds");
            e.In.Paid=0;e.TestSet(0,0,1,36);
            Missions13Check(!Heist29Accept(0)&&e.In.Paid==0,"reject at 36");
            e.TestSet(0,0,1,20);
            Missions13Check(Heist29Accept(0)&&!Heist29Accept(0)&&e.In.Paid==1,"one dollar fits at twenty");
            e.In.Paid=0;e.TestSet(0,0,1,8);
            if(StreetCash<1)StreetPay(1,"probe");
            Missions13Check(Heist29CanPay,"pay row");
            var pad=Pad16.Host;
            bool used=Pad16.UsingPad;
            if(pad!=null)pad.pad16UsingPad=false;
            yield return null;
            Missions13Picture13("heist29-pay-keyboard");
            yield return null;
            if(pad!=null)pad.pad16UsingPad=true;
            yield return null;
            Missions13Check(Pad16.UsingPad&&Heist29CanPay,"pay row with pad hints");
            Missions13Picture13("heist29-pay-pad");
            yield return null;
            if(pad!=null)pad.pad16UsingPad=used;

            // He falls off the back: the machine must still ride there.
            yield return Missions13Frames(15);
            crew.aboard=false;crew.fallen=6;
            yield return Missions13Frames(20);
            Missions13Check(crew.order==A13.Order.Bed&&!crew.aboard&&heist29Load&&heist29Load.activeInHierarchy,"machine stays without Candido");
            Missions13Picture13("heist29-fallen");
            yield return null;
            crew.fallen=0;

            // What the machine calls the road, on the lot, at the gate and where the drive meets the road.
            var was=truck.at;
            var spots=new[]{Heist29Page.Centre,Heist29Page.At(-15,15),Heist29Page.At(-15,27),was};
            foreach(var spot in spots){
                truck.at=spot;
                var said=Heist29Words("I am on <road>.");
                Missions13Check(said.IndexOf("Rifle",System.StringComparison.OrdinalIgnoreCase)<0&&said.IndexOf("Univ",System.StringComparison.OrdinalIgnoreCase)<0
                    &&said.IndexOf("UMass",System.StringComparison.OrdinalIgnoreCase)<0&&!said.Contains("<"),"road name at "+spot,said);
                Debug.Log("PROBE NOTE machine says at "+spot+": "+said);
            }
            // All the shouted lines at the gate, through the same way as in play.
            truck.at=Heist29Page.At(-15,27);
            var roads=0;
            for(int n=0;n<12;n++){
                e.Remark(A13.Bark.Shout);Missions13Drain();
                var said=missions13Said1;
                if(said.Contains("a very small road"))roads++;
                Missions13Check(!said.Contains("<")&&said.IndexOf("Rifle",System.StringComparison.OrdinalIgnoreCase)<0,"shouted line "+n,said);
            }
            Missions13Check(roads>=3,"lines that name the road",roads.ToString());
            truck.at=was;

            var h=missions13Actors[heist29Hattie];
            Teleport(h.at+Vector2.up*10,WorldData.Heading(Vector2.down));
            e.TestEnter(Heist29Step("held"));Missions13Drain();Heist29Tick(0);
            Missions13Check(h.here&&Heist29Holds(h.at+Vector2.right*50)&&!Heist29Holds(h.at+Vector2.right*70),"Hattie 50 and 70 metres");
            yield return Missions13Frames(15);
            Missions13Picture13("heist29-hand");
            yield return null;
            Heist29Tick(15);
            Missions13Check(!Heist29Holds(h.at),"Hattie releases police");

            // The garage: the machine on the ground pays out. For the picture.
            e.TestEnter(Heist29Step("open"));Missions13Drain();
            yield return Missions13Frames(10);
            e.TestEnter(Heist29Step("coins"));Missions13Drain();
            Missions13StepOut();
            var paid=missions13Actors[box];
            var front=new Vector2(Mathf.Sin(paid.facing),Mathf.Cos(paid.facing));
            Teleport(paid.at+front*4,WorldData.Heading(-front));
            yield return Missions13Frames(150);
            Missions13Check(paid.here&&heist29Coins>30,"quarters pour at the garage",heist29Coins.ToString());
            Missions13Picture13("heist29-coins");
            yield return null;
            e.Quit();Missions13Drain();
            Debug.Log("AMHERST heist29Crew failures "+missions13ProbeFails);
            Application.Quit(missions13ProbeFails==0?0:3);
        }
    }
}
#endif
