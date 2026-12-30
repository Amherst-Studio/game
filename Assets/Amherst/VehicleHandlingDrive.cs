using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Stored with the build. Each profile keeps its own edits.
    [Serializable]
    public sealed class VehicleHandling
    {
        public enum Profile { Arcade, Street, Simulation, Drift }
        [Serializable]
        public struct Settings
        {
            public int response,highSpeed,grip,yaw,stability,drift,recovery;
            public Settings(int response,int highSpeed,int grip,int yaw,int stability,int drift,int recovery){
                this.response=response;this.highSpeed=highSpeed;this.grip=grip;this.yaw=yaw;
                this.stability=stability;this.drift=drift;this.recovery=recovery;
            }
        }
        public static Settings Defaults(Profile profile)=>profile switch {
            Profile.Street=>new Settings(55,45,54,22,48,18,62),
            Profile.Simulation=>new Settings(35,25,35,0,0,10,38),
            Profile.Drift=>new Settings(90,82,58,40,20,94,35),
            _=>new Settings(80,70,80,60,70,30,80)
        };
        public Profile profile;
        public Settings[] tunes={Defaults(Profile.Arcade),Defaults(Profile.Street),Defaults(Profile.Simulation),Defaults(Profile.Drift)};
        public Settings Active=>tunes[(int)profile];

        // The key is Tune18Fit's body id. Each model registers once, from its
        // own file. The actual build and overrides belong to a single driver.
        public const int Coupe=-1, Roadster=-2;
        static readonly Dictionary<int,Profile> models=new Dictionary<int,Profile>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetModels()=>models.Clear();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AuditModels(){Debug.Log("AMHERST native handling registrations "+models.Count+" body IDs "+string.Join(",",models.Keys));}
        public static void Register(int key,Profile initial=Profile.Arcade)=>models.Add(key,initial);
        internal static bool TryGet(int key,out Profile initial)=>models.TryGetValue(key,out initial);
    }

}
