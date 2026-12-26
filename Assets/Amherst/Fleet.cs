using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The map and its colliders continue to own every parked transform.
        // All moving and parked cars use the same immutable body and wheel set.
        sealed partial class StreetFleet {
            const int Shapes=6,Levels=3;
            sealed class Parts {
                public Mesh shell,windows,tire,was;
                public bool moving;
                public readonly List<Car10Pose> panes=new List<Car10Pose>();
                public readonly List<Car10Pose> tires=new List<Car10Pose>();
                public readonly Dictionary<int,List<Car10Pose>> paint=new Dictionary<int,List<Car10Pose>>();
                public void Clear(){
                    moving=false;panes.Clear();tires.Clear();
                    foreach(var items in paint.Values)items.Clear();
                }
            }
            struct Size {
                public float width,length,radius,track,front,back;
            }
            readonly Size[] sizes=new Size[Shapes];
            // The second half holds moving cars too far away to cast a shadow.
            readonly Parts[] parts=new Parts[Levels*Shapes*2];
            // Moving cars: full detail, middle detail and shadow reach in metres.
            const float MovingNear=24,MovingMiddle=68,MovingShadow=36;
            // Cost probe only: draw moving cars by the old rules.
            public bool legacyMoving;
            readonly List<Matrix4x4> contact=new List<Matrix4x4>();
            // Cars with their own dented shell are drawn one by one.
            readonly List<(Mesh shell,Material paint,Matrix4x4 pose,Matrix4x4 was)> dented=new List<(Mesh,Material,Matrix4x4,Matrix4x4)>(8);
            public Mesh Crash8Shell(int type)=>parts[(type%Shapes)*Levels].shell;
            readonly List<Object> owned=new List<Object>();
            readonly Material[] colors;
            readonly Material glass,shade;
            float shadeContact18=1;
            public Material WindowMaterial=>glass;
            public Material ShadeMaterial=>shade;
            readonly Texture2D lamps,stopped;
            readonly Mesh ground;
            readonly int liveries,stock;         // stock: the town's own paints; those of the phone's friends come after
            readonly Matrix4x4[] matrices=new Matrix4x4[511];
            readonly Car10Pose[] poses=new Car10Pose[200];
            public int near,middle,far,rolling,lit;
            public int Submissions=>near+middle+far;
            T Keep<T>(T asset) where T:Object {owned.Add(asset);return asset;}
            Texture2D Table(Color32[] cells,bool linear){
                var tex=Keep(new Texture2D(cells.Length,1,TextureFormat.RGBA32,false,linear){
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp});
                tex.SetPixels32(cells);tex.Apply(false,true);return tex;
            }
            Mesh Import(BinaryReader input,int entries,bool pane,string name,bool keep=false){
                int n=input.ReadInt32(),len=input.ReadInt32();
                if(n<3||n>65535||len<3||len%3!=0||len>500000)throw new InvalidDataException("Fleet part dimensions");
                var data=new float[n*8];
                Buffer.BlockCopy(input.ReadBytes(n*32),0,data,0,n*32);
                var p=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
                for(int i=0;i<n;i++){
                    int j=i*8;
                    p[i]=new Vector3(data[j],data[j+1],data[j+2]);
                    normals[i]=new Vector3(data[j+3],data[j+4],data[j+5]);
                    uv[i]=new Vector2((data[j+6]+.5f)/entries,pane?data[j+7]:.5f);
                }
                var ids=new ushort[len];Buffer.BlockCopy(input.ReadBytes(len*2),0,ids,0,len*2);
                var mesh=Keep(new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name,vertices=p,normals=normals,uv=uv});
                mesh.SetIndices(ids,MeshTopology.Triangles,0);mesh.UploadMeshData(!keep);
                return mesh;
            }
            public StreetFleet(){
                var src=Resources.Load<TextAsset>("Afterhours/Cars/Traffic");
                using(var input=new BinaryReader(new MemoryStream(src.bytes))){
                    if(input.ReadUInt32()!=0x32524143)throw new InvalidDataException("Unknown vehicle file");
                    int entries=input.ReadInt32();stock=input.ReadInt32();
                    // After the town's own paints one for each friend in the phone (Phone14Friends.cs).
                    liveries=stock+(Valley.Has("-nophone14")?0:Friends14.All.Count);
                    var baseColors=new Color32[entries];var mask=new Color32[entries];
                    var lights=new Color32[entries];var brakes=new Color32[entries];
                    Color32 ColorCell()=>new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),255);
                    for(int i=0;i<entries;i++){
                        baseColors[i]=ColorCell();
                        mask[i]=new Color32(input.ReadByte(),input.ReadByte(),0,input.ReadByte());
                    }
                    var finish=Table(mask,true);
                    lights[entries-2]=brakes[entries-2]=new Color32(168,160,146,255);
                    lights[entries-1]=new Color32(19,0,0,255);brakes[entries-1]=new Color32(255,3,1,255);
                    lamps=Table(lights,true);stopped=Table(brakes,true);
                    var template=Resources.Load<Material>("AutoFinish");
                    colors=new Material[liveries*3];
                    for(int j=0;j<liveries;j++){
                        baseColors[0]=j<stock?ColorCell():Friends14.Paint(j-stock);
                        var palette=Table(baseColors,false);
                        for(int k=0;k<3;k++){
                            var paint=colors[k*liveries+j]=Keep(new Material(template){enableInstancing=true});
                            paint.SetTexture("_BaseMap",palette);
                            paint.SetTexture("_MetallicGlossMap",finish);paint.SetTexture("_OcclusionMap",finish);
                            paint.SetTexture("_EmissionMap",k==2?stopped:lamps);
                            LitGlow.Set(paint,k==0?Color.black:Color.white*6200);
                        }
                    }
                    for(int i=0;i<Shapes;i++){
                        sizes[i]=new Size{width=input.ReadSingle(),length=input.ReadSingle(),radius=input.ReadSingle(),
                            track=input.ReadSingle(),front=input.ReadSingle(),back=input.ReadSingle()};
                        for(int k=0;k<Levels;k++){
                            var label="Amherst "+i+" / "+k;
                            // The near shell stays readable: a struck car is dented on a copy.
                            var made=parts[i*Levels+k]=new Parts{shell=Import(input,entries,false,label,k==0),
                              windows=Import(input,entries,true,label+" glazing"),tire=Import(input,entries,false,label+" alloy")};
                            parts[Shapes*Levels+i*Levels+k]=new Parts{shell=made.shell,windows=made.windows,tire=made.tire};
                        }
                    }
                    if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Fleet length");
                    Car10Shells(entries);
                }
                Resources.UnloadAsset(src);
                Car10Motion();
                glass=Keep(TownPane.Clear());
                shade=Keep(new Material(Resources.Load<Material>("TireShade")));
                const float w=1.49f,l=1.19f;
                // All contacts, including the school buses, use signed local UVs.
                const int side=128;
                var contactMask=Keep(new Texture2D(side,side,TextureFormat.RGBA32,true,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear});
                var pixels=new Color32[side*side];
                for(int i=0;i<pixels.Length;i++){
                    float x=w*Mathf.Abs(2*((i%side+.5f)/side)-1),y=l*Mathf.Abs(2*((i/side+.5f)/side)-1);
                    float body=new Vector2(Mathf.Max(x-.51f,0)*1.1f,Mathf.Max(y-.69f,0)*2.1f).magnitude;
                    float wheel=new Vector2(x-.849f,(y-.595f)*1.61f).magnitude;
                    float alpha=.48f*Mathf.SmoothStep(1,0,(body-.11f)/.78f)+.42f*Mathf.SmoothStep(1,0,(wheel-.052f)/.192f);
                    pixels[i]=new Color(0,0,0,alpha);
                }
                contactMask.SetPixels32(pixels);contactMask.Apply(true,true);
                shade.SetTexture("_BaseMap",contactMask);
                shade.SetTextureScale("_BaseMap",new Vector2(.5f/w,.5f/l));
                shade.SetTextureOffset("_BaseMap",new Vector2(.5f,.5f));
                ground=Keep(new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Contact",vertices=new[]{new Vector3(-w,0,-l),new Vector3(-w,0,l),
                    new Vector3(w,0,l),new Vector3(w,0,-l)},
                    uv=new[]{new Vector2(-w,-l),new Vector2(-w,l),new Vector2(w,l),new Vector2(w,-l)},triangles=new[]{0,1,2,2,3,0}});
                ground.UploadMeshData(true);
            }
            public Material[] Paints=>colors;
            public void Sizes(float[] length,float[] width){
                // The file stores half extents; callers want whole body sizes.
                for(int i=0;i<Shapes&&i<length.Length&&i<width.Length;i++){length[i]=sizes[i].length*2;width[i]=sizes[i].width*2;}
            }
            public void Reset(){
                near=middle=far=rolling=lit=0;contact.Clear();dented.Clear();Car10Turn();
                foreach(var part in parts)part.Clear();
            }
            public void Add(int id,Matrix4x4 pose,int color,bool moving,bool braking,float travel,Vector3 eye,Plane[] planes,Mesh dent=null){
                Vector3 pos=pose.GetColumn(3);
                float d=(pos-eye).sqrMagnitude;
                if(d>520*520||!GeometryUtility.TestPlanesAABB(planes,new Bounds(pos+Vector3.up*.85f,new Vector3(6.6f,3.6f,6.6f))))return;
                float adjust=Mathf.Repeat(color*3.73f,8);
                bool slim=moving&&!legacyMoving;
                float close=(slim?MovingNear:34)+adjust,middling=(slim?MovingMiddle:89)+adjust;
                int lod=d<close*close?0:d<middling*middling?1:2;
                if(car10Level>=0)lod=car10Level;
                bool far2cast=slim&&d>MovingShadow*MovingShadow;
                if(lod==0)near++;else if(lod==1)middle++;else far++;
                if(moving)rolling++;
                if(braking)lit++;
                int finish=(color<0?stock+(-1-color)%Mathf.Max(1,liveries-stock):color%stock)+(moving?braking?2:1:0)*liveries;
                var q=parts[id*Levels+lod+(far2cast&&lod<2?Shapes*Levels:0)];
                if(!q.paint.TryGetValue(finish,out var group))q.paint[finish]=group=new List<Car10Pose>();
                // Where this car was one frame ago, so that temporal anti-aliasing follows it.
                Matrix4x4 was=pose;float rolled=travel;
                Motion18 now=default,past=default;                     // steering and lean (Motion18.cs)
                if(moving&&!car10Off){Car10Previous(id,color,pose,travel,ref was,ref rolled,ref past,ref now);q.moving=true;}
                Matrix4x4 body=now.Body(in pose),bodyWas=past.Body(in was);
                var at=new Car10Pose{objectToWorld=body,prevObjectToWorld=bodyWas};
                if(dent!=null)dented.Add((dent,colors[finish],body,bodyWas));else group.Add(at);
                q.panes.Add(at);
                var size=sizes[id];
                if(lod<2)contact.Add(pose*Matrix4x4.TRS(new Vector3(0,.042f,0),Quaternion.identity,new Vector3(size.width,1,size.length)));
                var rotation=Quaternion.AngleAxis(travel/size.radius*Mathf.Rad2Deg,Vector3.right);
                var before=Quaternion.AngleAxis(rolled/size.radius*Mathf.Rad2Deg,Vector3.right);
                for(int wheel=0;wheel<4;wheel++){
                    bool right=wheel%2==0;
                    var center=new Vector3(right?size.track:-size.track,size.radius,wheel<2?-size.front:-size.back);
                    var spin=right?rotation:rotation*Quaternion.Euler(0,180,0);
                    var turned=right?before:before*Quaternion.Euler(0,180,0);
                    q.tires.Add(new Car10Pose{objectToWorld=pose*Matrix4x4.TRS(center+Vector3.up*now.lift[wheel],now.Lead(wheel)*spin,Vector3.one),
                        prevObjectToWorld=was*Matrix4x4.TRS(center+Vector3.up*past.lift[wheel],past.Lead(wheel)*turned,Vector3.one)});
                }
            }
            void Render(List<Matrix4x4> batch,Material material,Mesh mesh,bool shadows){
                var rp=new RenderParams(material){shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true};
                for(int at=0;at<batch.Count;at+=matrices.Length){
                    int count=Math.Min(matrices.Length,batch.Count-at);
                    batch.CopyTo(at,matrices,0,count);
                    Graphics.RenderMeshInstanced(rp,mesh,0,matrices,count);
                }
            }
            // Cars: each instance carries last frame's pose too. Parked ones repeat their own.
            void Render(List<Car10Pose> batch,Material material,Mesh mesh,bool shadows,bool moving){
                var rp=new RenderParams(material){shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true,
                    motionVectorMode=moving?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera};
                for(int at=0;at<batch.Count;at+=poses.Length){
                    int count=Math.Min(poses.Length,batch.Count-at);
                    batch.CopyTo(at,poses,0,count);
                    Car10Count(mesh,count);
                    Graphics.RenderMeshInstanced(rp,mesh,0,poses,count);
                }
            }
            public void Dented(Mesh shell,Material paint,in Matrix4x4 now,in Matrix4x4 was)=>
                Graphics.RenderMesh(new RenderParams(paint){shadowCastingMode=ShadowCastingMode.On,receiveShadows=true,
                    motionVectorMode=car10Off?MotionVectorGenerationMode.Camera:MotionVectorGenerationMode.Object},shell,0,now,was);
            public void Draw(Matrix4x4 playerContact){
                if(playerContact.m33!=0)contact.Add(playerContact*Matrix4x4.TRS(
                    new Vector3(0,0,.087f),Quaternion.identity,new Vector3(1.15f,1,2.35f)));
                for(int i=0;i<parts.Length;i++){
                    var q=parts[i];
                    if(q.panes.Count==0)continue;
                    bool shadows=i<Shapes*Levels&&i%Levels<2;
                    var shell=car10Off&&q.was!=null?q.was:q.shell;
                    foreach(var entry in q.paint)Render(entry.Value,colors[entry.Key],shell,shadows,q.moving);
                    Render(q.tires,colors[0],q.tire,shadows,q.moving);
                    Render(q.panes,glass,q.windows,false,false);
                }
                foreach(var car in dented){Car10Count(car.shell,1);Dented(car.shell,car.paint,car.pose,car.was);}
                // Weaker while URP's ambient occlusion does part of the work (Contact18.cs). Also counts for parked cars and buses.
                if(shadeContact18!=Contact18.Painted)shade.SetColor("_BaseColor",new Color(0,0,0,shadeContact18=Contact18.Painted));
                if(shadeContact18>0)Render(contact,shade,ground,false);
            }
            public void Release(){foreach(var obj in owned)Object.Destroy(obj);}
        }
        public struct PassingCar {
            public int type,paint;
            public Matrix4x4 pose;
            public bool braking,parked,own;      // own: draws itself (Phone14Model.cs)
            public float travel;
            public Mesh dent;
        }
        internal readonly List<PassingCar> passing=new List<PassingCar>(6);
        StreetFleet fleet;
        public string FleetStats=>$"near={fleet.near} middle={fleet.middle} far={fleet.far} moving={fleet.rolling} braking={fleet.lit}";
        public int VisibleCars=>fleet.Submissions;
        internal void FleetSizes(float[] length,float[] width)=>fleet.Sizes(length,width);
        internal void TrafficLegacyDraw(bool legacy)=>fleet.legacyMoving=legacy;
        void Parked(int id,Matrix4x4 pose,Vector3 eye){
            int key=unchecked(Mathf.RoundToInt(pose.m03*10)*73856093^Mathf.RoundToInt(pose.m23*10)*19349663)&int.MaxValue;
            int paint=key%3==0?6+key%5:key%3==1?id:(id+6)%12;
            // 3528 east lot. The five distinct shells reuse five existing
            // finishes. The utility body keeps its contrasting light roof.
            if(pose.m03>=160&&pose.m03<177&&pose.m23>=451&&pose.m23<=468)
                paint=id==3?5:id;
            fleet.Add(id,pose,paint,false,false,0,eye,planes);
        }
    }
}
