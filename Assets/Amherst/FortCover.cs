using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // The reader owns the uncut survey and the road index. Sample each corner once.
        void Flight275PrepareBed(WorldData.Tile tile,ReadBuffers packet,Flight275River river){
            var cells=new List<Vector2Int>();
            const int side=WorldData.Size/3;
            var start=tile.cell*side;
            var groups=new List<Matrix4x4>[BankShapes];
            System.Span<bool> row=stackalloc bool[side+1];
            for(int j=0;j<=side;j++){
                bool left=false,previous=false;
                for(int i=0;i<=side;i++){
                    var v=packet.terrain[j*(side+1)+i];
                    bool low=RiverAtlasLevel(new Vector2(v.x,-v.z),out float h)&&v.y<h;
                    // Match the four corners of the shelf, in the same order as the terrain faces.
                    if(j>0&&i>0&&(previous||row[i]||left||low))
                        cells.Add(start+new Vector2Int(i-1,j-1));
                    previous=j>0?row[i]:false;
                    row[i]=left=low;
                }
            }
            if(cells.Count==0)return;
            // Keep one tangent rebuild small even where the whole tile is submerged.
            const int strip=384;
            river.beds=new List<Flight275Bed>((cells.Count+strip-1)/strip);
            for(int i=0;i<cells.Count;i+=strip){
                var bed=Flight275BuildBed(cells,i,Mathf.Min(cells.Count,i+strip),true);
                if(bed!=null)river.beds.Add(bed);
            }
            foreach(var key in cells)Steps268Scatter(tile,key,true,groups);
            river.shingle=Flight275Pack(groups);
            Flight275Stones(river.shingle,ref river.stones);
        }
        void Steps268Scatter(WorldData.Tile tile,Vector2Int key,bool atlas,List<Matrix4x4>[] groups){
            var start=(Vector2)key*3;
            float cluster=Mathf.PerlinNoise(start.x*.091f,start.y*.091f);
            if(cluster<.29f)return;
            var rng=new System.Random(unchecked(key.x*73856093^key.y*19349663));
            float R()=>(float)rng.NextDouble();
            for(int k=0;k<(cluster>.5f?21:10);k++){
                var p=start+new Vector2(R(),R())*3;
                float level,bed;
                if(atlas){
                    if(!RiverAtlasLevel(p,out level))continue;
                    bed=Data.Height(p);
                }else if(!FortSample(p,out level,out bed))continue;
                if(bed-level>.47f||level-bed>.51f)continue;
                float ground=atlas?bed:Data.Height(p);
                if(Mathf.Abs(ground-bed)>.06f||Data.Nearest(tile,p).distance<7)continue;
                float w=.065f+.54f*R()*R()*(k==0?2f:1);
                float h=w*(.5f+.39f*R());
                var turn=Quaternion.Euler(R()*26-13,R()*360,R()*22-11);
                var pose=Matrix4x4.TRS(new Vector3(p.x,ground-h*.085f,-p.y),turn,new Vector3(w,h,w*(.63f+.5f*R())));
                (groups[rng.Next(BankShapes)]??=new List<Matrix4x4>()).Add(pose);
            }
        }
        static List<(int,Matrix4x4[])> Flight275Pack(List<Matrix4x4>[] groups){
            List<(int,Matrix4x4[])> result=null;
            for(int i=0;i<groups.Length;i++)
                if(groups[i]!=null)(result??=new List<(int,Matrix4x4[])>()).Add((i,groups[i].ToArray()));
            return result;
        }
        void FortGravel(Block block,List<Vector2Int> cells){
            var groups=new List<Matrix4x4>[stones.Length];
            foreach(var key in cells)Steps268Scatter(block.tile,key,false,groups);
            WaterOutcrops(block,groups);
            var shingle=Flight275Pack(groups);
            Flight275Stones(shingle,ref block.waterStones);
            Flight275StandGravel(block,shingle);
        }
        void Flight275StandGravel(Block block,List<(int shape,Matrix4x4[] poses)> shingle){
            if(shingle==null)return;
            var prior=block.shingle;
            block.shingle=shingle;
            BedStones18(block,WorldData.Origin(block.tile.cell));
            block.shingle=prior;
        }

        void FortCover(Block block, Vector2 centre, Vector2 along, float half, float level, int seed)
        {
            if(Valley.Headless)return;
            var cell=block.tile.cell;
            var random=new System.Random(seed);
            float R()=>(float)random.NextDouble();

            // Long runs of shade change banks, with occasional open views through both.
            float bend=Mathf.Sin(centre.x*.091f+centre.y*.064f)+.55f*Mathf.Sin(centre.y*.157f);
            int dense=bend+R()-.5f>0 ? 1 : -1;
            bool clearing=Mathf.Sin(centre.x*.115f+centre.y*.079f)+.42f*R()>1.08f;
            for(int bank=-1;bank<=1;bank+=2){
                var outwards=new Vector2(along.y,-along.x)*bank;
                float drift=1.6f*R()-.8f;
                bool shade=bank==dense&&!clearing;
                bool canopy=R()<(shade ? .94f : clearing ? .21f : .48f);
                int count=shade ? 5+random.Next(3) : 2+random.Next(3);
                int patch=24+random.Next(3);

                // Draw the whole candidate before any cell-dependent rejection.
                for(int i=canopy ? -1 : 0;i<count;i++){
                    bool tree=i<0;
                    bool fringe=!tree&&i%2==0;
                    float t=drift+(tree ? R()-.5f : (i-(count-1)*.5f)*.83f+.45f*(R()-.5f));
                    float back=tree ? 1.1f+2.7f*R() : fringe ? .07f+.48f*R() : .82f+1.08f*R();
                    float h=tree ? .83f+.65f*R() : fringe ? .16f+.13f*R() : .23f+.23f*R();
                    float spread=h*(tree ? 1.02f+.27f*R() : 1.65f+.55f*R());
                    int id=tree ? 6+random.Next(9) : R()<.68f ? patch : 24+random.Next(3);
                    var turn=Quaternion.Euler(0,360*R(),0);
                    if(tree){
                        // Positive tilt about up x inward reaches across the water.
                        var axis=new Vector3(outwards.y,0,outwards.x);
                        turn=Quaternion.AngleAxis(9+15*R(),axis)*turn;
                    }

                    var q=centre+along*t+outwards*(half+back);
                    float sink=tree ? .17f : fringe ? .05f : .09f;
                    // Follow shallow shelves a little uphill. Never move a rejected
                    // root across a tile seam based on which tile is loading.
                    for(int step=0;step<5&&Data.Height(q)<level+sink+.04f;step++)
                        q+=outwards*.48f;
                    if(WorldData.Cell(q)!=cell)continue;
                    var root=Data.World(q,-sink);
                    float water=level;
                    if(RiverAtlasLevel(q,out float local))water=Mathf.Max(water,local);
                    if(root.y<water+.04f)continue;
                    float margin=tree ? 3.5f : 1.5f;
                    if(FortLocal(q,out _,out float width)&&width<margin+2.2f)continue;
                    if(Data.Nearest(block.tile,q).distance<8.5f+(tree ? 4f : 0f)||
                       FabricOccupies(cell,q,margin)||RiverRailHit(q,margin))continue;

                    var scale=new Vector3(spread,h,spread*(tree ? .97f : .82f));
                    var pose=Matrix4x4.TRS(root,turn,scale);
                    if(tree)block.grove.Add(new Tree(id,pose));
                    else block.grove.Add(new Tree(id,pose,shrub: id==24 ? Evergreen13 : Rhodo13));
                }
            }
        }
    }
}
