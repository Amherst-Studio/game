using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int cars128Taken,cars128Reserved;
        static int Cars128Traffic(int uid)=>65536+(uid&65535);
        static int Cars128Own(int seat,int shape)=>1000+seat*64+shape;
        static int Cars128Phone(int seat)=>2000+seat;

        internal Cars128Bend Cars128Shell(Vector3 pos,Mesh shell,ref Wreck31Damage damage){
            if(!shell)return null;
            if(!wreck31Look.TryGetValue(Coop16CarKey(Move10Map(pos)),out var r)||!Cars128Matches(r,shell)){
                // The render pose can lead the physics sample by a frame.
                r=null;
                foreach(var other in wreck31Live)if(Cars128Matches(other,shell)){r=other;break;}
                if(r==null)return null;
            }
            damage=r.damage;
            return Cars128Visible(r);
        }
        static bool Cars128Matches(Wreck31Record r,Mesh shell){
            var body=r.deform124?.shape;
            return body!=null&&body.fleet&&body.parts.Count>0&&body.parts[0].copy==shell;
        }
        static Cars128Bend Cars128Visible(Wreck31Record r){
            var state=r.deform124;
            var bend=state?.cars128Bend;
            if(bend==null||state.shape==null)return null;
            var hood=state.shape.flap126;
            bend.hood=hood?hood.transform:null;
            return bend;
        }
        void Cars128Sport(Cars128Kit kit,Transform body,int model,int seat,long key){
            if(!body||!body.gameObject.activeInHierarchy)return;
            float show=kit.Visibility(body.position);
            if(show<=0)return;
            Cars128Bend bend=null;
            if(key!=0&&wreck31.TryGetValue(key,out var r)){
                if(r.damage.exploded)return;
                if(r.deform124?.shape?.root==body||seat==Coop16Me&&Summon124Moving&&!summon124Repair)
                    bend=Cars128Visible(r);
            }
            kit.Sport(body.localToWorldMatrix,model,Cars128Kit.Style(3000+seat*2+model),show,bend);
        }
        void Cars128Peer(Cars128Kit kit,Coop16Guest g){
            if(g==null||!g.shell||g.wreck31Burnt)return;
            long key=g.dealer126Loan!=0?g.dealer126Loan:Wreck31Own(g.coop29Id,g.shellCoupe);
            Cars128Sport(kit,g.shell.GetChild(0),g.shellCoupe?0:1,g.coop29Id,key);
        }
        // Garage copies use the original plate mounts, including the coupe's rake.
        internal void Cars128Garage(Cars128Kit kit){
            if(!street13Other&&!missions13Lent&&!FleetOwn78&&car&&car.gameObject.activeInHierarchy)
                Cars128Sport(kit,touring?coupe:concept,touring?0:1,Coop16Me,Wreck31Own(Coop16Me));
            for(int i=0;i<2;i++){
                Cars128Sport(kit,show78[i],i,10,0);
                Cars128Sport(kit,stored78[i],i,11,Wreck31Own(Coop16Me,i==0));
            }
            if(town.model14!=null&&Wreck31At(Wreck31Phone(Coop16Me))?.exploded!=true){
                var phone=town.model14;
                var style=Cars128Kit.Style(Cars128Phone(Coop16Me));
                kit.Phone(phone.Cars128Pose,phone.cars128Front,1,style);
                kit.Phone(phone.Cars128Pose,phone.cars128Rear,-1,style);
            }
            if(live23!=null)foreach(var c in live23.cars){
                if(c==null||!c.shell||!c.shell.gameObject.activeInHierarchy)continue;
                var pose=c.shell.localToWorldMatrix;
                float show=kit.Visibility(pose.GetPosition());
                if(show<=0)continue;
                var style=Cars128Kit.Style(25000+c.driver);
                var damage=Wreck31Finish(pose.GetPosition());
                if(damage?.exploded==true)continue;
                int slot=kit.Body(c.shown,pose,style,show);
                for(int i=0;i<c.wheels.Length;i++){
                    var wheel=c.wheels[i];
                    if(wheel&&wheel.gameObject.activeInHierarchy&&(damage==null||damage.wheel[i]<1))kit.Wheel(slot,i,wheel.localToWorldMatrix);
                }
            }
            Side15Host.Cars128Rivals(kit);
            if(coop16Guests!=null)foreach(var g in coop16Guests)Cars128Peer(kit,g);
            if(summon124Peers!=null)foreach(var peer in summon124Peers)Cars128Peer(kit,peer?.view);
        }
    }

    public sealed partial class Neighborhood
    {
        internal void Cars128Mounts(int id,int model,ref Cars128Surface surface)=>
            fleet?.cars128Kit?.Cars128Mounts(id,model,ref surface);
        sealed partial class StreetFleet
        {
            internal Cars128Kit cars128Kit;
            // Let Add draw damaged bays even when the lot has cached the stock car.
            struct Cars128Bay {
                internal Lots10Batch batch;
                internal List<Matrix4x4> paint;
                internal int colorIndex,index;
            }
            readonly Cars128Bay[] cars128Bays=new Cars128Bay[512];
            int cars128BayCount;
            bool Cars128Promote(int id,in Matrix4x4 pose,int index){
                var town=Homecoming.Game.TownView;
                var batch=town.lots10Batches[id*2];
                foreach(var group in batch.paint){
                    int at=group.Value.IndexOf(pose);
                    if(at<0)continue;
                    cars128Bays[cars128BayCount++]=new Cars128Bay{batch=batch,paint=group.Value,colorIndex=at,index=index};
                    Add(id,pose,group.Key,false,false,0,cars128Kit.eye,town.planes,cars128Bay:true);
                    return true;
                }
                return false;
            }
            int Cars128Filter(List<Matrix4x4> list,int start,int length){
                bool changed=false;
                for(int i=0;i<cars128BayCount;i++){
                    ref var bay=ref cars128Bays[i];
                    bool tires=list==bay.batch.wheels;
                    int first=tires?bay.index*4:list==bay.batch.panes?bay.index:list==bay.paint?bay.colorIndex:-1;
                    if(first<0)continue;
                    // Mark only the upload scratch array. The lot cache survives camera moves.
                    for(int j=0;j<(tires?4:1);j++){
                        int at=first+j-start;
                        if((uint)at>=(uint)length)continue;
                        matrices[at].m33=0;changed=true;
                    }
                }
                if(!changed)return length;
                int kept=0;
                for(int i=0;i<length;i++)if(matrices[i].m33!=0)matrices[kept++]=matrices[i];
                return kept;
            }
            // Mid-distance lots bypass Add. Keep their trim through that handoff.
            internal void Cars128Lot(int id,in Matrix4x4 pose,List<Matrix4x4> wheels,int first){
                if(cars128Kit==null)return;
                float show=cars128Kit.Visibility(pose.GetPosition());
                if(show<=0)return;
                var style=Cars128Kit.Style(Homecoming.Cars128Park(new Vector2(pose.m03,-pose.m23)));
                var damage=Homecoming.Game?.Wreck31Finish(pose.GetPosition());
                if(damage!=null&&cars128BayCount<cars128Bays.Length&&Cars128Promote(id,pose,first/4))return;
                if(damage?.exploded==true)return;
                // Whole cars keep the lot's tire matrices.
                int slot=cars128Kit.Body(id,pose,style,show);
                for(int i=0;i<4;i++)if(damage==null||damage.wheel[i]<1)cars128Kit.Wheel(slot,i,wheels[first+i]);
            }
        }
    }

    public sealed partial class Side15Host
    {
        internal static void Cars128Rivals(Cars128Kit kit){
            var host=side15Live;
            if(!host||!host.side15Ready||host.side15Fault||!host.side15RaceOn)return;
            var game=host.side15Game;
            if(game==null||game.Side15Clean||game.QuestOn84||game.Coop16Racing(host.side15Race))return;
            for(int i=0;i<Side15RivalCount;i++){
                var r=host.side15Rival[i];
                var pos=game.TownData.World(r.map,.02f);
                float show=kit.Visibility(pos);
                if(show<=0||!Valley.Visible(pos,8))continue;
                var rot=game.TownData.Orientation(r.map,WorldData.Heading(r.forward));
                game.Collide16RivalPose(i,ref pos,ref rot);
                var pose=Matrix4x4.TRS(pos,rot,Vector3.one);
                kit.Body(r.shape%6,r.motion.Body(in pose),Cars128Kit.Style(26000+i),show);
            }
        }
    }

    // Bind to the sheet that actually carries the plate. Large triangles span several folds.
    internal struct Cars128Mount {
        internal Vector3 center,across,up;
        internal Vector3 Point(int i)=>i==24?center:center+across*(i%8/7f-.5f)+up*(i<8?-.5f:i<16?.24f:.5f);
    }
    internal struct Cars128Pin {
        internal Vector3 point;
        internal float gap;
        internal int part;
    }
    internal struct Cars128Surface {
        internal Cars128Mount rear,front;
        internal NativeArray<Cars128Pin> pins;

        internal void Bind(Vector3 a,Vector3 b,Vector3 c,Vector3 x,Vector3 y,Vector3 z,bool gone,bool hood){
            bool nose=a.z+b.z+c.z>0;
            var m=nose?front:rear;
            if(m.center.z==0)return;
            var p=m.center;
            if(Mathf.Min(a.x,Mathf.Min(b.x,c.x))>p.x+.22f||Mathf.Max(a.x,Mathf.Max(b.x,c.x))<p.x-.22f||
                Mathf.Min(a.y,Mathf.Min(b.y,c.y))>p.y+.16f||Mathf.Max(a.y,Mathf.Max(b.y,c.y))<p.y-.16f||
                Mathf.Min(a.z,Mathf.Min(b.z,c.z))>p.z+.14f||Mathf.Max(a.z,Mathf.Max(b.z,c.z))<p.z-.14f)return;
            var u=b-a;var v=c-a;
            float det=u.x*v.y-v.x*u.y;
            if(Mathf.Abs(det)<1e-9f)return;
            var normal=Vector3.Cross(y-x,z-x).normalized;
            if((det<0)==nose)normal*=-1;
            for(int i=0;i<25;i++){
                // Stay inside the blank face. The lettering overhangs its bevel by a few millimeters.
                var q=p+(m.Point(i)-p)*.96f-a;
                float s=(q.x*v.y-q.y*v.x)/det,t=(u.x*q.y-u.y*q.x)/det;
                if(s<-.0001f||t<-.0001f||s+t>1.0001f)continue;
                float gap=Mathf.Abs(q.z-s*u.z-t*v.z);
                int index=(nose?25:0)+i;
                if(gap>.085f||pins[index].part!=0&&gap>=pins[index].gap)continue;
                pins[index]=new Cars128Pin{gap=gap,part=hood?2:gone?-1:1,point=x+(y-x)*s+(z-x)*t+normal*.004f};
            }
        }
    }

    // Workers reuse their buffers. Publish a car's offsets only when its vertices reach the mesh.
    internal sealed class Cars128Bend {
        readonly Vector3[] nodes=new Vector3[Deform124Solver.Count];
        internal readonly Cars128Pin[] pins=new Cars128Pin[50];
        internal Transform hood;
        internal Deform126Steel steel;
        Vector3 min,scale;
        internal void Publish(in Deform124Solver job,in Deform126Steel form,NativeArray<Cars128Pin> surface){
            min=job.bounds.min;
            var size=job.bounds.size;
            scale=new Vector3(4/size.x,3/size.y,8/size.z);
            steel=form;
            job.offsets.CopyTo(nodes);
            if(surface.IsCreated)surface.CopyTo(pins);
            else System.Array.Clear(pins,0,pins.Length);
        }
        internal Vector3 Point(Vector3 p){
            Deform124Skin.Cars128Cell(Vector3.Scale(p-min,scale),out int k,out var t);
            var back=Vector3.LerpUnclamped(Vector3.LerpUnclamped(nodes[k],nodes[k+1],t.x),
                Vector3.LerpUnclamped(nodes[k+5],nodes[k+6],t.x),t.y);
            var front=Vector3.LerpUnclamped(Vector3.LerpUnclamped(nodes[k+20],nodes[k+21],t.x),
                Vector3.LerpUnclamped(nodes[k+25],nodes[k+26],t.x),t.y);
            var shift=Vector3.LerpUnclamped(back,front,t.z);
            Vector3 dx=default,dy=default,dz=default;
            steel.Fold(p,ref shift,ref dx,ref dy,ref dz);
            return p+shift;
        }
    }

    // One cutout mesh for the visible fleet. All measurements are local to the shipped shells.
    internal sealed partial class Cars128Kit
    {
        const int Capacity=4096,SideSamples=13;
        struct Vertex {
            internal Vector3 point,normal;
            internal Vector2 uv;
            internal Vertex(Vector3 p,Vector3 n,float x,float y){
                point=p;normal=n;uv=new Vector2(x/512,1-y/512);
            }
        }
        sealed class Fit {
            internal float offset,radius,sill,roof;
            internal Cars128Mount[] plates;
            internal readonly Vector4[] sides=new Vector4[SideSamples*2];
        }
        readonly Fit[] fits=new Fit[Cars18.Count];
        readonly Vertex[] vertices=new Vertex[Capacity*4];
        readonly Mesh mesh;
        readonly MeshRenderer view;
        int count;
        Bounds bounds;
        internal int Triangles=>count/2;

        internal Cars128Kit(Transform parent,List<Object> owned){
            using var input=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Cars18/cars128.bytes")));
            if(input.ReadUInt32()!=0x38323143)throw new InvalidDataException("Car details");
            Vector3 Read()=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            for(int i=0;i<fits.Length;i++){
                var fit=fits[i]=new Fit{plates=new Cars128Mount[input.ReadInt32()],offset=input.ReadSingle(),
                    radius=input.ReadSingle(),sill=input.ReadSingle(),roof=input.ReadSingle()};
                for(int j=0;j<fit.plates.Length;j++)fit.plates[j]=new Cars128Mount{center=Read(),across=Read(),up=Read()};
                for(int j=0;j<fit.sides.Length;j++)fit.sides[j]=new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            }
            var atlas=new Texture2D(512,512,TextureFormat.RGBA32,true){name="Car details",wrapMode=TextureWrapMode.Clamp};
            owned.Add(atlas);
            atlas.SetPixelData(input.ReadBytes(512*512*4),0);
            atlas.Apply(true,true);
            var finish=Valley.NewMaterial("LitCutout");
            owned.Add(finish);
            finish.SetTexture("_BaseMap",atlas);
            finish.SetFloat("_Smoothness",.35f);
            finish.SetFloat("_Cull",(float)CullMode.Back);
            mesh=new Mesh{name="Street registrations",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            owned.Add(mesh);
            var go=new GameObject(mesh.name);
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            view=go.AddComponent<MeshRenderer>().Unbounced();
            view.enabled=false;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.sharedMaterial=finish;
        }

        internal void Prepare(){
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(vertices.Length,new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
            var indices=new ushort[Capacity*6];
            for(int i=0,j=0;i<vertices.Length;i+=4){
                indices[j++]=(ushort)i;indices[j++]=(ushort)(i+1);indices[j++]=(ushort)(i+2);
                indices[j++]=(ushort)i;indices[j++]=(ushort)(i+2);indices[j++]=(ushort)(i+3);
            }
            mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
            mesh.SetIndexBufferData(indices,0,0,indices.Length);
            mesh.subMeshCount=1;
        }
        internal Vector3 eye;
        internal void Begin(Vector3 camera){
            count=0;eye=camera;
            System.Array.Clear(cars128Cars,0,cars128Used);
            cars128Used=0;
        }
        internal float Visibility(Vector3 at)=>Mathf.Clamp01((48-Vector3.Distance(at,eye))*.1f);
        struct Cars128Car {
            internal Matrix4x4 pose;
            internal float distance,show;
            internal int id,mask;
            internal uint style;
            internal Cars128Bend bend;
            internal Transform[] panels;
            internal Cars128Mount phone;
        }
        // Even the smallest entry needs eight quads. Sort indices, never copy wheel matrices.
        const int Cars128Limit=Capacity/8;
        readonly Cars128Car[] cars128Cars=new Cars128Car[Cars128Limit];
        readonly Matrix4x4[] cars128Wheels=new Matrix4x4[Cars128Limit*4];
        readonly int[] cars128Order=new int[Cars128Limit];
        int cars128Used;
        bool cars128Overflow;
        int Cars128Queue(int id,in Matrix4x4 pose,uint style,float show,Cars128Bend bend,Transform[] panels=null){
            float d=(pose.GetPosition()-eye).sqrMagnitude;
            int at=cars128Used,slot=at;
            if(at==Cars128Limit){
                slot=cars128Order[--at];
                if(d>=cars128Cars[slot].distance)return -1;
            }else cars128Used++;
            while(at>0&&cars128Cars[cars128Order[at-1]].distance>d){
                cars128Order[at]=cars128Order[at-1];
                at--;
            }
            cars128Order[at]=slot;
            cars128Cars[slot]=new Cars128Car{id=id,pose=pose,style=style,show=show,distance=d,bend=bend,panels=panels};
            return slot;
        }
        internal int Body(int id,in Matrix4x4 pose,uint style,float show,Cars128Bend bend=null,Transform[] panels=null)=>
            Cars128Queue(id,pose,style,show,bend,panels);
        internal void Wheel(int slot,int wheel,in Matrix4x4 pose){
            if(slot<0||(cars128Cars[slot].style&48)==0)return;
            cars128Cars[slot].mask|=1<<wheel;
            cars128Wheels[slot*4+wheel]=pose;
        }
        internal void Phone(in Matrix4x4 pose,Bounds mount,int side,uint style){
            if(mount.size.x<.08f)return;
            int slot=Cars128Queue(-3,pose,style,1,null);
            if(slot<0)return;
            var center=mount.center;
            center.z+=side*(mount.extents.z+.004f);
            cars128Cars[slot].phone=new Cars128Mount{center=center,across=Vector3.left*side*Mathf.Max(mount.size.x,.30f),
                up=Vector3.up*Mathf.Max(mount.size.y,.15f)};
        }
        internal void Sport(in Matrix4x4 pose,int model,uint style,float show,Cars128Bend bend=null)=>
            Cars128Queue(-1-model,pose,style,show,bend);
        internal static Cars128Mount Cars128Sport(int model)=>new Cars128Mount{
            center=model==0?new Vector3(0,.565f,-2.106f):new Vector3(0,.313f,-1.928f),
            across=Vector3.right*.351f,up=model==0?new Vector3(0,.107f,.0165f):Vector3.up*.108f};
        internal void Cars128Mounts(int id,int model,ref Cars128Surface surface){
            if(model>=0){surface.rear=Cars128Sport(1-model);return;}
            if(id<0)return;
            foreach(var m in fits[Cars18.Have21(id)].plates){
                if(m.center.z>0)surface.front=m;else surface.rear=m;
            }
        }
        void Cars128Emit(){
#if AMHERST_TESTS
            cars128First=-1;
#endif
            cars128Overflow=false;
            for(int j=0;j<cars128Used;j++){
                int slot=cars128Order[j];
                ref var car=ref cars128Cars[slot];
                int start=count;
                if(car.id<0)Plate(car,car.id==-3?car.phone:Cars128Sport(-1-car.id));
                else{
                    Cars128Body(car);
                    for(int i=0;i<4;i++)if((car.mask&(1<<i))!=0)
                        Cars128Wheel(car.id,cars128Wheels[slot*4+i],car.style,car.show);
                }
                if(cars128Overflow){count=start;break;}
            }
        }
        internal void Flush(){
            Cars128Emit();
            if(count!=0){
                const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
                mesh.SetVertexBufferData(vertices,0,0,count,0,flags);
                bounds.Expand(8);
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,count/4*6){bounds=bounds,vertexCount=count},flags);
                mesh.bounds=bounds;
            }
            if(view.enabled!=(count!=0))view.enabled=count!=0;
        }

        // Odd multipliers preserve all 32 bits. Seven base-32 digits cover every key.
        internal static uint Style(int key){
            unchecked{
                uint h=(uint)key;
                h=(h^(h>>16))*0x7feb352d;
                h=(h^(h>>15))*0x846ca68b;
                return h^(h>>16);
            }
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float left,float top,float right,float bottom){
            if(count>=vertices.Length){cars128Overflow=true;return;}
            var normal=Vector3.Cross(b-a,d-a).normalized;
            if(count==0)bounds=new Bounds(a,Vector3.zero);
            bounds.Encapsulate(a);
            vertices[count++]=new Vertex(a,normal,left,bottom);
            vertices[count++]=new Vertex(b,normal,left,top);
            vertices[count++]=new Vertex(c,normal,right,top);
            vertices[count++]=new Vertex(d,normal,right,bottom);
        }
        static Vector3 Cars128Point(in Matrix4x4 pose,Cars128Bend bend,Vector3 p)=>
            pose.MultiplyPoint3x4(bend==null?p:bend.Point(p));

        static bool Cars128Panel(in Cars128Car car,in Cars128Mount m,ref Matrix4x4 pose){
            if(car.panels==null)return true;
            var pieces=Cars18.Body(car.id).pieces;
            for(int i=0;i<pieces.Length;i++){
                var piece=pieces[i];
                if(piece.shell==0||piece.panel52.box.SqrDistance(m.center)>.025f*.025f)continue;
                var panel=car.panels[i];
                if(!panel||!panel.gameObject.activeInHierarchy)return false;
                pose=panel.localToWorldMatrix;
                break;
            }
            return true;
        }
        Vector3 Cars128PlatePoint(in Matrix4x4 pose,Cars128Bend bend,in Cars128Mount m,int start,int i,Vector3 fade){
            var pin=bend.pins[start+i];
            return pose.MultiplyPoint3x4((pin.part!=0?pin.point:bend.Point(m.Point(i)))-fade);
        }
        void Plate(in Cars128Car car,in Cars128Mount m){
            var pose=car.pose;
            var bend=car.bend;
            int start=m.center.z>0?25:0;
            int part=bend?.pins[start+24].part??0;
            if(part<0)return;
            if(part==2){
                if(!bend.hood||!bend.hood.gameObject.activeInHierarchy)return;
                pose=bend.hood.localToWorldMatrix;
            }else if(!Cars128Panel(car,m,ref pose))return;
#if AMHERST_TESTS
            if(bend!=null&&bend==cars128Watch&&(m.center.z>0)==cars128Front){
                cars128First=count;cars128Local=pose.inverse;
            }
#endif
            uint style=car.style;
            int band=113+32*(int)(style%3);
            var fade=Vector3.Cross(m.up,m.across).normalized*((1-car.show)*.024f);
            var u=pose.MultiplyVector(m.across);
            var v=pose.MultiplyVector(m.up);
            var a=pose.MultiplyPoint3x4(m.center-fade)-(u+v)*.5f;
            var edge=a+v*.74f;
            var top=a+v;
            var step=u/7;
            if(bend==null)Quad(edge,top,top+u,edge+u,1,band,255,band+30);
            else{
                a=Cars128PlatePoint(pose,bend,m,start,0,fade);
                edge=Cars128PlatePoint(pose,bend,m,start,8,fade);
                top=Cars128PlatePoint(pose,bend,m,start,16,fade);
            }
            for(int i=0;i<7;i++,style>>=5){
                var b=a+step;var next=edge+step;
                if(bend!=null){
                    b=Cars128PlatePoint(pose,bend,m,start,i+1,fade);
                    next=Cars128PlatePoint(pose,bend,m,start,i+9,fade);
                    var upper=Cars128PlatePoint(pose,bend,m,start,i+17,fade);
                    Quad(edge,top,upper,next,1+i*(254f/7),band,1+(i+1)*(254f/7),band+30);
                    top=upper;
                }
                float x=(style&15)*32+.5f,y=((style>>4)&1)*56+.5f;
                Quad(a,edge,next,b,x,y,x+31,y+55);
                a=b;edge=next;
            }
        }
        void Cars128Wheel(int id,in Matrix4x4 pose,uint style,float show){
            int wheel=(int)(style>>4)&3;
            if(wheel==0)return;
            var fit=fits[id];
            var p=pose.MultiplyPoint3x4(Vector3.right*(fit.offset-(1-show)*.085f));
            var u=pose.MultiplyVector(Vector3.forward*fit.radius);
            var v=pose.MultiplyVector(Vector3.up*fit.radius);
            float x=(wheel-1)*170;
            Quad(p-u-v,p-u+v,p+u+v,p+u-v,x,210,x+170,380);
        }
        void Cars128Body(in Cars128Car car){
            var fit=fits[car.id];
            var pose=car.pose;
            var bend=car.bend;
            var style=car.style;
            float show=car.show;
            foreach(var m in fit.plates)Plate(car,m);
            float metal=258+(style%3)*80;
            for(int side=0;side<2;side++){
                int sign=side==0?-1:1;
                var a=Vector3.zero;var b=a;var c=a;
                int dent=(style&64)!=0&&side==1?3:-1;
                for(int j=0;j<SideSamples;j++){
                    var s=fit.sides[side*SideSamples+j];
                    float inset=(1-show)*.075f;
                    float lip=.015f-inset-(j==dent?.009f:0);
                    var nextA=Cars128Point(pose,bend,new Vector3(sign*(s.y+lip),fit.sill,s.x));
                    var nextB=Cars128Point(pose,bend,new Vector3(sign*(s.z+lip),fit.sill+.036f,s.x));
                    var nextC=Cars128Point(pose,bend,new Vector3(sign*(s.w+.006f-inset),fit.sill+.145f,s.x));
                    if(j>0){
                        if(sign>0)Quad(a,b,nextB,nextA,metal,114,metal+76,204);
                        else Quad(nextA,nextB,b,a,metal,114,metal+76,204);
                        if((style&256)!=0){
                            float x=j*42.5f,y=385+64*((style>>10)&1);
                            if(sign>0)Quad(b,c,nextC,nextB,x-42.5f,y,x,y+61);
                            else Quad(nextB,nextC,c,b,x,y,x-42.5f,y+61);
                        }
                    }
                    a=nextA;b=nextB;c=nextC;
                }
            }
            if(fit.roof==0||(style&8)==0)return;
            for(int j=0;j<2;j++){
                float z=j==0?-.8f:.05f;
                float y=fit.roof-(1-show)*.24f;
                Rail(pose,bend,new Vector3(0,y+.061f,z),new Vector3(1.23f,.043f,.083f),metal);
                for(int side=-1;side<=1;side+=2)
                    Rail(pose,bend,new Vector3(side*.5f,y-.04f,z),new Vector3(.082f,.17f,.108f),metal);
            }
        }
        void Rail(in Matrix4x4 pose,Cars128Bend bend,Vector3 center,Vector3 size,float metal){
            var h=size*.5f;
            var u=Vector3.right*h.x;
            var v=Vector3.up*h.y;
            var w=Vector3.forward*h.z;
            var a=Cars128Point(pose,bend,center-w-u-v);var b=Cars128Point(pose,bend,center-w-u+v);
            var c=Cars128Point(pose,bend,center-w+u+v);var d=Cars128Point(pose,bend,center-w+u-v);
            var e=Cars128Point(pose,bend,center+w-u-v);var f=Cars128Point(pose,bend,center+w-u+v);
            var g=Cars128Point(pose,bend,center+w+u+v);var h1=Cars128Point(pose,bend,center+w+u-v);
            Quad(a,b,c,d,metal,114,metal+76,204);
            Quad(h1,g,f,e,metal,114,metal+76,204);
            Quad(a,e,f,b,metal,114,metal+76,204);
            Quad(c,g,h1,d,metal,114,metal+76,204);
            Quad(a,d,h1,e,metal,114,metal+76,204);
            Quad(f,g,c,b,metal,114,metal+76,204);
        }
    }
}
