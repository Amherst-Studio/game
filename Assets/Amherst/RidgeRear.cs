using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Two uninterrupted W traversals, one from each toe. The fixture
        // starts outside the stairs. Only the walking motor advances the body.
        IEnumerator RidgeRear(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&castHeld.Count==0,"Ridge climb isolation");
            const float angle=1.3042073f;
            var o=new Vector2(485.9f,-1345.3f);
            var u=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var v=new Vector2(-u.y,u.x);
            Vector2 At(float x)=>o+x*u-11.087f*v;
            var end=new WaitForEndOfFrame();
            float saved=Time.captureDeltaTime,peak=0,minArm=10;
            int shots=0,frames=0;
            using var csv=new StreamWriter(Path.Combine(TestFolder,"ridge-rear.csv"));
            csv.WriteLine("start,frame,u,v,height,change,step,eyeHeight,arm,head,heel");
            try{
                Time.captureFramerate=30;
                mute=true;clearDay=true;ChangeWeather(0);Navigate(-1);
                foreach(int dir in new[]{1,-1}){
                    int id=dir==1?7764:7761;
                    Place(At(dir==1?.89f:13.16f),WorldData.Heading(u*dir));
                    parked=data.stops[4].position;walking=true;Pose(1);
                    yield return Settle(30);yield return end;
                    var previous=player;
                    float prior=walker.position.y;
                    int mask=0;
                    for(int i=0;i<=226;i++){
                        if(i>0){castHeld.Add(Key.W);yield return end;}
                        float x=Vector2.Dot(player-o,u),z=Vector2.Dot(player-o,v);
                        var eye=lens.transform.position;
                        var cam=new Vector2(eye.x,-eye.z);
                        float step=Vector2.Distance(previous,player),arm=Vector2.Distance(player,cam);
                        float y=walker.position.y-.009f,dy=walker.position.y-prior;
                        float head=lens.WorldToViewportPoint(walker.position+1.89f*Vector3.up).y;
                        float heel=lens.WorldToViewportPoint(walker.position).y;
                        csv.WriteLine(System.FormattableString.Invariant($"{id},{i},{x:F5},{z:F5},{y:F5},{dy:F5},{step:F5},{eye.y:F5},{arm:F4},{head:F4},{heel:F4}"));
                        Require(walking&&!onFootView&&!inspecting&&floor==null&&walker.gameObject.activeInHierarchy&&
                            !town.Blocked(player,.24f)&&!town.InBuilding(cam)&&!InParkedCar(player)&&
                            Mathf.Abs(y-data.Height(player)-town.WalkLift(player))<.002f&&Mathf.Abs(z+11.087f)<.015f&&
                            Mathf.Abs(step-(i==0?0:FootSpeed(false)/30))<.00035f&&Mathf.Abs(dy)<.086f&&
                            head<.995f&&heel>.003f&&arm>.95f,
                            $"Ridge traverse {id} frame={i} u={x:F4} v={z:F4} step={step:F4} change={dy:F4} arm={arm:F3} head={head:F3} heel={heel:F3}");
                        void Tread(float at,float level,int index){
                            if(Mathf.Abs(x-at)>.030f)return;
                            Require(Mathf.Abs(y+16.74f-level)<.002f,"Ridge tread "+index);
                            mask|=1<<index;
                        }
                        for(int j=0;j<11;j++)Tread(1.6486543f+(j+.5f)*.2030017f,.83f-(11-j)*.1762945f,j);
                        for(int j=0;j<12;j++)Tread(12.3983562f-(j+.5f)*.2350977f,.70f-(12-j)*.1780921f,j+11);
                        Tread(6.54f,.83f,23);Tread(8.81f,.70f,24);
                        minArm=Mathf.Min(minArm,arm);peak=Mathf.Max(peak,Mathf.Abs(dy));frames++;
                        if(i==0||i==34||i==60||i==98||i==138||i==170||i==195||i==225){
                            var capture=CaptureView();
                            File.WriteAllBytes(Path.Combine(TestFolder,$"ridge-{id}-{i:D3}.png"),capture.EncodeToPNG());
                            Destroy(capture);shots++;
                        }
                        previous=player;prior=walker.position.y;
                    }
                    castHeld.Clear();
                    Require(mask==(1<<25)-1&&town.WalkLift(player)<.005f,"Ridge rear coverage "+mask);
                }
                csv.Flush();
                Require(shots==16&&frames==454,"Ridge rear views");
                Debug.Log($"AMHERST Ridge climb passed shots={shots} samples={frames} treads=46 peak={peak:F5} minArm={minArm:F3}");
            }finally{castHeld.Clear();Time.captureDeltaTime=saved;}
        }
    }
}
