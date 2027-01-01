using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// The best run of a stage as a car that can be seen through: pose, steering and wheel spin ten times a second.
// It is only ever drawn, so it cannot collide with anything.
namespace Amherst
{
    public sealed class Rally21Ghost
    {
        public const float Rate=10;
        const int Most=6000;             // ten minutes

        struct Sample { public Vector3 at;public Quaternion turn;public float steer,spin; }

        sealed class Run
        {
            public int body,count;
            public Sample[] samples=Array.Empty<Sample>();
        }

        Run taping=new Run(),best=new Run();
        Material see;
        GameObject car;
        readonly Transform[] wheels=new Transform[4];
        MeshFilter shell;MeshRenderer paint;
        int drawnAt=-1;
        int shown=int.MinValue;
        Vector4 axles;
        public int BestCount=>best.count;
        public int Drawn;                // frames the ghost was put on screen

        public void Begin(int body){
            // A loaded best may become the recording buffer after Keep swaps the runs.
            if(taping.samples.Length<Most)taping.samples=new Sample[Most];
            taping.count=0;taping.body=body;
        }

        public void Record(float time,Vector3 at,Quaternion turn,float steer,float spin){
            while(taping.count<Most&&taping.count<=time*Rate){
                ref var s=ref taping.samples[taping.count++];
                s.at=at;s.turn=turn;s.steer=steer;s.spin=spin;
            }
        }

        // The run just taped is the best one now.
        public void Keep(){var t=best;best=taping;taping=t;taping.count=0;shown=int.MinValue;}

        public void Draw(Homecoming game,float time){
            if(best.count<2)return;
            float f=time*Rate;int i=(int)f;
            if(i<0||i>=best.count-1)return;
            f-=i;
            ref var a=ref best.samples[i];ref var b=ref best.samples[i+1];
            var at=Vector3.LerpUnclamped(a.at,b.at,f);
            // Not over the player's own car, and gone softly at the end.
            float seen=Mathf.Clamp01((new Vector2(at.x-game.Player21.x,at.z+game.Player21.y).magnitude-3)/7)*Mathf.Clamp01((best.count-1-time*Rate)/Rate);
            if(seen<=0)return;
            if(!see){
                see=Valley.NewMaterial("LitTransparent");
                if(!see)return;
            }
            see.SetColor("_BaseColor",new Color(.62f,.82f,1,.34f*seen));
            int body=best.body<0?0:Rally21.Shown(best.body);     // the player's own coupe and GT: a sedan stands in
            if(!car)Build();
            if(body!=shown){
                shown=body;
                var mesh=game.Side15Town.Street13Shell(body);
                game.Side15Town.Rival18(body,out _,out var tyre);
                axles=game.Side15Town.Axles18(body);
                shell.sharedMesh=mesh;
                var coats=new Material[mesh?mesh.subMeshCount:0];
                Array.Fill(coats,see);paint.sharedMaterials=coats;
                for(int w=0;w<4;w++){
                    wheels[w].GetComponent<MeshFilter>().sharedMesh=tyre;
                    wheels[w].localPosition=new Vector3(w%2==0?axles.y:-axles.y,axles.x,w<2?axles.z:axles.w);
                }
            }
            car.transform.SetPositionAndRotation(at,Quaternion.Slerp(a.turn,b.turn,f));
            float steer=Mathf.Lerp(a.steer,b.steer,f),spin=Mathf.LerpAngle(a.spin,b.spin,f);
            var roll=Quaternion.AngleAxis(spin,Vector3.right);
            for(int w=0;w<4;w++){
                var turn=((w<2?axles.z:axles.w)>0?Quaternion.Euler(0,steer,0):Quaternion.identity)*roll;
                wheels[w].localRotation=w%2==0?turn:turn*Quaternion.Euler(0,180,0);
            }
            if(!car.activeSelf)car.SetActive(true);
            drawnAt=Time.frameCount;
            Drawn++;
        }

        // Hidden again in every frame that did not ask for it.
        public void Rest(){if(car&&car.activeSelf&&drawnAt!=Time.frameCount)car.SetActive(false);}
        void Build(){
            car=new GameObject("Rally ghost");car.SetActive(false);
            shell=car.AddComponent<MeshFilter>();paint=Coat(car);
            for(int w=0;w<4;w++){
                var wheel=new GameObject("Wheel");wheels[w]=wheel.transform;wheels[w].SetParent(car.transform,false);
                wheel.AddComponent<MeshFilter>();Coat(wheel).sharedMaterial=see;
            }
        }
        static MeshRenderer Coat(GameObject on){
            var look=on.AddComponent<MeshRenderer>();
            look.receiveShadows=false;look.shadowCastingMode=ShadowCastingMode.Off;
            return look;
        }

        public string Pack(){
            if(best.count==0)return "";
            using var stream=new MemoryStream(best.count*24+8);
            using var w=new BinaryWriter(stream);
            w.Write(best.body);w.Write(best.count);
            for(int i=0;i<best.count;i++){
                ref var s=ref best.samples[i];
                w.Write(s.at.x);w.Write(s.at.y);w.Write(s.at.z);
                w.Write((short)(s.turn.x*32767));w.Write((short)(s.turn.y*32767));w.Write((short)(s.turn.z*32767));w.Write((short)(s.turn.w*32767));
                w.Write((short)(s.steer*100));w.Write((short)(Mathf.Repeat(s.spin,360)*90));
            }
            return Convert.ToBase64String(stream.ToArray());
        }

        public void Unpack(string text){
            best.count=0;shown=int.MinValue;
            if(string.IsNullOrEmpty(text))return;
            try{
                using var r=new BinaryReader(new MemoryStream(Convert.FromBase64String(text)));
                best.body=r.ReadInt32();
                int n=Mathf.Clamp(r.ReadInt32(),0,Most);
                if(n>(r.BaseStream.Length-r.BaseStream.Position)/24)throw new EndOfStreamException();
                if(best.samples.Length<n)best.samples=new Sample[n];
                for(int i=0;i<n;i++){
                    ref var s=ref best.samples[i];
                    s.at=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    s.turn=new Quaternion(r.ReadInt16()/32767f,r.ReadInt16()/32767f,r.ReadInt16()/32767f,r.ReadInt16()/32767f).normalized;
                    s.steer=r.ReadInt16()/100f;s.spin=r.ReadInt16()/90f;
                }
                best.count=n;
            }catch(Exception e){Debug.LogWarning("AMHERST rally ghost unreadable: "+e.Message);}
        }

        public void Drop(){if(see)Object.Destroy(see);if(car)Object.Destroy(car);see=null;car=null;shown=int.MinValue;}
    }
}
