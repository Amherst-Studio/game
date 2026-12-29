#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int bus30Failures;
        void Bus30Check(bool ok,string detail){
            if(!ok)bus30Failures++;
            Debug.Log("PROBE "+(ok?"PASS":"FAIL")+" bus30 "+detail);
        }
        IEnumerator Bus30Picture(string name){
            yield return new WaitForEndOfFrame();
            var picture=CaptureView();
            float low=1,high=0;
            if(picture!=null){
                for(int x=4;x<picture.width;x+=20)for(int y=4;y<picture.height;y+=20){
                    float value=picture.GetPixel(x,y).grayscale;
                    low=Mathf.Min(low,value);high=Mathf.Max(high,value);
                }
                File.WriteAllBytes(Path.Combine(TestFolder,"bus30-"+name+".png"),picture.EncodeToPNG());
                Destroy(picture);
            }
            Bus30Check(high-low>.04f,"picture "+name);
        }
        IEnumerator Bus30Probe(){
            Directory.CreateDirectory(TestFolder);
            Bus30Check(bus30Ready,"survey and directed road links");
            if(!bus30Ready)yield break;
            for(int i=0;i<bus30Calls.Length;i++)
                Bus30Check(Bus30Approach(i,54,out _,out _,out _),bus30Calls[i].name+" approach");
            var stop=bus30Calls[2];
            Teleport(stop.wait+stop.forward*32,Heading(stop.forward));
            Missions13StepOut();
            player=lastPose=stop.wait+stop.forward*.95f;
            heading=bodyAngle=yaw=Heading(-Right22(stop.forward));
            move10Live=false;
            Valley.RequestHour(12,true);
            int cash=StreetCash;
            StreetWallet.RestoreCash(4);
            int boarded=mannersBoarded22,off=mannersAlighted22;
            float start=Valley.Time;
            int peak=0;
            while(bus30Door==null&&Valley.Time-start<50){
                int count=0;
                foreach(var c in traffic)if(c.manners22.job==Job22.Bus)count++;
                peak=Mathf.Max(peak,count);
                yield return null;
            }
            Bus30Check(peak<=4&&bus30Door!=null,"doors at campus, peak "+peak);
            if(bus30Door!=null){
                var bus=bus30Door;
                var pose=CarPose14(bus);
                var eye=pose.MultiplyPoint3x4(new Vector3(8,2.3f,4));
                lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(pose.MultiplyPoint3x4(Vector3.up*1.3f)-eye));
                yield return Bus30Picture("doors");
                StreetWallet.RestoreCash(0);
                Bus30Check(!Bus30Board()&&!aboard14&&StreetCash==0,"no credit");
                StreetWallet.RestoreCash(4);
                Bus30Check(Bus30Board()&&!Bus30Board()&&StreetCash==3,"single $1 fare");
                if(bus30Seat!=null){
                    yield return null;
                    yield return Bus30Picture("seat");
                    Raise14();
                    for(int i=0;i<24;i++)yield return null;
                    yield return Bus30Picture("phone");
                    Lower14();
                    while(bus30Seat!=null&&bus.speed<2&&Valley.Time-start<75)yield return null;
                    Bus30Check(bus30Seat==bus&&bus.speed>=2&&bus.manners22.door==0,"depart closed");
                    if(bus30Seat!=null&&bus.speed>=2){
                        Bus30Request();
                        yield return Bus30Skip();
                        float until=Valley.Time+45;
                        while(bus30Seat!=null&&Valley.Time<until)yield return null;
                        Bus30Check(!aboard14&&walking&&(player-bus30Calls[3].wait).sqrMagnitude<100,"requested Fairfield exit");
                        yield return Bus30Picture("exit");
                    }
                }
            }
            Debug.Log($"bus30 crowd boarded {mannersBoarded22-boarded}, alighted {mannersAlighted22-off}");
            StreetWallet.RestoreCash(cash);
            Debug.Log($"bus30 probe done, {bus30Failures} failures");
        }
    }
}
#endif
