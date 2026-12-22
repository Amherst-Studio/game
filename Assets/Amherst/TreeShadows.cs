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
        void DrawTreeShadows(){
            var wood=new RenderParams(bark){shadowCastingMode=ShadowCastingMode.ShadowsOnly,receiveShadows=false};
            var leaves=new RenderParams(foliage){shadowCastingMode=ShadowCastingMode.ShadowsOnly,receiveShadows=false};
            for(int i=0;i<casters.Length;i++){
                var trees=casters[i];
                for(int j=0;j<trees.Count;j+=buffer.Length){
                    int count=Mathf.Min(buffer.Length,trees.Count-j);
                    trees.CopyTo(j,buffer,0,count);
                    Graphics.RenderMeshInstanced(wood,models[i<18?highResWood+i:6+i-18],0,buffer,count);
                    Graphics.RenderMeshInstanced(leaves,models[highResLeaves+i],0,buffer,count);
                }
            }
        }
    }
}
