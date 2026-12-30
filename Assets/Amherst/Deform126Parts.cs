using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using S=Amherst.Deform124Solver;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Material deform126Metal;
        sealed class Deform126Loose {
            internal Rigidbody rigid;
            internal Mesh mesh;
            internal MeshRenderer view;
            internal BoxCollider box;
            internal float life;
            internal bool deform129Reserved;
        }
        readonly Deform126Loose[] deform126Loose=new Deform126Loose[12];
        int deform126Next,deform129LooseReady;

        static bool Deform126Trim(int id)=>id==Cars18.Taxi||id==Cars18.Police||id==Cars18.Ambulance;
        static Deform126Steel Deform126Form(Wreck31Record r){
            var state=r.deform124;
            var size=state.bounds.size;
            int id=Deform124Type(r.car);
            var f=new Deform126Steel{flags=r.damage.deform124Parts,
                width=size.x*.5f,length=size.z*.5f,height=state.bounds.max.y};
            if(Deform124Model(r.car.key)>=0||id<0){
                f.lamp=new Vector3(.63f,.64f,state.bounds.max.z-.19f);
                f.axle=Deform124Model(r.car.key)==1?1.325f:1.486f;
                f.length=state.bounds.max.z;f.jamb=.87f;f.latch=-.62f;f.radius=.37f;f.deck=true;
            }else{
                var b=Cars18.Body(id);
                f.lamp=Cars18.V(b.head);f.lamp.x=Mathf.Abs(f.lamp.x);
                f.trim=Deform126Trim(id);
                f.axle=b.front;f.radius=b.radius;f.jamb=b.pieces[0].Pivot.z;
                f.latch=b.pieces[0].panel52.box.min.z;
                f.deck=id==Cars18.Sedan||id==Cars18.Muscle||id==Cars18.Taxi||id==Cars18.Police||
                    id==Cars18.Sedan2||id==Cars18.WhiteSedan||id==Cars18.Orchard124;
            }
            return f;
        }
        static MeshRenderer Deform126Make(string name,Transform parent,int layer,out Mesh mesh){
            mesh=new Mesh{name=name,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            mesh.MarkDynamic();
            var go=new GameObject(name){layer=layer};
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            return go.AddComponent<MeshRenderer>().Unbounced();
        }
        static void Deform126Parent(Crash8Shape_ body,Transform parent){
            void Attach(MeshRenderer v){
                if(!v)return;
                if(v.transform.parent!=parent){
                    v.transform.SetParent(parent,false);
                    if(v.TryGetComponent<Blur129>(out var history))history.Blur129Restart();
                }
                v.enabled=true;
            }
            Attach(body.gap126);Attach(body.metal126);Attach(body.flap126);
            if(body.flap126){
                var paint=body.trim126?body.trim126:parent.GetComponent<MeshRenderer>().sharedMaterial;
                body.flap126.sharedMaterial=paint;
                Blur129.MaterialPass(paint);
            }
        }
        static void Deform126Clear(Crash8Shape_ body,bool release){
            static void Clear(MeshRenderer v,bool release){
                if(!v)return;
                v.gameObject.SetActive(false);
                if(!release)return;
                Destroy(v.GetComponent<MeshFilter>().sharedMesh);Destroy(v.gameObject);
            }
            Clear(body.gap126,release);Clear(body.metal126,release);Clear(body.flap126,release);
            body.sprung126=0;
        }
        static void Deform126Layer(Deform124Worker w,Crash8Shape_ body,ref MeshRenderer view,string name,Material material,
            NativeList<Deform126Vertex> verts){
            if(verts.Length==0){if(view)view.gameObject.SetActive(false);return;}
            var parent=body.fleet?body.parent126:body.root;
            if(!view)view=Deform126Make(name,parent,body.fleet?0:8,out _);
            view.enabled=parent;
            view.sharedMaterial=material;
            Deform127Stream(w,view.GetComponent<MeshFilter>().sharedMesh,view.gameObject,verts);
        }
        void Deform127Overlay(Deform124Worker w,Crash8Layer layer,NativeList<Deform126Vertex> vertices,bool glass){
            if(!layer.mesh)return;
            if(vertices.Length==0){layer.go.SetActive(false);return;}
            if(glass&&w.deform127Sent==0&&!layer.go.activeSelf&&w.job.patch.count>0)
                LifeFx82("fx.screen82",w.record.car.at+w.record.car.turn*w.steel126.bend.crack,.36f);
            Deform127Stream(w,layer.mesh,layer.go,vertices);
        }
        static void Deform127Stream(Deform124Worker w,Mesh mesh,GameObject go,NativeList<Deform126Vertex> vertices,int loose=0){
            int n=vertices.Length,at=w.deform127Sent;
            const MeshUpdateFlags quiet=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
            if(at==0){
                if(n>4096&&go)go.SetActive(false);
                mesh.SetVertexBufferParams(n,deform124Layout);
                mesh.SetIndexBufferParams(n,IndexFormat.UInt32);
            }
            int count=Mathf.Min(n-at,4096);
            mesh.SetVertexBufferData(vertices.AsArray(),at,at,count,0,quiet);
            mesh.SetIndexBufferData(w.cut126.order.AsArray(),at,at,count,quiet);
            if(at+count<n){w.deform127Sent=at+count;return;}
            w.deform127Sent=0;
            var box=w.record.deform124.bounds;
            if(loose!=0)box=w.cut126.Deform129Bounds(loose);
            else box.Expand(2f);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,n){bounds=box,vertexCount=n},quiet);
            mesh.bounds=box;
            if(go&&!go.activeSelf)go.SetActive(true);
        }
        // Budget the cover, exposed edges and each dropped part independently.
        bool Deform126Upload(Deform124Worker w,Crash8Shape_ body,int step){
            var cuts=w.cut126;
            switch(step){
                case 0:
                    Deform126Layer(w,body,ref body.gap126,"Crash8 gaps",crash8DeadLamp,cuts.black);
                    break;
                case 1:
                    Deform129Metal();
                    Deform126Layer(w,body,ref body.metal126,"Crash8 metal",deform126Metal,cuts.steel);
                    break;
                case 2:
                    Material paint=null;
                    if(body.parent126)paint=body.trim126?body.trim126:body.parent126.GetComponent<MeshRenderer>().sharedMaterial;
                    else if(!body.fleet)foreach(var p in body.parts)if(p.paint&&p.view){paint=p.view.sharedMaterial;break;}
                    Deform126Layer(w,body,ref body.flap126,"Crash8 hood",paint,cuts.hood);
                    if(w.deform127Sent!=0)break;
                    if(cuts.hood.Length>0){
                        // The new cut has no matching triangles in the old hood.
                        Blur129.MaterialPass(paint);
                        Blur129.Track(body.flap126.transform);
                        if(body.flap126.TryGetComponent<Blur129>(out var history))history.Blur129Restart();
                    }
                    body.pin126=new Vector3(0,w.steel126.Cap,w.steel126.Hinge);
                    if((w.broken126&S.Hood)!=0)body.sprung126=1.4f;
                    Deform126Flap(w.record,0);
                    break;
                case 3:case 4:case 5:case 6:
                    int bit=step==3?S.LeftMirror:step==4?S.RightMirror:step==5?S.DropL126:S.DropR126;
                    if((w.broken126&bit)!=0&&cuts.Loose(bit).Length!=0)Deform126Drop(w,bit);
                    break;
                case 7:Deform127Overlay(w,body.screen,cuts.deform127Glass,true);break;
                case 8:Deform127Overlay(w,body.lamp,cuts.deform127Lens,false);break;
                default:return false;
            }
            return true;
        }
        void Deform126Flap(Wreck31Record r,float dt){
            var body=r.deform124.shape;
            if(!body.flap126||!body.flap126.gameObject.activeSelf)return;
            float velocity=dt>0?Vector3.Distance(r.car.at,body.last126)/dt:0;
            body.last126=r.car.at;
            float gust=Mathf.Clamp01((r.car.key==Wreck31Active&&motoring?Mathf.Abs(speed):velocity)/22);
            body.sprung126=Mathf.Max(0,body.sprung126-dt);
            float age=1.4f-body.sprung126;
            float bounce=body.sprung126>0?Mathf.Exp(-age*2.8f)*Mathf.Sin(age*17)*24:0;
            float angle=Mathf.Max(2,9+bounce+gust*(6+Mathf.Sin(Valley.Time*15)*5));
            Doors18.Turn(body.flap126.transform,body.pin126,Quaternion.Euler(-angle,0,0));
        }

        void Deform129Metal(){
            if(deform126Metal)return;
            deform126Metal=new Material(crash8DeadLamp){name="Exposed steel"};
            deform126Metal.SetColor("_BaseColor",new Color(.47f,.51f,.54f));
            deform126Metal.SetFloat("_Smoothness",.44f);deform126Metal.SetFloat("_Metallic",.76f);
        }
        bool Deform129Loose(){
            if(!crash8Built)return false;
            if(!Valley.Headless&&crash8DeadLamp&&!deform126Metal){Deform129Metal();return true;}
            if(deform129LooseReady>=deform126Loose.Length)return false;
            Deform129Piece(deform129LooseReady++);
            return true;
        }
        Deform126Loose Deform129Piece(int index){
            var piece=deform126Loose[index];
            if(piece==null){
                piece=deform126Loose[index]=new Deform126Loose();
                GameObject go;
                if(Valley.Headless)go=new GameObject("Loose car part"){layer=Solid8DebrisLayer};
                else{
                    piece.view=Deform126Make("Loose car part",null,Solid8DebrisLayer,out piece.mesh);
                    go=piece.view.gameObject;
                }
                go.SetActive(false);
                piece.box=go.AddComponent<BoxCollider>();
                piece.rigid=go.AddComponent<Rigidbody>();
                piece.rigid.interpolation=RigidbodyInterpolation.Interpolate;
                piece.rigid.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                if(piece.view)Blur129.Track(go.transform,piece.rigid);
            }
            return piece;
        }
        void Deform126Drop(Deform124Worker worker,int bit){
            var piece=worker.deform129Piece;
            if(piece==null){
                // Six workers can each reserve one of the twelve until its last slice.
                while(deform126Loose[deform126Next]?.deform129Reserved==true)
                    deform126Next=(deform126Next+1)%deform126Loose.Length;
                piece=worker.deform129Piece=Deform129Piece(deform126Next);
                deform126Next=(deform126Next+1)%deform126Loose.Length;
                piece.deform129Reserved=true;
                piece.rigid.gameObject.SetActive(false);
                piece.life=0;
            }
            // Check the shared budget between the final mesh upload and waking the body.
            if(piece.view&&worker.deform127Sent>=0){
                Deform127Stream(worker,piece.mesh,null,worker.cut126.Loose(bit),bit);
                if(worker.deform127Sent==0)worker.deform127Sent=-1;
                return;
            }
            worker.deform127Sent=0;
            piece.deform129Reserved=false;worker.deform129Piece=null;
            var rigid=piece.rigid;
            var car=worker.record.car;
            bool mirror=bit==S.LeftMirror||bit==S.RightMirror;
            float side=bit==S.LeftMirror||bit==S.DropL126?-1:1;
            var form=worker.steel126;
            // The authority can place the same solid without loading the render mesh.
            var mount=mirror?new Vector3(side*(form.width+.055f),form.height*.68f,form.jamb-.22f):
                new Vector3(side*form.lamp.x,form.lamp.y,form.lamp.z);
            piece.box.size=mirror?new Vector3(.19f,.13f,.13f):new Vector3(.31f,.15f,.17f);
            if(piece.view){
                piece.view.sharedMaterial=mirror?crash8DeadLamp:deform126Metal;
                Blur129.MaterialPass(piece.view.sharedMaterial);
            }
            var center=piece.mesh?piece.mesh.bounds.center:mount;
            piece.box.center=center;
            rigid.mass=mirror?.66f:1.45f;
            var release=mount-center+new Vector3(side*(mirror?.23f:.1f),0,mirror?0:.34f);
            rigid.transform.SetPositionAndRotation(car.at+car.turn*release,car.turn);
            rigid.gameObject.SetActive(true);
            rigid.ResetCenterOfMass();rigid.ResetInertiaTensor();
            rigid.linearVelocity=car.turn*new Vector3(side*1.4f,.45f,mirror?-.88f:1.18f);
            rigid.angularVelocity=car.turn*new Vector3(4,side*5,side*3);
            piece.life=14;
        }
        void Deform126Sweep(float dt){
            foreach(var piece in deform126Loose){
                if(piece==null||piece.life<=0)continue;
                piece.life-=dt;
                if(piece.life<=0)piece.rigid.gameObject.SetActive(false);
            }
        }
        void Deform126Dispose(){
            // Leaving the game removes the loose parts before this runs.
            foreach(var p in deform126Loose)if(p!=null){Destroy(p.mesh);if(p.rigid)Destroy(p.rigid.gameObject);}
            System.Array.Clear(deform126Loose,0,deform126Loose.Length);
            deform129LooseReady=0;
            if(deform126Metal)Destroy(deform126Metal);
        }
    }
}
