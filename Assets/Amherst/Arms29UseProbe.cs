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
            if(!Valley.Has("-arms30Probe")&&!Valley.Has("-wheel70Probe")&&!Valley.Has("-grip77Probe")&&!Valley.Has("-bat132Probe"))return;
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
            if(row==7||row==Arms29.Carbine81){
                yield return Arms30Range();
                int count81=Arms29.Rows[row].officerDrop;
                Guns27DropAt(player+guns27Along*4,count81,row);
                Vector2 lies=default;foreach(var d in guns27Drops)if(d.on)lies=d.map;
                player=lastPose=lies;
                yield return Guns27Wait(.5f);
                Arms30Check(Arms29Owns(row)&&arms29Rounds[row]==count81&&arms29Mag[row]==count81&&arms29Held==0,"gun taken from the ground",$"rounds={arms29Rounds[row]} mag={arms29Mag[row]} held={arms29Held}");
                yield break;
            }
            int site=-1;
            for(int i=0;i<arms29Sites.Length;i++)if(arms29Sites[i].row==row&&(site<0||arms29Sites[site].night))site=i;
            if(site<0){
                // Only its quest hands it out.
                Arms29Give(row,Arms29.Rows[row].pickup);
                Arms30Check(row==Arms29.SpecialTown84&&Arms29Owns(row),$"{Arms29.Rows[row].name} has no hiding place, it is handed over",$"owned={Arms29Owns(row)} rounds={arms29Rounds[row]}");
                Arms29Draw(0);
                yield break;
            }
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
            else if(row==Arms29.SpecialTown84&&steelTown84)end=steelTown84.bounds.max.z;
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
                bool right=row==9?far>30?hurt<30:far>10?hurt>=20:hurt>=100:hurt>=Mathf.Min(100,harm)*.8f&&hurt<=(harm*(row>=11?3.2f:1.2f));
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

        void Check77(bool ok,string label,string numbers){
            if(!ok)arms30Fails++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} grip77 {label} {numbers}");
        }

        // The special rifle is assembled in memory and has no imported asset.
        Wheels32Piece[] Parts116(int row)=>row==Arms29.SpecialTown84?ProfileTown84():Wheels32Load(Arms29.Rows[row].art)?[0];

        // Observe the actual renderer after LateUpdate, including a friend's copy of the prop.
        MeshFilter Prop77(CastRig rig,int row,out Matrix4x4 local){
            local=Matrix4x4.identity;
            Mesh mesh=row==1?knife20Mesh:row==7?guns27Mesh:null;
            if(!mesh){
                var parts=Parts116(row);
                if(parts==null)return null;
                foreach(var part in parts){
                    if(row==Arms29.SpecialTown84?part.mesh!=steelTown84:part.part!="Body")continue;
                    mesh=part.mesh;local=part.local;break;
                }
            }
            MeshFilter found=null;float best=.5f;
            foreach(var filter in FindObjectsByType<MeshFilter>()){
                if(!mesh||filter.sharedMesh!=mesh||!filter.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled)continue;
                float d=Vector3.Distance(filter.transform.position,rig.right.wrist.position);
                if(d<best){found=filter;best=d;}
            }
            return found;
        }

        static float Line77(Vector3 point,Vector3 a,Vector3 b){
            var ab=b-a;
            return Vector3.Distance(point,a+ab*Mathf.Clamp01(Vector3.Dot(point-a,ab)/Mathf.Max(ab.sqrMagnitude,1e-8f)));
        }

        // Read the rendered triangles once. The fitted radius alone can't detect an oval handle.
        Vector3[][] surfaces77;
        Vector3[] Surface77(int row,Matrix4x4 pose,GameObject extra){
            surfaces77??=new Vector3[Arms29.Count+8][];
            int slot81=extra?Arms29.Count+row-12:row;
            if(surfaces77[slot81]!=null)return surfaces77[slot81];
            var points=new System.Collections.Generic.List<Vector3>();
            bool read=true;
            void Part77(Mesh mesh,Matrix4x4 local){
                if(!mesh||!Umass23Mesh(mesh,out var verts,out var indices)){read=false;return;}
                foreach(int index in indices)points.Add(local.MultiplyPoint3x4(verts[index]));
            }
            if(extra){
                foreach(var part in extra.GetComponentsInChildren<MeshFilter>())
                    Part77(part.sharedMesh,pose.inverse*part.transform.localToWorldMatrix);
            }else if(row==1||row==7)Part77(row==1?knife20Mesh:guns27Mesh,Matrix4x4.identity);
            else foreach(var piece in Parts116(row))Part77(piece.mesh,piece.local);
            Check77(read&&points.Count>0,"triangle readback",$"row={row} triangles={points.Count/3}");
            return surfaces77[slot81]=points.ToArray();
        }

        static float SurfaceGap77(Vector3 p,Vector3[] triangles){
            float best=float.PositiveInfinity;
            for(int i=0;i+2<triangles.Length;i+=3){
                var a=triangles[i];var b=triangles[i+1];var c=triangles[i+2];
                var ab=b-a;var bc=c-b;var ca=a-c;
                var n=Vector3.Cross(ab,c-a);
                if(n.sqrMagnitude<1e-20f)continue;
                float side=Vector3.Dot(p-a,n);
                float d=Mathf.Abs(side)/Mathf.Sqrt(n.sqrMagnitude);
                if(d>=Mathf.Abs(best))continue;
                if(Vector3.Dot(n,Vector3.Cross(ab,p-a))<0||Vector3.Dot(n,Vector3.Cross(bc,p-b))<0||
                    Vector3.Dot(n,Vector3.Cross(ca,p-c))<0)
                    d=Mathf.Min(Line77(p,a,b),Mathf.Min(Line77(p,b,c),Line77(p,c,a)));
                if(d<Mathf.Abs(best))best=side<0?-d:d;
            }
            return best;
        }

        void Measure77(CastRig rig,int row,Matrix4x4 pose,string label,bool aimed,bool running,bool eyes,GameObject extra=null){
            var grip=extra?grips77[row]:WeaponGrip81(row);
            var surface=Surface77(row,pose,extra);
            var inverse=pose.inverse;
            var right=pose.MultiplyPoint3x4(grip.right77);
            var supportPoint=grip.left77;
            if(aimed&&!eyes&&!extra&&row>=9)supportPoint.z-=Slide79(row,Short79(rig));
            var left=pose.MultiplyPoint3x4(supportPoint);
            var forward=pose.MultiplyVector(Vector3.forward).normalized;
            float scale=pose.lossyScale.x;
            bool support=grip.leftRadius77>0&&(row==2?rig.bat132.join>=1:!running);
            bool gun=!extra&&row>=Arms29.FirstGun&&row<Arms29.Count;
            void Hand77(BodySide side,bool other){
                float radius=(other?grip.leftRadius77:grip.radius77)*scale;
                var center=other?left:right;
                var axis=other&&row!=7&&row!=8&&!extra?forward:pose.MultiplyVector(extra?grip.axis77:HandAxis79(row)).normalized;
                var palm=Center77(side,radius);
                float gap=Vector3.Distance(palm,center);
                float offset=Vector3.ProjectOnPlane(Arms29Palm(side)-center,axis).magnitude;
                float bend=Vector3.Angle(side.wrist.position-side.lower.position,side.digits[2,0].position-side.wrist.position);
                float limit=radius+.042f*scale;
                bool ok=offset<=limit&&gap<(other?.015f:.008f)&&bend<=60;
                if(!extra){
                    var root=side.upper.position;var elbow=side.lower.position;
                    var line=(side.wrist.position-root).normalized;
                    var across=Vector3.ProjectOnPlane(elbow-root,line);
                    float down=Vector3.Dot(across,Vector3.down);
                    float outside=Vector3.Dot(across,rig.body.right)*side.sign;
                    float angle=Mathf.Atan2(down,outside)*Mathf.Rad2Deg;
                    bool low=down>=0||center.y>rig.head.position.y;
                    if(!gun&&center.y<=root.y)low&=elbow.y<=root.y;
                    if(aimed&&!eyes)low&=row<=8?angle>=20&&angle<=45:other?angle>=55:angle>=30&&angle<=60;
                    Check77(low,label+(other?" left elbow":" right elbow"),$"downMm={1000*down:F1} degrees={angle:F1} aboveShoulderMm={1000*(elbow.y-root.y):F1}");
                    if(eyes){
                        int visibleArm=0;
                        for(int sample=0;sample<=12;sample++){
                            var point=Vector3.Lerp(root,elbow,sample/12f);
                            var screen=lens.WorldToViewportPoint(point);
                            if(screen.z>lens.nearClipPlane&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1)visibleArm++;
                        }
                        Check77(visibleArm==0,label+(other?" left sleeve":" right sleeve"),$"upperOnScreen={visibleArm} elbow={lens.WorldToViewportPoint(elbow):F3}");
                    }
                }
                string pads="";
                int padsOnScreen=0;
                for(int finger=0;finger<5;finger++){
                    var pad=Pad77(side,finger);
                    var screen=lens.WorldToViewportPoint(pad);
                    if(screen.z>lens.nearClipPlane&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1)padsOnScreen++;
                    // A pistol's support hand closes around the shooting fingers.
                    float error=(other&&(row==7||row==8)?Vector3.ProjectOnPlane(pad-center,axis).magnitude-radius:
                        SurfaceGap77(inverse.MultiplyPoint3x4(pad),surface)*scale)-Skin77(side,finger);
                    if(!other&&gun&&finger==1){
                        float distance=Vector3.Distance(pad,pose.MultiplyPoint3x4(grip.trigger77));
                        float trigger=distance-Skin77(side,finger);
                        pads+=$" triggerMm={trigger*1000:F1}";
                        if(!aimed){
                            ok&=trigger>0&&Vector3.Dot(pad-side.digits[1,0].position,forward)>0;
                        }else ok&=trigger>=-.004f&&trigger<.008f;
                    }
                    pads+=$" {finger}={error*1000:F1}"; if(finger==0&&!other&&gun&&error<-.004f){Vector3 At(Vector3 w)=>inverse.MultiplyPoint3x4(w)*1000;pads+=$" thumb={At(pad):F0} joints={At(side.digits[0,0].position):F0}{At(side.digits[0,1].position):F0}{At(side.digits[0,2].position):F0} palm={At(palm):F0}";}
                    ok&=error>=-.004f&&error<.008f;
                }
                var vp=lens.WorldToViewportPoint(palm);
                bool visible=vp.z>lens.nearClipPlane&&vp.x>0&&vp.x<1&&vp.y>0&&vp.y<1;
                if(eyes){
                    ok&=visible&&padsOnScreen>=3;
                    if(!other&&!gun&&street13Swing<0)ok&=vp.x>.5f&&vp.y<.5f;
                }
                Check77(ok,label+(other?" left":" right"),$"palmAxisMm={offset*1000:F1} limitMm={limit*1000:F1} frameMm={gap*1000:F1} wristDeg={bend:F1} viewport={vp:F3} onScreen={padsOnScreen} padsMm{pads}");
            }
            Hand77(rig.right,false);
            if(support)Hand77(rig.left,true);
            if(gun&&rig==activePerson){
                var muzzle=pose.MultiplyPoint3x4(muzzle70[row]);
                var vp=lens.WorldToViewportPoint(muzzle);
                float dot=Vector3.Dot(forward,lens.transform.forward);
                float miss=Vector2.Distance(new Vector2(vp.x,vp.y),new Vector2(.5f,.5f));
                float pitchDown=Mathf.Asin(-forward.y)*Mathf.Rad2Deg;
                if(aimed){
                    Check77(dot>.98f&&vp.z>0&&miss<(eyes?.075f:.22f),label+" bore",$"dot={dot:F4} viewport={vp:F3} center={miss:F3}");
                    if(!eyes){
                        var face=lens.WorldToViewportPoint(rig.head.position);
                        var hands=lens.WorldToViewportPoint(right);
                        Check77(hands.x>face.x&&vp.x>face.x&&hands.z>face.z,label+" shoulder",$"face={face:F3} hand={hands:F3} muzzle={vp:F3}");
                    }
                }else Check77(pitchDown>=35&&pitchDown<=45,label+" ready",$"downDeg={pitchDown:F1} viewport={vp:F3}");
            }

            // Walk the imported length against the legs, torso, stock-side sleeve and ground.
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            var spanAxis=extra&&row!=14?grip.axis77.normalized:Vector3.forward;
            if(surface.Length==0)return;
            foreach(var vertex in surface){
                float span=Vector3.Dot(vertex,spanAxis);
                low=Mathf.Min(low,span);high=Mathf.Max(high,span);
            }
            var back=pose.MultiplyPoint3x4(gun&&row>8?grip.butt77:spanAxis*low);
            var tip=pose.MultiplyPoint3x4(gun?muzzle70[row]:spanAxis*high);
            // Eye offsets move the sleeves only. Measure against the actual trunk.
            var chest=eyes&&rig.named.TryGetValue("Bip01 Spine2",out var spine)?spine.position:(rig.left.upper.position+rig.right.upper.position)*.5f;
            float ground=10,body=10;
            for(int i=0;i<=32;i++){
                var p=Vector3.Lerp(back,tip,i/32f);
                var map=new Vector2(p.x,-p.z);
                ground=Mathf.Min(ground,p.y-data.Height(map)-town.WalkLift(map));
                void Clear77(Transform a,Transform b,float r){
                    body=Mathf.Min(body,Line77(p,a.position,b.position)-r*rig.WorldSize);
                }
                Clear77(rig.left.thigh,rig.left.knee,.095f);
                Clear77(rig.right.thigh,rig.right.knee,.095f);
                if(gun&&row>8){
                    Clear77(rig.right.lower,rig.right.wrist,.05f);
                    if(!eyes)body=Mathf.Min(body,Vector3.Distance(p,rig.head.position)-.083f*rig.WorldSize);
                }
                body=Mathf.Min(body,Line77(p,rig.pelvis.position,chest)-.125f*rig.WorldSize);
            }
            Check77(body>=0&&ground>=0,label+" clearance",$"bodyMm={1000*body:F1} groundMm={1000*ground:F1} length={high-low:F3}");
        }

        // A separate camera keeps the first-person pose intact and excludes the HUD and parked car.
        void Pictures77(Camera camera,CastRig rig,int row,Matrix4x4 pose,string name,bool eyes,GameObject extra=null){
            var center=pose.MultiplyPoint3x4(row==0?Vector3.zero:extra?grips77[row].right77:WeaponGrip81(row).right77);
            var layers=new System.Collections.Generic.Dictionary<GameObject,int>();
            var props=new System.Collections.Generic.List<Renderer>();
            var skins=new System.Collections.Generic.List<(SkinnedMeshRenderer skin,bool recalc)>();
            var forced=new System.Collections.Generic.List<bool>();
            void Isolate77(GameObject go){
                if(!layers.ContainsKey(go))layers.Add(go,go.layer);
                go.layer=30;
            }
            var was=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try{
                foreach(var part in rig.body.GetComponentsInChildren<Renderer>()){
                    Isolate77(part.gameObject);
                    // Tool poses can be applied after this frame's main camera has rendered.
                    if(part is SkinnedMeshRenderer skin){
                        skins.Add((skin,skin.forceMatrixRecalculationPerRender));
                        skin.forceMatrixRecalculationPerRender=true;
                    }
                }
                void Show79(Renderer part){
                    Isolate77(part.gameObject);
                    props.Add(part);forced.Add(part.forceRenderingOff);
                }
                if(extra){
                    foreach(var part in extra.GetComponentsInChildren<Renderer>())Show79(part);
                }else{
                    var primary=Prop77(rig,row,out _);
                    if(primary)Show79(primary.GetComponent<MeshRenderer>());
                    if(row!=1&&row!=7){
                        var parts=Parts116(row);
                        foreach(var filter in FindObjectsByType<MeshFilter>()){
                            if(filter==primary||!filter.TryGetComponent<MeshRenderer>(out var part)||!part.enabled)continue;
                            foreach(var piece in parts){
                                if(filter.sharedMesh!=piece.mesh)continue;
                                Vector3 expected=(pose*piece.local).GetColumn(3);
                                if((filter.transform.position-expected).sqrMagnitude<.0001f)Show79(part);
                            }
                        }
                    }
                }
                camera.useOcclusionCulling=false;
                camera.cullingMask=1<<30;camera.nearClipPlane=.015f;camera.farClipPlane=6;
                camera.backgroundColor=new Color(.37f,.41f,.46f);
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.targetTexture=rt;
                var empty=new byte[rt.width*rt.height*3];
                void Save77(string side,Vector3 eye,Quaternion rotation,float fov){
                    camera.transform.SetPositionAndRotation(eye,rotation);
                    camera.fieldOfView=fov;
                    // Compare the same view without the prop to catch a culling or pooling mistake.
                    foreach(var part in props)part.forceRenderingOff=true;
                    camera.Render();
                    RenderTexture.active=rt;
                    image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                    image.GetRawTextureData<byte>().CopyTo(empty);
                    for(int i=0;i<props.Count;i++)props[i].forceRenderingOff=forced[i];
                    camera.Render();
                    RenderTexture.active=rt;
                    image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                    image.Apply();
                    var pixels=image.GetRawTextureData<byte>();
                    int different=0;
                    for(int i=0;i<pixels.Length;i+=3){
                        if(Mathf.Abs(pixels[i]-empty[i])+Mathf.Abs(pixels[i+1]-empty[i+1])+Mathf.Abs(pixels[i+2]-empty[i+2])>40)different++;
                    }
                    bool hidden=side=="shoulder"&&!name.EndsWith("-aim",System.StringComparison.Ordinal)&&
                        row>=Arms29.FirstGun;
                    Check77(props.Count>0&&(hidden||different>=24),name+" "+side+" prop",$"parts={props.Count} pixels={different}");
                    File.WriteAllBytes(Path.Combine(guns27Shots_,"grip77-"+name+"-"+side+".png"),image.EncodeToPNG());
                }
                var axis=pose.MultiplyVector(row==0?Vector3.up:extra?grips77[row].axis77:HandAxis79(row)).normalized;
                var normal=Vector3.ProjectOnPlane(rig.body.right,axis).normalized;
                for(int sign=-1;sign<=1;sign+=2){
                    var dir=(sign*normal+.42f*rig.body.forward+.18f*Vector3.up).normalized;
                    Save77(sign<0?"left":"right",center+dir*.70f,Quaternion.LookRotation(-dir),23);
                }
                if(eyes){
                    camera.nearClipPlane=lens.nearClipPlane;
                    Save77("overview",lens.transform.position,lens.transform.rotation,lens.fieldOfView);
                }
                else{
                    var dir=(rig.body.right+.64f*rig.body.forward).normalized;
                    var chest=rig.spine.position+Vector3.up*.18f+rig.body.forward*.32f;
                    Save77("overview",chest+dir*2.6f,Quaternion.LookRotation(-dir),40);
                    if(!extra&&row>=Arms29.FirstGun){
                        Save77("front",chest+rig.body.forward*2.3f,Quaternion.LookRotation(-rig.body.forward),31);
                        if(rig==activePerson)Save77("shoulder",lens.transform.position,lens.transform.rotation,lens.fieldOfView);
                    }
                }
            }finally{
                for(int i=0;i<props.Count;i++)props[i].forceRenderingOff=forced[i];
                foreach(var entry in skins)entry.skin.forceMatrixRecalculationPerRender=entry.recalc;
                foreach(var pair in layers)pair.Key.layer=pair.Value;
                camera.targetTexture=null;RenderTexture.active=was;
                RenderTexture.ReleaseTemporary(rt);Destroy(image);
            }
        }

        IEnumerator PropsProbe77(Camera camera){
            var end=new WaitForEndOfFrame();
            void Inspect77(int row,CastRig rig,GameObject prop,string label){
                bool visible=prop&&rig!=null&&prop.activeInHierarchy&&prop.GetComponentInChildren<MeshRenderer>();
                Check77(visible,label,$"row={row} visible={(visible?1:0)}");
                if(!visible)return;
                var frame=prop.transform.localToWorldMatrix;
                Measure77(rig,row,frame,label,false,false,false,prop);
                Pictures77(camera,rig,row,frame,label,false,prop);
            }
            var rig=activePerson;
            for(int row=12;row<=14;row++){
                yield return end;
                var prop=row==12?shelter28AxeHeld:row==13?shelter28HammerHeld:shelter28SawHeld;
                string label=row==12?"shelter-ax":row==13?"shelter-hammer":"shelter-saw";
                if(prop){
                    prop.SetActive(true);
                    if(row==12)Shelter28ChopPose(1/60f,rig,prop,.45f,false,default);
                    else{
                        var dir=rig.body.forward;
                        var turn=row==13?Shelter28Turn((Vector3.up*.6f+dir*.8f).normalized,dir):Quaternion.LookRotation(dir-Vector3.up*.5f);
                        ShelterHold77(rig,prop,row,rig.right.upper.position+dir*.38f-Vector3.up*.16f,turn);
                    }
                }
                Inspect77(row,rig,prop,label+"-third");
                if(prop)prop.SetActive(false);
            }
            for(int row=15;row<=16;row++){
                Guns27Empty();
                var item=row==15?StreetKit.Item.Umbrella:StreetKit.Item.Tote;
                var person=folks[Guns27Person(player+guns27Along*4,false)];
                person.wear=1<<(int)item;person.act=Doing.None;
                for(int tick=0;tick<27;tick++)yield return end;
                yield return end;
                var wearer=person.near>=0?folkPool[person.near]:null;
                GameObject prop=null;
                if(wearer!=null)foreach(var filter in FindObjectsByType<MeshFilter>()){
                    if((filter.transform.position-wearer.right.wrist.position).sqrMagnitude>.25f||!filter.sharedMesh||
                        filter.sharedMesh.name!="Street "+item||!filter.GetComponent<MeshRenderer>().enabled)continue;
                    prop=filter.gameObject;break;
                }
                Inspect77(row,wearer,prop,row==15?"umbrella-townsperson":"tote-townsperson");
            }
            Guns27Empty();
            yield return end;
            var host=Events16Host.Live;
            if(host)for(int row=17;row<=19;row++){
                yield return end;
                var prop=host.EventProp77(row);
                var turn=rig.body.rotation;
                if(row==19)turn*=Quaternion.Euler(0,-90,0);
                var point=row==19?EventBag77(rig,turn):EventPole77(rig,0,row,turn);
                prop.transform.SetPositionAndRotation(point,turn);
                Inspect77(row,rig,prop,row==17?"sign-third":row==18?"selfie-stick-third":"bag-third");
                Destroy(prop);
            }else Check77(false,"event props","visible=0");
            yield return end;
            if(!slab14){Check77(false,"phone","visible=0");yield break;}
            slab14.gameObject.SetActive(true);
            Coop29HoldPhone(rig,walker,slab14,1,true);
            var bounds=slabMesh14.bounds;
            bool fits=Vector3.Dot(-slab14.forward,rig.head.position-slab14.position)>0;
            string gaps="";
            for(int i=0;i<5;i++){
                var local=slab14.InverseTransformPoint(Pad77(rig.right,i));
                float gap=Vector3.Distance(local,bounds.ClosestPoint(local))-Skin77(rig.right,i);
                fits&=gap>=-.004f&&gap<.008f;
                gaps+=$" {i}={gap*1000:F1}";
            }
            Check77(fits,"phone-third","padsMm"+gaps);
            Pictures77(camera,rig,0,slab14.localToWorldMatrix,"phone-third",false,slab14.gameObject);
            slab14.gameObject.SetActive(false);
        }

        IEnumerator GripProbe77(){
            guns27Shots_??=Application.persistentDataPath;
            Directory.CreateDirectory(guns27Shots_);
            Valley.RequestHour(13,true);
            var rate=Time.captureFramerate;
            Time.captureFramerate=60;
            var camera=new GameObject("Grip close-up").AddComponent<Camera>();
            camera.enabled=false;
            for(int i=-1;i<=1;i+=2){
                var light=new GameObject("Grip fill").AddComponent<Light>();
                light.transform.SetParent(camera.transform,false);
                light.transform.localPosition=new Vector3(.45f*i,.23f,.2f);
                light.type=LightType.Point;light.range=4;light.intensity=3.5f;
                light.cullingMask=1<<30;light.shadows=LightShadows.None;
            }
            var end=new WaitForEndOfFrame();
            float limit=Time.realtimeSinceStartup+390;
            arms30NoScope=true;
            Arms30Clear();
            for(int row=1;row<Arms29.Count;row++)for(int view=0;view<2;view++){
                if(Time.realtimeSinceStartup>limit){
                    Check77(false,"time limit",$"row={row} view={view}");
                    Destroy(camera.gameObject);
                    onFootView=false;arms30NoScope=false;
                    Time.captureFramerate=rate;
                    yield break;
                }
                var spec=Arms29.Rows[row];
                bool eyes=view==1,gun=row>=Arms29.FirstGun;
                string name=spec.hud.ToLowerInvariant().Replace(' ','-')+(eyes?"-first":"-third");
                Guns27Stand();Guns27NoCars();onFootView=eyes;
                for(int tick=0;tick<18;tick++)yield return end;
                Arms29Give(row,spec.most);Arms29Draw(row);
                // The long handle can still be rising after the draw finishes.
                int settle=eyes&&!gun&&WeaponGrip81(row).leftRadius77>0?60:40;
                for(int tick=0;tick<settle;tick++)yield return end;
                var filter=Prop77(activePerson,row,out var local);
                Check77(filter&&arms29Held==row,name+" drawn",$"row={arms29Held} mesh={(filter?1:0)}");
                if(!filter)continue;
                Matrix4x4 Pose77()=>filter.transform.localToWorldMatrix*local.inverse;
                var frame=Pose77();
                Measure77(activePerson,row,frame,name+" stand",false,false,eyes);
                Pictures77(camera,activePerson,row,frame,name,eyes);
                var previous=walker.InverseTransformPoint(frame.MultiplyPoint3x4(WeaponGrip81(row).right77));
                var beforeLeft=walker.InverseTransformPoint(activePerson.left.wrist.position);
                var renderer=filter.GetComponent<MeshRenderer>();
                int missing=0;
                float jump=0,leftJump=0,elbowJump=0;
                var prevR=walker.InverseTransformPoint(activePerson.right.lower.position);
                var prevL=walker.InverseTransformPoint(activePerson.left.lower.position);
                int sampledRow=row,peakFrame=-1,peakRow=0;
                float peakRatio=0,lensStep=0,lensAngle=0;
                var priorEye=walker.InverseTransformPoint(lens.transform.position);
                var priorLook=Quaternion.Inverse(walker.rotation)*lens.transform.rotation;
                void Sample77(){
                    if(!renderer.enabled||renderer.forceRenderingOff||!renderer.gameObject.activeInHierarchy)missing++;
                    var current=walker.InverseTransformPoint(Pose77().MultiplyPoint3x4(WeaponGrip81(sampledRow).right77));
                    var nowLeft=walker.InverseTransformPoint(activePerson.left.wrist.position);
                    jump=Mathf.Max(jump,Vector3.Distance(previous,current));
                    leftJump=Mathf.Max(leftJump,Vector3.Distance(beforeLeft,nowLeft));
                    var er=walker.InverseTransformPoint(activePerson.right.lower.position);
                    var el=walker.InverseTransformPoint(activePerson.left.lower.position);
                    elbowJump=Mathf.Max(elbowJump,Vector3.Distance(prevR,er));
                    if(WeaponGrip81(sampledRow).leftRadius77>0)elbowJump=Mathf.Max(elbowJump,Vector3.Distance(prevL,el));
                    if(row==10){
                        var eye=walker.InverseTransformPoint(lens.transform.position);
                        var look=Quaternion.Inverse(walker.rotation)*lens.transform.rotation;
                        float ratio=Mathf.Max(Mathf.Max(jump,leftJump)/.06f,elbowJump/.04f);
                        if(ratio>peakRatio){
                            peakRatio=ratio;peakFrame=Time.frameCount;peakRow=sampledRow;
                            lensStep=Vector3.Distance(priorEye,eye);
                            lensAngle=Quaternion.Angle(priorLook,look);
                        }
                        priorEye=eye;priorLook=look;
                    }
                    prevR=er;prevL=el;
                    previous=current;beforeLeft=nowLeft;
                }
                castHeld.Add(Key.W);
                for(int phase=0;phase<3;phase++){
                    if(phase==1)castHeld.Add(Key.LeftShift);
                    if(phase==2)castHeld.Clear();
                    for(int n=0;n<42;n++){yield return end;Sample77();}
                    string action=phase==0?" walk":phase==1?" run":" stop";
                    float speed77=m10Vel.magnitude;
                    Check77(phase==0?speed77>.3f&&speed77<2.8f:phase==1?speed77>2.8f:speed77<.3f,
                        name+action+" speed",$"mps={speed77:F2}");
                    Measure77(activePerson,row,Pose77(),name+action,false,phase==1,eyes);
                }
                if(gun){
                    Guns27Buttons(true,false);
                    for(int n=0;n<42;n++){yield return end;Sample77();}
                    Check77(guns27Aiming,name+" raised",$"aim={arms29Aimed:F2}");
                    Measure77(activePerson,row,Pose77(),name+" aim",true,false,eyes);
                    Pictures77(camera,activePerson,row,Pose77(),name+"-aim",eyes);
                    Guns27Buttons(false,false);
                    for(int n=0;n<24;n++){yield return end;Sample77();}
                }else{
                    castTaps.Add(Key.Z);
                    bool seen=false;
                    for(int n=0;n<90;n++){
                        yield return end;Sample77();castTaps.Remove(Key.Z);
                        if(street13Swing<0){if(seen)break;continue;}
                        if(seen||street13Swing<spec.lands)continue;
                        seen=true;
                        Measure77(activePerson,row,Pose77(),name+" swing",false,false,eyes);
                        Pictures77(camera,activePerson,row,Pose77(),name+"-swing",eyes);
                    }
                    Check77(seen,name+" swung",$"contact={spec.lands:F3}");
                }
                Check77(elbowJump<=.04f&&jump<.06f&&(WeaponGrip81(row).leftRadius77<=0||leftJump<.06f)&&missing==0,name+" transitions",
                    $"maxMm={1000*jump:F1} leftMm={1000*leftJump:F1} elbowMm={1000*elbowJump:F1} hiddenFrames={missing} hz=60");
                if(row==10){
                    // Follow the actual pooled renderer across both changes, including the first frame.
                    jump=leftJump=elbowJump=peakRatio=0;missing=0;peakFrame=-1;peakRow=0;
                    for(int swap=0;swap<2;swap++){
                        sampledRow=swap==0?7:10;
                        Arms29Draw(sampledRow);
                        yield return end;
                        filter=Prop77(activePerson,sampledRow,out local);
                        if(!filter){missing++;break;}
                        renderer=filter.GetComponent<MeshRenderer>();
                        Sample77();
                        for(int n=1;n<24;n++){yield return end;Sample77();}
                    }
                    Check77(elbowJump<=.04f&&jump<.06f&&leftJump<.06f&&missing==0,name+" swap",
                        $"maxMm={1000*jump:F1} leftMm={1000*leftJump:F1} elbowMm={1000*elbowJump:F1} hiddenFrames={missing} hz=60 frame={peakFrame} swap={(peakRow==7?"rifle-pistol":"pistol-rifle")} lensMm={1000*lensStep:F1} lensDeg={lensAngle:F1}");
                }
                Arms29Draw(0);
            }
            onFootView=false;arms30NoScope=false;
            Guns27Empty();Guns27Stand();
            for(int tick=0;tick<36;tick++)yield return end;
            void Actor77(CastRig rig,int row,string label){
                if(rig==null){Check77(false,label,"rig=0");return;}
                var filter=Prop77(rig,row,out var local);
                Check77(filter,label+" visible",$"row={row} mesh={(filter?1:0)}");
                if(!filter)return;
                var pose=filter.transform.localToWorldMatrix*local.inverse;
                Measure77(rig,row,pose,label,true,false,false);
                Pictures77(camera,rig,row,pose,label,false);
            }
            var officer=Guns27Cop(0,player+guns27Along*9);
            for(int i=0;i<72;i++){street13Stars=4;Guns27NoCars();officer.arrest=0;yield return end;}
            Actor77(officer.guns27Drawn?officer.rig:null,7,"pistol-officer");
            Guns27Empty();Guns27Stand();
            int slot=Guns27Person(player+guns27Along*5,true);
            var person=folks[slot];
            guns27Shooter=new Guns27Armed{slot=slot,id=person.id,state=3,shots=3};
            for(int tick=0;tick<30;tick++)yield return end;
            yield return end;
            Actor77(person.near>=0?folkPool[person.near]:null,7,"pistol-townsperson");
            Guns27Empty();
            var peer=new CastRig(1,null);
            peer.body.SetPositionAndRotation(walker.position+walker.forward*3,walker.rotation);
            peer.body.gameObject.SetActive(true);
            var packet=new Coop29Pose{pose=5,phase=255,held=Arms29.Rows[10].wire,aim=90};
            for(int i=0;i<24;i++){
                yield return end;
                peer.idle.Apply(i/60f);
                Coop29WeaponPeer(packet,peer,1);
                coop16KnifeProps.Finish();
            }
            Actor77(peer,10,"rifle-friend");
            Destroy(peer.body.gameObject);
            yield return PropsProbe77(camera);
            Destroy(camera.gameObject);
            Time.captureFramerate=rate;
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
            if(Valley.Has("-bat132Probe")){
                yield return Bat132Probe();
                Debug.Log($"AMHERST bat132 probe finished, {arms30Fails} failed");
                Application.Quit(arms30Fails==0?0:3);
                yield break;
            }
            if(Valley.Has("-grip77Probe")){
                yield return GripProbe77();
                Debug.Log($"AMHERST grip77 probe finished, {arms30Fails} failed");
                Application.Quit(arms30Fails==0?0:3);
                yield break;
            }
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
            Arms30Check(wheelSeen70==(1<<Arms29.Count)-2,"wheel reaches all weapons",$"seen={wheelSeen70}");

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
            Arms30Check(arms29Own==(1<<1|1<<Arms29.SpecialTown84)&&arms29Rounds[7]+arms29Rounds[10]==0,"arrest takes all but the knife and the one-off rifle",$"own={arms29Own}");
            Knife20Load(store);Guns27Load(store);
            yield return Arms30Range();
            StreetSetStars(1);heat21Gave=true;heat21HadBat=false;Street13Begin(2);
            yield return Guns27Wait(Street13OutcomeTime+1);
            Arms30Check(arms29Own==(own&(0x7E|1<<Arms29.SpecialTown84)),"giving up: the tools and the one-off rifle stay, the guns go",$"own={arms29Own} want={own&(0x7E|1<<Arms29.SpecialTown84)}");

            host.Heat21Pad(false);
            Debug.Log($"AMHERST arms30 probe finished, {arms30Fails} failed");
            Application.Quit(arms30Fails==0?0:3);
        }
    }
    public sealed partial class Events16Host
    {
        internal GameObject EventProp77(int row){
            if(row==17&&!Events20ProtestSignsReady)Events20BuildProtestSigns(0);
            var prop=new GameObject("Grip event prop");
            prop.AddComponent<MeshFilter>().sharedMesh=row==17?events20SignMesh:row==18?events20PhoneMesh:events16Bag;
            prop.AddComponent<MeshRenderer>().sharedMaterials=row==17?new[]{events20SignMat[0],events16Wood}:
                row==18?new[]{events20PhoneMat}:new[]{events16Leather,events16Strap};
            return prop;
        }
    }
}
#endif
