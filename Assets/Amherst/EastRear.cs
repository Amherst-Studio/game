using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Deck 6009. Use the walker's own eyes within the return of the
        // back wall. Leave room to turn away from the glazed doors.
        bool nearDeckDoor;
        bool EastRearEyes(Vector2 p){
            if(p.x<704||p.x>717||p.y< -1014||p.y> -1005)return nearDeckDoor=false;
            var q=Neighborhood.EastLot(p);
            return nearDeckDoor=q.x> -6.67f&&q.x< -1.81f&&q.y< -5.35f&&q.y>(nearDeckDoor?-9.02f:-6.71f);
        }
        static void EastRearAim(Vector2 p,float feet,float range,float pitch,ref Vector3 eye,ref Vector3 aim){
            if(p.x<704||p.x>717||p.y< -1014||p.y> -1005)return;
            var q=Neighborhood.EastLot(p);
            float w=Mathf.SmoothStep(0,1,(q.y+11.21f)/1.1f)*Mathf.SmoothStep(0,1,(-q.y-5.35f)/.91f)*
                Mathf.SmoothStep(0,1,q.x+7.64f)*Mathf.SmoothStep(0,1,-.82f-q.x);
            if(w==0)return;
            float h=Mathf.Max(eye.y,feet+1.97f+pitch);
            eye.y=Mathf.Lerp(eye.y,h,w);
            float center=feet+1.01f;
            aim.y=Mathf.Lerp(aim.y,center+2.34f*(center-h)/Mathf.Max(1.22f,range),w);
        }

        // Drive the same walk motor across the ground, four treads, door
        // landing and back to the lawn. Never read or write a shared save.
        IEnumerator EastRear(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&castHeld.Count==0,"East climb setup");
            const float a=2.967129565f;
            var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var v=new Vector2(-u.y,u.x);
            var o=new Vector2(705.4f,-1016.6f);
            Vector2 At(float x,float z)=>o+x*u+z*v;
            var begin=At(-4.24043f,-10.87f);
            var end=new WaitForEndOfFrame();
            float saved=Time.captureDeltaTime;
            try{
                Time.captureFramerate=30;mute=true;clearDay=true;
                ChangeWeather(0);Navigate(-1);
                Place(begin,WorldData.Heading(v));walking=true;parked=data.stops[4].position;Pose(1);
                yield return Settle(32);yield return end;
                int cuts=0,mask=0,shots=0;
                bool last=false;
                float peak=0;
                var before=player;
                float old=walker.position.y;
                using var csv=new StreamWriter(Path.Combine(TestFolder,"east-rear.csv"));
                csv.WriteLine("frame,key,u,v,floor,stepY,advance,arm,first,eyeY");
                for(int i=0;i<=225;i++){
                    bool turn=i>89&&i<=136;
                    if(i>0){
                        castHeld.Add(turn?Key.E:Key.W);
                        yield return end;castHeld.Clear();
                    }
                    var q=Neighborhood.EastLot(player);
                    var eye=lens.transform.position;
                    var cam=new Vector2(eye.x,-eye.z);
                    bool first=!walker.gameObject.activeInHierarchy;
                    float arm=Vector2.Distance(cam,player),step=Vector2.Distance(before,player);
                    float y=walker.position.y-.009f,dy=y+.009f-old;
                    if(first!=last){cuts++;last=first;}
                    peak=Mathf.Max(peak,Mathf.Abs(dy));
                    string key=i==0?"None":turn?"E":"W";
                    csv.WriteLine(System.FormattableString.Invariant($"{i},{key},{q.x:F5},{q.y:F5},{y:F5},{dy:F5},{step:F5},{arm:F5},{(first?1:0)},{eye.y:F5}"));
                    Require(walking&&!onFootView&&floor==null&&!town.Blocked(player,.24f)&&!town.InBuilding(cam)&&
                        Mathf.Abs(step-((i==0||turn)?0:FootSpeed(false)/30))<.0004f&&Mathf.Abs(dy)<.081f&&
                        Mathf.Abs(y-data.Height(player)-town.WalkLift(player))<.002f&&
                        (first?arm<.001f&&Mathf.Abs(eye.y-y-1.648f)<.017f:arm>2.91f),
                        $"East climb {i} {q:F4} change={dy:F4} step={step:F4} arm={arm:F3} eye={eye.y:F3}");
                    for(int j=0;j<=4;j++){
                        if(Mathf.Abs(q.y-(-8.684487f-.312f*j))>.031f)continue;
                        Require(Mathf.Abs(y+15.02f+.16272797f*j)<.002f,"East tread "+j);
                        mask|=1<<(j+(i>136?5:0));
                    }
                    if(i==89)Require(first&&Mathf.Abs(q.y+6.034f)<.012f&&Mathf.Abs(y+15.02f)<.002f,"East doors");
                    if(i==0||i==20||i==34||i==59||i==78||i==89||i==113||i==136||i==178||i==197||i==217||i==225){
                        var img=CaptureView();
                        File.WriteAllBytes(Path.Combine(TestFolder,$"east-back-{i:D3}.png"),img.EncodeToPNG());
                        Destroy(img);shots++;
                    }
                    old=walker.position.y;before=player;
                }
                Require(mask==1023&&shots==12&&cuts==2&&!last&&Vector2.Distance(begin,player)<.066f,
                    $"East deck coverage mask={mask} views={shots} cuts={cuts} delta={Vector2.Distance(begin,player):F4}");
                Debug.Log($"AMHERST East climb passed 226 samples 12 views 10 level checks peak={peak:F5}");
            }finally{castHeld.Clear();Time.captureDeltaTime=saved;}
        }
    }
}
