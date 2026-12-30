using UnityEngine;
using Amherst.Net16;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte C16Deform124=50;
        // Three signed millimeters per node, then two bytes for permanently failed mounts.
        const int Deform124Bytes=Deform124Solver.Count*6+2;

        // Use the solver's floats verbatim. Quantizing only on receipt changes the yield step.
        static void Deform124Vector(Net16Writer w,Vector3 v){
            w.F32(v.x);w.F32(v.y);w.F32(v.z);
        }
        static Vector3 Deform124Vector(Net16Reader r)=>new Vector3(r.F32(),r.F32(),r.F32());
        static void Deform124Write(Net16Writer w,in Deform124Patch patch){
            w.Byte(patch.count);
            for(int i=0;i<patch.count;i++){
                var h=patch[i];
                Deform124Vector(w,h.point);Deform124Vector(w,h.inward);w.F32(h.dv);
            }
        }
        static bool Deform124Read(Net16Reader r,Wreck31Car car,out Deform124Patch patch,out float sum){
            patch=default;sum=0;
            int count=r.Byte();
            if(count<1||count>4||r.Left!=28*count)return r.Ok=false;
            patch.count=count;
            for(int i=0;i<count;i++){
                var h=new Deform124Contact{point=Deform124Vector(r),inward=Deform124Vector(r),dv=r.F32(0,40)};
                float n=h.inward.sqrMagnitude;
                if(!r.Ok||n<.98f||n>1.02f)return r.Ok=false;
                if(Mathf.Abs(h.point.x)>car.width*.5f+.8f||Mathf.Abs(h.point.z)>car.length*.5f+.8f||
                    h.point.y< -1||h.point.y>4)return false;
                patch[i]=h;sum+=h.dv;
            }
            return sum>0;
        }

        // A driver can report only their current vehicle. The host picks any second car.
        void Wreck31RequestImpact(Vector3 point,float dv,Vector3 normal,byte kind,in Deform124Patch hit){
            var w=Coop16Begin16(C16Deform124);
            w.I32((int)Wreck31Active);w.Byte(kind);w.F32(Mathf.Min(dv,40));
            Deform124Vector(w,point);Deform124Vector(w,car.InverseTransformDirection(normal).normalized);
            Deform124Write(w,hit);
            Coop16Send(w);
        }
        void Deform124Request(int from,Net16Reader r){
            if(from<=0||from>=coop16Guests.Length||!coop16.Peers[from].Live||
                !Deform124Authority(from,out long key)||!Deform124Driver(from,key,out var c))return;
            if(r.I32()!=key)return; // A reliable report may outlive a change of cars.
            int kind=r.Byte();float dv=r.F32(0,40);
            var point=Deform124Vector(r);var normal=Deform124Vector(r);
            if(!r.Ok||kind>Wreck31Post||dv<2.5f||normal.sqrMagnitude<.98f||normal.sqrMagnitude>1.02f||
                (point-c.at).sqrMagnitude>49||!Deform124Read(r,c,out var patch,out float sum))return;
            float speed=Mathf.Abs(coop16Guests[from].speed);
            dv=Mathf.Min(dv,speed+18);
            // Keep the real pressure distribution when limiting a guest's total impulse.
            float scale=Mathf.Min(1,dv/sum);
            Vector3 center=default;
            for(int i=0;i<patch.count;i++){
                var h=patch[i];center+=h.point*(h.dv/sum);
                h.dv*=scale;patch[i]=h;
            }
            var contact=c.at+c.turn*center;
            if((point-contact).sqrMagnitude>25)return;
            if(dv>=5)wreck31After[from]=Coop16Now+.12;
            Wreck31Crash(c,contact,dv,from,c.turn*normal,kind,patch);
        }

        // Ordered delivery also puts the host's existing #45 repair after every earlier dent.
        void Deform124Send(Wreck31Car c,in Deform124Patch hit){
            if(!coop16On||coop16Client)return;
            var w=Coop16Begin16(C16Deform124);
            w.I32((int)c.key);w.I32((int)(c.key>>32));w.Byte(c.type+1);
            Deform124Vector(w,c.at);w.F32(c.turn.eulerAngles.y);
            Deform124Write(w,hit);
            Coop16Send(w);
        }
        static bool Dent242Valid(Deform124Contact h,Bounds box){
            var d=h.point-box.center;
            float n=h.inward.sqrMagnitude;
            return n>=.98f&&n<=1.02f&&h.dv>0&&h.dv<=.99f&&
                Mathf.Abs(d.x)<=box.extents.x+1&&Mathf.Abs(d.z)<=box.extents.z+1&&h.point.y>=-1&&h.point.y<=4;
        }
        void Deform124SendSnapshot(Wreck31Record record,int to=-1){
            if(!coop16On||coop16Client)return;
            var bytes=Deform124Snapshot(record);
            if(bytes==null||bytes.Length!=Deform124Bytes)return;
            var w=Coop16Begin16(C16Deform124);
            long key=record.car.key;
            // This follows the matching #45 record, so the key identifies the car.
            w.I32((int)key);w.I32((int)(key>>32));w.Byte(255);w.Bytes(bytes,0,bytes.Length);
            var marks=record.deform124?.dent242Marks??default;
            w.Byte(marks.count);
            for(int i=0;i<marks.count;i++){
                var h=marks[i];
                w.Fixed16(h.point.x,1000);w.Fixed16(h.point.y,1000);w.Fixed16(h.point.z,1000);
                w.Byte(127+Mathf.RoundToInt(h.inward.x*127));w.Byte(127+Mathf.RoundToInt(h.inward.y*127));
                w.Byte(127+Mathf.RoundToInt(h.inward.z*127));w.Byte(Mathf.Max(1,Mathf.RoundToInt(h.dv*255)));
            }
            if(to>=0)coop16.Send(to,w.Data,w.Length,true);
            else Coop16Send(w);
        }
        static byte[] Deform124ReadSnapshot(Net16Reader r){
            if(r.Left<Deform124Bytes){r.Ok=false;return null;}
            var bytes=new byte[Deform124Bytes];
            System.Buffer.BlockCopy(r.Data,r.At,bytes,0,bytes.Length);r.At+=bytes.Length;
            return bytes;
        }
        void Deform124Hear(int from,Net16Reader r){
            if(coop16.ReliableId<0){r.Ok=false;return;}
            if(!coop16Client){Deform124Request(from,r);return;}
            if(from!=0)return;
            long key=r.U32()|((long)r.I32()<<32);
            int body=r.Byte();
            if(!r.Ok||key==0)return;
            if(body==255){
                if(r.Left<Deform124Bytes+1||r.Left>Deform124Bytes+41){r.Ok=false;return;}
                if(!wreck31.TryGetValue(key,out var record))return;
                var bytes=Deform124ReadSnapshot(r);
                var marks=new Deform124Patch{count=r.Byte()};
                if(marks.count>4||r.Left!=10*marks.count){r.Ok=false;return;}
                var bounds=Deform124Bounds(record.car);
                for(int i=0;i<marks.count;i++){
                    var h=new Deform124Contact{
                        point=new Vector3(r.Fixed16(1000),r.Fixed16(1000),r.Fixed16(1000)),
                        inward=new Vector3(r.Index(r.Byte(),255)-127,r.Index(r.Byte(),255)-127,r.Index(r.Byte(),255)-127)/127f,
                        dv=r.Byte()/255f
                    };
                    if(!r.Ok||!Dent242Valid(h,bounds)){r.Ok=false;return;}
                    h.inward.Normalize();marks[i]=h;
                }
                if(!Dent242Restore(record,bytes,marks))r.Ok=false;
                return;
            }
            if(body>Valley.CarWidth.Length){r.Ok=false;return;}
            var at=Deform124Vector(r);float angle=r.F32();
            if(!r.Ok)return;
            var c=new Wreck31Car(key,at,Quaternion.Euler(0,angle,0),body-1);
            if(Deform124Read(r,c,out var patch,out _))Deform124Receive(c,patch);
        }
    }
}
