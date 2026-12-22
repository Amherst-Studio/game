using System.Collections;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -offscreenTour -eastWeather. Match the daytime
        // east-garage and east-door (views.csv), east-roof (extra.csv).
        IEnumerator EastWeather(){
            Require(testing&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080,"east weather requires isolated 1080p");
            mute=true;
            var labels=new[]{"day","overcast","mist","rain","dusk","late-rain"};
            int i=0;
            foreach(int mode in new[]{0,1,3,2,0,2}){
                bool day=i<4;
                clearDay=day;
                ChangeWeather(mode);
                float expected=mode==2?1f:0f;
                string label=labels[i++];
                for(int n=0;rain!=expected&&n<600;n++)yield return null;
                Require(rain==expected,"east weather failed to settle "+label);
                yield return Settle(48);
                yield return FrontView("east-garage-"+label,699.35f,-1026.81f,698.27f,-1018.60f,1.648f,54,1.65f);
                yield return FrontView("east-door-"+label,708.26f,-1026.11f,709.126f,-1021.047f,1.648f,56,1.48f);
                yield return FrontView("east-roof-"+label,693.27f,-1033.54f,705.44f,-1017.13f,15.36f,53,3.62f);
                Require(weather==mode&&clearDay==day&&rain==expected,"east weather state changed "+label);
                Debug.Log($"AMHERST east weather {label} sky={mode} rain={rain} day={day}");
            }
            Debug.Log("AMHERST east weather passed 18 views");
        }
    }
}
