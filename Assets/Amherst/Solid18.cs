using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Issue 118: parts of the town that stand still are ordinary MeshRenderers, so Unity's GPU Resident Drawer (on in
    // TownURP.asset) culls them and draws equal ones together. This file only makes and places the objects.
    //
    //   var part=Solid18.New?Solid18.Load(block.root.transform,"Poles",count,(home,i)=>...make number i...):null;
    //
    // The objects come a few each frame, in order, and go when the parent is destroyed. Until number i is made
    // (i>=part.Made) the old way still draws it. Made changes only before any other Update, so a thing is never
    // missing and never drawn twice within a frame.
    //
    // What the drawer accepts (InstanceCuller.cs, GPUResidentDrawerDebug.cs in render-pipelines.core 17.7): any mesh, with
    // a shader that has DOTS_INSTANCING_ON (URP/Lit does). Not accepted: a MaterialPropertyBlock, a cross-fading LODGroup,
    // OnBecameVisible and the like, an own sorting order. Changing a material's colour costs nothing;
    // changing a mesh, a material, enabled or active registers that one object again, so do it only on a real change.
    [DefaultExecutionOrder(-23000)]
    sealed class Solid18 : MonoBehaviour
    {
        public static bool New=>!Valley.Headless;

        // Makes object number "index" under "home" and returns it.
        public delegate GameObject Maker(Transform home,int index);

        const int PerFrame=16;                      // objects
        const double Milliseconds=.35;              // and never much longer than this
        static readonly long Slice=(long)(Milliseconds*.001*Stopwatch.Frequency);
        static readonly List<Part> queue=new List<Part>(64);
        static Solid18 crew;

        public sealed class Part
        {
            public readonly GameObject root;
            readonly Maker maker;
            readonly List<GameObject> made;
            bool waiting;
            internal Part(GameObject go,int count,Maker make){root=go;maker=make;made=new List<GameObject>(count);}
            public int Count{get;private set;}
            public int Made=>made.Count;
            public bool Done=>made.Count>=Count;
            // False once the part of town it stood in is gone.
            public bool Alive=>root;
            // More things were added at the end of the caller's list.
            public void Grow(int count){
                Count=count;
                if(waiting||Done||!root)return;
                waiting=true;queue.Add(this);
            }
            // One thing was taken out of the caller's list; later ones move up by one, as in a List.
            public void Remove(int index){
                Count--;
                if(index>=made.Count)return;
                Discard(made[index]);made.RemoveAt(index);
            }
            public GameObject this[int index]=>made[index];
            public void Release(){Discard(root);made.Clear();Count=0;}
            internal bool Step(){
                if(!root||Done){waiting=false;return false;}
                made.Add(maker(root.transform,made.Count));
                return true;
            }
        }

        // The parts of one kind by their 144 m cell. Those that went with their cell are let go when the next one loads.
        public sealed class Cells
        {
            readonly Dictionary<Vector2Int,Part> parts=new Dictionary<Vector2Int,Part>(64);
            readonly List<Vector2Int> gone=new List<Vector2Int>();
            // Null when the cell stands the old way.
            public Part this[Vector2Int cell]=>parts.TryGetValue(cell,out var part)&&part.Alive?part:null;
            public void Set(Vector2Int cell,Part part){
                foreach(var item in parts)if(!item.Value.Alive)gone.Add(item.Key);
                foreach(var key in gone)parts.Remove(key);
                gone.Clear();
                if(part!=null)parts[cell]=part;else parts.Remove(cell);
            }
        }

        // With no parent the caller releases the part itself.
        public static Part Load(Transform parent,string title,int count,Maker maker){
            if(!crew)crew=new GameObject("Solid parts").AddComponent<Solid18>();
            var go=new GameObject(title);
            go.transform.SetParent(parent?parent:crew.transform,false);
            var part=new Part(go,count,maker);
            part.Grow(count);
            return part;
        }

        void Update(){
            if(queue.Count==0)return;
            long end=Stopwatch.GetTimestamp()+Slice;
            for(int left=PerFrame;left>0&&queue.Count>0;){
                bool more;
                try{more=queue[0].Step();}
                // The part keeps its place in the old way for all that is not made.
                catch(Exception e){UnityEngine.Debug.LogException(e);queue.RemoveAt(0);continue;}
                if(!more){queue.RemoveAt(0);continue;}
                left--;
                if(Stopwatch.GetTimestamp()>=end)return;
            }
        }

        static void Discard(GameObject go){
            if(!go)return;
            go.SetActive(false);                    // Destroy waits for the end of the frame
            Destroy(go);
        }

        // One mesh with the settings a RenderParams draw has: no probes, camera motion only. Thin, far, small and
        // moving things only receive bounced light; pass bounces for a large one that gives light back.
        public static MeshRenderer Stand(Transform home,string title,Mesh mesh,Material material,in Matrix4x4 pose,
            ShadowCastingMode shadows,bool bounces=false){
            var go=new GameObject(title);
            go.transform.SetParent(home,false);
            if(Split(pose,out var turn,out var size,out var slant)){
                // A sheared pose needs two transforms: stretch, inside it a turn.
                var inner=new GameObject(title);
                inner.transform.SetParent(go.transform,false);
                inner.transform.localRotation=slant;
                Seat(go.transform,pose,turn,size);go=inner;
            }else Seat(go.transform,pose,turn,size);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=shadows;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
            return bounces?r:r.Unbounced();
        }
        static void Seat(Transform t,in Matrix4x4 pose,Quaternion turn,Vector3 size){
            t.SetPositionAndRotation(new Vector3(pose.m03,pose.m13,pose.m23),turn);t.localScale=size;
        }

        // Unity's LODGroup in metres: "near" up to nearTo, then "far" up to farTo, then nothing. Without "far" the
        // near one ends at nearTo. Infinity never ends. Each step blends into the next over the last eighth of its distance:
        // Unity's cross-fade by distance (manual, "LOD Group"); the GPU Resident Drawer has no animated one.
        // LODGroup goes by size on the screen, so a wider lens changes over nearer and a longer one later;
        // the metres are exact for the 58 degree lens of walking and of driving in town.
        const float Lens=58;
        static readonly LOD[] one=new LOD[1],two=new LOD[2];
        static readonly Renderer[] first=new Renderer[1],second=new Renderer[1];
        public static LODGroup Reach(GameObject go,Vector3 middle,float nearTo,Renderer near,float farTo=0,Renderer far=null){
            first[0]=near;
            var group=Reach(go,middle,nearTo,first,farTo,far);
            first[0]=null;
            return group;
        }
        public static LODGroup Reach(GameObject go,Vector3 middle,float nearTo,Renderer[] near,float farTo=0,Renderer far=null){
            var group=go.AddComponent<LODGroup>();
            var scale=go.transform.lossyScale;
            group.fadeMode=LODFadeMode.CrossFade;
            group.localReferencePoint=middle;
            group.size=1/Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z));     // one metre in the world
            second[0]=far;
            var steps=far?two:one;
            float until=Share(nearTo);
            steps[0]=new LOD(until,near){fadeTransitionWidth=Fade(until,1)};
            if(far){float end=Share(farTo);steps[1]=new LOD(end,second){fadeTransitionWidth=Fade(end,until)};}
            group.SetLODs(steps);
            second[0]=null;
            return group;
        }
        // Unity wants the width of the blend as a part of the step's own span of screen height.
        static float Fade(float end,float start)=>start>end?Mathf.Clamp01(end*(1/.88f-1)/(start-end)):0;
        // The share of the screen's height that one metre fills at this distance.
        internal static float Share(float metres)=>
            Mathf.Min(.99f,QualitySettings.lodBias/(2*metres*Mathf.Tan(Lens*.5f*Mathf.Deg2Rad)));

        // pose = turn * size * slant, by turning pairs of columns until all three are square to each other (one sided
        // Jacobi). True when the pose is sheared, so that slant is needed; otherwise turn and size say it all.
        internal static bool Split(in Matrix4x4 pose,out Quaternion turn,out Vector3 size,out Quaternion slant){
            Vector3 x=pose.GetColumn(0),y=pose.GetColumn(1),z=pose.GetColumn(2);
            Vector3 a=Vector3.right,b=Vector3.up,c=Vector3.forward;
            bool sheared=false;
            for(int sweep=0;sweep<12;sweep++){
                bool moved=Square(ref x,ref y,ref a,ref b);
                moved|=Square(ref x,ref z,ref a,ref c);
                moved|=Square(ref y,ref z,ref b,ref c);
                if(!moved)break;
                sheared=true;
            }
            turn=Quaternion.LookRotation(z,y);
            size=new Vector3(x.magnitude,y.magnitude,z.magnitude);
            if(Vector3.Dot(Vector3.Cross(y,z),x)<0)size.x=-size.x;             // mirrored
            slant=sheared?Quaternion.Inverse(Quaternion.LookRotation(c,b)):Quaternion.identity;
            return sheared;
        }
        static bool Square(ref Vector3 p,ref Vector3 q,ref Vector3 a,ref Vector3 b){
            float pp=p.sqrMagnitude,qq=q.sqrMagnitude,pq=Vector3.Dot(p,q);
            if(pq*pq<=1e-11f*pp*qq)return false;
            float h=(qq-pp)/(2*pq),t=(h<0?-1:1)/(Mathf.Abs(h)+Mathf.Sqrt(1+h*h)),c=1/Mathf.Sqrt(1+t*t),s=c*t;
            (p,q)=(c*p-s*q,s*p+c*q);
            (a,b)=(c*a-s*b,s*a+c*b);
            return true;
        }
    }
}
