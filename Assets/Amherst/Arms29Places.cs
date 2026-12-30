using System;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal readonly struct Arms29Site
        {
            public readonly string id,hint;
            public readonly Vector2 point,box;
            public readonly int row,slot,yard;
            public readonly bool night,raft,snap;
            public Arms29Site(string id,float x,float y,int row,int slot,string hint){
                this.id=id;this.hint=hint;this.row=row;this.slot=slot;
                point=new Vector2(x,y);
                raft=id=="G08";night=raft||id=="G06";snap=id=="B01"||id=="B02";
                yard=id=="T16"?1:id=="T17"?0:-1;
                box=raft?new Vector2(-5546,-776):point+Vector2.right*2;
            }
            public int Minutes=>Arms29.BoxMinutes*(row>=Arms29.FirstGun?3:1);
            public bool Open(float hour)=>!night||hour>=21||hour<5;
            public bool Reach(float squared,bool swimming)=>swimming==raft&&squared<=(raft?2.2f*2.2f:1.3f*1.3f);
        }

        // Save order is fixed. The boxes' slots follow the numbered boxes, independently of scene lifetime.
        internal static readonly Arms29Site[] arms29Sites={
            new("T02",2272f,1064f,5,0,"Split wood, stacked neat. The tool cannot be far."),
            new("T03",-606f,-3351f,5,-1,"A fire ring, still smelling of smoke."),
            new("T04",-4810f,-1500f,5,2,"The river leaves firewood. Someone came to cut it."),
            new("T06",848f,-900f,4,-1,"Old ties, one pried apart."),
            new("T07",480f,2960f,4,-1,"A board on the trail has been half pulled up."),
            new("T08",510f,-2820f,4,-1,"The cabinet door was forced once."),
            new("T09",-3990f,2990f,3,-1,"Half a wall up, and nobody at work."),
            new("T10",-1104f,-3932f,3,-1,"Fresh lumber in the grass."),
            new("T11",350f,4360f,3,-1,"Nails on the ground. Look by the planks."),
            new("T13",1045f,-1470f,6,3,"Spikes like these are not driven by hand alone."),
            new("T14",2500f,-1500f,6,4,"Cut stone, long abandoned. Heavy work was done here."),
            new("T15",-4836f,1728f,6,1,"One post still stands proud."),
            new("T16",-1959.3f,-5296.4f,6,5,"The riders break their own gravel."),
            new("T17",-2084.3f,4546.4f,4,-1,"Collectors keep something for stubborn doors."),
            new("T22",-1250f,-4370f,2,-1,"The game ended and somebody forgot the good bat."),
            new("G01",-3080f,1720f,9,6,"The barn door hangs open. Nobody has farmed out of it for years."),
            new("G02",-3192f,-5192f,9,7,"Only one corner of the roof is left, and it kept something dry."),
            new("G03",3200f,-2000f,10,8,"A seat in the trees, facing the clearing."),
            new("G04",-3000f,-7012f,10,9,"Whoever sat up there could see the whole slope."),
            new("G05",-5220f,6080f,8,10,"The wagon broke down here, and nobody came back for the load."),
            new("G06",268f,-3420f,8,11,"A light by the rails that was not there by day."),
            new("G07",-5552f,-3532f,8,12,"Cut branches, arranged to hide a person."),
            new("G08",-5504f,-804f,11,13,"Something floats out there that is not going downstream."),
            new("B01",662,-1000,2,-1,"A bat by the roadside."),
            new("B02",-380,1560,2,-1,"Someone left a bat downtown.")
        };

        internal static readonly Vector2 Arms29Barn=Array.Find(arms29Sites,s=>s.id=="G01").point;
        readonly double[] arms29Until=new double[Arms29.PlaceCount+Arms29.BoxCount];
        readonly byte[] arms29Blows=new byte[Arms29.BoxCount];
        readonly bool[] arms29Leave=new bool[Arms29.PlaceCount];
        readonly Arms29Scene[] arms29Scenes=new Arms29Scene[Arms29.PlaceCount];
        readonly int[] arms29Near=new int[Arms29.PlaceCount];
        int arms29Nearby;
        double arms29Played,arms29NextScan;
        Vector2 arms29LastScan;

        partial void Arms29PlacesPack(bool load,int[] minutes){
            if(load){
                Array.Clear(arms29Blows,0,arms29Blows.Length);
                Array.Clear(arms29Leave,0,arms29Leave.Length);
                arms29NextScan=0;
            }
            for(int i=0;i<arms29Until.Length;i++){
                int max=i<Arms29.PlaceCount?arms29Sites[i].Minutes:Arms29.BoxMinutes;
                bool valid=minutes!=null&&i<minutes.Length;
                if(load){
                    int left=valid?Math.Min(max,Math.Max(0,minutes[i])):0;
                    arms29Until[i]=arms29Played+left*60;
                    if(left>0&&i<Arms29.PlaceCount&&arms29Sites[i].yard>=0)arms29Leave[i]=true;
                }else if(valid)minutes[i]=(int)Math.Ceiling(Math.Max(0,arms29Until[i]-arms29Played)/60);
            }
        }

        bool Arms29Available(int i,float hour){
            ref readonly var s=ref arms29Sites[i];
            return !Arms29Owns(s.row)&&s.Open(hour)&&!arms29Leave[i]&&arms29Played>=arms29Until[i];
        }

        void Arms29Scan(){
            arms29NextScan=arms29Played+.25;
            arms29LastScan=player;arms29Nearby=0;
            for(int i=0;i<arms29Sites.Length;i++){
                ref readonly var s=ref arms29Sites[i];
                if(arms29Leave[i]&&!Factions28Inside(player,s.yard,0))arms29Leave[i]=false;
                var scene=arms29Scenes[i];
                bool active=scene!=null&&scene.live;
                float d=(player-s.point).sqrMagnitude;
                if(s.raft)d=Math.Min(d,(player-s.box).sqrMagnitude);
                if(d>(active?90000:62500)||!town.Resident(WorldData.Cell(s.point))){
                    if(active)scene.Hide();
                    continue;
                }
                if(!active){
                    if(scene==null)arms29Scenes[i]=scene=new Arms29Scene();
#if AMHERST_TESTS
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                    if(!Arms29Build(scene,s))continue;
#if AMHERST_TESTS
                    arms29BuildWorst=Math.Max(arms29BuildWorst,(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency);
#endif
                }
                arms29Near[arms29Nearby++]=i;
            }
        }

        partial void Arms29PlacesTick(float dt){
            arms29Played+=dt;
            if(Weight134Item>=0){
                int reserved=Weight134Item;
                var stage=arms29Scenes[reserved];
                if(stage==null||!Feet13||Move10Limp||rooms19Room!=null||idle133Reach!=Idle133Action.Pickup||
                    idle133ReachTime<=0||!Arms29Available(reserved,Valley.Hour)||
                    (player-stage.at).sqrMagnitude>(arms29Played-Weight134Pickup<.198f?1.3f*1.3f:1.8f*1.8f)){
                    if(idle133Reach==Idle133Action.Pickup)idle133ReachTime=0;
                    Weight134Item=-1;
                }
            }
            if(arms29Played>=arms29NextScan||(player-arms29LastScan).sqrMagnitude>400)Arms29Scan();
            for(int j=0;j<arms29Nearby;j++){
                int i=arms29Near[j];
                ref readonly var s=ref arms29Sites[i];
                var scene=arms29Scenes[i];
                float d=(player-scene.at).sqrMagnitude;
                if(d>144){scene.hinted=false;continue;}
                if(!Arms29Available(i,Valley.Hour)||rooms19Room!=null||Valley.Page!=0)continue;
                if(!scene.hinted){Tell(s.hint,3);scene.hinted=true;}
                if(!Feet13||Move10Limp||aboard14||Coop16Riding||i!=Weight134Item&&!s.Reach(d,Swim21Swimming)||(!s.raft&&Skills16InWater))continue;
                if(!s.raft&&Move10Active){
                    if(Weight134Item<0){
                        if(m10State!=M10.Ground||Weight134Motion.Recovering||idle133ReachTime>0)continue;
                        Weight134Item=i;
                        Weight134Pickup=arms29Played;
                        Idle133Start(Idle133Action.Pickup,Idle133Table(scene,s.row).MultiplyPoint3x4(WeaponGrip81(s.row).right77),.86f);
                    }
                    // Add the item when the hand closes. Walking away during the reach leaves it in place.
                    if(i!=Weight134Item||arms29Played-Weight134Pickup<.86f*.41f)continue;
                    Weight134Item=-1;
                }
                if(!Arms29Give(s.row,Arms29.Rows[s.row].pickup))continue;
                if(s.raft&&arms29Held==s.row)Arms29Draw(0);
                arms29Until[i]=arms29Played+s.Minutes*60;
                arms29Leave[i]=s.yard>=0;
                Tell(Arms29.Rows[s.row].hud,2);
                if(!Valley.Testing)Save();
            }
        }

        partial void Arms29BoxStruck(Vector2 from,Vector2 dir,int row,ref bool hit){
            if(hit||(uint)row>=Arms29.Count||!Arms29CanHold||dir.sqrMagnitude<.0001f)return;
            ref readonly var tool=ref Arms29.Rows[row];
            if(tool.boxBlows==0)return;
            for(int j=0;j<arms29Nearby;j++){
                ref readonly var s=ref arms29Sites[arms29Near[j]];
                if(s.slot<0||arms29Played<arms29Until[Arms29.PlaceCount+s.slot])continue;
                var delta=s.box-from;
                if(delta.sqrMagnitude>tool.range*tool.range||Vector2.Dot(delta,dir)<.65f*delta.magnitude*dir.magnitude)continue;
                hit=true;
                Fx76(row==4?"safe":"wood",data.World(s.box,.5f));
                // Six units per lid so a change of tool keeps the work already done.
                arms29Blows[s.slot]+=(byte)(6/tool.boxBlows);
                if(arms29Blows[s.slot]<6)return;
                arms29Blows[s.slot]=0;
                LifeFx82(row==4?"fx.lockbreak82":"fx.boxbreak82",data.World(s.box,.5f),.34f);
                if(!Arms29Fill(s.row>=Arms29.FirstGun?s.row:0)){
                    Tell((arms29Own>>Arms29.FirstGun)==0?"No gun to load":"All full",2);
                    return;
                }
                arms29Until[Arms29.PlaceCount+s.slot]=arms29Played+60*Arms29.BoxMinutes;
                Tell("Ammunition",2);
                if(!Valley.Testing)Save();
                return;
            }
        }
    }
}
