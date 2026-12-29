using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using static Amherst.WorldData;

// The three rally cars, bodies 13 to 15 (Rally21.cs). Their models and colours are a second car file,
// StreamingAssets/Rally21/rally.bytes, in the layout of Cars18/fleet.bytes with its own palette and no texture sheet
// (made by _builds/rally/pack.sh). Without that file, or with -norally21, there are 13 bodies as before.
// Also here: the cars waiting in a small yard near each stage start, and the car on loan.
namespace Amherst
{
    public static partial class Cars18
    {
        internal static int Loaded=Town;                 // bodies that have a model: 13, or 16 with the rally file
        internal static Cars18Head Rally21Head;
        // A body without a model is shown as the town car that stands in for it.
        internal static int Have21(int body)=>body<Loaded?body:Rally21.Cars[Mathf.Clamp(body-Town,0,Rally21.Cars.Length-1)].stand;
        static string Path21=>Path.Combine(Application.streamingAssetsPath,"Rally21/rally.bytes");

        // Leaves the reader at the first mesh.
        internal static BinaryReader Open21(out Cars18Head found){
            var input=new BinaryReader(new MemoryStream(File.ReadAllBytes(Path21)));
            if(input.ReadUInt32()!=0x47383143)throw new InvalidDataException("Unknown rally car file");
            found=JsonUtility.FromJson<Cars18Head>(Encoding.UTF8.GetString(input.ReadBytes(input.ReadInt32())));
            return input;
        }
        // The town's head was read: the rally bodies go behind its own.
        static void Merge21(){
            Loaded=Town;Rally21Head=null;
            if(!Rally21.On||!File.Exists(Path21))return;
            try{
                using var input=Open21(out var more);
                if(more.bodies==null||more.bodies.Length!=Count-Town||more.own==null)throw new InvalidDataException("The rally car file does not hold "+(Count-Town)+" cars");
                foreach(var livery in more.own){
                    if(livery.body<0||livery.body>=Count-Town)throw new InvalidDataException("Rally livery");
                    livery.body+=Town;
                }
                var all=new Cars18Body[Count];
                head.bodies.CopyTo(all,0);more.bodies.CopyTo(all,Town);
                head.bodies=all;Rally21Head=more;Loaded=Count;
            }catch(Exception e){Debug.LogWarning("AMHERST rally cars left out: "+e.Message);}
        }
        // A mesh of the rally file would not read: as without the file.
        internal static void Drop21(){
            if(Loaded==Town)return;
            Array.Resize(ref head.bodies,Town);
            Loaded=Town;Rally21Head=null;heads=tails=null;
        }
    }

    public sealed partial class Neighborhood
    {
        sealed partial class StreetFleet
        {
            readonly int[] own18n=new int[Shapes];           // liveries of a body that has more than one
            // The finishes of the rally cars, behind all others: their own palette, surface and lamp tables.
            Action<int> tint124;
            int GarageFinish124(int body,int shade){
                if(!Rally21.Is(body)||tint124==null)return garageStart78+shade;
                int j=liveries-Homecoming.PaintCount78+shade;
                if(!colors[j])tint124(j);
                return j;
            }
            void Paint21(Material template,int first){
                var head=Cars18.Rally21Head;
                if(head==null)return;
                int entries=head.cells;
                Color32 Cell(int[] from,int i)=>new Color32((byte)from[i*3],(byte)from[i*3+1],(byte)from[i*3+2],255);
                var cells=new Color32[entries];var mask=new Color32[entries];
                var lights=new Color32[entries];var brakes=new Color32[entries];
                for(int i=0;i<entries;i++){
                    cells[i]=Cell(head.color,i);
                    mask[i]=new Color32((byte)head.surface[i*3],(byte)head.surface[i*3+1],0,(byte)head.surface[i*3+2]);
                }
                lights[entries-3]=new Color32(6,0,0,255);brakes[entries-3]=new Color32(255,3,1,255);
                lights[entries-2]=brakes[entries-2]=new Color32(168,160,146,255);
                lights[entries-1]=new Color32(19,0,0,255);brakes[entries-1]=new Color32(60,1,0,255);
                Texture2D finish=Table(mask,true),lit=Table(lights,true),braked=Table(brakes,true);
                for(int n=0;n<head.own.Length;n++){
                    var livery=head.own[n];int j=first+n;
                    if(own18n[livery.body]++==0)own18[livery.body]=j;
                    Cars18.Coat(cells,Cell(livery.paint,0),Cell(livery.second,0));
                    Make124(j);
                }
                // Rally trim uses another palette. Only upload colors a player sees.
                tint124=j=>{
                    Cars18.Coat(cells,Homecoming.GarageColor78(j-first-head.own.Length),null);
                    Make124(j);
                };
                void Make124(int j){
                    var palette=Table(cells,false);
                    for(int k=0;k<3;k++){
                        var paint=colors[k*liveries+j]=Keep(new Material(template){enableInstancing=true});
                        paint.SetTexture("_BaseMap",palette);
                        paint.SetTexture("_MetallicGlossMap",finish);paint.SetTexture("_OcclusionMap",finish);
                        paint.SetTexture("_EmissionMap",k==2?braked:lit);
                        LitGlow.Set(paint,k==0?Color.black:Color.white*6200);
                    }
                }
            }
            // The meshes of bodies 13 to 15, or empty places for them.
            void Load21(){
                if(Cars18.Rally21Head!=null)try{
                    using var input=Cars18.Open21(out _);
                    for(int i=Cars18.Town;i<Shapes;i++){
                        var car=Cars18.Body(i);
                        sizes[i]=new Size{width=car.width,length=car.length,radius=car.radius,track=car.track,front=-car.front,back=-car.back};
                        for(int k=0;k<Levels;k++){
                            var label="Amherst "+car.name+" / "+k;
                            // The wheels are coloured by the car's own palette, not by the town's.
                            var alloy=colors[own18[i]];
                            var made=parts[i*Levels+k]=new Parts{shell=Keep(Cars18.Import(input,label,k==0,k==0?car:null)),alloy=alloy,
                              windows=Keep(Cars18.Import(input,label+" glazing",k==0)),tire=Keep(Cars18.Import(input,label+" wheel",false))};
                            parts[Shapes*Levels+i*Levels+k]=new Parts{shell=made.shell,windows=made.windows,tire=made.tire,alloy=alloy};
                        }
                    }
                    if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Rally fleet length");
                }catch(Exception e){Debug.LogWarning("AMHERST rally cars left out: "+e.Message);Cars18.Drop21();}
                for(int i=Cars18.Loaded;i<Shapes;i++){
                    sizes[i]=sizes[Cars18.Have21(i)];
                    for(int k=0;k<Levels;k++){parts[i*Levels+k]=new Parts();parts[Shapes*Levels+i*Levels+k]=new Parts();}
                }
            }
            // The finish of a car, for whoever draws one by itself (a ghost).
            public Material Coat21(int body,int paint,int state)=>colors[Finish18(Cars18.Have21(body),paint)+state*liveries];
        }
        internal Material Rally21Coat(int body,int paint,bool braking)=>fleet.Coat21(body,paint,braking?2:1);
    }

    public sealed partial class Homecoming
    {
        // The yards, one by each stage start in the order of Rally21.Stages: the middle of three bays side by side,
        // the way the cars face (at the stage) and the way the bays are laid out. Found on the map's data: off every
        // road, track and stage, clear of trunks, buildings, poles and water, and nearly flat.
        static readonly (Vector2 at,Vector2 face,Vector2 row)[] yard21={
            (new Vector2(2073.4f,1013.3f),new Vector2(.01f,-1),new Vector2(1,.01f)),          // Farm, 10 m from the start
            (new Vector2(-951.5f,-1175.9f),new Vector2(.18f,-.98f),new Vector2(.98f,.18f)),   // North, 10 m
            (new Vector2(-440.6f,2540.2f),new Vector2(.55f,-.84f),new Vector2(.84f,.55f)),    // South, 54 m: woods and lanes nearer by
            (new Vector2(5649.7f,-1812.9f),new Vector2(-.84f,.55f),new Vector2(-.55f,-.84f)), // Power, 11 m
        };
        const float Bay21=3;
        readonly bool[] placed21=new bool[12];
        float look21;
        Vector2 loanAt21;                  // where the car on loan was last seen
        bool came21,reserved21;            // in co-op the driver keeps the original grant during a loan
        Car20 cameBuild21;
        bool cameBus21;
        int cameShape21,camePaint21;Vector2 wait21;

        // Whether a car can be lent right now.
        internal bool CanLend21=>chassis!=null&&!aboard14&&!Coop16Riding&&!Lake27Mounted&&!Move10Limp&&street13Outcome==0&&street13Stars==0;

        partial void CarsStart21(){
            Rally21.CarsReady=Cars18.Loaded==Cars18.Count;
            Array.Clear(placed21,0,placed21.Length);look21=0;came21=false;
        }
        partial void CarsDispose21(){
            for(int y=0;y<yard21.Length;y++)for(int b=0;b<3;b++)Street13Unlist(Bay21At(y,b));
            Rally21.CarsReady=false;came21=false;
        }
        partial void CarsReset21(){look21=0;}
        partial void CarsTick21(float dt){
            if(lent21>=0)Loan21Watch();
            if((look21-=dt)>0)return;
            look21=.5f;
            if(Rally21.CarsReady)Yards21();
        }

        // Bay 3 is the spare one, for the car they came in.
        internal static Vector2 Bay21At(int y,int bay)=>yard21[y].at+yard21[y].row*((bay-1)*Bay21);
        // One of each in every yard. A car taken from there is replaced once the player is far away.
        void Yards21(){
            for(int y=0;y<yard21.Length&&y<Rally21.Stages.Length;y++)for(int b=0;b<3;b++){
                int n=y*3+b;var at=Bay21At(y,b);
                if((at-player).sqrMagnitude>250*250){placed21[n]=false;continue;}
                if(placed21[n])continue;
                var key=WorldData.Cell(at);
                if(!town.Resident(key))continue;
                if(!parkedCells.TryGetValue(key,out var list)){
                    // Where kerb parking will still look at this cell, its list has to be its own making.
                    if(data.parking17!=null||Downtown(WorldData.Origin(key)+Vector2.one*72))continue;
                    parkedCells[key]=list=new List<ParkedSlot>();
                }
                placed21[n]=true;
                bool taken=false;
                for(int i=0;i<list.Count;i++)if((list[i].map-at).sqrMagnitude<2.5f*2.5f)taken=true;
                if(!taken)list.Add(Slot21(at,Heading(yard21[y].face),Rally21.Pippin+b,0));
            }
        }
        ParkedSlot Slot21(Vector2 at,float facing,int type,int paint)=>new ParkedSlot{map=at,forward=Direction(facing),type=type,paint=paint,roll=0,
            length=Valley.CarLength[type],width=Valley.CarWidth[type],
            pose=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,facing,null),Vector3.one)};

        // ---- the view from inside: the driver's eyes, moving with the body
        Quaternion cabinTurn21=Quaternion.identity;
        void Cabin21(float dt){
            if(!Rally21.CarsReady||!Rally21.Is(Body21)||car==null)return;
            var body=Cars18.Body(street13Type);
            cabinTurn21=Quaternion.Angle(cabinTurn21,car.rotation)>40?car.rotation:Quaternion.Slerp(cabinTurn21,car.rotation,1-Mathf.Exp(-dt*20));
            lens.transform.SetPositionAndRotation(car.TransformPoint(new Vector3(body.seat[0],Mathf.Min(body.seat[1]+.7f,body.roofInside-.16f),body.seat[2]+.14f)),
                cabinTurn21*Quaternion.Euler(3-pitch*20,Angle(heading,yaw)*Mathf.Rad2Deg,0));
        }

        // ---- the car on loan
        int rallyLoanId31;
        bool UsingLoan31=>lent21>=0&&street13Other&&street13Type==Rally21.Shown(lent21);
        bool InLoan21=>UsingLoan31&&!walking;
        // It stays theirs while they stand beside it; walking away, or taking another car, ends the loan.
        void Loan21Watch(){
            if(bailRoll70&&UsingLoan31){loanAt21=parked;return;}
            if(InLoan21){loanAt21=player;return;}
            if(walking&&(player-loanAt21).sqrMagnitude<40*40)return;
            lent21=-1;came21=reserved21=false;cameBuild21=null;
        }
        void Unboard21(){
            board18Asked=false;
            if(!Board18Busy)return;
            board18Time=-1;if(board18Rig!=null)board18Rig.body.localScale=board18Size;
        }
        // Takes a slot of the player's own out of the world.
        void Unpark21(Vector2 at){
            Street13Unlist(at);
            for(int i=street13Left.Count-1;i>=0;i--)if(Coop16CarKey(street13Left[i].map)==Coop16CarKey(at))street13Left.RemoveAt(i);
            Street13Unsolid(at);
        }
        // Beside the start arch of the stage that starts near 'map', where there is room; else the yard's fourth place.
        bool Wait21(Vector2 map,out Vector2 at,out float facing){
            at=default;facing=0;
            int stage=-1;float best=120*120;
            for(int i=0;i<Rally21.Stages.Length;i++){
                var s=Rally21.Stages[i];float d=(s.Point(s.start)-map).sqrMagnitude;
                if(d<best){best=d;stage=i;}
            }
            if(stage<0){at=Circuit23.Bays[6];facing=Circuit23.BayBearing;return Circuit23.At(map)&&Room21(at);}   // the circuit's paddock
            var found=Rally21.Stages[stage];
            for(int k=0;k<4;k++)for(int side=1;side>=-1;side-=2){
                float along=Mathf.Max(3,found.start-4-k*5);
                var p=found.Beside(along,side*((found.Section(along).drive?Mathf.Max(6,found.half):found.half)+3.2f));   // behind the fence
                if(!Room21(p)||stage<yard21.Length&&Yard21Near(stage,p,5,3))continue;
                at=p;facing=found.Bearing(along);return true;
            }
            if(stage>=yard21.Length)return false;
            at=Bay21At(stage,3);facing=Heading(yard21[stage].face);
            return Room21(at);
        }
        internal static bool Yard21Near(int stage,Vector2 p,float near,int bays){
            for(int b=0;b<bays;b++)if((Bay21At(stage,b)-p).sqrMagnitude<near*near)return true;
            return false;
        }
        // Where a loan sets a street car aside: a paddock bay, or beside a stage's start.
        bool Coop29LoanSpot(Vector2 at){
            foreach(var bay in Circuit23.Bays)if((bay-at).sqrMagnitude<1)return true;
            foreach(var s in Rally21.Stages)if((s.Point(s.start)-at).sqrMagnitude<120*120)return true;
            return false;
        }
        bool Room21(Vector2 p){
            if(town.InBuilding(p)||town.Blocked(p,1.3f)||town.Paving(p)==1||(p-player).sqrMagnitude<4*4)return false;
            return solid8==null||solid8.Query(p,1.7f,solid8Found)==0;
        }

        partial void Lend21Cars(int body,Vector2 map,float bearing){
            Unboard21();
            var from=player;
            rallyLoanId31=rallyLoanId31%255+1;
            bool inLoan=InLoan21;
            if(!coop16Client)Wreck31Forget(Wreck31Rally(Coop16Me));
            if(lent21>=0&&!inLoan&&!coop16On){
                Unpark21(loanAt21);Wreck31Forget(Wreck31Park(loanAt21));
            }
            if(!inLoan&&lent21<0){
                came21=false;
                bool room=Wait21(map,out var spot,out float facing);
                if(street13Other&&!walking){
                    came21=true;cameBuild21=upgrades20Taken;cameBus21=bus30Taken;cameShape21=street13Type;camePaint21=street13Paint;
                    // A shared parking return would release the grant, possibly far from this driver.
                    reserved21=coop16On;
                    if(reserved21)Street13BoxRestore();
                    else{
                        wait21=room?spot:player;
                        Street13Leave(wait21,room?facing:heading,room?null:floor);
                    }
                }else{
                    if(!walking){parked=player;parkedHeading=heading;parkFloor=floor;}
                    if(room){parked=spot;parkedHeading=facing;parkFloor=null;}
                    Street13KeepOwn();
                }
            }
            walking=false;                                     // Street13Enter keeps the own car only for one on foot
            Street13Enter(map,bearing,data.spans.Enter(map,Direction(bearing)),Rally21.Shown(body),0);
            upgrades20Taken=null;loanAt21=map;
            Settle21(from);
        }
        // A forced stream also rebuilds the whole horizon at once (some 50 ms): only for a car that has been moved far.
        void Settle21(Vector2 from){
            town.Stream(player,(player-from).sqrMagnitude>150*150);
            street=town.Street(player,floor);
            Crash8Repair();Pose(1);
            Physics.SyncTransforms();
        }
        partial void GiveBack21Cars(Vector2 map,float bearing){
            Unboard21();
            var from=player;
            if(!coop16Client)Wreck31Forget(Wreck31Rally(Coop16Me));
            if(InLoan21){street13Other=false;Street13Show();Street13BoxRestore();}
            else if(walking&&!coop16On){Unpark21(loanAt21);Wreck31Forget(Wreck31Park(loanAt21));}
            if(came21){
                if(!reserved21){
                    if(cameBuild21!=null)wait21=new Vector2(cameBuild21.x,cameBuild21.y);
                    Unpark21(wait21);
                    Wreck31Move(Wreck31Park(wait21),Wreck31Taken(Coop16Me));
                }
                reserved21=false;
                ParkPhysics();walking=false;
                Street13Enter(map,bearing,data.spans.Enter(map,Direction(bearing)),cameShape21,camePaint21);
                upgrades20Taken=cameBuild21;cameBuild21=null;bus30Taken=cameBus21;
                Upgrades20Refit();
                came21=false;
            }else{
                ParkPhysics();
                walking=onFootView=cruise=hood=false;
                player=lastPose=parked=map;heading=parkedHeading=bodyAngle=yaw=bearing;speed=gaze=pitch=steering=0;
                floor=parkFloor=data.spans.Enter(map,Direction(bearing));
            }
            Settle21(from);
        }
    }
}
