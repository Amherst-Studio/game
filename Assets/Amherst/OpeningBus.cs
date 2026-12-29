using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal Material SchoolBusWindows => fleet.WindowMaterial;
        internal static Material SchoolBusFinish(Texture palette,float gloss) => Lit(palette,gloss);
    }

    // town/tools/pack-school-bus.py preserves the survey model's pivots and separates the
    // folding leaves and axles. All poses use metres relative to the centre of the axles.
    sealed class OpeningBus : IDisposable
    {
        readonly List<Object> owned=new List<Object>();
        readonly Dictionary<string,Transform> joints=new Dictionary<string,Transform>();
        readonly Transform root;
        readonly Transform[] wheels=new Transform[4];
        readonly Transform front,rear;
        readonly AudioSource diesel;

        internal OpeningBus(Material glass,TownAudio audio,(Color32[] colors,Surface[] surfaces) model){
            root=new GameObject("Amherst · Route 42").transform;
            try{
                Load(glass,model.colors,model.surfaces);
                front=joints["door_f1"];rear=joints["door_f2"];
                string[] names={"wheel_fl","wheel_fr","wheel_rl","wheel_rr"};
                for(int i=0;i<wheels.Length;i++)wheels[i]=joints[names[i]];
                // A missing recording costs the bus its sound, never the opening.
                var sound=audio!=null&&audio.Live?audio.Director23.bank.Cars75?.Get75("diesel_idle_B"):null;
                if(sound==null)Debug.LogWarning("AMHERST the school bus runs without its engine sound");
                else{
                    float[] samples=new float[sound.Length[0]];
                    float level=Mathf.Min(1,Mathf.Pow(10,(-20-sound.Lufs)/20));
                    for(int i=0;i<samples.Length;i++)samples[i]=level*sound.Pcm[sound.Start[0]+i]/32768f;
                    var clip=AudioClip.Create("Bus · idle",samples.Length,1,sound.Rate75,false);
                    owned.Add(clip);
                    clip.SetData(samples,0);
                    diesel=root.gameObject.AddComponent<AudioSource>();
                    diesel.clip=clip;
                    diesel.loop=true;
                    diesel.playOnAwake=false;
                    diesel.spatialBlend=.85f;
                    diesel.minDistance=5;
                    diesel.dopplerLevel=0;
                    diesel.volume=0;
                    diesel.Play();
                }
            }catch{Dispose();throw;}
        }

        internal sealed class Surface {
            internal string name;
            internal int finish;
            internal Vector3 pivot;
            internal Vector3[] points,normals;
            internal Vector2[] uv;
            internal int[] indices;
        }
        // Binary decoding overlaps the street reads. Only Load touches Unity objects.
        internal static (Color32[],Surface[]) Read(string file){
            using var input=new BinaryReader(File.OpenRead(file));
            Vector3 Point()=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            if(input.ReadUInt32()!=0x31535542)throw new InvalidDataException("Expected Route 42 bus data");
            int width=input.ReadUInt16(),count=input.ReadUInt16();
            if(width<1||width>256||count>64)throw new InvalidDataException("Invalid bus palette or group count");
            var colors=new Color32[width];
            for(int i=0;i<width;i++)colors[i]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),255);
            var surfaces=new Surface[count];
            for(int g=0;g<count;g++){
                string name=input.ReadString();
                int finish=input.ReadByte();
                Vector3 pivot=Point();
                int n=input.ReadInt32();
                if(n<=0||n>150000||n%3!=0||finish>3)throw new InvalidDataException("Invalid bus surface");
                var points=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var indices=new int[n];
                for(int i=0;i<n;i++){
                    points[i]=Point()-pivot;
                    normals[i]=Point();
                    uv[i]=new Vector2((input.ReadByte()+.5f)/width,.5f);
                    indices[i]=i; // +Y forward to +Z forward also reverses winding
                }
                surfaces[g]=new Surface{name=name,finish=finish,pivot=pivot,points=points,normals=normals,uv=uv,indices=indices};
            }
            return (colors,surfaces);
        }
        void Load(Material glass,Color32[] colors,Surface[] surfaces){
            int width=colors.Length;
            var palette=new Texture2D(width,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            owned.Add(palette);
            palette.SetPixels32(colors);palette.Apply(false,true);
            var materials=new Material[4];
            for(int i=0;i<4;i++){
                if(i==1){materials[i]=glass;continue;}
                var mat=Neighborhood.SchoolBusFinish(palette,i==0?.29f:i==2?.67f:.52f);
                owned.Add(mat);
                if(i==3)mat.SetFloat("_Metallic",.55f);
                materials[i]=mat;
            }
            foreach(var surface in surfaces){
                string name=surface.name;
                int finish=surface.finish;
                if(!joints.TryGetValue(name,out var joint)){
                    joint=new GameObject(name).transform;
                    joint.SetParent(root,false);joint.localPosition=surface.pivot;
                    joints.Add(name,joint);
                }
                var mesh=new Mesh{name=name,indexFormat=surface.points.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                owned.Add(mesh);
                mesh.vertices=surface.points;mesh.normals=surface.normals;mesh.uv=surface.uv;mesh.triangles=surface.indices;
                mesh.UploadMeshData(true);
                var child=new GameObject(name+" surface");
                child.transform.SetParent(joint,false);
                child.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=materials[finish];
                if(finish==1)renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            Blur129.Track(root);
        }

        internal void Place(Vector3 at,Quaternion facing,float travel,float speed,float open,float gain){
            root.SetPositionAndRotation(at,facing);
            // Each front leaf sweeps outwards, about its own vertical hinge.
            front.localRotation=Quaternion.Euler(0,-86*open,0);
            rear.localRotation=Quaternion.Euler(0,86*open,0);
            var spin=Quaternion.Euler(travel/.5f*Mathf.Rad2Deg,0,0);
            foreach(var wheel in wheels)wheel.localRotation=spin;
            if(diesel){
                diesel.pitch=1+.105f*speed;
                diesel.volume=Valley.Muted?0:gain*MixBus.EngineVolume*.63f;
            }
        }

        public void Dispose(){
            if(root){root.gameObject.SetActive(false);Object.Destroy(root.gameObject);}
            foreach(var item in owned)Object.Destroy(item);
            owned.Clear();
        }
    }
}
