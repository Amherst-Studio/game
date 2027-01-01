using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// A room as it stands in the world: read off the main thread, put up a piece a frame, shown only while the player is
// inside it. Materials and pictures are shared by all rooms and made once.
namespace Amherst
{
    sealed class Rooms19Live
    {
        public Rooms19Room room;
        public Doorway leaf;
        public PublicHall aperture;
        public string sign36;
        public Transform root,shell,people;
        public Task<Rooms19Part[]> reading;
        public Rooms19Part[] parts;
        public readonly List<Mesh> meshes=new List<Mesh>();
        public readonly List<Material> own=new List<Material>();
        public readonly List<Light> lamps=new List<Light>();
        public readonly List<Rooms19Guest> guests=new List<Rooms19Guest>();
        public readonly List<int> seats=new List<int>();     // the spots that are to be filled
        public ReflectionProbe probe;
        public Vector3 probeSize;
        public Material glow;
        public int step;                                     // how far the putting up has got
        public bool ready,failed;
        public float floorY,shotNight=99;
        public int shot=-1,shotAge;
        public Vector3 World(float x,float y,float z=0)=>root.TransformPoint(x,z,y);
    }

    static class Rooms19Look
    {
        static Material[] shared;
        static readonly Dictionary<string,Texture2D> pictures=new Dictionary<string,Texture2D>(32);
        static readonly Dictionary<string,ResourceRequest> asked=new Dictionary<string,ResourceRequest>(32);
        static readonly string[] Surfaces={"grain","boards","tile","tin","weave","stucco","brick","concrete"};
        static readonly string[] normals36=Array.ConvertAll(Surfaces,s=>s+"_normal");
        static readonly float[] Smooth={.45f,.82f,.62f,.9f,.35f,.42f,.5f,.7f,.4f,.1f,.15f,.18f,.3f,.3f,.25f,.35f,.95f,.97f,.5f};
        static readonly float[] Metallic={0,0,.85f,1,0,0,0,0,.1f,0,0,0,0,0,0,0,0,1,0};
        public static double Worst;             // ms, the longest single step of putting a room up
        public static string WorstStep="";

        // A picture that is there, or null while it is on its way.
        static Texture2D Picture(string name){
            if(pictures.TryGetValue(name,out var found))return found;
            if(!asked.TryGetValue(name,out var request))asked[name]=request=Resources.LoadAsync<Texture2D>("Rooms19/"+name);
            if(!request.isDone)return null;
            var t=request.asset as Texture2D;
            if(!t)throw new FileNotFoundException("Rooms19 picture missing: "+name);
            return pictures[name]=t;
        }
        static readonly string[] finishes36={"Glow","Clear","Solid","Surface"};
        static readonly Dictionary<string,Material> templates36=new(4);
        static readonly ResourceRequest[] requests36=new ResourceRequest[finishes36.Length];
        static Material Clone(string template){
            var source=templates36[template];
            if(!source)throw new FileNotFoundException("Rooms19 material missing: "+template);
            return new Material(source){enableInstancing=true};
        }
        static Color Linear(float v,float a=1){var c=new Color(v,v,v,1).gamma;c.a=a;return c;}
        static Material Of(int kind,Texture2D sheet){
            bool textured=kind>=Rooms19File.Grain&&kind<=Rooms19File.Concrete;
            var m=Clone(kind==Rooms19File.Glow?"Glow":kind==Rooms19File.Decal||kind==Rooms19File.Pane?"Clear":textured?"Surface":"Solid");
            m.name="Rooms19 "+kind;
            m.SetFloat("_Smoothness",Smooth[kind]);m.SetFloat("_Metallic",Metallic[kind]);
            m.SetFloat("_Cull",kind==Rooms19File.Leaf||kind==Rooms19File.Weave||kind==Rooms19File.Pane?0:2);
            if(textured){
                int index=kind-Rooms19File.Grain;
                m.SetTexture("_BaseMap",pictures[Surfaces[index]]);m.SetTexture("_BumpMap",pictures[normals36[index]]);
                m.EnableKeyword("_NORMALMAP");
                m.SetColor("_BaseColor",Linear(2));          // the grey map is stored half as large (pack.py)
            }else m.SetColor("_BaseColor",Color.white);
            if(sheet)m.SetTexture("_BaseMap",sheet);
            if(kind==Rooms19File.Decal)m.renderQueue=2990;
            if(kind==Rooms19File.Pane){m.SetColor("_BaseColor",new Color(1,1,1,.09f));m.renderQueue=3010;}
            return m;
        }
        // The first doorway used to start 18 textures and clone every finish in traffic.
        internal static System.Collections.IEnumerator Warm36(){
            if(shared!=null||!Rooms19Host.Live||Rooms19Host.Live.Count==0)yield break;
            while(true){
                bool done;
                try{done=Shared();}
                catch(Exception e){UnityEngine.Debug.LogException(e);yield break;}
                if(done)yield break;
                yield return null;
            }
        }
        static bool Shared(){
            if(shared!=null)return true;
            bool all=true;
            for(int i=0;i<finishes36.Length;i++){
                requests36[i]??=Resources.LoadAsync<Material>("Rooms19/"+finishes36[i]);
                all&=requests36[i].isDone;
            }
            for(int i=0;i<Surfaces.Length;i++){all&=Picture(Surfaces[i])!=null;all&=Picture(normals36[i])!=null;}
            all&=Picture("print")!=null;all&=Picture("decal")!=null;
            if(!all)return false;
            for(int i=0;i<finishes36.Length;i++)templates36[finishes36[i]]=requests36[i].asset as Material;
            var made=new Material[Rooms19File.Kinds];
            for(int k=0;k<made.Length;k++)
                if(k!=Rooms19File.Sign&&k!=Rooms19File.Glow)
                    made[k]=Of(k,k==Rooms19File.Print?pictures["print"]:k==Rooms19File.Decal?pictures["decal"]:null);
            shared=made;
            return true;
        }

        public static Rooms19Live Start(Rooms19Room room,float floorY,Transform parent){
            var live=new Rooms19Live{room=room,floorY=floorY,sign36="sign_"+room.name};
            var root=new GameObject("Room "+room.name).transform;
            root.SetParent(parent,false);
            root.SetPositionAndRotation(new Vector3(room.x,floorY,-room.y),Quaternion.Euler(0,room.heading,0));
            live.root=root;
            live.shell=new GameObject("Shell").transform;live.shell.SetParent(root,false);
            live.people=new GameObject("People").transform;live.people.SetParent(root,false);
            root.gameObject.SetActive(false);
            var path=Path.Combine(Application.streamingAssetsPath,"Rooms19",room.name+".bin");
            live.reading=Task.Run(()=>Rooms19File.Read(path));
            return live;
        }

        // One piece of work. Returns true when the room is complete (the people come after, Rooms19Folk.cs).
        public static bool Step(Rooms19Live live){
            if(live.ready)return true;
            if(live.parts==null){
                if(!live.reading.IsCompleted)return false;
                if(live.reading.IsFaulted)throw live.reading.Exception;
                live.parts=live.reading.Result;live.reading=null;
                return false;
            }
            long clock=Stopwatch.GetTimestamp();
            string did;
            if(!Shared()){Note(clock,"materials");return false;}
            var sign=Picture(live.sign36);
            if(!sign)return false;
            if(live.step<live.parts.Length){
                Put(live,live.parts[live.step],sign);
                did="part";
                live.parts[live.step]=null;
            }else if(live.step<live.parts.Length+live.room.lights.Length){
                Lamp(live,live.room.lights[live.step-live.parts.Length]);
                did="lamp";
            }else{
                Probe(live);
                live.ready=true;
                did="probe";
            }
            live.step++;
            Note(clock,did);
            return live.ready;
        }
        static void Note(long clock,string what){
            double ms=(Stopwatch.GetTimestamp()-clock)*1000.0/Stopwatch.Frequency;
            if(ms>Worst){Worst=ms;WorstStep=what;}
        }
        static void Put(Rooms19Live live,Rooms19Part part,Texture2D sign){
            int kind=part.kind;
            var mesh=new Mesh{name=live.room.name+" "+kind,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            const MeshUpdateFlags quick=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertexBufferParams(part.vertices.Length,Rooms19Vertex.Layout);
            mesh.SetVertexBufferData(part.vertices,0,0,part.vertices.Length,0,quick);
            mesh.SetIndexBufferParams(part.indices.Length,IndexFormat.UInt32);
            mesh.SetIndexBufferData(part.indices,0,0,part.indices.Length,quick);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,part.indices.Length){bounds=part.bounds,vertexCount=part.vertices.Length},quick);
            mesh.bounds=part.bounds;
            if(kind>=Rooms19File.Grain&&kind<=Rooms19File.Decal)mesh.SetMipMetrics();
            mesh.UploadMeshData(true);
            live.meshes.Add(mesh);
            var go=new GameObject("Part "+kind);
            go.transform.SetParent(live.shell,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>().Unbounced();
            Material m;
            if(kind==Rooms19File.Sign){m=Of(kind,sign);live.own.Add(m);}
            else if(kind==Rooms19File.Glow){m=live.glow=Of(kind,null);live.own.Add(m);}
            else m=shared[kind];
            r.sharedMaterial=m;
            bool clear=kind==Rooms19File.Decal||kind==Rooms19File.Pane||kind==Rooms19File.Glow;
            r.shadowCastingMode=clear?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
            r.receiveShadows=kind!=Rooms19File.Glow;
            r.lightProbeUsage=LightProbeUsage.BlendProbes;
        }
        // The lamps are as bright on screen at noon as at night: they light a room, and the eye indoors is its own.
        static void Lamp(Rooms19Live live,Rooms19Lamp l){
            var go=new GameObject("Lamp");
            go.transform.SetParent(live.shell,false);
            go.transform.localPosition=new Vector3(l.x,l.z,l.y);
            var light=go.AddComponent<Light>().TownLight();
            light.type=LightType.Point;
            if(l.cone>0){
                light.type=LightType.Spot;light.spotAngle=Mathf.Min(170,l.cone*1.2f);light.innerSpotAngle=l.cone*.5f;
                var aim=l.aim!=null&&l.aim.Length==3?new Vector3(l.aim[0],l.aim[2],l.aim[1]):new Vector3(l.x,0,l.y);
                go.transform.localRotation=Quaternion.LookRotation(aim-go.transform.localPosition);
            }
            light.color=new Color(l.r,l.g,l.b);
            light.range=l.range;
            light.intensity=1.1f*l.lumen/1000f;
            light.shadows=LightShadows.None;             // the project's URP asset has no shadows for lamps
            light.renderMode=LightRenderMode.ForcePixel;
            live.lamps.Add(light);
        }
        static void Probe(Rooms19Live live){
            var room=live.room;
            float x0=1e9f,x1=-1e9f,y0=1e9f,y1=-1e9f;
            for(int i=0;i<room.outline.Length;i+=2){
                x0=Mathf.Min(x0,room.outline[i]);x1=Mathf.Max(x1,room.outline[i]);
                y0=Mathf.Min(y0,room.outline[i+1]);y1=Mathf.Max(y1,room.outline[i+1]);
            }
            if(!Valley.Headless)InteriorVolume.Room(live,x0,x1,y0,y1);
            var go=new GameObject("Probe");
            go.transform.SetParent(live.shell,false);
            float eye=Mathf.Min(1.5f,room.height*.55f);
            var middle=new Vector3((x0+x1)*.5f,eye,(y0+y1)*.5f);
            go.transform.localPosition=middle;
            var probe=go.AddComponent<ReflectionProbe>();
            probe.mode=ReflectionProbeMode.Realtime;
            probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution=128;probe.hdr=true;
            probe.clearFlags=ReflectionProbeClearFlags.Skybox;
            probe.cullingMask=~(1<<8);
            probe.nearClipPlane=.05f;probe.farClipPlane=40;
            probe.boxProjection=true;
            probe.importance=20;
            probe.center=Vector3.zero;
            // The box is in world axes, so it is the room's size turned with it.
            float a=room.heading*Mathf.Deg2Rad,c=Mathf.Abs(Mathf.Cos(a)),s=Mathf.Abs(Mathf.Sin(a)),w=x1-x0+.2f,d=y1-y0+.2f;
            probe.size=Vector3.one*.01f;                  // too small to touch anything until it has its picture
            live.probe=probe;
            live.probeSize=new Vector3(w*c+d*s,room.height+.4f,w*s+d*c);
        }

        // While inside, once a frame.
        public static void Tend(Rooms19Live live){
            float night=Valley.Night;
            if(live.glow)live.glow.SetColor("_BaseColor",Linear(Mathf.Lerp(1.15f,1.55f,night)));
            var probe=live.probe;
            if(!probe)return;
            if(live.shot>=0){
                if(probe.IsFinishedRendering(live.shot)){
                    probe.size=live.probeSize;
                    live.shot=-1;
                }else if(++live.shotAge>300)live.shot=-1;
            }else if(Mathf.Abs(night-live.shotNight)>.25f){
                live.shotNight=night;live.shotAge=0;
                live.shot=probe.RenderProbe();
            }
        }

        // A mesh without a room, seen from the street (Store30's front): a part a call.
        public static void Stand(Rooms19Live live){
            if(live.parts==null){
                if(!live.reading.IsCompleted)return;
                if(live.reading.IsFaulted)throw live.reading.Exception;
                live.parts=live.reading.Result;live.reading=null;
                return;
            }
            if(!Shared())return;
            if(live.step<live.parts.Length){Put(live,live.parts[live.step],null);live.parts[live.step++]=null;return;}
            live.root.gameObject.SetActive(true);
            live.ready=true;
        }
        public static void Lit(Rooms19Live live){
            if(!live.glow||Mathf.Abs(Valley.Night-live.shotNight)<.05f)return;
            live.shotNight=Valley.Night;
            live.glow.SetColor("_BaseColor",Linear(Mathf.Lerp(.9f,1.6f,live.shotNight)));
        }

        public static void Drop(Rooms19Live live){
            foreach(var m in live.meshes)Object.Destroy(m);
            foreach(var m in live.own)Object.Destroy(m);
            if(live.root)Object.Destroy(live.root.gameObject);
        }
        public static void Release(){
            if(shared!=null)foreach(var m in shared)if(m)Object.Destroy(m);
            shared=null;pictures.Clear();asked.Clear();templates36.Clear();
            Array.Clear(requests36,0,requests36.Length);
        }
    }
}
