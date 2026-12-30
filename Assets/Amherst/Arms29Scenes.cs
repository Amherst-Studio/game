using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        Solid8World.CellShapes arms29BarnCell;
        partial void Arms29Walls(Solid8World w,Vector2Int key,Solid8World.CellShapes into){
            var p=Homecoming.Arms29Barn;
            if(WorldData.Cell(p)!=key)return;
            arms29BarnCell=into;
            var left=p+new Vector2(-4,-3);
            var right=p+new Vector2(4,-3);
            Solid8Wall(w,into,Solid8Source.Building,left,right,.1f,3,.23f);
            Solid8Wall(w,into,Solid8Source.Building,left,left+Vector2.up*6,.1f,3,.23f);
            Solid8Wall(w,into,Solid8Source.Building,right,right+Vector2.up*6,.1f,3,.23f);
        }

        // Solid8Gather returns before the hook for worker-built cells. Add the same
        // three walls once, after publication, never to a worker's unfinished list.
        internal void Arms29Published(Solid8World w,Vector2Int key){
            if(w!=null&&w.cells.TryGetValue(key,out var cell)&&cell.work!=null&&cell!=arms29BarnCell)
                Arms29Walls(w,key,cell);
        }
    }

    public sealed partial class Homecoming
    {
        sealed class Arms29Scene
        {
            public readonly Street20Props weapon=new(),lid=new();
            public Props32Place woodland,chest;
            public Props32Pair hinge;
            public bool farBox;
            public Vector2 at;
            public Vector3 top,boxTop;
            public Quaternion turn;
            public bool live,hinted,closed,shown,lidSet;
            public void Hide(){
                weapon.Finish();lid.Finish();woodland?.Hide();chest?.Hide();
                live=hinted=closed=shown=lidSet=false;
            }
            public void Dispose(){weapon.Dispose();lid.Dispose();woodland?.Dispose();chest?.Dispose();}
        }

        // Width of the art laid on its side, and grip to centre along local +Z.
        static readonly float[] arms29Width={0,0,.064f,.035f,.021f,.034f,.111f,0,.035f,.063f,.059f,.055f};
        static readonly float[] arms29Centre={0,0,.25f,.10f,.15f,.21f,.17f,0,.09f,.27f,.27f,.05f};

        static Matrix4x4 Idle133Table(Arms29Scene scene,int row){
            var at=scene.top+Vector3.up*(arms29Width[row]*.5f)-scene.turn*Vector3.right*arms29Centre[row];
            return Matrix4x4.TRS(at,scene.turn*Quaternion.LookRotation(Vector3.right,Vector3.forward),Vector3.one);
        }

        float Arms29Ground(Vector2 p)=>data.Height(p)+town.WalkLift(p);

        bool Arms29Build(Arms29Scene scene,Arms29Site s){
            var p=s.point;
            if(s.snap){
                if(SidewalkNear(p,out var walk)&&!town.Blocked(walk,.3f))p=walk;
                else if(town.Blocked(p,.3f))return false;
            }
            float floor=Arms29Ground(p);
            if(s.raft){
                if(!town.Swim21Surface(p,out floor)||floor-data.Height(p)<Swim21Float)return false;
            }else if(town.Swim21Surface(p,out var surface)&&surface>floor)return false;

            // Level surface on independently grounded feet. Sample all four corners,
            // including both axes on a cross-slope, before placing any props.
            // On the north ridge run the long edge along the contour.
            var turn=scene.turn=Quaternion.Euler(0,s.id=="G04"?-45:0,0);
            Vector2 Map(float x,float z){
                var v=turn*new Vector3(x,0,z);
                return p+new Vector2(v.x,-v.z);
            }
            float low=floor,high=floor;
            if(!s.raft)for(int k=0;k<4;k++){
                float h=Arms29Ground(Map((k&1)==0?-.65f:.65f,(k&2)==0?-.32f:.32f));
                low=Mathf.Min(low,h);high=Mathf.Max(high,h);
            }
            if(high-low>.38f)return false;
            float top=Mathf.Clamp(floor+.92f,high+.61f,low+1.03f);
            scene.at=p;scene.top=new Vector3(p.x,top,-p.y);
            if(s.slot>=0)scene.boxTop=new Vector3(s.box.x,Arms29Ground(s.box)+.48f,-s.box.y);
            Props32Build(scene,s,floor,low);
            scene.live=true;
            return true;
        }

        partial void Arms29PlacesLate(float dt){
            for(int j=0;j<arms29Nearby;j++){
                int i=arms29Near[j];
                ref readonly var s=ref arms29Sites[i];
                var scene=arms29Scenes[i];
                if(s.id=="G01")town.Arms29Published(solid8,WorldData.Cell(s.point));
                if(Valley.Headless)continue;
                if(s.slot>=0){
                    bool closed=arms29Until[Arms29.PlaceCount+s.slot]<=arms29Played;
                    Props32Box(scene,closed,(player-s.box).sqrMagnitude>900);
                }
                float d=(player-scene.at).sqrMagnitude;
                scene.woodland?.Show(props32Timber,d>900);
                bool show=d<=3600&&Arms29Available(i,Valley.Hour);
                if(show){
                    int row=s.row;
                    Arms29Put(scene.weapon,row,Idle133Table(scene,row),0,d>144);
                    float pulse=.75f+.45f*Mathf.Sin(Valley.Time*9);
                    scene.weapon.Put(knife20GlintMesh,knife20GlintMat,Matrix4x4.TRS(scene.top+Vector3.up*(arms29Width[row]+.015f),
                        Quaternion.Euler(Valley.Time*120,Valley.Time*180,0),Vector3.one*(.045f*pulse)),receive:false);
                }
                if(show||scene.shown)scene.weapon.Finish();
                scene.shown=show;
            }
        }

        partial void Arms29PlacesDispose(){
            for(int i=0;i<arms29Scenes.Length;i++){
                arms29Scenes[i]?.Dispose();arms29Scenes[i]=null;
            }
            arms29Nearby=0;arms29NextScan=0;
            Destroy(props32Glass);Destroy(props32Wick);
            props32Glass=props32Wick=props32Leaves=props32Timber=null;
            props32Meshes.Clear();props32Tried=false;
        }
    }
}
