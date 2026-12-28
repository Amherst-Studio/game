#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Amherst.WorldData;

// -arms30Probe (with -amherstTest -detail): every weapon taken where it lies (the knife from the
// mugger's drop, the pistol from the ground), drawn by key and pad, used on a person at three
// distances, reloaded, saved, loaded and lost. It uses the devices and helpers of -guns27Probe.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Arms30Runner:MonoBehaviour{
            public void Begin(Homecoming game)=>StartCoroutine(game.Arms30Probe());
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Arms30ProbeBoot(){
            if(!Valley.Has("-arms30Probe")&&!Valley.Has("-wheel70Probe"))return;
            var go=new GameObject("arms30 probe");
            DontDestroyOnLoad(go);
            go.AddComponent<Arms30Boot>();
        }
        sealed class Arms30Boot:MonoBehaviour{
            void Update(){
                if(Game==null||!Game.ready||!Game.street13On)return;
                Game.gameObject.AddComponent<Arms30Runner>().Begin(Game);
                Destroy(gameObject);
            }
        }

        int arms30Fails;
        void Arms30Check(bool ok,string what,string numbers){
            if(!ok)arms30Fails++;
            Debug.Log(ok?$"PROBE PASS arms30 {what} ({numbers})":$"PROBE FAIL arms30 {what} {numbers}");
        }
        IEnumerator Arms30Picture(string name){
            yield return new WaitForEndOfFrame();
            if(guns27Shots_!=null)ScreenCapture.CaptureScreenshot(Path.Combine(guns27Shots_,"arms30-"+name+".png"));
            yield return null;yield return null;
        }
        // Nothing owned, every place full, nobody about.
        void Arms30Clear(){
            Guns27Release();Guns27Holster();
            Arms29Take(1,Arms29.Count-1);
            arms29Held=arms29Recent=0;arms29Refill=0;WheelClose70();wheelLast70=0;
            System.Array.Clear(wheelRows70,0,wheelRows70.Length);
            Arms29PlacesPack(true,null);
            Guns27Empty();
        }
        // The road the shooting happens on.
        IEnumerator Arms30Range(){
            Teleport(guns27Spot,Heading(guns27Along));
            for(int n=0;n<300&&(n<20||town.Queued>0);n++)yield return null;
            Guns27Stand();Guns27Empty();
            yield return Guns27Wait(.5f);
        }
        IEnumerator Arms30Swing(){
            castTaps.Add(Key.Z);yield return null;castTaps.Remove(Key.Z);
            yield return Guns27Wait(1.4f);
        }
        float Arms30Hurt(int slot){
            var f=folks[slot];
            return !f.alive?100:Guns27Dead(f)?100:f.guns27HurtId==f.id?f.guns27Hurt:0;
        }

        IEnumerator Arms30Take(int row){
            if(row==1){
                Knife20Give();
                Arms30Check(Arms29Owns(1)&&arms29Held==0,"knife taken as from the mugger",$"owned={Arms29Owns(1)} held={arms29Held}");
                yield break;
            }
            if(row==7){
                yield return Arms30Range();
                Guns27DropAt(player+guns27Along*4,12);
                Vector2 lies=default;foreach(var d in guns27Drops)if(d.on)lies=d.map;
                player=lastPose=lies;
                yield return Guns27Wait(.5f);
                Arms30Check(Arms29Owns(7)&&arms29Rounds[7]==12&&arms29Mag[7]==12&&arms29Held==0,"pistol taken from the ground",$"rounds={arms29Rounds[7]} mag={arms29Mag[7]} held={arms29Held}");
                yield break;
            }
            int site=-1;
            for(int i=0;i<arms29Sites.Length;i++)if(arms29Sites[i].row==row&&(site<0||arms29Sites[site].night))site=i;
            var s=arms29Sites[site];
            Valley.RequestHour(s.night?22:14,true);
            Teleport(s.point,0);
            Factions28Foot(s.point+Vector2.up*6,Vector2.down);
            for(int n=0;n<300&&(n<8||town.Queued>0);n++)yield return null;
            Arms29Scan();
            var scene=arms29Scenes[site];
            bool there=scene!=null&&scene.live;
            if(there){
                HoldCamera(data.World(scene.at+new Vector2(1.6f,2.4f),1.9f),scene.top,45);
                yield return Guns27Wait(.3f);
                yield return Arms30Picture("place-"+s.id);
                ReleaseCamera();
                Factions28Foot(scene.at,Vector2.down);
                Move10Begin();
                if(s.raft&&town.Swim21Surface(scene.at,out var surface)){swim21Surf=surface;m10Y=surface-1;Swim21Enter(0);}
                yield return Guns27Wait(.6f);
            }
            Arms30Check(there&&Arms29Owns(row),$"{Arms29.Rows[row].name} taken at {s.id}",$"scene={there} owned={Arms29Owns(row)} rounds={arms29Rounds[row]}");
            if(!Arms29Owns(row))Arms29Give(row,Arms29.Rows[row].pickup);       // so that the rest can still be tried
            Arms29Draw(0);
            Valley.RequestHour(14,true);
        }

        // Drawn and put away, with the key and with the pad, when it is the only weapon.
        IEnumerator Arms30Draw(int row){
            arms29Held=0;
            yield return Guns27Key(Key.H);yield return Guns27Wait(.3f);
            int drawn=arms29Held;
            yield return Guns27Key(Key.H);yield return Guns27Wait(.3f);
            int away=arms29Held;
            Arms30Check(drawn==row&&away==0,$"{Arms29.Rows[row].name}: H draws and puts away",$"drawn={drawn} after={away}");
            yield return Guns27PadTap(GamepadButton.LeftShoulder);yield return Guns27Wait(.3f);
            drawn=arms29Held;
            yield return Guns27PadTap(GamepadButton.LeftShoulder);yield return Guns27Wait(.3f);
            away=arms29Held;
            Arms30Check(drawn==row&&away==0,$"{Arms29.Rows[row].name}: left shoulder draws and puts away",$"drawn={drawn} after={away}");
            yield return Guns27Key(Key.H);yield return Guns27Wait(.6f);
        }

        // Check the imported end as well as the grip. A flipped import leaves the grip unchanged.
        void BarrelCheck70(int row,string view,bool carried){
            float end=0;
            if(row==7)end=guns27Mesh.bounds.max.z;
            else{
                var levels=Wheels32Load(Arms29.Rows[row].art);
                if(levels!=null)foreach(var p in levels[0]){
                    if(p.part!=(row==9?"Barrels":"Body"))continue;
                    var bounds=p.mesh.bounds;
                    var e=bounds.extents;
                    end=p.local.MultiplyPoint3x4(bounds.center).z+Mathf.Abs(p.local.m20)*e.x+
                        Mathf.Abs(p.local.m21)*e.y+Mathf.Abs(p.local.m22)*e.z;
                }
            }
            var tip=muzzle70[row];tip.z=end;
            var muzzle=arms29Pose.MultiplyPoint3x4(tip);
            var bore=(muzzle-arms29Pose.MultiplyPoint3x4(chamber70[row])).normalized;
            var screen=lens.WorldToViewportPoint(muzzle);
            bool model=poseRow70==row&&Mathf.Abs(end-muzzle70[row].z)<.004f;
            string name=Arms29.Rows[row].hud+" "+view;
            if(!carried){
                float dot=Vector3.Dot(bore,lens.transform.forward);
                Arms30Check(model&&guns27Aiming&&dot>.98f&&screen.z>0&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1,
                    name+" barrel follows shot",$"dot={dot:F4} end={end:F3} viewport={screen:F3}");
                return;
            }
            float clear=2;
            void Body(Vector3 point,float radius){
                var to=point-muzzle;
                clear=Mathf.Min(clear,(to-bore*Mathf.Max(0,Vector3.Dot(to,bore))).magnitude-radius*PlayerSize);
            }
            var rig=activePerson;
            Body(rig.head.position,.15f);
            for(int i=0;i<=5;i++){
                float t=i*.2f;
                Body(Vector3.Lerp(rig.pelvis.position,(rig.left.upper.position+rig.right.upper.position)*.5f,t),.17f);
                Body(Vector3.Lerp(rig.left.thigh.position,rig.left.knee.position,t),.095f);
                Body(Vector3.Lerp(rig.right.thigh.position,rig.right.knee.position,t),.095f);
                Body(Vector3.Lerp(rig.left.knee.position,rig.left.ankle.position,t),.075f);
                Body(Vector3.Lerp(rig.right.knee.position,rig.right.ankle.position,t),.075f);
            }
            float forward=Vector3.Dot(bore,walker.forward);
            Arms30Check(model&&clear>0&&forward>0,name+" bore clears body",$"clear={clear:F3} forward={forward:F3} end={end:F3}");
        }

        IEnumerator Arms30Gun(int row){
            var r=Arms29.Rows[row];
            string name=r.name,art=r.hud.ToLowerInvariant().Replace(' ','-');
            float cadence=1/r.rate,reload=r.reload,delay=r.aimDelay+r.drawDelay+.1f;
            int magazine=r.magazine,most=r.most;
            foreach(float far in new[]{5f,15f,40f}){
                Guns27Empty();Guns27Stand();
                if(arms29Held!=row)Arms29Draw(row);
                arms29Mag[row]=magazine;arms29Rounds[row]=most;
                int slot=Guns27Person(player+guns27Along*far,false);
                var at=player+guns27Along*far;
                Guns27Buttons(true,false);
                yield return Guns27AimAt(()=>Guns27Chest(at,folks[slot].scale)-Vector3.up*.15f);
                yield return Guns27Wait(delay);
                Guns27Hold(slot,at);Guns27NoCars();
                int before=arms29Mag[row];
                Guns27Buttons(true,true);yield return null;
                Guns27Buttons(true,false);
                yield return Guns27Wait(.25f);
                float harm=Arms29.Harm(row,far,false),hurt=Arms30Hurt(slot);
                bool right=row==9?far>30?hurt<30:far>10?hurt>=20:hurt>=100:hurt>=Mathf.Min(100,harm)*.8f&&hurt<=(harm*(row==11?3:1.2f));
                Arms30Check(before-arms29Mag[row]>0&&right,$"{name} hits at {far:F0} m",$"hurt={hurt:F0} table={harm:F0} fired={before-arms29Mag[row]}");
                Guns27Buttons(false,false);
                yield return Guns27Wait(cadence);
            }
            Guns27Empty();Guns27Stand();
            if(arms29Held!=row)Arms29Draw(row);
            arms29Mag[row]=Mathf.Max(0,magazine-2);arms29Rounds[row]=most;
            yield return Guns27Key(Key.R);
            yield return Guns27Wait(reload+.3f);
            Arms30Check(arms29Mag[row]==magazine,$"{name}: R reloads",$"mag={arms29Mag[row]}");
            arms29Mag[row]=arms29Rounds[row]=0;
            Arms29Give(row,magazine);
            yield return Guns27Wait(reload+.5f);
            Arms30Check(arms29Mag[row]==magazine,$"{name}: an empty one loads itself after a pickup",$"mag={arms29Mag[row]}");
            // The pad: triggers aim and fire, X reloads.
            arms29Mag[row]=magazine;arms29Rounds[row]=most;
            Guns27PadState(1,0);yield return Guns27Wait(delay+.2f);
            Guns27PadState(1,1);yield return null;yield return null;
            Guns27PadState(1,0);yield return Guns27Wait(cadence+.1f);
            int fired=magazine-arms29Mag[row];
            Guns27PadState(1,0,GamepadButton.West);yield return null;yield return null;
            Guns27PadState(1,0);yield return Guns27Wait(reload+.3f);
            Arms30Check(fired>0&&arms29Mag[row]==magazine,$"{name}: pad fires and reloads",$"fired={fired} mag={arms29Mag[row]}");
            Guns27PadState(0,0);
            // Pictures: aimed from the side and the front, carried, from the eyes.
            Guns27Empty();Guns27Stand();
            if(arms29Held!=row)Arms29Draw(row);
            yield return Guns27Wait(.6f);
            Guns27View(player,2.1f,.3f,1.4f,42);
            arms30NoScope=true;
            yield return Guns27Wait(.3f);
            yield return Arms30Picture(art+"-carried");
            BarrelCheck70(row,"carried",true);
            Guns27Buttons(true,false);
            yield return Guns27Wait(1);
            yield return Arms30Picture(art+"-aim-side");
            Guns27View(player,-.9f,2,1.5f,42);
            yield return Guns27Wait(.3f);
            yield return Arms30Picture(art+"-aim-front");
            ReleaseCamera();
            yield return Guns27Wait(.6f);
            yield return Arms30Picture(art+"-over-shoulder");
            BarrelCheck70(row,"shoulder",false);
            onFootView=true;
            yield return Guns27Wait(.6f);
            BarrelCheck70(row,"eyes",false);
            arms30NoScope=false;
            yield return Guns27Wait(.25f);
            yield return Arms30Picture(art+"-eyes-aim");
            Guns27Buttons(false,false);
            yield return Guns27Wait(.8f);
            yield return Arms30Picture(art+"-eyes");
            BarrelCheck70(row,"eyes carried",true);
            onFootView=false;
        }

        IEnumerator Arms30Blade(int row){
            var r=Arms29.Rows[row];
            string name=r.name,art=r.hud.ToLowerInvariant().Replace(' ','-');
            float reach=r.range,harm=r.harm;
            foreach(float far in new[]{1f,reach-.2f,reach+.7f}){
                Guns27Empty();Guns27Stand();
                if(arms29Held!=row)Arms29Draw(row);
                int slot=Guns27Person(player+guns27Along*far,false);
                yield return Guns27Wait(.3f);
                Guns27Hold(slot,player+guns27Along*far);
                yield return Arms30Swing();
                float hurt=Arms30Hurt(slot);
                bool hit=far<=reach;
                Arms30Check(hit?Mathf.Abs(hurt-harm)<1:hurt<1,$"{name} {(hit?"hits":"misses")} at {far:F1} m",$"hurt={hurt:F0} table={harm:F0}");
            }
            Guns27Empty();Guns27Stand();
            if(arms29Held!=row)Arms29Draw(row);
            yield return Guns27Wait(.3f);
            Guns27View(player,3.4f,.8f,1.4f,46);
            yield return Guns27Wait(.3f);
            yield return Arms30Picture(art+"-carried");
            // A strip of six through the swing: wind-up, blow, follow-through.
            castTaps.Add(Key.Z);yield return null;castTaps.Remove(Key.Z);
            float blow=r.lands/r.swing;
            var moments=new[]{blow*.35f,blow*.65f,blow*.85f,blow,blow+.2f,blow+.42f};
            for(int i=0;i<moments.Length;i++){
                while(street13Swing>=0&&street13Swing<moments[i]*r.swing)yield return null;
                yield return Arms30Picture(art+"-swing"+(i+1));
                // A picture takes a few frames: each moment has a swing of its own.
                yield return Guns27Wait(1.4f);
                if(i<moments.Length-1){castTaps.Add(Key.Z);yield return null;castTaps.Remove(Key.Z);}
            }
            ReleaseCamera();
            yield return Guns27Wait(1.4f);
        }

        IEnumerator Arms30Probe(){
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            guns27Shots_=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")
                ??System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            guns27Keys=InputSystem.AddDevice<Keyboard>();guns27Mouse=InputSystem.AddDevice<Mouse>();
            guns27Raw=true;
            if(Events16Host.Live!=null)Events16Host.Live.mugger20ProbeOff=true;
            move10Known=move10On=swim21Known=swim21Live=true;
            float longest=0;
            foreach(var road in data.roads){
                if(road.type<2)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float length=Vector2.Distance(a,b);
                    if(length<=longest||length>600||(a-new Vector2(0,500)).sqrMagnitude>2500*2500||data.spans.At((a+b)*.5f)!=null
                        ||Guns27NoDraw(a)||Guns27NoDraw((a+b)*.5f))continue;
                    longest=length;guns27From=a;guns27Along=(b-a)/length;
                }
            }
            guns27Spot=guns27From+guns27Along*20+new Vector2(-guns27Along.y,guns27Along.x)*1.6f;
            yield return Arms30Range();
            for(float t=0;t<10&&!(folkReady&&Rag10On&&Move10Active);t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            Arms30Check(folkReady&&Rag10On&&Move10Active&&Guns27Live,"street, people and walking on",$"folk={folkReady} rag={Rag10On} move={Move10Active}");
            var host=Pad16.Host;
            host.Heat21Pad(true);
            guns27Pad=host.pad16Virtual;
            if(Valley.Has("-wheel70Probe")){
                yield return WheelProbe70();
                host.Heat21Pad(false);
                Debug.Log($"AMHERST wheel70 probe finished, {wheelFails70} failed");
                Application.Quit(wheelFails70==0?0:3);
                yield break;
            }

            for(int row=1;row<Arms29.Count;row++){
                Arms30Clear();
                yield return Arms30Take(row);
                yield return Arms30Range();
                yield return Arms30Draw(row);
                Arms30Check(arms29Held==row,$"{Arms29.Rows[row].name} in the hand",$"held={arms29Held}");
                if(row<Arms29.FirstGun)yield return Arms30Blade(row);
                else yield return Arms30Gun(row);
            }

            // ---- all of them: every one reached, by taps and holds
            Arms30Clear();yield return Arms30Range();
            for(int i=1;i<Arms29.Count;i++){Arms29Give(i,Arms29.Rows[i].most);arms29Held=0;}
            yield return WheelAll70();
            Arms30Check(wheelSeen70==(1<<Arms29.Count)-2,"wheel reaches all eleven",$"seen={wheelSeen70}");

            // Switch on the release frame, before the second round of the hip burst.
            Arms29Draw(11);arms29Cool[11]=0;
            Guns27Buttons(false,true);yield return null;
            Guns27Buttons(false,false);yield return null;
            int queued=arms29Burst,rifle=arms29Mag[10];
            Arms29Step(-1);
            yield return Guns27Wait(.4f);
            Arms30Check(queued==2&&arms29Held==10&&arms29Burst==0&&arms29Mag[10]==rifle,
                "switching cancels the SMG burst",$"queued={queued} rifle={rifle}>{arms29Mag[10]}");

            // A menu taking over between the press and release also cancels queued fire.
            typing=true;guns27Clicking=true;arms29Burst=1;guns27Cool=0;
            Guns27Weapon(.016f);
            typing=false;
            Arms30Check(!guns27Clicking&&arms29Burst==0&&arms29Mag[10]==rifle,
                "text entry cancels pending fire",$"rifle={rifle}>{arms29Mag[10]}");

            // ---- a nailed box, opened with a swing of the crowbar
            Arms30Clear();
            var box=arms29Sites[0];
            Teleport(box.box,0);Factions28Foot(box.box+Vector2.up*1.1f,Vector2.down);
            for(int n=0;n<300&&(n<8||town.Queued>0);n++)yield return null;
            Arms29Give(9,0);arms29Rounds[9]=arms29Mag[9]=0;arms29Held=0;
            Arms29Give(4,0);Arms29Draw(4);
            Factions28Foot(box.box+Vector2.up*1.1f,Vector2.down);bodyAngle=heading=yaw=Heading(Vector2.down);
            yield return Guns27Wait(.6f);
            yield return Arms30Swing();
            Arms30Check(arms29Rounds[9]==Arms29.Rows[9].box,"one crowbar blow opens a box",$"shells={arms29Rounds[9]}");

            var boxSave=new Valley.Store();
            Guns27Save(boxSave);Guns27Load(boxSave);Arms29Draw(9);
            Guns27Weapon(.016f);
            Arms30Check(arms29Held==9&&guns27Reload>0,"box refill survives loading before draw",$"reload={guns27Reload}");

            // ---- saved and loaded
            Arms30Clear();
            for(int i=1;i<Arms29.Count;i++){Arms29Give(i,i>=Arms29.FirstGun?Arms29.Rows[i].magazine+i:0);arms29Held=0;}
            for(int i=8;i<Arms29.Count;i++)arms29Mag[i]=1;
            arms29Until[1]=arms29Played+600;
            int own=arms29Own;
            var rounds=(int[])arms29Rounds.Clone();var mags=(int[])arms29Mag.Clone();
            var store=new Valley.Store();
            Knife20Save(store);Guns27Save(store);
            Arms30Clear();
            Knife20Load(store);Guns27Load(store);
            bool same=arms29Own==own&&Mathf.Abs((float)(arms29Until[1]-arms29Played)-600)<=60;
            for(int i=7;i<Arms29.Count;i++)same&=arms29Rounds[i]==rounds[i]&&(i==7||arms29Mag[i]==mags[i]);
            Arms30Check(same,"saved and loaded",$"own={arms29Own}/{own} wait={arms29Until[1]-arms29Played:F0} s");
            Knife20Load(new Valley.Store());Guns27Load(new Valley.Store());
            Arms30Check(arms29Own==0&&arms29Until[1]<=arms29Played,"an old save: nothing owned, places full",$"own={arms29Own}");

            // ---- knocked out, arrested, giving up
            Knife20Load(store);Guns27Load(store);
            yield return Arms30Range();
            Arms29Draw(6);
            Street13Begin(1);
            yield return Guns27Wait(Street13OutcomeTime+1);
            Arms30Check(arms29Own==own&&arms29Held==0,"knocked out: everything kept",$"own={arms29Own} held={arms29Held}");
            yield return Arms30Range();
            StreetSetStars(1);Street13Begin(2);
            yield return Guns27Wait(Street13OutcomeTime+1);
            Arms30Check(arms29Own==1<<1&&arms29Rounds[7]+arms29Rounds[10]==0,"arrest takes all but the knife",$"own={arms29Own}");
            Knife20Load(store);Guns27Load(store);
            yield return Arms30Range();
            StreetSetStars(1);heat21Gave=true;heat21HadBat=false;Street13Begin(2);
            yield return Guns27Wait(Street13OutcomeTime+1);
            Arms30Check(arms29Own==(own&0x7E),"giving up: the tools stay, the guns go",$"own={arms29Own} want={own&0x7E}");

            host.Heat21Pad(false);
            Debug.Log($"AMHERST arms30 probe finished, {arms30Fails} failed");
            Application.Quit(arms30Fails==0?0:3);
        }
    }
}
#endif
