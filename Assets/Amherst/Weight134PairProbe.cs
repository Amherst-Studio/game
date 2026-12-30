#if AMHERST_TESTS
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The camera belongs to the observer. Only the other end presses the movement keys.
        IEnumerator Weight134Pair(bool observer){
            Weight134PacketProbe();
            Vector2 lane=new(681.9341f,-978.8363f);
            var way=Direction(101.75f*Mathf.Deg2Rad);
            var across=new Vector2(-way.y,way.x);
            if(!coop16ServerOn){
                crash8NoParked=true;
                trafficNone=true;
                yield return Move10Visit(lane);
                if(observer){
                    Directory.CreateDirectory(TestFolder);
                    Move10Put(lane+way*9-across*5,Heading(across));
                    Weight134Camera=new GameObject("Weight134 guest").AddComponent<Camera>();
                    Weight134Camera.enabled=false;
                    Weight134Frame=new RenderTexture(Weight134Width,Weight134Height,24,RenderTextureFormat.ARGB32);
                    Weight134Strip=new Texture2D(8*Weight134Width,Weight134Height,TextureFormat.RGB24,false);
                }
            }
            try{
                for(int n=0;n<2;n++){
                    if(!observer&&!coop16ServerOn){
                        Move10Put(lane,Heading(way));
                        yield return Move10Frames(30);
                    }
                    yield return Coop16Stage(2+n*2,80);
                    if(!coop16ServerOn){
                        if(observer)yield return Weight134WatchGuest(way,n==1);
                        else{
                            yield return Coop16Wait(.55f);
                            m10InDir=way;
                            m10InRun=true;
                            double began=Weight134Motion.Time;
                            float end=Time.realtimeSinceStartup+12;
                            while(Weight134Motion.Time-began<3.46&&Time.realtimeSinceStartup<end)yield return null;
                            var from=player;
                            float peak=Weight134Motion.Speed;
                            m10InDir=n==0?default:-way;
                            began=Weight134Motion.Time;
                            while(Weight134Motion.Time-began<1.98&&Time.realtimeSinceStartup<end)yield return null;
                            float dist=(player-from).magnitude;
                            bool done=n==0?dist>=3.45f&&dist<=5.1f&&m10Vel.magnitude<.055f:
                                Vector2.Dot(m10Vel,-way)>.45f&&Vector2.Dot(Direction(bodyAngle),way)<-.97f;
                            Coop16Check(peak>6.7f&&done,"weight134 sender "+(n==0?"stop":"reverse"),
                                Move10F($"peak={peak:F2} net={dist:F3}m"));
                            m10InRun=false;m10InDir=default;
                        }
                    }
                    yield return Coop16Stage(3+n*2,60);
                }
                yield return Coop16Wait(.6f);
            }finally{
                if(Weight134Camera){
                    Weight134Camera.targetTexture=null;
                    Weight134Frame.Release();
                    Destroy(Weight134Camera.gameObject);Destroy(Weight134Frame);Destroy(Weight134Strip);
                }
                move10Scripted=false;
            }
        }

        IEnumerator Weight134WatchGuest(Vector2 way,bool cut){
            var guest=coop16Guests[Coop16Other()];
            var end=new WaitForEndOfFrame();
            string name=cut?"guest-180":"guest-stop";
            var trace=new StringBuilder("shown,x,south,speed,heading,step,support,phase,lean,bank,leftLock,rightLock,brake,minHipRatio,maxReachRatio\n");
            Weight134BrakePose plant=default;
            float timeout=Time.realtimeSinceStartup+22;
            double began=-1,change=-1,now=0;
            int images=0,feet=0,contacts=0,last=0,rows=0;
            float peak=0,lean=0,angle=0,speed=0,turn=-1;
            Vector2 from=default,at=default;
            while(Time.realtimeSinceStartup<timeout&&coop16On){
                yield return end;
                var rig=guest.rig;
                var v=guest.Weight134Track.view;
                var b=v.body;
                now=guest.track.Shown;
                if(rig==null||!rig.body||!rig.body.gameObject.activeInHierarchy||!v.posed||
                    (began<0&&!b.Active)){yield return null;continue;}
                if(began<0){began=now;last=b.Support;}
                at=Move10Map(rig.body.position);
                speed=b.Speed;
                peak=Mathf.Max(peak,speed);
                lean=Mathf.Max(lean,b.Lean);
                if(b.Support!=last){contacts++;last=b.Support;}
                if(v.left.Planted||v.right.Planted)feet++;
                if(cut)plant.Read(rig,b,b.Support<0?v.left.Planted:v.right.Planted);
                rows++;
                if(change<0&&peak>6.5f&&(b.Braking||b.Reversing)){change=now;from=at;}
                angle=Mathf.Abs(Angle(Heading(way),guest.yaw))*Mathf.Rad2Deg;
                if(change>=0&&turn<0&&angle>176&&speed>.3f)turn=(float)(now-change);
                trace.AppendLine(Move10F($"{now:F4},{at.x:F4},{at.y:F4},{speed:F3},{guest.yaw:F3},{b.Steps},{b.Support},{b.Phase:F3},{b.Lean:F2},{b.Bank:F2},{v.left.Planted},{v.right.Planted},{b.Braking},{plant.height:F4},{plant.reach:F4}"));
                if(!cut&&change<0&&images<8&&now-began>=images*.4){
                    Weight134Picture(images++,way,rig.body);
                    if(images==8)Weight134SaveStrip("guest-start");
                }
                if(change>=0){
                    int column=images-(cut?0:8);
                    if(column>=0&&column<8&&now-change>=column*(cut?.235:.216))
                        Weight134Picture((images++)%8,way,rig.body);
                    if(now-change>=1.85)break;
                }
                yield return null;
            }
            File.WriteAllText(Path.Combine(TestFolder,"weight134-"+name+".csv"),trace.ToString());
            if(images==(cut?8:16))Weight134SaveStrip(name);
            float distance=(at-from).magnitude;
            bool done=cut?plant.Pass&&angle>176&&turn>=.85f&&turn<1.78f:distance>3.1f&&distance<5.4f&&speed<.06f;
            Coop16Check(done&&change>began&&peak>6.6f&&lean>4&&contacts>=9&&feet>rows*.29f&&images==(cut?8:16),
                "weight134 "+name,Move10F($"speed={peak:F2} lean={lean:F1} contacts={contacts} planted={feet}/{rows} distance={distance:F2} turn={turn:F2}s photos={images} cutFrames={plant.samples} hip/H={plant.height:F3} reach/H={plant.reach:F3}"));
        }

        void Weight134SaveStrip(string name){
            Weight134Strip.Apply(false);
            File.WriteAllBytes(Path.Combine(TestFolder,"weight134-"+name+".png"),Weight134Strip.EncodeToPNG());
        }

        // Hold a hit through packet loss, then hit the same place again. No wall clock may replay it.
        void Weight134PacketProbe(){
            Weight134HitEdge edge=default;
            var p=new Coop29Pose{pose=28,aim=34,phase=10};
            edge.Receive(p);
            bool once=edge.Take()==34;
            for(int i=0;i<120;i++){
                if(i==4||i==116){p.phase=143;edge.Receive(p);}
                once&=edge.Take()==0;
            }
            p.phase=3;edge.Receive(p);
            once&=edge.Take()==34&&edge.Take()==0;
            var replay=new Weight134Peer();
            p=new Coop29Pose{pose=0,aim=90,phase=131};
            for(int i=0;i<36;i++)replay.Read(1000+50*i,1,6.9f,(i*32+176)&255,p,true);
            var mid=replay.Sample(2.725);
            var delayed=replay.Sample(5);
            bool steady=Mathf.Abs(Mathf.DeltaAngle(mid.phase*360,0))<.005f&&Mathf.Abs(delayed.phase-.0625f)<.0001f&&delayed.flags==131;
            if(coop16On)Coop16Check(once&&steady,"weight134 hit and phase through packet loss",Move10F($"once={once} wrap={mid.phase:F3} hold={delayed.phase:F3}"));
            else Move10Line(once&&steady,Move10F($"weight134 packet loss once={once} wrap={mid.phase:F3} hold={delayed.phase:F3}"));
        }
    }
}
#endif
