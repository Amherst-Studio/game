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
        sealed class StreetFleet {
            const int Shapes=6,Levels=3;
            sealed class Parts {
                public Mesh shell,windows,tire;
                public readonly List<Matrix4x4> panes=new List<Matrix4x4>();
                public readonly List<Matrix4x4> tires=new List<Matrix4x4>();
                public readonly Dictionary<int,List<Matrix4x4>> paint=new Dictionary<int,List<Matrix4x4>>();
                public void Clear(){
                    panes.Clear();tires.Clear();
                    foreach(var items in paint.Values)items.Clear();
                }
            }
            struct Size {
                public float width,length,radius,track,front,back;
            }
            readonly Size[] sizes=new Size[Shapes];
            readonly Parts[] parts=new Parts[Levels*Shapes];
            readonly List<Matrix4x4> contact=new List<Matrix4x4>();
            readonly List<Object> owned=new List<Object>();
            readonly Material[] colors;
            readonly Material glass,shade;
            public Material WindowMaterial=>glass;
            public Material ShadeMaterial=>shade;
            readonly Texture2D lamps,stopped;
            readonly Mesh ground;
            readonly int liveries;
            readonly Matrix4x4[] matrices=new Matrix4x4[511];
            public int near,middle,far,rolling,lit;
            public int Submissions=>near+middle+far;
            T Keep<T>(T asset) where T:Object {owned.Add(asset);return asset;}
            Texture2D Table(Color32[] cells,bool linear){
                var tex=Keep(new Texture2D(cells.Length,1,TextureFormat.RGBA32,false,linear){
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp});
                tex.SetPixels32(cells);tex.Apply(false,true);return tex;
            }
            Mesh Import(BinaryReader input,int entries,bool pane,string name){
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
                var mesh=Keep(new Mesh{name=name,vertices=p,normals=normals,uv=uv});
                mesh.SetIndices(ids,MeshTopology.Triangles,0);mesh.UploadMeshData(true);
                return mesh;
            }
            public StreetFleet(){
                var src=Resources.Load<TextAsset>("Afterhours/Cars/Traffic");
                using(var input=new BinaryReader(new MemoryStream(src.bytes))){
                    if(input.ReadUInt32()!=0x32524143)throw new InvalidDataException("Unknown vehicle file");
                    int entries=input.ReadInt32();liveries=input.ReadInt32();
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
                        baseColors[0]=ColorCell();
                        var palette=Table(baseColors,false);
                        for(int k=0;k<3;k++){
                            var paint=colors[k*liveries+j]=Keep(new Material(template){enableInstancing=true});
                            paint.SetTexture("_BaseColorMap",palette);
                            paint.SetTexture("_MaskMap",finish);
                            paint.SetTexture("_EmissiveColorMap",k==2?stopped:lamps);
                            paint.SetColor("_EmissiveColor",k==0?Color.black:Color.white*6200);
                        }
                    }
                    for(int i=0;i<Shapes;i++){
                        sizes[i]=new Size{width=input.ReadSingle(),length=input.ReadSingle(),radius=input.ReadSingle(),
                            track=input.ReadSingle(),front=input.ReadSingle(),back=input.ReadSingle()};
                        for(int k=0;k<Levels;k++){
                            var label="Amherst "+i+" / "+k;
                            parts[i*Levels+k]=new Parts{shell=Import(input,entries,false,label),
                              windows=Import(input,entries,true,label+" glazing"),tire=Import(input,entries,false,label+" alloy")};
                        }
                    }
                    if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Fleet length");
                }
                Resources.UnloadAsset(src);
                glass=Keep(new Material(Resources.Load<Material>("AutoGlass")));
                shade=Keep(new Material(Resources.Load<Material>("TireShade")));
                const float w=1.49f,l=1.19f;
                ground=Keep(new Mesh{name="Contact",vertices=new[]{new Vector3(-w,0,-l),new Vector3(-w,0,l),
                    new Vector3(w,0,l),new Vector3(w,0,-l)},
                    uv=new[]{new Vector2(-w,-l),new Vector2(-w,l),new Vector2(w,l),new Vector2(w,-l)},triangles=new[]{0,1,2,2,3,0}});
                ground.UploadMeshData(true);
            }
            public void Sky(Texture sky,bool day,int weather,Vector3 sun){
                glass.SetTexture("_SkyLayer",sky);
                glass.SetFloat("_Grey",weather==0?0:1);
                glass.SetFloat("_Mist",weather==3?1:weather==2?.31f:0);
                glass.SetFloat("_Evening",day?0:1);
                glass.SetVector("_SunVector",sun);
            }
            public void Reset(){
                near=middle=far=rolling=lit=0;contact.Clear();
                foreach(var part in parts)part.Clear();
            }
            public void Add(int id,Matrix4x4 pose,int color,bool moving,bool braking,float travel,Vector3 eye,Plane[] planes){
                Vector3 pos=pose.GetColumn(3);
                float d=(pos-eye).sqrMagnitude;
                if(d>520*520||!GeometryUtility.TestPlanesAABB(planes,new Bounds(pos+Vector3.up*.85f,new Vector3(6.6f,3.6f,6.6f))))return;
                float adjust=Mathf.Repeat(color*3.73f,8);
                int lod=d<(34+adjust)*(34+adjust)?0:d<(89+adjust)*(89+adjust)?1:2;
                if(lod==0)near++;else if(lod==1)middle++;else far++;
                if(moving)rolling++;
                if(braking)lit++;
                int finish=color%liveries+(moving?braking?2:1:0)*liveries;
                var q=parts[id*Levels+lod];
                if(!q.paint.TryGetValue(finish,out var group))q.paint[finish]=group=new List<Matrix4x4>();
                group.Add(pose);q.panes.Add(pose);
                var size=sizes[id];
                if(lod<2)contact.Add(pose*Matrix4x4.TRS(new Vector3(0,.042f,0),Quaternion.identity,new Vector3(size.width,1,size.length)));
                var rotation=Quaternion.AngleAxis(travel/size.radius*Mathf.Rad2Deg,Vector3.right);
                for(int wheel=0;wheel<4;wheel++){
                    bool right=wheel%2==0;
                    var center=new Vector3(right?size.track:-size.track,size.radius,wheel<2?-size.front:-size.back);
                    var spin=right?rotation:rotation*Quaternion.Euler(0,180,0);
                    q.tires.Add(pose*Matrix4x4.TRS(center,spin,Vector3.one));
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
            public void Draw(Matrix4x4 playerContact){
                if(playerContact.m33!=0)contact.Add(playerContact*Matrix4x4.TRS(
                    new Vector3(0,0,.087f),Quaternion.identity,new Vector3(1.15f,1,2.35f)));
                for(int i=0;i<parts.Length;i++){
                    var q=parts[i];
                    if(q.panes.Count==0)continue;
                    bool shadows=i%Levels<2;
                    foreach(var entry in q.paint)Render(entry.Value,colors[entry.Key],q.shell,shadows);
                    Render(q.tires,colors[0],q.tire,shadows);
                    Render(q.panes,glass,q.windows,false);
                }
                Render(contact,shade,ground,false);
            }
            public void Release(){foreach(var obj in owned)Object.Destroy(obj);}
        }
        public struct PassingCar {
            public int type,paint;
            public Matrix4x4 pose;
            public bool braking;
            public float travel;
        }
        internal readonly List<PassingCar> passing=new List<PassingCar>(6);
        StreetFleet fleet;
        public string FleetStats=>$"near={fleet.near} middle={fleet.middle} far={fleet.far} moving={fleet.rolling} braking={fleet.lit}";
        public int VisibleCars=>fleet.Submissions;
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
