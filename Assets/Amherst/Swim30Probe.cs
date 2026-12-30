#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -amherstTest -detail -swim30Probe: the swimmer's motion. Contact sheets (a picture every
// 0.1 s) from the side, from behind and from above, and the numbers: where the water is on
// the body, the mouth at a breath, how far the hands slip and the largest turn of a joint in
// one frame. A friend's figure is drawn by the same path co-op uses. Sheets go to AMHERST_SHOTS_DIR.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly string[] swim30Views={"side","behind","above","front"};
        // What is measured, over every frame of one scene.
        float swim30Low,swim30High,swim30Mouth,swim30Slip,swim30Jump,swim30Speed;int swim30Slips,swim30Breaths;
        readonly Vector3[] swim30Wrist=new Vector3[2];readonly bool[] swim30Was=new bool[2];
        Quaternion[] swim30Turns;bool swim30Has;Vector3 swim30At;string swim30Jumped;

        void Swim30Clear(){swim30Low=99;swim30High=-99;swim30Mouth=99;swim30Slip=swim30Jump=swim30Speed=0;swim30Slips=swim30Breaths=0;swim30Has=false;swim30Was[0]=swim30Was[1]=false;}
        void Swim30Measure(float dt){
            var rig=activePerson;var s=swim30Me;
            if(rig==null||s.joints==null)return;
            float surf=swim21Surf,shoulders=(rig.left.upper.position.y+rig.right.upper.position.y)*.5f-surf;
            swim30Low=Mathf.Min(swim30Low,shoulders);swim30High=Mathf.Max(swim30High,shoulders);
            if(m10State==M10.Swim&&s.breath>.95f){
                var mouth=rig.head.position+rig.head.rotation*(s.crownAxis*.04f+s.faceAxis*.09f);
                swim30Mouth=Mathf.Min(swim30Mouth,mouth.y-surf);swim30Breaths++;
            }
            var go=walker.position-swim30At;go.y=0;swim30At=walker.position;
            float speed=go.magnitude/dt;
            for(int i=0;i<2;i++){
                var wrist=(i==0?rig.left:rig.right).wrist.position;
                bool pull=m10State==M10.Swim&&s.pulling[i]&&s.stroke[i]>.1f&&s.stroke[i]<.9f;
                if(swim30Has&&pull&&swim30Was[i]&&speed>.5f){
                    swim30Slip+=Mathf.Abs(Vector3.Dot(wrist-swim30Wrist[i],go.normalized))/dt/speed;swim30Slips++;
                    swim30Speed+=speed;
                }
                swim30Wrist[i]=wrist;swim30Was[i]=pull;
            }
            // Against the body's own facing, so that turning round is not a jump.
            swim30Turns??=new Quaternion[s.joints.Length];
            var frame=Quaternion.Inverse(walker.rotation);
            for(int i=0;i<s.joints.Length;i++){
                var name=s.joints[i].name;
                if(name.Contains("Finger")||name.Contains("Eye"))continue;
                var now=frame*s.joints[i].rotation;
                if(swim30Has){
                    float turned=Quaternion.Angle(swim30Turns[i],now);
                    if(turned>swim30Jump){swim30Jump=turned;swim30Jumped=name;}
                }
                swim30Turns[i]=now;
            }
            swim30Has=true;
        }
        string Swim30Numbers()=>Swim21N($"shoulders {swim30Low:F2}..{swim30High:F2} m to the water, ")+
            (swim30Breaths>0?Swim21N($"mouth at a breath at least {swim30Mouth:F2} m, "):"")+
            (swim30Slips>0?Swim21N($"hand slip {swim30Slip/swim30Slips*100:F0}% of {swim30Speed/swim30Slips:F2} m/s, {60/swim30Me.period:F0} cycles a minute, "):"")+
            Swim21N($"largest joint turn {swim30Jump:F0} deg a frame ({swim30Jumped})");

        // At 30 frames a second no joint may turn further than this in one: more reads as a flip.
        void Swim30Smooth(string name)=>Swim21Line(swim30Jump<=25,"swim30 "+name+": no joint snaps",Swim30Numbers());

        // Twelve pictures 0.1 s apart on one sheet, the middle of the screen, the camera going along.
        IEnumerator Swim30Sheet(string name,int view,Func<Vector3> where,Func<Vector3> ahead,Action each=null){
            const int w=400,h=300;
            var sheet=new Texture2D(w*4,h*3,TextureFormat.RGB24,false);
            for(int frame=0;frame<36;frame++){
                var at=where();var F=ahead();var R=Vector3.Cross(Vector3.up,F);
                var eye=view==0?at+R*2.7f+Vector3.up*.55f:view==1?at-F*2.6f+Vector3.up*1.25f:view==3?at+F*2.6f+Vector3.up*.9f:at+Vector3.up*3.1f-F*.25f;
                HoldCamera(eye,at-Vector3.up*(view==2?.3f:.12f),45);
                yield return null;
                each?.Invoke();
                Swim30Measure(1/30f);
                if(frame%3!=0)continue;
                yield return new WaitForEndOfFrame();
                var all=ScreenCapture.CaptureScreenshotAsTexture();
                int n=frame/3,cw=all.width*5/8,ch=all.height*5/6,x0=(all.width-cw)/2,y0=(all.height-ch)/2;
                var from=all.GetPixels32();var to=new Color32[w*h];
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)to[y*w+x]=from[(y0+y*ch/h)*all.width+x0+x*cw/w];
                sheet.SetPixels32((n%4)*w,(2-n/4)*h,w,h,to);
                Destroy(all);
            }
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(!string.IsNullOrEmpty(dir)){
                Directory.CreateDirectory(dir);sheet.Apply();
                File.WriteAllBytes(Path.Combine(dir,"swim30-"+name+"-"+swim30Views[view]+".jpg"),sheet.EncodeToJPG(88));
            }
            Destroy(sheet);ReleaseCamera();
        }
        Vector3 Swim30Me()=>new Vector3(walker.position.x,swim21Surf,walker.position.z);
        Vector3 Swim30Diver()=>Swim30Me()-Vector3.up*swim21Dive;          // the camera goes down with him
        IEnumerator Swim30Scene(string name,int settle,Func<Vector3> where=null){
            yield return Swim21Frames(settle);
            Swim30Clear();
            for(int view=0;view<4;view++){
                if(view==3&&name!="crawl"&&name!="tread")continue;
                yield return Swim30Sheet(name,view,where??Swim30Me,()=>walker.forward);
            }
            Debug.Log("PROBE INFO swim30 "+name+": "+Swim30Numbers());
            Swim30Smooth(name);
        }

        IEnumerator Swim30Probe(){
            while(!ready)yield return null;
            mute=true;testThrottle=false;
            missions13?.Still(1e6f);                       // no mission call across the pictures
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            page=0;Navigate(-1);folkTarget=0;
            var lake=new Vector2(2580,-3648);
            yield return Swim21Visit(lake);
            yield return Swim21Open("Reservoir",lake);
            if(!swim21Found){Swim30Done(old);yield break;}
            Vector2 dry=swim21Dry,way=swim21Way;
            yield return Swim21Visit(lake);
            yield return Swim21Put(lake,0);
            Swim21Line(m10State==M10.Swim,"swim30 afloat",m10State.ToString());

            yield return Swim30Scene("tread",30);
            Swim21Line(swim30Low>-.08f&&swim30High<.08f,"swim30 treading: the water at the shoulders",Swim30Numbers());
            castHeld.Add(Key.W);
            yield return Swim30Scene("crawl",60);
            float slip=swim30Slip/Mathf.Max(1,swim30Slips);
            Swim21Line(swim30Slips>10&&slip<.3f,"swim30 crawl: the hands hold the water",Swim30Numbers());
            Swim21Line(swim30Low>-.14f&&swim30High<.12f,"swim30 crawl: the back at the water",Swim30Numbers());
            Swim21Line(swim30Breaths>0&&swim30Mouth>0,"swim30 the mouth is out at a breath",Swim30Numbers());
            castHeld.Add(Key.LeftShift);swim21Wind=60;
            yield return Swim30Scene("fast",30);
            slip=swim30Slip/Mathf.Max(1,swim30Slips);
            Swim21Line(swim30Slips>6&&slip<.3f,"swim30 sprint: the hands hold the water",Swim30Numbers());
            castHeld.Remove(Key.LeftShift);

            // ---- the changes between the states, from the side: a stop, a start, a turn, a dive and up
            yield return Swim21Frames(30);
            castHeld.Clear();Swim30Clear();
            yield return Swim30Sheet("stop",0,Swim30Me,()=>walker.forward);
            Debug.Log("PROBE INFO swim30 stop: "+Swim30Numbers());Swim30Smooth("stop");
            castHeld.Add(Key.W);Swim30Clear();
            yield return Swim30Sheet("start",0,Swim30Me,()=>walker.forward);
            Debug.Log("PROBE INFO swim30 start: "+Swim30Numbers());Swim30Smooth("start");
            float turnTo=heading+Mathf.PI*.6f;heading=yaw=turnTo;Swim30Clear();
            var fixedAhead=walker.forward;
            yield return Swim30Sheet("turn",2,Swim30Me,()=>fixedAhead);
            Debug.Log("PROBE INFO swim30 turn: "+Swim30Numbers());
            castHeld.Add(Key.E);Swim30Clear();
            yield return Swim30Sheet("divedown",0,Swim30Diver,()=>walker.forward);
            yield return Swim30Scene("dive",15,Swim30Diver);
            castHeld.Remove(Key.E);
            castTaps.Add(Key.Space);yield return null;castTaps.Clear();
            Swim30Clear();
            yield return Swim30Sheet("surface",0,Swim30Diver,()=>walker.forward);
            Debug.Log("PROBE INFO swim30 surface: "+Swim30Numbers());Swim30Smooth("surface");
            castHeld.Clear();yield return Swim21Frames(45);

            // ---- walking out on a flat shore
            Vector2 near=dry;
            for(float s=1;s<40;s+=.5f){near=dry+way*s;if(Swim21Depth(near)>=Swim21Float+.15f)break;}
            yield return Swim21Visit(near);
            yield return Swim21Put(near,Heading(-way));
            yield return Swim21Frames(30);
            castHeld.Add(Key.W);
            for(int i=0;i<900&&!(m10State==M10.Swim&&Swim21Depth(player+Direction(heading)*.9f)<Swim21Stand);i++)yield return null;
            Swim30Clear();
            var shoreAhead=walker.forward;
            yield return Swim30Sheet("walkout",0,Swim30Me,()=>shoreAhead);
            Debug.Log("PROBE INFO swim30 walkout: "+Swim30Numbers()+" ended "+m10State);Swim30Smooth("walkout");
            castHeld.Clear();

            // ---- climbing out onto a ledge
            yield return Swim21Visit(lake);
            town.Swim21Surface(lake,out float level);
            bool found=false;Vector2 from=default,face=default;
            for(int k=0;k<64&&!found;k++){
                var dir=Direction(k*Mathf.PI/32);
                for(float s=1;s<90&&!found;s+=.3f){
                    var p=lake+dir*s;
                    if(Swim21Depth(p)<Swim21Float)continue;
                    Move10Gather(p,5);
                    player=p;swim21Surf=level;m10Y=level-Swim21Body;
                    if(Swim21Climb(dir,out var f,out _,out _,out _)){found=true;from=p;face=f;}
                }
            }
            if(found){
                yield return Swim21Put(from,Heading(face));
                castHeld.Add(Key.W);yield return Swim21Frames(45);
                Swim30Clear();
                var climbAhead=walker.forward;var spot=Swim30Me();
                castTaps.Add(Key.Space);
                yield return Swim30Sheet("climbout",0,()=>spot+Vector3.up*.5f,()=>climbAhead,()=>castTaps.Clear());
                Debug.Log("PROBE INFO swim30 climbout: "+Swim30Numbers()+" ended "+m10State);
                castHeld.Clear();
            }else Debug.Log("PROBE INFO swim30 no ledge found by deep water, climbing out not pictured");

            // ---- a friend in the water, through the path co-op draws them with: another character,
            // treading for a second and then coming along at a crawl. Nothing but their position is used.
            yield return Swim21Visit(lake);
            yield return Swim21Put(lake+new Vector2(0,30),0);
            town.Swim21Surface(lake,out level);
            var friend=new Coop16Guest{person=traveler==1?2:1,map=lake,flags=F16Walking};
            friend.pose.pose=14;            // what a swimmer's own game reports
            float stature=1;Vector2 moving=lake;
            Vector3 World(Vector2 p)=>new Vector3(p.x,level-1.35f*stature,-p.y);
            void Draw(float speed){
                moving+=new Vector2(speed/30f,0);friend.map=moving;friend.at=World(moving);
                Coop16Body(friend,true,false,false,Quaternion.Euler(0,90,0),true,1/30f);
                if(friend.rig!=null)stature=friend.rig.stature;
            }
            Func<Vector3> there=()=>new Vector3(moving.x,level,-moving.y);
            for(int i=0;i<30;i++){Draw(0);yield return null;}
            for(int view=0;view<2;view++)yield return Swim30Sheet("friend-tread",view,there,()=>Vector3.right,()=>Draw(0));
            float treading=(friend.rig.left.upper.position.y+friend.rig.right.upper.position.y)*.5f-level;
            Swim21Line(friend.swim30!=null&&friend.swim30.swimming&&Mathf.Abs(treading)<.1f,"swim30 a still friend treads water",Swim21N($"shoulders {treading:F2} m"));
            for(int i=0;i<60;i++){Draw(1.3f);yield return null;}
            for(int view=0;view<3;view++)yield return Swim30Sheet("friend-crawl",view,there,()=>Vector3.right,()=>Draw(1.3f));
            Swim21Line(friend.swim30.pose.prone>.99f,"swim30 a moving friend crawls",Swim21N($"{friend.swim30.speed:F2} m/s"));
            // Both side by side in one picture, to compare where the water stands on each.
            yield return Swim21Put(lake,0);
            yield return Swim21Frames(30);
            moving=player+new Vector2(1.1f,0);friend.swim30=null;
            for(int i=0;i<30;i++){Draw(0);yield return null;}
            yield return Swim30Sheet("both",1,()=>Swim30Me()+Vector3.right*.55f,()=>walker.forward,()=>Draw(0));
            Destroy(friend.rig.body.gameObject);
            Swim30Done(old);
        }
        void Swim30Done(float old){
            castHeld.Clear();castTaps.Clear();ReleaseCamera();Time.captureDeltaTime=old;
            Debug.Log("AMHERST swim30 probe done, fails "+swim21ProbeFails);
            Application.Quit(swim21ProbeFails>0?2:0);
        }
    }
}
#endif
