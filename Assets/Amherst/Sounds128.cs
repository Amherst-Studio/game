using UnityEngine;

namespace Amherst
{
    public sealed partial class Voice76
    {
        readonly System.Collections.Generic.HashSet<string> sounds128Requested=new(32);
        internal static bool Sounds128Line(Line76 line)=>line.voice is >=1280 and <=1282;
        internal static bool Sounds128Ready(string key){
            if(!live76||!groups76.TryGetValue(key,out var takes)||takes.Count!=3)return false;
            if(live76.sounds128Requested.Add(key)){
                foreach(var line in takes){live76.waiting76.Enqueue(line);Lines76++;}
            }
            return takes[0].clip&&takes[1].clip&&takes[2].clip;
        }
    }

    public sealed partial class Radio15
    {
        internal static bool Sounds128On=>radio15Live&&radio15Live.radio15Gain>.02f;
    }

    public sealed partial class Events16Host
    {
        // The scene snapshot already sends the phase, mark and actors to guests.
        internal int Sounds128Kind=>events16Kind;
        internal int Sounds128Phase=>events16Phase;
        internal Vector2 Sounds128Actor=>events16Folk[0].at;
        internal Vector2 Sounds128Origin=>events16At;
        internal bool Sounds128March=>events16Folk[0].on&&!events16Folk[0].down&&events16Folk[0].act84==0;
    }

    public sealed partial class Homecoming
    {
        static readonly Vector2[] sounds128Trail={new(-1131.9f,2653.4f),new(-2948.1f,4070.9f),new(828,3564)};
        static readonly Vector2[] sounds128Campus={new(-1067.6f,113),new(-594.07f,71.84f),new(-245.1f,2126.1f),new(-1105,26)};
        static readonly Vector2[] sounds128Main={new(-361.99f,1593.16f),new(-401.32f,1532.1f),new(-402.33f,1500.03f)};
        int sounds128Kind=-1,sounds128Phase=-1;
        Vector2 sounds128Boot,sounds128Mark;
        float sounds128Stride,sounds128HoodTime,sounds128LaughTime;

        // Keep the emitter on its side of the wall as the listener rounds a corner.
        void Sounds128Bed(string group,Vector2 map,float height,float gain,float radius,float cutoff=18000){
            if(group.StartsWith("fx.s128_",System.StringComparison.Ordinal)&&!Voice76.Sounds128Ready(group))return;
            var at=data.World(map,height);
            if(Physics.Linecast(Valley.CamPos,at,out var hit,1<<Solid8Layer,QueryTriggerInteraction.Ignore)
                &&(hit.point-at).sqrMagnitude>1){
                gain*=.32f;cutoff=1250;
            }
            if(Radio15.Sounds128On||Score17Talk)gain*=.52f;
            Bed80(group,gain,true,at,radius,2.25f,cutoff);
        }
        void Sounds128Near(Vector2 p,Vector2[] places,string key,float gain,float radius){
            float best=radius*radius;
            int found=-1;
            for(int i=0;i<places.Length;i++){
                float d=(places[i]-p).sqrMagnitude;
                if(d<best){best=d;found=i;}
            }
            if(found>=0)Sounds128Bed(key,places[found],1,gain,radius);
        }
        void Sounds128Doors(Vector2 p,float h){
            var rooms=Rooms19Host.Live;
            if(h>=7&&h<22)for(int i=0;i<Shops15Places.FoodPlaces;i++){
                var shop=Shops15Places.All[i];
                if((shop.door-p).sqrMagnitude<19*19&&!Rooms19Host.LeadsIn(i))
                    Sounds128Bed("fx.s128_threshold",shop.door,1.5f,.17f,19,2450);
            }
            if(!rooms)return;
            for(int i=0;i<rooms.Count;i++){
                var r=rooms.Room(i);
                if(!Food80(r)||!r.Open(h))continue;
                foreach(var at in rooms.Doors(i)){
                    if((at-p).sqrMagnitude>19*19)continue;
                    Sounds128Bed("fx.s128_threshold",at,1.55f,.22f,19,2650);
                }
            }
        }
        // Preserve the first contact while its bank decodes. A late impact would be misleading.
        struct Sounds128Pending {
            internal string key;
            internal Vector3 at;
            internal float gain,pitch,until;
        }
        readonly Sounds128Pending[] sounds128Pending=new Sounds128Pending[8];
        bool Sounds128Wait(string key,Vector3 at,float gain,float pitch){
            for(int i=0;i<sounds128Pending.Length;i++){
                ref var item=ref sounds128Pending[i];
                if(item.key!=null)continue;
                item=new Sounds128Pending{key=key,at=at,gain=gain,pitch=pitch,until=Time.unscaledTime+.65f};
                return true;
            }
            return false;
        }
        void Sounds128Survey(Vector2 p,float h,float dry,float chill){
            for(int i=0;i<sounds128Pending.Length;i++){
                ref var item=ref sounds128Pending[i];
                if(item.key==null)continue;
                if(Time.unscaledTime<item.until){
                    if(!Voice76.Sounds128Ready(item.key))continue;
                    PlayLife82(item.key,item.at,item.gain,item.pitch);
                }
                item=default;
            }
            Sounds128Story();
            Sounds128Damage();
            if(room80)return;
            Sounds128Doors(p,h);
            if(h>=6&&h<10)Sounds128Near(p,sounds128Main,"fx.s128_commute",.145f*dry,84);
            float minute=(h-Mathf.Floor(h))*60;
            if(h>=8&&h<18&&(minute>=50||minute<8)&&Valley.Rain<.65f)
                Sounds128Near(p,sounds128Campus,"fx.s128_change",.19f*dry,64);
            if(h>=6&&h<21)Sounds128Near(p,sounds128Trail,"fx.s128_trail",.14f*dry,62);
            if(h>=6&&h<23)foreach(var lot in ParkingStops){
                if((lot.at-p).sqrMagnitude<52*52)Sounds128Bed("fx.s128_lot",lot.at,1,.15f*dry,52);
            }
            // October evenings cool quickly. Use the same chill and shore as the pond bed.
            if(h>=17&&h<22&&chill<.74f&&Valley.Rain<.65f&&(p-data.stops[1].position).sqrMagnitude<420*420){
                Vector2 q=new(Mathf.Round(p.x/12)*12,Mathf.Round(p.y/12)*12);
                if(Mathf.Abs(data.lakes.Distance(q))<10)
                    Sounds128Bed("fx.s128_frogs",q,.38f,.15f*(1-chill),34);
            }
            if(!DealerOpen78)return;
            foreach(var row in dealers124){
                if(!row.Sport&&(p-row.Desk).sqrMagnitude<11*11)
                    Sounds128Bed("fx.office",row.Desk,1,.105f,11,4800);
            }
        }

        bool Sounds128Group(int index){
            if(Valley.Time<sounds128LaughTime)return false;
            var speaker=folks[index];
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(i==index||f==null||!f.alive||f.near<0||f.hidden>0||f.rag!=null||(f.wear&Child22)!=0)continue;
                if(f.act!=Doing.Talk||(f.map-speaker.map).sqrMagnitude>3*3)continue;
                sounds128LaughTime=Valley.Time+12;
                return true;
            }
            return false;
        }
        void Sounds128Keys(Vector2 at){
            if(data!=null)Sounds128One("fx.s128_keys",at,1,.23f);
        }
        bool Sounds128One(string key,Vector2 map,float height,float gain){
            if((map-Valley.PlayerMap).sqrMagnitude>42*42||Valley.Paused||!On(Valley.Sys.Audio))return false;
            return PlayLife82(key,data.World(map,height),gain*(Radio15.Sounds128On||Score17Talk?.54f:1),1);
        }
        void Sounds128Damage(){
            Wreck31Record nearby=null;
            float range=32*32;
            foreach(var r in wreck31Live){
                if(r.stored||r.missing>.5f||(r.car.at-Valley.CamPos).sqrMagnitude>32*32)continue;
                if((r.damage.deform124Parts&(Deform124Solver.Front|Deform124Solver.Back))!=0){
                    float d=(r.car.at-Valley.CamPos).sqrMagnitude;
                    if(d<range){range=d;nearby=r;}
                }
                if(Valley.Time<sounds128HoodTime)continue;
                var body=r.deform124?.shape;
                if(body==null||!body.flap126||!body.flap126.gameObject.activeInHierarchy)continue;
                float lift=body.flap126.transform.localEulerAngles.x;
                if(body.sprung126<=0&&Mathf.Abs(Mathf.DeltaAngle(0,lift))<15)continue;
                var pos=r.car.at+r.car.turn*body.pin126;
                if(PlayLife82("fx.s128_flutter",pos,.22f,1)){
                    sounds128HoodTime=Valley.Time+1.6f;
                }
            }
            if(nearby!=null&&nearby==sounds128Bent){
                float travel=(nearby.car.at-sounds128Last).sqrMagnitude;
                // A broken lower mount only drags while the car moves along the road.
                if(travel>.12f&&travel<100&&Valley.Time>=sounds128DragTime){
                    bool front=(nearby.damage.deform124Parts&Deform124Solver.Front)!=0;
                    var car=nearby.car;
                    var edge=car.at+car.turn*new Vector3(0,.11f,car.length*(front?.47f:-.47f));
                    float gap=edge.y-data.Height(new Vector2(edge.x,-edge.z));
                    if(gap>-.2f&&gap<.36f&&PlayLife82("fx.s128_bumper",edge,.19f,1))
                        sounds128DragTime=Valley.Time+2.8f;
                }
            }
            sounds128Bent=nearby;
            if(nearby!=null)sounds128Last=nearby.car.at;
        }
        Wreck31Record sounds128Bent;
        Vector3 sounds128Last;
        float sounds128DragTime;

        static string Sounds128Prop(int kind,int phase)=>(kind,phase) switch{
            (Events16Host.Events16Music,1)=>"fx.s128_tip",
            (40,4)=>"fx.s128_bleat",
            (40,7)=>"fx.s128_moo",
            (41,3)=>"fx.s128_clip",
            (42,2 or 7)=>"fx.s128_croak",
            (43,4 or 7 or 10)=>"fx.s128_counter",
            (44,1)=>"fx.s128_punch",
            (45,4)=>"fx.s128_tray",
            (46,3)=>"fx.s128_feed",
            (47,3 or 7 or 8 or 9)=>"fx.s128_dolly",
            (48,5 or 6)=>"fx.s128_link",
            (49,3) or (51,3)=>"fx.s128_ratchet",
            (49,21)=>"fx.s128_halyard",
            (50,3)=>"fx.s128_ice",
            (51,5 or 7 or 9 or 11 or 13 or 15)=>"fx.s128_stamp",
            (52,13)=>"fx.s128_watch",
            _=>null
        };

        void Sounds128Story(){
            var host=Events16Host.Live;
            if(!host||!host.Events16Active){sounds128Kind=-1;return;}
            int kind=host.Sounds128Kind,phase=host.Sounds128Phase;
            var actor=host.Sounds128Actor;
            if(kind!=sounds128Kind){
                // Joining a scene midway must not replay the last action.
                sounds128Kind=kind;sounds128Phase=phase;
                sounds128Boot=actor;sounds128Stride=0;
            }
            if(phase!=sounds128Phase){
                sounds128Phase=phase;
                string key=Sounds128Prop(kind,phase);
                if(key!=null){
                    // An interaction advances the marker to the next task.
                    Vector2 at=kind switch{
                        52=>actor,
                        42 or 46 or 47 or 48 or 49=>host.Sounds128Origin,
                        _=>sounds128Mark
                    };
                    Sounds128One(key,at,kind is 47 or 51?.2f:.93f,.25f);
                }
            }
            sounds128Mark=host.Events16MarkNow;
            if(kind!=52)return;
            float move=(actor-sounds128Boot).magnitude;
            sounds128Boot=actor;
            if(!host.Sounds128March||move>2){sounds128Stride=0;return;}
            sounds128Stride+=move;
            if(sounds128Stride<.79f)return;
            sounds128Stride%=.79f;
            Sounds128One("fx.s128_boots",actor,.09f,.23f);
        }
    }
}
