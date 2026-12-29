using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal bool Wire80(Vector2 p,out Vector2 closest){
            closest=default;float best=12*12;
            if(clearances.TryGetValue(WorldData.Cell(p),out var list))
                foreach(var wire in list)if(wire.wire){
                    var q=wire.a+wire.d*Mathf.Clamp01(Vector2.Dot(p-wire.a,wire.d)*wire.inverse);
                    float d=(p-q).sqrMagnitude;
                    if(d<best){best=d;closest=q;}
                }
            return best<144;
        }
    }

    public sealed partial class Events16Host
    {
        internal bool March80(out Vector2 at){
            at=events16At;return events16LiveOn&&events16Kind==Events20Protest;
        }
    }

    public sealed partial class Homecoming
    {
        static bool RoomHas80(Rooms19Room room,string word)=>room!=null&&
            (room.name==word||room.kind==word||room.title?.IndexOf(word,System.StringComparison.OrdinalIgnoreCase)>=0);
        static bool Home80(Rooms19Room room)=>RoomHas80(room,"home")||RoomHas80(room,"house")||RoomHas80(room,"apartment");
        static bool Food80(Rooms19Room r)=>r.name is "antonios" or "diner" or "franklin"||RoomHas80(r,"cafe");
        static bool Carpet80(Rooms19Room r,Vector2 map){
            var local=r.Local(map);return Rooms19Room.InRing(r.outline,local.x,local.y);
        }
        bool Surface80(Valley.Ground ground,Vector3 at,bool run,float gain){
            Vector2 map=new(at.x,-at.z);
            if(rooms19Room!=null&&Home80(rooms19Room.room)&&Carpet80(rooms19Room.room,map)){
                Fx76(run?"run_carpet":"walk_carpet",at,gain);return true;
            }
            if(Neighborhood.AtFootbridge(map)&&!run&&Valley.Time>=bridge80){
                Fx76("plank",at,gain*.45f);bridge80=Valley.Time+2;
            }
            if(ground!=Valley.Ground.Asphalt&&ground!=Valley.Ground.Concrete||Valley.Wet<.45f||rooms19Room!=null)return false;
            Fx76(run?(ground==Valley.Ground.Asphalt?"parkwet":"wetjog"):ground==Valley.Ground.Asphalt?"wetshoe":"wetheel",at,gain*(run?1:.74f));return true;
        }
        void Smoke80(Vector3 fire,bool flames){
            if(!walking||Valley.Headless||Valley.Time<smoke80)return;
            if(!walker)return;
            float gap=(walker.position+Vector3.up-fire).sqrMagnitude;
            if(gap>10)return;
            PlayerBody76(flames&&gap<1.2f?"burning":"cough",walker.position+Vector3.up*1.5f);
            smoke80=Valley.Time+7;
        }
        void Interior80(bool dealer){
            var r=rooms19Room?.room;
            string bed=dealer?"fx.showroom":r.name==Store30.Room?"fx.sport":Home80(r)?"fx.living":
                Food80(r)?"fx.diner":RoomHas80(r,"garage")?"fx.shopbay":RoomHas80(r,"bank")?"fx.lobby":RoomHas80(r,"office")?"fx.office":
                RoomHas80(r,"library")||r.name=="lookout"?"fx.library":
                r.lift?"fx.stairs":"fx.shopfloor";
            Bed80(bed,.24f,false);
            Bed80(bed=="fx.living"?"fx.clock":bed=="fx.shopfloor"?"fx.fluor":"fx.vent",.105f,false);
            if(dealer){Bed80("fx.fan",.12f,false,new Vector3(Desk78.x,town.Floor78+1,-Desk78.y),8);return;}
            if(r.actions==null)return;
            float best=225;Vector3 spot=default;string what=null;
            foreach(var a in r.actions){
                if(a.verb!="buy"&&a.service!="car"&&a.service!="looks")continue;
                var q=r.Map(a.x,a.y);
                float gap=(q-player).sqrMagnitude;
                if(gap>=best)continue;
                best=gap;spot=new Vector3(q.x,rooms19Room.floorY+1,-q.y);
                what=a.service=="car"?"fx.shopbay":a.service=="looks"?"fx.fan":Food80(r)?"fx.cooler":r.name=="store"?"fx.soda":"fx.fluor";
            }
            if(what!=null&&what!=bed&&!(bed=="fx.shopfloor"&&what=="fx.fluor"))Bed80(what,.17f,false,spot,15);
        }
        void Objects80(Vector2 p,float rain){
            if(town.Wire80(p,out var wire))Bed80("fx.wire",.08f*(.5f+rain),true,data.World(wire,7),16);
            var span=data.spans.At(p);
            if(span!=null&&!Valley.OnBridge&&span.Height(span.Along(p))>Valley.CamPos.y)
                Bed80("fx.viaduct",.28f);
            if((p-ParkingStops[1].at).sqrMagnitude<22*22){
                Bed80("fx.concrete",.17f);
                if(rain>.05f)Bed80("fx.platform",rain*.16f);
            }
            for(int i=0;i<Homes16Places.All.Length;i++){
                var site=Homes16Places.All[i];
                if((p-site.door).sqrMagnitude>625)continue;
                var door80=data.World(site.door,1.35f);
                if(site.kind==Homes16Places.Home){
                    Bed80("fx.living",.1f,true,door80,10);continue;
                }
                string key=site.trade switch{
                    Homes16Places.Wash=>"fx.baywash",Homes16Places.Bakery=>"fx.bake",
                    Homes16Places.Laundry=>"fx.laundry",Homes16Places.Yard=>"fx.shopbay",_=>null};
                if(key!=null&&Valley.Hour>=7&&Valley.Hour<21)Bed80(key,.19f,true,door80,21);
            }
            if(fountains30!=null){
                float best=1600;Vector3 at=default;
                foreach(var f in fountains30)if(f.left>2){
                    var pos=f.root.transform.position+Vector3.up;
                    float d=(pos-Valley.CamPos).sqrMagnitude;
                    if(d<best){best=d;at=pos;}
                }
                if(best<1600)Bed80("fx.jet",.72f,true,at,40,4);
            }
            float nearest=420*420;Vector3 rotor=default;
            foreach(var h in fleet73)if(h.active73&&!h.wreck73){
                float d=(h.pos73-Valley.CamPos).sqrMagnitude;
                if(d<nearest){nearest=d;rotor=h.pos73;}
            }
            if(nearest<420*420){
                float close=1-Span(Mathf.Sqrt(nearest),65,145);
                Bed80("fx.rotor",close*.85f,true,rotor,420,6);
                Bed80("fx.farrotor",(1-close)*.64f,true,rotor,420,6);
            }
            if(NightRig.Lamps>.12f&&nightRig!=null){
                Vector2Int cell=WorldData.Cell(p);
                float best=24*24;Vector3 point=default;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                    if(nightRig.lamps.TryGetValue(cell+new Vector2Int(i,j),out var list))
                        foreach(var lamp in list){
                            float gap=(lamp.lens-Valley.CamPos).sqrMagnitude;
                            if(gap<best){best=gap;point=lamp.lens;}
                        }
                if(best<24*24)Bed80("fx.lampbuzz",.11f*NightRig.Lamps,true,point,24);
            }
            if(rain>.05f&&folkReady){
                float best=49;Vector3 point=default;
                foreach(var f in folks)if(f.alive&&f.near>=0&&Has(f,StreetKit.Item.Umbrella)){
                    float gap=(f.map-p).sqrMagnitude;
                    if(gap<best){best=gap;point=data.World(f.map,1.98f);}
                }
                if(best<49)Bed80("fx.raincloth",rain*.26f,true,point,7);
            }
            float near=900;int index=-1;
            for(int i=0;i<Shops15Places.All.Length;i++){
                var shop=Shops15Places.All[i];
                float d=(p-shop.door).sqrMagnitude;
                if(d<near){near=d;index=i;}
            }
            if(index<0||room80)return;
            var place=Shops15Places.All[index];
            var door=data.World(place.door,1.5f);
            if(place.kind==Shops15Places.Garage)Bed80("fx.shopbay",.23f,true,door,25);
            else if(place.kind==Shops15Places.Bank)Bed80("fx.fan",.07f,true,door,5);
            else if(place.kind!=Shops15Places.Home){
                Bed80("fx.roofair",.18f,true,door+Vector3.up*5,27);
                if(Valley.Night>.3f)Bed80("fx.neon",.1f,true,door+Vector3.up,9);
            }
        }
        static readonly string[] suburb80={"bins","answer","sweep","chime","sprinkle","mower","kitten","blower","wash","build","tele","pipes"};
        static readonly string[] retail80={"bags","case","board","pram","sweep","cart","stall","vibrate","bins","siren"};
        static readonly string[] forest80={"rustle","rook","creak","pecker","acorn","leaves","chains","flock"};
        static readonly string[] cafe80={"cutlery","cup","cafe","kettle"};
        static readonly string[] shop80={"paper","typing","page","bags"};
        static readonly string[] house80={"pipes","kettle","tele","wash"};
        static readonly string[] garage80={"tools","compress","build"};
        internal static bool Bell80(TownSound.SoundMap.Point clock){
            if(!Game||Game.data==null)return false;
            var at=Game.data.World(new Vector2(clock.X,clock.Y),clock.H);
            bool campus=Valley.Region is Valley.District.Campus or Valley.District.College;
            return Effect76(campus?"bell":"tower",at,.78f,false);
        }
        static string Choose80(string[] keys,int t)=>keys[(t/7)%keys.Length];
        void Passing80(Vector2 p,float hour,bool city,bool campus,bool homes,bool trees,float water,bool pond,float chill){
            int t=Mathf.FloorToInt(hour*60);
            if(minute80==t)return;
            int before=minute80;minute80=t;
            if(before<0||(t+1440-before)%1440>2)return;
            if(townAudio?.Director23?.map.Rail!=null){
                foreach(float departure in TownSound.Director.TrainHours)if(t==Mathf.RoundToInt(departure*60)){
                    float far=TownSound.SoundMap.Nearest(townAudio.Director23.map.Rail,p.x,p.y,out float x,out float y,out _);
                    if(far>=350&&far<1500)Fx76("train",data.World(new Vector2(x,y),5),.8f);
                }
            }
            if(t%7!=0)return;
            if(room80){
                var r=rooms19Room?.room;
                if(r==null){if(DealerOpen78)Fx76(t%2==0?"typing":"paper",new Vector3(Desk78.x,town.Floor78+1,-Desk78.y),.27f);return;}
                string key=Choose80(Home80(r)?house80:Food80(r)?cafe80:RoomHas80(r,"garage")?garage80:shop80,t);
                Fx76(key,new Vector3(r.x,rooms19Room.floorY+1,-r.y),.34f);return;
            }
            if(Events16Host.Live&&Events16Host.Live.March80(out var at)){
                Fx76("march",data.World(at,1.5f),.67f);
            }
            bool day=hour>=7&&hour<20;
            // Shared blocks keep off-screen details fixed as listeners move.
            var offset=WorldData.Direction(t*2.39996f);
            Vector2 q=new Vector2(Mathf.Round(p.x/24)*24,Mathf.Round(p.y/24)*24)+offset*19;
            string sound=null;
            if(lake27Riding)sound="hull";
            else if(t%119==0)sound="plane";
            else if(water>.25f&&pond)sound=t%2==0?"pond":day?"flock":null;
            else if(Valley.Rain>.4f){if(t%5==0)sound=Valley.Rain>.8f?"storm":"rain";}
            else if(hour>=5&&hour<7&&!city)sound="dawn";
            else if(!day){
                if(trees)sound=t%3==0?"owlcall":"creak";
                else if(homes)sound=t%2==0?"answer":"kitten";
                else if(!city&&chill<.7f)sound="crickets";
                else if(city&&t%4==0)sound="siren";
            }
            else if(trees)sound=Choose80(forest80,t);
            else if(homes)sound=Choose80(suburb80,t);
            else if(city||campus)sound=Choose80(retail80,t);
            else sound=t%2==0?"flock":"rook";
            if(sound!=null)Fx76(sound,sound=="hull"?data.World(p,.15f):data.World(q,sound=="plane"||sound=="flock"?14:1.5f),.38f);
            if(!day)return;
            int weekday=RoutineOn22?(RoutineDay22+1)%7:memory22?.weekday??-1;
            if(weekday==6&&hour>=9&&hour<19||Talk16MissionRunning&&missions13.Now?.Id=="gameday")
                Fx76("stands",data.World(new Vector2(-1632,1405),10),.65f);
            if(weekday==6&&hour>=8&&hour<14&&t%3==0)Fx76("market",data.World(new Vector2(-329,1672),1),.48f);
            if(hour>=9&&hour<18&&Valley.Rain<.15f)Fx76(t%2==0?"playground":"swing",data.World(new Vector2(-383,1120),1),.35f);
        }
        int stormSlot80=-1;
        void Storm80(float hour,Vector2 p){
            // Sound travels from the same storm cell on every machine.
            int slot=Mathf.FloorToInt(hour*60/31);
            if(slot==stormSlot80)return;
            Vector2 strike=new Vector2(-410,1590)+WorldData.Direction(slot*2.4f)*(120+slot%5*420);
            var delta=strike-p;
            float distance=delta.magnitude;
            float since=(hour*60-slot*31)*2;
            if(since<distance/343)return;
            stormSlot80=slot;
            if(since-distance/343>.45f||distance>4800)return;
            Vector2 far=p+delta.normalized*12;
            Fx76(distance<650?"thunder":"distant",data.World(far,8),Mathf.Lerp(1.3f,.22f,distance/4800));
        }
        float bridge80,bend80,lastYaw80;
        bool seated80,brake80;
        void Car80(){
            bool car=!walking&&!TriumphRiding&&!Bike29Riding&&!lake27Riding&&!aboard14;
            if(car!=seated80){
                if(car){
                    Fx76("seat",Valley.CarPos,.47f);
                    Fx76("keyring",Valley.CarPos,.27f);
                }
                seated80=car;lastYaw80=Valley.PlayerHeading;
            }
            if(!car){brake80=false;return;}
            float now=Valley.Time,v=Mathf.Abs(Valley.Speed);
            bool hand=I1Held(Cmd.JumpBrake)||handbrakeInput;
            if(hand&&!brake80)Fx76("ratchet",Valley.CarPos,.49f);
            brake80=hand;
            float turn=Mathf.Abs(Mathf.DeltaAngle(lastYaw80*Mathf.Rad2Deg,Valley.PlayerHeading*Mathf.Rad2Deg));
            lastYaw80=Valley.PlayerHeading;
            if(v>7&&now>bend80){
                if(crash8ScrapeWait>0&&canopy>.6f){Fx76("twig",Valley.CarPos,.34f);bend80=now+2;}
                else if(turn*v>68&&cabin80){Fx76("loose",Valley.CarPos,.42f);bend80=now+3;}
                else if(Valley.Wet>.6f&&v>12){Fx76("shower",Valley.CarPos,.21f);bend80=now+4;}
            }
        }
    }
}
