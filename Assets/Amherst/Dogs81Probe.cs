#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int fails81;
        bool freeze81,keys81;
        void Check81(bool ok,string name,float value){
            if(!ok)fails81++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} dogs81 {name} value={value:F4}");
        }
        IEnumerator Picture81(string name){
            yield return null;
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            if(!image){Check81(false,name+" missing pixels",0);yield break;}
            float low=1,high=0;
            int lit=0;
            bool prompt=name.StartsWith("event-");
            for(int y=prompt?image.height/10:image.height/3;y<(prompt?image.height*2/5:image.height*2/3);y+=3)
                for(int x=image.width/3;x<image.width*2/3;x+=3){
                    Color c=image.GetPixel(x,y);
                    low=Mathf.Min(low,c.grayscale);high=Mathf.Max(high,c.grayscale);
                    if(c.r>.62f&&c.g>.38f&&c.b<c.r*.72f)lit++;
                }
            File.WriteAllBytes(Path.Combine(TestFolder,"dogs81-"+name+".png"),image.EncodeToPNG());
            Destroy(image);
            Check81(high-low>.04f&&(!prompt||lit>=3),name+" center contrast or gold pixels",prompt?lit:high-low);
        }
        IEnumerator DogShot81(Dog81 d,string name){
            var middle=Ground81(d.map81)+Vector3.up*(.48f+Lift81(d));
            var right=Quaternion.Euler(0,d.yaw81*Mathf.Rad2Deg,0)*Vector3.right;
            HoldCamera(middle+right*(d.mode81==DogMode81.Bite?3.4f:2.35f)+Vector3.up*.22f,middle,39);
            yield return Picture81(name);
            var head=lens.WorldToViewportPoint(d.view81.head81.position);
            var tail=lens.WorldToViewportPoint(d.view81.tail81.position);
            var nose=lens.WorldToViewportPoint(d.view81.head81.TransformPoint(0,.011f,.218f));
            Check81(head.z>0&&head.y>0&&head.y<1&&tail.x>0&&tail.x<1&&nose.x>0&&nose.x<1&&
                (head.x-tail.x)*(nose.x-head.x)>0,name+" nose ahead in frame",nose.x-tail.x);
            ReleaseCamera();
        }
        IEnumerator RunDogs81(){
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            float limit=Time.realtimeSinceStartup+420;
            var steps=ShotGuard(Sequence81());
            while(steps.MoveNext()){
                if(Time.realtimeSinceStartup>=limit){Check81(false,"timeout seconds",420);break;}
                yield return steps.Current;
            }
            StopEvent81();ReleaseCamera();
            freeze81=keys81=false;
        }
        IEnumerator Sequence81(){
            while(!ready)yield return null;
            castTaps.Clear();castHeld.Clear();page=0;mute=true;testThrottle=false;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            yield return RifleProbe81();
            freeze81=true;
            Guns27Stand();Guns27Empty();
            yield return Guns27Wait(.4f);
            var car=street13Cops[0];var o=street13Officers[0];
            car.map=player-guns27Along*9;car.forward=guns27Along;car.speed=0;car.who=0;car.on=true;
            StreetSetStars(3);Street13Deploy(car,0);
            Check81(o.on&&!o.carbine81&&live81==0,"three stars dogs",live81);
            Street13Dismiss(o);StreetSetStars(4);street13Seen=true;
            Street13Deploy(car,0);
            var d=dogs81[0];
            float seconds=0;
            while(d.mode81==DogMode81.Exit&&seconds<12){DogsTick81(.02f);seconds+=.02f;}
            Check81(live81==1&&seconds>0&&seconds<12&&!o.carbine81&&
                (d.map81-car.map).magnitude>1.5f,"four stars exit seconds",seconds);
            if(d.view81==null||live81==0){Check81(false,"model",0);yield break;}
            var start=player;
            d.yaw81=Heading(guns27Along);
            yield return DogShot81(d,"side");
            PairProbe81(d);
            // Use the same dispatch and movement on a clear strip, with the runner at full sprint.
            var across=new Vector2(-guns27Along.y,guns27Along.x);
            for(int k=6;k<=64;k++){
                var a=start+across*((k%2==0?1:-1)*(k/2+3));
                bool clear=true;
                for(int j=-9;j<30;j++){
                    var p=a+guns27Along*j;
                    if(!OpenStep65(p)||town.Blocked(p,.3f)||RoadNear(p,out var road)&&road.distance<5){clear=false;break;}
                }
                if(clear){start=a;break;}
            }
            Check81((start-player).sqrMagnitude>1,"open field offset meters",(start-player).magnitude);
            player=start;d.map81=start-guns27Along*9;d.last81=player;d.scan81=0;
            float slide=0;int samples=0;
            bool leap=false,planted=false;
            var last=Vector3.zero;
            for(int i=0;i<720&&d.mode81!=DogMode81.Bite;i++){
                m10Speed=6.9f;player+=guns27Along*(6.9f/120);
                DogsTick81(1f/120);DrawDog81(d,1f/120,default);
                if(d.view81.planted81&&planted){slide=Mathf.Max(slide,(d.view81.paw81.position-last).magnitude);samples++;}
                planted=d.view81.planted81;last=d.view81.paw81.position;
                if(!leap&&d.mode81==DogMode81.Leap&&d.time81>.09f){
                    leap=true;lastPose=player;yield return DogShot81(d,"leap");
                }
            }
            Check81(samples>5&&slide<.04f,"stance drift meters",slide);
            Check81(leap&&d.mode81==DogMode81.Bite,"sprint caught after leap meters",(player-start).magnitude);
            d.map81=player-guns27Along*.55f;
            Change81(d,DogMode81.Bite);d.slot81=-1;d.leg81=true;
            yield return DogShot81(d,"bite");
            var point=Limb81(d,0);
            float gap=Vector3.Distance(point,d.view81.head81.TransformPoint(0,.011f,.218f));
            Check81(point!=default&&gap<.06f,"teeth to shin meters",gap);
            yield return EventProbe81(d,false);
            yield return EventProbe81(d,true);
            d.time81=.27f;yield return DogShot81(d,"thrown-off");
            d.time81=5.98f;DogsTick81(.01f);
            Check81(d.mode81==DogMode81.Toss,"still recovering seconds",d.time81);
            DogsTick81(.03f);
            Check81(d.mode81==DogMode81.Run&&d.cool81>0,"extra leap delay",d.cool81);
            d.map81=player+guns27Along*3;d.yaw81=Heading(-guns27Along);
            d.speed81=11;
            for(int i=0;i<4;i++){
                d.phase81=Mathf.Repeat(.06f+i*.25f,1);
                yield return DogShot81(d,"gallop-"+(i+1));
            }
            Valley.RequestHour(23,true);yield return Guns27Wait(1.5f);
            yield return DogShot81(d,"night");
            Valley.RequestHour(13,true);
            for(int i=0;i<3;i++){
                d.map81=player+guns27Along*1.3f;d.scan81=d.cool81=0;d.missing81=0;
                Change81(d,DogMode81.Run);d.last81=player;
                if(i==0)rooms19Room=new Rooms19Live();
                if(i==1)walking=false;
                if(i==2)m10State=M10.Swim;
                int bites=0;
                for(int j=0;j<700&&d.mode81!=DogMode81.Return;j++){DogsTick81(.02f);if(d.mode81==DogMode81.Bite)bites++;}
                rooms19Room=null;walking=true;m10State=M10.Ground;
                Check81(bites==0&&d.mode81==DogMode81.Return,(i==0?"building":i==1?"car":"lake")+" search seconds",d.missing81);
            }
            Check81(walking&&!Swim21Refuge&&FootUp76(o)&&d.officer81==o,"handler after recall",o.cop);
            for(int i=0;i<2;i++)FighterProbe81(d,o,i==1);
            d.slot81=-1;d.map81=player+guns27Along;Change81(d,DogMode81.Run);
            bool hit=Kick81();
            Check81(hit&&d.mode81==DogMode81.Limp,"kick retreats",(int)d.mode81);
            yield return DogShot81(d,"limp");
            Change81(d,DogMode81.Bite);
            d.slot81=-1;d.round81=0;o.map=player+guns27Along;
            float before=street13Health;
            for(int round=0;round<3;round++){
                d.result81=2;Resolve81(d,.01f);
                Check81(street13Outcome==(round==2?2:0),"arrest only on third failure",round+1);
            }
            Check81(Mathf.Abs(before-street13Health-18)<.01f,"total bite damage",before-street13Health);
            StreetSetStars(0);
            Check81(live81==0,"dogs after release",live81);
        }
        void PairProbe81(Dog81 d){
            var car=street13Cops[1];
            var other=dogs81[1];
            car.map=street13Cops[0].map-guns27Along*6;car.forward=guns27Along;
            car.who=0;car.on=true;car.speed=0;
            Street13Deploy(car,1);
            var o=street13Officers[1];
            Deploy81(o,car);
            Check81(live81==2&&other.car81==1&&d.car81==0,"two cars one dog each",live81);
            if(live81==2){
                var w=new Net16.Net16Writer(128);var r=new Net16.Net16Reader();
                Change81(other,DogMode81.Bite);other.round81=2;
                WriteDogs81(w,134);
                bool good=ReadDogs81(r.Set(w.Data,0,w.Length),out int tick)&&tick==134&&
                    incoming81[1].mode81==DogMode81.Bite&&(incoming81[1].flags81&3)==2&&
                    (incoming81[1].map81-other.map81).sqrMagnitude<.0001f;
                int bad=0;
                for(int n=0;n<w.Length;n++)if(ReadDogs81(r.Set(w.Data,0,n),out _))bad++;
                Check81(good&&bad==0,"mid-bite packet bytes and all cuts",w.Length);
                Change81(other,DogMode81.Run);
                // Repeat two straight strides. Exclude spawning, file I/O and the camera.
                var origin=d.map81;
                var second=other.map81;
                long at=0,bytes=0;
                for(int i=-32;i<192;i++){
                    if(i==0){at=System.Diagnostics.Stopwatch.GetTimestamp();bytes=System.GC.GetAllocatedBytesForCurrentThread();}
                    if(i%16==0){
                        d.map81=origin;other.map81=second;
                        d.yaw81=Heading(player-origin);other.yaw81=Heading(player-second);
                    }
                    DogsTick81(1f/60);
                    DogsLate81(1f/60);
                }
                bytes=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
                float ms=(System.Diagnostics.Stopwatch.GetTimestamp()-at)*1000f/System.Diagnostics.Stopwatch.Frequency/192;
                Check81(ms<.15f,"two dogs CPU milliseconds",ms);
                Check81(bytes==0,"two dogs allocated bytes",bytes);
                d.map81=origin;d.cool81=d.hop81=d.blocked81=0;
            }
            Coop29Retire(1);
        }
        void FighterProbe81(Dog81 d,Street13Officer o,bool gang){
            var p=player+guns27Along*3;
            int slot=Guns27Person(p,false);
            var f=folks[slot];
            var old=factions28Members[0];
            if(gang){
                factions28Members[0]=new Faction28Member{slot=slot,present=true,target=Coop29Quarry,role=Faction28Role.Attack,map=p};
                f.faction28=1;
            }else street13People[0]=new Street13Person{slot=slot,id=f.id,foe=Coop29Quarry,mode=3};
            o.map=player;
            f.wear|=Child22;
            Check81(Threat81(o)<0,"child excluded",Threat81(o));
            f.wear&=unchecked((ushort)~Child22);
            int threat=Threat81(o);
            Check81(threat==slot&&Adult81(slot,f),gang?"gang threat":"attacker threat",threat);
            d.map81=p-guns27Along*1.6f;d.yaw81=Heading(guns27Along);d.scan81=d.cool81=d.hop81=d.missing81=d.blocked81=0;
            d.slot81=-1;Change81(d,DogMode81.Run);
            for(int i=0;i<50&&d.mode81!=DogMode81.Bite;i++)DogsTick81(.02f);
            Check81(d.mode81==DogMode81.Bite&&d.slot81==slot,gang?"gang bite":"attacker bite",d.slot81);
            for(int i=0;i<151;i++)DogsTick81(.02f);
            Check81(!HeldFolk81(f)&&(gang?factions28Members[0].outOfFight:street13People[0].mode==0),"detained seconds",3.02f);
            f.faction28=0;factions28Members[0]=old;street13People[0]=default;FolkRemove(slot);
        }
        IEnumerator EventProbe81(Dog81 d,bool pad){
            var host=Pad16.Host;
            host.pad16UsingPad=pad;
            bool hold=host.hold81;host.hold81=false;
            if(pad){
                host.pad16ProbeStarted=host.pad16Probe=true;
                host.pad16Virtual=InputSystem.AddDevice<Gamepad>();
            }
            Change81(d,DogMode81.Bite);d.slot81=-1;d.token81++;d.round81=d.result81=0;keys81=true;
            yield return null;
            float health=street13Health;
            for(float until=Time.realtimeSinceStartup+3.4f;Time.realtimeSinceStartup<until&&d.result81==0;)yield return null;
            Resolve81(d,.02f);
            Check81(d.round81==1&&Mathf.Abs(health-street13Health-6)<.01f,(pad?"pad":"keys")+" failed damage",health-street13Health);
            yield return null;
            float x=Right81?1:-1;
            if(pad)InputSystem.QueueStateEvent(host.pad16Virtual,new GamepadState{leftStick=new Vector2(x,0)});
            else castHeld.Add(Actions.Legacy(Right81?Cmd.Right:Cmd.Left));
            yield return null;yield return null;
            castHeld.Clear();
            Check81(turned81&&taps81==0,"direction before presses",x);
            yield return Picture81(pad?"event-controller":"event-keyboard");
            for(int i=0;i<3;i++){
                if(pad)InputSystem.QueueStateEvent(host.pad16Virtual,new GamepadState().WithButton(GamepadButton.DpadRight));
                else castTaps.Add(Actions.Legacy(Cmd.Interact));
                yield return null;castTaps.Clear();
                if(pad)InputSystem.QueueStateEvent(host.pad16Virtual,new GamepadState());
                yield return null;
            }
            Resolve81(d,.02f);
            Check81(taps81==3&&d.mode81==DogMode81.Toss,(pad?"pad":"keys")+" success presses",taps81);
            StopEvent81();keys81=false;host.hold81=hold;
            if(pad){host.pad16Probe=false;InputSystem.RemoveDevice(host.pad16Virtual);host.pad16Virtual=null;}
        }
    }
}
#endif
