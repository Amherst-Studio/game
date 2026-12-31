using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Extend only the seated pool. Co-op sends the foot slot and car index unchanged.
        int Police28Bodies=>folk9Bodies+Street13OfficerCount;
        static GameObject Police28Prefab(int slot){
            var fitted=slot==0?Resources.Load<GameObject>("People20/VivianPatrol"):
                       slot==1?Resources.Load<GameObject>("People20/BoPatrol"):null;
            // The private wardrobe is optional and an older install has no arm controls.
            if(fitted&&fitted.GetComponentInChildren<PatrolRig>(true))return fitted;
            return Resources.Load<GameObject>("People20/Officer"+slot)
                ??throw new System.IO.FileNotFoundException($"Officer{slot} missing. Run Police28Build.Batch.");
        }

        void Street13Uniforms(){
            for(int i=0;i<street13Officers.Length;i++){
                var prefab=Police28Prefab(i);
                var rig=new CastRig(prefab,street13Root,i);
                bool fitted=prefab.name=="BoPatrol"||prefab.name=="VivianPatrol";
                if(fitted)rig.body.gameObject.AddComponent<PatrolCuffs>();
                street13Officers[i]=new Street13Officer{
                    rig=rig,rest=fitted?new ArmRest(rig,prefab.name=="BoPatrol"):null,
                    holstered=Police28Holstered(rig)
                };
            }
        }
        partial class Street13Officer { public Matrix4x4 holstered;public ArmRest rest; }     // the pistol in its holster, from the pelvis

        // Muzzle down and grip to the back, inside the modelled holster. That mesh hangs on the pelvis alone, so the
        // place is worked out once in the mesh's own rest pose and then goes with the bone, also in a ragdoll.
        static Matrix4x4 Police28Holstered(CastRig rig){
            var shell=rig.body.Find("Holster").GetComponent<SkinnedMeshRenderer>();
            var mesh=shell.sharedMesh;var rest=shell.transform.localToWorldMatrix;
            var up=rig.body.up;var forward=rig.body.forward;
            var at=rest.MultiplyPoint3x4(mesh.bounds.center)+up*.058f-forward*.04f;
            var pistol=Matrix4x4.TRS(at,Quaternion.LookRotation(-up,forward),Vector3.one);
            return mesh.bindposes[System.Array.IndexOf(shell.bones,rig.pelvis)]*rest.inverse*pistol;
        }

        int Police28Seat(int key,Seat23 seat){
            int car=key<=-100&&key>-100-Street13CopCount?-100-key:Drivers23Hash(key,1);
            return folk9Bodies+(car%Street13OfficerCount+(int)seat)%Street13OfficerCount;
        }
    }
}
