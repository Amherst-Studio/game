using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Positions and rotations come from the original mission root, including
        // the pickup's bed transform. Only the visible mesh changes with distance.
        sealed class Props32Things {
            public MeshFilter filter;
            public Mesh near,far;
            public void Show(float squared){
                if(!filter)return;
                var mesh=squared<22*22?near:far;
                if(filter.sharedMesh!=mesh)filter.sharedMesh=mesh;
            }
        }
        bool props32PumpkinMissing;
        void Props32Pumpkin(Missions13Body body){
            if(Valley.Headless||props32PumpkinMissing)return;
            var item=new Props32Things();
            foreach(var mesh in Resources.LoadAll<Mesh>("Props32People/GiantPumpkin")){
                if(mesh.name=="GiantPumpkin_LOD0")item.near=mesh;
                if(mesh.name=="GiantPumpkin_LOD1")item.far=mesh;
            }
            var surface=Resources.Load<Material>("Props32People/Things");
            if(!surface||!item.near||!item.far){
                props32PumpkinMissing=true;
                Debug.LogError("Props32People needs both GiantPumpkin meshes and Things material");
                return;
            }
            body.thing=item;
            item.filter=body.root.AddComponent<MeshFilter>();
            item.filter.sharedMesh=item.near;
            body.root.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=surface;
        }
    }
}