using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

// The shelter in the woods: what it is made of (Resources/Shelter28, imported from the model by Shelter28Import),
// where it stands, and the objects that show it. The game itself is in Shelter28.cs.
namespace Amherst {
    internal sealed class Shelter28Part{
        public string name,kind,state;
        public int stage,wood;
        public bool Good=>state=="good";
    }

    internal sealed class Shelter28Kit{
        internal Shelter28Part[] parts;
        // Objects to copy. 'finished' and 'worn' hold one child for each part, at its finished place.
        internal GameObject finished,worn,farRuin,farDone,log,board,axe,hammer,sawhorse,stump;
        // The probe puts a kit of its own here when the model has not been imported.
        internal static Shelter28Kit Made;

        internal static Shelter28Kit Load(){
            if(Made!=null)return Made;
            var list=Resources.Load<TextAsset>("Shelter28/parts");
            var finished=Resources.Load<GameObject>("Shelter28/Shelter");
            if(!list||!finished)return null;
            var kit=new Shelter28Kit{parts=Read(list.text),finished=finished};
            GameObject Get(string name)=>Resources.Load<GameObject>("Shelter28/"+name);
            kit.worn=Get("Worn");kit.farRuin=Get("FarRuin");kit.farDone=Get("FarFinished");
            kit.log=Get("log");kit.board=Get("board");kit.axe=Get("axe");kit.hammer=Get("hammer");kit.sawhorse=Get("sawhorse");kit.stump=Get("stump");
            return kit;
        }
        internal static Shelter28Part[] Read(string json){
            var list=new List<Shelter28Part>();
            foreach(JObject p in JArray.Parse(json))
                list.Add(new Shelter28Part{name=(string)p["name"],kind=(string)p["kind"],state=(string)p["state"],stage=(int)p["stage"],wood=(int?)p["wood"]??0});
            return list.ToArray();
        }
    }

    // The place: origin in the middle of the floor's front edge at floor height, +Z out of the front (downhill),
    // +X to the right seen from outside.
    internal struct Shelter28Site{
        internal const float Half=3.45f,Deep=4.2f,StepHalf=1.5f,StepOut=.75f;
        // The middle of the surveyed footprint the game used to draw as a closed house, and its long side in
        // degrees east of north. The owner's map point is 4 m north, at one corner of it.
        internal const float MapX=-862.84f,MapY=3527.83f,Axis=18.8f;
        internal static bool Stands(Vector2 footprint)=>(footprint-new Vector2(MapX,MapY)).sqrMagnitude<2.25f;
        internal Vector3 origin;
        internal Quaternion turn;
        internal Vector2 centre;                                    // map space
        internal float frontGround,backGround;
        internal float third;                 // how far under the floor a third step lies; 0: the two steps are enough
        internal static Shelter28Site Find(WorldData data){
            var centre=new Vector2(MapX,MapY);
            float a=Axis*Mathf.Deg2Rad;
            var normal=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
            float H(Vector3 at)=>data.Height(new Vector2(at.x,-at.z));
            var mid=new Vector3(centre.x,0,-centre.y);
            if(H(mid+normal*4)>H(mid-normal*4))normal=-normal;      // the front looks downhill
            var turn=Quaternion.LookRotation(normal,Vector3.up);
            var site=new Shelter28Site{centre=centre,turn=turn};
            var front=mid+normal*(Deep*.5f);
            float back=0,fore=0,top=float.NegativeInfinity;
            for(int i=-3;i<=3;i++){
                var side=turn*Vector3.right*i;
                float f=H(front+side);
                back+=H(front+side-normal*Deep)/7;fore+=f/7;top=Mathf.Max(top,f);
            }
            site.backGround=back;site.frontGround=fore;
            site.origin=new Vector3(front.x,Mathf.Max(back,top+.2f),front.z);
            // The model's two steps are for half a metre. Where the ground drops further a walker needs a third.
            float drop=site.origin.y-H(front+normal*(StepOut+.2f));
            site.third=drop>.62f?(drop+.3f)*.5f:0;
            return site;
        }
        internal Vector3 World(float x,float y,float z)=>origin+turn*new Vector3(x,y,z);
        internal Vector2 Map(float x,float z){var w=World(x,0,z);return new Vector2(w.x,-w.z);}
        internal Vector3 Local(Vector2 map,float y=0)=>Quaternion.Inverse(turn)*(new Vector3(map.x,origin.y+y,-map.y)-origin);
        // Inside the footprint, grown by 'margin' all round.
        internal bool Inside(Vector2 map,float margin){
            var l=Local(map);
            return Mathf.Abs(l.x)<=Half+margin&&l.z<=margin&&l.z>=-Deep-margin;
        }
        // No trunk within 5 m in front of the open side (+Z) or 2 m of the others; .4 more for the trunk itself.
        // In front of the steps themselves the way stays open to where one first sees the place from: a trunk just
        // past the 5 m still stood square in front of it.
        internal const float ClearFront=5.4f,ClearSide=2.4f,ClearView=9.4f;
        internal bool Cleared(Vector2 map){
            var l=Local(map);
            return Mathf.Abs(l.x)<=Half+ClearSide&&l.z<=ClearFront&&l.z>=-Deep-ClearSide
                ||Mathf.Abs(l.x)<=Half&&l.z>0&&l.z<=ClearView
                // Three metres of working room plus bark, along the horse and the sawyer's stance.
                ||new Vector2(l.x-Mathf.Clamp(l.x,Half+1.4f,Half+1.95f),l.z-1.2f).sqrMagnitude<3.4f*3.4f;
        }
    }

    // The building as it stands now. Every part is its own object; the far view is one mesh.
    internal sealed class Shelter28View{
        internal readonly GameObject root;
        readonly Shelter28Kit kit;
        readonly GameObject[] done,old;
        readonly GameObject far,farFinished,farRuin;
        readonly Bounds[] box;                 // of the finished part, in the shelter's own space
        readonly Material ghost;
        GameObject outline;
        int outlineKey=-1;
        internal Bounds Box(int i)=>box[i];
        internal GameObject Done(int i)=>done[i];
        internal GameObject Old(int i)=>old[i];

        internal Shelter28View(Shelter28Kit kit,Shelter28Site site,Func<Vector2,float> ground){
            this.kit=kit;
            root=new GameObject("Woods shelter");
            root.transform.SetPositionAndRotation(site.origin,site.turn);
            var lod=new GameObject("Near");lod.transform.SetParent(root.transform,false);
            int n=kit.parts.Length;
            done=new GameObject[n];old=new GameObject[n];box=new Bounds[n];
            var whole=Copy(kit.finished,lod.transform);
            var tired=kit.worn?Copy(kit.worn,lod.transform):null;
            for(int i=0;i<n;i++){
                var t=Child(whole.transform,kit.parts[i].name);
                if(!t){Debug.LogWarning("AMHERST shelter28: the model has no part "+kit.parts[i].name);t=new GameObject(kit.parts[i].name).transform;t.SetParent(whole.transform,false);}
                done[i]=t.gameObject;
                var w=tired?Child(tired.transform,kit.parts[i].name):null;
                old[i]=w?w.gameObject:null;
                box[i]=Measure(done[i],root.transform);
                // Fieldstones reach the ground, however it falls.
                if(kit.parts[i].kind=="stone")foreach(var o in new[]{done[i],old[i]})Reach(o,ground);
            }
            if(site.third>0)ThirdStep(site.third);
            if(tired)foreach(Transform t in tired.transform)if(Array.FindIndex(kit.parts,p=>p.name==t.name)<0)t.gameObject.SetActive(false);
            far=new GameObject("Far");far.transform.SetParent(root.transform,false);
            farFinished=kit.farDone?Copy(kit.farDone,far.transform):null;
            farRuin=kit.farRuin?Copy(kit.farRuin,far.transform):null;
            if(farFinished||farRuin){
                var group=root.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(.05f,lod.GetComponentsInChildren<Renderer>(true)),new LOD(.006f,far.GetComponentsInChildren<Renderer>(true))});
                group.RecalculateBounds();
            }
            ghost=Valley.NewMaterial("UnlitTransparent")??Valley.NewMaterial("UnlitAdditive");
            if(ghost)ghost.SetColor("_BaseColor",new Color(1,.78f,.3f,.38f));
        }
        // A copy of the outer step, lower and further out. It is a child of it, so it shows and hides with it.
        void ThirdStep(float drop){
            int low=-1;
            for(int i=0;i<kit.parts.Length;i++)if(kit.parts[i].kind=="step"&&(low<0||box[i].center.z>box[low].center.z))low=i;
            if(low<0)return;
            foreach(var step in new[]{done[low],old[low]}){
                if(!step)continue;
                var copy=UnityEngine.Object.Instantiate(step,step.transform.parent,false);
                copy.name=step.name+" lower";
                copy.transform.position+=root.transform.TransformVector(new Vector3(0,.3f-drop,.3f));
                copy.transform.SetParent(step.transform,true);copy.SetActive(true);
            }
        }
        static GameObject Copy(GameObject from,Transform into){
            var go=UnityEngine.Object.Instantiate(from,into,false);
            go.name=from.name;go.SetActive(true);
            return go;
        }
        static Transform Child(Transform under,string name){
            foreach(var t in under.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
            return null;
        }
        internal static Bounds Measure(GameObject go,Transform space){
            var made=new Bounds();bool any=false;
            foreach(var mesh in go.GetComponentsInChildren<MeshFilter>(true)){
                if(!mesh.sharedMesh)continue;
                var b=mesh.sharedMesh.bounds;
                for(int k=0;k<8;k++){
                    var corner=b.center+Vector3.Scale(b.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1));
                    var p=space.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                    if(!any){made=new Bounds(p,Vector3.zero);any=true;}else made.Encapsulate(p);
                }
            }
            if(!any)made=new Bounds(space.InverseTransformPoint(go.transform.position),Vector3.zero);
            return made;
        }
        static void Reach(GameObject stone,Func<Vector2,float> ground){
            if(!stone)return;
            var render=stone.GetComponentsInChildren<Renderer>(true);
            if(render.Length==0)return;
            var was=stone.activeSelf;stone.SetActive(true);
            var b=render[0].bounds;
            foreach(var r in render)b.Encapsulate(r.bounds);
            stone.SetActive(was);
            float low=float.PositiveInfinity;
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)low=Mathf.Min(low,ground(new Vector2(b.center.x+x*b.extents.x,-(b.center.z+z*b.extents.z))));
            low-=.05f;
            if(low>=b.min.y||b.size.y<.01f)return;
            float k=(b.max.y-low)/b.size.y,pivot=stone.transform.position.y;
            var s=stone.transform.localScale;var up=stone.transform.InverseTransformDirection(Vector3.up);
            // Stretch along whichever of the object's own axes stands upright.
            float ax=Mathf.Abs(up.x),ay=Mathf.Abs(up.y),az=Mathf.Abs(up.z);
            if(ax>ay&&ax>az)s.x*=k;else if(az>ay)s.z*=k;else s.y*=k;
            stone.transform.localScale=s;
            var at=stone.transform.position;at.y=b.max.y-(b.max.y-pivot)*k;stone.transform.position=at;
        }

        // shown: 0 nothing (missing), 1 the worn look, 2 finished. crooked turns a finished part a little.
        readonly Dictionary<int,(Vector3,Quaternion)> straight=new Dictionary<int,(Vector3,Quaternion)>();
        internal void Show(int i,int shown,bool crooked){
            bool worn=shown==1&&old[i];
            // A part with no worn model of its own looks the same worn as finished.
            done[i].SetActive(shown==2||shown==1&&!old[i]);
            if(old[i])old[i].SetActive(worn);
            var t=done[i].transform;
            if(!straight.TryGetValue(i,out var was))straight[i]=was=(t.localPosition,t.localRotation);
            if(!crooked){t.localPosition=was.Item1;t.localRotation=was.Item2;return;}
            float a=Valley.Hash01(i,281)-.5f,b=Valley.Hash01(i,282)-.5f;
            t.localPosition=was.Item1;t.localRotation=was.Item2;
            var middle=root.transform.TransformPoint(box[i].center);
            t.RotateAround(middle,root.transform.TransformDirection(new Vector3(b,a,1).normalized),(a<0?-1:1)*(3+4*Mathf.Abs(b)));
        }
        internal void Far(bool finishedNow){
            if(farFinished)farFinished.SetActive(finishedNow);
            if(farRuin)farRuin.SetActive(!finishedNow);
        }
        // The next parts to place, drawn pale gold where they will go. key: a number for this set; -1 none.
        internal void Outline(int key,List<int> which){
            if(key==outlineKey)return;
            outlineKey=key;
            if(outline)UnityEngine.Object.Destroy(outline);
            if(key<0||!ghost)return;
            outline=new GameObject("Outline");
            outline.transform.SetParent(root.transform,false);
            foreach(int i in which){
                var copy=UnityEngine.Object.Instantiate(done[i],done[i].transform.parent,false);
                copy.SetActive(true);
                copy.transform.SetParent(outline.transform,true);
                foreach(var c in copy.GetComponentsInChildren<Collider>(true))UnityEngine.Object.Destroy(c);
                foreach(var r in copy.GetComponentsInChildren<Renderer>(true)){
                    var all=new Material[r.sharedMaterials.Length];
                    for(int k=0;k<all.Length;k++)all[k]=ghost;
                    r.sharedMaterials=all;
                    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
        internal void Release(){
            if(root)UnityEngine.Object.Destroy(root);
            if(ghost)UnityEngine.Object.Destroy(ghost);
        }
    }
}
