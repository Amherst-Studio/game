using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Draw the normal tree geometry once. Give the four shadow cascades
        // their own instance sets so a tall stand far beyond the last split
        // cannot enter each depth pass just by sharing a species batch.
        readonly List<Matrix4x4>[] casters=new List<Matrix4x4>[36];
        Vector2 castSweep;
        float inverseSweep;
        void ResetCasters(Vector3 sweep){
            castSweep=new Vector2(sweep.x,sweep.z);
            inverseSweep=1f/Mathf.Max(.0001f,castSweep.sqrMagnitude);
            for(int i=0;i<casters.Length;i++){
                if(casters[i]==null)casters[i]=new List<Matrix4x4>(32);
                else casters[i].Clear();
            }
        }
        void AddCaster(int id,Matrix4x4 pose,float dx,float dz,float range){
            // Distance from the camera to the swept crown segment. Allow
            // the 108 m shadow distance plus 20 m for the tree's width.
            if(range>128*128){
                float f=Mathf.Clamp01(-(dx*castSweep.x+dz*castSweep.y)*inverseSweep);
                float x=dx+f*castSweep.x,z=dz+f*castSweep.y;
                if(x*x+z*z>128*128)return;
            }
            // The same procedural skeleton carries a coarser branch mesh
            // beyond the inner three shadow cascades. Stagger the switch.
            float limit=50+Mathf.Repeat(pose.m03*.53f+pose.m23*1.3f,15);
            casters[id+(range>limit*limit?18:0)].Add(pose);
        }
        // With the ready-made trees only the few shrubs kept in the old look by the hand-built home still cast here.
        Shown18 castShown;
        void DrawTreeShadows(){
            if(!castShown)castShown=Shown18.New("Tree shadow casters",transform);
            for(int i=0;i<casters.Length;i++){
                foreach(var pose in casters[i]){
                    castShown.Put(models[i<18?highResWood+i:6+i-18],bark,pose,0,ShadowCastingMode.ShadowsOnly).receiveShadows=false;
                    castShown.Put(models[highResLeaves+i],foliage,pose,0,ShadowCastingMode.ShadowsOnly).receiveShadows=false;
                }
            }
        }
    }
}
