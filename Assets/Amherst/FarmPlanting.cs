using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Paired farm, #135. The three foundation centres come from the street
        // export. The porch screen, evergreen and low patch are photo estimates.
        // Keep existing crowns and trunks. Use the normal streamed grove for LOD.
        void FarmPlanting135(Block block){
            if(!plants13||oldBush18==null)return;
            var tile=block.tile;
            var origin=WorldData.Origin(tile.cell);

            void Plant(float east,float south,float yaw,int model,float height,float width){
                var p=new Vector2(east,south);
                if(WorldData.Cell(p)!=tile.cell)return;
                float radius=width*.5f;
                var road=Data.Nearest(tile,p);
                if(road.distance<road.width+radius+.4f||FabricOccupies(tile.cell,p,radius))return;
                foreach(var f in tile.houses)if(f.Contains(p,radius,true))return;
                for(int i=0;i<=8;i++){
                    float a=i*Mathf.PI*.25f;
                    var q=p-origin;
                    if(i!=8)q+=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                    if(Groundwork.Paved(tile.ground,q,.1f))return;
                    int u=1+Mathf.FloorToInt(q.x*2),v=1+Mathf.FloorToInt(q.y*2);
                    if((uint)u>=Aprons.Side||(uint)v>=Aprons.Side)return;
                    int k=4*(v*Aprons.Side+u);
                    if(tile.aprons!=null&&tile.aprons[k]>=60)return;
                    if(tile.walkField!=null&&(tile.walkField[k+2]>=65||tile.walkField[k+3]>=65))return;
                }
                var walks=block.walks;
                if(walks!=null)for(int i=0;i+2<walks.Count;i+=3)
                    if(WalkNear(walks,i,p,radius+.4f))return;
                foreach(var tree in block.grove){
                    var d=p-new Vector2(tree.pose.m03,-tree.pose.m23);
                    float gap=radius+(tree.brushRange>0?.35f:.6f);
                    if(d.sqrMagnitude<gap*gap)return;
                }
                // Use the native frond for low cover. The hedge has a fixed
                // section size in Trees18, so its width here reserves clearance.
                var size=oldBush18[3];
                if(size.x<=0||size.y<=0)return;
                float scale=width/size.y;
                var pose=Matrix4x4.TRS(Data.World(p,model==0?-.025f:-.08f),
                    Quaternion.Euler(0,yaw,0),new Vector3(scale,height/size.x,scale));
                var plant=new Tree(24,pose,shrub:model);
                block.grove.Add(model==0?new Tree(plant,(byte)0):plant);
            }

            Plant(-538.31f,3035.85f,273.4f,Rhodo13,1.31f,1.09f);
            Plant(-536.23f,3035.52f,219.3f,Rhodo13,1.42f,1.12f);
            Plant(-547.54f,3037.31f,77.8f,Rhodo13,1.23f,1.06f);
            Plant(-529.65f,3036.11f,81,Hedge13,1.21f,1.91f);
            Plant(-529.38f,3037.85f,261,Hedge13,1.04f,1.64f);
            Plant(-531.60f,3034.02f,34,Evergreen13,1.16f,1.63f);
            Plant(-534.23f,3034.10f,351,0,.16f,1.07f);
        }
    }
}
