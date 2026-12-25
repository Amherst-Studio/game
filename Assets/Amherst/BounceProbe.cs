using System;
using System.Collections;
using System.IO;
using UnityEngine;

// -amherstTest -lightProbe (with AMHERST_SHOTS set, so lab.sh shots can run it): numbers from the bounce field
// and the wet-road switch, each with PASS or FAIL, then consecutive frames from a moving camera.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int bounceProbeFailed;
        void BounceProbeSay(bool ok,string what){
            if(!ok)bounceProbeFailed++;
            Debug.Log("AMHERST light "+(ok?"PASS ":"FAIL ")+what);
        }
        static ShotRow BounceProbeRow(string name,float x,float z,float ax,float az,float hour,int weather,string mode,float settle)=>
            new ShotRow{name=name,eye=new Vector2(x,z),aim=new Vector2(ax,az),height=1.7f,fov=62,hour=hour,weather=weather,mode=mode,settle=settle};
        IEnumerator BounceProbeFresh(){
            // Force a new field from what is resident now, and wait for it.
            int had=bounceBuilds;
            bounceCentre=new Vector2(1e9f,0);
            for(int i=0;i<600&&bounceBuilds<had+2;i++){yield return null;if(bounceBuilds==had+1)bounceCentre=new Vector2(1e9f,0);}
            for(int i=0;i<300&&(bounceOccupied||bounceRow>=0);i++)yield return null;
        }
        // Sky seen and thrown light at a map point, lowest layers.
        bool BounceRead(Vector2 p,int layer,out float sky,out float up,out float side){
            var job=bounceJob;sky=up=side=0;
            int x=Mathf.FloorToInt((p.x-job.corner.x)/BounceStep),z=Mathf.FloorToInt((job.corner.y-p.y)/BounceStep);
            if(x<0||z<0||x>=BounceSide||z>=BounceSide)return false;
            int at=(layer*BounceCells+z*BounceSide+x)*4;
            sky=Mathf.HalfToFloat(job.up[at+3]);
            up=(Mathf.HalfToFloat(job.up[at])+Mathf.HalfToFloat(job.up[at+1])+Mathf.HalfToFloat(job.up[at+2]))/3;
            side=(Mathf.HalfToFloat(job.side[at])+Mathf.HalfToFloat(job.side[at+1])+Mathf.HalfToFloat(job.side[at+2]))/3;
            return true;
        }
        void BounceMeans(out float openSky,out float crownSky,out float wallSky,out float openSide,out float wallSide,out float green,out float upMean,out int crowns,out int walls){
            var job=bounceJob;
            double os=0,cs=0,ws=0,oside=0,wside=0,r=0,g=0,up=0;int on=0,cn=0,wn=0,gn=0,un=0;
            for(int z=6;z<BounceSide-6;z++)for(int x=6;x<BounceSide-6;x++){
                int i=z*BounceSide+x;float ground=job.ground[i];
                if(job.solid[i]>ground+1)continue;
                bool near=false,clear=true;
                for(int dz=-4;dz<=4;dz++)for(int dx=-4;dx<=4;dx++)if(job.solid[i+dz*BounceSide+dx]>ground+2){
                    clear=false;if(Mathf.Abs(dx)<=1&&Mathf.Abs(dz)<=1)near=true;
                }
                int at=(BounceCells+i)*4,low=i*4;
                float sky=Mathf.HalfToFloat(job.up[at+3]);
                float side=(Mathf.HalfToFloat(job.side[at])+Mathf.HalfToFloat(job.side[at+1])+Mathf.HalfToFloat(job.side[at+2]))/3;
                float red=Mathf.HalfToFloat(job.up[low]),gr=Mathf.HalfToFloat(job.up[low+1]);
                up+=gr;un++;
                if(job.crown[i]>0&&job.crownHigh[i]>ground+2){cs+=sky;cn++;}
                else if(near){ws+=sky;wside+=side;wn++;}
                else if(clear){os+=sky;oside+=side;on++;
                    Color a=job.albedo[i];if(a.g>a.r*1.2f){r+=red;g+=gr;gn++;}}
            }
            openSky=(float)(os/Math.Max(1,on));crownSky=(float)(cs/Math.Max(1,cn));wallSky=(float)(ws/Math.Max(1,wn));
            openSide=(float)(oside/Math.Max(1,on));wallSide=(float)(wside/Math.Max(1,wn));
            green=gn>0?(float)(g/Math.Max(1e-5,r)):0;upMean=(float)(up/Math.Max(1,un));crowns=cn;walls=wn;
        }
        IEnumerator BounceProbe(){
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            mute=true;
            yield return Settle(20);
            BounceProbeSay(bounceReady,"field created (bounce on)");
            if(!bounceReady)yield break;

            yield return TakeShot(BounceProbeRow("probe-home",670,-1030,662,-1016,12.5f,0,"walk",6));
            yield return BounceProbeFresh();
            BounceMeans(out float os,out float cs,out float ws,out float oside,out float wside,out float green,out float noonUp,out int crowns,out int walls);
            Debug.Log(FormattableString.Invariant($"AMHERST light home: sky open {os:F2} under crowns {cs:F2} ({crowns}) by walls {ws:F2} ({walls}); wall light open {oside:F0} near {wside:F0} nits; lawn green/red {green:F2}; ground bounce {noonUp:F0} nits"));
            BounceProbeSay(green>1.08f,FormattableString.Invariant($"light off the lawn is green: green/red {green:F2} > 1.08"));
            BounceProbeSay(crowns>20&&cs<os-.08f,FormattableString.Invariant($"less sky under trees: {cs:F2} < {os:F2} - 0.08"));
            BounceProbeSay(walls>20&&ws<os-.08f,FormattableString.Invariant($"less sky beside walls: {ws:F2} < {os:F2} - 0.08"));
            BounceProbeSay(wside>oside*3+1,FormattableString.Invariant($"walls throw light: {wside:F0} > 3 x {oside:F0}"));

            // The same points must read the same after the grid follows the player: no jumps.
            var points=new Vector2[400];var sky0=new float[400];var up0=new float[400];
            for(int i=0;i<400;i++){points[i]=new Vector2(641+(i%20)*3,-1059+(i/20)*3);BounceRead(points[i],1,out sky0[i],out up0[i],out _);}
            yield return TakeShot(BounceProbeRow("probe-moved",696,-1052,686,-1040,12.5f,0,"walk",4));
            yield return BounceProbeFresh();
            double skyDiff=0,upDiff=0,upSum=0;float worst=0;
            for(int i=0;i<400;i++){
                BounceRead(points[i],1,out float sky,out float up,out _);
                float d=Mathf.Abs(sky-sky0[i]);skyDiff+=d;worst=Mathf.Max(worst,d);upDiff+=Mathf.Abs(up-up0[i]);upSum+=up0[i];
            }
            BounceProbeSay(skyDiff/400<.03&&upDiff/Math.Max(1,upSum)<.08,FormattableString.Invariant($"field holds still when it recentres 34 m away: sky mean change {skyDiff/400:F3} (worst {worst:F2}), ground light change {100*upDiff/Math.Max(1,upSum):F1} %"));

            yield return TakeShot(BounceProbeRow("probe-night",670,-1030,662,-1016,23,0,"walk",4));
            yield return BounceProbeFresh();
            BounceMeans(out _,out _,out _,out _,out _,out _,out float nightUp,out _,out _);
            File.WriteAllBytes(Path.Combine(TestFolder,"probe-night.png"),BounceProbeImage());
            BounceProbeSay(nightUp<noonUp*.05f,FormattableString.Invariant($"no daylight bounce at night: {nightUp:F1} < 5 % of {noonUp:F0} nits"));

            yield return TakeShot(BounceProbeRow("probe-dry",-367.5f,1601.6f,-399,1585,13,0,"walk",3));
            for(int i=0;i<30;i++)yield return null;
            BounceProbeSay(!scatterWetOn,FormattableString.Invariant($"no reflections pass on a dry road (wet {Valley.Wet:F2})"));
            yield return TakeShot(BounceProbeRow("probe-wet",-367.5f,1601.6f,-399,1585,13,2,"free",10));
            BounceProbeSay(scatterWetOn,FormattableString.Invariant($"reflections pass runs on a wet road (wet {Valley.Wet:F2})"));
            // Consecutive frames from a camera moving 3 m/s, to look for smearing and flicker.
            var row=BounceProbeRow("probe-wet",-367.5f,1601.6f,-399,1585,13,2,"free",1);
            var along=(row.aim-row.eye).normalized;
            for(int f=0;f<90;f++){
                Vector2 eye=row.eye+along*(f*.05f);
                HoldCamera(data.World(eye,1.7f),data.World(eye+along*30,.6f),62);
                yield return null;
                if(f>=86){
                    yield return new WaitForEndOfFrame();
                    File.WriteAllBytes(Path.Combine(TestFolder,"probe-motion-"+(f-86)+".png"),BounceProbeImage());
                }
            }
            double mean=bounceMain/Math.Max(1,bounceTicks);
            BounceProbeSay(mean<.2&&bounceMainWorst<4,FormattableString.Invariant($"CPU main thread: mean {mean:F3} ms, worst {bounceMainWorst:F2} ms; worker mean {bounceWorkSum/Math.Max(1,bounceBuilds):F0} ms, worst {bounceWorkWorst:F0} ms, {bounceBuilds} builds"));
            Debug.Log(FormattableString.Invariant($"AMHERST light probe done, {bounceProbeFailed} failed"));
            ReleaseCamera();
        }
        byte[] BounceProbeImage(){
            var image=CaptureView();
            var bytes=image.EncodeToPNG();
            Destroy(image);
            return bytes;
        }
    }
}
