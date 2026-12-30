using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // All trees and shrubs: ready-made ones from Poly Haven (CC0) as ordinary Unity prefabs in Assets/Resources/Trees18, made by
    // Trees18Import. Near trees are GameObjects: Unity's LOD Group picks the level and fades between levels, Unity culls
    // and casts the shadows. Trees farther away than that are the prefab's last level, drawn instanced.
    public sealed partial class Neighborhood
    {
        sealed class Kind18{
            internal GameObject prefab;
            internal Mesh wood,leaves;internal Material trunk,leaf;   // the last level, for the far trees
            internal float height,width;
            internal Vector2 crownSpan; // LOD0 local X and Z dimensions for individually sized plants
            internal float size,last;   // the LOD Group's size, and the share of the screen height where its last level is alone
            internal readonly List<Matrix4x4> far=new List<Matrix4x4>(1024);
        }
        struct Stand18{public GameObject go;public float keep,since;}
        Kind18[] kinds18;
        Vector2[] oldBush18;       // height and width of the generated thickets the shrubs stand in for
        readonly Dictionary<Vector2,Stand18> stand18=new Dictionary<Vector2,Stand18>(1024);
        readonly List<Vector2> gone18=new List<Vector2>();
        int made18Frame=-1,made18,planted18Frame=-1,planted18,told18;float sweep18;
        Transform root18;

        // How far trees stand as objects, by the tree option (Low to Ultra). 1 is what was measured, the others are guesses.
        static readonly float[] Pace17Reach={.7f,1,1.25f,1.5f};
        float pace17Reach=1;
        internal void Pace17Trees(int level)=>pace17Reach=Pace17Reach[Mathf.Clamp(level,0,3)];
        // 0 without the new trees.
        internal float Pace17TreeReach()=>kinds18==null?0:pace17Reach;

        const int Woods156First=9,Woods156Kinds=4;
        readonly List<Material> woods156Materials=new List<Material>(12);
        GameObject woods156Templates;
        int Woods156Kind(in Tree tree){
            int kind=Which18(tree.model13);
            // Only the forest records have local roll. Keep material selection independent of wind.
            if(kinds18.Length<=Woods156First||tree.treeWell||Mathf.Abs(tree.pose.m10)<.00001f||Mathf.Abs(tree.pose.m12)>=.00001f)return kind;
            return Woods156First+(tree.model13==5?3:kind);
        }

        // Clone each renderer layout once. The last level supplies the instanced materials too.
        GameObject Woods156Template(GameObject source,int family){
            if(!woods156Templates){
                woods156Templates=new GameObject("Woodland templates");
                woods156Templates.SetActive(false);
            }
            var copy=Instantiate(source,woods156Templates.transform,false);
            var mapped=new Dictionary<Material,Material>();
            foreach(var renderer in copy.GetComponentsInChildren<MeshRenderer>(true)){
                var materials=renderer.sharedMaterials;
                for(int slot=0;slot<materials.Length;slot++){
                    var original=materials[slot];
                    if(!mapped.TryGetValue(original,out var tinted)){
                        tinted=new Material(original);
                        var band=original.GetVector("_Flora13Band");
                        band.w=family==3?3:family==0?2:4;
                        tinted.SetVector("_Flora13Band",band);
                        mapped.Add(original,tinted);
                        woods156Materials.Add(tinted);
                    }
                    materials[slot]=tinted;
                }
                renderer.sharedMaterials=materials;
            }
            return copy;
        }

        void LoadTrees18(){
            string[] names={"StreetTreeGreen","WhitePineTree","HemlockTree",
                "HedgePlant","EvergreenPlant","RhododendronPlant","BurningBushPlant","HydrangeaPlant","BareShrubPlant"};   // Hedge13..Bare13
            // Servers need the existing tree dimensions for collision, but no extra shrub prefabs.
            bool server=Valley.Headless||Homecoming.Plants145Server;
            if(server)names[5]=names[6]=names[7]=names[4];
            kinds18=new Kind18[names.Length+(server?0:Woods156Kinds)];
            for(int i=0;i<kinds18.Length;i++){
                int family=i-Woods156First;
                int index=family<0?i:family%Shrubs18;
                var k=kinds18[i]=new Kind18{prefab=family<0?Resources.Load<GameObject>("Trees18/"+names[index]):
                    Woods156Template(kinds18[index].prefab,family)};
                if(!k.prefab)throw new System.IO.InvalidDataException("no tree "+names[index]);
                string last=index<Shrubs18?"3":"2";
                foreach(var r in k.prefab.GetComponentsInChildren<MeshRenderer>(true)){
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    if(r.name=="Crown_LOD0"){
                        var bounds=mesh.bounds;
                        k.height=bounds.max.y;k.width=Mathf.Max(bounds.size.x,bounds.size.z);
                        k.crownSpan=new Vector2(bounds.size.x,bounds.size.z);
                    }
                    if(r.name=="Wood_LOD"+last){k.wood=mesh;k.trunk=r.sharedMaterials[0];}
                    if(r.name=="Crown_LOD"+last){k.leaves=mesh;k.leaf=r.sharedMaterials[0];}
                }
                var group=k.prefab.GetComponent<LODGroup>();var lods=group.GetLODs();k.size=group.size;k.last=lods[lods.Length-2].screenRelativeTransitionHeight;
                if(!k.wood||!k.leaves||k.height<.3f)throw new System.IO.InvalidDataException("tree without far level "+names[index]);
            }
            oldBush18=new Vector2[9];
            for(int i=0;i<9;i++){
                var size=models[i<3?brushStart+i:frondStart+i-3].bounds;
                oldBush18[i]=new Vector2(size.max.y,Mathf.Max(size.size.x,size.size.z));
            }
            root18=new GameObject("Trees").transform;
        }
        // Which tree stands there, by the kind of the record (Pick13): the leafy one, the pine or the hemlock.
        static int Which18(int model13)=>model13<7?0:model13==7?1:2;
        // The record's place and height; the breadth is the model's own.
        Matrix4x4 Pose18(int which,int species,bool planted,in Matrix4x4 m,out float tall){
            tall=Canopy.Heights[species]*Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            float s=tall/kinds18[which].height;
            float wide,lean=0;
            if(!planted&&Mathf.Abs(m.m10)>.00001f&&Mathf.Abs(m.m12)<.00001f){
                // Recover local roll after changing yaw. Clamp the original size before varying it.
                lean=Mathf.Atan2(m.m10,Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20))*Mathf.Rad2Deg;
                float height=Woods156Height(m.m03,m.m23);
                float basis=Mathf.Clamp(s/height,.2f,1.7f);
                wide=basis*Woods156Width(m.m03,m.m23);
                s=basis*height;
            }else{
                s=planted?Mathf.Clamp(s,.6f,1.35f):Mathf.Clamp(s,.2f,1.7f);
                wide=s*(.92f+.2f*Valley.Hash01(m.m03,m.m23,1803));
            }
            tall=s*kinds18[which].height;
            return Matrix4x4.TRS(new Vector3(m.m03,m.m13,m.m23),Quaternion.Euler(0,Valley.Hash01(m.m03,m.m23,1802)*360,lean),new Vector3(wide,s,wide));
        }
        // From how far on Unity's LOD Group shows the last level alone. The object must not appear or go nearer than that:
        // it would jump between two models.
        // A new object may fade in from nothing: the instanced tree stays that long, the same shape at the same place.
        const float Settle18=.7f;
        int lens18=-1;float lensFactor18;
        static float Widest18(in Matrix4x4 pose){var s=pose.lossyScale;return Mathf.Max(s.x,s.y,s.z);}
        float LastLevel18(Kind18 kind,float widest){
            if(lens18!=Time.frameCount){
                lens18=Time.frameCount;var cam=Camera.main;
                lensFactor18=QualitySettings.lodBias/(2*Mathf.Tan((cam?cam.fieldOfView:50)*.5f*Mathf.Deg2Rad));
            }
            return kind.size*widest*lensFactor18/kind.last*1.05f+3;
        }
        // From GatherGrove: m is the record's pose, smaller where the far forest takes over.
        // kept, n: where the finished pose of this tree is remembered (Burst21Trees.cs); none in the old loop.
        void Tree18(in Tree tree,in Matrix4x4 m,float range,Grove21 kept=null,int n=0){
            var at=new Vector2(m.m03,m.m23);
            bool stands=stand18.TryGetValue(at,out var there);
            if(stands&&Time.time>there.since+Settle18)return;
            int which;Matrix4x4 pose;float widest;
            if(kept!=null&&kept.Has(n)){which=kept.which[n];pose=kept.pose[n];widest=kept.widest[n];}
            else{
                which=Woods156Kind(tree);pose=Pose18(which,tree.species,tree.treeWell,tree.pose,out _);widest=Widest18(pose);
                kept?.Keep(n,which,pose,widest);
            }
            var kind=kinds18[which];
            float near=Mathf.Max(60,LastLevel18(kind,widest))*Mathf.Max(1,pace17Reach);
            if(!stands&&range<near*near){
                if(made18Frame!=Time.frameCount){made18Frame=Time.frameCount;made18=0;}
                if(made18++<(Time.timeSinceLevelLoad<20?60:3)){
                    var go=Instantiate(kind.prefab,pose.GetColumn(3),pose.rotation,root18);go.transform.localScale=pose.lossyScale;
                    stand18.Add(at,new Stand18{go=go,keep=near+30,since=Time.time});
                }
            }
            float taper=m.m11/Mathf.Max(.001f,tree.pose.m11);
            if(taper<.999f)pose*=Matrix4x4.Scale(Vector3.one*taper);
            kind.far.Add(pose);
        }
        const int Shrubs18=3;      // the first shrub in kinds18
        // A shrub the size of the generated thicket 'bush' (0..2 brush, 3..8 frond) at that place; m is the thicket's pose.
        Matrix4x4 ShrubPose18(int model13,int bush,in Matrix4x4 m,out float tall,bool wild=false){
            float breadth=Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20),high=Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            var kind=kinds18[model13-Hedge13+Shrubs18];
            Vector3 scale;
            if(model13==Hedge13)scale=new Vector3(1,.8f,.85f);     // one clipped section for each of the old plants, 1.36 m apart
            else{
                float up=oldBush18[bush].x*high/kind.height;
                float across=Mathf.Clamp(oldBush18[bush].y*breadth/kind.width,up*.6f,up*1.2f);
                up=Mathf.Clamp(up,across*.85f,across*1.35f);
                scale=new Vector3(across,up,across);
            }
            var turn=m.rotation;
            if(wild){
                // Cache the same asymmetry for the standing prefab and its distant mesh.
                float width=.75f+.6f*Valley.Hash01(m.m03,m.m23,1471);
                scale.x*=width;
                scale.z*=1.05f+.45f*(width-1.05f);
                scale.y*=.75f+.6f*Valley.Hash01(m.m03,m.m23,1472);
                turn*=Quaternion.Euler(3+13*Valley.Hash01(m.m03,m.m23,1473),360*Valley.Hash01(m.m03,m.m23,1474),0);
            }
            tall=scale.y*kind.height;
            var at=(Vector3)m.GetColumn(3);
            // Garden shrubs are leafy to the ground: their bare feet stand in the mulch.
            if(model13==Rhodo13||model13==Hydrangea13||model13==Burning13)at.y-=.14f*tall;
            return Matrix4x4.TRS(at,turn,scale);
        }
        void Shrub18(int model13,int bush,in Matrix4x4 m,float grown,float d,Grove21 kept=null,int n=0,bool fitted=false,bool wild=false){
            var at=new Vector2(m.m03,m.m23);
            bool stands=stand18.TryGetValue(at,out var there);
            if(stands&&Time.time>there.since+Settle18)return;
            var kind=kinds18[model13-Hedge13+Shrubs18];
            Matrix4x4 pose;float widest;
            if(kept!=null&&kept.Has(n)){pose=kept.pose[n];widest=kept.widest[n];}
            else{
                pose=fitted?m:ShrubPose18(model13,bush,m,out _,wild);
                widest=Widest18(pose);kept?.Keep(n,0,pose,widest);
            }
            float near=LastLevel18(kind,widest);
            if(!stands&&d<near*near){
                if(planted18Frame!=Time.frameCount){planted18Frame=Time.frameCount;planted18=0;}
                if(planted18++<(Time.timeSinceLevelLoad<20?60:4)){
                    var go=Instantiate(kind.prefab,pose.GetColumn(3),pose.rotation,root18);go.transform.localScale=pose.lossyScale;
                    stand18.Add(at,new Stand18{go=go,keep=near+8,since=Time.time});
                }
            }
            if(grown<.999f)pose*=Matrix4x4.Scale(new Vector3(1,grown,1));
            kind.far.Add(pose);
        }
        void Trees18Sweep(Vector3 eye){
            if(gone18.Count==0){
                if(stand18.Count==0||Time.unscaledTime<sweep18)return;
                sweep18=Time.unscaledTime+2;
                foreach(var s in stand18)if(Far(s.Key,s.Value))gone18.Add(s.Key);
            }
            // A flight across town leaves a thousand trees behind. Freeing them all took 10 ms in one frame.
            for(int n=0;n<16&&gone18.Count>0;n++){
                var at=gone18[^1];gone18.RemoveAt(gone18.Count-1);
                // The camera can be back, or the tree knocked over, before its turn.
                if(!stand18.TryGetValue(at,out var s)||!Far(at,s))continue;
                Destroy(s.go);stand18.Remove(at);
            }
            bool Far(Vector2 at,in Stand18 s){float x=at.x-eye.x,z=at.y-eye.z;return x*x+z*z>s.keep*s.keep;}
        }
        void Trees18Draw(){
            if(kinds18==null)return;
            if(low73!=0||restore73!=0)BendTrees73();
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
            int which=Woods156Kind(tree);
            pose=Pose18(which,tree.species,tree.treeWell,tree.pose,out _);
            return kinds18[which].prefab;
        }
    }
}
