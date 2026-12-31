using Amherst.Net16;

namespace Amherst
{
    internal enum Talk132Op : byte { Dial,Video,Accept,Decline,Leave,Camera,Cancel }
    internal enum Talk132Result : byte { None,Busy,Declined,Timeout,Left }

    // An invitation is an edge, never membership. Accept is the only way to join two groups.
    internal sealed class Talk132Calls
    {
        internal struct Line {
            internal int group,from,to,serial;
            // Names this very circle of people. Voice recorded for another one is thrown away.
            internal byte circle;
            internal bool camera,video;
            internal double until;
            internal Talk132Result result;
            internal bool Busy=>from!=0||to!=0;
        }
        internal readonly Line[] lines=new Line[Net16Session.MaxPeers];
        int serial;
        byte circles;

        void Cancel(int id,Talk132Result reason){
            ref var line=ref lines[id];
            if(line.from!=0){
                ref var caller=ref lines[line.from-1];
                caller.to=0;caller.result=reason;
                line.from=0;
            }
            if(line.to!=0){
                lines[line.to-1].from=0;
                line.to=0;line.result=reason;
            }
        }

        void Group(int mask){
            bool alone=(mask&(mask-1))==0;
            if(!alone&&++circles==0)circles=1;
            for(int i=0;i<lines.Length;i++){
                if((mask&(1<<i))==0)continue;
                lines[i].group=alone?0:mask;
                lines[i].circle=alone?(byte)0:circles;
                if(alone)lines[i].camera=false;
                // Merging two groups can make a second invitation redundant.
                if(lines[i].to!=0&&(mask&(1<<(lines[i].to-1)))!=0)Cancel(i,Talk132Result.None);
            }
        }

        internal bool Leave(int id){
            ref var line=ref lines[id];
            if(line.group==0&&!line.Busy)return false;
            Cancel(id,Talk132Result.Left);
            Group(line.group&~(1<<id));
            line=default;
            return true;
        }

        internal bool Apply(int id,Talk132Op op,int target,int ticket,double now){
            ref var me=ref lines[id];
            switch(op){
                case Talk132Op.Dial:
                case Talk132Op.Video:
                    if(me.Busy||target==id||(uint)target>=lines.Length||lines[target].Busy||
                        (me.group&(1<<target))!=0){
                        me.result=Talk132Result.Busy;return true;
                    }
                    ref var them=ref lines[target];
                    me.to=target+1;them.from=id+1;
                    them.serial=me.serial=++serial;
                    them.until=me.until=now+25;
                    them.video=me.video=op==Talk132Op.Video;
                    return true;
                case Talk132Op.Accept:
                case Talk132Op.Decline:
                    if(me.from==0||me.serial!=ticket)return false;
                    int caller=me.from-1;
                    if(now>=me.until){Cancel(id,Talk132Result.Timeout);return true;}
                    if(op==Talk132Op.Decline){Cancel(id,Talk132Result.Declined);return true;}
                    Cancel(id,Talk132Result.None);
                    if(me.video)me.camera=lines[caller].camera=true;
                    Group(me.group|lines[caller].group|(1<<id)|(1<<caller));
                    return true;
                case Talk132Op.Camera:
                    if(me.group==0)return false;
                    me.camera=!me.camera;return true;
                case Talk132Op.Cancel:
                    if(me.to==0||me.serial!=ticket)return false;
                    Cancel(id,Talk132Result.None);return true;
                case Talk132Op.Leave:return Leave(id);
                default:return false;
            }
        }

        internal bool Expire(double now){
            bool changed=false;
            for(int i=0;i<lines.Length;i++)
                if(lines[i].from!=0&&now>=lines[i].until){
                    Cancel(i,Talk132Result.Timeout);changed=true;
                }
            return changed;
        }
    }
}
