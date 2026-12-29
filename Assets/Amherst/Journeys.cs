using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Texture2D CaptureView(){
            if(auditTarget==null)return ScreenCapture.CaptureScreenshotAsTexture();
            var restore=RenderTexture.active;
            var image=new Texture2D(auditTarget.width,auditTarget.height,TextureFormat.RGB24,false);
            try{
                RenderTexture.active=auditTarget;
                image.ReadPixels(new Rect(0,0,auditTarget.width,auditTarget.height),0,0,false);
                return image;
            }catch{Destroy(image);throw;}
            finally{RenderTexture.active=restore;}
        }

        readonly int[] tour={1,2,3,4,5,9,10,11,12,13,14,15,0};
        readonly string[] chapters={"A day at Puffer’s","School days","West on Route 9","Still waters","Home again"};
        readonly int[] ends={1,4,7,12,13};
        static readonly Vector2 Beach=new Vector2(-179,-2921);
        int chapter;
        int Act{get{for(int i=0;i<ends.Length;i++)if(chapter<ends[i])return i;return ends.Length;}}
        bool Near(int id,float meters)=>(Destination(id).position-player).sqrMagnitude<meters*meters;
        bool AtBeach=>Vector2.Distance(player,Beach)<10||town.OnSand(player);
        int SuggestedStop(){
            if(Tour46&&chapter<tour.Length&&!Near(tour[chapter],18))return tour[chapter];
            for(int i=0;i<data.stops.Length;i++)if((visited&(1<<i))==0)return i;
            return Near(0,20)?1:0;
        }
        string Objective(){
            if(chapter==0&&walking&&AtBeach)
                return onFootView?Pad16Hints.Either("{Camera} Third person    /    {Postcard} Photo","{Wheel} + {Look}: View (third person), Postcard"):Pad16Hints.Either("{Camera} Camera view    /    {Postcard} Photo","{Wheel} + {Look}: View, Postcard");
            if(chapter==0&&town.NearShore(player)=="North Beach")
                return walking?"Follow the path to the sand":Pad16Hints.Either("Stop and press {EnterExit} to step out","Stop and press {Board} to step out");
            if(chapter==0&&Near(1,102)){
                if(!walking)return Pad16Hints.Either("Stop and press {EnterExit} to step out","Stop and press {Board} to step out");
                return "Walk north to South Beach";
            }
            return chapter==tour.Length?"All five trips complete":"Visit "+data.stops[tour[chapter]].name;
        }
        void CompleteStep(){
            int before=Act;
            chapter++;
            QuestCue76(chapter<tour.Length?"step":"passed");
            if(chapter<tour.Length){
                Navigate(tour[chapter]);
                Tell((before!=Act?chapters[before]+" complete":"Next stop")+"    /    "+data.stops[target].name,5);
            }else{
                Navigate(-1);Tell("Home again    /    Five trips complete. Stay a while.",7);
            }
            Save();
        }
        void Discover(int id){
            if(id==PinId)return;
            visited|=1<<id;
            if(Tour46&&chapter>0&&chapter<tour.Length&&tour[chapter]==id)CompleteStep();
        }
        void Arrive(){
            if(target<0)return;
            int id=target;Navigate(-1);
            if(id==PinId&&Mathf.Abs(speed)<.1f)FaceFront(pin.name);
            if(id==PinId&&pin.name==HallName&&Mathf.Abs(speed)<.1f)FaceTownHall();
            if(id==PinId&&pin.name==Waterfall&&Mathf.Abs(speed)<.1f)FaceWaterfall();
            if(Calm31)Tell(Tour46&&id==1&&chapter==0?"Puffer’s Pond    /    "+Pad16Hints.Either("{EnterExit}","{Board}")+" to step out, then walk north to the beach":Destination(id).name+"    /    "+Destination(id).area,6);
            Discover(id);
        }
        void Track(){
            TickPondSkips();
            if(!cruise&&target>=0&&Near(target,12)&&(target==PinId||tourOff46||Tour46||chapter>=tour.Length||target!=tour[chapter]))Arrive();
            for(int i=0;i<data.stops.Length;i++){
                if(i==target||!Near(i,12))continue;
                if((visited&(1<<i))==0||(chapter>0&&chapter<tour.Length&&tour[chapter]==i))Discover(i);
            }
            if(cruise||target<0||Time.time<recheck)return;
            Navigate(target);
        }
        string PhotoFolder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Amherst");
        internal bool exposingOdd84;
        readonly List<Renderer> hiddenOdd84=new();
        IEnumerator Postcard(){
            if(cleanFrame)yield break;
            var quest=Events16Host.Live;
            int frame=quest?.FrameOdd84??0;
            cleanFrame=true;
            exposingOdd84=frame!=0;
            try{
                // Hide the whole local rig, including separate face and hair meshes.
                if(exposingOdd84&&walker){
                    walker.GetComponentsInChildren(true,hiddenOdd84);
                    for(int i=hiddenOdd84.Count-1;i>=0;i--){
                        var part=hiddenOdd84[i];
                        if(part.forceRenderingOff)hiddenOdd84.RemoveAt(i);
                        else part.forceRenderingOff=true;
                    }
                }
                yield return new WaitForEndOfFrame();
            }finally{
                foreach(var part in hiddenOdd84)if(part)part.forceRenderingOff=false;
                hiddenOdd84.Clear();
                exposingOdd84=cleanFrame=false;
            }
            if(frame!=0&&(!quest||!quest.ReadyOdd84(this,frame))){MissedOdd84();yield break;}
            string dir=testing?TestFolder:PhotoFolder;
            Texture2D image=null;
            bool taken=false;
            try{
                Directory.CreateDirectory(dir);
                image=CaptureView();
                Ui76("shutter");
                string name=frame==0?DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff"):"Sweaty Tuesdays "+frame;
                File.WriteAllBytes(Path.Combine(dir,name+".png"),image.EncodeToPNG());
                taken=true;
            }catch(Exception e){Ui76("error");Tell("Could not save postcard    /    "+e.Message,6);}
            finally{if(image!=null)Destroy(image);}
            if(!taken)yield break;
            Tell("Postcard saved    /    Pictures → Amherst",4);
            if(frame!=0)quest.ExposureOdd84(this);
            for(int i=0;i<data.stops.Length;i++)if(Near(i,100)||i==1&&AtBeach)photos|=1<<i;
            if(Tour46&&chapter==0&&walking&&AtBeach){Discover(1);CompleteStep();}
            Save();
        }
    }
}
