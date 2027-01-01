using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst {
    // Bounds are measured on the exported LOD0 meshes. The server registers the
    // same footprints without opening the FBX or loading a material.
    internal sealed class Props32Town:MonoBehaviour {
        internal static bool Furniture(Kind kind,out Bounds bounds){
            switch(kind){
                case Kind.CornStalks:bounds=new Bounds(new Vector3(.026734f,.95f,.019935f),new Vector3(.921333f,1.90f,1.083129f));return true;
                case Kind.HoseReel:bounds=new Bounds(new Vector3(-.0035f,.2795f,.069323f),new Vector3(.459f,.561f,.575354f));return true;
                case Kind.Bench:bounds=new Bounds(new Vector3(0,.455347f,-.012361f),new Vector3(1.8f,.910694f,.582722f));return true;
                case Kind.LitterBin:bounds=new Bounds(Vector3.up*.52f,new Vector3(.61f,1.04f,.61f));return true;
                case Kind.Firewood:bounds=new Bounds(new Vector3(0,.43f,-.000844f),new Vector3(1.37f,.86f,.477283f));return true;
                default:bounds=default;return false;
            }
        }

        static readonly Mesh[] iron=new Mesh[2],opal=new Mesh[2];
        static Material paint,lit,off;
        static bool failed;
        static int frame=-1;
        static float intensity=-1;
        readonly Renderer[] globes=new Renderer[2];

        static bool Load(){
            if(failed)return false;
            if(paint&&lit&&off&&iron[0]&&iron[1]&&opal[0]&&opal[1])return true;
            const string path="Props32Town/Acorn";
            var model=Resources.Load<GameObject>(path);
            paint=Resources.Load<Material>(path);
            if(model)foreach(var part in model.GetComponentsInChildren<MeshFilter>(true)){
                int level=part.name.EndsWith("_LOD1")?1:0;
                if(part.name.StartsWith("Acorn_Globe_"))opal[level]=part.sharedMesh;
                else if(part.name.StartsWith("Acorn_LOD"))iron[level]=part.sharedMesh;
            }
            if(!paint||!iron[0]||!iron[1]||!opal[0]||!opal[1]){
                failed=true;Debug.LogError("Missing town lamp or material at "+path);return false;
            }
            lit=Valley.NewMaterial("LitEmissive");off=Valley.NewMaterial("Lit");
            foreach(var m in new[]{lit,off}){
                m.SetColor("_BaseColor",new Color(.9f,.88f,.81f));m.SetFloat("_Smoothness",.36f);m.enableInstancing=true;
            }
            intensity=-1;
            return true;
        }

        internal static void Release(){
            Destroy(lit);Destroy(off);
            paint=lit=off=null;
            iron[0]=iron[1]=opal[0]=opal[1]=null;
            frame=-1;failed=false;
        }
        static Renderer Part(Transform parent,Mesh mesh,Material material){
            var go=new GameObject(mesh.name);
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var draw=go.AddComponent<MeshRenderer>().Unbounced();
            draw.sharedMaterial=material;
            return draw;
        }

        internal static GameObject Stand(Transform parent,Vector3 foot){
            if(Valley.Headless||!Load())return null;
            var go=new GameObject("Acorn lamp");
            go.transform.SetParent(parent,false);go.transform.position=foot;
            var lamp=go.AddComponent<Props32Town>();
            var levels=new LOD[2];
            for(int i=0;i<2;i++){
                var post=Part(go.transform,iron[i],paint);
                lamp.globes[i]=Part(go.transform,opal[i],lit);
                levels[i]=new LOD(i==0?.235f:0,new[]{post,lamp.globes[i]});
            }
            var group=go.AddComponent<LODGroup>();
            group.SetLODs(levels);group.localReferencePoint=Vector3.up*2.555f;group.size=5.11f;
            lamp.LateUpdate();
            return go;
        }

        // Break30 reparents the whole lamp to the debris root before applying the impulse.
        void OnTransformParentChanged(){
            foreach(var globe in globes)if(globe)globe.sharedMaterial=off;
            enabled=false;
        }
        void LateUpdate(){
            if(frame==Time.frameCount)return;
            frame=Time.frameCount;
            float light=Mathf.Round(NightRig.Lamps*32)/32;
            if(intensity==light)return;
            intensity=light;
            LitGlow.Set(lit,new Color(1,.67f,.36f)*(4200*light));
        }
    }
}
