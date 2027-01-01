using System.Collections.Generic;
using System.IO;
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

        // Garage copies use the original plate mounts, including the coupe's rake.
        internal void Cars128Garage(Cars128Kit kit){
            if(!street13Other&&!missions13Lent&&!FleetOwn78&&car&&car.gameObject.activeInHierarchy)
                kit.Garage(touring?coupe:concept,touring?0:1,Coop16Me,!walking);
            for(int i=0;i<2;i++){
                kit.Garage(show78[i],i,10);
                kit.Garage(stored78[i],i,11);
            }
            if(town.model14!=null){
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
                kit.Body(c.shown,pose,style,show);
                foreach(var wheel in c.wheels)kit.Wheel(c.shown,wheel.localToWorldMatrix,style,show);
            }
            Side15Host.Cars128Rivals(kit);
            if(coop16Guests!=null)foreach(var g in coop16Guests)
                if(g!=null&&g.shell)kit.Garage(g.shell.GetChild(0),g.shellCoupe?0:1,g.coop29Id,(g.flags&F16Walking)==0);
            if(summon124Peers!=null)foreach(var peer in summon124Peers)
                if(peer?.view!=null&&peer.view.shell)
                    kit.Garage(peer.view.shell.GetChild(0),peer.view.shellCoupe?0:1,peer.view.coop29Id);
        }
    }

    public sealed partial class Neighborhood
    {
        sealed partial class StreetFleet
        {
            Cars128Kit cars128Kit;
            // Mid-distance lots bypass Add. Keep their trim through that handoff.
            internal void Cars128Lot(int id,in Matrix4x4 pose,List<Matrix4x4> wheels,int first){
                if(cars128Kit==null)return;
                float show=cars128Kit.Visibility(pose.GetPosition());
                if(show<=0)return;
                var style=Cars128Kit.Style(Homecoming.Cars128Park(new Vector2(pose.m03,-pose.m23)));
                cars128Kit.Body(id,pose,style,show);
                for(int i=0;i<4;i++)cars128Kit.Wheel(id,wheels[first+i],style,show);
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
        struct Mount {
            internal Vector3 center,across,up;
        }
        sealed class Fit {
            internal float offset,radius,sill,roof;
            internal Mount[] plates;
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
                var fit=fits[i]=new Fit{plates=new Mount[input.ReadInt32()],offset=input.ReadSingle(),
                    radius=input.ReadSingle(),sill=input.ReadSingle(),roof=input.ReadSingle()};
                for(int j=0;j<fit.plates.Length;j++)fit.plates[j]=new Mount{center=Read(),across=Read(),up=Read()};
                for(int j=0;j<fit.sides.Length;j++)fit.sides[j]=new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            }
            var atlas=new Texture2D(512,512,TextureFormat.RGBA32,true){name="Car details",wrapMode=TextureWrapMode.Clamp};
            owned.Add(atlas);
            atlas.SetPixelData(input.ReadBytes(512*512*4),0);
            // Reserve one corner of the cutout sheet for black wiper rubber.
            atlas.SetPixel(511,511,new Color(.06f,.06f,.07f,1));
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
            view.AisleLight(true); // One details mesh spans all cars on both levels.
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
        Vector3 eye;
        internal void Begin(Vector3 camera){count=0;eye=camera;rainClock501=Homecoming.Game?.RainClock501??0;}
        internal float Visibility(Vector3 at)=>Mathf.Clamp01((48-Vector3.Distance(at,eye))*.1f);
        internal void Phone(in Matrix4x4 pose,Bounds mount,int side,uint style){
            if(mount.size.x<.08f)return;
            var center=mount.center;
            center.z+=side*(mount.extents.z+.004f);
            Plate(pose,center,Vector3.left*side*Mathf.Max(mount.size.x,.30f),Vector3.up*Mathf.Max(mount.size.y,.15f),style,1);
        }
        internal void Flush(){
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
            if(count>=vertices.Length)return;
            var normal=Vector3.Cross(b-a,d-a).normalized;
            if(count==0)bounds=new Bounds(a,Vector3.zero);
            bounds.Encapsulate(a);
            vertices[count++]=new Vertex(a,normal,left,bottom);
            vertices[count++]=new Vertex(b,normal,left,top);
            vertices[count++]=new Vertex(c,normal,right,top);
            vertices[count++]=new Vertex(d,normal,right,bottom);
        }
        void Plate(in Matrix4x4 pose,Vector3 center,Vector3 across,Vector3 up,uint style,float show){
            int band=113+32*(int)(style%3);
            var u=pose.MultiplyVector(across);
            var v=pose.MultiplyVector(up);
            var a=pose.MultiplyPoint3x4(center)-(u+v)*.5f;
            a-=Vector3.Cross(v,u).normalized*((1-show)*.024f);
            var edge=a+v*.74f;
            Quad(edge,a+v,a+v+u,edge+u,1,band,255,band+30);
            var step=u/7;
            for(int i=0;i<7;i++,style>>=5){
                float x=(style&15)*32+.5f,y=((style>>4)&1)*56+.5f;
                Quad(a,edge,edge+step,a+step,x,y,x+31,y+55);
                a+=step;edge+=step;
            }
        }
        internal void Garage(Transform body,int model,int seat,bool driving=false){
            if(!body||!body.gameObject.activeInHierarchy)return;
            float show=Visibility(body.position);
            if(show<=0)return;
            var style=Style(3000+seat*2+model);
            Sport(body.localToWorldMatrix,model,style,show);
            if(driving)Homecoming.Game.RainGarageWipers501(this,body.localToWorldMatrix,model,style,show);
        }
        internal void Sport(in Matrix4x4 pose,int model,uint style,float show){
            bool coupe=model==0;
            Plate(pose,coupe?new Vector3(0,.565f,-2.106f):new Vector3(0,.313f,-1.928f),
                Vector3.right*.351f,coupe?new Vector3(0,.107f,.0165f):Vector3.up*.108f,style,show);
        }
        internal void Wheel(int id,in Matrix4x4 pose,uint style,float show){
            int wheel=(int)(style>>4)&3;
            if(wheel==0)return;
            var fit=fits[id];
            var p=pose.MultiplyPoint3x4(Vector3.right*(fit.offset-(1-show)*.085f));
            var u=pose.MultiplyVector(Vector3.forward*fit.radius);
            var v=pose.MultiplyVector(Vector3.up*fit.radius);
            float x=(wheel-1)*170;
            Quad(p-u-v,p-u+v,p+u+v,p+u-v,x,210,x+170,380);
        }
        internal void Body(int id,in Matrix4x4 pose,uint style,float show){
            var fit=fits[id];
            foreach(var m in fit.plates)Plate(pose,m.center,m.across,m.up,style,show);
            float metal=258+(style%3)*80;
            for(int side=0;side<2;side++){
                int sign=side==0?-1:1;
                var a=Vector3.zero;var b=a;var c=a;
                int dent=(style&64)!=0&&side==1?3:-1;
                for(int j=0;j<SideSamples;j++){
                    var s=fit.sides[side*SideSamples+j];
                    float inset=(1-show)*.075f;
                    float lip=.015f-inset-(j==dent?.009f:0);
                    var nextA=pose.MultiplyPoint3x4(new Vector3(sign*(s.y+lip),fit.sill,s.x));
                    var nextB=pose.MultiplyPoint3x4(new Vector3(sign*(s.z+lip),fit.sill+.036f,s.x));
                    var nextC=pose.MultiplyPoint3x4(new Vector3(sign*(s.w+.006f-inset),fit.sill+.145f,s.x));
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
                Rail(pose,new Vector3(0,y+.061f,z),new Vector3(1.23f,.043f,.083f),metal);
                for(int side=-1;side<=1;side+=2)
                    Rail(pose,new Vector3(side*.5f,y-.04f,z),new Vector3(.082f,.17f,.108f),metal);
            }
        }
        void Rail(in Matrix4x4 pose,Vector3 center,Vector3 size,float metal){
            Vector3 p=pose.MultiplyPoint3x4(center);
            Vector3 u=pose.MultiplyVector(Vector3.right*(size.x*.5f));
            Vector3 v=pose.MultiplyVector(Vector3.up*(size.y*.5f));
            Vector3 w=pose.MultiplyVector(Vector3.forward*(size.z*.5f));
            for(int i=0;i<3;i++){
                Quad(p-w-u-v,p-w-u+v,p-w+u+v,p-w+u-v,metal,114,metal+76,204);
                Quad(p+w+u-v,p+w+u+v,p+w-u+v,p+w-u-v,metal,114,metal+76,204);
                (u,v,w)=(v,w,u);
            }
        }
    }
}
