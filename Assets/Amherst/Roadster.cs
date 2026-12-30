using UnityEngine;
using System.Collections.Generic;
using System.IO;
using UnityEngine.Rendering;

namespace Amherst
{
    static class ImportMesh
    {
        public static IEnumerable<(int id,Mesh mesh)> Read(string name,bool dent152Body=false){
            var file=Resources.Load<TextAsset>(name);
            // The body colour of the player's cars has no picture of its own; its place in the texture says how much sky a corner sees.
            int coat=name=="Coupe"||name.EndsWith("/Coupe")||name.EndsWith("/Parked")?14:
                name=="Roadster"||name.EndsWith("/ParkedGT")||name.EndsWith("/GTTrim")?11:-1;
            using(var reader=new BinaryReader(new MemoryStream(file.bytes))){
                int parts=reader.ReadInt32();
                for(int part=0;part<parts;part++){
                    int id=reader.ReadInt32(),count=reader.ReadInt32(),n=reader.ReadInt32();
                    var pos=new Vector3[count];var norm=new Vector3[count];var uv=new Vector2[count];
                    var indices=new int[n];
                    Vector3 Get()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    for(int i=0;i<count;i++){
                        pos[i]=Get();norm[i]=Get();
                        uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                        if(id==coat)uv[i]=new Vector2(.5f,Cars18.Sky18(pos[i],norm[i]));
                    }
                    System.Buffer.BlockCopy(reader.ReadBytes(n*4),0,indices,0,n*4);Doors18.Sort(name+" "+id,indices);
                    if(dent152Body&&(id==coat||coat==14&&(id==1||id==20))){
                        Doors18.Dent152Panel(name+" "+id,ref pos,ref norm,ref uv,ref indices);
                        count=pos.Length;
                    }
                    var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name+" "+id,indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=pos,normals=norm,uv=uv,triangles=indices};
                    mesh.RecalculateBounds();mesh.RecalculateTangents();
                    if(coat>=0)Deform124Skin.Dent208Stock(mesh,pos,norm,uv,mesh.tangents);
                    yield return (id,mesh);
                }
            }
            Resources.UnloadAsset(file);
        }
    }
    public sealed partial class Homecoming
    {
        readonly Transform[] rims=new Transform[4];
        readonly Transform[] gtCarriers=new Transform[4];
        readonly Dictionary<int,Material> finish=new Dictionary<int,Material>();
        // Unity's Complex Lit with a clear coat. Its two maps are the shade that ImportMesh.Read has put on the body.
        Texture2D coatTone18,coatSky18;
        Material CoatOfPaint18(){
            if(!coatTone18){
                const int rows=Cars18.Shades18;
                var tone=new Color32[rows];var sky=new Color32[rows];
                for(int i=0;i<rows;i++){
                    float open=(i+.5f)/rows;
                    byte t=(byte)(255*Mathf.LinearToGammaSpace(Cars18.Tone18(open))),s=(byte)(255*open);
                    tone[i]=new Color32(t,t,t,255);sky[i]=new Color32(s,s,s,255);
                }
                Texture2D Strip(Color32[] cells,bool linear){
                    var tex=new Texture2D(1,rows,TextureFormat.RGBA32,false,linear){name="Car paint shade",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    tex.SetPixels32(cells);tex.Apply(false,true);return tex;
                }
                coatTone18=Strip(tone,false);coatSky18=Strip(sky,true);
            }
            var m=Paint133.Surface(new Material(Resources.Load<Material>("CarPaint")),2);
            m.SetFloat("_ClearCoatMask",1);
            m.SetTexture("_BaseMap",coatTone18);m.SetTexture("_OcclusionMap",coatSky18);
            return m;
        }
        Material CarFinish(int key){
            if(finish.TryGetValue(key,out var cached))return cached;
            Material Paint(float r,float g,float b,float metal,float clear,float hidden=0){
                var mat=CarSurfaceTemplate(hidden);
                mat.SetColor("_BaseColor",new Color(r,g,b));mat.SetFloat("_Metallic",metal);
                mat.SetFloat("_Smoothness",clear);
                return mat;
            }
            Material m;
            switch(key){
                case 1:
                    m=windshield=Paint133.Surface(TownPane.Clear(),2,true);
                    m.SetColor("_BaseColor",new Color(.04f,.055f,.057f,.4f));break;
                case 2:case 4:m=Paint(.142f,.15f,.154f,.025f,.28f,.7f);break;
                case 3:case 7:case 28:m=Paint(.258f,.233f,.205f,.04f,.38f);break;
                case 5:m=Paint(.42f,.445f,.461f,.66f,.67f);break;
                case 6:m=Paint(.45f,.256f,.177f,.05f,.42f);break;
                case 8:m=Paint(.16f,.207f,.234f,.18f,.55f);break;
                case 9:m=Paint(.84f,.8f,.71f,.28f,.42f);break;
                case 10:m=Paint(.236f,.251f,.263f,.48f,.815f);break;
                case 11:m=CoatOfPaint18();m.SetColor("_BaseColor",new Color(.55f,.047f,.043f));break;
                case 12:case 13:m=Paint(.84f,.035f,.015f,.42f,.88f);break;
                // Opaque, nonmetallic red enamel covers the brake castings.
                // Retain diffuse colour under the wheel arch without emission.
                case 16:m=Paint(.935f,.122f,.068f,0,.65f);break;
                case 14:case 15:case 20:m=Paint(.75f,.78f,.82f,1,.975f);break;
                case 17:m=Paint(.34f,.34f,.351f,.65f,.67f);break;
                case 21:m=Paint(.48f,.512f,.559f,.74f,.74f);break;
                case 18:case 19:m=Paint(.081f,.079f,.073f,0,.24f,.75f);break;   // tyres
                default:m=Paint(.075f,.081f,.089f,.3f,.57f,.6f);break;
            }
            if(key==13||key==14)Paint133.Surface(m,3);
            if(key==13)LitGlow.Set(m,new Color(1250,5,1));
            if(key==14)LitGlow.Set(m,new Color(1310,1240,1100));
            finish[key]=m;return m;
        }
        Transform BuildRoadster(){
            var root=new GameObject("Valley GT").transform;
            for(int i=0;i<4;i++){
                var t=rims[i]=new GameObject("Wheel "+i).transform;t.SetParent(root,false);
                t.localPosition=Original(i);
                gtCarriers[i]=GarageNode("GT caliper "+i,root);
                gtCarriers[i].localPosition=t.localPosition;
            }
            foreach(var part in DriverReadyRoadster()){
                int key=part.id%100,assembly=part.id/100;
                Blur129Fit(part.mesh,assembly,key,1);
                var obj=new GameObject(part.mesh.name);
                obj.layer=8;
                obj.AddComponent<MeshFilter>().sharedMesh=part.mesh;
                obj.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=CarSurface(part.mesh,assembly,key,true,CarFinish(key));
                obj.transform.SetParent(root,false);
                // Only the red calipers (116, 216, 316, 416) hang from the
                // steering knuckle. Leave the discs and hubs on the rolling axle.
                if(assembly>=1&&assembly<=4&&key==16)obj.transform.SetParent(gtCarriers[assembly-1],true);
                else if(assembly!=0)obj.transform.SetParent(assembly==5?gtRim:rims[assembly-1],true);
                Doors18.Keep(part.mesh);part.mesh.UploadMeshData(true);fascia.Add(part.mesh);
            }
            CabinSky();
            return root;
        }
        static float Deform124Toe(float bend,int wheel)=>(wheel%2==0?1:-1)*bend*1.2f;
        internal static Quaternion Deform124Alignment(Wreck31Damage damage,int wheel){
            float bend=damage?.wheel[wheel]??0;
            if(bend<=0)return Quaternion.identity;
            return Quaternion.Euler(0,Deform124Toe(bend,wheel),(wheel%2==0?5:-5)*bend);
        }
        static void Deform124Hub(Wreck31Damage damage,int wheel,Transform hub,Transform carrier){
            if(damage==null||damage.wheel[wheel]<=0)return;
            // Tilt the axle in the body frame so the brake stays with the spinning rim.
            var turn=Deform124Alignment(damage,wheel);
            hub.localRotation=turn*hub.localRotation;
            if(carrier)carrier.localRotation=turn*carrier.localRotation;
        }
        void Wheels(float dt){
            if(FleetOwn78)return;
            var damage=Wreck31Current;
            CabinPose();MotorPose(dt,damage);
            int flats=damage?.DriveFlats??0;
            for(int i=0;i<4;i++){
                var hub=touring?coupeWheels[i]:rims[i];
                if(hub)hub.localScale=(flats&(1<<i))!=0?new Vector3(1.05f,.74f,.74f):Vector3.one;
            }
            if(touring)return;
            wheelAngle=(wheelAngle+speed*dt*151)%360;
            for(int i=0;i<4;i++){
                // The source car has a turned front axle in its presentation pose.
                var rest=Quaternion.Euler(0,i<2?30:0,0);
                if(motoring){
                    tires[i].GetWorldPose(out var wheel,out var rotation);
                    rims[i].SetPositionAndRotation(wheel,rotation*rest);
                    // Roll around the axle leaves its right vector unchanged.
                    // Recover the actual steered frame relative to chassis up.
                    var up=car.up;
                    var forward=Vector3.Cross(rotation*Vector3.right,up);
                    gtCarriers[i].SetPositionAndRotation(wheel,Quaternion.LookRotation(forward,up)*rest);
                }else{
                    var steer=Quaternion.Euler(0,i<2?steering*22:0,0);
                    rims[i].SetLocalPositionAndRotation(Original(i),steer*Quaternion.AngleAxis(wheelAngle,Vector3.right)*rest);
                    gtCarriers[i].SetLocalPositionAndRotation(Original(i),steer*rest);
                }
                Deform124Hub(damage,i,rims[i],gtCarriers[i]);
            }
            float tail=braking?12000:1390;
            LitGlow.Set(reverse,speed<-.18f?new Color(4200,4100,3800):Color.black);
            LitGlow.Set(finish[13],new Color(tail,tail*.004f,tail*.001f));
        }
    }
}
