using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;

namespace Amherst
{
    // Player panels share a lattice. Traffic copies have their own queue.
    public sealed partial class Homecoming
    {
        sealed class Crash8Part {
            public MeshFilter filter;public MeshRenderer view;
            internal Vector4[] dent184UV;
            internal int[] dent184Opposite;
            internal int dent177Start;
            internal Mesh dent177Back;
            internal Material[] dent184Broken;
            public Mesh stock,copy;
            public Vector3[] rest,off,work,normals,flat,scratch;
            public int[] triangles,whole,dead;
            public Matrix4x4 toBody,fromBody;
            public Material[] materials;
            public Bounds bounds,local;
            public bool paint,lens,glass,moved,dirty,split;
        }
        // Triangles laid just proud of the body: scrapes and cracks.
        sealed class Crash8Layer {
            public readonly List<Vector3> points=new List<Vector3>(),normals=new List<Vector3>();
            public readonly List<Vector2> uv=new List<Vector2>();
            public readonly List<int> indices=new List<int>();
            public bool dirty;
            public GameObject go;public Mesh mesh;
            internal Mesh dent187Back;
            internal MeshFilter dent187Filter;
            public void Clear(){points.Clear();normals.Clear();uv.Clear();indices.Clear();dirty=true;}
        }
        sealed class Crash8Shape_ {
            public readonly List<Crash8Part> parts=new List<Crash8Part>();
            public readonly Crash8Layer scratch=new Crash8Layer(),screen=new Crash8Layer(),lamp=new Crash8Layer();
            internal Task dent177Weld;
            internal Dent177Frame dent177;
            public Transform root;
            public float deepest;
            public int hits;
            public bool brokenLeft,brokenRight,screenBroken,gt;
            internal bool dent187Left,dent187Right;
            internal bool dent187Screen,dent187Rebend;
            internal int dent187Hits;
            internal float dent187Depth;
            public Vector3 screenAt;
            internal readonly Pane80 pane80=new Pane80();
        }
        struct Crash8Blow { public int which;public Vector3 centre,inward,slide;public float dv;public bool scrape;internal bool dent193Warm; }
        sealed class Crash8Fold {
            public Mesh mesh;public int slot;
            public Vector3[] rest,verts,normals;public int[] triangles;
            public Vector3 centre,inward;public float push,seed;
        }
        readonly Crash8Shape_[] crash8Bodies=new Crash8Shape_[2];
        readonly Queue<Crash8Blow> crash8Blows=new Queue<Crash8Blow>();
        readonly Queue<Crash8Fold> crash8Folds=new Queue<Crash8Fold>();
        readonly Vector3[][] crash8FleetRest=new Vector3[Crash8Slots][];
        Task crash8Task;
        Crash8Shape_ crash8Busy;
        Crash8Fold crash8Folding;
        Crash8Blow crash8Scraping;
        bool crash8ScrapeQueued;
        int crash8Upload;
        Material crash8CrackInk,crash8DeadLamp;
        Texture2D crash8Cracks;
        const float Crash8MaxDent=.32f;
        int crash8Dents;                  // dented traffic copies alive
        int crash8DentHits;double crash8DentWorst;   // worst main-thread cost added to one frame
        readonly Stopwatch crash8Watch_=new Stopwatch();

        Transform Crash8BodyRoot(int which)=>which==1?coupe:concept;
        Crash8Shape_ Crash8Prepare(int which){
            if(crash8Bodies[which]!=null)return crash8Bodies[which];
            var made=crash8Bodies[which]=new Crash8Shape_{gt=which==0};
            var source=new Dictionary<string,Mesh>();
            void Read(string name){foreach(var item in ImportMesh.Read(name))source[item.mesh.name]=item.mesh;}
            if(which==1)Read("Afterhours/Cars/Coupe");
            else{Read("Roadster");Read("Afterhours/Cars/GTTrim");}
            var paintA=which==1?(coachwork.TryGetValue(14,out var p14)?p14:null):(finish.TryGetValue(11,out var p11)?p11:null);
            Material paintB=which==1&&coachwork.TryGetValue(1,out var p1)?p1:null,paintC=which==1&&coachwork.TryGetValue(20,out var p20)?p20:null;
            Material lens=null;
            if(which==1)coachwork.TryGetValue(4,out lens);else finish.TryGetValue(14,out lens);
            Crash8Inked();
            var root=Crash8BodyRoot(which);made.root=root;
            void Add(Transform body,MeshFilter filter){
                var view=filter.GetComponent<MeshRenderer>();
                if(view==null||filter.sharedMesh==null)return;
                Mesh copy;
                var stock=filter.sharedMesh;
                if(source.TryGetValue(stock.name,out var fresh)){copy=fresh;source.Remove(stock.name);}
                else if(stock.isReadable)copy=Instantiate(stock);
                else return;
                var part=new Crash8Part{filter=filter,view=view,stock=stock,copy=copy,rest=copy.vertices,flat=copy.normals,triangles=copy.GetTriangles(0),
                    toBody=body.worldToLocalMatrix*filter.transform.localToWorldMatrix,materials=view.sharedMaterials};
                part.fromBody=part.toBody.inverse;
                part.off=new Vector3[part.rest.Length];part.work=(Vector3[])part.rest.Clone();part.normals=(Vector3[])part.flat.Clone();
                part.scratch=new Vector3[part.rest.Length];
                var box=new Bounds(part.toBody.MultiplyPoint3x4(part.rest[0]),Vector3.zero);
                foreach(var v in part.rest)box.Encapsulate(part.toBody.MultiplyPoint3x4(v));
                part.bounds=box;part.local=copy.bounds;
                var m=view.sharedMaterial;
                part.paint=m!=null&&(m==paintA||m==paintB||m==paintC);
                part.lens=m!=null&&m==lens&&box.max.z>1.5f;
                if(part.lens)part.dent184Broken=new[]{part.materials[0],crash8DeadLamp};
                part.glass=m!=null&&m==windshield;
                if(part.glass)SamplePane80(made.pane80,part.rest,part.triangles,part.toBody);
                part.copy.name=stock.name;
                // Buffers exist before the first hit, so the swap costs nothing then.
                copy.MarkDynamic();Dent177Streams(part);copy.UploadMeshData(false);
                // Doors18 finds the panel cuts by the stock mesh name.
                part.dent177Back=Instantiate(copy);part.dent177Back.name=stock.name;part.dent177Back.MarkDynamic();
                made.parts.Add(part);
            }
            foreach(Transform child in root){
                var filter=child.GetComponent<MeshFilter>();
                if(filter!=null)Add(root,filter);
            }
            if(which==0&&gtLamps!=null)foreach(Transform child in gtLamps){
                var filter=child.GetComponent<MeshFilter>();
                if(filter!=null)Add(gtLamps,filter);
            }
            // Whatever was read but not on the body (wheels, steering wheel) is not kept.
            foreach(var rest in source.Values)Destroy(rest);
            Crash8Cover(made.scratch,root,"Crash8 scrapes",Car10Ink(made));
            Crash8Cover(made.screen,root,"Crash8 windscreen cracks",crash8CrackInk);
            Crash8Cover(made.lamp,root,"Crash8 lamp cracks",crash8CrackInk);
            made.screen.dent187Back=Instantiate(made.screen.mesh);
            made.lamp.dent187Back=Instantiate(made.lamp.mesh);
            int verts=0;foreach(var part in made.parts)verts+=part.rest.Length;
            UnityEngine.Debug.Log($"AMHERST crash body {(which==1?"coupe":"GT")}: {made.parts.Count} parts, {verts} vertices can dent");
            made.dent177=new Dent177Frame(made,verts);
            made.dent177Weld=Task.Run(()=>made.dent177.Weld(made));
            return made;
        }
        void Crash8Cover(Crash8Layer layer,Transform root,string name,Material ink){
            layer.mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            layer.mesh.MarkDynamic();
            layer.go=new GameObject(name){layer=8};
            layer.go.transform.SetParent(root,false);
            layer.dent187Filter=layer.go.AddComponent<MeshFilter>();
            layer.dent187Filter.sharedMesh=layer.mesh;
            var view=layer.go.AddComponent<MeshRenderer>().Unbounced();
            view.sharedMaterial=ink;
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            layer.go.SetActive(false);
        }

        // ---- what a hit asks for ----
        // point and normal in world space; dv is the speed the hit took off.
        readonly uint[] coop29Dents=new uint[2];
        void Crash8Dent(Vector3 point,Vector3 normal,float dv){
            if(Valley.Headless)return;
            crash8Watch_.Restart();
            var back=Quaternion.Inverse(chassis.rotation);
            Crash8DentOther(point,normal,dv);
            if(dv>=2.5f&&!FleetOwn78&&!street13Other&&!missions13Lent){
                int which=touring?1:0;
                Crash8Prepare(which);
                var local=back*(point-chassis.position);
                if(crash8Blows.Count<8)crash8Blows.Enqueue(new Crash8Blow{which=which,centre=local,inward=(back*normal).normalized,dv=dv});
                crash8DentHits++;
            }
            Crash8Cost();
        }
        // Metal dragged along something: paint comes off, no dent. Called by the spark pass.
        void Crash8Scar(Vector3 point,Vector3 slide){
            if(FleetOwn78||street13Other||missions13Lent||crash8Bodies[touring?1:0]==null)return;
            var back=Quaternion.Inverse(chassis.rotation);
            crash8Scraping=new Crash8Blow{which=touring?1:0,centre=back*(point-chassis.position),slide=back*slide*.03f,scrape=true};
            crash8ScrapeQueued=true;
        }
        void Crash8Cost(){
            if(dent177Frame!=Time.frameCount){dent177Frame=Time.frameCount;dent177Cost=0;}
            dent177Cost+=crash8Watch_.Elapsed.TotalMilliseconds;
            crash8DentWorst=Math.Max(crash8DentWorst,dent177Cost);
        }

        void Crash8DamageTick(){
            if(crash8Task==null&&!dent177Scheduled&&crash8Folds.Count==0&&crash8Blows.Count==0&&!crash8ScrapeQueued)return;
            crash8Watch_.Restart();
            try{Dent177Tick();}finally{Crash8Cost();}
        }
        void Dent177Tick(){
            if(crash8Busy!=null&&!dent177Discard&&crash8Upload<=crash8Busy.parts.Count+2
                &&!dent177Hit.dent193Warm&&!Dent187Current(crash8Busy.gt?0:1))dent177Discard=true;
            if(dent177Scheduled){
                if(!dent177Job.IsCompleted)return;
                long dent184Start=Stopwatch.GetTimestamp();
                dent177Job.Complete();dent177Scheduled=false;
                if(dent177Discard){Dent187Drop();return;}
                crash8Busy.dent177.steel.bend=crash8Busy.dent177.solver.result[0];
                crash8Busy.dent177.solver.offsets.CopyTo(crash8Busy.dent177.travel);
                Dent177Worker(crash8Busy,dent177Hit);
                Dent184Time(8,dent184Start);
                return;
            }
            if(crash8Task!=null){
                if(!crash8Task.IsCompleted)return;
                if(crash8Task.IsFaulted){
                    UnityEngine.Debug.LogException(crash8Task.Exception);
                    crash8Task=null;crash8Busy=null;crash8Folding=null;dent177Discard=false;
                    return;
                }
                if(dent177Discard){Dent187Drop();return;}
                double used=dent177Frame==Time.frameCount?dent177Cost:0;
                while(!Crash8UploadNext()){
                    if(crash8Busy!=null&&crash8Upload>crash8Busy.parts.Count)break;
                    if(used+crash8Watch_.Elapsed.TotalMilliseconds>.48)break;
                }
                return;
            }
            if(crash8Folds.Count>0){
                var fold=crash8Folding=crash8Folds.Dequeue();
                crash8Upload=0;
                crash8Task=Task.Run(()=>Crash8Crumple(fold));
            }else if(crash8Blows.Count>0||crash8ScrapeQueued){
                var next=crash8Blows.Count>0?crash8Blows.Peek():crash8Scraping;
                if(!next.dent193Warm&&!Dent187Current(next.which)){
                    if(crash8Blows.Count>0)crash8Blows.Dequeue();
                    else crash8ScrapeQueued=false;
                    return;
                }
                var weld=crash8Bodies[next.which]?.dent177Weld;
                if(weld!=null&&!weld.IsCompleted)return;
                weld?.GetAwaiter().GetResult();
                Crash8Blow blow;
                if(crash8Blows.Count>0)blow=crash8Blows.Dequeue();
                else{blow=crash8Scraping;crash8ScrapeQueued=false;}
                var body=crash8Busy=crash8Bodies[blow.which];
                if(body==null)return;
                crash8Upload=0;
                dent177Cursor=0;
                dent177Hit=blow;
                if(blow.scrape)Dent177Worker(body,blow);
                else {long start=Stopwatch.GetTimestamp();Dent177Schedule(body,blow);Dent184Time(7,start);}
            }
        }
        bool Dent187Current(int which)=>!FleetOwn78&&!street13Other&&!missions13Lent&&which==(touring?1:0);

        void Dent187Drop(){
            var body=crash8Busy;
            crash8Task=null;crash8Busy=null;dent177Discard=false;
            dent177Cursor=crash8Upload=0;
            var frame=body.dent177;
            if(frame.reset){frame.clear=true;return;}
            // A car switch keeps the last visible dent. Only a scrape needs the old
            // sheet rebuilt, since a hit bends the entire sheet anyway.
            body.brokenLeft=body.dent187Left;body.brokenRight=body.dent187Right;
            body.screenBroken=body.dent187Screen;
            body.deepest=body.dent187Depth;body.hits=body.dent187Hits;
            frame.clear=body.hits==0;
            if(!dent177Hit.scrape){
                if(frame.clear){
                    Array.Clear(frame.travel,0,frame.travel.Length);
                    frame.steel.bend=default;
                }else{
                    frame.solver.offsets.CopyFrom(frame.dent187Travel);
                    frame.dent187Travel.CopyTo(frame.travel,0);
                    frame.steel.bend=frame.dent187Bend;
                }
                body.dent187Rebend=true;
            }
            foreach(var part in body.parts){
                if(!part.split)continue;
                part.split=false;
                if(part.dent177Back.subMeshCount==1)continue;
                part.dent177Back.subMeshCount=1;
                part.dent177Back.SetTriangles(part.triangles,0,false);
            }
            body.screen.dirty=body.lamp.dirty=body.scratch.dirty=false;
            var sheet=car10Sheets[body.gt?0:1];
            if(sheet!=null&&sheet.fresh){
                if(body.scratch.go.activeSelf)sheet.picture.GetRawTextureData<Color32>().CopyTo(sheet.pixels);
                else sheet.Wipe();
                sheet.fresh=false;
            }
        }

        // Returns true when nothing is left to upload.
        bool Crash8UploadNext(){
            if(crash8Folding!=null){
                var fold=crash8Folding;
                // The car may have been released while the worker ran.
                if(fold.mesh!=null){fold.mesh.SetVertices(fold.verts);fold.mesh.SetNormals(fold.normals);fold.mesh.RecalculateBounds();}
                crash8Folding=null;crash8Task=null;
                return true;
            }
            var body=crash8Busy;
            while(crash8Upload<body.parts.Count){
                var part=body.parts[crash8Upload++];
                if(!part.dirty)continue;
                if(!Dent177Upload(part)){crash8Upload--;return false;}
                if(part.split){
                    var mesh=part.dent177Back;
                    long start=Stopwatch.GetTimestamp();
                    mesh.subMeshCount=2;
                    mesh.SetTriangles(part.whole,0,false);mesh.SetTriangles(part.dead,1,false);
                    Dent184Time(6,start);
                }
                return false;
            }
            while(crash8Upload<body.parts.Count+2){
                var layer=crash8Upload++==body.parts.Count?body.screen:body.lamp;
                if(!layer.dirty||layer.indices.Count==0)continue;
                long cracks=Stopwatch.GetTimestamp();
                Dent187Fill(layer,layer.dent187Back);
                Dent184Time(11,cracks);
                return false;
            }
            if(crash8Upload==body.parts.Count+2){
                crash8Upload++;
                Dent187Publish(body);
                return false;
            }
            if(crash8Upload==body.parts.Count+3){
                crash8Upload++;
                long atlas=Stopwatch.GetTimestamp();
                bool fresh=Car10Upload(body);
                Dent184Time(9,atlas);
                if(fresh)return false;
            }
            long lay=Stopwatch.GetTimestamp();
            if(Crash8Lay(body.scratch)){Dent184Time(10,lay);return false;}
            crash8Busy=null;crash8Task=null;
            return true;
        }
        void Dent187Publish(Crash8Shape_ body){
            // No budget break between welded panels.
            long swap=Stopwatch.GetTimestamp();
            foreach(var part in body.parts){
                if(!part.dirty)continue;
                part.dirty=false;
                (part.copy,part.dent177Back)=(part.dent177Back,part.copy);
                part.copy.bounds=part.local;
                part.moved=true;part.filter.sharedMesh=part.copy;
                if(!part.split)continue;
                part.split=false;
                part.view.sharedMaterials=part.dent184Broken;
                LifeFx82("fx.glass",part.view.bounds.center,.35f,1.16f);
            }
            body.dent187Left=body.brokenLeft;body.dent187Right=body.brokenRight;
            body.dent187Screen=body.screenBroken;
            body.dent187Hits=body.hits;body.dent187Depth=body.deepest;
            if(!dent177Hit.scrape){
                var local=dent177Hit.centre;
                int which=dent177Hit.which;
                int shift=(Mathf.Abs(local.z)>1.35f?(local.z>0?0:1):local.x<0?2:3)*8;
                uint depth=(uint)Mathf.Max(1,Mathf.RoundToInt(255*Crash8Push(dent177Hit.dv)/Crash8MaxDent));
                if(depth>((coop29Dents[which]>>shift)&255))coop29Dents[which]=(coop29Dents[which]&~(255u<<shift))|(depth<<shift);
            }
            Crash8Lay(body.screen);Crash8Lay(body.lamp);
            Dent184Time(5,swap);
        }
        static bool Crash8Lay(Crash8Layer layer){
            if(!layer.dirty)return false;
            layer.dirty=false;
            if(layer.indices.Count==0){layer.go.SetActive(false);return true;}
            if(layer.dent187Back!=null){
                (layer.mesh,layer.dent187Back)=(layer.dent187Back,layer.mesh);
                layer.dent187Filter.sharedMesh=layer.mesh;
            }else Dent187Fill(layer,layer.mesh);
            layer.go.SetActive(true);
            return true;
        }
        static void Dent187Fill(Crash8Layer layer,Mesh mesh){
            mesh.Clear();
            mesh.SetVertices(layer.points);mesh.SetNormals(layer.normals);mesh.SetUVs(0,layer.uv);
            mesh.SetTriangles(layer.indices,0);
            mesh.RecalculateBounds();
        }

        // ---- worker thread: no Unity objects from here to Crash8Lamps ----
        const float Crash8FlankMost=.11f,Crash8WheelKeep=.41f;
        static float Crash8Axle(Vector3 p,bool gt,out float axle){
            float front=gt?1.486f:1.325f,rear=-1.32f,y=p.y-.37f;
            float a=(p.z-front)*(p.z-front)+y*y,b=(p.z-rear)*(p.z-rear)+y*y;
            axle=a<b?front:rear;
            return Mathf.Sqrt(Mathf.Min(a,b));
        }
        // The new total offset of one vertex, in body space, held to what a side can take.
        static Vector3 Crash8Hold(Vector3 rest,Vector3 now,bool gt){
            if(Mathf.Abs(rest.x)>.5f){
                // Flank: between the noses. Frontal hits move it along the car, which is left alone.
                if(Mathf.Abs(rest.z)<1.65f){
                    const float most=Crash8FlankMost;
                    now.x=Mathf.Clamp(now.x,-most,most);
                }
                if(rest.y<.9f){
                    float before=Crash8Axle(rest,gt,out float axle);
                    var at=rest+now;
                    float y=at.y-.37f,z=at.z-axle,d=Mathf.Sqrt(y*y+z*z);
                    if(before>=Crash8WheelKeep&&d<Crash8WheelKeep&&d>.001f){
                        float k=Crash8WheelKeep/d;
                        now.y=.37f+y*k-rest.y;now.z=axle+z*k-rest.z;
                    }
                }
            }
            return now;
        }
        static float Crash8Noise(float a,float b){
            float s=Mathf.Sin(a*12.9898f+b*78.233f)*43758.547f;
            return s-Mathf.Floor(s);
        }
        // Flat triangles about a hand across, each tilted its own way: -1..1.
        static float Crash8Facet(float u,float v,float seed){
            float x=(u*.83f-v*.56f)/.23f,y=(u*.56f+v*.83f)/.23f;
            int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);
            float fx=x-i,fy=y-j;
            float At(int a,int b)=>Crash8Noise(a*1.31f+seed,b*2.17f-seed)*2-1;
            if(fx+fy<1){float o=At(i,j);return o+(At(i+1,j)-o)*fx+(At(i,j+1)-o)*fy;}
            float far=At(i+1,j+1);
            return far+(At(i,j+1)-far)*(1-fx)+(At(i+1,j)-far)*(1-fy);
        }
        // A faceted field: flat pieces that meet in a few straight fold lines.
        struct Crash8Creases {
            Vector2 a,b,c;float oa,ob,oc,size;
            public Crash8Creases(float seed,float size){
                this.size=size;
                float t=Crash8Noise(seed,1)*6.28f;
                a=new Vector2(Mathf.Cos(t),Mathf.Sin(t));
                t+=1.1f+Crash8Noise(seed,2)*.7f;b=new Vector2(Mathf.Cos(t),Mathf.Sin(t));
                t+=1.0f+Crash8Noise(seed,3)*.8f;c=new Vector2(Mathf.Cos(t),Mathf.Sin(t));
                oa=(Crash8Noise(seed,4)-.5f)*.5f;ob=(Crash8Noise(seed,5)-.5f)*.6f;oc=(Crash8Noise(seed,6)-.5f)*.7f;
            }
            public float At(float u,float v){
                float x=u/size,y=v/size;
                float h=Mathf.Abs(x*a.x+y*a.y-oa)*1.8f-Mathf.Abs(x*b.x+y*b.y-ob)*2.1f+Mathf.Abs(x*c.x+y*c.y-oc)*1.1f-.25f;
                return Mathf.Clamp(h,-1,1);
            }
        }
        // Preserve the four approximate guest depths.
        static float Crash8Push(float dv)=>Mathf.Clamp((dv-5.2f)*.0125f,0,Crash8MaxDent);

        void Crash8Work(Crash8Shape_ body,Crash8Blow blow){
            Car10Mark(body,blow);
            if(blow.scrape){
                if(body.dent187Rebend){
                    body.dent177.Bend(body);
                    foreach(var part in body.parts)if(part.dirty){
                        Crash8Normals(part);part.dirty=false;
                    }
                    body.dent187Rebend=false;
                }
                Car10Coat(body);return;
            }
            body.dent187Rebend=false;
            var n=blow.inward;
            float dv=blow.dv;
            var centre=blow.centre;
            body.hits++;
            body.dent177.Bend(body);
            // A hard hit on a front corner takes the lamp with it.
            if(dv>11&&centre.z>1.45f&&n.z<-.3f){
                if(centre.x>-.45f)body.brokenRight=true;
                if(centre.x<.45f)body.brokenLeft=true;
            }
            if(body.brokenLeft||body.brokenRight)Crash8Lamps(body);
            foreach(var part in body.parts)if(part.dirty)Crash8Normals(part);
            Car10Coat(body);
            if(dv>13&&centre.z>.2f&&!body.screenBroken){
                body.screenBroken=true;
                body.screenAt=new Vector3(Mathf.Clamp(centre.x*.6f+.12f,-.45f,.45f),.98f,0);
            }
            if(body.screenBroken)Crash8Screen(body);
        }
        // Area-weighted normals of the folded sheet; the modelled ones where nothing moved.
        static void Crash8Normals(Crash8Part part){
            var sum=part.scratch;
            Array.Clear(sum,0,sum.Length);
            var tri=part.triangles;var w=part.work;
            var uv=part.dent184UV;
            if(part.paint)for(int i=0;i<w.Length;i++){
                uv[i].z=Mathf.Clamp01((part.toBody.MultiplyVector(part.off[i]).magnitude-.026f)*8);
                uv[i].w=0;
            }
            for(int t=0;t<tri.Length;t+=3){
                int a=tri[t],b=tri[t+1],c=tri[t+2];
                var face=Vector3.Cross(w[b]-w[a],w[c]-w[a]);
                // Compare the two faces of each edge, independent of triangle order.
                if(part.paint&&face.sqrMagnitude>1e-18f){
                    for(int k=t;k<t+3;k++){
                        int opposite=part.dent184Opposite[k];
                        if(opposite<0)continue;
                        int i=tri[k],j=tri[k==t+2?t:k+1];
                        var other=Vector3.Cross(w[opposite]-w[i],w[j]-w[i]);
                        float dot=Vector3.Dot(face,other);
                        if(dot<0||dot*dot<.75f*face.sqrMagnitude*other.sqrMagnitude)
                            uv[i].w=uv[j].w=-1;
                    }
                }
                sum[a]+=face;sum[b]+=face;sum[c]+=face;
            }
            var lo=w[0];var hi=w[0];
            for(int i=0;i<w.Length;i++){
                lo=Vector3.Min(lo,w[i]);hi=Vector3.Max(hi,w[i]);
                float m=part.off[i].sqrMagnitude;
                if(m<4e-6f){part.normals[i]=part.flat[i];continue;}
                var fresh=sum[i].sqrMagnitude>1e-16f?sum[i]/Mathf.Sqrt(sum[i].sqrMagnitude):part.flat[i];
                // Keep the outside out on sheets the model winds the other way.
                if(Vector3.Dot(fresh,part.flat[i])<-.6f)fresh=-fresh;
                part.normals[i]=Vector3.Lerp(part.flat[i],fresh,Mathf.Sqrt(m)/.008f).normalized;
            }
            if(part.paint){
                // Reuse the face sums so triangle order cannot steer the smoothing.
                var normals=part.normals;
                Array.Copy(normals,sum,w.Length);
                for(int t=0;t<tri.Length;t+=3){
                    int a=tri[t],b=tri[t+1],c=tri[t+2];
                    if(uv[a].z+uv[b].z+uv[c].z<=0)continue;
                    float ab=(w[a]-w[b]).sqrMagnitude,bc=(w[b]-w[c]).sqrMagnitude,ca=(w[c]-w[a]).sqrMagnitude;
                    if(bc>ab&&bc>=ca)(a,b,c)=(b,c,a);
                    else if(ca>ab)(a,b,c)=(c,a,b);
                    var edge=w[b]-w[a];
                    float length2=edge.sqrMagnitude;
                    if(length2*length2<=36*Vector3.Cross(edge,w[c]-w[a]).sqrMagnitude)continue;
                    if(Vector3.Dot(normals[a],normals[b])<.8660254f)continue;
                    if(uv[a].z>0)sum[a]+=normals[b];
                    if(uv[b].z>0)sum[b]+=normals[a];
                }
                for(int i=0;i<w.Length;i++)if(uv[i].z>0)normals[i]=sum[i].normalized;
            }
            part.local.SetMinMax(lo,hi);
        }
        // Both faces of the glass in front, so the web shows from the driver's side too.
        void Crash8Screen(Crash8Shape_ body){
            var layer=body.screen;
            layer.Clear();
            foreach(var part in body.parts){
                if(!part.glass)continue;
                var tri=part.triangles;
                for(int t=0;t<tri.Length;t+=3){
                    int a=tri[t],b=tri[t+1],c=tri[t+2];
                    var pa=part.toBody.MultiplyPoint3x4(part.work[a]);var pb=part.toBody.MultiplyPoint3x4(part.work[b]);var pc=part.toBody.MultiplyPoint3x4(part.work[c]);
                    var mid=(pa+pb+pc)/3;
                    var na=part.toBody.MultiplyVector(part.flat[a]).normalized;
                    if(mid.z<.1f||mid.y<.68f||na.z<.2f||na.y<.2f)continue;
                    for(int side=0;side<2;side++){
                        int at=layer.points.Count;
                        for(int k=0;k<3;k++){
                            var p=k==0?pa:k==1?pb:pc;
                            var n=part.toBody.MultiplyVector(part.flat[k==0?a:k==1?b:c]).normalized*(side==0?1:-1);
                            layer.points.Add(p+n*.004f);layer.normals.Add(n);
                            layer.uv.Add(new Vector2((p.x-body.screenAt.x)/1.15f+.5f,(p.y-body.screenAt.y)/.75f+.5f));
                        }
                        layer.indices.Add(at);layer.indices.Add(at+(side==0?1:2));layer.indices.Add(at+(side==0?2:1));
                    }
                }
            }
        }
        // Split the headlight lens: the broken side turns dark and crazed.
        void Crash8Lamps(Crash8Shape_ body){
            var layer=body.lamp;
            layer.Clear();
            var whole=new List<int>();var dead=new List<int>();
            foreach(var part in body.parts){
                if(!part.lens)continue;
                whole.Clear();dead.Clear();
                var tri=part.triangles;
                for(int t=0;t<tri.Length;t+=3){
                    int a=tri[t],b=tri[t+1],c=tri[t+2];
                    float x=part.toBody.MultiplyPoint3x4((part.rest[a]+part.rest[b]+part.rest[c])/3).x;
                    var list=x>0?(body.brokenRight?dead:whole):(body.brokenLeft?dead:whole);
                    list.Add(a);list.Add(b);list.Add(c);
                }
                if(dead.Count==0)continue;
                part.whole=whole.ToArray();part.dead=dead.ToArray();part.split=true;part.dirty=true;
                float cx=(part.bounds.max.x+Mathf.Max(0,part.bounds.min.x))*.5f;
                foreach(int i in dead){
                    var p=part.toBody.MultiplyPoint3x4(part.work[i]);
                    var nr=part.toBody.MultiplyVector(part.flat[i]).normalized;
                    layer.indices.Add(layer.points.Count);
                    layer.points.Add(p+nr*.005f);layer.normals.Add(nr);
                    layer.uv.Add(new Vector2((Mathf.Abs(p.x)-Mathf.Abs(cx))/.34f+.5f,(p.y-part.bounds.center.y)/.2f+.5f));
                }
            }
        }
        // Traffic keeps its own shell.
        static void Crash8Crumple(Crash8Fold f){
            var n=f.inward;
            float push=f.push,radius=.55f+push*3,zone=push*3+.1f;
            var t1=Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized;
            var t2=Vector3.Cross(n,t1);
            float first=float.MaxValue;
            foreach(var p in f.verts){
                var rel=p-f.centre;float d=Vector3.Dot(rel,n);
                if(d<first&&d>-1.2f&&(rel-n*d).sqrMagnitude<radius*radius*.5f)first=d;
            }
            if(first>1.9f)return;
            var centre=f.centre+n*first;
            var creases=new Crash8Creases(f.seed,radius);
            for(int i=0;i<f.verts.Length;i++){
                var rel=f.verts[i]-centre;
                float d=Vector3.Dot(rel,n);
                if(d>zone||d<-.5f)continue;
                float u=Vector3.Dot(rel,t1),v=Vector3.Dot(rel,t2);
                float r=Mathf.Sqrt(u*u+v*v*1.4f);
                if(r>=radius)continue;
                float w=Mathf.Clamp01((radius-r)/(radius*.4f));
                float to=d<0?push+d*.12f:push+d*(zone-push)/zone;
                float fade=Mathf.Clamp01(1-d/(zone+push));
                var shift=n*((to-d)*w+(creases.At(u,v)*.5f+Crash8Facet(u,v,f.seed)*.55f)*push*w*fade);
                if(f.verts[i].y>.6f)shift.y+=push*.45f*Crash8Facet(f.verts[i].x,f.verts[i].z,f.seed+9)*w*fade;
                var moved=Vector3.ClampMagnitude(f.verts[i]+shift-f.rest[i],Crash8MaxDent);
                f.verts[i]=f.rest[i]+moved;
            }
            var sum=new Vector3[f.verts.Length];
            var tri=f.triangles;
            for(int t=0;t<tri.Length;t+=3){
                int a=tri[t],b=tri[t+1],c=tri[t+2];
                var face=Vector3.Cross(f.verts[b]-f.verts[a],f.verts[c]-f.verts[a]);
                sum[a]+=face;sum[b]+=face;sum[c]+=face;
            }
            for(int i=0;i<sum.Length;i++)
                if((f.verts[i]-f.rest[i]).sqrMagnitude>4e-6f&&sum[i].sqrMagnitude>1e-16f)f.normals[i]=sum[i].normalized;
        }
        // ---- main thread again ----

        void Crash8Inked(){
            if(crash8CrackInk!=null)return;
            const int s=384;
            var web=new Color32[s*s];
            void Line(Vector2 a,Vector2 b,int thick){
                int steps=(int)(Vector2.Distance(a,b))+1;
                for(int i=0;i<=steps;i++){
                    var p=Vector2.Lerp(a,b,i/(float)steps);
                    for(int dy=0;dy<thick;dy++)for(int dx=0;dx<thick;dx++){
                        int px=(int)p.x+dx,py=(int)p.y+dy;
                        if(px>1&&py>1&&px<s-2&&py<s-2)web[py*s+px]=new Color32(178,194,200,255);
                    }
                }
            }
            // A star of crooked cracks tied by short arcs.
            const int rays=13;
            var knots=new Vector2[rays,6];
            var mid=new Vector2(s*.5f,s*.5f);
            for(int r=0;r<rays;r++){
                float angle=(r+.6f*Valley.Hash01(r,11))*Mathf.PI*2/rays;
                var at=mid;
                for(int k=0;k<6;k++){
                    float bend=angle+(Valley.Hash01(r,k,12)-.5f)*.6f;
                    var next=at+new Vector2(Mathf.Cos(bend),Mathf.Sin(bend))*(14+k*9+22*Valley.Hash01(r,k,13));
                    Line(at,next,k<2?2:1);
                    at=next;knots[r,k]=at;
                }
            }
            for(int r=0;r<rays;r++)for(int k=0;k<4;k++)
                if(Valley.Hash01(r,k,14)<.8f-k*.15f)Line(knots[r,k],knots[(r+1)%rays,k],1);
            for(int i=0;i<260;i++){
                var p=mid+new Vector2(Valley.Hash01(i,15)-.5f,Valley.Hash01(i,16)-.5f)*46;
                Line(p,p+new Vector2(Valley.Hash01(i,17)-.5f,Valley.Hash01(i,18)-.5f)*9,2);
            }
            crash8Cracks=new Texture2D(s,s,TextureFormat.RGBA32,false,false){name="Crash8 cracks",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            crash8Cracks.SetPixels32(web);crash8Cracks.Apply(false,true);
            Material Cut(Texture2D map,float smooth,float metal){
                var m=Valley.NewMaterial("LitCutout");
                m.SetTexture("_BaseMap",map);m.SetColor("_BaseColor",Color.white);
                m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);m.SetFloat("_Cutoff",.5f);
                return m;
            }
            crash8CrackInk=Cut(crash8Cracks,.55f,0);
            crash8DeadLamp=new Material(Resources.Load<Material>("TownSurface")){name="Crash8 broken lamp"};
            crash8DeadLamp.SetColor("_BaseColor",new Color(.012f,.014f,.016f));
            crash8DeadLamp.SetFloat("_Smoothness",.6f);crash8DeadLamp.SetFloat("_Metallic",.1f);
        }
        // side +1 right, -1 left. Read by the lamp pass.
        internal bool Crash8LampBroken(int side){
            var body=crash8Bodies[touring?1:0];
            return body!=null&&(side>0?body.dent187Right:body.dent187Left);
        }
        internal float Crash8BeamShare=>1-(Crash8LampBroken(1)?.45f:0)-(Crash8LampBroken(-1)?.45f:0);

        // A struck traffic car: the shared shell is copied for that car only.
        internal static int impactFrame38=-1;
        void Crash8DentOther(Vector3 point,Vector3 normal,float dv){
            if(Valley.Headless)return;
            var struck=crash8Other!=null?crash8Other.attachedRigidbody:null;
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active)continue;
                var body=s.body;
                if(struck!=null){if(body!=struck)continue;}
                else{
                    var near=Quaternion.Inverse(body.rotation)*(point-body.position);
                    if(Mathf.Abs(near.x)>2.2f||Mathf.Abs(near.z)>4.4f||near.y<-.4f||near.y>2.3f)continue;
                }
                // Looks only here: a car found by position is not marked as damaged, so it
                // drives on or waits exactly as it did before (Crash8Traffic reads damage).
                if(struck!=null&&dv>5)s.damage=Mathf.Max(s.damage,dv);
                float push=Mathf.Clamp((dv-3)*.024f,0,.24f);
                if(push<.012f||crash8Folds.Count>3)return;
                impactFrame38=Time.frameCount;
                var shell=town.Crash8FleetShell(s.type);
                if(shell==null)return;
                if(s.dent==null){
                    if(crash8Dents>=4)return;
                    s.dent=Instantiate(shell);s.dent.name="Crash8 dented "+i;crash8Dents++;
                }
                var back=Quaternion.Inverse(body.rotation);
                var rest=shell.vertices;
                crash8Folds.Enqueue(new Crash8Fold{mesh=s.dent,slot=i,rest=rest,verts=s.dent.vertices,normals=s.dent.normals,triangles=s.dent.triangles,
                    centre=back*(point-body.position),inward=(back*-normal).normalized,push=push,seed=s.uid*.7f+dv});
                return;
            }
        }
        void Crash8Finish(){
            if(dent177Scheduled){dent177Job.Complete();dent177Scheduled=false;}
            if(crash8Task!=null){
                try{crash8Task.Wait();}catch(Exception e){UnityEngine.Debug.LogException(e);}
                crash8Task=null;
            }
            dent177Discard=false;dent177Cursor=crash8Upload=0;
            crash8Busy=null;crash8Folding=null;
            crash8Blows.Clear();crash8Folds.Clear();crash8ScrapeQueued=false;
        }
        void Crash8Mend(int which=-1){
            crash8Watch_.Restart();
            for(int i=crash8Blows.Count;i>0;i--){
                var hit=crash8Blows.Dequeue();
                if(which>=0&&hit.which!=which)crash8Blows.Enqueue(hit);
            }
            if(which<0||crash8Scraping.which==which)crash8ScrapeQueued=false;
            for(int b=0;b<2;b++){
                if(which>=0&&which!=b)continue;
                coop29Dents[b]=0;
                var body=crash8Bodies[b];
                if(body==null)continue;
                if(crash8Busy==body)dent177Discard=true;
                body.dent177.reset=body.dent177.clear=true;
                body.dent187Left=body.dent187Right=body.dent187Screen=false;
                body.dent187Hits=0;body.dent187Depth=0;
                foreach(var part in body.parts){
                    if(!part.moved&&!part.lens)continue;
                    part.moved=false;
                    part.filter.sharedMesh=part.stock;
                    if(part.lens){
                        static void Restore(Mesh m,int[] indices){
                            if(m.subMeshCount==1)return;
                            m.subMeshCount=1;m.SetTriangles(indices,0,false);
                        }
                        Restore(part.copy,part.triangles);Restore(part.dent177Back,part.triangles);
                        part.view.sharedMaterials=part.materials;
                    }
                }
                body.scratch.go.SetActive(false);body.screen.go.SetActive(false);body.lamp.go.SetActive(false);
            }
            Crash8Cost();
        }
        float Crash8Deepest=>crash8Bodies[touring?1:0]?.dent187Depth??0;
        void Crash8DamageDispose(){
            Crash8Finish();
            Car10Dispose();
            for(int b=0;b<2;b++){
                coop29Dents[b]=0;
                var body=crash8Bodies[b];
                if(body==null)continue;
                body.dent177.Dispose();
                foreach(var part in body.parts){
                    if(part.moved&&part.filter)part.filter.sharedMesh=part.stock;
                    if(part.moved&&part.lens&&part.view)part.view.sharedMaterials=part.materials;
                    if(part.copy)Destroy(part.copy);
                    if(part.dent177Back)Destroy(part.dent177Back);
                }
                foreach(var layer in new[]{body.scratch,body.screen,body.lamp}){
                    if(layer.mesh)Destroy(layer.mesh);
                    if(layer.dent187Back)Destroy(layer.dent187Back);
                    // A same-frame prepare must not pick up these children as panels.
                    if(layer.dent187Filter)layer.dent187Filter.sharedMesh=null;
                    if(layer.go)Destroy(layer.go);
                }
                crash8Bodies[b]=null;
            }
            foreach(var m in new UnityEngine.Object[]{crash8CrackInk,crash8Cracks,crash8DeadLamp})if(m)Destroy(m);
            crash8CrackInk=crash8DeadLamp=null;crash8Cracks=null;
        }
    }
    public sealed partial class Neighborhood
    {
        internal Mesh Crash8FleetShell(int type)=>fleet.Crash8Shell(type);
    }
}
