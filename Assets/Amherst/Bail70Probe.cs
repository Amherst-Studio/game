#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator BailProbe70(){
            ReleaseCamera();
            Place(guns27Spot,Heading(guns27Along));
            street13Health=Street13MaxHealth;
            int rate=Time.captureFramerate;
            Time.captureFramerate=60;
            for(int i=0;i<12;i++)yield return null;
            speed=50/3.6f;Engage();
            int recovered=m10Recovered,forced=m10Forced;
            Vector3 from=car.position,forward=car.forward;
            var end=new WaitForEndOfFrame();
            ToggleCar(true);
            int driverDoor=BailFleet70?BailPanel70(BailBody70):-1;
            int opened=-1,left=-1;
            float wide=0,slide=0;
            for(int i=0;i<75;i++){
                yield return end;
                // Fleet panels rotate under their own rendered body.
                var panels=Neighborhood.Player18.shown52;
                var door=driverDoor<0?doors18.Door52(0):
                    panels!=null&&driverDoor<panels.Length?panels[driverDoor]:null;
                if(door&&!walking){
                    float angle=Vector3.Angle(door.forward,driverDoor<0?car.forward:door.parent.forward);
                    wide=Mathf.Max(wide,angle);
                    if(opened<0&&angle>27){
                        opened=i;
                        if(guns27Shots_!=null)ScreenCapture.CaptureScreenshot(Path.Combine(guns27Shots_,"bail70-door.png"));
                    }
                }
                if(!Move10Limp)continue;
                var hips=activePerson.pelvis.position;
                if(left<0){
                    left=i;
                    var screen=lens.WorldToViewportPoint(hips);
                    float side=Vector3.Dot(hips-car.position,car.right);
                    WheelCheck70(opened>=0&&left>opened&&side< -1&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1&&screen.z>0,
                        "door before driver exits left",$"frames={opened}/{left} deg={wide:F1} side={side:F2} viewport={screen:F2}");
                }
                slide=Mathf.Max(slide,Vector3.Dot(hips-from,forward));
                if(i==left+18&&guns27Shots_!=null)ScreenCapture.CaptureScreenshot(Path.Combine(guns27Shots_,"bail70-slide.png"));
            }
            float travel=Vector3.Dot(car.position-from,forward);
            WheelCheck70(left>=0&&slide>3&&travel>slide&&bailRoll70&&!braking&&street13Health>76&&street13Health<84,
                "empty car rolls past sliding driver",$"travel={travel:F1} slide={slide:F1} hp={street13Health:F1} at15={BailDamage70(15)} at130={BailDamage70(130)}");
            for(int i=0;i<920&&Move10Limp;i++)yield return null;
            yield return end;
            float height=activePerson.head.position.y-activePerson.left.ankle.position.y;
            WheelCheck70(m10Recovered>recovered&&m10Forced==forced&&height>1.1f&&BailDamage70(15)==0&&BailDamage70(130)==100,
                "stands after slide",$"height={height:F2} recovered={m10Recovered-recovered} forced={m10Forced-forced}");
            if(guns27Shots_!=null)ScreenCapture.CaptureScreenshot(Path.Combine(guns27Shots_,"bail70-up.png"));
            Time.captureFramerate=rate;
            yield return null;yield return null;
        }
    }
}
#endif
