#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Sample opposite quadrants in the composited image, including the dark edge.
        static int CrossPixels70(Texture2D picture,float radius,bool red){
            int count=0;
            for(int i=0;i<4;i++){
                float angle=(45+i*90)*Mathf.Deg2Rad;
                var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var center=new Vector2(picture.width*.5f-.5f,picture.height*.5f-.5f);
                var normal=red?new Vector2(-axis.y,axis.x):axis;
                bool light=false,dark=false;
                for(float d=-2;d<=2;d+=.25f){
                    var p=center+axis*radius+normal*(d*scale);
                    var c=picture.GetPixel(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y));
                    light|=c.r>.74f&&(!red||c.g<.48f&&c.b<.48f);
                    dark|=c.r<.43f&&c.g<.48f;
                }
                if(light&&dark)count++;
            }
            return count;
        }
        // Recenter between rounds to isolate dispersion from the player's mouse compensation.
        void Gun132Grouping(){
            for(int row=Arms29.FirstGun;row<Arms29.Count;row++){
                ref readonly var gun=ref Arms29.Rows[row];
                if(!gun.automatic132)continue;
                for(int mode=0;mode<4;mode++){
                    bool sight=(mode&2)==0,running=(mode&1)!=0;
                    float move=running?Mathf.Clamp01(M10JogSpeed/4):0;
                    float bloom=0,kick=0,interval=1/gun.rate;
                    int near=0,mid=0,far=0;
                    bool inside=true;
                    for(int round=1;round<=30;round++){
                        float spread=Gun132Spread(in gun,sight,move,0,bloom,kick);
                        var ray=Arms29Cone(Vector3.forward,spread,round*17);
                        var slope=new Vector2(ray.x,ray.y)/ray.z;
                        inside&=slope.magnitude<=Mathf.Tan(spread*Mathf.Deg2Rad)+.00001f;
                        if(Gun132OnTarget(slope,15))near++;
                        if(Gun132OnTarget(slope,30))mid++;
                        if(Gun132OnTarget(slope,50))far++;
                        bloom=Mathf.Min(gun.spreadMax,bloom+gun.spreadMore);
                        kick=1;
                        Gun132Settle(ref bloom,ref kick,interval,interval);
                    }
                    WheelCheck70(inside&&near>=mid&&mid>=far,
                        $"gun132 {gun.hud} {(sight?"aim":"hip")} {(running?"run":"stand")}",
                        $"15 m {near}/30, 30 m {mid}/30, 50 m {far}/30");
                }
            }
        }
        static bool Gun132OnTarget(Vector2 slope,float range)=>
            Mathf.Abs(slope.x)*range<=Arms29.TargetHalfWidth&&Mathf.Abs(slope.y)*range<=Arms29.TargetHeight*.5f;

        IEnumerator CrossProbe70(){
            Gun132Grouping();
            int held=arms29Held;
            bool eyes=onFootView;
            float lastWide=0;
            Arms29Give(9,2);Arms29Draw(9);
            arms29Bloom=arms29Kick=0;
            Guns27Buttons(true,false);
            for(int phase=0;phase<3;phase++){
                onFootView=phase!=0;
                yield return Guns27Wait(.5f);
                // Hold the peak kick for one frame and replay a confirmed lethal headshot.
                if(phase==1){arms29Kick=1;CrossConfirm70(15);}
                yield return new WaitForEndOfFrame();
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                float halfAngle=Arms29.Rows[9].spread+(phase==1?Arms29.Rows[9].kick*.1f:0);
                float radius=shot.height*.5f*Mathf.Tan(halfAngle*Mathf.Deg2Rad)/
                    Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad);
                if(phase==1)lastWide=radius;
                int arcs=CrossPixels70(shot,radius,false),marks=CrossPixels70(shot,16*scale,true);
                string name=phase==0?"cross70-shoulder":phase==1?"cross70-head":"cross70-eyes";
                int stale=phase==2?CrossPixels70(shot,lastWide,false):0;
                WheelCheck70(guns27Aiming&&arcs>=3&&stale<3&&(phase==1?marks>=3:marks<2),name,
                    $"radius={radius:F1}px arcs={arcs}/4 stale={stale}/4 red={marks}/4 phase={phase}");
                if(guns27Shots_!=null)File.WriteAllBytes(Path.Combine(guns27Shots_,name+".png"),shot.EncodeToPNG());
                Destroy(shot);
            }
            Guns27Buttons(false,false);
            onFootView=eyes;Arms29Draw(held);
            yield return null;
        }
    }
}
#endif
