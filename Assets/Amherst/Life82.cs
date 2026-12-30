using System.Collections.Generic;
using UnityEngine;
using Kind82 = Amherst.KerbsideKit.Kind;
using Line82 = Amherst.Voice76.Line76;

namespace Amherst
{
    // Loose bodies keep reporting after the standing collider returns to its pool.
    internal sealed class Life82 : MonoBehaviour
    {
        internal int material82;
        internal float size82, next82;
        internal Rigidbody body82;
        bool landed82;

        internal static void Attach82(Rigidbody body,int material,float size,bool fresh=true)
        {
            if(Valley.Headless||material<0)return;
            var contact=body.gameObject.AddComponent<Life82>();
            contact.body82=body;
            contact.material82=material;
            contact.size82=size;
            contact.next82=Time.time+(fresh?.08f:0);
        }

        void OnCollisionEnter(Collision hit)=>Loose82(hit,true);
        void OnCollisionStay(Collision hit)=>Loose82(hit,false);

        void Loose82(Collision hit,bool enter)
        {
            if(Time.time<next82||hit.contactCount==0||body82.isKinematic)return;
            var c=hit.GetContact(0);
            // A box can land on an edge before the solver reports its bottom face.
            if(!landed82)for(int i=1;i<hit.contactCount&&c.normal.y<=.45f;i++){
                var other=hit.GetContact(i);
                if(other.normal.y>c.normal.y)c=other;
            }
            float spin=body82.angularVelocity.magnitude;
            float speed=Mathf.Max(hit.relativeVelocity.magnitude,body82.GetPointVelocity(c.point).magnitude);
            if(speed<.38f&&spin<1.5f)return;
            if(!enter&&speed<.85f&&spin<2)return;
            bool ground=c.normal.y>.45f;
            float normal=Mathf.Abs(Vector3.Dot(hit.relativeVelocity,c.normal));
            bool scrape=!enter||ground&&landed82||normal<speed*.75f;
            bool fall=ground&&!landed82&&(enter||normal>=speed*.75f);
            int action=fall?3:scrape?spin>1.5f?4:2:speed<3?0:1;
#if AMHERST_TESTS
            if(stamp82>=0)return;
            double time=AudioSettings.dspTime;
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            if(Homecoming.Contact82(material82,action,c.point,Mathf.Max(speed,spin*.25f),size82))
            {
                if(ground)landed82=true;
                next82=Time.time+(action>=2?.42f:.08f);
#if AMHERST_TESTS
                if(measure82){
                    stamp82=time;point82=c.point;slot82=Homecoming.Game.lastSlot82;action82=action;
                    ticks82=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                }
#endif
            }
        }
#if AMHERST_TESTS
        bool measure82;
        internal double stamp82=-1;
        internal int action82;
        internal long ticks82;
        internal Vector3 point82;
        internal Homecoming.Slot82 slot82;
        internal void Reset82(){measure82=true;stamp82=-1;landed82=false;next82=0;slot82=null;}
#endif
    }

    public sealed partial class Homecoming
    {
        // Keep independent gains when two instances of one recording overlap.
        internal sealed class Slot82
        {
            internal readonly Line82 line82=new Line82();
            internal AudioSource source82;
            internal AudioLowPassFilter filter82;
            internal float weight82,gain82;
            internal bool wall82;
        }
        readonly Slot82[] slots82=new Slot82[16];
        readonly Dictionary<string,int> nextTake82=new Dictionary<string,int>(320);
        readonly Dictionary<Collider,Solid8Slot> solids82=new Dictionary<Collider,Solid8Slot>(2048);
        int active82;

        void Init82()
        {
            if(Valley.Headless||slots82[0]!=null||coop16ServerOn)return;
            for(int i=0;i<slots82.Length;i++)slots82[i]=new Slot82();
        }

        const int Speaker82=-820000;
        internal static bool LifeFx82(string key,Vector3 at,float gain=.42f,float pitch=1)
            =>Game&&Game.PlayLife82(key,at,gain,pitch);

        bool PlayLife82(string key,Vector3 at,float gain,float pitch,int bodyVoice82=0,bool breaking=false)
        {
            if(slots82[0]==null||mute||Valley.Muted||coop16ServerOn||gain<=0)return false;
            float distance=(at-Valley.CamPos).sqrMagnitude;
            if(distance>45*45)return false;
            nextTake82.TryGetValue(key,out int take);
            bool detail128=key.StartsWith("fx.s128_",System.StringComparison.Ordinal);
            if(detail128&&!Voice76.Sounds128Ready(key))return Sounds128Wait(key,at,gain,pitch);
            int first=detail128?1280:key.EndsWith("82",System.StringComparison.Ordinal)?820:500;
            var sample=bodyVoice82!=0?NextBody76(key,bodyVoice82):Voice76.Pick76(key,first+take);
            if(bodyVoice82!=0&&(sample==null||sample.female!=(bodyVoice82>=404)))return false;
            if(sample==null||!sample.clip)return false;
            // A break can displace a scrape, and its own debris cannot cut it off.
            float weight=breaking?float.PositiveInfinity:gain/(9+distance);
            int best=-1;
            for(int i=0;i<slots82.Length;i++){
                var s=slots82[i];
                if((active82&(1<<i))==0||!Voice76.Playing76(Speaker82-i,s.line82)){best=i;break;}
                if(s.weight82<weight){weight=s.weight82;best=i;}
            }
            if(best<0)return false;
            int speaker=Speaker82-best;
            var slot=slots82[best];
            if((active82&(1<<best))!=0)Voice76.Hush76(speaker);
            slot.source82=null;
            bool wall=distance>4&&Physics.Linecast(Valley.CamPos,at,out var hit,1<<Solid8Layer,QueryTriggerInteraction.Ignore)
                &&(hit.point-at).sqrMagnitude>1;
            var line=slot.line82;
            line.clip=sample.clip;line.group=key;line.voice=sample.voice;line.female=sample.female;
            line.near=sample.near;line.gain=gain*(wall||ClosedCar76?.36f:1);
            if(!Voice76.Play76(line,speaker,detail128?-1:breaking?1:0,at,breaking:breaking))return false;
            if(bodyVoice82!=0)sample.last=Time.unscaledTime;
            else nextTake82[key]=detail128?(take+1)%3:1-take;
            slot.weight82=(breaking?1:0)+gain/(9+distance);slot.gain82=gain;
            slot.wall82=wall;
            // Repeated clips at the same point can belong to different speakers.
            slot.source82=Voice76.Source76(speaker,line,out slot.filter82);
            slot.source82.pitch=pitch;
            if(slot.filter82)slot.filter82.enabled=wall||ClosedCar76;
            active82|=1<<best;
#if AMHERST_TESTS
            // Other events can use the same group between two probe contacts.
            if(testing82&&bodyVoice82==0){
                if(heard82.TryGetValue(key,out var old)&&old==sample.clip)repeats82++;
                heard82[key]=sample.clip;
            }
            lastSlot82=slot;
#endif
            return true;
        }

        static readonly string[,] contacts82={
            {"fx.bintap82","fx.binhit82","fx.recyclerub82","fx.binfall82","fx.binroll82"}, // bin
            {"fx.recycletap82","fx.recyclehit82","fx.recyclerub82","fx.recyclefall82","fx.recycleroll82"}, // recycle
            {"fx.steeltap82","fx.steelhit82","fx.steelrub82","fx.steelfall82","fx.steelroll82"}, // steel
            {"fx.mailtap82","fx.mailhit82","fx.mailrub82","fx.mailfall82","fx.mailroll82"}, // mail
            {"fx.cratetap82","fx.cratehit82","fx.craterub82","fx.cratefall82","fx.crateroll82"}, // crate
            {"fx.posttap82","fx.posthit82","fx.postrub82","fx.postfall82","fx.postfall82"}, // post
            {"fx.newstap82","fx.newshit82","fx.newsrub82","fx.newsfall82","fx.newsroll82"}, // news
            {"fx.tabletap82","fx.tablehit82","fx.tablerub82","fx.tablefall82","fx.tableroll82"}, // table
            {"fx.boardtap82","fx.boardhit82","fx.boardrub82","fx.boardfall82","fx.boardroll82"}, // board
            {"fx.squashtap82","fx.squashhit82","fx.squashrub82","fx.squashfall82","fx.squashroll82"}, // squash
            {"fx.corntap82","fx.cornhit82","fx.cornrub82","fx.cornfall82","fx.cornroll82"}, // corn
            {"fx.hosetap82","fx.hosehit82","fx.hoserub82","fx.hosefall82","fx.hoseroll82"}, // hose
            {"fx.chairtap82","fx.chairhit82","fx.tablerub82","fx.chairfall82","fx.chairroll82"}, // chair
            {"fx.treetap82","fx.treehit82","fx.treerub82","fx.treefall82","fx.treeroll82"}, // tree
            {"fx.lamptap82","fx.lamphit82","fx.lamprub82","fx.lampfall82","fx.lamproll82"}, // lamp
            {"fx.plugtap82","fx.plughit82","fx.plugrub82","fx.plugfall82","fx.plugroll82"}, // plug
            {"fx.signtap82","fx.signhit82","fx.signrub82","fx.signfall82","fx.signroll82"}, // sign
            {"fx.metertap82","fx.meterhit82","fx.meterrub82","fx.meterfall82","fx.meterroll82"}, // meter
            {"fx.benchtap82","fx.benchhit82","fx.benchrub82","fx.beam82","fx.boardroll82"}, // bench
            {"fx.racktap82","fx.rackhit82","fx.rackrub82","fx.steelfall82","fx.steelroll82"}, // rack
            {"fx.pottap82","fx.pothit82","fx.potrub82","fx.cratefall82","fx.crateroll82"}, // pot
            {"fx.cabinettap82","fx.cabinethit82","fx.cabinetrub82","fx.side82","fx.steelroll82"}, // cabinet
            {"fx.lettertap82","fx.letterhit82","fx.letterrub82","fx.panel82","fx.mailroll82"}, // letter
            {"fx.logstap82","fx.logshit82","fx.logsrub82","fx.limb82","fx.crateroll82"}, // logs
            {"fx.railtap82","fx.railhit82","fx.railrub82","fx.steelfall82","fx.drag82"}, // rail
            {"fx.haytap82","fx.hayhit82","fx.hayrub82","fx.hayfall82","fx.hayroll82"}, // hay
        };
        static readonly int[] kerb82={15,3,22,0,1,4,18,2,17,19,5,20,6,6,21,7,8,9,10,11,12,23};
        static int Post82(byte give)=>give switch{Give30Lamp=>14,Give30Hydrant=>15,Give30Sign=>16,Give30Meter=>17,_=>-1};
        static int Material82(Solid8Shape s)=>s.give!=0?Post82(s.give):s.source switch{
            Solid8Source.Prop when (uint)s.element<kerb82.Length&&s.pose.m33!=0=>kerb82[s.element],
            Solid8Source.Mailbox=>3,Solid8Source.Tree=>13,Solid8Source.Rail=>24,Solid8Source.Post=>16,_=>-1};

        internal static bool Contact82(int material,int action,Vector3 at,float speed,float size,bool breaking=false)
        {
            if(material<0||speed<.18f)return false;
            return Game&&Game.PlayLife82(contacts82[material,action],at,Mathf.Clamp(.12f+speed*.045f,.13f,.62f),
                Mathf.Clamp(1.12f-size*.09f,.82f,1.1f),breaking:breaking);
        }

        void Standing82(Collider other,Vector3 point,float speed,bool enter)
        {
            if(!other||!solids82.TryGetValue(other,out var slot)||slot.shape==null||Time.time<slot.next82)return;
            var s=slot.shape;
            if(s.strength>0&&speed>=(s.give!=0?Give30Speed:Mathf.Max(1.2f,s.strength/1490)))return;
            if(Contact82(Material82(s),enter?speed<3?0:1:2,point,speed,s.y1-s.y0))
                slot.next82=Time.time+(enter?.08f:.4f);
        }
        void Broken82(Solid8Shape shape,Vector3 at,float speed)
        {
            int material=Material82(shape);
            Contact82(material,1,at,Mathf.Max(3,speed),shape.y1-shape.y0,true);
        }

        void Held82(int before,int now,Vector3 at)
        {
            int row=now==0?before:now;
            if(row>=Arms29.FirstGun){LifeFx82(now==0?"fx.clothes":"fx.slide",at,now==0?.19f:.3f);return;}
            bool wood=row==2||row==5||row==6;
            string cue=now==0?(wood?"fx.putwood82":"fx.putsteel82"):(wood?"fx.gripwood82":"fx.gripsteel82");
            LifeFx82(cue,at,.19f);
        }

        void PeerHeld82(Coop16Guest guest,int flags,int held,Vector3 at)
        {
            if(!guest.heard||guest.pose.held==held||coop16ServerOn||
                (flags&guest.flags&F16Walking)==0||((flags|guest.flags)&(F16Down|F16Riding|F16Indoors))!=0)return;
            int before=Arms29.OfWire(guest.pose.held),now=Arms29.OfWire(held);
            if(before!=now)Held82(before,now,at+Vector3.up);
        }

        // Layer clothing only on an actual shoe contact, including a mirrored stride.
        void Layer82(string key,Vector3 at,float strength)
        {
            if(strength<=0||key==null)return;
            if(key.StartsWith("run_",System.StringComparison.Ordinal))
                LifeFx82(strength>.8f?"fx.heavy82":"fx.light82",at+Vector3.up,.13f*strength);
        }

        void Skip82(float dt)
        {
            if(stone.phase!=SkipPhase.Flight)return;
            for(int i=0;i<=stone.count;i++){
                float contact=SkipRound.Hit(i);
                if(stone.time>=contact||stone.time+dt<contact)continue;
                var p=throwFrom+stoneDir*(firstTouch+SkipRange(i));
                Ripple82(new Vector3(p.x,PondY,-p.y),i);
            }
        }
        static void Ripple82(Vector3 at,int skip)
        {
            at.y=PondY;
            LifeFx82("fx.water",at,.36f/(1+.18f*skip),1+.035f*skip);
        }

        Vector3 lastHeading82;
        void Stride82(Vector3 at,Valley.Ground ground,float pace)
        {
            if(!walking||Swim21Swimming||Lake27Mounted||m10State!=M10.Ground)return;
            Vector3 heading=Valley.PlayerVel.normalized;
            if(ground==Valley.Ground.Dirt&&Valley.Wet>.55f)
                LifeFx82("fx.mud82",at,.23f);
            else if(ground==Valley.Ground.Dirt&&Vector3.Dot(lastHeading82,heading)<.45f&&lastHeading82.sqrMagnitude>.5f)
                LifeFx82("fx.turn82",at,.24f,.84f);
            else if(ground==Valley.Ground.Forest&&Valley.FootfallCount%4==0)
                LifeFx82(Valley.FootfallCount%20==0?"fx.snap82":"fx.leafkick82",at,.18f,.91f);
            else if(ground==Valley.Ground.Grass&&canopy>.45f&&Valley.FootfallCount%3==0)
                LifeFx82("fx.brush82",at,.14f,1.1f);
            else if(ground==Valley.Ground.Grass)
                LifeFx82("fx.grass82",at,.12f);
            lastHeading82=heading;
            if(pace>.85f&&Valley.FootfallCount%2==0)LifeFx82("fx.pack82",at+Vector3.up,.09f,.93f);
        }

        // One pass per approach. Cargo moves at the rear axle as it crosses the listener.
        partial class Neighbor
        {
            internal bool approaching82;
            internal bool door122,brake122,backing122;
        }
        void Pass82(Neighbor c,Vector3 at)
        {
            if(c.manners22.job==Job22.Bus){
                bool open=c.manners22.door>.72f;
                bool braking=c.braking&&c.speed>1;
                if(braking&&!c.brake122)LifeFx82("fx.brake82",at,.21f);
                if(open!=c.door122){
                    var door=c.lane+c.forward*1.3f+Right22(c.forward)*1.2f;
                    if(open)LifeFx82("fx.kneel82",at,.23f);
                    LifeFx82(open?"fx.busopen82":"fx.busclose82",new Vector3(door.x,at.y+1,-door.y),.31f);
                }
                c.door122=open;c.brake122=braking;
            }
            if(c.backing79&&!c.backing122&&(c.type==Cars18.BoxTruck||c.manners22.job==Job22.Bus))
                LifeFx82("fx.reverse82",at,.24f);
            c.backing122=c.backing79;
            if(!walking||c.speed<3||c.crash8!=0){c.approaching82=false;return;}
            var facing=new Vector3(c.Facing.x,0,-c.Facing.y);
            var delta=Valley.CamPos-at;
            float ahead=Vector3.Dot(delta,facing);
            if(ahead>0){c.approaching82=true;return;}
            if(!c.approaching82)return;
            c.approaching82=false;
            if(delta.sqrMagnitude>16*16)return;
            string key=c.manners22.job==Job22.Tractor?"fx.tractor82":c.manners22.job==Job22.Bus?"fx.bus82":
                c.type switch{Cars18.Pickup or Cars18.Granite124=>"fx.bed82",Cars18.BoxTruck=>"fx.cargo82",Cars18.Van=>"fx.van82",Cars18.Taxi=>"fx.taxi82",_=>null};
            if(key!=null)LifeFx82(key,at-facing*1.35f+Vector3.up,.19f,.83f);
            bool heavy=c.type is Cars18.Wagon or Cars18.Suv or Cars18.Pickup or Cars18.Van or Cars18.BoxTruck or Cars18.Granite124 or Cars18.Juniper124 or Cars18.Orchard124;
            string tires=GroundKind(c.lane,false) switch{
                Valley.Ground.Forest when Valley.Wet<.25f=>heavy?"fx.leaf182":"fx.leaf082",
                Valley.Ground.Dirt=>heavy?"fx.grit182":"fx.grit082",
                _ when Valley.Wet>.4f=>heavy?"fx.wet182":"fx.wet082",
                _=>heavy?"fx.dry182":"fx.dry082"
            };
            LifeFx82(tires,at,.13f);
        }

        sealed partial class Folk
        {
            internal int lastId82;
            internal Doing action82;
            internal float run82;
        }
        bool Breath82(Folk f,Vector3 head)
        {
            if((f.wear&Child22)!=0||f.rag!=null||Guns27Dead(f)||Voice76.Speaking76(100000+f.id))return false;
            int cast=Cast76(f);
            return PlayLife82("body.breath.breathless",head,.26f,1,400+(cast<212?4:0)+(cast&3));
        }
        void Folk82(int index,Folk f,float dt)
        {
            if(f==null)return;
            if(!f.alive||f.near<0||f.rag!=null||(f.wear&Child22)!=0||f.hidden>0||
                (f.map-Valley.PlayerMap).sqrMagnitude>18*18){
                f.lastId82=0;return;
            }
            bool known=f.lastId82==f.id&&f.id!=0;
            var before=f.action82;
            f.action82=f.act;f.lastId82=f.id;
            if(!known){f.run82=0;return;}
            if(f.pace>2.4f)f.run82+=dt;
            bool winded=f.pace<1.6f&&f.run82>6;
            if(f.pace<1.6f)f.run82=0;
            if(!winded&&before==f.act)return;
            if(!Talk16ReadHead(index,f.id,out var head,out _))return;
            if(winded)Breath82(f,head);
            else if(!Guns27Dead(f)&&!Voice76.Speaking76(100000+f.id)){
                // Keep reactions sparse and consistent across clients.
                bool woman=Cast76(f)<212;
                int choice=Valley.HashInt((f.id&65535)*107+(int)before*13+(int)f.act,32);
                string cue=choice switch{
                    <6 when f.pace>2.4f=>woman?"fx.ladygasp82":"fx.mangasp82",
                    1 when before==Doing.Talk&&Sounds128Group(index)=>"fx.s128_laugh",
                    0 when before==Doing.Talk=>woman?"fx.ladylong82":"fx.manlong82",
                    <4 when before==Doing.Talk=>woman?"fx.ladylaugh82":"fx.manlaugh82",
                    4 when before==Doing.Talk=>woman?"fx.ladywarm82":"fx.manwarm82",
                    <3 when before==Doing.Phone||before==Doing.SitPhone=>woman?"fx.ladysigh82":"fx.mansigh82",
                    3 when before==Doing.Phone=>woman?"fx.ladyclick82":"fx.manclick82",
                    6 when f.act==Doing.Phone=>woman?"fx.ladyhm82":"fx.manhm82",
                    7 when f.act==Doing.Sit=>woman?"fx.ladyyawn82":"fx.manyawn82",
                    8 when f.act==Doing.Park=>woman?"fx.ladyhum82":"fx.manhum82",
                    9 when f.act==Doing.Bus=>woman?"fx.ladywhistle82":"fx.manwhistle82",
                    4 when f.act==Doing.Bus=>woman?"fx.ladysneeze82":"fx.mansneeze82",
                    5 when f.act==Doing.Sit=>woman?"fx.ladythroat82":"fx.manthroat82",
                    _=>null
                };
                if(cue!=null)LifeFx82(cue,head,.22f);
            }
            if((before==Doing.Phone||before==Doing.SitPhone)&&f.act!=Doing.Phone&&f.act!=Doing.SitPhone)
                LifeFx82("fx.pocket82",head-Vector3.up*.65f,.19f,1.1f);
            if((f.act==Doing.Phone||f.act==Doing.SitPhone)&&before!=Doing.Phone&&before!=Doing.SitPhone)
                LifeFx82("fx.phone82",head-Vector3.up*.65f,.12f);
            if((f.act==Doing.Sit||f.act==Doing.SitPhone)&&before!=Doing.Sit&&before!=Doing.SitPhone)
                LifeFx82("fx.sit82",head-Vector3.up*.7f,.22f,.85f);
        }

        void Late82(float dt)
        {
#if AMHERST_TESTS
            if(!testing82&&Valley.Has("-life82Probe")){testing82=true;StartCoroutine(Probe82());}
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            if(slots82[0]==null||coop16ServerOn)return;
            if(dt>0&&folkReady&&folks!=null)
                for(int i=0;i<folks.Length;i++)Folk82(i,folks[i],dt);
            // Voice76 resets filters when it lends a source to another speaker.
            for(int i=0;(active82>>i)!=0;i++){
                if((active82&(1<<i))==0)continue;
                var slot=slots82[i];
                if(!Voice76.Playing76(Speaker82-i,slot.line82)){
                    active82&=~(1<<i);slot.source82=null;continue;
                }
                if(!slot.source82||slot.source82.clip!=slot.line82.clip)continue;
                bool closed=slot.wall82||ClosedCar76;
                slot.line82.gain=slot.gain82*(closed?.36f:1);
                if(slot.filter82&&closed)slot.filter82.enabled=true;
            }
#if AMHERST_TESTS
            ticks82+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
            frames82++;
#endif
        }

#if AMHERST_TESTS
        bool testing82;
        internal Slot82 lastSlot82;
        long ticks82;
        int frames82,failures82,repeats82;
        readonly Dictionary<string,AudioClip> heard82=new Dictionary<string,AudioClip>(256);
        double worst82,angle82;
        void Check82(bool ok,string result)
        {
            if(!ok)failures82++;
            Debug.Log("PROBE "+(ok?"PASS ":"FAIL ")+"life82 "+result);
        }
        bool Visible82(Vector3 point)
        {
            var v=lens.WorldToViewportPoint(point);
            return v.z>0&&v.x>.01f&&v.x<.99f&&v.y>.01f&&v.y<.99f;
        }
        bool Heard82(Slot82 slot,Vector3 at,double stamp)
        {
            if(slot==null||!slot.source82||!slot.source82.isPlaying||slot.source82.timeSamples<=0||slot.source82.volume<=0||
                slot.source82.clip!=slot.line82.clip||!Visible82(at))return false;
            var source=slot.source82;
            var eye=lens.transform.position;
            float angle=Vector3.Angle(at-eye,source.transform.position-eye);
            double latency=1000*(AudioSettings.dspTime-stamp-source.timeSamples/(source.pitch*source.clip.frequency))+20;
            angle82=System.Math.Max(angle82,angle);worst82=System.Math.Max(worst82,latency);
            return angle<=10&&latency<=50;
        }

        System.Collections.IEnumerator Probe82()
        {
            if(slots82[0]==null){Check82(false,"sources=0");Application.Quit();yield break;}
            System.IO.Directory.CreateDirectory(TestFolder);
            float limit=Time.realtimeSinceStartup+410;
            while((!ready||!Voice76.Ready76||!folkReady||kerbside==null||townAudio==null||!townAudio.Live)
                &&Time.realtimeSinceStartup<limit-200)yield return null;
            if(!ready||!Voice76.Ready76||!folkReady||kerbside==null||townAudio==null||!townAudio.Live){
                Check82(false,"ready=0");Application.Quit();yield break;
            }
            page=0;Navigate(-1);missions13?.Still(1e6f);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            Talk16ProbeTakeControl();
            mute=false; // The dialogue probe silences all effects.
            Talk16ProbeStand(new Vector2(-389.5f,1575),0);
            for(int i=0;i<300&&(i<60||Talk16ProbeQueued);i++)yield return null;
            var seen=new HashSet<AudioClip>();
            long bytes=0;int missing=0;
            foreach(string key in contacts82){
                if(!key.EndsWith("82",System.StringComparison.Ordinal))continue;
                for(int i=0;i<2;i++){
                    var clip=Voice76.Pick76(key,820+i)?.clip;
                    if(!clip||clip.channels!=1||clip.frequency!=44100){missing++;continue;}
                    if(seen.Add(clip))bytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(clip);
                }
            }
            Check82(missing==0&&seen.Count==236&&bytes<25000000,$"clips={seen.Count} missing={missing} bytes={bytes}");
            var end=new WaitForEndOfFrame();
            Valley.TrafficCap=0;                                 // out on the road: four meters to the right stands a house
            var origin=StandingPoint(player+Vector2.left*4,.1f);
            HoldCamera(origin+new Vector3(0,1.6f,-4.1f),origin+Vector3.up*.8f,56);
            yield return end;
            int breaks=0,events=0;
            long calls=0,peakTicks=0;
            int[] extra={Autumn21Mesh.HaySquare,Autumn21Mesh.HayRound,Autumn21Mesh.PumpkinBase};
            for(int i=0;i<25&&Time.realtimeSinceStartup<limit;i++){
                int mat=i<22?kerb82[i]:i==24?9:25;
                Mesh mesh=i<22?kerbside.field.Near(i):autumn21?.Mesh82(extra[i-22]);
                if(!mesh){Check82(false,$"prop={i} meshes=0");continue;}
                var go=new GameObject("Life prop"){layer=Solid8DebrisLayer};
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var view=go.AddComponent<MeshRenderer>().Unbounced();
                view.sharedMaterial=i<22?kerbside.field.Look(i):autumn21.Ink82;
                var box=go.AddComponent<BoxCollider>();box.center=mesh.bounds.center;box.size=mesh.bounds.size;
                var body=go.AddComponent<Rigidbody>();
                body.useGravity=false;body.constraints=RigidbodyConstraints.FreezeRotation;
                body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                // Only the contact plane should compete for the first collision.
                var barrier=new GameObject("Contact plane"){layer=Solid8ProbeLayer};
                body.excludeLayers=~(1<<Solid8ProbeLayer);
                var plane=barrier.AddComponent<BoxCollider>();
                Life82.Attach82(body,mat,box.size.y,false);
                var listener=go.GetComponent<Life82>();
                int good=0,met=0,seen82=0,lent=0;float loud=0;
                for(int j=0;j<9&&Time.realtimeSinceStartup<limit;j++){
                    int mode=j/3;
                    float speed=j%3==0?1:j%3==1?4:11;
                    var pos=origin+Vector3.right*((i%2==0?-1:1)*.65f);
                    bool drop=mode==0;
                    plane.size=drop?new Vector3(10,.3f,10):new Vector3(.3f,6,8);
                    plane.transform.position=pos+(drop?Vector3.down*.15f:Vector3.right*(box.size.x*.5f+.15f));
                    go.transform.position=pos+Vector3.up*box.size.y*.5f-box.center+
                        (drop?Vector3.up:Vector3.left)*.06f;
                    Physics.SyncTransforms();
                    listener.Reset82();
                    body.WakeUp();
                    body.linearVelocity=drop?Vector3.down*speed:mode==1?Vector3.right*speed:new Vector3(.65f,0,speed);
                    float until=Time.realtimeSinceStartup+.7f;
                    while(listener.stamp82<0&&Time.realtimeSinceStartup<until)yield return null;
                    // The audio thread may not have mixed its first buffer at the collision frame.
                    while(listener.slot82?.source82&&listener.slot82.source82.timeSamples==0&&Time.realtimeSinceStartup<until)yield return null;
                    yield return end;
                    if(listener.stamp82>=0)met++;
                    if(view.isVisible)seen82++;
                    if(listener.slot82?.source82){lent++;loud=Mathf.Max(loud,listener.slot82.source82.volume);}
                    int expected=drop?3:mode==2?2:speed<3?0:1;
                    if(listener.stamp82>=0&&view.isVisible&&Heard82(listener.slot82,listener.point82,listener.stamp82)
                        &&listener.action82==expected)good++;
                    else Debug.Log($"PROBE life82 prop={i} mode={mode} speed={speed} action={listener.action82}/{expected} playing={listener.slot82?.source82?.isPlaying} visible={Visible82(listener.point82)}");
                    peakTicks=System.Math.Max(peakTicks,listener.ticks82);
                    calls+=listener.ticks82;events++;
                    if(i==3&&j%3==1)SaveView("life82-"+(drop?"drop":mode==1?"hit":"scrape")+".png");
                    body.linearVelocity=Vector3.zero;body.position=origin+Vector3.up*6;
                    yield return new WaitForSecondsRealtime(.1f);
                }
                Check82(good==9,$"prop={i} contacts={good}/9 touched={met} seen={seen82} sources={lent} loud={loud:F2} speed=1,4,11 dspLatencyMs={worst82:F2} angle={angle82:F2}");
                if(i<22&&KerbsideKit.Info[i].loose&&breaks<8){
                    plane.enabled=false;listener.enabled=false;body.excludeLayers=0;
                    body.constraints=RigidbodyConstraints.None;body.useGravity=true;
                    // Sync the renderer too. Its old bounds are six meters above the street.
                    go.transform.position=origin+Vector3.up*(.15f+box.size.y*.5f)-box.center;
                    Physics.SyncTransforms();
                    yield return end;
                    var at=view.bounds.center;
                    lastSlot82=null;
                    double stamp=AudioSettings.dspTime;
                    Broken82(new Solid8Shape{source=Solid8Source.Prop,element=i,pose=Matrix4x4.identity,y1=box.size.y},at,7);
                    var slot=lastSlot82;
                    body.linearVelocity=new Vector3(2,2,0);body.angularVelocity=Vector3.forward*5;
                    yield return end;
                    float soundUntil=Time.realtimeSinceStartup+.1f;
                    while(slot?.source82&&slot.source82.timeSamples==0&&Time.realtimeSinceStartup<soundUntil)yield return null;
                    bool heard=Heard82(slot,at,stamp);
                    yield return new WaitForSecondsRealtime(.17f);
                    yield return end;
                    if(heard&&Visible82(view.bounds.center)&&(view.bounds.center-at).sqrMagnitude>.01f)breaks++;
                    else Debug.Log($"PROBE life82 break prop={i} heard={heard} visible={Visible82(view.bounds.center)} moved={(view.bounds.center-at).magnitude:F3}");
                    if(breaks==3)SaveView("life82-break.png");
                }
                Destroy(go);Destroy(barrier);
            }
            Check82(repeats82==0,$"repeatedTakes={repeats82}");
            Check82(events==225&&breaks==8,$"events={events} breaks={breaks}");
            ReleaseCamera();
            if(Time.realtimeSinceStartup<limit)yield return Roads82(limit);
            if(Time.realtimeSinceStartup<limit)yield return Crowd82();
            double ms=1000d/System.Diagnostics.Stopwatch.Frequency*(ticks82/(double)Mathf.Max(1,frames82)+calls/(double)Mathf.Max(1,events));
            double peakMs=peakTicks*1000d/System.Diagnostics.Stopwatch.Frequency;
            Check82(peakMs<=1,$"peakContactCpuMs={peakMs:F4}");
            Check82(ms<.2&&Time.realtimeSinceStartup<limit,$"meanFramePlusContactMs={ms:F4} frames={frames82}");
            Debug.Log($"PROBE {(failures82==0?"PASS":"FAIL")} life82 failures={failures82} seconds={410+Time.realtimeSinceStartup-limit:F1}");
            Application.Quit();
        }

        bool passing82;
        Valley.Car vehicle82;
        void Stage82()
        {
            if(!passing82)return;
            Valley.CarCount=1;Valley.Cars[0]=vehicle82;
        }
        System.Collections.IEnumerator Roads82(float limit)
        {
            int[] types={Cars18.Sedan,Cars18.Pickup,Cars18.BoxTruck,Cars18.Van,Cars18.Wagon,Cars18.Hatchback};
            var center=player+Vector2.down*5;
            var spot=StandingPoint(center);
            HoldCamera(StandingPoint(player,1.5f),spot+Vector3.up*.8f,69);
            var end=new WaitForEndOfFrame();
            for(int wet=0;wet<2;wet++){
                Valley.RequestWeather(wet==0?0:2,true);
                float weatherLimit=Time.realtimeSinceStartup+15;
                while((Valley.Wet>.4f)!=(wet==1)&&Time.realtimeSinceStartup<weatherLimit)yield return null;
                for(int k=0;k<types.Length&&Time.realtimeSinceStartup<limit;k++){
                    int type=types[k];
                    var car=new GameObject("Road pass").transform;
                    MeshRenderer Part82(Mesh mesh,Material paint){
                        var part=new GameObject("Part");
                        part.transform.SetParent(car,false);
                        part.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var renderer=part.AddComponent<MeshRenderer>().Unbounced();
                        var paints=new Material[mesh.subMeshCount];
                        for(int j=0;j<paints.Length;j++)paints[j]=j==0?paint:town.Rival18Trim(false);
                        renderer.sharedMaterials=paints;
                        return renderer;
                    }
                    var shell=Part82(town.Street13Shell(type),town.Rival18Paint(new Color(.26f,.39f,.51f),false));
                    town.Rival18(type,out var pane,out var wheel);
                    if(pane)Part82(pane,town.Rival18Glass);
                    var axle=town.Axles18(type);
                    var wheels=new Transform[4];
                    for(int j=0;j<4;j++){
                        wheels[j]=Part82(wheel,town.Rival18Trim(false)).transform;
                        wheels[j].localPosition=new Vector3((j%2==0?1:-1)*axle.y,axle.x,j<2?axle.z:axle.w);
                    }
                    bool left=false,right=false,picture=false;
                    float speed=k%2==0?9:15;
                    var neighbor=new Neighbor{type=type,speed=speed,forward=Vector2.right};
                    vehicle82=new Valley.Car{id=9800+k,type=type,heading=Mathf.PI*.5f,speed=speed,forward=Vector3.right};
                    passing82=true;
                    for(float x=-9;x<=9&&Time.realtimeSinceStartup<limit;x+=Mathf.Max(.001f,Time.deltaTime)*speed){
                        vehicle82.map=neighbor.lane=center+Vector2.right*x;
                        vehicle82.pos=StandingPoint(vehicle82.map);
                        car.SetPositionAndRotation(vehicle82.pos,Quaternion.Euler(0,90,0));
                        for(int j=0;j<4;j++)wheels[j].localRotation=Quaternion.Euler(x/axle.x*Mathf.Rad2Deg,j%2*180,0);
                        Pass82(neighbor,vehicle82.pos);
                        yield return end;
                        if(!shell.isVisible)continue;
                        var v=lens.WorldToViewportPoint(shell.bounds.center);
                        foreach(var s in townAudio.Mixer.slots){
                            if(!s.playing||s.sound?.Name!=(wet==1?"pass/wet":"pass/asphalt"))continue;
                            if(v.x>.05f&&v.x<.43f&&s.left>s.right)left=true;
                            if(v.x<.95f&&v.x>.57f&&s.right>s.left)right=true;
                        }
                        if(!picture&&x>=0&&k==1){SaveView(wet==1?"life82-wet.png":"life82-dry.png");picture=true;}
                    }
                    passing82=false;Destroy(car.gameObject);
                    Check82(left&&right,$"type={type} wet={Valley.Wet:F2} left={(left?1:0)} right={(right?1:0)}");
                }
            }
            ReleaseCamera();
        }

        System.Collections.IEnumerator Crowd82()
        {
            FolkClear();
            var center=player+Vector2.down*3;
            for(int i=0;i<6;i++){
                var f=FolkMake(i,center+new Vector2((i%3-1)*1.1f,-i/3),Mathf.PI);
                f.state=FolkState.Standing;f.clock=500;f.jogger=false;f.pace=0;f.face=player;
                f.act=Doing.Talk;f.wear=0;f.group=++groupSerial;
            }
            HoldCamera(StandingPoint(player,1.53f),StandingPoint(center,1.32f),63);
            yield return new WaitForSecondsRealtime(.6f);
            yield return new WaitForEndOfFrame();
            SaveView("life82-people.png");
            int correct=0;
            for(int i=0;i<6;i++){
                var f=folks[i];
                if(!Talk16ReadHead(i,f.id,out var head,out _)||!Visible82(head)||!Breath82(f,head))continue;
                var slot=lastSlot82;
                if(slot.source82&&slot.source82.isPlaying&&slot.line82.female==(folk9Female[f.rig]!=0)
                    &&Vector3.Distance(slot.source82.transform.position,head)<.12f)correct++;
                yield return new WaitForSecondsRealtime(.45f);
            }
            Check82(correct==6,$"visible adult voices={correct}/6");
            ReleaseCamera();
        }
#endif
    }
#if AMHERST_TESTS
    internal sealed partial class Autumn21
    {
        internal Mesh Mesh82(int index)=>nearMeshes[index];
        internal Material Ink82=>ink;
    }
#endif
}
