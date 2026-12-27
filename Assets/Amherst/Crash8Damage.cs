using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;

namespace Amherst
{
    // Damage you can see. The player's cars get their own readable copies of the
    // body meshes on the first engagement. A hit flattens the struck zone towards
    // the plane of the impact and folds it along a few straight creases; one field
    // moves every part, so panel edges stay together. The arithmetic runs on a
    // worker thread; the main thread only uploads, a slice per frame.
    public sealed partial class Homecoming
    {
        sealed class Crash8Part {
            public MeshFilter filter;public MeshRenderer view;
            public Mesh stock,copy;
            public Vector3[] rest,off,work,normals,flat,scratch;
            public float[] scar;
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
            public void Clear(){points.Clear();normals.Clear();uv.Clear();indices.Clear();dirty=true;}
        }
        sealed class Crash8Shape_ {
            public readonly List<Crash8Part> parts=new List<Crash8Part>();
            public readonly Crash8Layer scratch=new Crash8Layer(),screen=new Crash8Layer(),lamp=new Crash8Layer();
            public Transform root;
            public float deepest;
            public int hits;
            public bool brokenLeft,brokenRight,screenBroken,gt;
            public Vector3 screenAt;
        }
        struct Crash8Blow { public int which;public Vector3 centre,inward,slide;public float dv;public bool scrape; }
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
        Material crash8ScratchInk,crash8CrackInk,crash8DeadLamp;
        Texture2D crash8Streaks,crash8Cracks;
        const float Crash8MaxDent=.32f;
        int crash8Dents;                  // dented traffic copies alive
        int crash8DentHits;double crash8DentWorst;   // worst main-thread cost added to one frame
        readonly Stopwatch crash8Watch_=new Stopwatch();

        Transform Crash8BodyRoot(int which)=>which==1?coupe:concept;
        Crash8Shape_ Crash8Prepare(int which){
            if(crash8Bodies[which]!=null)return crash8Bodies[which];
            crash8FlankFix=!Valley.Off("flankfix");
            var made=crash8Bodies[which]=new Crash8Shape_{gt=which==0};
            var source=new Dictionary<string,Mesh>();
            void Read(string name){foreach(var item in ImportMesh.Read(name))source[item.mesh.name]=item.mesh;}
            if(which==1)Read("Afterhours/Cars/Coupe");
            else{Read("Roadster");Read("Afterhours/Cars/GTTrim");}
            var paintA=which==1?(coachwork.TryGetValue(14,out var p14)?p14:null):(finish.TryGetValue(11,out var p11)?p11:null);
            Material paintB=which==1&&coachwork.TryGetValue(1,out var p1)?p1:null,paintC=which==1&&coachwork.TryGetValue(20,out var p20)?p20:null;
            Material lens=null;
            if(which==1)coachwork.TryGetValue(4,out lens);else finish.TryGetValue(14,out lens);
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
                part.scratch=new Vector3[part.rest.Length];part.scar=new float[part.rest.Length];
                var box=new Bounds(part.toBody.MultiplyPoint3x4(part.rest[0]),Vector3.zero);
                foreach(var v in part.rest)box.Encapsulate(part.toBody.MultiplyPoint3x4(v));
                part.bounds=box;part.local=copy.bounds;
                var m=view.sharedMaterial;
                part.paint=m!=null&&(m==paintA||m==paintB||m==paintC);
                part.lens=m!=null&&m==lens&&box.max.z>1.5f;
                part.glass=m!=null&&m==windshield;
                part.copy.name=stock.name;
                // Buffers exist before the first hit, so the swap costs nothing then.
                copy.MarkDynamic();copy.UploadMeshData(false);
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
            Crash8Inked();
            Crash8Cover(made.scratch,root,"Crash8 scrapes",crash8ScratchInk);
            Car10Ink(made);
            Crash8Cover(made.screen,root,"Crash8 windscreen cracks",crash8CrackInk);
            Crash8Cover(made.lamp,root,"Crash8 lamp cracks",crash8CrackInk);
            int verts=0;foreach(var part in made.parts)verts+=part.rest.Length;
            UnityEngine.Debug.Log($"AMHERST crash body {(which==1?"coupe":"GT")}: {made.parts.Count} parts, {verts} vertices can dent");
            return made;
        }
        void Crash8Cover(Crash8Layer layer,Transform root,string name,Material ink){
            layer.mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            layer.mesh.MarkDynamic();
            layer.go=new GameObject(name){layer=8};
            layer.go.transform.SetParent(root,false);
            layer.go.AddComponent<MeshFilter>().sharedMesh=layer.mesh;
            var view=layer.go.AddComponent<MeshRenderer>().Unbounced();
            view.sharedMaterial=ink;
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            layer.go.SetActive(false);
        }

        // ---- what a hit asks for ----
        // point and normal in world space; dv is the speed the hit took off.
        void Crash8Dent(Vector3 point,Vector3 normal,float dv){
            if(Valley.Off("dents"))return;
            crash8Watch_.Restart();
            var back=Quaternion.Inverse(chassis.rotation);
            Crash8DentOther(point,normal,dv);
            // In a car from the street their own one stands hidden and unhurt.
            if(dv>2.5f&&!street13Other){
                int which=touring?1:0;
                Crash8Prepare(which);
                if(crash8Blows.Count<8)crash8Blows.Enqueue(new Crash8Blow{which=which,centre=back*(point-chassis.position),inward=(back*normal).normalized,dv=dv});
                crash8DentHits++;
            }
            Crash8Cost();
        }
        // Metal dragged along something: paint comes off, no dent. Called by the spark pass.
        void Crash8Scar(Vector3 point,Vector3 slide){
            if(Valley.Off("dents")||street13Other||crash8Bodies[touring?1:0]==null)return;
            var back=Quaternion.Inverse(chassis.rotation);
            crash8Scraping=new Crash8Blow{which=touring?1:0,centre=back*(point-chassis.position),slide=back*slide*.03f,scrape=true};
            crash8ScrapeQueued=true;
        }
        void Crash8Cost(){crash8DentWorst=Math.Max(crash8DentWorst,crash8Watch_.Elapsed.TotalMilliseconds);}

        // ---- per frame: start the worker, upload what it has finished ----
        void Crash8DamageTick(){
            crash8Watch_.Restart();
            if(crash8Task!=null){
                if(!crash8Task.IsCompleted)return;
                if(crash8Task.IsFaulted){
                    UnityEngine.Debug.LogException(crash8Task.Exception);
                    crash8Task=null;crash8Busy=null;crash8Folding=null;
                    return;
                }
                // At most about 1.5 ms of uploads a frame (one item at least).
                while(!Crash8UploadNext())if(crash8Watch_.Elapsed.TotalMilliseconds>1.2)break;
                Crash8Cost();
                return;
            }
            if(crash8Folds.Count>0){
                var fold=crash8Folding=crash8Folds.Dequeue();
                crash8Upload=0;
                crash8Task=Task.Run(()=>Crash8Crumple(fold));
            }else if(crash8Blows.Count>0||crash8ScrapeQueued){
                Crash8Blow blow;
                if(crash8Blows.Count>0)blow=crash8Blows.Dequeue();
                else{blow=crash8Scraping;crash8ScrapeQueued=false;}
                var body=crash8Busy=crash8Bodies[blow.which];
                if(body==null)return;
                crash8Upload=0;
                crash8Task=Task.Run(()=>Crash8Work(body,blow));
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
                part.dirty=false;
                var mesh=part.copy;
                mesh.SetVertices(part.work);
                mesh.SetNormals(part.normals);
                if(part.split){
                    part.split=false;
                    mesh.subMeshCount=2;
                    mesh.SetTriangles(part.whole,0,false);mesh.SetTriangles(part.dead,1,false);
                    part.view.sharedMaterials=new[]{part.materials[0],crash8DeadLamp};
                }
                mesh.bounds=part.local;
                if(!part.moved){part.moved=true;part.filter.sharedMesh=mesh;}
                return false;
            }
            if(Car10Upload(body))return false;
            if(Crash8Lay(body.scratch))return false;
            if(Crash8Lay(body.screen))return false;
            if(Crash8Lay(body.lamp))return false;
            crash8Busy=null;crash8Task=null;
            return true;
        }
        static bool Crash8Lay(Crash8Layer layer){
            if(!layer.dirty)return false;
            layer.dirty=false;
            layer.mesh.Clear();
            if(layer.indices.Count==0){layer.go.SetActive(false);return true;}
            layer.mesh.SetVertices(layer.points);layer.mesh.SetNormals(layer.normals);layer.mesh.SetUVs(0,layer.uv);
            layer.mesh.SetTriangles(layer.indices,0);
            layer.mesh.RecalculateBounds();
            layer.go.SetActive(true);
            return true;
        }

        // ---- worker thread: no Unity objects from here to Crash8Lamps ----
        // Sides hold their shape: a side hit leaves one shallow crease, repeats do not add to it,
        // doors stay where they are and nothing comes within WheelKeep of an axle. -noflankfix for the old folding.
        const float Crash8DragDeep=.022f,Crash8FlankShallow=.045f,Crash8FlankMost=.11f,Crash8WheelKeep=.41f;
        bool crash8FlankFix;
        static float Crash8Axle(Vector3 p,bool gt,out float axle){
            float front=gt?1.486f:1.325f,rear=-1.32f,y=p.y-.37f;
            float a=(p.z-front)*(p.z-front)+y*y,b=(p.z-rear)*(p.z-rear)+y*y;
            axle=a<b?front:rear;
            return Mathf.Sqrt(Mathf.Min(a,b));
        }
        static float Crash8Wheel(Vector3 p,bool gt,bool fix){
            if(fix){
                if(Mathf.Abs(p.x)<.5f||p.y>.9f)return 1;
                return Mathf.SmoothStep(0,1,Mathf.InverseLerp(Crash8WheelKeep-.02f,.55f,Crash8Axle(p,gt,out _)));
            }
            return Crash8WheelOld(p,gt);
        }
        // The new total offset of one vertex, in body space, held to what a side can take.
        static Vector3 Crash8Hold(Vector3 rest,Vector3 was,Vector3 now,bool gt,bool side,float cap){
            if(Mathf.Abs(rest.x)>.5f){
                // Flank: between the noses. Frontal hits move it along the car, which is left alone.
                if(Mathf.Abs(rest.z)<1.65f||side){
                    float most=Mathf.Max(Mathf.Abs(was.x),side?cap:Crash8FlankMost);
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
        static float Crash8WheelOld(Vector3 p,bool gt){
            // No dent where it would push a panel into a tyre.
            float side=Mathf.Abs(p.x);
            if(side<.55f||p.y>.82f)return 1;
            float front=gt?1.486f:1.325f,rear=-1.32f,y=p.y-.37f;
            float a=(p.z-front)*(p.z-front)+y*y,b=(p.z-rear)*(p.z-rear)+y*y;
            return Mathf.SmoothStep(.25f,1,Mathf.InverseLerp(.36f,.56f,Mathf.Sqrt(Mathf.Min(a,b))));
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
        // How hard: nothing below 5 m/s taken off (paint only), a scuff at 8, the cap from about 26.
        static float Crash8Push(float dv)=>Mathf.Clamp((dv-5.2f)*.0125f,0,Crash8MaxDent);

        void Crash8Work(Crash8Shape_ body,Crash8Blow blow){
            Car10Mark(body,blow);
            if(blow.scrape){Crash8Drag(body,blow);Crash8Coat(body);return;}
            var n=blow.inward;
            bool side=crash8FlankFix&&Mathf.Abs(n.x)>.5f;
            float dv=blow.dv,push=Crash8Push(dv)*(1-.7f*Mathf.Abs(n.x));
            float sideCap=Mathf.Lerp(Crash8FlankShallow,Crash8FlankMost,Mathf.InverseLerp(10,22,dv));
            float radius=.36f+Mathf.Min(.66f,dv*.028f);
            float zone=push*3+.1f;
            var t1=Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized;
            var t2=Vector3.Cross(n,t1);
            // Where the body itself first meets the obstacle: the collision box is only near it.
            var c=blow.centre;
            float first=float.MaxValue;
            foreach(var part in body.parts){
                if(part.bounds.SqrDistance(c)>radius*radius)continue;
                for(int i=0;i<part.work.Length;i+=2){
                    var rel=part.toBody.MultiplyPoint3x4(part.work[i])-c;
                    float d=Vector3.Dot(rel,n);
                    if(d<first&&d>-.45f&&(rel-n*d).sqrMagnitude<radius*radius*.5f)first=d;
                }
            }
            if(first>.45f)return;
            var centre=c+n*first;
            var creases=new Crash8Creases(body.hits*3.7f+centre.x+centre.z,radius);
            body.hits++;
            float scuff=Mathf.Clamp01((dv-2)/7);
            float seed=body.hits*5.3f+centre.x*2+centre.z;
            float cap=Crash8MaxDent*(1-.7f*Mathf.Abs(n.x));
            foreach(var part in body.parts){
                if(part.bounds.SqrDistance(centre)>radius*radius*2.6f)continue;
                var toMesh=part.fromBody;
                bool moved=false;
                for(int i=0;i<part.work.Length;i++){
                    var p=part.toBody.MultiplyPoint3x4(part.work[i]);
                    var rel=p-centre;
                    float d=Vector3.Dot(rel,n);
                    if(d>zone+push*2||d<-.45f)continue;
                    float u=Vector3.Dot(rel,t1),v=Vector3.Dot(rel,t2);
                    // Flat-topped: the whole struck face goes back together.
                    float r=Mathf.Sqrt(u*u+v*v*1.6f);
                    if(r>=radius)continue;
                    float w=Mathf.Clamp01((radius-r)/(radius*.4f));
                    float h=creases.At(u,v);
                    float wheel=Crash8Wheel(p,body.gt,crash8FlankFix);
                    // Scraped bare where it was pressed, in patches along the folds.
                    float depth=Mathf.Clamp01(1-d/Mathf.Max(.24f,zone*.55f));
                    // Bare in patches, not all over.
                    float patch=Mathf.Clamp01(Mathf.PerlinNoise(u*4.5f+seed,v*7+3)*3-.9f);
                    float mark=w*depth*scuff*patch*(.8f+.5f*Mathf.Abs(h));
                    if(mark>part.scar[i]){part.scar[i]=Mathf.Min(1,mark);moved=true;}
                    if(push<.006f&&!side)continue;
                    float to=d>=zone?d:d<0?push+d*.12f:push+d*(zone-push)/zone;
                    float fade=Mathf.Clamp01(1-d/(zone+push));
                    Vector3 shift;
                    if(side){
                        // One level crease at the height of the contact, straight in: no lift, no drop.
                        float band=(p.y-Mathf.Clamp(centre.y,.34f,.62f))/.13f;
                        float crease=Mathf.Exp(-band*band)*(.82f+.18f*Mathf.PerlinNoise(p.z*3.1f,seed));
                        shift=new Vector3(Mathf.Sign(n.x)*Mathf.Min(sideCap,.012f+Mathf.Max(0,dv-2.5f)*.006f)*crease*w,0,0);
                    }else shift=n*((to-d)*w+(h*.4f+Crash8Facet(u,v,seed)*.45f)*push*w*fade);
                    // Sheet metal behind the crush buckles up into a ridge.
                    // Bonnet and boot buckle in nose and tail hits; the sills stay put in side hits.
                    if(!side&&p.y>.55f&&Mathf.Abs(n.y)<.5f&&Mathf.Abs(n.x)<.7f){
                        float ridge=1-Mathf.Abs(d-zone*.95f)/(zone*.6f);
                        if(ridge>0)shift.y+=push*.22f*ridge*w;
                        shift.y+=push*.36f*Crash8Facet(p.x,p.z,seed+9)*w*fade;
                    }
                    shift*=wheel;
                    if(shift.sqrMagnitude<4e-6f)continue;
                    var was=part.off[i];
                    var meshShift=toMesh.MultiplyVector(shift);
                    var off=was+meshShift;
                    float limit=Mathf.Max(was.magnitude,Mathf.Min(cap,push*1.45f+.012f));
                    float len=off.magnitude;
                    if(len>limit){off*=limit/len;len=limit;}
                    if(crash8FlankFix){
                        var rest=part.toBody.MultiplyPoint3x4(part.rest[i]);
                        off=toMesh.MultiplyVector(Crash8Hold(rest,part.toBody.MultiplyVector(was),part.toBody.MultiplyVector(off),body.gt,side,sideCap));
                        len=off.magnitude;
                    }
                    part.off[i]=off;part.work[i]=part.rest[i]+off;moved=true;
                    if(len>body.deepest)body.deepest=Mathf.Min(len,Crash8MaxDent);
                }
                if(moved)part.dirty=true;
            }
            // A hard hit on a front corner takes the lamp with it.
            if(dv>11&&centre.z>1.45f&&n.z<-.3f){
                if(centre.x>-.45f)body.brokenRight=true;
                if(centre.x<.45f)body.brokenLeft=true;
            }
            if(body.brokenLeft||body.brokenRight)Crash8Lamps(body);
            foreach(var part in body.parts)if(part.dirty)Crash8Normals(part);
            Crash8Coat(body);
            if(dv>13&&centre.z>.2f&&!body.screenBroken){
                body.screenBroken=true;
                body.screenAt=new Vector3(Mathf.Clamp(centre.x*.6f+.12f,-.45f,.45f),.98f,0);
                Crash8Screen(body);
            }
        }
        void Crash8Drag(Crash8Shape_ body,Crash8Blow blow){
            var a=blow.centre;var along=blow.slide;
            float len=Mathf.Max(.001f,along.sqrMagnitude);
            var side=new Vector3(Mathf.Abs(a.x)>.6f?Mathf.Sign(a.x):0,0,0);
            foreach(var part in body.parts){
                if(part.bounds.SqrDistance(a)>.5f)continue;
                for(int i=0;i<part.work.Length;i++){
                    var p=part.toBody.MultiplyPoint3x4(part.work[i])-a;
                    float t=Mathf.Clamp(Vector3.Dot(p,along)/len,-1,1);
                    var q=p-along*t;
                    // A long, narrow band at bumper and door height.
                    float height=Mathf.Abs(q.y),flat=side.x!=0?Mathf.Abs(q.x):Mathf.Sqrt(q.x*q.x+q.z*q.z)*.6f;
                    if(height>.11f||flat>.3f||(side.x!=0&&Mathf.Abs(q.z)>.35f))continue;
                    float mark=(1-height/.11f)*(.25f+.4f*Crash8Noise(Mathf.Floor(p.z*6),Mathf.Floor(p.y*30)));
                    if(mark>part.scar[i])part.scar[i]=mark;
                    // A shallow crease along the scrape. Set, never added, so it cannot deepen.
                    if(!crash8FlankFix||side.x==0)continue;
                    var rest=part.toBody.MultiplyPoint3x4(part.rest[i]);
                    if(Mathf.Abs(rest.x)<.5f)continue;
                    float depth=Crash8DragDeep*(1-height/.11f)*Crash8Wheel(rest+Vector3.zero,body.gt,true);
                    var off=part.toBody.MultiplyVector(part.off[i]);
                    if(-off.x*side.x>=depth-.001f)continue;
                    off.x=-side.x*depth;
                    part.off[i]=part.fromBody.MultiplyVector(off);part.work[i]=part.rest[i]+part.off[i];part.dirty=true;
                }
                if(part.dirty)Crash8Normals(part);
            }
        }
        // Area-weighted normals of the folded sheet; the modelled ones where nothing moved.
        static void Crash8Normals(Crash8Part part){
            var sum=part.scratch;
            Array.Clear(sum,0,sum.Length);
            var tri=part.triangles;var w=part.work;
            for(int t=0;t<tri.Length;t+=3){
                int a=tri[t],b=tri[t+1],c=tri[t+2];
                var face=Vector3.Cross(w[b]-w[a],w[c]-w[a]);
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
            part.local.SetMinMax(lo,hi);
        }
        // Scrapes: the marked painted triangles again, a hair proud, cut out to
        // streaks of primer and bright metal. More of them where the mark is stronger.
        void Crash8Coat(Crash8Shape_ body){
            if(Car10Coat(body))return;
            var layer=body.scratch;
            layer.Clear();
            var map=new Dictionary<int,int>(4096);
            foreach(var part in body.parts){
                if(!part.paint)continue;
                map.Clear();
                var tri=part.triangles;
                for(int t=0;t<tri.Length;t+=3){
                    int a=tri[t],b=tri[t+1],c=tri[t+2];
                    float sa=part.scar[a],sb=part.scar[b],sc=part.scar[c];
                    if(sa+sb+sc<.42f+.3f*Crash8Noise(a*.37f,c*.11f))continue;
                    for(int k=0;k<3;k++){
                        int i=tri[t+k];
                        if(!map.TryGetValue(i,out int j)){
                            map[i]=j=layer.points.Count;
                            var n=part.toBody.MultiplyVector(part.normals[i]).normalized;
                            var p=part.toBody.MultiplyPoint3x4(part.work[i]);
                            layer.points.Add(p+n*.004f);layer.normals.Add(n);
                            layer.uv.Add(new Vector2(p.z*1.1f+p.x*.75f,p.y*1.5f+p.x*.4f-p.z*.1f));
                        }
                        layer.indices.Add(j);
                    }
                }
            }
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
        // Another car's shell, folded the same way.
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
            if(crash8ScratchInk!=null)return;
            // Scrapes: short strokes mostly along the car, primer with bright bare metal inside, and chips.
            const int w=256;
            var pixels=new Color32[w*w];
            void Dab(int x,int y,byte v){pixels[((y%w+w)%w)*w+(x%w+w)%w]=new Color32(v,v,(byte)Mathf.Min(255,v+5),255);}
            for(int i=0;i<240;i++){
                float x=Valley.Hash01(i,1)*w,y=Valley.Hash01(i,2)*w;
                float angle=(Valley.Hash01(i,3)-.5f)*.55f,length=10+55*Valley.Hash01(i,4)*Valley.Hash01(i,5);
                float tone=Valley.Hash01(i,6);
                int thick=tone<.6f?3+(int)(5*Valley.Hash01(i,7)):2;
                byte v=(byte)(tone<.3f?120:tone<.5f?38:tone<.85f?178:232);
                for(int k=0;k<length;k++){
                    int half=Mathf.Max(1,(int)(thick*Mathf.Sin((k+.5f)/length*Mathf.PI)+.5f));
                    for(int t=0;t<half;t++)Dab((int)(x+Mathf.Cos(angle)*k),(int)(y+Mathf.Sin(angle)*k)+t,v);
                }
            }
            for(int i=0;i<150;i++){
                int x=(int)(Valley.Hash01(i,8)*w),y=(int)(Valley.Hash01(i,9)*w),r=1+(int)(3*Valley.Hash01(i,10)*Valley.Hash01(i,19));
                for(int dy=-r;dy<=r;dy++)for(int dx=-r;dx<=r;dx++)
                    if(dx*dx+dy*dy<=r*r&&Valley.Hash01(x+dx,y+dy,4)>.25f)Dab(x+dx,y+dy,(byte)(Valley.Hash01(i,20)<.5f?40:120));
            }
            crash8Streaks=new Texture2D(w,w,TextureFormat.RGBA32,false,false){name="Crash8 scrapes",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            crash8Streaks.SetPixels32(pixels);crash8Streaks.Apply(false,true);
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
            crash8ScratchInk=Cut(crash8Streaks,.35f,.25f);
            crash8CrackInk=Cut(crash8Cracks,.55f,0);
            crash8DeadLamp=new Material(Resources.Load<Material>("TownSurface")){name="Crash8 broken lamp"};
            crash8DeadLamp.SetColor("_BaseColor",new Color(.012f,.014f,.016f));
            crash8DeadLamp.SetFloat("_Smoothness",.6f);crash8DeadLamp.SetFloat("_Metallic",.1f);
        }
        // side +1 right, -1 left. Read by the lamp pass.
        internal bool Crash8LampBroken(int side){
            var body=crash8Bodies[touring?1:0];
            return body!=null&&!street13Other&&(side>0?body.brokenRight:body.brokenLeft);
        }
        internal float Crash8BeamShare=>1-(Crash8LampBroken(1)?.45f:0)-(Crash8LampBroken(-1)?.45f:0);

        // A struck traffic car: the shared shell is copied for that car only.
        void Crash8DentOther(Vector3 point,Vector3 normal,float dv){
            // The struck collider is not kept until the impact fires, so find the loose car at the point.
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
                if(struck!=null)s.damage=Mathf.Max(s.damage,dv);
                float push=Mathf.Clamp((dv-3)*.024f,0,.24f);
                if(push<.012f||crash8Folds.Count>3)return;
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
            if(crash8Task!=null){
                try{crash8Task.Wait();}catch(Exception e){UnityEngine.Debug.LogException(e);}
                crash8Task=null;
            }
            crash8Busy=null;crash8Folding=null;
            crash8Blows.Clear();crash8Folds.Clear();crash8ScrapeQueued=false;
            crash8Steam=0;
        }
        // Put every panel back.
        void Crash8Mend(){
            Crash8Finish();
            for(int b=0;b<2;b++){
                var body=crash8Bodies[b];
                if(body==null)continue;
                foreach(var part in body.parts){
                    Array.Clear(part.scar,0,part.scar.Length);
                    part.dirty=part.split=false;
                    Array.Clear(part.off,0,part.off.Length);
                    Array.Copy(part.rest,part.work,part.rest.Length);
                    Array.Copy(part.flat,part.normals,part.flat.Length);
                    if(!part.moved)continue;
                    part.moved=false;
                    part.copy.subMeshCount=1;
                    part.copy.vertices=part.rest;part.copy.triangles=part.triangles;Doors18.Split(part.copy,part.copy.name);part.copy.normals=part.flat;
                    part.copy.RecalculateBounds();part.local=part.copy.bounds;
                    part.filter.sharedMesh=part.stock;
                    part.view.sharedMaterials=part.materials;
                }
                foreach(var layer in new[]{body.scratch,body.screen,body.lamp}){layer.Clear();layer.dirty=false;layer.go.SetActive(false);}
                Car10Clear(body);
                body.deepest=0;body.hits=0;body.brokenLeft=body.brokenRight=body.screenBroken=false;
            }
        }
        float Crash8Deepest=>crash8Bodies[touring?1:0]?.deepest??0;
        void Crash8DamageDispose(){
            Crash8Finish();
            Car10Dispose();
            for(int b=0;b<2;b++){
                var body=crash8Bodies[b];
                if(body==null)continue;
                foreach(var part in body.parts)if(part.copy)Destroy(part.copy);
                foreach(var layer in new[]{body.scratch,body.screen,body.lamp}){if(layer.mesh)Destroy(layer.mesh);if(layer.go)Destroy(layer.go);}
                crash8Bodies[b]=null;
            }
            foreach(var m in new UnityEngine.Object[]{crash8ScratchInk,crash8CrackInk,crash8Streaks,crash8Cracks,crash8DeadLamp})if(m)Destroy(m);
        }
    }
    public sealed partial class Neighborhood
    {
        internal Mesh Crash8FleetShell(int type)=>fleet.Crash8Shell(type);
    }
}
