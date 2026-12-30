using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using S=Amherst.Deform124Solver;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly VertexAttributeDescriptor[] deform124Layout={
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4)
        };

        Material deform126Metal;
        MaterialPropertyBlock dent214Finish;
        readonly Material[] dent223MirrorFinish=new Material[2],dent223Single=new Material[1];
        sealed class Deform126Loose {
            internal Rigidbody rigid;
            internal Mesh mesh;
            internal MeshRenderer view;
            internal BoxCollider box;
            internal float life;
            internal Deform124State dent154MirrorOwner,dent243Owner;
            internal bool deform129Reserved;
            internal Deform124Worker dent243Waiting;
            internal int dent243Bit;
            internal Vector3 dent243Release;
        }
        readonly Deform126Loose[] deform126Loose=new Deform126Loose[24];
        int deform126Next,deform129LooseReady;

        static bool Deform126Trim(int id)=>id==Cars18.Taxi||id==Cars18.Police||id==Cars18.Ambulance;
        static Deform126Steel Deform126Form(Wreck31Record r){
            var state=r.deform124;
            var size=state.bounds.size;
            int id=Deform124Type(r.car);
            var f=new Deform126Steel{flags=r.damage.deform124Parts,
                width=size.x*.5f,length=size.z*.5f,height=state.bounds.max.y};
            if(Deform124Model(r.car.key)>=0||id<0){
                f.dent214Sport=true;f.dent223Coupe=Deform124Model(r.car.key)==1;
                f.lamp=new Vector3(.63f,.64f,state.bounds.max.z-.19f);
                f.dent152Axle=1.38f;f.dent152Radius=.34f;f.dent156InnerTread=.55f;
                f.dent152Tail=new Vector3(.64f,.73f,state.bounds.min.z+.12f);
                f.length=state.bounds.max.z;f.jamb=.87f;f.latch=-.62f;
            }else{
                var b=Cars18.Body(id);
                f.dent227Body=id;
                f.lamp=Cars18.V(b.head);f.lamp.x=Mathf.Abs(f.lamp.x);
                f.dent152Tail=Cars18.V(b.tail);f.dent152Tail.x=Mathf.Abs(f.dent152Tail.x);
                f.dent152Axle=b.front;f.dent152Radius=b.radius;f.dent156InnerTread=b.track-b.tread*.5f;
                f.jamb=b.pieces[0].Pivot.z;
                f.latch=b.pieces[0].panel52.box.min.z;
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
            Attach(body.gap126);Attach(body.flap126);
            if(body.flap126){
                var paint=body.trim126?body.trim126:parent.GetComponent<MeshRenderer>().sharedMaterial;
                body.flap126.sharedMaterial=paint;
                Blur129.MaterialPass(paint);
            }
        }
        static void Deform126Layer(Deform124Worker w,Crash8Shape_ body,Crash8Layer layer,ref MeshRenderer view,string name,Material material,
            NativeList<Deform126Vertex> verts){
            layer.dent243Show=verts.Length!=0;
            if(!layer.dent243Show)return;
            var parent=body.fleet?body.parent126:body.root;
            if(!view){
                view=Deform126Make(name,parent,body.fleet?0:8,out layer.mesh);
                layer.go=view.gameObject;
                layer.dent243Filter=view.GetComponent<MeshFilter>();
                layer.go.SetActive(false);
                w.deform127Sent=-2;
                return;
            }
            layer.dent243Material=material;
            Deform127Stream(w,layer.Dent243Target(),verts);
        }
        void Deform127Overlay(Deform124Worker w,Crash8Layer layer,NativeList<Deform126Vertex> vertices){
            layer.dent243Show=layer.mesh&&vertices.Length!=0;
            if(layer.dent243Show)Deform127Stream(w,layer.Dent243Target(),vertices);
        }
        static void Deform127Stream(Deform124Worker w,Mesh mesh,NativeList<Deform126Vertex> vertices,int loose=0){
            int n=vertices.Length,at=w.deform127Sent;
            const MeshUpdateFlags quiet=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
            // Separate first use, buffer setup and data transfer. Loose parts have their own stages.
            if(at==0||at==-2){
                if(loose==0||mesh.vertexCount<n||mesh.subMeshCount>1){
                    mesh.SetVertexBufferParams(n,deform124Layout);
                    mesh.SetIndexBufferParams(n,IndexFormat.UInt32);
                }
                at=0;
            }
            int count=Mathf.Min(n-at,4096);
            mesh.SetVertexBufferData(vertices.AsArray(),at,at,count,0,quiet);
            mesh.SetIndexBufferData(w.cut126.order.AsArray(),at,at,count,quiet);
            if(at+count<n){w.deform127Sent=at+count;return;}
            w.deform127Sent=0;
            var box=w.record.deform124.bounds;
            if(loose!=0)box=w.cut126.Deform129Bounds(loose);
            else box.Expand(2f);
            int glass=loose==S.LeftMirror?w.cut126.dent223Glass[0]:loose==S.RightMirror?w.cut126.dent223Glass[1]:0;
            bool split=glass>0&&glass<n;
            mesh.subMeshCount=split?2:1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,split?glass:n){bounds=box,vertexCount=n},quiet);
            if(split)mesh.SetSubMesh(1,new SubMeshDescriptor(glass,n-glass){bounds=box,vertexCount=n},quiet);
            mesh.bounds=box;
            mesh.UploadMeshData(false);
        }
        // Budget each detached part independently.
        bool Deform126Upload(Deform124Worker w,Crash8Shape_ body,int step){
            var cuts=w.cut126;
            switch(step){
                case 0:
                    Deform126Layer(w,body,body.dent243Gap,ref body.gap126,"Crash8 gaps",crash8DeadLamp,cuts.black);
                    break;
                case 1:
                    Material paint=null;
                    if(body.parent126)paint=body.trim126?body.trim126:body.parent126.GetComponent<MeshRenderer>().sharedMaterial;
                    else if(!body.fleet)foreach(var p in body.parts)if(p.paint&&p.view){paint=p.view.sharedMaterial;break;}
                    Deform126Layer(w,body,body.dent243Flap,ref body.flap126,"Crash8 hood",paint,cuts.hood);
                    if(w.deform127Sent!=0)break;
                    if(cuts.hood.Length>0){
                        // The new cut has no matching triangles in the old hood.
                        Blur129.MaterialPass(paint);
                        Blur129.Track(body.flap126.transform);
                    }
                    break;
                case 2:case 3:case 4:case 5:
                    int bit=step==2?S.LeftMirror:step==3?S.RightMirror:step==4?S.DropL126:S.DropR126;
                    if((w.broken126&bit)!=0&&cuts.Loose(bit).Length!=0)Deform126Drop(w,bit);
                    break;
                case 6:Deform127Overlay(w,body.screen,cuts.deform127Glass);break;
                case 7:Deform127Overlay(w,body.lamp,cuts.deform127Lens);break;
                default:return false;
            }
            return true;
        }
        void Dent243Layers(Deform124Worker w,Crash8Shape_ body,int revision){
            void Publish(Crash8Layer layer,MeshRenderer view){
                if(view&&layer.dent243Show){
                    view.enabled=!body.fleet||body.parent126;
                    view.sharedMaterial=layer.dent243Material;
                }
                layer.Dent243Publish(revision);
            }
            Publish(body.dent243Gap,body.gap126);
            Publish(body.dent243Flap,body.flap126);
            if(body.dent243Flap.dent243Show){
                if(body.flap126.TryGetComponent<Blur129>(out var history))history.Blur129Restart();
                body.pin126=new Vector3(0,w.steel126.Cap,w.steel126.Hinge);
                if((w.broken126&S.Hood)!=0)body.sprung126=1.4f;
                Deform126Flap(w.record,0);
            }
            if(body.screen.dent243Show&&!body.screen.go.activeSelf&&(w.steel126.flags&S.Glass)!=0&&w.job.patch.count>0)
                LifeFx82("fx.screen82",w.record.car.at+w.record.car.turn*w.steel126.bend.crack,.36f);
            body.screen.Dent243Publish(revision);
            body.lamp.Dent243Publish(revision);
            foreach(var piece in deform126Loose)if(piece?.dent243Waiting==w)Dent243Wake(w,piece);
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
            dent214Finish=new MaterialPropertyBlock();
            deform126Metal=new Material(crash8DeadLamp){name="Exposed steel"};
            deform126Metal.SetColor("_BaseColor",new Color(.47f,.51f,.54f));
            deform126Metal.SetFloat("_Smoothness",.44f);deform126Metal.SetFloat("_Metallic",.76f);
        }
        bool Deform129Loose(){
            if(!crash8Built)return false;
            if(!Valley.Headless&&crash8DeadLamp&&!deform126Metal){Deform129Metal();return true;}
            if(deform129LooseReady>=12)return false;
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
                    // An early impact can arrive before the pool warms up.
                    Deform129Metal();
                    piece.view=Deform126Make("Loose car part",null,Solid8DebrisLayer,out piece.mesh);
                    go=piece.view.gameObject;
                }
                go.SetActive(false);
                piece.box=go.AddComponent<BoxCollider>();
                piece.rigid=go.AddComponent<Rigidbody>();
                piece.rigid.interpolation=RigidbodyInterpolation.Interpolate;
                piece.rigid.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                if(piece.view){
                    Blur129.Track(go.transform,piece.rigid);
                    piece.view.sharedMaterial=crash8DeadLamp;
                    Blur129.MaterialPass(crash8DeadLamp);
                    Blur129.MaterialPass(deform126Metal);
                    // Warm the first stream and renderer while the pooled object is inactive.
                    piece.mesh.SetVertexBufferParams(3072,deform124Layout);
                    piece.mesh.SetIndexBufferParams(3072,IndexFormat.UInt32);
                    // Register the first box before a hit, without taking a physics step.
                    if(index==0){
                        Drop157Box(piece,true,Vector3.zero);
                        Drop157Wake(piece.rigid,Quaternion.identity,1,true);
                        go.SetActive(false);
                    }
                }
            }
            return piece;
        }
        void Dent214Mirror(MeshRenderer view,Crash8Shape_ body){
            var source=body.parent126?body.parent126.GetComponent<MeshRenderer>():null;
            if(!body.fleet)foreach(var panel in body.parts){
                if(!panel.paint||!panel.view)continue;
                var material=panel.view.sharedMaterial;
                if(material&&material.HasProperty(Paint133.Kind)&&material.GetFloat(Paint133.Kind)==2){
                    source=panel.view;
                    break;
                }
            }
            if(!source||!source.sharedMaterial||!source.sharedMaterial.HasProperty(Paint133.State))return;
            var paint=source.sharedMaterial;
            view.sharedMaterial=paint;
            Blur129.MaterialPass(paint);
            if(body.fleet)source.GetPropertyBlock(dent214Finish,0);
            else source.GetPropertyBlock(dent214Finish);
            var film=dent214Finish.HasVector(Paint133.State)?dent214Finish.GetVector(Paint133.State):paint.GetVector(Paint133.State);
            // Positive w marks loose metal. Negative values address the fleet table.
            film.w=1;
            dent214Finish.SetVector(Paint133.State,film);
            view.SetPropertyBlock(dent214Finish);
        }
        void Deform126Drop(Deform124Worker worker,int bit){
            var piece=worker.deform129Piece;
            if(piece==null){
                // Four mounts on each of six workers can wait for publication.
                for(int i=0;i<deform126Loose.Length;i++){
                    int index=(deform126Next+i)%deform126Loose.Length;
                    var free=deform126Loose[index];
                    if(free==null||(!free.deform129Reserved&&free.life<=0)){deform126Next=index;break;}
                }
                while(deform126Loose[deform126Next]?.deform129Reserved==true)
                    deform126Next=(deform126Next+1)%deform126Loose.Length;
                piece=worker.deform129Piece=Deform129Piece(deform126Next);
                deform126Next=(deform126Next+1)%deform126Loose.Length;
                piece.deform129Reserved=true;
                piece.rigid.gameObject.SetActive(false);
                piece.dent243Owner=piece.dent154MirrorOwner=null;
                piece.life=0;
            }
            // Check the shared budget between the final mesh upload and waking the body.
            if(piece.view&&worker.deform127Sent>=0){
                Deform129Mark(Deform129Step.Drop157Mesh);
                Deform127Stream(worker,piece.mesh,worker.cut126.Loose(bit),bit);
                if(worker.deform127Sent==0)worker.deform127Sent=-1;
                return;
            }
            bool mirror=bit==S.LeftMirror||bit==S.RightMirror;
            float side=bit==S.LeftMirror||bit==S.DropL126?-1:1;
            var form=worker.steel126;
            // The authority can place the same solid without loading the render mesh.
            var mount=mirror?new Vector3(side*(form.width+.055f),form.height*.68f,form.jamb-.22f):
                new Vector3(side*form.lamp.x,form.lamp.y,form.lamp.z);
            // Copying the finish can touch a cold material. Give the collider its own frame.
            if(piece.view&&worker.deform127Sent==-1){
                Deform129Mark(Deform129Step.Dent220Finish);
                piece.view.SetPropertyBlock(null);
                dent223Single[0]=deform126Metal;
                piece.view.sharedMaterials=dent223Single;
                if(mirror){
                    Dent214Mirror(piece.view,worker.record.deform124.shape);
                    if(piece.mesh.subMeshCount==2){
                        dent223MirrorFinish[0]=deform126Metal;
                        dent223MirrorFinish[1]=piece.view.sharedMaterial;
                        piece.view.sharedMaterials=dent223MirrorFinish;
                    }
                }
                worker.deform127Sent=-2;
                return;
            }
            if(!piece.view||worker.deform127Sent==-2){
                Deform129Mark(Deform129Step.Drop157Box);
                var center=piece.view?worker.cut126.Deform129Bounds(bit).center:mount;
                Drop157Box(piece,mirror,center);
                if(piece.view){worker.deform127Sent=-3;return;}
            }
            worker.deform127Sent=0;
            worker.deform129Piece=null;
            piece.dent243Release=mount-piece.box.center+new Vector3(side*(mirror?.23f:.1f),0,mirror?0:.34f);
            piece.dent243Bit=bit;
            if(piece.view)piece.dent243Waiting=worker;
            else Dent243Wake(worker,piece);
        }
        void Dent243Wake(Deform124Worker worker,Deform126Loose piece){
            Deform129Mark(Deform129Step.Drop157Wake);
            piece.deform129Reserved=false;piece.dent243Waiting=null;
            var rigid=piece.rigid;
            var car=worker.record.car;
            var release=piece.dent243Release;
            int bit=piece.dent243Bit;
            bool mirror=bit==S.LeftMirror||bit==S.RightMirror;
            float side=bit==S.LeftMirror||bit==S.DropL126?-1:1;
            rigid.transform.SetPositionAndRotation(car.at+car.turn*release,car.turn);
            Drop157Wake(rigid,car.turn,side,mirror);
#if AMHERST_TESTS
            worker.record.deform124.dent234Loose|=bit;
#endif
            piece.dent243Owner=worker.record.deform124;
            piece.dent154MirrorOwner=mirror?worker.record.deform124:null;
            piece.life=14;
        }
        static void Drop157Box(Deform126Loose piece,bool mirror,Vector3 center){
            piece.box.size=mirror?new Vector3(.19f,.13f,.13f):new Vector3(.31f,.15f,.17f);
            piece.box.center=center;
            piece.rigid.mass=mirror?.66f:1.45f;
        }
        static void Drop157Wake(Rigidbody rigid,Quaternion turn,float side,bool mirror){
            rigid.gameObject.SetActive(true);
            rigid.ResetCenterOfMass();rigid.ResetInertiaTensor();
            rigid.linearVelocity=turn*new Vector3(side*1.4f,.45f,mirror?-.88f:1.18f);
            rigid.angularVelocity=turn*new Vector3(4,side*5,side*3);
        }
        void Deform126Sweep(float dt){
            foreach(var piece in deform126Loose){
                if(piece==null||piece.life<=0)continue;
                piece.life-=dt;
                if(piece.life<=0){
                    piece.dent243Owner=piece.dent154MirrorOwner=null;
                    piece.rigid.gameObject.SetActive(false);
                }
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
