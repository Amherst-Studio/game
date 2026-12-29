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
        internal void Blur129Sport(Cars128Kit kit,in Matrix4x4 pose,int model,uint style,float show,
            Cars128Bend bend,Transform[] hubs){
            int slot=kit.Sport(pose,model,style,show,bend);
            if(slot<0||hubs==null||Blur129.blur130Shutter<=0)return;
            for(int i=0;i<4;i++){
                var hub=hubs[i];
                if(!hub||!hub.gameObject.activeInHierarchy)continue;
                var fit=blur129Rims[model*4+i];
                if(fit.x<=0||fit.y<=0)continue;
                // Undo the authored front steering angle before following the actual axle.
                var turn=Quaternion.Euler(0,(i%2==0?0:180)-(model==1&&i<2?30:0),0);
                var wheel=hub.localToWorldMatrix*Matrix4x4.Rotate(turn);
                kit.Wheel(slot,i,wheel*Matrix4x4.TRS(Vector3.right*(fit.x-(1-show)*.085f),Quaternion.identity,Vector3.one*fit.y));
            }
        }
        void Cars128Sport(Cars128Kit kit,Transform body,int model,int seat,long key,Transform[] hubs129=null){
            if(!body||!body.gameObject.activeInHierarchy)return;
            float show=kit.Visibility(body.position);
            if(show<=0)return;
            Cars128Bend bend=null;
            if(key!=0&&wreck31.TryGetValue(key,out var r)){
                if(r.damage.exploded)return;
                if(r.deform124?.shape?.root==body||seat==Coop16Me&&Summon124Moving&&!summon124Repair)
                    bend=Cars128Visible(r);
            }
            Blur129Sport(kit,body.localToWorldMatrix,model,Cars128Kit.Style(3000+seat*2+model),show,bend,hubs129);
        }
        void Cars128Peer(Cars128Kit kit,Coop16Guest g){
            if(g==null||!g.shell||g.wreck31Burnt)return;
            long key=g.dealer126Loan!=0?g.dealer126Loan:Wreck31Own(g.coop29Id,g.shellCoupe);
            Cars128Sport(kit,g.shell.GetChild(0),g.shellCoupe?0:1,g.coop29Id,key,g.hubs);
        }
        // Garage copies use the original plate mounts, including the coupe's rake.
        internal void Cars128Garage(Cars128Kit kit){
            if(!street13Other&&!missions13Lent&&!FleetOwn78&&car&&car.gameObject.activeInHierarchy)
                Cars128Sport(kit,touring?coupe:concept,touring?0:1,Coop16Me,Wreck31Own(Coop16Me),touring?coupeWheels:rims);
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
                int slot=kit.Body(c.shown,pose,style,show,moving129:true);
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
        internal void Blur131Garage(int model,float radius,Color[] samples)=>
            fleet.cars128Kit?.Blur131Garage(model,radius,samples);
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
                kit.Body(r.shape%6,r.motion.Body(in pose),Cars128Kit.Style(26000+i),show,moving129:true);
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

    // Parked details share one mesh. Moving plates and rims follow their own transforms.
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
        internal int Triangles=>count/2+blur131Triangles;
        byte[] blur129Pixels;
        // A world-space batch has one stationary transform. Moving details need the
        // same rigid frames as their shell and axles, even if distance sorting changes.
        sealed class Blur129Car {
            internal uint style;
            internal int id,side,frame=-2,blur129Count;
            internal float blur129Show;
            internal bool blur129Rigid;
            internal Mesh shell;
            internal readonly MeshRenderer[] view=new MeshRenderer[5];
            internal readonly MeshFilter[] filter=new MeshFilter[5];
            internal readonly Blur129.Slot[] history=new Blur129.Slot[5];
            internal readonly Vector3[] spoke=new Vector3[4];
        }
        readonly Blur129Car[] blur129Cars=new Blur129Car[64];
        readonly Mesh[] blur129Faces=new Mesh[3+Blur131Rows];
        readonly MaterialPropertyBlock blur130RimBlock=new MaterialPropertyBlock();
        static readonly int Blur130RimTint=Shader.PropertyToID("_BaseColor");
        Material[] blur130Spokes,blur130Alloy,blur130Overlay;
        internal int blur129Draws;
        int blur131Triangles;
        const MeshUpdateFlags Blur129Flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;

        // Near wheels in Cars18 order. Face depth (mm), lip (% of fit), then 6%-wide rings.
        // Projected fleet, rally and cars124 triangles, averaging linear luminance including gaps.
        static readonly byte[,] Blur131Stock={
            {106,105,211,208,186,163,137,165,157,145,141,140,140,140,140,177,243,203,196,238,0,0},
            {114,100,143,143,142,142,142,141,141,142,142,26,89,112,97,91,30,65,107,0,0,0},
            {107,105,211,208,186,163,137,165,157,145,141,140,140,140,140,177,243,203,196,238,0,0},
            {128,98,50,43,32,15,8,31,65,95,136,156,149,147,153,136,68,132,135,0,0,0},
            {148,113,244,244,197,209,160,73,57,107,110,104,102,83,25,154,189,88,181,222,237,0},
            {116,105,211,208,186,163,137,165,157,145,141,140,140,140,140,177,243,203,196,238,0,0},
            {137,98,239,237,161,41,93,160,209,246,255,254,248,199,83,167,248,242,167,0,0,0},
            {129,99,240,241,241,241,111,192,240,191,197,241,241,231,106,118,195,229,244,0,0,0},
            {128,113,211,207,128,113,88,25,6,87,105,106,107,87,4,4,73,53,101,194,233,0},
            {127,113,211,207,130,115,92,95,119,116,126,121,120,108,81,77,119,109,56,134,223,0},
            {135,98,239,237,161,41,92,160,208,246,255,254,249,200,79,165,248,243,170,0,0,0},
            {128,98,50,43,32,15,8,31,65,95,136,156,149,147,153,136,68,132,135,0,0,0},
            {97,105,157,157,184,191,180,192,175,168,166,164,163,148,119,117,142,185,193,191,0,0},
            {91,114,230,230,230,230,230,230,230,221,192,183,177,172,168,169,172,194,230,230,230,0},
            {93,114,188,188,198,232,222,227,199,166,160,156,151,148,145,143,140,191,232,232,232,0},
            {127,93,37,37,31,71,102,21,25,32,33,33,34,33,22,21,21,25,0,0,0,0},
            {122,103,72,72,108,139,85,130,143,145,146,146,146,146,146,119,85,134,192,158,0,0},
            {141,90,72,72,137,111,97,131,134,136,138,139,140,127,86,139,177,0,0,0,0,0},
            {121,82,72,72,83,146,161,157,157,137,105,136,157,157,164,192,0,0,0,0,0,0},
        };
        const int Blur131Sides=40,Blur131Rows=Cars18.Count*4+2,Blur131Width=100;
        // Follow: 83 vs 155 sRGB at mid-radius, with stock vs trim albedos of .27 vs .15.
        const float Blur131Chrome=.15f;
        Texture2D blur131Rings;

        static Vector4[] Blur131Trim(byte[] pixels,int style){
            var rings=new Vector4[86];
            for(int y=0;y<170;y++)for(int x=0;x<170;x++){
                float dx=x-84.5f,dy=y-84.5f;
                int r=(int)Mathf.Sqrt(dx*dx+dy*dy);
                if(r>=85)continue;
                int at=((511-210-y)*512+style*170+x)*4;
                var c=new Color32(pixels[at],pixels[at+1],pixels[at+2],pixels[at+3]);
                var color=((Color)c).linear;
                rings[r]+=new Vector4(color.r*color.a,color.g*color.a,color.b*color.a,1);
            }
            return rings;
        }

        // The decorative cutout ends inside the stock lip. Keep that last metal ring.
        void Blur131Profile(int row,Vector4[] trim){
            int model=row/4;
            float lip=Mathf.Max(trim==null?0:.96f,Blur131Stock[model,1]*.01f);
            for(int x=0;x<Blur131Width;x++){
                float r=x*(1.2f/(Blur131Width-1));
                float bin=Mathf.Clamp(r/.06f-.5f,0,(Blur131Stock[model,1]-1)/6);
                int i=(int)bin;
                float a=Mathf.GammaToLinearSpace(Blur131Stock[model,i+2]/255f);
                float b=Mathf.GammaToLinearSpace(Blur131Stock[model,Mathf.Min(21,i+3)]/255f);
                // Match the recessed chrome's exposure to the flat Lit surface.
                Color c=Color.white*(Mathf.Lerp(a,b,bin-i)*Blur131Chrome);
                if(trim!=null&&r<1){
                    int k=(int)(85*r);
                    var t=trim[Mathf.Max(0,k-1)]+trim[k]*2+trim[k+1];
                    if(t.w>0)c=Color.Lerp(c,(Color)(t/t.w),Mathf.InverseLerp(.96f,.93f,r));
                }
                c.a=Mathf.InverseLerp(lip+.045f,lip+.006f,r);
                blur131Rings.SetPixel(x,row,c.gamma);
            }
        }

        internal void Blur131Garage(int model,float radius,Color[] samples){
            if(radius<=0)return;
            int side=Homecoming.Blur131Grid;
            for(int x=0;x<Blur131Width;x++){
                float r=x*(1.2f/(Blur131Width-1));
                Color c=Color.clear;
                for(int n=0;n<128;n++){
                    float angle=n*Mathf.PI/64,scale=radius*r*side/.72f;
                    int u=(int)(side/2+scale*Mathf.Cos(angle)),v=(int)(side/2+scale*Mathf.Sin(angle));
                    if((uint)u<side&&(uint)v<side)c+=samples[v*side+u];
                }
                c*=Blur131Chrome/128;
                c.a=Mathf.InverseLerp(1.07f,1.025f,r);
                blur131Rings.SetPixel(x,Cars18.Count*4+model,c.gamma);
            }
            blur131Rings.Apply(false,model==1);
        }

        // Radial UVs and normals are invariant under spin. No corner can touch the tire.
        void Blur131Disc(Mesh face,int row,int style){
            if(style>0){
                int x=(style-1)*170;
                var u=Vector3.forward;var v=Vector3.up;
                Quad(-u-v,-u+v,u+v,u-v,x,210,x+170,380);
            }
            int center=count;
            float y=(row+.5f)/Blur131Rows;
            int[] indices=null;
            if(row>=0){
                indices=new int[Blur131Sides*3];
                // Clear the cutout even when the two triangulations round depth differently.
                var front=Vector3.right*.012f;
                vertices[count++]=new Vertex{point=front,normal=Vector3.right,uv=new Vector2(.5f/Blur131Width,y)};
                for(int n=0;n<Blur131Sides;n++){
                    float angle=2*Mathf.PI*n/Blur131Sides;
                    var radial=new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle));
                    vertices[count++]=new Vertex{point=front+radial*1.2f,normal=(Vector3.right+radial*.38f).normalized,
                        uv=new Vector2(1-.5f/Blur131Width,y)};
                    indices[n*3]=center;indices[n*3+1]=center+1+n;indices[n*3+2]=center+1+(n+1)%Blur131Sides;
                }
            }
            bool layered=style>0&&row>=0;
            face.SetVertexBufferParams(count,new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
            face.SetVertexBufferData(vertices,0,0,count);
            face.subMeshCount=layered?2:1;
            if(style>0)face.SetTriangles(new[]{0,1,2,0,2,3},0);
            if(row>=0)face.SetTriangles(indices,layered?1:0);
        }

        internal IEnumerable<bool> Blur129Prepare(List<Object> owned){
            var finish=view.sharedMaterial;
            var trim=new Vector4[4][];
            for(int i=1;i<=3;i++){
                trim[i]=Blur131Trim(blur129Pixels,i-1);
                yield return true;
            }
            var atlas=(Texture2D)finish.GetTexture("_BaseMap");
            atlas.SetPixelData(blur129Pixels,0);atlas.Apply(true,true);
            blur129Pixels=null;
            Blur129.MaterialPass(finish);
            blur131Rings=new Texture2D(Blur131Width,Blur131Rows,TextureFormat.RGBA32,false){name="Rim averages",wrapMode=TextureWrapMode.Clamp};
            owned.Add(blur131Rings);
            // Use the shipped straight-alpha Lit variant so reflections fade with the spokes.
            var alloy=new Material(Resources.Load<Material>("ShelterGlass")){enableInstancing=true};
            owned.Add(alloy);
            alloy.SetTexture("_BaseMap",blur131Rings);
            alloy.SetFloat("_Metallic",.32f);
            alloy.SetFloat("_Smoothness",.36f);
            alloy.SetFloat("_Cull",(float)CullMode.Back);
            blur130Spokes=new[]{finish};
            blur130Alloy=new[]{alloy};
            blur130Overlay=new[]{finish,alloy};
            view.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
            for(int i=0;i<blur129Faces.Length;i++){
                var face=blur129Faces[i]=new Mesh{name="Wheel face",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                owned.Add(face);
                int row=i-3,style=row<0?i+1:row>=Cars18.Count*4?0:row%4;
                if(row>=0&&row<Cars18.Count*4)Blur131Profile(row,trim[style]);
                Blur131Disc(face,row,style);
                face.UploadMeshData(true);
                count=0;
                if((i&15)==15)yield return true;
            }
            blur131Rings.Apply(false);
            var indices=new ushort[128*6];
            for(int i=0,j=0;i<128*4;i+=4){
                indices[j++]=(ushort)i;indices[j++]=(ushort)(i+1);indices[j++]=(ushort)(i+2);
                indices[j++]=(ushort)i;indices[j++]=(ushort)(i+2);indices[j++]=(ushort)(i+3);
            }
            for(int n=0;n<blur129Cars.Length;n++){
                var car=blur129Cars[n]=new Blur129Car();
                for(int k=0;k<5;k++){
                    var go=new GameObject(k==0?"Moving trim":"Moving rim");
                    go.transform.SetParent(view.transform.parent,false);
                    car.filter[k]=go.AddComponent<MeshFilter>();
                    var part=car.view[k]=go.AddComponent<MeshRenderer>().Unbounced();
                    part.enabled=false;part.sharedMaterial=finish;part.shadowCastingMode=ShadowCastingMode.Off;
                }
                var body=car.shell=new Mesh{name="Moving trim",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                owned.Add(body);body.MarkDynamic();
                body.SetVertexBufferParams(128*4,new VertexAttributeDescriptor(VertexAttribute.Position),
                    new VertexAttributeDescriptor(VertexAttribute.Normal),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                body.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
                body.SetIndexBufferData(indices,0,0,indices.Length);body.subMeshCount=1;
                body.bounds=new Bounds(Vector3.up,Vector3.one*14);
                car.filter[0].sharedMesh=body;
                if((n&7)==7)yield return true;
            }
        }

        void Blur129Place(Blur129Car item,int k,in Matrix4x4 pose,bool same){
            var part=item.view[k];
            item.history[k].Pose(part,pose,same&&part.enabled);
            part.transform.SetPositionAndRotation(pose.GetPosition(),pose.rotation);
            part.transform.localScale=pose.lossyScale;
            if(!part.enabled)part.enabled=true;
            blur129Draws++;
        }

        // The driving shutter starts at zero even when a wheel already spins fast.
        internal static float Blur130RimFade(float radians,float elapsed,float shutter){
            if(shutter<=0||elapsed<=0)return 0;
            float speed=radians/elapsed;
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(16,46,speed))*
                Mathf.SmoothStep(0,1,shutter/.002f);
        }

        void Blur129Details(int slot){
            ref var car=ref cars128Cars[slot];
            int side=car.id==-3&&car.phone.across.x<0?1:0;
            int frame=Time.frameCount;
            Blur129Car selected=null;
            foreach(var item in blur129Cars){
                if(item.frame==frame)continue;
                if(item.frame==frame-1&&item.style==car.style&&item.id==car.id&&item.side==side){
                    selected=item;break;
                }
                if(selected==null||selected.frame>item.frame)selected=item;
            }
            if(selected==null){cars128Overflow=true;return;}
            bool same=selected.frame==frame-1&&selected.style==car.style&&selected.id==car.id&&selected.side==side;
            bool rigid=car.id!=-3&&car.bend==null&&car.panels==null;
            bool reuse=same&&rigid&&selected.blur129Rigid&&selected.blur129Show==car.show;
            selected.frame=frame;selected.style=car.style;selected.id=car.id;selected.side=side;
            selected.blur129Rigid=rigid;selected.blur129Show=car.show;
            int start=count;
            if(!reuse){
                if(car.id<0)Plate(car,car.id==-3?car.phone:Cars128Sport(-1-car.id));
                else Cars128Body(car);
                selected.blur129Count=count-start;
                if(cars128Overflow)selected.blur129Rigid=false;
                count=start;
            }
            int length=selected.blur129Count;
            bool visible=length>0&&length<=512&&!cars128Overflow;
            if(!reuse&&visible){
                var local=car.pose.inverse;
                for(int i=start;i<start+length;i++){
                    ref var v=ref vertices[i];
                    v.point=local.MultiplyPoint3x4(v.point);
                    v.normal=local.MultiplyVector(v.normal);
                }
                var shell=selected.shell;
                shell.SetVertexBufferData(vertices,start,0,length,0,Blur129Flags);
                shell.SetSubMesh(0,new SubMeshDescriptor(0,length/4*6){bounds=shell.bounds,vertexCount=length},Blur129Flags);
            }
            if(visible){
                Blur129Place(selected,0,car.pose,same);
                blur131Triangles+=length/2;
            }else selected.view[0].enabled=false;
            for(int i=0;i<4;i++){
                if((car.mask&(1<<i))==0){
                    selected.spoke[i]=default;
                    if(selected.view[i+1].enabled)selected.view[i+1].enabled=false;
                    continue;
                }
                var axle=cars128Wheels[slot*4+i];
                var spoke=axle.MultiplyVector(Vector3.up).normalized;
                float fade=0;
                if(Blur129.blur130Shutter>0&&same&&selected.spoke[i].sqrMagnitude>.5f){
                    float radians=car.blur130Spin[i];
                    if(radians<0)radians=Vector3.Angle(spoke,selected.spoke[i])*Mathf.Deg2Rad;
                    fade=Blur130RimFade(radians,Time.unscaledDeltaTime,Blur129.blur130Shutter);
                }
                selected.spoke[i]=spoke;
                int face=car.id<0?-1:(int)((car.style>>4)&3)-1;
                var rim=selected.view[i+1];
                if(face<0&&fade==0){if(rim.enabled)rim.enabled=false;continue;}
                int row=car.id<0?Cars18.Count*4-1-car.id:car.id*4+face+1;
                var wheel=blur129Faces[fade>0?3+row:face];
                var filter=selected.filter[i+1];
                if(filter.sharedMesh!=wheel){
                    if(filter.sharedMesh){
                        if(filter.sharedMesh.subMeshCount==2)rim.SetPropertyBlock(null,1);
                        else rim.SetPropertyBlock(null,0);
                    }
                    filter.sharedMesh=wheel;
                    rim.sharedMaterials=face<0?blur130Alloy:fade>0?blur130Overlay:blur130Spokes;
                }
                if(fade>0){
                    blur130RimBlock.SetColor(Blur130RimTint,new Color(1,1,1,fade));
                    rim.SetPropertyBlock(blur130RimBlock,face<0?0:1);
                }
                var pose=axle;
                if(car.id>=0){
                    var fit=fits[car.id];
                    float depth=Mathf.Lerp(fit.offset,Mathf.Max(fit.offset,.001f*Blur131Stock[car.id,0]),fade);
                    var offset=Vector3.right*(depth-(1-car.show)*.085f);
                    pose*=Matrix4x4.TRS(offset,Quaternion.identity,Vector3.one*fit.radius);
                }
                Blur129Place(selected,i+1,pose,same);
                blur131Triangles+=(face>=0?2:0)+(fade>0?Blur131Sides:0);
                if(face>=0&&fade>0)blur129Draws++;
            }
        }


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
            blur129Pixels=input.ReadBytes(512*512*4);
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
            internal Vector4 blur130Spin;
            internal bool moving129;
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
        internal int Body(int id,in Matrix4x4 pose,uint style,float show,Cars128Bend bend=null,Transform[] panels=null,bool moving129=false){
            int slot=Cars128Queue(id,pose,style,show,bend,panels);
            if(slot>=0)cars128Cars[slot].moving129=moving129;
            return slot;
        }
        internal void Wheel(int slot,int wheel,in Matrix4x4 pose,float blur130Radians=-1){
            if(slot<0)return;
            ref var car=ref cars128Cars[slot];
            if(car.id>=0&&!car.moving129&&(car.style&48)==0)return;
            car.blur130Spin[wheel]=blur130Radians;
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
        internal int Sport(in Matrix4x4 pose,int model,uint style,float show,Cars128Bend bend=null)=>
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
            blur131Triangles=blur129Draws=0;
            for(int j=0;j<cars128Used;j++){
                int slot=cars128Order[j];
                ref var car=ref cars128Cars[slot];
                int start=count;
                if(car.moving129||car.id<0)Blur129Details(slot);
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
            foreach(var item in blur129Cars)if(item.frame>=0&&item.frame<Time.frameCount){
                foreach(var part in item.view)if(part.enabled)part.enabled=false;
                item.frame=-2;
            }
            if(count!=0){
                blur129Draws++;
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
