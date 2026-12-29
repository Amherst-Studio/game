#if UNITY_EDITOR
using System;
using UnityEngine;

namespace Amherst
{
    // Run in play mode after BeforeSceneLoad registration has completed.
    internal static class RallyHandlingCheck
    {
        [UnityEditor.MenuItem("Amherst/Checks/Rally handling registration")]
        static void Check(){
            Require(Application.isPlaying,"Run this check in play mode");
            Require(Rally21.Pippin==13&&Rally21.Vetta==14&&Rally21.Quabbin==15,"Body ids");
            int[] keys={Rally21.Pippin,Rally21.Vetta,Rally21.Quabbin};
            VehicleTable[] rows={Rally21Rows.Pippin,Rally21Rows.Vetta,Rally21Rows.Quabbin};
            float[] torque={640,1000,1500},front={2,.94f,0},bias={1.24f,1.16f,1.12f};
            for(int i=0;i<keys.Length;i++){
                Require(VehicleHandling.TryGet(keys[i],out var initial)&&initial==VehicleHandling.Profile.Arcade,"Arcade registration");
                var row=rows[i];
                Require(row.Rally&&row.Torque==torque[i]&&row.Drive[0]==front[i],"Stock torque and drive bias");
                Require(Mathf.Approximately(row.Drive[0]+row.Drive[1],2)&&row.BrakeShare[0]==bias[i],"Axle and brake shares");
                Require(row.Hand[0]==0&&row.Hand[1]>0,"Rear handbrake");
                string stock=JsonUtility.ToJson(row);
                var copy=row.Copy();copy.Drive=(float[])row.Drive.Clone();copy.Drive[0]+=1;
                Require(JsonUtility.ToJson(row)==stock,"Stock row remains immutable");
                var handling=new VehicleHandling();
                foreach(VehicleHandling.Profile profile in Enum.GetValues(typeof(VehicleHandling.Profile))){
                    handling.profile=profile;
                    Require(handling.Active.grip==VehicleHandling.Defaults(profile).grip,"Shared profile selection");
                }
            }
            Debug.Log("Rally handling registration and stock table checks passed. Live car changes, profiles and stage driving still require a driving session.");
        }
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
#endif
