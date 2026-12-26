using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // All trees: ready-made ones from Poly Haven (CC0) as ordinary Unity prefabs in Assets/Resources/Trees18, made by
    // Trees18Import. Near trees are GameObjects: Unity's LOD Group picks the level and fades between levels, Unity culls
    // and casts the shadows. Trees farther away than that are the prefab's last level, drawn instanced.
    public sealed partial class Neighborhood
    {
        sealed class Kind18{
            internal GameObject prefab;
            internal Mesh wood,leaves;internal Material trunk,leaf;   // the last level, for the far trees
            internal float height;
            internal readonly List<Matrix4x4> far=new List<Matrix4x4>(1024);
        }
        struct Stand18{public GameObject go;public float keep;}
        Kind18[] kinds18;
        readonly Dictionary<Vector2,Stand18> stand18=new Dictionary<Vector2,Stand18>(1024);
        readonly List<Vector2> gone18=new List<Vector2>();
        int made18Frame=-1,made18,told18;float sweep18;
        Transform root18;

        // How far trees stand as objects, by the tree option (Low to Ultra). 1 is what was measured, the others are guesses.
        static readonly float[] Pace17Reach={.7f,1,1.25f,1.5f};
        float pace17Reach=1;
        internal void Pace17Trees(int level)=>pace17Reach=Pace17Reach[Mathf.Clamp(level,0,3)];
        // 0 without the new trees.
        internal float Pace17TreeReach()=>kinds18==null?0:pace17Reach;

        void LoadTrees18(){
            string[] names={"StreetTreeGold","StreetTreeAmber","StreetTreeGreen","StreetTreeRed","WhitePineTree","HemlockTree"};
            kinds18=new Kind18[names.Length];
            for(int i=0;i<names.Length;i++){
                var k=kinds18[i]=new Kind18{prefab=Resources.Load<GameObject>("Trees18/"+names[i])};
                if(!k.prefab)throw new System.IO.InvalidDataException("no tree "+names[i]);
                foreach(var r in k.prefab.GetComponentsInChildren<MeshRenderer>()){
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    if(r.name=="Crown_LOD0")k.height=mesh.bounds.max.y;
                    if(r.name=="Wood_LOD3"){k.wood=mesh;k.trunk=r.sharedMaterials[0];}
                    if(r.name=="Crown_LOD3"){k.leaves=mesh;k.leaf=r.sharedMaterials[0];}
                }
                if(!k.wood||!k.leaves||k.height<1)throw new System.IO.InvalidDataException("tree without far level "+names[i]);
            }
            root18=new GameObject("Trees").transform;
        }
        // Which tree stands there: by the kind of the record (Pick13) and, for leafy ones, by the place.
        static int Which18(int model13,float x,float z){
            if(model13>=7)return model13==7?4:5;
            if(model13==4)return 3;                                 // red maple
            float h=Valley.Hash01(x,z,1801);return h<.45f?0:h<.8f?1:2;
        }
        // The record's place and height; the breadth is the model's own.
        Matrix4x4 Pose18(int which,int species,bool planted,in Matrix4x4 m,out float tall){
            tall=Canopy.Heights[species]*Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            float s=tall/kinds18[which].height;
            s=planted?Mathf.Clamp(s,.6f,1.35f):Mathf.Clamp(s,.2f,1.7f);tall=s*kinds18[which].height;
            float wide=s*(.92f+.2f*Valley.Hash01(m.m03,m.m23,1803));
            return Matrix4x4.TRS(new Vector3(m.m03,m.m13,m.m23),Quaternion.Euler(0,Valley.Hash01(m.m03,m.m23,1802)*360,0),new Vector3(wide,s,wide));
        }
        // From GatherGrove: m is the record's pose, smaller where the far forest takes over.
        void Tree18(in Tree tree,in Matrix4x4 m,float range){
            var at=new Vector2(m.m03,m.m23);
            if(stand18.ContainsKey(at))return;
            int which=Which18(tree.model13,at.x,at.y);var kind=kinds18[which];
            var pose=Pose18(which,tree.species,tree.treeWell,tree.pose,out float tall);
            float near=Mathf.Max(6*tall,60)*pace17Reach;      // at 1 the last level starts about there
            if(range<near*near){
                if(made18Frame!=Time.frameCount){made18Frame=Time.frameCount;made18=0;}
                if(made18++<(Time.timeSinceLevelLoad<20?60:3)){
                    var go=Instantiate(kind.prefab,pose.GetColumn(3),pose.rotation,root18);go.transform.localScale=pose.lossyScale;
                    stand18.Add(at,new Stand18{go=go,keep=near+30});return;
                }
            }
            float taper=m.m11/Mathf.Max(.001f,tree.pose.m11);
            if(taper<.999f)pose*=Matrix4x4.Scale(Vector3.one*taper);
            kind.far.Add(pose);
        }
        void Trees18Sweep(Vector3 eye){
            if(stand18.Count==0||Time.unscaledTime<sweep18)return;
            sweep18=Time.unscaledTime+2;gone18.Clear();
            foreach(var s in stand18){float x=s.Key.x-eye.x,z=s.Key.y-eye.z,k=s.Value.keep;if(x*x+z*z>k*k)gone18.Add(s.Key);}
            foreach(var at in gone18){Destroy(stand18[at].go);stand18.Remove(at);}
        }
        void Trees18Draw(){
            if(kinds18==null)return;
            int n=0;
            for(int pass=0;pass<2;pass++)foreach(var k in kinds18){
                // Only receives bounced light, as the near ones.
                var args=new RenderParams(pass==0?k.trunk:k.leaf){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,renderingLayerMask=1u<<6};
                n+=pass*k.far.Count;
                for(int start=0;start<k.far.Count;start+=buffer.Length){
                    int count=Mathf.Min(buffer.Length,k.far.Count-start);
                    k.far.CopyTo(start,buffer,0,count);
                    Graphics.RenderMeshInstanced(args,pass==0?k.wood:k.leaves,0,buffer,count);
                }
            }
            if(Valley.Testing&&++told18==300){told18=0;Debug.Log($"AMHERST trees18 standing {stand18.Count} far in view {n}");}
        }
        // A tree that was knocked over: takes the standing one away and says what has to fall.
        GameObject Tree18Fell(in Tree tree,out Matrix4x4 pose){
            pose=tree.pose;
            if(kinds18==null||tree.model13==0)return null;
            var at=new Vector2(pose.m03,pose.m23);
            if(stand18.TryGetValue(at,out var s)){Destroy(s.go);stand18.Remove(at);}
            int which=Which18(tree.model13,at.x,at.y);
            pose=Pose18(which,tree.species,tree.treeWell,tree.pose,out _);
            return kinds18[which].prefab;
        }
    }
}
