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
            internal Deform124Skin skin;
            internal NativeArray<Vector3> rest=>skin.Rest;
            internal NativeArray<Vector3> flat=>skin.Flat;
            internal NativeArray<Vector3> work=>skin.Work;
            internal NativeArray<Vector3> normals=>skin.Normals;
            internal NativeArray<int> triangles=>skin.Triangles;
            internal Matrix4x4 toBody;
            internal Material[] materials,broken;
            internal Bounds bounds;
            internal Vector3 home;
            internal Quaternion restTurn;
            internal bool paint,lens,glass,moved;
            internal int mount,split;
            internal int[] lampIndices;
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
            public bool gt,personal,fleet;
            internal Crash8Shape_ template;
            internal int next;
            public Vector3 screenAt;
            internal Pane80 pane80;
        }
        struct Crash8Blow { public Vector3 centre,inward,slide;public float dv;public bool scrape; }
        readonly Crash8Shape_[] crash8Bodies=new Crash8Shape_[2];
        internal static int impactFrame38=-1;
        readonly Dictionary<long,Transform> deform124Friends=new Dictionary<long,Transform>(5);
        Material crash8CrackInk,crash8DeadLamp;
        Texture2D crash8Cracks;
        const float Crash8MaxDent=.92f,Crash8WheelKeep=.41f,Crash8FlankMost=.21f;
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
                var part=new Crash8Part{filter=filter,view=view,stock=stock,copy=copy,
                    toBody=body.worldToLocalMatrix*filter.transform.localToWorldMatrix,materials=view.sharedMaterials};
                part.skin=new Deform124Skin(copy,part.toBody,cage);
                var box=Deform124Measure(part);
                var m=view.sharedMaterial;
                part.paint=m!=null&&(m==paintA||m==paintB||m==paintC);
                part.lens=m!=null&&m==lens&&box.max.z>1.5f;
                part.glass=m!=null&&m==windshield;
                if(part.glass)SamplePane80(made.pane80,copy.vertices,copy.triangles,part.toBody);
                Deform124Mount(part);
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
            Deform124Layers(made);
            Crash8Cover(made.scratch,root,"Crash8 scrapes",Car10Ink(made));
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

        static Bounds Deform124Measure(Crash8Part p){
            var box=p.copy.bounds;
            var extent=box.extents;
            var a=p.toBody.MultiplyVector(Vector3.right*extent.x);
            var b=p.toBody.MultiplyVector(Vector3.up*extent.y);
            var c=p.toBody.MultiplyVector(Vector3.forward*extent.z);
            static Vector3 Abs(Vector3 v)=>new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
            return p.bounds=new Bounds(p.toBody.MultiplyPoint3x4(box.center),2*(Abs(a)+Abs(b)+Abs(c)));
        }
        static void Deform124Mount(Crash8Part p){
            var t=p.filter.transform;
            p.home=t.localPosition;p.restTurn=t.localRotation;
            var b=p.bounds;var v=b.center;
            // A single welded body must stay in one piece. Only separate mounts can hang loose.
            if(!p.glass&&!p.lens){
                if(Mathf.Abs(v.x)>.84f&&b.size.z<.38f&&v.y>.74f&&v.y<1.24f)
                    p.mount=v.x<0?Solver.LeftMirror:Solver.RightMirror;
                else if(Mathf.Abs(v.z)>1.8f&&b.size.z<.72f&&b.size.x>1.15f&&v.y<.63f)
                    p.mount=v.z<0?Solver.Back:Solver.Front;
                else if(p.paint&&b.size.x>1&&b.min.z>.42f&&v.y>.66f)p.mount=Solver.Hood;
                else if(p.paint&&Mathf.Abs(v.x)>.63f&&b.size.z>.72f&&b.size.z<1.8f&&Mathf.Abs(v.z)<.6f)
                    p.mount=v.x<0?Solver.LeftDoor:Solver.RightDoor;
            }
        }
        void Deform124Layers(Crash8Shape_ body){
            int panes=0,bulbs=0;
            foreach(var p in body.parts){
                if(p.glass)panes+=p.triangles.Length*2;
                if(!p.lens)continue;
                bulbs+=p.triangles.Length;p.lampIndices=new int[p.triangles.Length];
                p.broken=new[]{p.materials[0],crash8DeadLamp};
            }
            static void Reserve(Crash8Layer layer,int count){
                layer.points.Capacity=layer.normals.Capacity=layer.uv.Capacity=layer.indices.Capacity=count;
            }
            Reserve(body.screen,panes);Reserve(body.lamp,bulbs);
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

#if AMHERST_TESTS
        static float Crash8Axle(Vector3 p,bool gt,out float axle){
            float front=gt?1.486f:1.325f,rear=-1.32f,y=p.y-.37f;
            float a=(p.z-front)*(p.z-front)+y*y,b=(p.z-rear)*(p.z-rear)+y*y;
            axle=a<b?front:rear;
            return Mathf.Sqrt(Mathf.Min(a,b));
        }
#endif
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
                    if(mid.y<.58f||(mid-body.screenAt).sqrMagnitude>1.25f)continue;
                    bool sidePane=Mathf.Abs(mid.x)>.57f&&Mathf.Abs(mid.z)<.95f;
                    if(sidePane&&Mathf.Abs(body.screenAt.x)<.47f)continue;
                    for(int side=0;side<2;side++){
                        int at=layer.points.Count;
                        for(int k=0;k<3;k++){
                            var p=k==0?pa:k==1?pb:pc;
                            var n=part.toBody.MultiplyVector(part.normals[k==0?a:k==1?b:c]).normalized*(side==0?1:-1);
                            layer.points.Add(p+n*.004f);layer.normals.Add(n);
                            float across=sidePane?p.z-body.screenAt.z:p.x-body.screenAt.x;
                            layer.uv.Add(new Vector2(across/1.15f+.5f,(p.y-body.screenAt.y)/.75f+.5f));
                        }
                        layer.indices.Add(at);layer.indices.Add(at+(side==0?1:2));layer.indices.Add(at+(side==0?2:1));
                    }
                }
            }
        }
        // Split the headlight lens: the broken side turns dark and crazed.
        void Crash8Lamps(Crash8Shape_ body,int mask,bool sound){
            var layer=body.lamp;
            layer.Clear();
            foreach(var p in body.parts){
                if(!p.lens)continue;
                var tri=p.triangles;
                int good=0,bad=tri.Length;
                for(int t=0;t<tri.Length;t+=3){
                    int a=tri[t],b=tri[t+1],c=tri[t+2];
                    float x=p.toBody.MultiplyPoint3x4((p.rest[a]+p.rest[b]+p.rest[c])/3).x;
                    bool dead=(mask&(x>0?Solver.RightLamp:Solver.LeftLamp))!=0;
                    int j=dead?(bad-=3):good;
                    if(!dead)good+=3;
                    p.lampIndices[j]=a;p.lampIndices[j+1]=b;p.lampIndices[j+2]=c;
                }
                if(good==tri.Length)continue;
                if(p.split!=mask){
                    p.split=mask;
                    p.copy.subMeshCount=2;
                    p.copy.SetTriangles(p.lampIndices,0,good,0,false);
                    p.copy.SetTriangles(p.lampIndices,bad,tri.Length-bad,1,false);
                    p.view.sharedMaterials=p.broken;
                    if(sound)LifeFx82("fx.lens82",p.view.bounds.center,.35f);
                }
                float cx=(p.bounds.max.x+Mathf.Max(0,p.bounds.min.x))*.5f;
                for(int j=bad;j<tri.Length;j++){
                    int i=p.lampIndices[j];
                    var v=p.toBody.MultiplyPoint3x4(p.work[i]);
                    var n=p.toBody.MultiplyVector(p.normals[i]).normalized;
                    layer.indices.Add(layer.points.Count);layer.points.Add(v+n*.005f);layer.normals.Add(n);
                    layer.uv.Add(new Vector2((Mathf.Abs(v.x)-Mathf.Abs(cx))/.34f+.5f,(v.y-p.bounds.center.y)/.2f+.5f));
                }
            }
        }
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

        void Deform124Friend(long key,Transform model,int which){
            deform124Friends[key]=model;
            // The source may already have decals from this machine's driver.
            foreach(Transform t in model)if(t.name.StartsWith("Crash8 ",StringComparison.Ordinal))t.gameObject.SetActive(false);
            var local=crash8Bodies[which];
            if(local!=null)foreach(var p in local.parts){
                if(!p.filter||p.filter.transform.parent!=local.root)continue;
                var child=model.GetChild(p.filter.transform.GetSiblingIndex());
                if(child.TryGetComponent<MeshFilter>(out var filter))filter.sharedMesh=p.stock;
                if(p.mount!=0)child.SetLocalPositionAndRotation(p.home,p.restTurn);
                if(p.split!=0)child.GetComponent<MeshRenderer>().sharedMaterials=p.materials;
            }
            if(wreck31.TryGetValue(key,out var r)&&r.deform124!=null&&r.deform124.running==null)Deform124Queue(r,default);
        }
        void Deform124DropFriend(Transform model){
            long key=0;
            foreach(var pair in deform124Friends)if(pair.Value==model){key=pair.Key;break;}
            if(key==0)return;
            deform124Friends.Remove(key);
            if(!wreck31.TryGetValue(key,out var r)||r.deform124==null)return;
            Deform124Drain(r);
            if(r.deform124.shape!=null)Deform124Destroy(r.deform124.shape);
            r.deform124.shape=null;r.deform124.ready=false;
        }
        Crash8Shape_ Deform124View(Wreck31Record r){
            int which=Deform124Model(r.car.key);
            if(which>=0&&(r.car.key==Wreck31Own(Coop16Me,which==1)||
                loaned78&&r.car.key==Dealer126LoanKey(Coop16Me,OwnModel78)))return Crash8Prepare(which);
            if(which>=0&&!deform124Friends.ContainsKey(r.car.key))return null;
            var shape=new Crash8Shape_();
            if(which>=0){
                if(!deform124Friends.TryGetValue(r.car.key,out var model)||!model)return null;
                var stock=Crash8Prepare(which);
                shape.root=model;shape.gt=stock.gt;
                shape.template=stock;
                Crash8Cover(shape.lamp,model,"Crash8 lamp cracks",crash8CrackInk);
                Crash8Cover(shape.screen,model,"Crash8 window cracks",crash8CrackInk);
            }else{
                if(r.car.type<0||town==null)return null;
                var shell=town.Deform124Stock(r.car.type);
                if(!shell||!shell.isReadable)return null;
                void Add(Mesh m,bool pane){
                    if(!m||!m.isReadable||m.vertexCount==0)return;
                    var copy=Instantiate(m);copy.MarkDynamic();
                    var part=new Crash8Part{stock=m,copy=copy,toBody=Matrix4x4.identity,bounds=m.bounds,glass=pane};
                    part.skin=new Deform124Skin(copy,part.toBody,r.deform124.bounds);
                    shape.parts.Add(part);
                }
                Add(shell,false);Add(town.Deform124Windows(r.car.type),true);
                shape.fleet=true;crash8Dents++;
                Crash8Inked();
                Deform124Layers(shape);
                Crash8Cover(shape.screen,transform,"Crash8 fleet cracks",crash8CrackInk);
                shape.screen.go.layer=0;
                shape.screen.go.GetComponent<MeshRenderer>().enabled=false;
            }
            return shape;
        }
        // Remote models can have dozens of renderers. Bind one per available slice.
        void Deform124BindPeer(Crash8Shape_ shape,Wreck31Record r){
            var stock=shape.template;
            var model=shape.root;
            while(shape.next<stock.parts.Count){
                var p=stock.parts[shape.next++];
                if(!p.filter||p.filter.transform.parent!=stock.root)continue;
                var child=model.GetChild(p.filter.transform.GetSiblingIndex());
                if(!child.TryGetComponent<MeshFilter>(out var filter))continue;
                var copy=Instantiate(p.copy);
                copy.name=p.stock.name;copy.SetVertices(p.rest);copy.SetNormals(p.flat);p.skin.RestoreTangents(copy);
                if(p.split!=0){copy.subMeshCount=1;copy.SetIndices(p.triangles,MeshTopology.Triangles,0);}
                copy.RecalculateBounds();
                var view=child.GetComponent<MeshRenderer>();
                var one=new Crash8Part{filter=filter,view=view,copy=copy,stock=p.stock,materials=view.sharedMaterials,
                    toBody=p.toBody,bounds=p.bounds,glass=p.glass,lens=p.lens,paint=p.paint,
                    mount=p.mount,home=p.home,restTurn=p.restTurn};
                one.skin=new Deform124Skin(copy,p.toBody,r.deform124.bounds);
                shape.parts.Add(one);
                return;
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
        internal void Deform124Pane(Mesh shell,Transform parent){
            foreach(var r in wreck31Live){
                var shape=r.deform124?.shape;
                if(shape==null||shape.root||shape.parts.Count==0||shape.parts[0].copy!=shell)continue;
                shape.screen.go.transform.SetParent(parent,false);
                shape.screen.go.GetComponent<MeshRenderer>().enabled=true;
                break;
            }
        }
        void Deform124Details(Deform124Worker w,Crash8Shape_ body){
            var r=w.record;var state=r.deform124;
            var value=state.result;
            int parts=r.damage.deform124Parts;
            state.meshBytes=0;body.deepest=value.peak;
            foreach(var p in body.parts){
                state.meshBytes+=p.skin.MeshBytes;
                if((p.mount&parts)==0||!p.filter)continue;
                bool mirror=(p.mount&(Solver.LeftMirror|Solver.RightMirror))!=0;
                bool hood=p.mount==Solver.Hood;
                float side=p.bounds.center.x<0?-1:1;
                var fall=mirror?new Vector3(0,-.074f,-.038f):hood?Vector3.up*.032f:Vector3.down*.021f;
                var twist=mirror?Quaternion.Euler(17,side*36,-side*48):hood?Quaternion.Euler(-3,0,0):Quaternion.Euler(0,0,side*1.4f);
                // Rotate about the part, not the origin of the imported car.
                var pivot=p.bounds.center;
                p.filter.transform.SetLocalPositionAndRotation(p.home+fall+pivot-twist*pivot,twist*p.restTurn);
            }
            if((parts&Solver.Glass)!=0){
                bool first=body.screen.indices.Count==0;
                body.screenAt=value.crack;
                body.screenAt.y=Mathf.Clamp(body.screenAt.y,.87f,state.bounds.max.y-.07f);
                body.screenAt.x=Mathf.Clamp(body.screenAt.x,-.7f,.7f);
                Crash8Screen(body);
                if(first&&w.job.patch.count>0&&body.screen.indices.Count>0)LifeFx82("fx.screen82",r.car.at+r.car.turn*body.screenAt,.36f);
            }
            int bulbs=parts&(Solver.RightLamp|Solver.LeftLamp);
            if(bulbs!=0&&body.root)Crash8Lamps(body,bulbs,w.job.patch.count>0);
            if(body.personal){
                if(w.job.patch.count>0)body.hits++;
                Car10Mark(body,w.mark);
            }
        }
        static void Deform124Reset(Crash8Shape_ body){
            foreach(var p in body.parts){
                if(!p.filter)continue;
                p.filter.sharedMesh=p.stock;p.moved=false;
                if(p.mount!=0)p.filter.transform.SetLocalPositionAndRotation(p.home,p.restTurn);
                if(p.split!=0){
                    p.split=0;p.copy.subMeshCount=1;
                    p.copy.SetIndices(p.triangles,MeshTopology.Triangles,0);
                    p.view.sharedMaterials=p.materials;
                }
            }
        }
        void Crash8Mend(int which){
            var body=crash8Bodies[which];
            if(body==null)return;
            Car10Clear(body);
            if(body.hits==0&&body.deepest==0&&(body.parts.Count==0||!body.parts[0].moved))return;
            Deform124Reset(body);
            foreach(var p in body.parts)p.skin.Reset(p.copy);
            static void Clear(Crash8Layer layer){layer.Clear();layer.dirty=false;layer.go.SetActive(false);}
            Clear(body.scratch);Clear(body.screen);Clear(body.lamp);
            body.deepest=0;body.hits=0;
        }
        void Deform124Destroy(Crash8Shape_ body){
            if(body.fleet)crash8Dents--;
            Deform124Reset(body);
            foreach(var p in body.parts){
                p.skin?.Dispose();
                if(p.copy)Destroy(p.copy);
            }
            static void Drop(Crash8Layer layer){if(layer.mesh)Destroy(layer.mesh);if(layer.go)Destroy(layer.go);}
            Drop(body.scratch);Drop(body.screen);Drop(body.lamp);
        }
        void Crash8DamageDispose(){
            Deform124Dispose();
            Car10Dispose();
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
        internal Mesh Deform124Stock(int type)=>fleet?.Crash8Shell(type);
        internal Mesh Deform124Windows(int type)=>fleet?.Deform124Glass(type);
    }
}
