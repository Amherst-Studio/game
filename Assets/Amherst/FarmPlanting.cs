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

            void Plant(float east,float south,float yaw,int model,float height,float width,float depth=0){
                var p=new Vector2(east,south);
                if(WorldData.Cell(p)!=tile.cell)return;
                float radius=.5f*Mathf.Sqrt(width*width+depth*depth);
                var road=Data.Nearest(tile,p);
                if(road.distance<road.width+radius+.4f||FabricOccupies(tile.cell,p,radius))return;
                foreach(var f in tile.houses)if(f.Contains(p,radius,true))return;
                // Sample inside the crown too. A narrow drive edge can pass
                // between perimeter samples. Follow the long axis of each screen.
                float angle=yaw*Mathf.Deg2Rad;
                var along=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var acrossBed=new Vector2(-along.y,along.x);
                int nx=Mathf.CeilToInt(width*2),nz=depth>0?Mathf.CeilToInt(depth*2):nx;
                for(int x=-nx;x<=nx;x++)for(int z=-nz;z<=nz;z++){
                    float u01=(float)x/nx,v01=(float)z/nz;
                    if(depth==0&&u01*u01+v01*v01>1)continue;
                    var q=p-origin+along*(u01*width*.5f)+acrossBed*(v01*(depth>0?depth:width)*.5f);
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
                // Fit the screen to the actual local crown. A standard clipped
                // hedge section is shorter and would leave daylight between plants.
                float sink=model==0?.025f:.08f;
                Vector3 scale;
                if(model==0){
                    var size=oldBush18[3];
                    if(size.x<=0||size.y<=0)return;
                    scale=new Vector3(width/size.y,height/size.x,width/size.y);
                }else{
                    var kind=kinds18[model-Hedge13+Shrubs18];
                    var span=kind.crownSpan;
                    if(span.x<=0||span.y<=0||kind.height<=0)return;
                    float across=width/kind.width;
                    scale=new Vector3(depth>0?width/span.x:across,(height+sink)/kind.height,
                        depth>0?depth/span.y:across);
                }
                var pose=Matrix4x4.TRS(Data.World(p,-sink),Quaternion.Euler(0,yaw,0),scale);
                var plant=new Tree(24,pose,yardRoot:true,shrub:model);
                block.grove.Add(model==0?new Tree(plant,(byte)0):plant);
            }

            Plant(-538.31f,3035.85f,273.4f,Rhodo13,1.31f,1.09f);
            Plant(-536.23f,3035.52f,219.3f,Rhodo13,1.42f,1.12f);
            Plant(-547.54f,3037.31f,77.8f,Rhodo13,1.23f,1.06f);
            Plant(-529.65f,3036.11f,81,Hedge13,1.21f,1.91f,.71f);
            Plant(-529.40f,3037.73f,261,Hedge13,1.04f,1.64f,.61f);
            Plant(-531.60f,3034.02f,34,Evergreen13,1.16f,1.63f);
            Plant(-534.23f,3034.10f,351,0,.16f,1.07f);
        }
    }
}
