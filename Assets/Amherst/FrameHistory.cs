using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Each bucket covers 100 ms of the game clock. A previous update's
        // work belongs to the interval ending now. Keep this in memory only.
        struct Slice {
            internal long slot;
            internal int updates,late,peakEvent;
            internal float total,peak,streamAtPeak;
        }
        readonly Slice[] history=new Slice[100];
        long lastSlot=-1;
        bool trackingInterval;
        float precedingStream;
        int precedingEvent;
        void ResetTiming(){
            trackingInterval=false;
            if(lastSlot<0)return;
            System.Array.Clear(history,0,history.Length);
            lastSlot=-1;
        }
        void FrameInterval(double now,float seconds){
            if(!trackingInterval||seconds<=0)return;
            trackingInterval=false;
            long slot=(long)(now*10);
            ref Slice s=ref history[slot%history.Length];
            if(s.slot!=slot)s=new Slice{slot=slot};
            float ms=seconds*1000;
            s.updates++;s.total+=ms;
            if(seconds>1f/30)s.late++;
            if(ms>s.peak){s.peak=ms;s.streamAtPeak=precedingStream;s.peakEvent=precedingEvent;}
            lastSlot=slot;
        }
        bool TimingActive=>page==0&&!typing&&!cleanFrame&&(testing||Application.isFocused);
        void FinishWork(double streamStart,double drawStart){
            if(!TimingActive)return;
            precedingStream=(float)((drawStart-streamStart)*1000);
            precedingEvent=town.StreamEvents;
            trackingInterval=true;
        }
        static string TimingLabel(int code)=>code switch {
            1=>"Retire",2=>"Load",4=>"Detail",8=>"Distance",16=>"Contact",32=>"Horizon",_=>"Drive"
        };
        void TimingPanel(){
            if(Event.current.type!=EventType.Repaint)return;
            float x=W-338,y=23;
            Fill(x,y,312,128,new Color(.018f,.034f,.054f,.92f));
            Fill(x+16,y+37,280,41,new Color(.10f,.16f,.19f,1));
            Fill(x+16,y+57,280,1,new Color(.86f,.84f,.71f,.66f));
            int frames=0,late=0;
            float seconds=0;
            Slice slowest=default;
            for(int i=0;i<history.Length;i++){
                long slot=lastSlot-(history.Length-1-i);
                if(slot<0)continue;
                ref Slice s=ref history[slot%history.Length];
                if(s.slot!=slot||s.updates==0)continue;
                frames+=s.updates;seconds+=s.total*.001f;late+=s.late;
                if(s.peak>slowest.peak)slowest=s;
                float high=Mathf.Min(41,s.peak*.6f);
                Fill(x+16+i*2.8f,y+78-high,2.45f,high,s.late==0?Mint:Gold);
            }
            Text(frames==0?"WARMING UP":$"{frames/seconds:F0} FPS",x+16,y+6,111,25,18,Milk,bold);
            Right($"{Screen.width} × {Screen.height}     /     {town.LiveCount} blocks",x+113,y+7,183,23,14,Muted);
            Text($"10 sec    /    {late} over 33.3 ms",x+16,y+81,184,19,14,late>0?Gold:Muted);
            Right($"Peak {slowest.peak:F1} ms",x+191,y+81,105,19,14,Milk,bold);
            Text($"At peak    {TimingLabel(slowest.peakEvent)}",x+16,y+101,125,20,14,Mint,bold);
            Right($"Stream + roads   {slowest.streamAtPeak:F2} ms",x+132,y+101,164,20,14,Milk);
        }
    }
}
