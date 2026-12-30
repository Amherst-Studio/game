using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using Solver=Amherst.Deform124Solver;
using UnityEngine;

namespace Amherst
{
    // Only readable copies change. The original meshes are shared with the showroom.
    public sealed partial class Homecoming
    {
        sealed class Crash8Part {
            public MeshFilter filter;public MeshRenderer view;
            public Mesh stock,copy;
            internal Mesh dent243Back;
            internal int dent243Revision,dent243Prepared;
            internal Mesh Dent243Target(){
                if(!moved)return copy;
                if(!dent243Back){
                    dent243Back=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    skin.Dent243Allocate(dent243Back);
                }
                return dent243Back;
            }
            internal Deform124Skin skin;
            internal NativeArray<Vector3> rest=>skin.Rest;
            internal NativeArray<Vector3> flat=>skin.Flat;
            internal NativeArray<Vector3> work=>skin.Work;
            internal NativeArray<Vector3> normals=>skin.Normals;
            internal NativeArray<int> triangles=>skin.Triangles;
            internal Matrix4x4 toBody;
            internal Material[] materials,broken;
            internal Bounds bounds;
            internal bool paint,lens,glass,moved;
            internal int split;
        }
        // Triangles laid just proud of the body: glass and lamp cracks.
        sealed class Crash8Layer {
            public GameObject go;public Mesh mesh;
            internal Mesh dent243Back;
            internal MeshFilter dent243Filter;
            internal Material dent243Material;
            internal int dent243Revision;
            internal bool dent243Show,dent243Visible;
            internal Mesh Dent243Target(){
                if(!go.activeSelf)return mesh;
                if(!dent243Back){
                    dent243Back=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    dent243Back.MarkDynamic();
                }
                return dent243Back;
            }
            internal void Dent243Publish(int revision){
                if(go){
                    if(dent243Show&&go.activeSelf){
                        (mesh,dent243Back)=(dent243Back,mesh);
                        dent243Filter.sharedMesh=mesh;
                    }
                    if(go.activeSelf!=dent243Show)go.SetActive(dent243Show);
                }
                dent243Visible=dent243Show;dent243Revision=revision;
            }
        }
        sealed class Crash8Shape_ {
            public readonly List<Crash8Part> parts=new List<Crash8Part>();
            public readonly Crash8Layer screen=new Crash8Layer(),lamp=new Crash8Layer();
            public Transform root;
            internal NativeHashMap<Unity.Mathematics.float3,Unity.Mathematics.float3> dent208Welds;
            internal MeshRenderer flap126,gap126;
            internal readonly Crash8Layer dent243Gap=new(),dent243Flap=new();
            internal int dent243Revision;
            internal Vector3 pin126,last126;
            internal float sprung126;
            internal Transform parent126;
            internal Material trim126;
            public float deepest;
            public int hits;
            public bool gt,personal,fleet;
            internal bool dent243Dirty;
            internal Crash8Shape_ template;
            internal int next,deform129Type;
            internal Crash8Part deform129Lead;
            internal readonly Cars128Bend deform129Plates=new Cars128Bend();
            internal void Deform129Add(Crash8Part part){
                parts.Add(part);
                if(part.glass)return;
                if(deform129Lead==null||part.paint&&!deform129Lead.paint||
                    part.paint==deform129Lead.paint&&part.rest.Length>deform129Lead.rest.Length)deform129Lead=part;
            }
            internal Pane80 pane80;
        }
        internal struct Crash8Blow { public Vector3 centre,inward,slide;public float dv;public bool scrape; }
        readonly Crash8Shape_[] crash8Bodies=new Crash8Shape_[2];
        internal static int impactFrame38=-1;
        readonly Dictionary<long,Transform> deform124Friends=new Dictionary<long,Transform>(5);
        Material crash8CrackInk,crash8DeadLamp;
        Texture2D crash8Cracks;
        const float Crash8MaxDent=.92f,Crash8WheelKeep=.41f,Crash8FlankMost=.25f;
        float Crash8Deepest=>wreck31.TryGetValue(Wreck31Active,out var r)?r.deform124?.result.peak??0:0;
        int crash8Dents;                  // dented traffic copies alive
        int crash8DentHits;double crash8DentWorst;   // worst main-thread cost added to one frame
        readonly Stopwatch crash8Watch_=new Stopwatch();

        Transform Crash8BodyRoot(int which)=>which==1?coupe:concept;
        Crash8Shape_ Crash8Prepare(int which){
            if(crash8Bodies[which]!=null)return crash8Bodies[which];
            var made=crash8Bodies[which]=new Crash8Shape_{gt=which==0,personal=true,pane80=new Pane80()};
            var cage=Deform124Bounds(new Wreck31Car(Wreck31Own(Coop16Me,which==1),default,Quaternion.identity));
            var source=new Dictionary<string,Mesh>();
            void Read(string name){foreach(var item in ImportMesh.Read(name,dent152Body:true))source[item.mesh.name]=item.mesh;}
            if(which==1)Read("Afterhours/Cars/Coupe");
            else{Read("Roadster");Read("Afterhours/Cars/GTTrim");}
            var paintA=which==1?(coachwork.TryGetValue(14,out var p14)?p14:null):(finish.TryGetValue(11,out var p11)?p11:null);
            Material paintB=which==1&&coachwork.TryGetValue(1,out var p1)?p1:null,paintC=which==1&&coachwork.TryGetValue(20,out var p20)?p20:null;
            Material lens=null;
            if(which==1)coachwork.TryGetValue(4,out lens);else finish.TryGetValue(14,out lens);
            var root=Crash8BodyRoot(which);made.root=root;
            void Add(MeshFilter filter){
                var view=filter.GetComponent<MeshRenderer>();
                if(view==null||filter.sharedMesh==null)return;
                Mesh copy;
                var stock=filter.sharedMesh;
                if(source.TryGetValue(stock.name,out var fresh)){copy=fresh;source.Remove(stock.name);}
                else if(stock.isReadable)copy=Instantiate(stock);
                else return;
                // World space loses precision across spawns. These panels are direct children.
                var t=filter.transform;
                var part=new Crash8Part{filter=filter,view=view,stock=stock,copy=copy,
                    toBody=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale),materials=view.sharedMaterials};
                var box=Deform124Measure(part);
                var m=view.sharedMaterial;
                part.paint=m!=null&&(m==paintA||m==paintB||m==paintC);
                part.skin=new Deform124Skin(copy,part.toBody,cage,part.paint);
                part.lens=m!=null&&m==lens&&box.max.z>1.5f;
                part.glass=m!=null&&m==windshield;
                if(part.glass)SamplePane80(made.pane80,copy.vertices,copy.triangles,part.toBody);
                part.copy.name=stock.name;
                // Buffers exist before the first hit, so the swap costs nothing then.
                part.skin.Deform129Prepare(copy);copy.UploadMeshData(false);
                made.Deform129Add(part);
            }
            foreach(Transform child in root){
                var filter=child.GetComponent<MeshFilter>();
                if(filter!=null)Add(filter);
            }
            if(which==0&&gtLamps!=null)foreach(Transform child in gtLamps){
                var filter=child.GetComponent<MeshFilter>();
                if(filter!=null)Add(filter);
            }
            // Whatever was read but not on the body (wheels, steering wheel) is not kept.
            foreach(var rest in source.Values)Destroy(rest);
            Crash8Inked();
            Deform124Layers(made);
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
            layer.dent243Filter=layer.go.AddComponent<MeshFilter>();
            layer.dent243Filter.sharedMesh=layer.mesh;
            var view=layer.go.AddComponent<MeshRenderer>().Unbounced();
            view.sharedMaterial=ink;
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            layer.go.SetActive(false);
        }

        static Bounds Deform124Measure(Crash8Part p){
            var box=p.copy.bounds;
            var extent=box.extents;
            var a=p.toBody.MultiplyVector(Vector3.right*extent.x);
            var b=p.toBody.MultiplyVector(Vector3.up*extent.y);
            var c=p.toBody.MultiplyVector(Vector3.forward*extent.z);
            static Vector3 Abs(Vector3 v)=>new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
            return p.bounds=new Bounds(p.toBody.MultiplyPoint3x4(box.center),2*(Abs(a)+Abs(b)+Abs(c)));
        }
        void Deform124Layers(Crash8Shape_ body){
            int panels=0,count=0;
            foreach(var p in body.parts){
                if(p.lens)p.broken=new[]{p.materials[0],crash8DeadLamp};
                if(p.paint){panels++;count+=p.rest.Length;}
            }
            // Only separately authored paint materials need a second reduction across panels.
            if(panels>1)body.dent208Welds=new NativeHashMap<Unity.Mathematics.float3,Unity.Mathematics.float3>(count,Allocator.Persistent);
        }
        void Crash8Scar(Vector3 point,Vector3 slide){
            if(Valley.Headless||FleetOwn78||street13Other||missions13Lent||!chassis)return;
            var body=crash8Bodies[touring?1:0];
            if(body==null)return;
            var r=Wreck31Get(Wreck31Here());
            if(r.deform124?.running!=null||body.parts.Count==0)return;
            for(int i=0;i<deform124Queue.Count;i++)if(deform124Queue[i].record==r)return;
            var back=Quaternion.Inverse(chassis.rotation);
            Deform124Queue(r,default,new Crash8Blow{centre=back*(point-chassis.position),slide=back*slide*.03f,scrape=true});
        }

#if AMHERST_TESTS
        static float Crash8Axle(Vector3 p,bool gt,out float axle){
            float front=gt?1.486f:1.325f,rear=-1.32f,y=p.y-.37f;
            float a=(p.z-front)*(p.z-front)+y*y,b=(p.z-rear)*(p.z-rear)+y*y;
            axle=a<b?front:rear;
            return Mathf.Sqrt(Mathf.Min(a,b));
        }
#endif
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
        static bool Deform124Dark(Wreck31Damage d,int side)=>
            d!=null&&(d.deform124Parts&(side<0?Solver.LeftLamp:Solver.RightLamp))!=0;
        internal bool Crash8LampBroken(int side)=>Deform124Dark(Wreck31Current,side);
        internal float Crash8BeamShare=>1-(Crash8LampBroken(1)?.5f:0)-(Crash8LampBroken(-1)?.5f:0);

        void Deform127Stock(Transform model,int which){
            // The source may already have decals from this machine's driver.
            foreach(Transform t in model)if(t.name.StartsWith("Crash8 ",StringComparison.Ordinal))t.gameObject.SetActive(false);
            var local=crash8Bodies[which];
            if(local!=null)foreach(var p in local.parts){
                if(!p.filter||p.filter.transform.parent!=local.root)continue;
                var child=model.GetChild(p.filter.transform.GetSiblingIndex());
                if(child.TryGetComponent<MeshFilter>(out var filter))filter.sharedMesh=p.stock;
                if(p.split!=0)child.GetComponent<MeshRenderer>().sharedMaterials=p.materials;
            }
        }
        void Deform124Friend(long key,Transform model,int which){
            // A friend's delivery and parked shell can alternate under the same title.
            if(deform124Friends.TryGetValue(key,out var previous)&&previous!=model)Deform124DropFriend(previous);
            deform124Friends[key]=model;
            Deform127Stock(model,which);
            if(wreck31.TryGetValue(key,out var r)&&r.deform124!=null){
                if(r.deform124.running==null)Deform124Queue(r,default);
            }else if(!deform129Peers.ContainsKey(key))deform129Peers.Add(key,null);
        }
        void Deform124DropFriend(Transform model){
            long key=0;
            foreach(var pair in deform124Friends)if(pair.Value==model){key=pair.Key;break;}
            if(key==0)return;
            deform124Friends.Remove(key);
            if(deform129Peers.TryGetValue(key,out var spare)){
                if(spare!=null)Deform124Destroy(spare);
                deform129Peers.Remove(key);
            }
            if(!wreck31.TryGetValue(key,out var r)||r.deform124?.shape is not Crash8Shape_ shape||
                shape.personal||shape.root!=model)return;
            Deform124Drain(r,true);
            Deform124Destroy(shape);
            r.deform124.shape=null;r.deform124.ready=false;
        }
        // A spare belongs to a model until a hit takes it. Never share writable buffers.
        readonly Crash8Shape_[] deform129Spare=new Crash8Shape_[Cars18.Count];
        readonly Dictionary<long,Crash8Shape_> deform129Peers=new Dictionary<long,Crash8Shape_>(5);
        readonly float[] deform129Near=new float[Cars18.Count];
        int deform129Pending=-1;
        internal void Deform129Near(int id,float distance){
            if((uint)id>=Cars18.Count||deform129Spare[id]!=null)return;
            float d=distance+1;
            if(deform129Near[id]==0||deform129Near[id]>d)deform129Near[id]=d;
        }
        Crash8Shape_ Deform129Peer(long key,int which){
            if(!deform124Friends.TryGetValue(key,out var model)||!model)return null;
            var stock=Crash8Prepare(which);
            var shape=new Crash8Shape_{root=model,gt=stock.gt,template=stock};
            var cage=Deform124Bounds(new Wreck31Car(key,default,Quaternion.identity));
            if(stock.deform129Lead!=null)Deform129Panel(shape,stock.deform129Lead,cage);
            Crash8Cover(shape.lamp,model,"Crash8 lamp cracks",crash8CrackInk);
            Crash8Cover(shape.screen,model,"Crash8 window cracks",crash8CrackInk);
            return shape;
        }
        Crash8Shape_ Deform124View(Wreck31Record r){
            int which=Deform124Model(r.car.key);
            if(which>=0){
                if(r.car.key==Wreck31Own(Coop16Me,which==1)||
                    loaned78&&r.car.key==Dealer126LoanKey(Coop16Me,OwnModel78))return Crash8Prepare(which);
                deform129Peers.TryGetValue(r.car.key,out var peer);
                deform129Peers.Remove(r.car.key);
                return peer??Deform129Peer(r.car.key,which);
            }
            int id=r.car.type;
            if((uint)id>=Cars18.Count||town==null)return null;
            var shape=deform129Spare[id];
            deform129Spare[id]=null;
            if(shape==null)shape=Deform129Shell(id,r.deform124.bounds);
            if(shape!=null)crash8Dents++;
            return shape;
        }
        static void Deform129Copy(Crash8Shape_ shape,Mesh source,bool glass,Bounds cage){
            var copy=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=source.name};
            var part=new Crash8Part{stock=source,copy=copy,toBody=Matrix4x4.identity,bounds=source.bounds,glass=glass};
            part.skin=new Deform124Skin(source,part.toBody,cage,!glass);
            part.skin.Deform129Prepare(copy);
            shape.Deform129Add(part);
        }
        Crash8Shape_ Deform129Shell(int id,Bounds cage){
            var shell=town.Deform124Stock(id);
            if(!shell||!shell.isReadable)return null;
            var shape=new Crash8Shape_{fleet=true,deform129Type=id};
            Deform129Copy(shape,shell,false,cage);
            return shape;
        }
        void Deform129Glass(Crash8Shape_ shape,Bounds cage){
            var pane=town.Deform124Windows(shape.deform129Type);
            if(pane&&pane.isReadable&&pane.vertexCount!=0)Deform129Copy(shape,pane,true,cage);
            Crash8Inked();
            Crash8Cover(shape.screen,transform,"Crash8 fleet cracks",crash8CrackInk);
            shape.screen.go.layer=0;
            if(shape.parent126)shape.screen.go.transform.SetParent(shape.parent126,false);
            shape.screen.go.GetComponent<MeshRenderer>().enabled=shape.parent126;
        }
        Bounds Deform129Cage(int type)=>Deform124Bounds(new Wreck31Car(1,default,Quaternion.identity,type));
        void Deform129Nearby(){
            if(!crash8Built||town==null||Valley.Headless)return;
            if(deform129Pending>=0){
                var spare=deform129Spare[deform129Pending];
                deform129Pending=-1;
                if(spare!=null){
                    Deform129Glass(spare,Deform129Cage(spare.deform129Type));
                    town.Deform129Stand(spare.parts[0].copy,spare.parts.Count>1?spare.parts[1].copy:null);
                }
                return;
            }
            foreach(var pair in deform129Peers){
                int which=Deform124Model(pair.Key);
                if(which<0)continue;
                if(pair.Value==null){deform129Peers[pair.Key]=Deform129Peer(pair.Key,which);return;}
                if(pair.Value.template==null)continue;
                Deform124BindPeer(pair.Value,Deform124Bounds(new Wreck31Car(pair.Key,default,Quaternion.identity)));
                return;
            }
            if(tune18Key>=0)Deform129Near(tune18Key,0);
            float best=float.MaxValue;
            int id=-1;
            for(int i=0;i<deform129Near.Length;i++){
                if(deform129Near[i]>0&&deform129Near[i]<best&&deform129Spare[i]==null){
                    best=deform129Near[i];id=i;
                }
                deform129Near[i]=0;
            }
            if(id<0)return;
            deform129Spare[id]=Deform129Shell(id,Deform129Cage(id));
            deform129Pending=id;
        }
        void Deform129Free(){
            foreach(var shape in deform129Peers.Values)if(shape!=null)Deform124Destroy(shape);
            deform129Peers.Clear();
            foreach(var spare in deform129Spare)if(spare!=null){
                spare.fleet=false;
                Deform124Destroy(spare);
            }
            Array.Clear(deform129Spare,0,deform129Spare.Length);
            deform129Pending=-1;
        }
        static bool Deform129Panel(Crash8Shape_ shape,Crash8Part p,Bounds cage){
            if(!p.filter||p.filter.transform.parent!=shape.template.root)return false;
            var child=shape.root.GetChild(p.filter.transform.GetSiblingIndex());
            if(!child.TryGetComponent<MeshFilter>(out var filter))return false;
            var copy=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=p.stock.name};
            p.skin.Deform129Prepare(copy);
            var view=child.GetComponent<MeshRenderer>();
            var one=new Crash8Part{filter=filter,view=view,copy=copy,stock=p.stock,materials=view.sharedMaterials,
                toBody=p.toBody,bounds=p.bounds,glass=p.glass,lens=p.lens,paint=p.paint};
            one.skin=new Deform124Skin(copy,p.toBody,cage,p.paint);
            shape.Deform129Add(one);
            return true;
        }
        void Deform124BindPeer(Crash8Shape_ shape,Bounds cage){
            var stock=shape.template;
            while(shape.next<stock.parts.Count){
                var p=stock.parts[shape.next++];
                if(p==stock.deform129Lead&&shape.deform129Lead?.stock==p.stock){
                    // Bind paint first but keep cut order and tied plate samples identical.
                    shape.parts.Remove(shape.deform129Lead);
                    shape.parts.Add(shape.deform129Lead);
                    continue;
                }
                if(Deform129Panel(shape,p,cage))return;
            }
            shape.template=null;
            Deform124Layers(shape);
        }
        internal Mesh Deform124Fleet(Vector3 pos,int id,out Mesh glass,out int parts){
            glass=null;parts=0;
            if(!wreck31Look.TryGetValue(Coop16CarKey(Move10Map(pos)),out var r))return null;
            var state=r.deform124;
            if(state==null||!state.ready||state.shape==null||state.shape.root||state.shape.parts.Count==0)return null;
            var body=state.shape;
            if(body.parts[0].stock!=town.Deform124Stock(id))return null;
            parts=r.damage.deform124Parts;
            if(body.parts.Count>1)glass=body.parts[1].copy;
            return body.parts[0].copy;
        }
        internal void Deform124Pane(Mesh shell,Transform parent,Material trim){
            foreach(var r in wreck31Live){
                var shape=r.deform124?.shape;
                if(shape==null||shape.root||shape.parts.Count==0||shape.parts[0].copy!=shell)continue;
                shape.parent126=parent;
#if AMHERST_TESTS
                if(deform129Tracing&&r.deform124.deform129First<0&&shape.deform129Lead.skin.Deform129Moved)
                    r.deform124.deform129First=Time.frameCount;
#endif
                if(Deform126Trim(r.car.type))shape.trim126=trim;
                // A distant crash can release a mirror before its fleet renderer is bound.
                foreach(var piece in deform126Loose)
                    if(piece?.dent154MirrorOwner==r.deform124&&piece.view)Dent214Mirror(piece.view,shape);
                if(!shape.screen.go)break;
                shape.screen.go.transform.SetParent(parent,false);
                Deform126Parent(shape,parent);
                shape.screen.go.GetComponent<MeshRenderer>().enabled=true;
                break;
            }
        }
        void Deform124Details(Deform124Worker w,Crash8Shape_ body){
            var r=w.record;var state=r.deform124;
            var value=state.result;
            state.meshBytes=0;body.deepest=value.peak;
            foreach(var p in body.parts)state.meshBytes+=p.skin.MeshBytes+(p.dent243Back?p.skin.Dent243Bytes:0);
            static int Bytes(Crash8Layer layer)=>88*((layer.mesh?layer.mesh.vertexCount:0)+(layer.dent243Back?layer.dent243Back.vertexCount:0));
            state.meshBytes+=Bytes(body.dent243Gap)+Bytes(body.dent243Flap)+Bytes(body.screen)+Bytes(body.lamp);
            if(body.personal&&w.job.patch.count>0)body.hits++;
        }
        static void Deform124Reset(Crash8Shape_ body){
            foreach(var p in body.parts){
                p.dent243Revision=0;p.moved=false;
                if(!p.filter)continue;
                p.filter.sharedMesh=p.stock;
                if(p.split!=0){
                    p.split=0;
                    p.view.sharedMaterials=p.materials;
                }
            }
        }
        void Crash8Mend(int which){
            var body=crash8Bodies[which];
            if(body==null)return;
            if(!body.dent243Dirty&&body.hits==0&&body.dent243Revision==0)return;
            body.dent243Dirty=false;body.dent243Revision=0;
            Deform124Reset(body);
            body.sprung126=0;
            foreach(var p in body.parts)p.skin.Reset(p.copy);
            static void Clear(Crash8Layer layer){
                layer.dent243Revision=0;layer.dent243Visible=layer.dent243Show=false;
                if(layer.go)layer.go.SetActive(false);
            }
            Clear(body.dent243Gap);Clear(body.dent243Flap);
            Clear(body.screen);Clear(body.lamp);
            body.deepest=0;body.hits=0;
        }
        void Deform124Destroy(Crash8Shape_ body){
            if(body.fleet)crash8Dents--;
            Deform124Reset(body);
            foreach(var p in body.parts){
                p.skin?.Dispose();
                if(p.copy)Destroy(p.copy);
                if(p.dent243Back)Destroy(p.dent243Back);
            }
            if(body.dent208Welds.IsCreated)body.dent208Welds.Dispose();
            static void Drop(Crash8Layer layer){
                if(layer.dent243Back)Destroy(layer.dent243Back);
                if(layer.mesh)Destroy(layer.mesh);
                if(layer.go){layer.go.SetActive(false);Destroy(layer.go);}
            }
            Drop(body.dent243Gap);Drop(body.dent243Flap);
            Drop(body.screen);Drop(body.lamp);
        }
        void Crash8DamageDispose(){
            Deform124Dispose();
            for(int i=0;i<2;i++){
                if(crash8Bodies[i]!=null)Deform124Destroy(crash8Bodies[i]);
                crash8Bodies[i]=null;
            }
            if(crash8CrackInk)Destroy(crash8CrackInk);
            if(crash8Cracks)Destroy(crash8Cracks);
            if(crash8DeadLamp)Destroy(crash8DeadLamp);
        }
    }
    public sealed partial class Neighborhood
    {
        internal void Deform129Stand(Mesh shell,Mesh pane)=>fleet.Deform129Stand(shell,pane);
        internal Mesh Deform124Stock(int type)=>fleet?.Crash8Shell(type);
        internal Mesh Deform124Windows(int type)=>fleet?.Deform124Glass(type);
    }
}
