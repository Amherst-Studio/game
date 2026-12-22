using System.Collections;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -offscreenTour -ridgeWeather. Match the daytime
        // ridge-garage and ridge-door (views.csv), ridge-roof (extra.csv).
        IEnumerator RidgeWeather(){
            Require(testing&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080,"ridge weather requires isolated 1080p");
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
                Require(rain==expected,"ridge weather failed to settle "+label);
                yield return Settle(48);
                yield return FrontView("ridge-garage-"+label,483.20f,-1362.18f,484.93f,-1355.83f,1.648f,51,1.65f);
                yield return FrontView("ridge-door-"+label,474.51f,-1339.36f,480.09f,-1340.89f,1.648f,57,1.42f);
                yield return FrontView("ridge-roof-"+label,467.23f,-1360.83f,485.66f,-1344.88f,16.44f,55,4.46f);
                Require(weather==mode&&clearDay==day&&rain==expected,"ridge weather state changed "+label);
                Debug.Log($"AMHERST ridge weather {label} sky={mode} rain={rain} day={day}");
            }
            Debug.Log("AMHERST ridge weather passed 18 views");
        }
    }
}
