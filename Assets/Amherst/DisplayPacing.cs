using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Honor display sync. On this Mac the panel reports 120 Hz, so use
        // alternate refreshes while playing and every fourth after a rest.
        // No change to pixel count, simulation clocks, or draw distance.
        bool paceDisplay;
        int driveSync=1,restSync=1,lastSync;
        double lastActivity,nextRateCheck;
        Vector2 lastPacedPosition;
        void PaceDisplay(double now){
            if(now>=nextRateCheck){
                nextRateCheck=now+2;
                float hz=(float)Screen.currentResolution.refreshRateRatio.value;
                if(hz<24||!float.IsFinite(hz))hz=60;
                driveSync=Mathf.Clamp(Mathf.RoundToInt(hz/60),1,4);
                restSync=Mathf.Clamp(Mathf.FloorToInt((hz+.5f)/30),driveSync,4);
            }
            if((lastPacedPosition-player).sqrMagnitude>.000001f||Mathf.Abs(speed)>.08f||cruise||
               (!testing&&((Keys!=null&&Keys.anyKey.isPressed)||Mouse.current?.leftButton.isPressed==true||
                           Mouse.current?.rightButton.isPressed==true)))lastActivity=now;
            lastPacedPosition=player;
            int desired=page==0&&now-lastActivity<6?driveSync:restSync;
            if(lastSync==desired)return;
            lastSync=QualitySettings.vSyncCount=desired;
            if(testing)Debug.Log($"AMHERST pace sync={desired} at {player}");
        }
    }
}
