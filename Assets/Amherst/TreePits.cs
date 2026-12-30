using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Sidewalk tree pits (iron frame and soil) are baked into the landmark mesh,
    // but their trees are ordinary instances that the paving masks remove. Put
    // each tree back in its pit; where a building stands on the spot, hide the
    // pit.
    public sealed partial class Neighborhood
    {
        internal sealed class TreePit{
            public Vector2 at;public float top;
            public bool covered,planted;public int id;public Matrix4x4 pose;
            public string lost,fate="kept";
        }
        static Vector2 Swatch(float r,float g,float b){
            int color=Component(r)+32*Component(g)+1024*Component(b);
            return new Vector2(((color&255)+.5f)/256,((color>>8)+.5f)/128);
        }
        List<TreePit> FindTreePits(WorldData.Tile tile){
            var surfaces=tile.surfaces;
            if(surfaces?.groups==null||surfaces.groupCount<1)return null;
            var tris=surfaces.groups[0];var v=surfaces.vertices;var uv=surfaces.uv;
            var soil=Swatch(.07f,.05f,.04f);
            List<TreePit> pits=null;
            for(int t=0;t+2<tris.Count;t+=3){
                int a=tris[t],b=tris[t+1],c=tris[t+2];
                if(uv[a]!=soil||uv[b]!=soil||uv[c]!=soil)continue;
                if(Mathf.Abs(v[a].y-v[b].y)>.012f||Mathf.Abs(v[a].y-v[c].y)>.012f)continue;
                // The long edge of a soil quad is its diagonal: 1.66 m for a tree pit.
                float ab=(v[a]-v[b]).sqrMagnitude,bc=(v[b]-v[c]).sqrMagnitude,ca=(v[c]-v[a]).sqrMagnitude;
                float longest=Mathf.Max(ab,Mathf.Max(bc,ca));
                if(longest<1.5f*1.5f||longest>1.8f*1.8f)continue;
                var mid=longest==ab?(v[a]+v[b])*.5f:longest==bc?(v[b]+v[c])*.5f:(v[c]+v[a])*.5f;
                var at=new Vector2(mid.x,-mid.z);
                pits??=new List<TreePit>();
                TreePit known=null;
                foreach(var pit in pits)if((pit.at-at).sqrMagnitude<.04f){known=pit;break;}
                if(known==null)pits.Add(new TreePit{at=at,top=mid.y});
                else known.top=Mathf.Max(known.top,mid.y);
            }
            if(pits==null)return pits;
            if(tile.cell.x==-2&&tile.cell.y==12)
                ChurchillPit(tile,pits,soil);
            return pits;
        }
        // Authored plantings can add footprints during attachment.
        static void CoverPits44(WorldData.Tile tile,List<TreePit> pits){
            if(pits==null)return;
            var surfaces=tile.surfaces;
            var tris=surfaces.groups[0];var v=surfaces.vertices;var uv=surfaces.uv;
            var soil=Swatch(.07f,.05f,.04f);var iron=Swatch(.02f,.03f,.02f);
            foreach(var pit in pits)
                foreach(var house in tile.houses)if(house.Contains(pit.at,.3f)){pit.covered=true;pit.fate="covered (building)";break;}
            foreach(var pit in pits){
                if(!pit.covered)continue;
                for(int t=0;t+2<tris.Count;t+=3){
                    int a=tris[t];
                    if(uv[a]!=soil&&uv[a]!=iron)continue;
                    var mid=(v[a]+v[tris[t+1]]+v[tris[t+2]])/3;
                    if(Mathf.Abs(mid.y-pit.top)>.2f||(new Vector2(mid.x,-mid.z)-pit.at).sqrMagnitude>.92f*.92f)continue;
                    tris[t+1]=tris[t+2]=a; // flatten; the upload keeps one index per vertex
                }
            }
        }
        // The Churchill loop passes through one tree pit. Move its original
        // soil and frame together before publishing the mesh and reading trees.
        static void ChurchillPit(WorldData.Tile tile,List<TreePit> pits,Vector2 soil){
            var source=new Vector2(-149.3681f,1768.3943f);
            var target=new Vector2(-145.56f,1765.25f);
            var pit=pits.Find(p=>(p.at-source).sqrMagnitude<.001f);
            if(pit==null||Mathf.Abs(pit.top+9.51954f)>.005f)return;
            foreach(var house in tile.houses)if(house.Contains(target,1f))return;
            var mesh=tile.surfaces;
            var iron=Swatch(.02122f,.02519f,.02315f); // packed frame colour
            // Each triangle has private vertices. Require the complete pad
            // (12 soil and 48 iron triangles) so a repack cannot split it.
            System.Span<int> points=stackalloc int[180];
            int count=0,dirt=0;
            foreach(int i in mesh.groups[0]){
                var v=mesh.vertices[i];
                if(Mathf.Abs(v.y-pit.top)>.08f||(new Vector2(v.x,-v.z)-source).sqrMagnitude>.9f*.9f)continue;
                if(mesh.uv[i]==soil)dirt++;
                else if(mesh.uv[i]!=iron)continue;
                if(count==points.Length)return;
                points[count++]=i;
            }
            if(count!=points.Length||dirt!=36)return;
            foreach(var entry in tile.instances){
                if((int)entry[0]!=18||(new Vector2((float)entry[1],(float)entry[3])-source).sqrMagnitude>.001f)continue;
                // Turn the long side parallel to the curb. The raised walk
                // slopes 6 mm/m east. Bed the rim just below its surface.
                const float angle=75.72f*Mathf.Deg2Rad,walk=-9.5422f;
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                var moved=new Bounds(new Vector3(target.x,walk,-target.y),Vector3.zero);
                foreach(int i in points){
                    var v=mesh.vertices[i];var n=mesh.normals[i];
                    float x=v.x-source.x,z=v.z+source.y,dx=c*x+s*z;
                    bool top=v.y>pit.top+(mesh.uv[i]==soil?-.015f:.01f);
                    float lift=top?(mesh.uv[i]==soil?.004f:.014f):-.008f;
                    mesh.vertices[i]=new Vector3(target.x+dx,walk+.0062f*dx+lift,-target.y-s*x+c*z);
                    moved.Encapsulate(mesh.vertices[i]);
                    mesh.normals[i]=new Vector3(c*n.x+s*n.z,n.y,-s*n.x+c*n.z);
                }
                mesh.upload?.IncludeMoved(0,moved);
                entry[1]=target.x;entry[2]=(float)entry[2]+.006f;entry[3]=target.y;
                pit.at=target;pit.top=walk+.004f;
                return;
            }
        }
        void NotePitTree(List<TreePit> pits,Vector2Int cell,bool reservoir,Newtonsoft.Json.Linq.JToken entry){
            if(pits==null)return;
            var p=new Vector2((float)entry[1],(float)entry[3]);
            foreach(var pit in pits){
                if(pit.planted||(pit.at-p).sqrMagnitude>.15f*.15f)continue;
                pit.planted=true;pit.id=(int)entry[0];
                pit.pose=Matrix4x4.TRS(new Vector3(p.x,(float)entry[2],-p.y),
                    Quaternion.Euler(0,(float)entry[4]*Mathf.Rad2Deg,0),
                    new Vector3((float)entry[5],(float)entry[6],(float)entry[7]));
                // The same rules, in the same order, as the placement loop.
                if(RiverOpening(p)||InsideIsland(p)||NorthGround(p)||(reservoir&&Data.lakes.Distance(p)>-1.5f))pit.lost="river, island or water rule";
                else if(FabricOccupies(cell,p,.8f))pit.lost="FabricOccupies .8";
            }
        }
        static int PitTree(Block block,TreePit pit){
            for(int i=0;i<block.grove.Count;i++){
                var m=block.grove[i].pose;
                float dx=m.m03-pit.at.x,dz=-m.m23-pit.at.y;
                if(dx*dx+dz*dz<.15f*.15f)return i;
            }
            return -1;
        }
        // Remember the first rule that took each pit's tree away.
        static void PitStage(Block block,List<TreePit> pits,string rule){
            if(pits==null)return;
            foreach(var pit in pits){
                if(pit.lost!=null||PitTree(block,pit)>=0)continue;
                pit.lost=rule??(pit.planted?"placement loop":"no tree in the data");
            }
        }
        // Before the wire trimming, so a restored tree is trimmed like any other.
        void RestoreTreePits(Block block,List<TreePit> pits){
            if(pits==null)return;
            foreach(var pit in pits){
                if(pit.covered||!pit.planted||PitTree(block,pit)>=0)continue;
                // Close to a wall the crown is drawn in.
                var pose=FabricOccupies(block.tile.cell,pit.at,1.6f)?pit.pose*Matrix4x4.Scale(new Vector3(.6f,1,.6f)):pit.pose;
                block.grove.Add(new Tree(pit.id,pose));pit.fate="restored";
            }
        }
        void SettleTreePits(Block block,List<TreePit> pits){
            if(pits==null)return;
            foreach(var pit in pits){
                if(pit.covered)continue;
                int i=PitTree(block,pit);
                if(i>=0){
                    var tree=block.grove[i];
                    block.grove[i]=new Tree(tree.species+6,tree.pose,true,tree.trim);
                }else{
                    // Under a cable or with no record: a young narrow tree.
                    var m=pit.planted?pit.pose:Matrix4x4.Translate(new Vector3(pit.at.x,pit.top-.25f,-pit.at.y));
                    var young=Matrix4x4.TRS(new Vector3(m.m03,m.m13,m.m23),Quaternion.identity,new Vector3(.3f,.42f,.3f));
                    block.grove.Add(new Tree(pit.planted?pit.id:15,young,true));
                    pit.fate="young tree";
                }
                // Walkers go round the trunk.
                block.tile.houses.Add(new WorldData.Footprint{center=pit.at,half=Vector2.one*.2f,cos=1,sin=0,poly=System.Array.Empty<Vector2>()});
            }
        }
        static void PitReport(Block block,List<TreePit> pits){
            if(pits==null||!Valley.Testing)return;
            int standing=0,covered=0;
            foreach(var pit in pits){
                if(pit.covered)covered++;
                else if(PitTree(block,pit)>=0)standing++;
                if(pit.lost!=null)Debug.Log($"AMHERST pit {pit.at.x:F1},{pit.at.y:F1} lost to {pit.lost}; now {pit.fate}");
            }
            Debug.Log($"AMHERST pits cell {block.tile.cell.x},{block.tile.cell.y}: {pits.Count} pits, {standing} with a tree, {covered} covered, {pits.Count-standing-covered} empty");
        }
    }
}
