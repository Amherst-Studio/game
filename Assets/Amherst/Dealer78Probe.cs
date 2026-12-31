#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int failed78;
        bool frame78;
        Vector3 eye78,aim78;
        void Check78(bool ok,string numbers){
            if(!ok)failed78++;
            Debug.Log((ok?"PROBE PASS dealer78 ":"PROBE FAIL dealer78 ")+numbers);
        }

        IEnumerator Picture78(string name,Vector3 focus,Vector3 offset){
            frame78=!DealerUp78;
            aim78=focus;eye78=focus+offset;
            yield return Settle(5);
            yield return new WaitForEndOfFrame();
            var screen=lens.WorldToViewportPoint(focus);
            var image=CaptureView();
            if(!image){Check78(false,name+" pixels=0");frame78=false;yield break;}
            float lo=1,hi=0;
            int start=DealerUp78?image.width/2:image.width/5;
            for(int x=start;x<image.width*9/10;x+=9)
                for(int y=image.height/4;y<image.height*3/4;y+=9){
                    float light=image.GetPixel(x,y).grayscale;
                    lo=Mathf.Min(lo,light);hi=Mathf.Max(hi,light);
                }
            Check78(screen.z>0&&screen.y>.24f&&screen.y<.76f&&
                Mathf.Abs(screen.x-(DealerUp78?.67f:.5f))<.13f&&hi-lo>.055f,
                $"{name} screen={screen:F2} contrast={hi-lo:F3} frame={Time.frameCount}");
            File.WriteAllBytes(Path.Combine(TestFolder,"dealer78-"+name+".png"),image.EncodeToPNG());
            Destroy(image);frame78=false;
        }

        IEnumerator DealerProbe78(){
            yield return Settle(10);
            Check78(OwnModel78==-1&&OwnCount78==1&&OwnShape78==Cars18.Hatchback&&
                !coupe.gameObject.activeInHierarchy&&!concept.gameObject.activeInHierarchy,
                $"start={OwnName78} count={OwnCount78} paint={enamel}");
            yield return Picture78("start-car",car.position+Vector3.up*.8f,car.forward*5+car.right*3+Vector3.up*1.2f);
            LoadCar78(JsonUtility.FromJson<Appearance>("{\"concept\":false,\"finish\":2}"));
            bool once=MigrationCheck78(out int refund);
            Check78(once&&OwnModel78==-1&&ModelAt78(0)==-1&&!Owned78(0)&&!Owned78(1)&&!Owned78(2),
                $"legacy refund={refund} model={OwnModel78} rows={OwnCount78}");
            Check78(RareProbe78(out int drives,out int parks),$"5000 draws each driving={drives} parked={parks}");
            Valley.RequestHour(12,true);Valley.RequestWeather(0,true);
            yield return PreparePlace31(Delivery78,"dealer78");
            Place(Delivery78,0);
            yield return Settle(60);
            Check78(town.DealerFound78&&site78&&DealerOpen78,$"survey={town.DealerFound78} hour={Valley.Hour:F2}");
            if(!site78)yield break;
            var front=site78.position+new Vector3(0,2,6.6f);
            yield return Picture78("road-day",front,new Vector3(1,.3f,16));
            Valley.RequestHour(22,true);yield return Settle(60);
            Check78(!DealerOpen78&&shutters78.gameObject.activeInHierarchy&&!lot78.gameObject.activeInHierarchy,
                $"night hour={Valley.Hour:F2} shutter={shutters78.gameObject.activeInHierarchy}");
            yield return Picture78("road-night",front,new Vector3(1,.3f,16));
            Valley.RequestHour(11,true);yield return Settle(60);
            var center=(show78[0].position+show78[1].position)*.5f+Vector3.up*.8f;
            yield return Picture78("showroom",center,new Vector3(0,.95f,4.75f));
            var left=lens.WorldToViewportPoint(show78[0].position+Vector3.up*.8f);
            var right=lens.WorldToViewportPoint(show78[1].position+Vector3.up*.8f);
            Check78(left.z>0&&right.z>0&&Mathf.Min(left.x,right.x)>.02f&&Mathf.Max(left.x,right.x)<.98f&&
                Mathf.Abs(right.x-left.x)>.25f,$"two displays x={left.x:F2},{right.x:F2}");
            yield return Picture78("lot",show78[2].position+Vector3.up*.8f,new Vector3(3,1,5));
            walking=true;
            Store30TestStand(Desk78+Vector2.down,Mathf.PI);
            Store30TestCash(10);
            yield return Settle(6);
            var host=Pad16.Host;
            host.pad16ProbeStarted=host.pad16Probe=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            host.pad16Virtual=InputSystem.AddDevice<Gamepad>();
            host.pad16UsingPad=false;
            var key=Actions.Legacy(Cmd.Interact);
            castTaps.Add(key);yield return null;castTaps.Remove(key);
            yield return Settle(6);
            Check78(DealerUp78,$"desk distance={(player-Desk78).magnitude:F1}");
            if(!DealerUp78)yield break;
            yield return Picture78("card-keys",show78[0].position+Vector3.up*.72f,default);
            counter78.ProbeSubmit("buy78");
            Check78(DealerUp78&&StreetCash==10&&!Owned78(0)&&counter78.Root.Q<Label>("said78").text.Contains("Short"),
                $"declined cash={StreetCash} owned={OwnCount78}");
            host.pad16UsingPad=true;
            counter78.Root.Q<Button>("paint78").Focus();
            yield return PadPress47(GamepadButton.South);
            var box=counter78.Root.Q<Button>("buy78").worldBound;
            Check78(Pad16.UsingPad&&finish78==1&&box.width>0&&box.yMax<=counter78.Root.worldBound.yMax,
                $"pad={Pad16.UsingPad} paint={finish78} buy={box}");
            yield return Picture78("card-pad",show78[0].position+Vector3.up*.72f,default);
            Store30TestCash(Prices78[0]+20);
            counter78.Root.Q<Button>("buy78").Focus();
            yield return PadPress47(GamepadButton.South);
            yield return Settle(5);
            Check78(!DealerUp78&&Owned78(0)&&StreetCash==20&&(parked-Delivery78).sqrMagnitude<.1f&&
                coupe.gameObject.activeInHierarchy&&stockPaint78[0]!=enamel&&coats78[0].GetColor("_BaseColor")!=coachwork[14].GetColor("_BaseColor"),
                $"bought cash={StreetCash} outside={parked} stock={stockPaint78[0]} paint={enamel}");
            InputSystem.RemoveDevice(host.pad16Virtual);host.pad16Virtual=null;
            yield return Picture78("bought",car.position+Vector3.up*.7f,new Vector3(3,1,5));
            U4Save.Finish();
            var disk=new ProgressFile(U4Folder,U4Migrate,U4Validate,Debug.LogError);
            var saved=disk.Get(AppearanceKey);
            if(saved!=null)LoadCar78(JsonUtility.FromJson<Appearance>(saved));
            disk.Close();
            Check78(saved!=null&&Owned78(0)&&OwnCount78==2&&OwnModel78==0&&enamel==1,
                $"reload model={OwnModel78} count={OwnCount78} paint={enamel}");
        }
    }
}
#endif
