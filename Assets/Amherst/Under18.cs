using UnityEngine;

// Ferns, nettles and clover between the grass and the trees (workspace issue 110, switch "under18").
// They are kept and drawn as the grass is: Plants18 in Grass18.cs. Resources/Yard/Under18.hlsl is the shader part.
// Never on mown lawns, roads, paths, beds, floors or water: Grass9Look and Grass9Clear decide, as for the grass.
//
// The models and their picture are made from "Fern 02", "Nettle Plant" and "Shrub Sorrel 01" of Poly Haven
// (polyhaven.com), which are CC0: free to copy, change and publish. Sorrel leaves, without the flowers, stand in for clover.
namespace Amherst {
    public sealed partial class Neighborhood {
        const int Under18Fern=0,Under18Nettle=1,Under18Clover=2,Under18Kinds=3;
        static readonly string[] under18Names={"Fern","Nettle","Clover"};
        // Height of each model file in metres, in case an importer setting ever changes its size.
        static readonly float[] under18Tall={.426f,.805f,.089f};
        static readonly int[] under18Caps={20,24,64};     // the most in a patch of 8 m
        bool under18Ready,under18Failed;
        Material under18Material;
        Plants18 under18;
        readonly float[] under18Unit=new float[Under18Kinds];

        bool Under18Init(){
            under18Ready=true;
            var template=Resources.Load<Material>("Yard/Under18");
            string missing=template==null||!template.shader.isSupported||!SystemInfo.supportsComputeShaders?" Under18.mat":"";
            var meshes=new Mesh[Under18Kinds*2];
            for(int kind=0;kind<Under18Kinds;kind++)for(int far=0;far<2;far++){
                string name="Under18"+under18Names[kind]+(far>0?"Far":"Near");
                var found=Resources.LoadAll<Mesh>("Yard/"+name);
                if(found.Length==0)missing+=" "+name;else meshes[kind*2+far]=found[0];
            }
            if(missing!=""){under18Failed=true;Debug.LogWarning("AMHERST under18 not available, the old ferns stay. Missing:"+missing);return false;}
            under18Material=new Material(template);
            // Seen to 30 m, all of them to 15; simpler models beyond 8 m.
            under18=new Plants18(this,"under18",under18Material,new[]{30f,30f,30f},under18Caps,8,14,.5f,.2,Under18Place);
            for(int id=0;id<meshes.Length;id++){under18.meshes[id]=meshes[id];under18.weight[id]=(int)(meshes[id].GetIndexCount(0)/3);}
            for(int kind=0;kind<Under18Kinds;kind++)under18Unit[kind]=under18Tall[kind]/Mathf.Max(.001f,meshes[kind*2].bounds.size.y);
            Debug.Log("AMHERST under18 ready");
            return true;
        }
        // The models belong to Resources and are not destroyed.
        void Under18Release(){
            under18?.Release();
            if(under18Material)Destroy(under18Material);
            under18=null;under18Failed=true;
        }
        // False when something is missing: then the old ferns are drawn.
        bool Under18Draw(Camera cam){
            if(!under18Ready)Under18Init();
            if(under18Failed)return false;
            Grass9Globals();
            under18.Draw(cam);
            return true;
        }

        static bool Under18Woods(WorldData.Tile tile,Vector2 p){byte a=((Color32)tile.At(p)).a;return a==9||a==10||a==13;}
        // One 4 m square: every half metre a plant may stand, where its kind grows in a group.
        void Under18Place(Vector2Int key,Vector2Int cell){
            var block=active[cell];
            var tile=block.tile;
            var lo=(Vector2)key*4;var centre=lo+Vector2.one*2;
            GatherSolid(cell,lo,lo+Vector2.one*4);
            GatherTrunks(centre);
            var nearest=Data.Nearest(tile,centre);
            bool road=nearest.distance-nearest.width<9,wild=Grass9Around(cell,centre),lake=Data.lakes.Nearby(cell);
            // A quarter of the patch's limit for each of its squares.
            int ferns=under18Caps[Under18Fern]/4,nettles=under18Caps[Under18Nettle]/4,clovers=under18Caps[Under18Clover]/4;
            for(int n=0;n<64;n++){
                // In mixed order, so a full square is not full on one side only.
                int spot=n*37%64;
                float gx=lo.x+(spot&7)*.5f,gy=lo.y+(spot>>3)*.5f;
                var p=new Vector2(gx+.5f*Valley.Hash01(gx,gy,190),gy+.5f*Valley.Hash01(gx,gy,191));
                float roll=Valley.Hash01(gx,gy,192);
                bool fern=ferns>0&&roll<.13f&&Mathf.PerlinNoise(p.x*.13f+211,p.y*.13f+37)>.5f;
                bool nettle=!fern&&nettles>0&&roll<.4f&&Mathf.PerlinNoise(p.x*.17f+83,p.y*.17f+149)>.62f;
                bool clover=!fern&&!nettle&&clovers>0&&roll>.25f&&Mathf.PerlinNoise(p.x*.29f+17,p.y*.29f+251)>.57f;
                if(!fern&&!nettle&&!clover)continue;
                int look=Grass9Look(tile,p,road,wild);
                if(look==Grass9Mown)continue;
                bool woods=Under18Woods(tile,p);
                bool edge=Under18Woods(tile,p+new Vector2(4,0))!=woods||Under18Woods(tile,p-new Vector2(4,0))!=woods||
                    Under18Woods(tile,p+new Vector2(0,4))!=woods||Under18Woods(tile,p-new Vector2(0,4))!=woods;
                // Metres from the water of a pond.
                bool bank=lake&&Data.lakes.Distance(p)>-5;
                int kind;float margin,size;
                float own=Valley.Hash01(gx,gy,193);
                if(fern){
                    if(!woods&&!edge)continue;
                    kind=Under18Fern;margin=.55f;size=.6f+.5f*own;
                }else if(nettle){
                    if(!edge&&!bank&&look!=Grass9Verge)continue;
                    kind=Under18Nettle;margin=.4f;size=.7f+.45f*own;
                }else{
                    if(look!=Grass9Verge&&!bank&&!(edge&&!woods))continue;
                    kind=Under18Clover;margin=.25f;size=.85f+.55f*own;
                }
                if(!Grass9Clear(block,cell,p,road,margin)||kind!=Under18Clover&&YardHouse(p,1.5f))continue;
                if(kind==Under18Fern)ferns--;else if(kind==Under18Nettle)nettles--;else clovers--;
                var at=YardPoint(p,out var normal);
                under18.Add(kind,new Tuft18{at=at,turn=6.28318f*Valley.Hash01(gx,gy,194),slopeX=-normal.x/normal.y,slopeZ=-normal.z/normal.y,
                    high=size*under18Unit[kind],own=Valley.Hash01(gx,gy,195)});
            }
        }
    }
}
