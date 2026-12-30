using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The lake in the world: water, trees, moored boats and the docks one bumps into. Ground, roads, houses and small
// things come through the town's own streamer from Lake27Data and Lake27Fabric.
namespace Amherst
{
    public sealed partial class Neighborhood
    {
        const float Lake27Near=1100,Lake27Sight=5200;       // metres from the middle of the shore: boats and docks, open water
        static readonly Vector2 lake27Middle=new Vector2(7000,-12500);
        readonly List<GameObject> lake27Water=new List<GameObject>();
        GameObject lake27Things;
        Lake27Model lake27Moored,lake27Floating;
        int lake27Set;
        internal Lake27Model lakeBoat36;
        Texture2D lakeColor36,lakeNormal36;

        // Keep the shared art through cuts. Only the instances follow the streaming radius.
        internal System.Collections.IEnumerator LakeWarm36(){
            EnsureWaterFoam();              // 2.5 ms on the first water otherwise
            yield return null;
            if(Data.lake27==null)yield break;
            lakeColor36=Lake27Model.Picture("boat_color",false);
            yield return null;
            lakeNormal36=Lake27Model.Picture("boat_normal",true);
            if(!lakeColor36||!lakeNormal36)yield break;
            yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            lake27Moored=Lake27Model.Load("moored",lakeColor36,lakeNormal36);
            if(Valley.Testing)Debug.Log($"AMHERST lake36 moored read+mesh={(Time.realtimeSinceStartupAsDouble-start)*1000:F2}ms");
            yield return null;
            lake27Floating=Lake27Model.Load("dock",lakeColor36,lakeNormal36);
            yield return null;
            lakeBoat36=Lake27Model.Load("boat",lakeColor36,lakeNormal36);
            yield return null;
        }

        // ---------------------------------------------------------------- what is solid
        // North of the old map there is only the land of the lake.
        bool Lake27Out(Vector2 p,float margin)=>p.y< -8390&&(Data.lake27==null||Data.lake27.Rim(p)<margin+2);
        // Water too deep to wade or to drive through, away from the docks. A swimmer passes.
        bool Lake27Deep(Vector2 p)=>p.y<Lake27Data.Seam&&!swim21Pass&&Data.lake27!=null&&Data.lake27.Water(p,out float level)&&
            Data.Height(p)<level-.45f&&Data.lake27.DockAt(p,0)==null;

        // ---------------------------------------------------------------- trees and shrubs, on the loader's threads
        void Lake27Stand(Vector2Int cell,List<Tree> items){
            var lake=Data.lake27;
            foreach(var t in lake.Trees(cell)){
                float a=Valley.Hash01(t.at.x,t.at.y,2711);
                // The record's kinds: maples, oak, birch, elm, then pine and hemlock.
                int variety=t.model>=6?15+t.seed%3:t.seed%15;
                float high=t.height/Canopy.Heights[variety];
                float wide=Mathf.Clamp((.29f+.047f*t.height)*(.8f+.3f*a),.3f,1.72f);
                var pose=Matrix4x4.TRS(Data.World(t.at,-.13f),Quaternion.Euler(0,t.turn,0),new Vector3(wide,high,wide));
                var tree=new Tree(6+variety,pose);
                items.Add(tree.brushRange==0&&tree.model13!=0?new Tree(in tree,(byte)(t.model+1)):tree);
            }
            var bushes=lake.Shrubs(cell);
            if(bushes!=null)foreach(var s in bushes){
                int kind=s.kind switch{1=>Rhodo13,2=>Burning13,3=>Bare13,4=>Hydrangea13,5=>Hedge13,_=>Evergreen13};
                var size=new Vector3(s.height*.17f,s.height*.11f,s.height*.17f);
                items.Add(new Tree(6+(int)(Valley.Hash01(s.at.x,s.at.y,2712)*2.99f),
                    Matrix4x4.TRS(Data.World(s.at,.1f),Quaternion.Euler(0,s.turn,0),size),shrub:kind));
            }
        }

        // ---------------------------------------------------------------- water
        void Lake27Surfaces(){
            var lake=Data.lake27;
            if(lake==null)return;
            foreach(var sheet in lake.sheets){
                var points=new Vector3[sheet.points.Length];
                for(int i=0;i<points.Length;i++)points[i]=new Vector3(sheet.points[i].x,sheet.level,-sheet.points[i].y);
                Lake27Sheet("Lake · open water",points,sheet.index);
            }
            foreach(var stream in lake.streams){
                int n=stream.line.Length;var points=new Vector3[n*2];var order=new int[(n-1)*6];
                for(int i=0;i<n;i++){
                    Vector3 p=stream.line[i],d=stream.line[Mathf.Min(n-1,i+1)]-stream.line[Mathf.Max(0,i-1)];
                    // Right of the way, on the map: x east, y south.
                    var side=new Vector2(-d.y,d.x).normalized*stream.width*.5f;
                    points[2*i]=new Vector3(p.x-side.x,p.z+.03f,-(p.y-side.y));points[2*i+1]=new Vector3(p.x+side.x,p.z+.03f,-(p.y+side.y));
                    if(i==0)continue;
                    int k=(i-1)*6,a=2*i-2;
                    order[k]=a;order[k+1]=a+2;order[k+2]=a+1;order[k+3]=a+1;order[k+4]=a+2;order[k+5]=a+3;
                }
                Lake27Sheet("Lake · brook",points,order);
            }
            {
                // The lip of the dam and the metre of falling water below it.
                var fall=lake.spill;var way=WorldData.Direction(fall.down)*1.1f;
                Vector3 At(Vector2 p,float h)=>new Vector3(p.x,h,-p.y);
                var points=new[]{At(fall.a,fall.top),At(fall.b,fall.top),At(fall.a+way,fall.foot),At(fall.b+way,fall.foot)};
                var normal=Vector3.Cross(points[1]-points[0],points[2]-points[0]);
                Lake27Sheet("Lake · spill",points,normal.y>0?new[]{0,1,2,2,1,3}:new[]{0,2,1,1,2,3});
            }
        }
        void Lake27Sheet(string title,Vector3[] points,int[] order){
            var wet=new Mesh{name=title,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=points,triangles=order};
            WaterFrame(wet,points);wet.RecalculateBounds();wet.UploadMeshData(false);
            var face=Make(transform,title,wet,lake);face.GetComponent<MeshRenderer>().Unbounced();
            face.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            WaterRegister(face,Vector2.zero);
            face.SetActive(false);
            openWater.Add(wet);lake27Water.Add(face);
        }

        // ---------------------------------------------------------------- boats and docks, one thing a frame
        void Lake27Tick(Vector2 player){
            var lake=Data.lake27;
            if(lake==null)return;
            float away=Vector2.Distance(player,lake27Middle);
            bool seen=away<Lake27Sight+(lake27Water.Count>0&&lake27Water[0].activeSelf?200:0);
            if(lake27Water.Count>0&&lake27Water[0].activeSelf!=seen)foreach(var face in lake27Water)face.SetActive(seen);
            bool near=away<Lake27Near+1200+(lake27Things?200:0);
            if(!near){
                if(lake27Things){Destroy(lake27Things);lake27Things=null;}
                return;
            }
            if(!lake27Things){lake27Things=new GameObject("Lake boats and docks");lake27Things.transform.SetParent(transform,false);lake27Set=0;}
            int n=lake27Set,docks=lake.docks.Count,boats=lake.boats.Count,floats=lake.floats.Count;
            if(n>=docks+boats+floats)return;
#if AMHERST_TESTS
            Hitch36.Current?.Lake(n+1);
#endif
            lake27Set++;
            var root=lake27Things.transform;
            if(n<docks){
                // What a boat runs against. The deck one walks on is WalkLift's.
                var dock=lake.docks[n];var way=dock.b-dock.a;float turn=WorldData.Heading(way)*Mathf.Rad2Deg;
                var go=new GameObject("Dock");go.transform.SetParent(root,false);
                var middle=(dock.a+dock.b)*.5f;
                go.transform.SetPositionAndRotation(new Vector3(middle.x,dock.top,-middle.y),Quaternion.Euler(0,turn,0));
                var box=go.AddComponent<BoxCollider>();box.center=new Vector3(0,-.3f,0);box.size=new Vector3(dock.half*2,.6f,way.magnitude);
                if(dock.head){var end=go.AddComponent<BoxCollider>();end.center=new Vector3(0,-.3f,way.magnitude*.5f-1.22f);end.size=new Vector3(3.276f,.6f,2.44f);}
            }else if(n<docks+boats){
                var b=lake.boats[n-docks];
                // The server still needs the hull even without the model.
                var go=lake27Moored?.Make(root);
                if(!go){go=new GameObject();go.transform.SetParent(root,false);}
                go.name="Moored boat";
                go.transform.SetPositionAndRotation(new Vector3(b.x,lake.Level-.07f,-b.y),Quaternion.Euler(0,b.z*Mathf.Rad2Deg,0));
                var box=go.AddComponent<BoxCollider>();box.center=new Vector3(0,.3f,-.1f);box.size=new Vector3(1.4f,.6f,3.9f);
            }else{
                var f=lake.floats[n-docks-boats];
                if(lake27Floating==null){lake27Set=docks+boats+floats;return;}
                var go=lake27Floating.Make(root,f.part[(f.part.IndexOf('_')+1)..]);
                go.transform.SetPositionAndRotation(new Vector3(f.at.x,lake.Level,-f.at.y),Quaternion.Euler(0,f.turn*Mathf.Rad2Deg,0));
            }
        }
        void Lake27Release(){
            Destroy(lake27Things);lake27Things=null;
            lake27Moored?.Release();lake27Floating?.Release();lakeBoat36?.Release();
            if(lakeColor36)Destroy(lakeColor36);
            if(lakeNormal36)Destroy(lakeNormal36);
        }
        // All of it stands (for the test).
        internal bool Lake27Ready=>lake27Things&&Data.lake27!=null&&lake27Set>=Data.lake27.docks.Count+Data.lake27.boats.Count+Data.lake27.floats.Count;
    }
}
