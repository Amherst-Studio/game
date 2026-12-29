#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using Amherst.Net16;
using UnityEngine;
using Watch48=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool passed48;
        const float tick48=1f/60;
        static float Speed48(int frame)=>frame<30?0:frame<90?1.4f:frame<162?4.2f:0;

        // Record 20 Hz packets, then play them through the guest's 100 ms buffer.
        static Net16Writer[] Record48(Vector3 start){
            var packets=new Net16Writer[90];
            var at=start;
            for(int n=0;n<packets.Length;n++){
                float speed=Speed48(3*n);
                var p=new Coop29Player{seat=1,flags=F16Walking,stamp=n*50,x=at.x,y=at.y,z=at.z,
                    mapX=at.x,mapY=-at.z,yaw=n<70?0:Mathf.PI,speed=speed,pace=speed>0?255:0,run=speed>2?255:0,
                    stride=(int)(Mathf.Repeat((at.z-start.z)/1.5f,1)*255),pose=new Coop29Pose{aim=90}};
                p.Write(packets[n]=new Net16Writer(128));
                at.z+=speed*.05f;
            }
            return packets;
        }
        static void Replay48(Coop16Guest g,Net16Writer[] packets,Net16Reader reader,int frame){
            int end=frame/3+2;
            for(int k=frame==0?0:end;k<=end&&frame%3==0;k++){
                var packet=packets[k];var p=new Coop29Player();
                if(!packet.Ok||!p.Read(reader.Set(packet.Data,0,packet.Length)))throw new InvalidDataException("steps48 pose");
                g.track.Add(p.stamp,p.stamp*.001,new Vector3(p.x,p.y,p.z),p.yaw,p.seat);
                g.pose=p.pose;g.speed=p.speed;g.stride=p.stride/255f;g.flags=p.flags;
            }
            g.track.Sample(frame/60.0+.1,out g.at,out g.yaw);
            g.map=new Vector2(g.at.x,-g.at.z);
        }

        struct FootMeasure48 {
            bool held,toe;
            Vector3 anchor,previousToe,previousHeel;
            internal int steps;
            internal float worst;
            // At heel roll the next fixed point is where the toe was in the previous frame.
            internal void Read(BodySide side,in Folk9Foot foot,bool seated59){
                Vector3 a=side.ankle.position,b=side.toe.position;a.y=b.y=0;
                bool down=foot.Planted||seated59;
                if(down){
                    bool tip=!seated59&&foot.OnToe;
                    var point=tip?b:a;
                    if(!held){anchor=point;steps++;}
                    else if(toe!=tip)anchor=tip?previousToe:previousHeel;
                    worst=Mathf.Max(worst,Vector3.Distance(anchor,point)*100);
                    toe=tip;
                }
                held=down;previousToe=b;previousHeel=a;
            }
        }
        sealed class Measure48 {
            readonly Quaternion[] last=new Quaternion[5];
            readonly float[] jump=new float[3];
            readonly long[] ticks=new long[2];
            readonly int[] count=new int[2];
            FootMeasure48 left,right;
            int kneeFrame50,slipFrame50;
            long bytes;
            internal void Read(CastRig rig,int n,long elapsed,long allocated){
                var state=rig.steps48;
                int kind=state.fade48.Blending48?1:0;
                ticks[kind]+=elapsed;count[kind]++;bytes+=allocated;
                if(!state.visible48)throw new InvalidOperationException("steps48 actor outside view");
                float lastKnee=jump[1],lastSlip=Mathf.Max(left.worst,right.worst);
                for(int i=0;i<5;i++){
                    var bone=i switch{0=>rig.left.thigh,1=>rig.right.thigh,2=>rig.left.knee,3=>rig.right.knee,_=>rig.spine};
                    // Against the body: a turn on the spot is no jerk of the knee.
                    var now=Quaternion.Inverse(rig.body.rotation)*bone.rotation;
                    if(n>0)jump[i/2]=Mathf.Max(jump[i/2],Quaternion.Angle(last[i],now));
                    last[i]=now;
                }
                left.Read(rig.left,state.soles.left,state.seat48>=1);
                right.Read(rig.right,state.soles.right,state.seat48>=1);
                if(jump[1]>lastKnee)kneeFrame50=n;
                if(Mathf.Max(left.worst,right.worst)>lastSlip)slipFrame50=n;
            }
            double Ms(int i)=>ticks[i]*1000.0/Watch48.Frequency/Math.Max(1,count[i]);
            internal bool Report(string name){
                // A running knee swings about 900 degrees a second, more where a walk turns into a run at once as it does here. The time is for the whole pose, not for the blend alone.
                float slip=Mathf.Max(left.worst,right.worst);
                bool ok=jump[0]<=15&&jump[1]<=20&&jump[2]<=15&&slip<3&&left.steps>=2&&right.steps>=2&&
                    count[0]>0&&count[1]>0&&Ms(0)<=.12&&Ms(1)<=.12&&bytes==0;
                Debug.Log($"steps48 {name} 60 Hz max degrees thigh {jump[0]:F2} knee {jump[1]:F2} spine {jump[2]:F2}, max cm/step {slip:F3} ({left.steps+right.steps} contacts), ms/person steady {Ms(0):F5} blend {Ms(1):F5}, bytes {bytes}, {(ok?"PASS":"FAIL")}");
                if(name=="event")Debug.Log($"steps48 event worst knee frame={kneeFrame50} slip frame={slipFrame50}");
                return ok;
            }
        }

        static void Picture48(Texture2D sheet,int cell){
            const int w=192,h=256;
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            var from=shot.GetPixels32();var tile=new Color32[w*h];
            int width=Mathf.Min(shot.width,shot.height*w/h),x0=(shot.width-width)/2;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                tile[y*w+x]=from[y*shot.height/h*shot.width+x0+x*width/w];
            sheet.SetPixels32(cell%4*w,(2-cell/4)*h,w,h,tile);
            Destroy(shot);
        }
        IEnumerator StepsProbe48(){
            double until=Time.realtimeSinceStartupAsDouble+285;
            while(!ready&&Time.realtimeSinceStartupAsDouble<until)yield return null;
            if(!ready)throw new TimeoutException("steps48 loading");
            mute=true;page=0;Navigate(-1);missions13?.Still(1e6f);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(folder))folder=TestFolder;
            Directory.CreateDirectory(folder);
            var end=new WaitForEndOfFrame();
            float old=Time.captureDeltaTime;Time.captureFramerate=60;
            bool ok=true;
            Debug.Log("steps48 old unavailable: legacy clips removed, no runtime baseline");
            // A fixed level plane above the terrain keeps the result independent of curbs.
            var start=data.World(player,0)+new Vector3(6,0,-3);
            // Keep the camera clear of walls along the whole take.
            for(int i=0;i<128;i++){
                var p=player+new Vector2(Valley.Hash01(i,48)*40-20,Valley.Hash01(i,49)*40-16);
                bool clear=true;
                for(int z=0;z<=8&&clear;z++)
                    for(int x=0;x<=4&&clear;x++)clear=!town.Blocked(p+new Vector2(x,-z),.65f);
                if(clear){start=data.World(p,0);break;}
            }
            for(int n=0;n<=8;n++)start.y=Mathf.Max(start.y,data.Height(new Vector2(start.x,-start.z-n)));
            start.y+=.5f;
            var packets=Record48(start);var reader=new Net16Reader();
            foreach(var name in new[]{"officer","friend","event","gang","room","quarrel","race"}){
                var parent=new GameObject("steps48 "+name);
                var slot=new Events16Rig();
                int model=Factions28Rig(0);
                CastRig rig;
                // The same body in the same size as the gang member. A few percent shift the place in the stride where the run
                // begins, and with it the fastest knee, so only like bodies can be compared.
                if(name=="event"){Events16CastMake(slot,model,Color.white);rig=(CastRig)slot.held;}
                else if(name=="officer")rig=new CastRig(Police28Prefab(0),parent.transform,0);
                else if(name=="friend")rig=new CastRig(0,parent.transform);
                else{rig=new CastRig(folk9Prefabs[model],parent.transform,model,true);rig.body.localScale=Vector3.one*Stature27.Of(folk9Prefabs[model].name);}
                rig.body.gameObject.SetActive(true);
                var officer=new Street13Officer{rig=rig,on=true};
                var guest=new Coop16Guest{rig=rig};
                var member=new Folk{id=65536,faction28=1,life21=6,scale=1,wide=1,lead=-1,rig=model};
                if(name=="gang")rig.steps48.body=new Folk9Body(folk9Library,folk9Female[model],rig.body,rig.named);
                var rest=folk9Library.sets[rig.person.female?1:0]["idle_neutral_01"];
                bool scene=name is "room" or "quarrel" or "race";
                var clips=folk9Library.sets[rig.person.female?1:0];
                var room=new Rooms19Guest{rig=rig,floor=start,turn=Quaternion.identity,clips=clips,spot=new Rooms19Spot{z=.46f}};
                if(name=="quarrel"){member.faction28=0;member.life21=2;member.speed=1.4f;}
                var views=scene?new Texture2D(768,768,TextureFormat.RGB24,false):null;
                var stats=new Measure48();
                for(int pass=0;pass<2;pass++){
                    var at=start;
                    var view=scene&&pass==1?Vector3.forward:Vector3.right;
                    room.clock=0;member.life21Motion=default;
                    HoldCamera(at+view*3.3f+Vector3.up,at+Vector3.up,39);
                    yield return null;
                    rig.steps48.Clear48();slot.clock=guest.idle=0;guest.track.Clear();
                    int lastRace59=0;
                    var sheet=!scene&&pass==1?new Texture2D(768,768,TextureFormat.RGB24,false):null;
                    for(int n=0;n<252;n++){
                        if(Time.realtimeSinceStartupAsDouble>=until)throw new TimeoutException("steps48 exceeded 285 seconds");
                        float speed=Speed48(n),yaw=n>=210?180:0;
                        if(scene){
                            speed=name=="room"||n<30||n>=162?0:1.4f;
                            if(name=="race"){
                                // Step away from a wide car, wait, then return to the rail.
                                speed=n>=30&&n<83?-1.6f:n>=109&&n<162?1.6f:0;
                                if(pass==0&&n<24){
                                    float distance=50-1.2f*n;
                                    int period=Live23.RacePeriod59(distance*distance);
                                    if(n%period!=0&&n-lastRace59<period){yield return null;continue;}
                                }
                            }
                            yaw=name=="room"?0:yaw;
                        }
                        if(name=="friend"){Replay48(guest,packets,reader,n);at=guest.at;yaw=guest.yaw*Mathf.Rad2Deg;}
                        var root=name=="event"?slot.root.transform:rig.body;
                        root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
                        HoldCamera(at+view*3.3f+Vector3.up,at+Vector3.up,39);
                        officer.clock=rig.steps48.clock=n*tick48;
                        member.vel=new Vector2(0,-speed);member.map=new Vector2(at.x,-at.z);
                        member.state=speed>0?FolkState.Walking:FolkState.Standing;
                        long before=GC.GetAllocatedBytesForCurrentThread(),time=Watch48.GetTimestamp();
                        switch(name){
                            case "officer":OfficerSteps48(officer,speed*tick48,tick48,n>=150&&n<162);break;
                            case "friend":CoopSteps48(guest,rig,tick48);break;
                            case "event":Events16CastPose(slot,speed,tick48);break;
                            case "room":
                                room.spot.sit=n>=30&&n<90||n>=162&&n<210;
                                Rooms19PoseGuest(room,tick48);
                                break;
                            case "quarrel":
                                member.life21Pose=n<40?Life21Pose.Point:n<85?Life21Pose.Speak:n<150?Life21Pose.None:n<202?Life21Pose.Arms:Life21Pose.Look;
                                var clip=Life21Clip(member);
                                GangSteps48(member,rig,clip==null?rest:clips[clip],tick48);
                                Life21Upper59(member,rig,tick48,false);
                                break;
                            case "race":
                                bool cheer=n<42||n>=152&&n<204;
                                float interval59=Mathf.Max(1,n-lastRace59)*tick48;
                                RaceSteps59(rig,at,yaw*Mathf.Deg2Rad,n*tick48,interval59,cheer?clips["gestic_talk_relaxed_01"]:rest,cheer?1:0);
                                lastRace59=n;
                                break;
                            case "gang":GangSteps48(member,rig,rest,tick48);break;
                        }
                        long elapsed=Watch48.GetTimestamp()-time,bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                        if(pass==1)stats.Read(rig,n,elapsed,bytes);
                        at.z+=speed*tick48;
                        int shot=n-(n<120?30:162);
                        if(scene){
                            int tile=n switch{24=>0,38=>1,54=>2,104=>3,168=>4,189=>5,_=>-1};
                            if(tile>=0){
                                yield return end;
                                Picture48(views,pass*6+tile);
                            }
                        }else if(pass==1&&shot>=0&&shot<36&&shot%3==0){
                            yield return end;
                            Picture48(sheet,shot/3);
                            if(shot==33){
                                sheet.Apply();
                                File.WriteAllBytes(Path.Combine(folder,"steps48-"+name+(n<120?"-start.png":"-stop.png")),sheet.EncodeToPNG());
                            }
                        }
                        yield return null;
                    }
                    if(sheet)Destroy(sheet);
                }
                if(views){
                    views.Apply();
                    File.WriteAllBytes(Path.Combine(folder,"steps48-"+name+".png"),views.EncodeToPNG());
                    Destroy(views);
                }
                ok&=stats.Report(name);
                if(slot.root)Events16CastDrop(slot);
                Destroy(parent);
            }
            ReleaseCamera();Time.captureDeltaTime=old;
            passed48=ok;Debug.Log(ok?"steps48 PASS":"steps48 FAIL");
        }
    }
}
#endif
