using System.Collections.Generic;
using UnityEngine;

// The houses that do not come from the records, and the shop blocks, near the player: normal MeshRenderers, so that
// Unity's bounced light sees them (Unity draws equal ones together by itself). Farther out Rooflines draws light shells.
namespace Amherst {
    public sealed partial class Neighborhood {
        const int StandRing=2,StandBudget=6;
        readonly List<Vector2Int> standing=new List<Vector2Int>();
        readonly Dictionary<int,Material[]> standCoats=new Dictionary<int,Material[]>();
        readonly int[][] shopSlots=new int[4][];
        Material[] StandCoat(int id){
            if(standCoats.TryGetValue(id,out var mats))return mats;
            mats=new Material[models[id].subMeshCount];
            for(int k=0;k<mats.Length;k++)mats[k]=id>=40&&id<=43?fronts[shopSlots[id-40][k]]:k==0?walls:k==1?siding:sashGlass;
            return standCoats[id]=mats;
        }
        GameObject StandHouse(Transform parent,int id,Matrix4x4 pose){
            var go=Make(parent,"House "+id,models[id],walls);
            go.GetComponent<MeshRenderer>().sharedMaterials=StandCoat(id);
            go.transform.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);
            go.transform.localScale=pose.lossyScale;
            return go;
        }
        // Large models listed with the block itself: they live and go with it.
        static bool StandsInBlock(int id)=>id>=38&&id<44;
        void StandBlock(Block block){
            foreach(var batch in block.elements)
                if(StandsInBlock(batch.Key))foreach(var pose in batch.Value)StandHouse(block.root.transform,batch.Key,pose);
        }
        bool waitingHomes72;
        void StandHomes(Vector3 eye){
            waitingHomes72=false;
            var home=WorldData.Cell(new Vector2(eye.x,-eye.z));
            for(int k=standing.Count-1;k>=0;k--){
                var d=standing[k]-home;
                if(Mathf.Abs(d.x)<=StandRing+1&&Mathf.Abs(d.y)<=StandRing+1)continue;
                var gone=streetHomes[standing[k]];
                foreach(var go in gone.near)if(go)Destroy(go);
                gone.near=null;standing.RemoveAt(k);
            }
            int made=0;
            for(int j=-StandRing;j<=StandRing;j++)for(int i=-StandRing;i<=StandRing;i++){
                var key=home+new Vector2Int(i,j);
                if(!streetHomes.TryGetValue(key,out var group))continue;
                if(group.near==null){group.near=new GameObject[group.sites.Count];standing.Add(key);}
                for(int n=0;n<group.near.Length;n++){
                    var site=group.sites[n];var go=group.near[n];
                    // popin21: held further out on the better presets, and 10 % further before it leaves again.
                    float held=gfx15Near*gfx15Near*(go&&go.activeSelf?1.21f:1);
                    bool want=((Vector3)site.matrix.GetColumn(3)-eye).sqrMagnitude<site.radius2*held&&!(site.custom&&cherry.activeSelf);
                    if(go){if(go.activeSelf!=want)go.SetActive(want);}
                    // Until its turn comes a house is drawn the old way (GatherHomes).
                    else if(want&&made<StandBudget){group.near[n]=StandHouse(transform,HomeModel(site.slot),site.matrix);made++;}
                    else if(want)waitingHomes72=true;
                }
            }
        }
    }
}
