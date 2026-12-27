using UnityEngine;
namespace Amherst {
    public sealed partial class Homecoming {
        readonly string[] conditions={"Fair","Overcast","Rain","Valley fog"};
        int weather;
        float rain;
        void InitWeather(){
            InitSpray18();
        }
        void ChangeWeather(int n){
            weather=Mathf.Clamp(n,0,3);
            LightingPreset();
            Tell(conditions[weather]+"    /    Y   Weather     T   Time of day",2.6f);
        }
        void Climate(float dt){
            rain=Mathf.MoveTowards(rain,weather==2?1:0,dt*.66f);
            town.Rain(testing && strollWetOnly ? 1f : rain);
            RainSpray18(dt);
        }
    }
}
