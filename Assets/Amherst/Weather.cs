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
            Tell(conditions[weather]+"    /    "+Pad16Hints.Either("{Weather} Weather     {TimeOfDay} Time of day","{Wheel} + {Look}: Weather, Time of day"),2.6f);
        }
        void Climate(float dt){
            rain=Mathf.MoveTowards(rain,weather==2?1:0,dt*.66f);
            town.Rain(rain);
            // No rain falls indoors (Rooms19Walk.cs). The drops in the air are taken away: a particle system runs on by itself.
            if(rooms19Room!=null){kitSpray18?.RainOff();return;}
            Rooms19RainFrame=Time.frameCount;
            RainSpray18(dt);
        }
    }
}
