#if AMHERST_TESTS
using System;
using System.Collections;
using Amherst.Net16;
using UnityEngine;
using UnityEngine.InputSystem;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool selfie132Testing,selfie132Dedicated,selfie132Loss;
        int selfie132Films,selfie132PiecesSent,selfie132Lost,selfie132Over;
        readonly int[] selfie132Decoded=new int[Selfie132Seats];
        double selfie132FilmMs,selfie132FilmMax,selfie132DecodeMax;

        int selfie138Video=Selfie132All;
        struct Selfie138Time {
            int count;
            double total,peak;
            internal void Add(long start,long end){
                double ms=(end-start)*1000d/Stopwatch.Frequency;
                total+=ms;peak=Math.Max(peak,ms);count++;
            }
            public override string ToString()=>$"{total/Math.Max(1,count):F3}/{peak:F3}({count})";
        }
        Selfie138Time selfie138Aim,selfie138People,selfie138Town,selfie138Show,selfie138Request,selfie138Render,selfie138Mirror,selfie138Submit,selfie138Encode,selfie138Queue;

        static double Selfie132Ms(long start)=>(Stopwatch.GetTimestamp()-start)*1000d/Stopwatch.Frequency;

        // Supply consent only in the isolated picture probe. The call UI has its own test.
        int Selfie132TestMask(){
            if(!coop16On)return 1;
            int mask=coop16ServerOn?0:1<<Coop16Me;
            for(int i=selfie132Dedicated?1:0;i<Selfie132Seats;i++)
                if(i!=Coop16Me&&(coop16Client?coop16Guests[i].here:coop16.Peers[i].Live))mask|=1<<i;
            return mask&(selfie132Dedicated?6:7);
        }

        bool Selfie132Drop(){
            if(!selfie132Loss||++selfie132PiecesSent%10!=0)return false;
            selfie132Lost++;
            return true;
        }

        void Selfie132BadPieces(){
            var writer=new Net16Writer(64);
            var reader=new Net16Reader();
            int from=coop16Client?0:1;
            void Reject(int sender,int size,int part){
                writer.Reset();writer.Byte(sender);writer.Byte(0);writer.U32(1);
                writer.U16(size);writer.Byte(part);writer.Byte(1);
                Selfie132Hear(from,reader.Set(writer.Data,0,writer.Length));
                Require(!reader.Ok,"selfie132 accepted hostile piece");
            }
            Reject(255,128,0);Reject(from,65535,0);Reject(from,2000,9);Reject(from,2000,0);
            var budget=new Selfie132Budget();
            Require(budget.Take(1,40000)&&!budget.Take(1.99,1)&&budget.Take(2,1),"selfie132 sliding window");
            var stream=new Selfie132Stream();
            var junk=new byte[Selfie132Max];
            Require(!stream.Accept(1,1,2000,0,junk,0,Selfie132Part)&&
                    !stream.Accept(1.1,2,2000,1,junk,0,2000-Selfie132Part)&&
                    !stream.Accept(1.2,1,2000,1,junk,0,2000-Selfie132Part)&&
                    !stream.Accept(1.3,2,2000,0,junk,0,Selfie132Part)&&stream.bytes==0,
                    "selfie132 partial or corrupt image published");
            Debug.Log("PROBE PASS selfie132 hostile pieces, late fragments and rate limit");
        }

        // Use a separate target so the controls never replace a picture or enter the wire.
        void Selfie141Measure(string label,Texture2D image){
            var cam=selfie132Camera;
            var near=cam.nearClipPlane;
            var far=cam.farClipPlane;
            var clear=cam.clearFlags;
            var color=cam.backgroundColor;
            var target=RenderTexture.GetTemporary(Selfie132Width,Selfie132Height,24,RenderTextureFormat.ARGB32);
            var request=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target};
            var active=RenderTexture.active;
            try{
                const float split=2.25f;
                cam.farClipPlane=split;
                long start=Stopwatch.GetTimestamp();
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,request);
                double person=Selfie132Ms(start);
                cam.farClipPlane=far;
                cam.nearClipPlane=split;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Color.magenta;
                start=Stopwatch.GetTimestamp();
                selfie141Street.Begin(cam);
                Selfie141People();
                town.Selfie141Town(selfie141Street,lens.transform.position);
                selfie141Street.Show();
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,request);
                selfie141Street.Hide();
                double background=Selfie132Ms(start);
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,Selfie132Width,Selfie132Height),0,0);
                var pixels=image.GetRawTextureData<byte>();
                // Count solid skyline above a level road. Ignore the caller and sky even at night.
                int solid=0;
                for(int x=0;x<Selfie132Width;x++){
                    float u=(x+.5f)/Selfie132Width;
                    float low=cam.ViewportToWorldPoint(new Vector3(u,0,10)).y-selfie132Eye.y;
                    float high=cam.ViewportToWorldPoint(new Vector3(u,1,10)).y-selfie132Eye.y;
                    int horizon=Mathf.CeilToInt(Selfie132Height*Mathf.InverseLerp(low,high,0));
                    for(int y=horizon;y<Selfie132Height;y++){
                        int i=3*(y*Selfie132Width+x);
                        if(pixels[i]<245||pixels[i+1]>10||pixels[i+2]<245)solid++;
                    }
                }
                float share=(float)solid/(Selfie132Width*Selfie132Height);
                Debug.Log($"selfie141 {label} skyline_frame_share={share:F4} background_ms={background:F3} person_ms={person:F3} (independent controls)");
                if(label=="standing"||label=="walking")Require(share>.02f,"selfie141 empty skyline "+label);
            }finally{
                selfie141Street.Hide();
                cam.nearClipPlane=near;cam.farClipPlane=far;
                cam.clearFlags=clear;cam.backgroundColor=color;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        void Selfie132Snapshot(string label){
            int me=Coop16Me;
            var preview=Selfie132Picture(me) as RenderTexture;
            Require(preview&&preview.width==Selfie132Width&&preview.height==Selfie132Height&&!selfie132Dim,
                "selfie132 stale "+label);
            var image=new Texture2D(Selfie132Width,Selfie132Height,TextureFormat.RGB24,false);
            var old=RenderTexture.active;
            try{
                RenderTexture.active=preview;
                image.ReadPixels(new Rect(0,0,Selfie132Width,Selfie132Height),0,0);
                image.Apply();
                var pixels=image.GetRawTextureData<byte>();
                int lo=255,hi=0;
                for(int i=0;i<pixels.Length;i++){lo=Math.Min(lo,pixels[i]);hi=Math.Max(hi,pixels[i]);}
                Require(hi-lo>8,"selfie132 blank "+label);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(TestFolder,"selfie132-"+label+".png"),image.EncodeToPNG());
                var jpeg=image.EncodeToJPG(25);
                if(jpeg.Length<=Selfie132Max){
                    Require(Selfie132Jpeg(jpeg,jpeg.Length),"selfie132 encoder header");
                    int j=2;
                    while(j+9<jpeg.Length&&jpeg[j+1]!=192)j+=2+256*jpeg[j+2]+jpeg[j+3];
                    Require(j+9<jpeg.Length,"selfie132 frame marker");
                    jpeg[j+7]=255;
                    Require(!Selfie132Jpeg(jpeg,jpeg.Length),"selfie132 oversize accepted");
                }
                Debug.Log($"PROBE PASS selfie132 {label} range={Vector3.Distance(selfie132Eye,EyesTalk32(activePerson)):F2} contrast={hi-lo}");
                Selfie141Measure(label,image);
            }finally{RenderTexture.active=old;Destroy(image);}
        }

        IEnumerator Selfie132Sample(string label){
            int before=selfie132Films;
            double limit=Coop16Now+10;
            while(selfie132Films<before+5&&Coop16Now<limit){
                Selfie132Tick(Time.unscaledDeltaTime);
                yield return null;
            }
            Require(selfie132Films>=before+5,"selfie132 film timeout "+label);
            Selfie132Snapshot(label);
        }

        // The phone comes in from arm's length to a wall while the caller turns: everything a fresh scan sees must be prepared.
        void Selfie141Near(string label){
            var cam=selfie132Camera;var t=cam.transform;
            var at=t.position;var facing=t.rotation;float angle=cam.fieldOfView;
            int seen=0,missing=0,narrow=0;
            try{
                for(int pass=0;pass<2;pass++)
                for(int i=0;i<24;i++)for(int side=-1;side<=1;side+=2){
                    var look=Quaternion.Euler(6,i*15,0);
                    t.SetPositionAndRotation(at,look);cam.fieldOfView=60;
                    town.Selfie141Ready(cam,pass==0?Neighborhood.Selfie141Widest:60);
                    t.SetPositionAndRotation(at-look*Vector3.forward*.94f,Quaternion.Euler(6,i*15+2.9f*side,0));cam.fieldOfView=80;
                    int lost=town.Selfie141Lost(cam,out int all);
                    if(pass==0){seen+=all;missing+=lost;}else narrow+=lost;
                }
            }finally{
                t.SetPositionAndRotation(at,facing);cam.fieldOfView=angle;town.Selfie141Clear();
            }
            Debug.Log($"PROBE {(missing==0&&seen>0?"PASS":"FAIL")} selfie141 near wall {label} seen={seen} missing={missing} (prepared for 60 degrees: {narrow})");
            Require(missing==0&&seen>0,"selfie141 near wall "+label);
        }

        IEnumerator Selfie132Solo(){
            Talk16ProbeTakeControl();
            Valley.RequestHour(13,true);
            // Keep a street frontage behind the caller instead of the longest straight road.
            Place(coop16Town,0);
            Require(LaneNear(coop16Town,Vector2.up,out var lane,out float facing),"selfie141 town lane");
            Place(lane,facing);
            yield return Run(2.5f);
            Vector2 start=player;
            float bearing=heading;
            Talk16ProbeStand(start,bearing);
            yield return Selfie132Sample("standing");
            Selfie141Near("town");
            Require(selfie132Weight>.7f&&(!slab14||!slab14.gameObject.activeSelf),"selfie132 arm or phone");
            castHeld.Add(Key.W);
            yield return Selfie132Sample("walking");
            castHeld.Remove(Key.W);
            Require((player-start).sqrMagnitude>.04f,"selfie132 no walking");
            Talk16ProbeMoveOnFoot(start,bearing);
            // A known plane checks the near limit independently of the map revision.
            var wall=new GameObject("Selfie132 test wall");
            wall.transform.SetPositionAndRotation(EyesTalk32(activePerson)+walker.forward*.72f,walker.rotation);
            wall.AddComponent<BoxCollider>().size=new Vector3(3,3,.1f);
            yield return Selfie132Sample("wall");
            Require(Vector3.Distance(selfie132Eye,EyesTalk32(activePerson))<.7f,"selfie132 wall clipping");
            Destroy(wall);
            Place(start,bearing);
            yield return Selfie132Sample("driver");
            Require(selfie132Mounted&&!Selfie132Arm,"selfie132 driver hand");
            var eyes=EyesTalk32(activePerson);
            var ray=selfie132Eye-eyes;
            Require(ray.magnitude<=.411f,"selfie132 lens outside seat");
            var panel=new GameObject("Selfie132 cabin panel");
            panel.transform.SetPositionAndRotation(eyes+ray.normalized*.29f,Quaternion.LookRotation(ray));
            panel.AddComponent<BoxCollider>().size=new Vector3(.25f,.25f,.02f);
            yield return new WaitForFixedUpdate();
            Require(Selfie138Sweep(eyes,ray.normalized,.41f,.41f)<.24f,"selfie132 cabin obstruction");
            Destroy(panel);
            Valley.RequestHour(23,true);
            Talk16ProbeStand(start,bearing);
            yield return Selfie132Sample("night");
            yield return Selfie138HangUp();
            selfie138Video=1;
            yield return Selfie132Sample("reopened");
            Talk16ProbeStand(shelter28Site.Map(0,9),0);
            double until=Time.realtimeSinceStartupAsDouble+60;
            for(int quiet=0;quiet<30&&Time.realtimeSinceStartupAsDouble<until;quiet=town.Queued==0?quiet+1:0)yield return null;
            yield return Selfie132Sample("woods");
            Selfie141Near("woods");
        }

        bool Selfie132Apart(int expected){
            if(!coop16On||Selfie132TestMask()!=expected)return false;
            for(int i=0;i<Selfie132Seats;i++){
                if(i==Coop16Me||(expected&(1<<i))==0)continue;
                var g=coop16Guests[i];
                if(!g.heard||!coop16ServerOn&&(player-g.map).sqrMagnitude<2000*2000)return false;
                for(int j=i+1;j<Selfie132Seats;j++)
                    if(j!=Coop16Me&&(expected&(1<<j))!=0&&(g.map-coop16Guests[j].map).sqrMagnitude<2000*2000)return false;
            }
            return true;
        }

        IEnumerator Selfie138HangUp(){
            var camera=selfie132Camera;
            var preview=selfie132Preview;
            var target=selfie132Target;
            var encoder=selfie132Encoder;
            var pictures=new Texture2D[Selfie132Seats];
            for(int i=0;i<Selfie132Seats;i++)pictures[i]=selfie132Streams?[i]?.texture;
            selfie138Video=0;
            Selfie138Changed(0,0);
            double end=Coop16Now+6;
            do{
                Selfie132Tick(Time.unscaledDeltaTime);
                yield return null;
            }while((selfie138ReleaseAt>0||target||encoder!=null&&encoder.reading)&&Coop16Now<end);
            // Unity destroys at the end of the frame. A viewer has no lens that takes one longer.
            yield return null;
            Require(!camera&&!preview&&!target&&!selfie132Lens&&selfie132Encoder==null&&
                selfie141Street==null&&selfie132Request==null&&(encoder==null||!encoder.reading),"selfie132 capture retained");
            foreach(var texture in pictures)Require(!texture,"selfie132 received picture retained");
            Debug.Log("PROBE PASS selfie132 released camera, targets, encoder and pictures");
        }

        IEnumerator Selfie138Sync(int stage){
            yield return Coop16Stage(stage,20);
            Require(coop16On&&Selfie132TestMask()==3&&coop16PeerStage>=coop29Part*256+stage,
                "selfie132 missing peer at stage "+stage);
        }

        IEnumerator Selfie138Reopen(int me){
            yield return Selfie138HangUp();
            yield return Selfie138Sync(2);
            // First reopen as a receive-only guest with no lens to own cleanup.
            selfie138Video=1;
            int before=selfie132Decoded[0];
            double end=Coop16Now+20;
            while(Coop16Now<end&&coop16On&&(me==0?!Selfie132Picture(0):selfie132Decoded[0]==before))
                yield return null;
            Require(Selfie132Picture(0)&&(me==0||!selfie132Camera&&selfie132Decoded[0]>before),
                "selfie132 viewer reopen");
            yield return Selfie138Sync(3);
            yield return Selfie138HangUp();
            yield return Selfie138Sync(4);
            before=selfie132Decoded[1-me];
            selfie138Video=3;
            end=Coop16Now+20;
            while(Coop16Now<end&&coop16On&&(!Selfie132Picture(me)||selfie132Decoded[1-me]==before))
                yield return null;
            Require(Selfie132Picture(me)&&Selfie132Picture(1-me)&&selfie132Decoded[1-me]>before,
                "selfie132 two-way reopen");
            yield return Selfie138Sync(5);
            // Let the guest see the host's acknowledgment before disconnecting.
            if(me==0)Coop16Reached(6);
            else{
                end=Coop16Now+20;
                while(coop16On&&coop16PeerStage<coop29Part*256+6&&Coop16Now<end)yield return null;
                Require(coop16PeerStage>=coop29Part*256+6,"selfie132 missing host acknowledgment");
            }
            Debug.Log("PROBE PASS selfie132 viewer and two-way reopen");
        }

        IEnumerator Selfie132Group(){
            selfie132Dedicated=coop16ServerOn||coop16Duo>0;
            if(!selfie132Dedicated)coop16Probing=true;
            int expected=selfie132Dedicated?6:7;
            double deadline=Coop16Now+210;
            while((!coop16On||Selfie132TestMask()!=expected)&&Coop16Now<deadline)yield return null;
            Require(coop16On&&Selfie132TestMask()==expected,"selfie132 missing seats");
            int me=Coop16Me;
            if(!coop16ServerOn){
                Talk16ProbeTakeControl();
                var site=me==0?new Vector2(-399,1590):me==1?new Vector2(0,-1300):new Vector2(2400,900);
                Coop16OnRoad(site,0);
            }
            while(!Selfie132Apart(expected)&&Coop16Now<deadline)yield return null;
            Require(Selfie132Apart(expected),"selfie132 distance");
            Selfie132BadPieces();
            double begin=Coop16Now;
            int received=0;
            var beforeLoss=new int[Selfie132Seats];
            while(Coop16Now-begin<14){
                if(!selfie132Loss&&Coop16Now-begin>4){
                    selfie132Loss=true;
                    selfie132Decoded.CopyTo(beforeLoss,0);
                }
                Selfie132Tick(Time.unscaledDeltaTime);
                if(!coop16ServerOn&&selfie132Loss)for(int i=0;i<Selfie132Seats;i++){
                    if(i!=me&&Selfie132Picture(i)&&selfie132Decoded[i]-beforeLoss[i]>=3)received|=1<<i;
                }
                yield return null;
            }
            if(!coop16ServerOn){
                Require((received&expected)==(expected&~(1<<me))&&Selfie132Picture(me),"selfie132 missing pictures "+received);
                int peak=selfie132Streams[me].output.peak;
                Require(peak>0&&peak<=40000,"selfie132 bandwidth");
                Debug.Log($"PROBE PASS selfie132 seat={me} pictures={received} decoded={string.Join(",",selfie132Decoded)} peak_Bps={peak}");
            }else{
                Require(!selfie132Camera&&selfie132Streams?[1]?.bytes>0&&selfie132Streams?[2]?.bytes>0,
                    "selfie132 headless relay");
                Debug.Log($"PROBE PASS selfie132 server peak_Bps={selfie132Streams[1].input.peak},{selfie132Streams[2].input.peak}");
            }
            Debug.Log($"selfie132 loss={selfie132Lost}/{selfie132PiecesSent}");
            Require(selfie132Lost>0&&selfie132Lost==selfie132PiecesSent/10,"selfie132 loss injection");
            if(me==2){yield return new WaitForSecondsRealtime(2);Coop16Stop();yield break;}
            deadline=Coop16Now+20;
            while((Selfie132TestMask()&4)!=0&&Coop16Now<deadline){
                Selfie132Tick(Time.unscaledDeltaTime);yield return null;
            }
            Require(coop16On&&(Selfie132TestMask()&4)==0&&!Selfie132Picture(2),"selfie132 departed seat");
            if(!selfie132Dedicated){
                int other=1-me,then=selfie132Decoded[other];
                while(selfie132Decoded[other]==then&&Coop16Now<deadline){
                    Selfie132Tick(Time.unscaledDeltaTime);yield return null;
                }
                Require(coop16On&&selfie132Decoded[other]>then&&Selfie132Picture(other),"selfie132 remaining call stalled");
                Debug.Log($"selfie132 post-departure seat={me} peer={other} decoded={then}->{selfie132Decoded[other]}");
                // Two remain. The shared stage counter would wait for the third one forever.
                coop29Testing=false;
                yield return Selfie138Sync(1);
            }
            Debug.Log("PROBE PASS selfie132 departure");
            if(!selfie132Dedicated)yield return Selfie138Reopen(me);
            if(!coop16Client)yield return new WaitForSecondsRealtime(3);
        }

        IEnumerator Selfie132Probe(bool multi){
            Require(coop16ServerOn||!Valley.Headless,"selfie132 needs graphics on players");
            bool probing=coop16Probing;
            selfie138Video=Selfie132All;
            selfie132Testing=true;
            try{
                if(multi)yield return Selfie132Group();
                else yield return Selfie132Solo();
                Debug.Log($"selfie132 mean/max_ms(count) aim={selfie138Aim} people={selfie138People} town={selfie138Town} show={selfie138Show} request={selfie138Request} URP={selfie138Render} mirror={selfie138Mirror} readback_submit={selfie138Submit} JPEG={selfie138Encode} queue={selfie138Queue}");
                Debug.Log($"PROBE PASS selfie132 films={selfie132Films} mean_ms={selfie132FilmMs/Math.Max(1,selfie132Films):F3} max_ms={selfie132FilmMax:F3} over_1.2_ms={selfie132Over} decode_max_ms={selfie132DecodeMax:F3}");
            }finally{
                coop16Probing=probing;
                selfie132Testing=false;
                Selfie132Clear();
            }
        }
    }

    public sealed partial class Neighborhood
    {
        internal void Selfie141Ready(Camera cam,float angle){
            Selfie141Clear();
            do Selfie141Prepare(cam,angle);while(selfie141Cursor<Selfie141Ring.Length);
        }
        // How many trees and parked cars of a fresh scan the prepared list lacks. A stale list is made anew in the game.
        internal int Selfie141Lost(Camera cam,out int all){
            all=0;
            if(Selfie141Stale(cam.transform.position,cam.transform.forward))throw new Exception("selfie141 near wall: list is stale");
            var had=new System.Collections.Generic.HashSet<Vector3>();
            for(int i=0;i<selfie141CarCount;i++)had.Add(selfie141Cars[i].pose.GetPosition());
            for(int i=0;i<selfie141TreeCount;i++)had.Add(selfie141Trees[i].at);
            var view=GeometryUtility.CalculateFrustumPlanes(cam);
            Selfie141Reset(cam.transform.position,cam.transform.forward,view,0);
            Selfie141Scan(Selfie141Ring.Length,125,215);
            int lost=0;
            for(int i=0;i<selfie141CarCount;i++){all++;if(!had.Contains(selfie141Cars[i].pose.GetPosition()))lost++;}
            for(int i=0;i<selfie141TreeCount;i++){all++;if(!had.Contains(selfie141Trees[i].at))lost++;}
            return lost;
        }
    }
}
#endif
