using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static Amherst.WorldData;
using Object=UnityEngine.Object;

// Special folding knife weapon won once from the rare mugger easter egg.
// Drawn/put away on foot with H (keyboard) or D-pad down (gamepad). Saved in Valley.Store.
namespace Amherst
{
    // A frame's props belong to one producer. Reuse its renderers and hide the unused tail.
    internal sealed class Street20Props
    {
        readonly List<(MeshFilter filter,MeshRenderer renderer,Material first,Material second)> slots=new();
        int used,visible;

        internal void Put(Mesh mesh,Material first,Matrix4x4 pose,Material second=null,bool cast=false,bool receive=true){
            if(!mesh||!first)return;
            if(used==slots.Count){
                var go=new GameObject("Street prop");
                slots.Add((go.AddComponent<MeshFilter>(),go.AddComponent<MeshRenderer>().Unbounced(),null,null));
            }
            var slot=slots[used];
            if(slot.filter.sharedMesh!=mesh)slot.filter.sharedMesh=mesh;
            if(slot.first!=first||slot.second!=second){
                slot.renderer.sharedMaterials=second?new[]{first,second}:new[]{first};
                slots[used]=(slot.filter,slot.renderer,first,second);
            }
            slot.renderer.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
            slot.renderer.receiveShadows=receive;
            var tr=slot.filter.transform;
            tr.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);
            tr.localScale=pose.lossyScale;
            if(used>=visible)slot.renderer.enabled=true;
            used++;
        }
        internal int Pending=>used;
        internal void Finish(){
            for(int i=used;i<visible;i++)if(slots[i].renderer)slots[i].renderer.enabled=false;   // gone already when the game closes
            visible=used;
            used=0;
        }
        internal void Dispose(){
            foreach(var slot in slots)if(slot.filter)Object.Destroy(slot.filter.gameObject);
            slots.Clear();
            used=visible=0;
        }
    }

    public sealed partial class Homecoming
    {
        internal const float Knife20Reach=1.5f;
        internal const float Knife20SlashTime=.24f;
        internal const float Knife20SlashAt=.09f;
        internal const int Knife20Strength=3;

        struct Knife20Puff
        {
            public bool on;
            public byte kind;          // 0 dark red (slash), 1 orange (pumpkin), 2 pale (tire air)
            public Vector3 pos,vel;
            public float age,life,size;
        }

#if AMHERST_TESTS
        internal bool knife20ProbeOff;
#endif
        bool knife20Ready;
        float knife20FearClock;
        Transform knife20NoHead;
        readonly Street20Props knife20Props=new();
        Mesh knife20Mesh,knife20PuffMesh,knife20GlintMesh;
        Material knife20Brass,knife20Steel,knife20PuffMat,knife20OrangeMat,knife20AirMat,knife20GlintMat;
        AudioSource knife20Audio;
        AudioClip knife20ClickClip,knife20SlashClip,knife20HissClip,knife20PopClip;
        readonly Knife20Puff[] knife20Puffs=new Knife20Puff[24];
        readonly Dictionary<Vector2Int,byte> knife20FlatMask=new Dictionary<Vector2Int,byte>(32);
        readonly Dictionary<Vector2Int,Matrix4x4> knife20FlatBase=new Dictionary<Vector2Int,Matrix4x4>(32);
        byte knife20OwnFlat;
#if AMHERST_TESTS
        internal int knife20FlatsDone,knife20PumpkinsPopped,knife20RedBursts;
#endif

        internal bool Knife20Off=>Valley.Failed("knife20")
#if AMHERST_TESTS
            ||knife20ProbeOff
#endif
            ;
        internal bool Knife20Owned=>knife20Owned&&!Knife20Off;
        internal bool Knife20Drawn=>Coop29Guest!=null?(Coop29Guest.pose.held==1||(Coop29Guest.flags&F16Knife)!=0):knife20Owned&&knife20Drawn&&!Knife20Off;
        internal bool Knife20Slashing=>Knife20Drawn&&street13Swing>=0;
#if AMHERST_TESTS
        internal Mesh Knife20Mesh=>knife20Mesh;
#endif

        // ------------------------------------------------------------ lifecycle & save
        void Knife20Start(){
            if(knife20Ready)return;
            knife20Ready=true;
            knife20Mesh=Knife20BuildMesh();
            knife20PuffMesh=Knife20BuildPuffMesh();
            knife20GlintMesh=Knife20BuildGlintMesh();

            knife20Brass=Valley.NewMaterial("Lit");
            if(knife20Brass!=null){
                knife20Brass.SetColor("_BaseColor",new Color(.76f,.59f,.23f));
                knife20Brass.SetFloat("_Metallic",.85f);
                knife20Brass.SetFloat("_Smoothness",.74f);
            }
            knife20Steel=Valley.NewMaterial("Lit");
            if(knife20Steel!=null){
                knife20Steel.SetColor("_BaseColor",new Color(.78f,.81f,.84f));
                knife20Steel.SetFloat("_Metallic",.92f);
                knife20Steel.SetFloat("_Smoothness",.88f);
            }
            knife20PuffMat=Valley.NewMaterial("Lit");
            if(knife20PuffMat!=null){
                knife20PuffMat.SetColor("_BaseColor",new Color(.36f,.03f,.03f));
                knife20PuffMat.SetFloat("_Smoothness",.12f);
            }
            knife20OrangeMat=Valley.NewMaterial("Lit");
            if(knife20OrangeMat!=null){
                knife20OrangeMat.SetColor("_BaseColor",new Color(.86f,.42f,.08f));
                knife20OrangeMat.SetFloat("_Smoothness",.22f);
            }
            knife20AirMat=Valley.NewMaterial("Lit");
            if(knife20AirMat!=null){
                knife20AirMat.SetColor("_BaseColor",new Color(.84f,.86f,.88f));
                knife20AirMat.SetFloat("_Smoothness",.1f);
            }
            knife20GlintMat=Valley.NewMaterial("LitEmissive");
            if(knife20GlintMat!=null){
                knife20GlintMat.SetColor("_BaseColor",new Color(1,.94f,.72f));
                LitGlow.Set(knife20GlintMat,new Color(1,.9f,.6f)*1200f);
            }

            var go=new GameObject("Knife20 audio");
            knife20Audio=go.AddComponent<AudioSource>();
            knife20Audio.playOnAwake=false;knife20Audio.spatialBlend=1;
            knife20Audio.minDistance=2;knife20Audio.maxDistance=28;
            knife20Audio.rolloffMode=AudioRolloffMode.Linear;
            knife20ClickClip=Knife20MakeClick();
            knife20SlashClip=Knife20MakeSlash();
            knife20HissClip=Knife20MakeHiss();
            knife20PopClip=Knife20MakePop();
        }

        void Knife20Dispose(){
            knife20Props.Dispose();
            knife20Ready=false;
            knife20Drawn=false;
            knife20OwnFlat=0;
            knife20FlatMask.Clear();
            knife20FlatBase.Clear();
            Array.Clear(knife20Puffs,0,knife20Puffs.Length);
            if(knife20Mesh){Destroy(knife20Mesh);knife20Mesh=null;}
            if(knife20PuffMesh){Destroy(knife20PuffMesh);knife20PuffMesh=null;}
            if(knife20GlintMesh){Destroy(knife20GlintMesh);knife20GlintMesh=null;}
            if(knife20Brass){Destroy(knife20Brass);knife20Brass=null;}
            if(knife20Steel){Destroy(knife20Steel);knife20Steel=null;}
            if(knife20PuffMat){Destroy(knife20PuffMat);knife20PuffMat=null;}
            if(knife20OrangeMat){Destroy(knife20OrangeMat);knife20OrangeMat=null;}
            if(knife20AirMat){Destroy(knife20AirMat);knife20AirMat=null;}
            if(knife20GlintMat){Destroy(knife20GlintMat);knife20GlintMat=null;}
            if(knife20ClickClip){Destroy(knife20ClickClip);knife20ClickClip=null;}
            if(knife20SlashClip){Destroy(knife20SlashClip);knife20SlashClip=null;}
            if(knife20HissClip){Destroy(knife20HissClip);knife20HissClip=null;}
            if(knife20PopClip){Destroy(knife20PopClip);knife20PopClip=null;}
            if(knife20Audio){Destroy(knife20Audio.gameObject);knife20Audio=null;}
        }

        internal void Knife20Save(Valley.Store store){
            if(store==null)return;
            store.SetBool("knife20.owned",knife20Owned);
            int held=Events16Host.Live!=null?Events16Host.Live.Mugger20StolenNow:0;
            if(held>0)store.SetInt(Street13CashKey,(int)System.Math.Clamp((long)StreetCash+held,0,999999999));
        }
        internal void Knife20Load(Valley.Store store){
            knife20Owned=store!=null&&store.GetBool("knife20.owned",false);
            knife20Drawn=false;
        }
        internal void Knife20Give(){
            if(Knife20Off)return;
            int held=arms29Held;
            if(!Arms29Give(1,0))return;
            if(held==0)arms29Held=0;          // taken, not drawn
            if(!Valley.Testing)Save();
        }
#if AMHERST_TESTS
        internal void Knife20SetOwned(bool owned){
            knife20Owned=owned;
            if(!owned)knife20Drawn=false;
        }
        internal void Knife20SetDrawn(bool drawn){
            knife20Drawn=drawn&&knife20Owned&&!Knife20Off;
            if(knife20Drawn)street13Bat=false;
        }
#endif
        internal void Knife20Sheath(){arms29Held=0;Guns27Holster();}
#if AMHERST_TESTS
        internal float Knife20PunchDuration=>Street13PunchTime;

        // Probe helper: place a witnessed victim (or active attacker) 1.1 m ahead and slash with the knife.
        internal bool Knife20ProbeSlashFolk(bool attacker,out bool knockedDown,out int starsAfter){
            knockedDown=false;starsAfter=street13Stars;
            if(!folkReady)return false;
            Street13FightClear();
            var face=Direction(bodyAngle);
            for(int i=0;i<folks.Length;i++)if(folks[i].alive&&(folks[i].map-player).sqrMagnitude<64f)FolkRemove(i);
            int a=FolkSlot();
            if(a<0)return false;
            var victim=FolkMake(a,player+face*1.1f,bodyAngle+Mathf.PI);
            victim.pinned=true;victim.jogger=false;
            if(attacker)Street13Fighter(a,victim);
            int b=FolkSlot();
            if(b>=0){var witness=FolkMake(b,player-face*8f,bodyAngle);witness.pinned=true;}
            int id=victim.id;
            Knife20Land(face);
            knockedDown=victim.alive&&victim.id==id&&(victim.rag!=null||victim.flee>0f);
            starsAfter=street13Stars;
            return true;
        }
#endif

        // ------------------------------------------------------------ draw/sheath & fear tick
        bool Knife20CanHold{
            get{
                if(Knife20Off||!knife20Owned||!Feet13)return false;
                if(Move10Limp||Move10Busy||inspecting||aboard14||Coop16Riding||TriumphRiding)return false;
                if(up14||Valley.Page!=0||cleanFrame||street13Outcome!=0)return false;
                if(Shops15Host.Pad16MenuUp||Homes16Host.Pad16MenuUp)return false;
                if(Skills16InWater||Valley.OnSurface==Valley.Ground.Water)return false;
                return true;
            }
        }

        bool Knife20Pressed(){
            if(Coop16Mask(Actions.Legacy(Cmd.Knife)))return false;
#if AMHERST_TESTS
            if(testing&&castTaps.Contains(Key.H))return true;
#endif
            return ((!testing||guns27Raw)&&Actions.Tap(Cmd.Knife))||(Pad16.On&&Pad16.Host.PadTap(Cmd.Knife));
        }

        void Knife20Tick(float dt){
            if(!knife20Ready)Knife20Start();
            knife20OwnFlat=walking&&!street13Other?(byte)(Wreck31Current?.Flats??0):(byte)0;
            if(!Knife20CanHold){
                knife20Drawn=false;
            }
            if(Knife20Drawn&&Feet13){
                knife20FearClock-=dt;
                if(knife20FearClock<=0){
                    knife20FearClock=.25f;
                    Knife20ScareFolk();
                }
            }
            // Advance puff particles.
            for(int i=0;i<knife20Puffs.Length;i++){
                if(!knife20Puffs[i].on)continue;
                knife20Puffs[i].age+=dt;
                if(knife20Puffs[i].age>=knife20Puffs[i].life){knife20Puffs[i].on=false;continue;}
                knife20Puffs[i].pos+=knife20Puffs[i].vel*dt;
                knife20Puffs[i].vel*=Mathf.Max(0,1-dt*4.5f);
                if(knife20Puffs[i].kind==1)knife20Puffs[i].vel.y-=5.5f*dt;
            }
        }

        bool Knife20IsFighter(int slot,int folkId){
            for(int i=0;i<street13People.Length;i++)
                if(street13People[i].mode==3&&street13People[i].slot==slot&&street13People[i].id==folkId)return true;
            return false;
        }

        void Knife20ScareFolk(float radius=9.5f){
            if(!Coop29OwnCrowd)return;
            if(!folkReady)return;
            float r2=radius*radius;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null||f.state==FolkState.Sitting||f.flee>.5f||Factions28Member(f))continue;
                var away=f.map-player;
                if(away.sqrMagnitude>r2)continue;
                if(Knife20IsFighter(i,f.id))continue;
                // Somebody already calling the police stays on the phone until the knife is right beside them.
                if(away.sqrMagnitude>4*4&&Heat21OnPhone(f))continue;
                Street13Flee(f,away,player);
            }
        }

        // ------------------------------------------------------------ slash combat & tricks
        internal int Knife20Target(Vector2 dir){
            if(!folkReady)return -1;
            float best=Knife20Reach*Knife20Reach;int found=-1;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||Guns27Dead(f)||f.rag!=null||f.state==FolkState.Sitting&&!Factions28Member(f))continue;
                var rel=f.map-player;
                float d=rel.sqrMagnitude;
                if(d<best&&Vector2.Dot(rel.normalized,dir)>.15f){best=d;found=i;}
            }
            return found;
        }

        // Called from Street13Land when Knife20Drawn is true.
        internal void Knife20Land(Vector2 dir){
            Vector3 handAt=walker?walker.position+Vector3.up*1.15f:data.World(player,1.15f);
            if(coop16PoliceFor<=0)Knife20Play(knife20SlashClip,handAt,.65f);
            // 1. Mugger (self-defence: zero stars, 3x strength).
            var host=Events16Host.Live;
            if(coop16PoliceFor<=0&&host!=null&&host.Mugger20OnPlayerHit(this,dir,true,Knife20Strength,out var mugAt)){
                Street13Thump(mugAt);
                if(coop16PoliceFor<=0)Knife20EmitPuffs(data.World(mugAt,town.WalkLift(mugAt)+1.15f),0,5);
                return;
            }
            // 2. Police officer within knife reach (armed attack: +1 star over punch).
            foreach(var o in street13Officers){
                if(o==null||!o.on||o.rag!=null)continue;
                var rel=o.map-player;
                if(rel.sqrMagnitude>Knife20Reach*Knife20Reach||Vector2.Dot(rel.normalized,dir)<.15f)continue;
                if(coop16PoliceFor<=0)Knife20EmitPuffs(data.World(o.map,town.WalkLift(o.map)+1.15f),0,5);
                if(Fight30ReportOfficer(o,3,dir))return;
                Coop29StrikeOfficer(o,1,3,dir);
                return;
            }
            // 3. Passer-by or fighter within 1.5 m.
            int idx=Knife20Target(dir);
            if(Coop29Swing(dir,3,Knife20Reach,idx))return;
            if(idx>=0){
                var f=folks[idx];
                if(Factions28Blow(idx,Faction28Hit.Knife,dir))return;
                if(coop16PoliceFor<=0)Knife20EmitPuffs(data.World(f.map,town.WalkLift(f.map)+1.15f),0,5);
                if(Coop29Melee(f,3,dir))return;
                Coop29Knife(idx,dir);
                return;
            }
            if(idx<0&&Factions28Miss(dir))return;
            // 4. Special tricks: parked car tires and pumpkins.
            if(coop16PoliceFor<=0)Knife20TryTrick(dir);
        }

        void Coop29Knife(int idx,Vector2 dir){
            var f=folks[idx];
            if(Fight30Protected(idx,f,false))return;
            int r=Street13Record(idx,f);
            if(r>=0){
                var p=street13People[r];
                bool attackingMe=p.mode==3&&p.foe==Coop29Actor;
                p.foe=Coop29Actor;
                p.hits+=Knife20Strength;
                street13Counted[idx]=f.id;
                Street13Thump(f.map);
                var push=new Vector3(dir.x,0,-dir.y)*3.8f*(coop16PoliceFor>0?1:Skills16.PunchBoost)+Vector3.up*.85f;
                if(Guns27Harm(idx,Guns27Knife,true,push))return;
                f.pinned=false;
                if((Rag10On||coop16ServerOn)&&Rag10Hit(idx,push,3)){p.mode=2;p.clock=0;p.hits=0;Street13Leaves(f.map,idx,f);}
                else{p.mode=0;Street13Flee(f,f.map-player,player);}
                street13People[r]=p;
                // Armed attack: one star more than a punch. People attacking you do not count.
                if(!attackingMe)Street13Crime(Street13HeatPunch+1f,2,f.id);
                return;
            }
        }

        internal bool Knife20TryTrick(Vector2 dir){
            if(Knife20TryFlatTire(dir))return true;
            if(Knife20TryPopPumpkin(dir))return true;
            return false;
        }

        // ---- parked car tire flattening
        internal const int Knife20FlatCap=128;
        internal static Vector2Int Knife20CarKey(Vector2 map)=>Coop16CarKey(map);

        internal static bool Knife20SamePose(in Matrix4x4 a,in Matrix4x4 b){
            return Mathf.Abs(a.m03-b.m03)+Mathf.Abs(a.m13-b.m13)+Mathf.Abs(a.m23-b.m23)<.005f
                &&Mathf.Abs(a.m01-b.m01)+Mathf.Abs(a.m11-b.m11)+Mathf.Abs(a.m21-b.m21)<.005f;
        }

        // If a streamed-out car rebuilt upright, its pose equals flatBase: drop the stale mask.
        internal static byte Knife20LiveMask(Dictionary<Vector2Int,byte> flatMask,Dictionary<Vector2Int,Matrix4x4> flatBase,Vector2Int key,in Matrix4x4 pose){
            if(!flatMask.TryGetValue(key,out byte mask)||mask==0)return 0;
            if(flatBase.TryGetValue(key,out var basePose)&&Knife20SamePose(pose,basePose)){
                flatMask.Remove(key);
                flatBase.Remove(key);
                return 0;
            }
            return mask;
        }

        internal static void Knife20StoreFlat(Dictionary<Vector2Int,byte> flatMask,Dictionary<Vector2Int,Matrix4x4> flatBase,Vector2Int key,byte mask,in Matrix4x4 pose){
            if(!flatBase.ContainsKey(key)){
                if(flatMask.Count>=Knife20FlatCap){flatMask.Clear();flatBase.Clear();}
                flatBase[key]=pose;
            }
            flatMask[key]=mask;
        }

        // 0=FL, 1=FR, 2=RL, 3=RR. Tilts the car down toward the flattened corners.
        internal static Matrix4x4 Knife20TiltPose(Matrix4x4 basePose,byte mask){
            if(mask==0)return basePose;
            int fl=(mask&1)!=0?1:0,fr=(mask&2)!=0?1:0,rl=(mask&4)!=0?1:0,rr=(mask&8)!=0?1:0;
            int left=fl+rl,right=fr+rr,front=fl+fr,rear=rl+rr,count=left+right;
            float dropY=-.02f*Mathf.Min(count,2)-.01f*Mathf.Max(0,count-2);
            float rollDeg=(left-right)*2.4f;         // positive Z roll tilts left (-X) down
            float pitchDeg=(front-rear)*1.5f;        // positive X pitch tilts nose (+Z) down
            var pos=new Vector3(basePose.m03,basePose.m13+dropY,basePose.m23);
            var rot=Quaternion.LookRotation(new Vector3(basePose.m02,basePose.m12,basePose.m22),
                new Vector3(basePose.m01,basePose.m11,basePose.m21));
            var scale=new Vector3(basePose.GetColumn(0).magnitude,basePose.GetColumn(1).magnitude,basePose.GetColumn(2).magnitude);
            return Matrix4x4.TRS(pos,rot*Quaternion.Euler(pitchDeg,0,rollDeg),scale);
        }

        // Returns closest unflattened corner (0..3) within reach of slash point.
        internal static int Knife20HitWheel(Vector2 playerAt,Vector2 dir,Vector2 carMap,Vector2 forward,float length,float width,byte existingMask,float reach,out Vector2 wheelMap){
            wheelMap=carMap;
            var right=new Vector2(-forward.y,forward.x);      // x east, y south: the car's own +X
            var tip=playerAt+dir*.65f;
            float best=reach*reach;int found=-1;
            float hx=width*.46f,hz=length*.33f;
            for(int c=0;c<4;c++){
                if((existingMask&(1<<c))!=0)continue;
                float sx=(c&1)==0?-hx:hx;
                float sz=c<2?hz:-hz;
                var w=carMap+forward*sz+right*sx;
                float d=(w-tip).sqrMagnitude;
                if(d<best){best=d;found=c;wheelMap=w;}
            }
            return found;
        }

        byte Knife20Flats(Vector2 map,in Matrix4x4 pose)=>
            knife20FlatMask.Count==0?(byte)0:Knife20LiveMask(knife20FlatMask,knife20FlatBase,Knife20CarKey(map),pose);

        bool Knife20TryFlatTire(Vector2 dir)=>Knife20TryFlatTireAt(player,dir,Knife20Reach+.25f);
        bool Knife20TryFlatTireAt(Vector2 from,Vector2 dir,float reach){
            // A. Kerbside parked cars (parkedNear + parkedCells + street13Left).
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                if((s.map-from).sqrMagnitude>25f)continue;
                var key=Knife20CarKey(s.map);
                byte mask=Knife20LiveMask(knife20FlatMask,knife20FlatBase,key,s.pose);
                int corner=Knife20HitWheel(from,dir,s.map,s.forward,s.length,s.width,mask,reach,out var wMap);
                if(corner<0)continue;
                byte next=(byte)(mask|(1<<corner));
                Knife20StoreFlat(knife20FlatMask,knife20FlatBase,key,next,s.pose);
                var tilted=Knife20TiltPose(knife20FlatBase[key],next);
                s.pose=tilted;
                parkedNear[i]=s;
                if(parkedCells.TryGetValue(WorldData.Cell(s.map),out var list)){
                    for(int k=0;k<list.Count;k++)if((list[k].map-s.map).sqrMagnitude<.02f){var c=list[k];c.pose=tilted;list[k]=c;break;}
                }
                for(int k=0;k<street13Left.Count;k++)if((street13Left[k].map-s.map).sqrMagnitude<.02f){var c=street13Left[k];c.pose=tilted;street13Left[k]=c;break;}
                if(coop16On)Coop29Ask(Coop29Tyre,3,0,s.map,next,null);else Wreck31Slash(s.map,next);
                Knife20OnTireFlat(wMap);
                return true;
            }
            // B. Parking lot cars (Lots10).
            if(town!=null&&town.lots10!=null){
                for(int i=0;i<town.lots10Near.Count;i++){
                    var lot=town.lots10Near[i];
                    if(lot.gone||(lot.map-from).sqrMagnitude>25f)continue;
                    var key=Knife20CarKey(lot.map);
                    byte mask=Knife20LiveMask(knife20FlatMask,knife20FlatBase,key,lot.pose);
                    int corner=Knife20HitWheel(from,dir,lot.map,lot.forward,lot.length,lot.width,mask,reach,out var wMap);
                    if(corner<0)continue;
                    byte next=(byte)(mask|(1<<corner));
                    Knife20StoreFlat(knife20FlatMask,knife20FlatBase,key,next,lot.pose);
                    var tilted=Knife20TiltPose(knife20FlatBase[key],next);
                    var delta=tilted*lot.pose.inverse;
                    lot.pose=tilted;
                    if(lot.wheels!=null)for(int w=0;w<lot.wheels.Length;w++)lot.wheels[w]=delta*lot.wheels[w];
                    town.Knife20LotStale();
                    if(coop16On)Coop29Ask(Coop29Tyre,3,0,lot.map,next,null);else Wreck31Slash(lot.map,next);
                    Knife20OnTireFlat(wMap);
                    return true;
                }
            }
            // C. Map-baked parked cars.
            if(town!=null&&town.Knife20FlatMapCar(from,dir,reach,knife20FlatMask,knife20FlatBase,out var mapWheel,out var center,out var flats)){
                if(coop16On)Coop29Ask(Coop29Tyre,3,0,center,flats,null);else Wreck31Slash(center,flats);
                Knife20OnTireFlat(mapWheel);
                return true;
            }
            // D. Player's own parked car.
            if(walking&&!street13Other&&(parked-from).sqrMagnitude<25f){
                var fwd=Direction(parkedHeading);
                int corner=Knife20HitWheel(from,dir,parked,fwd,touring?4.32f:4.09f,touring?1.93f:1.98f,knife20OwnFlat,reach,out var wMap);
                if(corner>=0){
                    knife20OwnFlat=(byte)(knife20OwnFlat|(1<<corner));
                    if(coop16On)Coop29Ask(Coop29Tyre,3,0,parked,knife20OwnFlat,null);else Wreck31Slash(parked,knife20OwnFlat);
                    Knife20OnTireFlat(wMap);
                    return true;
                }
            }
            return false;
        }

        void Coop29Flat(Vector2 map,byte mask){
            if(mask==0)return;
            var key=Knife20CarKey(map);
            if(walking&&!street13Other&&Knife20CarKey(parked)==key)knife20OwnFlat|=mask;
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                if(Knife20CarKey(s.map)!=key)continue;
                if((Knife20Flats(map,s.pose)&mask)==mask)return;
                Knife20StoreFlat(knife20FlatMask,knife20FlatBase,key,mask,s.pose);
                s.pose=Knife20TiltPose(knife20FlatBase[key],mask);
                parkedNear[i]=s;
                if(parkedCells.TryGetValue(WorldData.Cell(map),out var list))
                    for(int j=0;j<list.Count;j++)if(Knife20CarKey(list[j].map)==key)list[j]=s;
                return;
            }
            if(town.lots10!=null)foreach(var lot in town.lots10Near){
                if(lot.gone||Knife20CarKey(lot.map)!=key)continue;
                if((Knife20Flats(map,lot.pose)&mask)==mask)return;
                Knife20StoreFlat(knife20FlatMask,knife20FlatBase,key,mask,lot.pose);
                var tilted=Knife20TiltPose(knife20FlatBase[key],mask);
                var delta=tilted*lot.pose.inverse;lot.pose=tilted;
                if(lot.wheels!=null)for(int w=0;w<lot.wheels.Length;w++)lot.wheels[w]=delta*lot.wheels[w];
                town.Knife20LotStale();return;
            }
            town.Knife20FlatMapCar(map,default,0,knife20FlatMask,knife20FlatBase,out _,out _,out _,mask);
        }
        void Knife20OnTireFlat(Vector2 wheelMap){
#if AMHERST_TESTS
            knife20FlatsDone++;
#endif
            var at=data.World(wheelMap,.3f);
            Knife20Play(knife20HissClip,at,.7f);
            Knife20EmitPuffs(at,2,5);
        }

        // ---- pumpkin popping (KerbsideKit.Kind.Pumpkins)
        bool Knife20TryPopPumpkin(Vector2 dir){
            if(kerbside==null)return false;
            var center=WorldData.Cell(player);
            const float reach=Knife20Reach+.55f;
            float best=reach*reach;
            Vector2Int hitKey=default;int hitIdx=-1;Vector2 hitPos=default;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var key=new Vector2Int(center.x+x,center.y+y);
                if(!kerbside.cells.TryGetValue(key,out var cell))continue;
                for(int i=0;i<cell.placed.Count;i++){
                    var p=cell.placed[i];
                    if(p.kind!=KerbsideKit.Kind.Pumpkins)continue;
                    var rel=p.position-player;
                    float d=rel.sqrMagnitude;
                    if(d<best&&(d<.36f||Vector2.Dot(rel.normalized,dir)>-.1f)){
                        best=d;hitKey=key;hitIdx=i;hitPos=p.position;
                    }
                }
            }
            if(hitIdx<0)return false;
            if(kerbside.cells.TryGetValue(hitKey,out var hitCell)&&hitIdx<hitCell.placed.Count)
                hitCell.placed.RemoveAt(hitIdx);
            var items=kerbside.field.Cell(hitKey).items;
            for(int i=0;i<items.Count;i++){
                var m=items[i].pose;
                float dx=m.m03-hitPos.x,dz=m.m23+hitPos.y;
                if(dx*dx+dz*dz<.04f){items.RemoveAt(i);break;}
            }
            if(solid8!=null){
                int n=solid8.Query(hitPos,.6f,solid8Found);
                for(int i=0;i<n;i++){
                    var s=solid8Found[i];
                    if(s.source!=Solid8Source.Prop||(s.c-hitPos).sqrMagnitude>.09f)continue;
                    int kind=(s.circle?1:0)+(s.strength>0?2:0);
                    if(s.slot>=0&&s.slot<solid8Pool[kind].Count&&solid8Pool[kind][s.slot].shape==s)Solid8Release(solid8Pool[kind][s.slot],kind);
                    solid8.broken.Add(s.Key);
                    solid8.Kill(s);
                    break;
                }
            }
#if AMHERST_TESTS
            knife20PumpkinsPopped++;
#endif
            var at=data.World(hitPos,town.WalkLift(hitPos)+.35f);
            Knife20Play(knife20PopClip,at,.75f);
            Knife20EmitPuffs(at,1,6);
            return true;
        }

        // ------------------------------------------------------------ particles & audio
        void Knife20EmitPuffs(Vector3 at,byte kind,int count){
#if AMHERST_TESTS
            if(kind==0)knife20RedBursts++;
#endif
            int made=0;
            for(int i=0;i<knife20Puffs.Length&&made<count;i++){
                if(knife20Puffs[i].on)continue;
                int salt=Time.frameCount*19+i*37+made*13;
                float a=Valley.Hash01(salt,101)*Mathf.PI*2f;
                float up=kind==1?Mathf.Lerp(1.2f,2.6f,Valley.Hash01(salt,103)):Mathf.Lerp(.2f,1.1f,Valley.Hash01(salt,103));
                float spd=kind==2?Mathf.Lerp(.8f,1.8f,Valley.Hash01(salt,107)):Mathf.Lerp(.6f,1.7f,Valley.Hash01(salt,107));
                knife20Puffs[i]=new Knife20Puff{
                    on=true,kind=kind,
                    pos=at+new Vector3(Mathf.Cos(a)*.06f,(Valley.Hash01(salt,109)-.5f)*.1f,Mathf.Sin(a)*.06f),
                    vel=new Vector3(Mathf.Cos(a)*spd,up,Mathf.Sin(a)*spd),
                    age=0,life=kind==0?.24f:kind==1?.45f:.35f,
                    size=kind==0?.05f:kind==1?.065f:.055f
                };
                made++;
            }
        }

        void Knife20Play(AudioClip clip,Vector3 at,float vol){
            if(clip==null||knife20Audio==null||Valley.Muted||mute)return;
            knife20Audio.transform.position=at;
            knife20Audio.PlayOneShot(clip,vol*Mathf.Max(.25f,MixBus.AmbienceVolume));
        }

        static AudioClip Knife20MakeClick(){
            const int rate=22050;
            var s=new float[(int)(rate*.09f)];
            for(int i=0;i<s.Length;i++){
                float t=(float)i/rate;
                float env=Mathf.Exp(-t*55f);
                float ping=Mathf.Sin(t*2*Mathf.PI*2900f)*.5f+Mathf.Sin(t*2*Mathf.PI*4600f)*.3f;
                float snap=i>rate*.032f&&i<rate*.044f?Mathf.Sin((t-.032f)*2*Mathf.PI*3600f)*.7f:0f;
                s[i]=Mathf.Clamp((ping*env+snap)*.45f,-1,1);
            }
            var c=AudioClip.Create("Knife20 click",s.Length,1,rate,false);
            c.SetData(s,0);return c;
        }
        static AudioClip Knife20MakeSlash(){
            const int rate=22050;
            var s=new float[(int)(rate*.16f)];
            uint rng=0x13579BDFu;
            float lp=0;
            for(int i=0;i<s.Length;i++){
                rng=rng*1664525u+1013904223u;
                float n=((rng>>9)&0xFFFF)/32768f-1f;
                float u=(float)i/s.Length;
                float env=Mathf.Sin(u*Mathf.PI)*Mathf.Exp(-u*1.8f);
                lp+=(n-lp)*Mathf.Lerp(.35f,.08f,u);
                s[i]=Mathf.Clamp(lp*env*1.1f,-1,1);
            }
            var c=AudioClip.Create("Knife20 slash",s.Length,1,rate,false);
            c.SetData(s,0);return c;
        }
        static AudioClip Knife20MakeHiss(){
            const int rate=22050;
            var s=new float[(int)(rate*.55f)];
            uint rng=0x2468ACE1u;
            float prev=0;
            for(int i=0;i<s.Length;i++){
                rng=rng*1664525u+1013904223u;
                float n=((rng>>9)&0xFFFF)/32768f-1f;
                float hp=n-prev*.85f;prev=n;
                float u=(float)i/s.Length;
                float env=Mathf.Min(1,u*18f)*Mathf.Exp(-u*3.6f);
                s[i]=Mathf.Clamp(hp*env*.45f,-1,1);
            }
            var c=AudioClip.Create("Knife20 hiss",s.Length,1,rate,false);
            c.SetData(s,0);return c;
        }
        static AudioClip Knife20MakePop(){
            const int rate=22050;
            var s=new float[(int)(rate*.14f)];
            uint rng=0x9E3779B9u;
            for(int i=0;i<s.Length;i++){
                rng=rng*1664525u+1013904223u;
                float n=((rng>>9)&0xFFFF)/32768f-1f;
                float t=(float)i/rate;
                float thump=Mathf.Sin(t*2*Mathf.PI*(240f-t*1100f))*Mathf.Exp(-t*28f);
                float squish=n*Mathf.Exp(-t*35f)*.35f;
                s[i]=Mathf.Clamp((thump*.7f+squish)*.6f,-1,1);
            }
            var c=AudioClip.Create("Knife20 pop",s.Length,1,rate,false);
            c.SetData(s,0);return c;
        }

        // ------------------------------------------------------------ posing & rendering
        // Tight diagonal slash pose for right arm (t: 0..1).
        static void Knife20PoseSlash(CastRig rig,float t){
            if(rig==null||rig.body==null||rig.right==null)return;
            var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            float w=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));
            float reach=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.12f)*2.1f));
            var upper=Vector3.Slerp(r*.95f+f*.15f+u*.18f,-r*.45f+f*.95f-u*.12f,reach);
            var fore=Vector3.Slerp(r*.6f+f*.7f+u*.35f,-r*.85f+f*.85f-u*.08f,reach);
            Street13Bend(rig.right.upper,rig.right.lower,upper,w);
            Street13Bend(rig.right.lower,rig.right.wrist,fore,w);
        }

        // Draws the folding knife in any character's right hand (player, mugger, co-op partner).
        void Knife20DrawInRig(Street20Props props,CastRig rig,bool slashing,float slashT,bool glint=false){
            if(!knife20Ready)Knife20Start();
            if(rig==null||rig.right==null||rig.right.wrist==null||knife20Mesh==null)return;
            var hand=rig.right;
            Vector3 wrist=hand.wrist.position;
            Vector3 handDir;
            var knuckle=hand.digits[2,0];
            if(knuckle!=null&&(knuckle.position-wrist).sqrMagnitude>1e-5f)
                handDir=(knuckle.position-wrist).normalized;
            else if(hand.lower!=null&&(wrist-hand.lower.position).sqrMagnitude>1e-5f)
                handDir=(wrist-hand.lower.position).normalized;
            else handDir=rig.body!=null?rig.body.forward:Vector3.forward;
            // A fist round the handle: across the palm, the blade up and forward, the edge ahead.
            Vector3 across=rig.body!=null?rig.body.up:Vector3.up,grip=wrist+handDir*.055f;
            var index=hand.digits[1,0];var little=hand.digits[4,0];
            if(index!=null&&little!=null&&(index.position-little.position).sqrMagnitude>1e-6f){
                across=(index.position-little.position).normalized;
                grip+=Vector3.Cross(handDir,across).normalized*.022f;
                if(Valley.Dt>0&&!Valley.Paused)for(int i=1;i<=4;i++){
                    var curl=Quaternion.AngleAxis(-52,across);
                    for(int j=0;j<=2;j++){var joint=hand.digits[i,j];if(joint!=null)joint.rotation=curl*joint.rotation;}
                }
            }
            Vector3 along=(across*.8f+handDir*.6f).normalized;
            Quaternion rot=Quaternion.LookRotation(along,-handDir);
            if(slashing){
                float sweep=Mathf.Sin(Mathf.Clamp01(slashT)*Mathf.PI);
                rot=Quaternion.LookRotation(Vector3.Slerp(along,handDir,sweep),-across);
            }
            Knife20RenderMesh(props,Matrix4x4.TRS(grip-rot*new Vector3(0,0,.045f),rot,Vector3.one),glint);
        }

        internal void Knife20RenderMesh(Street20Props props,Matrix4x4 pose,bool glint){
            if(!knife20Ready)Knife20Start();
            if(knife20Mesh==null)return;
            props.Put(knife20Mesh,knife20Brass,pose,knife20Steel,cast:true);
            if(glint&&knife20GlintMesh!=null&&knife20GlintMat!=null){
                float pulse=.75f+.45f*Mathf.Sin(Valley.Time*9f);
                var tip=pose.MultiplyPoint3x4(new Vector3(0,.01f,.17f));
                var gPose=Matrix4x4.TRS(tip,Quaternion.Euler(Valley.Time*120f,Valley.Time*180f,0),Vector3.one*(.032f*pulse));
                props.Put(knife20GlintMesh,knife20GlintMat,gPose,receive:false);
            }
        }

        void Knife20Late(float dt){
            if(!knife20Ready)return;
            // Apply own parked car corner tilt when flat.
            if(walking&&!street13Other&&knife20OwnFlat!=0&&car!=null){
                var basePose=Matrix4x4.TRS(data.spans.Position(parked,parkFloor,0),data.spans.Rotation(parked,parkedHeading,parkFloor),Vector3.one);
                var tilted=Knife20TiltPose(basePose,knife20OwnFlat);
                car.SetPositionAndRotation(new Vector3(tilted.m03,tilted.m13,tilted.m23),
                    Quaternion.LookRotation(new Vector3(tilted.m02,tilted.m12,tilted.m22),new Vector3(tilted.m01,tilted.m11,tilted.m21)));
            }
            // Player's drawn knife. In first person the body stays on, without its head, so that the
            // hand and forearm holding the knife are its own.
            if(knife20NoHead){knife20NoHead.localScale=Vector3.one;knife20NoHead=null;}
            bool mine=Knife20Drawn&&Feet13&&!Move10Limp;
            if(mine&&walker!=null&&walker.gameObject.activeSelf&&activePerson!=null){
                bool slash=street13Swing>=0;
                float t=slash?Mathf.Clamp01(street13Swing/Knife20SlashTime):0;
                if(onFootView&&lens!=null&&activePerson.head&&activePerson.right!=null){
                    var cam=lens.transform;var arm=activePerson.right;
                    float sw=slash?Mathf.Sin(t*Mathf.PI):0;
                    knife20NoHead=activePerson.head;knife20NoHead.localScale=Vector3.one*.001f;
                    var goal=cam.TransformPoint(new Vector3(.17f-.3f*sw,-.21f+.08f*sw,.45f+.07f*sw));
                    Reach(arm.upper,arm.lower,arm.wrist,goal,cam.right-cam.up*.7f);
                }else if(dt>0&&slash)Knife20PoseSlash(activePerson,t);
                Knife20DrawInRig(knife20Props,activePerson,slash,t,false);
            }
            // Puff particles (dark red slash puffs, orange pumpkin puffs, pale tire hiss).
            if(knife20PuffMesh!=null){
                for(int i=0;i<knife20Puffs.Length;i++){
                    var pf=knife20Puffs[i];
                    if(!pf.on)continue;
                    var mat=pf.kind==0?knife20PuffMat:pf.kind==1?knife20OrangeMat:knife20AirMat;
                    if(mat==null)continue;
                    float scale=pf.size*Mathf.Clamp01(1f-pf.age/pf.life);
                    if(scale<=.004f)continue;
                    knife20Props.Put(knife20PuffMesh,mat,Matrix4x4.TRS(pf.pos,Quaternion.identity,Vector3.one*scale),receive:false);
                }
            }
        }

        // ------------------------------------------------------------ procedural 24 cm folding knife mesh (< 300 tris)
        static void Knife20Tri(List<Vector3> v,List<int> t,int a,int b,int c,Vector3 outward){
            var n=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
            if(Vector3.Dot(n,outward)<0){t.Add(a);t.Add(c);t.Add(b);}
            else{t.Add(a);t.Add(b);t.Add(c);}
        }
        static void Knife20Box(List<Vector3> v,List<int> t,Vector3 a,Vector3 b){
            int o=v.Count;
            v.Add(new Vector3(a.x,a.y,a.z));v.Add(new Vector3(b.x,a.y,a.z));v.Add(new Vector3(b.x,b.y,a.z));v.Add(new Vector3(a.x,b.y,a.z));
            v.Add(new Vector3(a.x,a.y,b.z));v.Add(new Vector3(b.x,a.y,b.z));v.Add(new Vector3(b.x,b.y,b.z));v.Add(new Vector3(a.x,b.y,b.z));
            int[] q={0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,2,3,7,2,7,6,0,4,7,0,7,3,1,2,6,1,6,5};
            for(int i=0;i<36;i++)t.Add(o+q[i]);
        }

        // 24 cm open folding knife along +Z (-0.02..+0.22 m).
        // Submesh 0: brass handle (scales, bolsters, pivot pin). Submesh 1: steel drop-point blade + stud.
        // Total triangle count: 80 triangles (well under 300).
        static Mesh Knife20BuildMesh(){
            var v=new List<Vector3>(96);
            var brass=new List<int>(160);
            var steel=new List<int>(140);

            // Brass handle (-0.02 to +0.11 m = 13 cm): left & right side scales, bolsters, pivot pin.
            Knife20Box(v,brass,new Vector3(-.0095f,-.0115f,-.02f),new Vector3(.0095f,.0115f,.102f));   // main brass grip
            Knife20Box(v,brass,new Vector3(-.011f,-.013f,.096f),new Vector3(.011f,.013f,.112f));       // front brass bolster
            Knife20Box(v,brass,new Vector3(-.0105f,-.012f,-.02f),new Vector3(.0105f,.012f,-.006f));    // rear pommel bolster
            Knife20Box(v,brass,new Vector3(-.0125f,-.004f,.101f),new Vector3(.0125f,.004f,.108f));     // pivot pin

            // Steel blade (+0.11 to +0.22 m = 11 cm, total 24 cm): tapered 3D drop-point wedge + thumb stud.
            Knife20Box(v,steel,new Vector3(-.0040f,-.0095f,.106f),new Vector3(.0040f,.0095f,.122f));   // ricasso / tang
            Knife20Box(v,steel,new Vector3(-.0075f,.0055f,.122f),new Vector3(.0075f,.0095f,.128f));    // thumb stud

            // Tapered blade body (z = 0.122 -> 0.190) and drop-point tip (z = 0.190 -> 0.220).
            int o=v.Count;
            // Base section at z = 0.122: spine left/right (+Y), sharp edge (-Y).
            v.Add(new Vector3(-.0038f,.0095f,.122f)); // 0 base spine L
            v.Add(new Vector3(.0038f,.0095f,.122f));  // 1 base spine R
            v.Add(new Vector3(0,-.0105f,.122f));      // 2 base edge
            // Mid-belly section at z = 0.190.
            v.Add(new Vector3(-.0028f,.008f,.190f));  // 3 mid spine L
            v.Add(new Vector3(.0028f,.008f,.190f));   // 4 mid spine R
            v.Add(new Vector3(0,-.0085f,.190f));      // 5 mid edge
            // Sharp point at z = 0.220 (exact 24 cm total length from -0.020).
            v.Add(new Vector3(0,.001f,.220f));        // 6 tip

            // Base cap (-Z)
            Knife20Tri(v,steel,o+0,o+2,o+1,Vector3.back);
            // Spine top (+Y)
            Knife20Tri(v,steel,o+0,o+1,o+4,Vector3.up);
            Knife20Tri(v,steel,o+0,o+4,o+3,Vector3.up);
            // Left bevel (-X)
            Knife20Tri(v,steel,o+0,o+3,o+5,Vector3.left);
            Knife20Tri(v,steel,o+0,o+5,o+2,Vector3.left);
            // Right bevel (+X)
            Knife20Tri(v,steel,o+1,o+2,o+5,Vector3.right);
            Knife20Tri(v,steel,o+1,o+5,o+4,Vector3.right);
            // Tip pyramid faces
            Knife20Tri(v,steel,o+3,o+4,o+6,new Vector3(0,1,.4f));
            Knife20Tri(v,steel,o+3,o+6,o+5,Vector3.left);
            Knife20Tri(v,steel,o+4,o+5,o+6,Vector3.right);

            var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Knife20 blade"};
            m.SetVertices(v);
            m.subMeshCount=2;
            m.SetTriangles(brass,0);
            m.SetTriangles(steel,1);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Mesh Knife20BuildPuffMesh(){
            var src=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var mesh=Object.Instantiate(src.GetComponent<MeshFilter>().sharedMesh);
            mesh.name="Knife20 puff";
            Object.Destroy(src);
            return mesh;
        }

        // Small 8-face diamond glint (24 indices = 8 triangles).
        static Mesh Knife20BuildGlintMesh(){
            var v=new List<Vector3>{
                new Vector3(0,1,0),new Vector3(0,-1,0),
                new Vector3(.45f,0,0),new Vector3(-.45f,0,0),
                new Vector3(0,0,.45f),new Vector3(0,0,-.45f)
            };
            var t=new List<int>(24);
            Knife20Tri(v,t,0,4,2,new Vector3(1,1,1));
            Knife20Tri(v,t,0,2,5,new Vector3(1,1,-1));
            Knife20Tri(v,t,0,5,3,new Vector3(-1,1,-1));
            Knife20Tri(v,t,0,3,4,new Vector3(-1,1,1));
            Knife20Tri(v,t,1,2,4,new Vector3(1,-1,1));
            Knife20Tri(v,t,1,5,2,new Vector3(1,-1,-1));
            Knife20Tri(v,t,1,3,5,new Vector3(-1,-1,-1));
            Knife20Tri(v,t,1,4,3,new Vector3(-1,-1,1));
            var m=new Mesh{name="Knife20 glint"};
            m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
    }

    public sealed partial class Neighborhood
    {
        internal void Knife20LotStale(){lots10Stale=true;}

        // Flatten a tire on a map-baked parked car (block.fixedCars or block.elements[44..49]).
        internal bool Knife20FlatMapCar(Vector2 p,Vector2 dir,float reach,Dictionary<Vector2Int,byte> flatMask,Dictionary<Vector2Int,Matrix4x4> flatBase,out Vector2 wheelMap,out Vector2 center,out byte flats,byte apply=0){
            wheelMap=center=p;flats=0;
            foreach(var block in active.Values){
                if(block.fixedCars!=null){
                    for(int i=0;i<block.fixedCars.Count;i++){
                        var c=block.fixedCars[i];
                        var at=new Vector2(c.pose.m03,-c.pose.m23);
                        if(apply==0?(at-p).sqrMagnitude>25f:Street13Key(at)!=Street13Key(p))continue;
                        var fwd=new Vector2(c.pose.m02,-c.pose.m22).normalized;
                        var key=Homecoming.Knife20CarKey(at);
                        byte mask=Homecoming.Knife20LiveMask(flatMask,flatBase,key,c.pose);
                        int corner=apply!=0?0:Homecoming.Knife20HitWheel(p,dir,at,fwd,Valley.CarLength[c.type],Valley.CarWidth[c.type],mask,reach,out wheelMap);
                        if(corner<0)continue;
                        if(apply!=0&&(mask&apply)==apply)return false;
                        byte next=(byte)(mask|(apply!=0?apply:1<<corner));
                        center=at;flats=next;
                        Homecoming.Knife20StoreFlat(flatMask,flatBase,key,next,c.pose);
                        block.fixedCars[i]=(c.type,Homecoming.Knife20TiltPose(flatBase[key],next),c.paint);
                        return true;
                    }
                }
                for(int id=44;id<50;id++){
                    if(!block.elements.TryGetValue(id,out var list))continue;
                    int type=id-44;
                    for(int i=0;i<list.Count;i++){
                        var m=list[i];
                        var at=new Vector2(m.m03,-m.m23);
                        if(apply==0?(at-p).sqrMagnitude>25f:Street13Key(at)!=Street13Key(p))continue;
                        var fwd=new Vector2(m.m02,-m.m22).normalized;
                        var key=Homecoming.Knife20CarKey(at);
                        byte mask=Homecoming.Knife20LiveMask(flatMask,flatBase,key,m);
                        int corner=apply!=0?0:Homecoming.Knife20HitWheel(p,dir,at,fwd,Valley.CarLength[type],Valley.CarWidth[type],mask,reach,out wheelMap);
                        if(corner<0)continue;
                        if(apply!=0&&(mask&apply)==apply)return false;
                        byte next=(byte)(mask|(apply!=0?apply:1<<corner));
                        center=at;flats=next;
                        Homecoming.Knife20StoreFlat(flatMask,flatBase,key,next,m);
                        list[i]=Homecoming.Knife20TiltPose(flatBase[key],next);
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
