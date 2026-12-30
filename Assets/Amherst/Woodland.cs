using UnityEngine;
using System.Collections.Generic;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        Vector2Int woodOrigin;
        int woodWidth,woodHeight;
        byte[] lowerReturns;
        // Where the roots of a square lie, for the leaves at the foot of its trees (GroundPaving.cs).
        readonly byte[] contactField=new byte[288*288];
        void StampMargins(Block block,Vector2 origin){
            var curbPixels=block.tile.walkField;
            if(curbPixels==null)return;
            // Filter after all plant placement to keep random choices stable.
            // The mask includes every adjoining cell's approach triangles.
            for(int i=block.grove.Count-1;i>=0;i--){
                if(block.grove[i].treeWell)continue;
                var m=block.grove[i].pose;
                int x=1+Mathf.FloorToInt((m.m03-origin.x)*2);
                int y=1+Mathf.FloorToInt((-m.m23-origin.y)*2);
                if((uint)x>=290||(uint)y>=290)continue;
                int k=4*(290*y+x);
                // The low bit also clears unsurveyed plants on narrow verges.
                // Individually checked roots still obey both paving channels.
                bool clearWild=!block.grove[i].yardRoot&&(curbPixels[k+1]&1)!=0;
                if(clearWild||curbPixels[k+2]>=65||curbPixels[k+3]>=65)
                    block.grove.RemoveAt(i);
            }
        }
        readonly System.Collections.Generic.Dictionary<Vector2Int,byte[]> shoulders=new System.Collections.Generic.Dictionary<Vector2Int,byte[]>();
        void LoadShoulders(){
            var file=Resources.Load<TextAsset>("Shoulders");
            using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(file.bytes))){
                while(r.BaseStream.Position<r.BaseStream.Length){
                    var cell=new Vector2Int(r.ReadInt16(),r.ReadInt16());
                    var field=r.ReadBytes(290*290*2);
                    if(field.Length!=290*290*2)throw new System.IO.InvalidDataException("Shoulder data truncated");
                    shoulders.Add(cell,field);
                }
            }
            Resources.UnloadAsset(file);
        }
        void LoadWoodland(){
            LoadShoulders();
            var data=Resources.Load<TextAsset>("LowReturns");
            using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes))){
                woodOrigin=new Vector2Int(r.ReadInt32(),r.ReadInt32());
                woodWidth=r.ReadInt32();woodHeight=r.ReadInt32();
                lowerReturns=r.ReadBytes(woodWidth*woodHeight);
                if(lowerReturns.Length!=woodWidth*woodHeight)throw new System.IO.InvalidDataException("Woodland survey truncated");
            }
            Resources.UnloadAsset(data);
        }
        // Native fallback houses have the same wall and porch datum.
        // The hedge sits in the soil even when a lot slopes away from it.
        void FoundationPlants(Block block,int house,Matrix4x4 pose){
            float pitch=Mathf.Sqrt(pose.m00*pose.m00+pose.m20*pose.m20);
            if(pitch<.49f||pitch>1.87f)return;
            // The new shrubs: this house's one kind along its front; some keep a clipped hedge.
            float pick=Valley.Hash01(pose.m03,pose.m23,1311);
            int kind=pick<.34f?Hedge13:pick<.64f?Hydrangea13:pick<.86f?Rhodo13:Evergreen13;
            for(int side=-1;side<=1;side+=2){
                int groups=house%3==0?2:3;
                for(int k=0;k<groups;k++){
                    var q=pose.MultiplyPoint3x4(new Vector3(side*(3.22f+k*1.36f),0,-6.64f));
                    var p=new Vector2(q.x,-q.z);
                    var c=block.tile.At(p);
                    if((c.a==2&&block.tile.garden==null)||c.g<110||c.g<=c.b||RiverOpening(p))continue;
                    var near=Data.Nearest(block.tile,p);
                    if(near.distance<near.width+1.38f)continue;
                    float t=Mathf.Repeat(q.x*4.3f+q.z*6.619f,1);
                    float spread=Mathf.Clamp(.174f*pitch+.047f*t,.125f,.266f);
                    var scale=new Vector3(spread,.087f+.062f*t,.154f+.023f*t);
                    // A hedge runs with the wall; the others turn as they like.
                    var turn=plants13&&kind==Hedge13?Quaternion.LookRotation(pose.GetColumn(2),Vector3.up)*Quaternion.Euler(0,k%2*180,0):Quaternion.Euler(0,360*t,0);
                    block.grove.Add(new Tree(6+(house+k/2)%3,Matrix4x4.TRS(Data.World(p,-.105f),turn,scale),shrub:kind));
                }
            }
        }
        // Each read job owns one tile. Survey data, heights and masks are
        // immutable. Keep the existing random seeds and insertion order.
        // The nine home blocks have authored tree and car footprints added
        // during attachment, so keep those on their original path.
        void PrepareStand(WorldData.Tile tile,Vector2 origin){
#if AMHERST_TESTS
            tile.scratch.cut.view137Count=0;
#endif
            var k=tile.cell;
            if(k.x>=3&&k.x<=5&&k.y>=-9&&k.y<=-7)return;
            int count=tile.houses.Count;
            foreach(var row in tile.instances){
                int id=(int)row[0];
                if(id>=44&&id<50)
                    tile.houses.Add(CarFootprint(row,id,new Vector2((float)row[1],(float)row[3]),(float)row[4]));
            }
            tile.scratch.planted=true;
            PlantStandTrees(tile,origin,tile.scratch.stand);
            WoodlandEdge(tile,origin,tile.scratch.understory);
            // Earlier authored placements must see the original footprints.
            tile.houses.RemoveRange(count,tile.houses.Count-count);
        }
        bool auditStand;
        int checkedTiles,checkedPlants;
        void CollectStand(Block block,Vector2 origin,bool edge){
            var tile=block.tile;
            if(!tile.scratch.planted){
                if(edge)WoodlandEdge(tile,origin,block.grove);
                else PlantStandTrees(tile,origin,block.grove);
                return;
            }
            var list=edge?tile.scratch.understory:tile.scratch.stand;
            if(auditStand){
                var expected=new List<Tree>();
                if(edge)WoodlandEdge(tile,origin,expected);
                else PlantStandTrees(tile,origin,expected);
                if(list.Count!=expected.Count)throw new System.InvalidOperationException("Plant count changed at "+tile.cell);
                for(int i=0;i<list.Count;i++){
                    if(list[i].species!=expected[i].species||list[i].model13!=expected[i].model13||!list[i].pose.Equals(expected[i].pose))
                        throw new System.InvalidOperationException("Plant moved at "+tile.cell+" #"+i);
                }
                checkedPlants+=list.Count;
                if(edge&&++checkedTiles%50==0)Debug.Log($"AMHERST placements checked {checkedTiles} tiles {checkedPlants} trees and shrubs");
            }
            block.grove.AddRange(list);
        }
        static bool Woods156Clearing(Vector2 p)=>(p-new Vector2(Shelter28Site.MapX,Shelter28Site.MapY)).sqrMagnitude<18*18;
        static float Woods156Width(float x,float z)=>.7f+.65f*Valley.Hash01(x,z,1561);
        static float Woods156Height(float x,float z)=>.7f+.65f*Valley.Hash01(x,z,1562);

        void PlantStandTrees(WorldData.Tile tile,Vector2 origin,List<Tree> items){
            var cell=tile.cell;
            // The lake's cells have their own list of trees; the old map's last row keeps its own beside it.
            bool lakeside=Data.lake27!=null&&Data.lake27.Strip(cell);
            if(lakeside){Lake27Stand(cell,items);if(cell.y< -59)return;}
            bool reservoir=tile.bank!=null&&tile.bank[0].y>0;
            var random=new System.Random(cell.x*319489+cell.y*9541);
            float R()=>(float)random.NextDouble();
            crowns.TryGetValue(cell,out var peaks);
            // One candidate per jittered patch. C-CAP describes crown cover, not
            // trunk locations. Keep roofs, roads, paths and open ground clear.
            for(int j=0;j<20;j++)for(int i=0;i<20;i++){
                var point=origin+new Vector2(i+.06f+R()*.88f,j+.06f+R()*.88f)*7.2f;
                int offset=(j*20+i)*3;
                float measured=peaks==null?0:peaks[offset+2]*.2f;
                if(measured>0)point=origin+new Vector2(peaks[offset]+.5f,peaks[offset+1]+.5f);
                if(reservoir&&Data.lakes.Distance(point)>-1.7f||lakeside&&point.y<Lake27Data.Settled)continue;
                Color32 c=tile.At(point);
                bool meadow=c.r==146&&c.g==155&&c.b==67;
                bool woods=c.a==9||c.a==10||c.a==13;
                bool scrub=c.a==12||c.a==14;
                bool park=c.r==141&&c.g==156&&c.b==69;
                if(!meadow&&!park)continue;
                if(!woods&&!scrub && !(c.a==255&&meadow&&R()<.47f))continue;
                if(point.x> -373&&point.x< -10&&point.y< -2810&&point.y> -3141
                   && Data.controls.WaterDepth(point)>-1.2f)continue;
                if((point.x> -57&&point.x< -27&&point.y> -1007&&point.y< -968)||
                    (point.x>652&&point.x<680&&point.y< -1015&&point.y> -1039)||
                    (point-new Vector2(362,696)).sqrMagnitude<90||
                    (point-new Vector2(174,1108)).sqrMagnitude<90||
                    (Mathf.Abs(point.x+177)<4.5f && point.y< -2840 && point.y> -2922)||
                    (point-new Vector2(14404,11534)).sqrMagnitude<1600||
                    (point-new Vector2(153,240)).sqrMagnitude<100)continue;
                // The former 9460 rectangle rejected this candidate before any
                // species draws. Preserve that gap by the new entry and keep
                // the remaining trees in their original positions.
                if(cell.x==3&&cell.y==11&&i==15&&j==2&&
                   (point-new Vector2(542.26062f,1602.06897f)).sqrMagnitude<.0001f)continue;
                bool occupied=false;
                foreach(var b in tile.houses)if(b.Contains(point,3)){occupied=true;break;}
                // Keep each affected grove's stream of random draws intact.
                // The west stair at 3531 and wall at 3528 occupy one former
                // trunk each. Consume its draws but suppress its entire pose.
                // 3515 deck 3828 covers candidate 78 and its offshoot. Preserve
                // the tree to its south, which clears the rail by 2.18 m.
                bool west3515=cell.x==0&&cell.y==-3&&i==18;
                bool train3515=west3515&&j==4&&(point-new Vector2(132.50545f,-400.695f)).sqrMagnitude<.0001f;
                if(train3515)occupied=false;
                // Keep the measured crown beyond rear stair 7761. The new
                // rail's broad planting exclusion reaches its clear root.
                bool east4623=cell.x==3&&cell.y==-10&&i==9;
                if(east4623&&j==14&&(point-new Vector2(502.5f,-1333.5f)).sqrMagnitude<.0001f)occupied=false;
                if(occupied){
                    // Strong Street pole 11677 occupies the old candidate.
                    // Consume its draws so downstream trees retain their poses.
                    bool formerRoot=cell.x==0&&cell.y==1&&i==1&&j==7&&(point-new Vector2(11.5f,196.5f)).sqrMagnitude<.0001f||
                        // No measured canopy by this stair. Suppress the old
                        // inferred pine and sapling but preserve later draws.
                        east4623&&j==13&&(point-new Vector2(501.84595f,-1341.10083f)).sqrMagnitude<.0001f||
                        west3515&&j==3&&(point-new Vector2(133.39632f,-404.66211f)).sqrMagnitude<.0001f||
                        cell.y==-4&&(
                        cell.x==0&&(point-new Vector2(117.146f,-472.087f)).sqrMagnitude<.01f||
                        cell.x==1&&i==0&&j==15&&(point-new Vector2(144.618f,-463.344f)).sqrMagnitude<.01f);
                    if(!formerRoot)continue;
                }
                bool pine=c.a==10 ? R()<.88f : c.a==255 ? R()<.23f : R()<.04f;
                float h=scrub?.14f+R()*.16f:.95f+R()*.72f;
                if(pine)h*=1.16f;
                float breadth=scrub?.36f:h*(.72f+R()*.39f);
                float angle=360*R();
                // Keep the mature tree west of 3531 in place. Orient its short
                // limbs over the south gable without moving the trunk or root.
                if(cell.x==0 && cell.y==-4 &&
                   (point-new Vector2(113.345f,-471.004f)).sqrMagnitude<.01f)angle+=160f;
                var spin=Quaternion.Euler(0,angle,0);
                int variety=pine?15+random.Next(3):random.Next(15);
                // Use the same road envelope as the driver. A crown above
                // pavement does not imply the trunk grows at the lane edge.
                var road=Data.Nearest(tile,point);
                float setback=road.distance-road.width;
                bool clear=!occupied && setback>1.6f && !PleasantSurvey(point) &&
                    (point-new Vector2(651,-1045)).sqrMagnitude>6.25f &&
                    // The inferred crown across the road from the beach
                    // placed a trunk directly in the arrival camera.
                    (point-new Vector2(-177,-2832)).sqrMagnitude>4f &&
                    (point-new Vector2(-183.8f,-2849)).sqrMagnitude>40f;
                if(setback<7&&!scrub)variety=9+variety%6;
                if(woods&&measured>0){
                    h=measured/Canopy.Heights[variety];
                    // Keep tall, closely competing stands narrow. Tall pines
                    // carry a smaller spread than open-grown deciduous trees.
                    breadth=Mathf.Clamp((.29f+.047f*measured)*(.86f+.14f*breadth),.57f,1.72f);
                }
                if(setback<7&&!scrub){
                    float rise=Data.Height(road.point)-Data.Height(point);
                    h=Mathf.Max(h,1.32f+Mathf.Max(0,rise)*.21f);
                    breadth=Mathf.Min(breadth,.72f+.085f*setback);
                }
                // Keep the root, total height and palette. Face the existing
                // trained mesh's short side towards the surveyed west wall.
                // The surveyed pine beside 7761 keeps its normal pose and
                // upper leader. Only use the stair-facing branch variant.
                int trim=east4623&&j==14&&variety==17?8:0;
                if(train3515){
                    int slot=variety%6;
                    h*=Canopy.Heights[variety]/trainedHeight[slot];
                    variety=varieties[slot];
                    trim=slot+1;
                    spin=Quaternion.Euler(0,.159379128f*Mathf.Rad2Deg,0);
                }
                var pose=Matrix4x4.TRS(Data.World(point,-.13f),spin,new Vector3(breadth,h,breadth));
                // Suppress only the generated plant, after its random draws.
                // Check its offshoot separately so other roots stay put.
                if(clear&&!Data.rural.TrackRoot(tile,point)&&!FittedLots(point)&&!InsideIsland(point)&&!NorthGround(point)&&!RiverOpening(point)){
                    // SolidWorld reads these same axes. Keep short brush and trained trees unchanged.
                    if(woods&&trim==0&&h>=.5f&&meadow&&!Woods156Clearing(point)&&
                        !Rally21.Near(point,2,out _)&&!WayBlocked(tile,point,1)&&!RuralGround.IsLoose(tile,point-origin,1)){
                        float width=breadth*Woods156Width(point.x,-point.y);
                        float height=h*Woods156Height(point.x,-point.y);
                        // Local roll keeps the forward axis level. Limit drift at head height to 8% of the stem radius.
                        float limit=Mathf.Min(1.7f,Canopy.Radius[variety]*width*2.29f);
                        float roll=Valley.Hash01(point.x,-point.y,1563);
                        float lean=(roll<.5f?-1:1)*limit*(.15f+.85f*Mathf.Abs(2*roll-1));
                        pose=Matrix4x4.TRS(pose.GetColumn(3),spin*Quaternion.Euler(0,0,lean),new Vector3(width,height,width));
                    }
                    var tree=new Tree(6+variety,pose,trim:trim);
                    // Conifers in unbuilt C-CAP evergreen stands share their
                    // distant crown's form. Never change seeds, trunk geometry,
                    // surveyed peaks, trained branches or planted street trees.
                    if(c.a==10&&meadow&&measured==0&&setback>=12&&trim==0&&tile.houses.Count==0&&
                       (tree.model13==7||tree.model13==8)){
                        int x=(int)(point.x+10368)/12,z=Mathf.FloorToInt((point.y+8496)/12f);
                        int form=WoodlandProfile(x,z,true);
                        tree=new Tree(tree,(byte)(form+1));
                    }
                    items.Add(tree);
                }
                if(woods&&R()<.39f){
                    var p=point+new Vector2(R()-.5f,R()-.5f)*4.6f;
                    var coverAtPlant=tile.At(p);
                    if((!reservoir||Data.lakes.Distance(p)<-.72f)&&coverAtPlant.r==146 && coverAtPlant.a==c.a && WorldData.Cell(p)==cell){
                        float spread=.19f+R()*.23f;
                        int sapling=6+random.Next(4);
                        var low=Matrix4x4.TRS(Data.World(p,-.2f),Quaternion.Euler(0,360*R(),0),
                            new Vector3(spread,spread*(.32f+.4f*R()),spread));
                        if(clear&&setback>4.2f&&!Data.rural.TrackRoot(tile,p)&&!PleasantSurvey(p)&&!FittedLots(p)&&!InsideIsland(p)&&!NorthGround(p)&&!RiverOpening(p)){
                            var local=Data.Nearest(tile,p);
                            if(local.distance-local.width>1.6f)items.Add(new Tree(sapling,low,shrub:Plants150Brush(p)));
                        }
                    }
                }
            }
        }
        // One roll keeps gold rare on both low brush and tall canes.
        static int Plants150Brush(Vector2 p)=>Valley.Hash01(p.x,p.y,1312)<.04f?Bare13:Evergreen13;
        void WoodlandEdge(WorldData.Tile tile,Vector2 origin,List<Tree> items){
            int i0=((int)origin.x-woodOrigin.x)/4,j0=((int)origin.y-woodOrigin.y)/4;
            if(i0<0||j0<0||i0+36>woodWidth||j0+36>woodHeight)return;
            var rng=new System.Random(7733+tile.cell.x*437+tile.cell.y*3989);
            float R()=>(float)rng.NextDouble();
            for(int j=0;j<36;j++)for(int i=0;i<36;i++){
                int hits=lowerReturns[(j0+j)*woodWidth+i0+i];
                if(hits<2||R()>Mathf.Min(.94f,.09f*hits))continue;
                var seed=origin+new Vector2((i+.5f)*4,(j+.5f)*4);
                float colony=Mathf.PerlinNoise(seed.x*.064f,seed.y*.064f);
                if(colony<.31f&&hits<9)continue;
                int count=(colony>.56f?4:2)+(hits>9?2:0);
                var road=Data.Nearest(tile,seed);
                // Protect the driver, the pedestrian path, trail junctions,
                // beach, existing bank plantings and authored signs.
                if(road.distance-road.width<.5f||road.distance-road.width>72)continue;
                // Share a center in pairs or threes. Check every root against the same exclusions.
                int start=items.Count;
                Vector2 anchor=default;
                int family=count==6?3:2;
                for(int k=0;k<count;k++){
                    var offset=new Vector2(R()-.5f,R()-.5f);
                    int member=k%family;
                    if(member==0)anchor=seed+offset*2.2f;
                    float angle=Valley.Hash01(anchor.x,anchor.y,147)*6.283185f+member*2.4f+offset.x;
                    var p=member==0?anchor:anchor+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(.68f+.26f*offset.y);
                    var c=tile.At(p);
                    if(c.r!=146||c.g!=155||(c.a!=9&&c.a!=10&&c.a!=13))continue;
                    if((Data.lakes.Nearby(tile.cell)&&Data.lakes.Distance(p)>-.65f)||RiverOpening(p)||(p.x<0&&p.y< -2736&&Data.controls.ShoreNode(3*Mathf.RoundToInt(p.x/3),3*Mathf.RoundToInt(p.y/3))> -14.2f)||
                       (p.x> -199&&p.x< -156&&p.y< -2841&&p.y> -2900))continue;
                    bool cane=k==0&&hits>4&&R()<.64f;
                    float scale=cane?.101f+.105f*R():.057f+.095f*R();
                    float spread=cane?scale*(1.37f+.77f*R()):scale*(1.18f+.68f*R());
                    if(road.distance-road.width<7){
                        var local=Data.Nearest(tile,p);
                        if(local.distance-local.width<.69f+spread*6)continue;
                    }
                    bool blocked=false;
                    foreach(var house in tile.houses)if(house.Contains(p,2.4f)){blocked=true;break;}
                    if(blocked)continue;
                    var root=Data.World(p,-.065f-.39f*scale);
                    float turn=R()*360;
                    var rot=Quaternion.Slerp(Quaternion.Euler(0,turn,0),Data.Orientation(p,turn*Mathf.Deg2Rad),cane?.32f:.83f);
                    int variant=24+(cane?3:0)+rng.Next(3);
                    var pose=Matrix4x4.TRS(root,rot,new Vector3(spread,scale,spread*(.68f+.42f*R())));
                    if(!Data.rural.TrackRoot(tile,p))
                        items.Add(new Tree(variant,pose,shrub:Plants150Brush(p)));
                }
                // Keep occasional outliers where a path split a group.
                if(items.Count==start+1&&Valley.Hash01(seed.x,seed.y,1475)<.68f)
                    items.RemoveAt(start);
            }
            // Home blocks get their authored footprints later. Leave their beds alone.
            if(tile.scratch.planted){
                if(tile.bank!=null&&tile.bank[0].y>0||Data.lake27!=null&&Data.lake27.Strip(tile.cell)||
                   origin.x>=-576&&origin.x<0&&origin.y>=-3312&&origin.y< -2736)return;
                Woods128Groups(tile,origin,items);
                View133Verge(tile,origin,items);
            }
        }
        static Vector2 Woods128Root(in Tree t)=>new Vector2(t.pose.m03,-t.pose.m23);
        // Keep the local slope, heading and planting depth at each root.
        static Tree Woods128Fit(in Tree root,in Tree shape){
            var size=shape.pose.lossyScale;
            var at=(Vector3)root.pose.GetColumn(3);
            at.y+=.39f*(root.pose.lossyScale.y-size.y);
            return new Tree(shape.species+6,Matrix4x4.TRS(at,root.pose.rotation,size),shrub:root.model13);
        }
        bool Woods128Room(WorldData.Tile tile,Vector2 origin,Vector2 p){
            var local=p-origin;
            // The neighboring tile's trunks aren't available to this read job.
            if(local.x<3||local.x>WorldData.Size-3||local.y<3||local.y>WorldData.Size-3||
               (p-new Vector2(Shelter28Site.MapX,Shelter28Site.MapY)).sqrMagnitude<18*18||
               FittedLots(p)||WayBlocked(tile,p,1.2f))return false;
            for(int i=0;i<4;i++){
                var q=p+(i<2?Vector2.right:Vector2.up)*(i%2==0?1.25f:-1.25f);
                if(Data.rural.TrackRoot(tile.cell,q)||RiverOpening(q))return false;
            }
            foreach(var t in tile.scratch.stand)
                if(t.brushRange==0&&(Woods128Root(t)-p).sqrMagnitude<9)return false;
            return true;
        }
        // Borrow two low shrubs from the back of the stand for a gap between surveyed roots.
        void View133Verge(WorldData.Tile tile,Vector2 origin,List<Tree> items){
            int back=items.Count,groups=0,remaining=32;
            System.Span<int> moved=stackalloc int[12];
            for(int i=0;i+1<items.Count&&groups<6&&remaining>0;i++){
                var a=items[i];
                if(a.model13!=Evergreen13||a.species<18||Moved(moved,i,groups))continue;
                var p=Woods128Root(a);
                var road=Data.Nearest(tile,p);
                float depth=road.distance-road.width;
                if(depth<3||depth>13)continue;
                for(int j=i+1;j<items.Count&&j<=i+6;j++){
                    var b=items[j];
                    if(b.model13!=Evergreen13||b.species<18||Moved(moved,j,groups))continue;
                    var q=Woods128Root(b);
                    float span=(p-q).sqrMagnitude;
                    if(span<8||span>26)continue;
                    if(--remaining<0)return;
                    var mid=(p+q)*.5f+(road.point-p).normalized*.62f;
                    var off=(p-q)*.095f;
                    if(!Fits(mid+off)||!Fits(mid-off))continue;
                    int first=Donor(j),second=Donor(j);
                    if(second<0)return;
                    moved[groups*2]=first;
                    moved[groups*2+1]=second;
                    Plant(first,mid+off,.68f);
                    Plant(second,mid-off,.46f);
#if AMHERST_TESTS
                    var cut=tile.scratch.cut;
                    cut.view137Roots[groups*2]=mid+off;
                    cut.view137Roots[groups*2+1]=mid-off;
                    cut.view137Count=groups+1;
#endif
                    groups++;
                    i=j;
                    break;
                }
            }
            static bool Moved(System.Span<int> moved,int index,int count){
                for(int k=0;k<count*2;k++)if(moved[k]==index)return true;
                return false;
            }
            bool Fits(Vector2 p){
                if(WorldData.Cell(p)!=tile.cell)return false;
                var c=tile.At(p);
                if(c.r!=146||c.g!=155||c.a is not (9 or 10 or 13)||Data.rural.TrackRoot(tile,p))return false;
                foreach(var house in tile.houses)if(house.Contains(p,2.4f))return false;
                var road=Data.Nearest(tile,p);
                if(road.distance-road.width<1.6f||Data.lakes.Nearby(tile.cell)&&Data.lakes.Distance(p)>-.65f)return false;
                return Woods128Room(tile,origin,p);
            }
            // Survey order follows map rows. Deep roots can precede the road.
            int Donor(int neighbor){
                while(--back>=0){
                    if(back==neighbor)continue;
                    var t=items[back];
                    if(t.species<18||t.species>=21||t.model13!=Evergreen13)continue;
                    var road=Data.Nearest(tile,Woods128Root(t));
                    if(road.distance-road.width>23)return back;
                }
                return -1;
            }
            void Plant(int index,Vector2 p,float scale){
                var t=items[index];
                var size=t.pose.lossyScale*scale;
                var at=Data.World(p,-.065f-.39f*size.y);
                var pose=Matrix4x4.TRS(at,Data.Orientation(p,Valley.Hash01(p.x,p.y,133)*6.283185f),size);
                items[index]=new Tree(new Tree(t.species+6,pose),t.model13);
            }
        }
        void Woods128Groups(WorldData.Tile tile,Vector2 origin,List<Tree> items){
            int donor=items.Count;
            for(int i=0;i+1<items.Count;i++){
                var a=items[i];
                if(a.model13!=Evergreen13||a.species>=21)continue;
                var p=Woods128Root(a);
                // Leave gaps wider than a single survey patch, even across tile seams.
                if(Valley.Hash01(Mathf.FloorToInt(p.x/12),Mathf.FloorToInt(p.y/12))<.31f)continue;
                var road=Data.Nearest(tile,p);
                float depth=road.distance-road.width;
                if(depth<4||depth>18)continue;
                // A thin patch may have a bare twig between its two leafy plants.
                int tall=-1,end=i;
                for(int j=i+1;j<=i+3&&j<items.Count;j++){
                    var b=items[j];
                    if(b.model13!=Evergreen13||b.species>=21)continue;
                    var q=Woods128Root(b);
                    float span=(p-q).sqrMagnitude;
                    if(span<1||span>9)continue;
                    var other=Data.Nearest(tile,q);
                    float next=other.distance-other.width;
                    if(next<4||next>18||(other.point-road.point).sqrMagnitude<1)continue;
                    if((next>depth?a:b).pose.m11<.09f)continue;
                    tall=next>depth?j:i;
                    end=j;
                    break;
                }
                if(tall<0||!Woods128Room(tile,origin,Woods128Root(items[tall])))continue;
                // Walk the back of the stand just once. No new random draws.
                while(true){
                    if(--donor<0)return;
                    var cane=items[donor];
                    if(cane.species<21||cane.model13!=Evergreen13||cane.pose.m11<.145f)continue;
                    var back=Data.Nearest(tile,Woods128Root(cane));
                    if(back.distance-back.width<23)continue;
                    var shortPlant=items[tall];
                    items[tall]=Woods128Fit(shortPlant,cane);
                    items[donor]=Woods128Fit(cane,shortPlant);
                    break;
                }
                i=end;
            }
        }
        void StampRoots(Block b,Vector2 origin){
            StampMargins(b,origin);
            RootField43(b,origin);
        }
        void RootField43(Block b,Vector2 origin){
            System.Array.Clear(contactField,0,contactField.Length);
            foreach(var tree in b.grove){
                var m=tree.pose;
                bool low=tree.brushRange>0;
                float size=Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20);
                float x=2*(m.m03-origin.x)-.5f,y=2*(-m.m23-origin.y)-.5f;
                float radius=low?Mathf.Min(5,1.55f+size*7):Mathf.Min(9,2.35f+size*3.75f);
                float gain=(low?153:245)*Mathf.Clamp01(Mathf.Min(Mathf.Min(x,y),Mathf.Min(287-x,287-y))/radius+.08f);
                float factor=1/(radius*radius);
                int x0=Mathf.Max(0,(int)(x-radius)),x1=Mathf.Min(287,(int)(x+radius));
                for(int j=Mathf.Max(0,(int)(y-radius));j<=Mathf.Min(287,(int)(y+radius));j++){
                    float baseValue=1-(j-y)*(j-y)*factor;
                    for(int i=x0;i<=x1;i++){
                        float t=baseValue-(i-x)*(i-x)*factor;
                        if(t<=0)continue;
                        int id=j*288+i;
                        float value=gain*t*t*t;
                        if(value>contactField[id])contactField[id]=(byte)value;
                    }
                }
            }
        }
    }
}
