using UnityEngine;

// Stunts anywhere the car is driven, and twelve named jumps found from road grade.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15JumpCount=12;
        static readonly string[] Side15JumpFallback={
            "Orchard crest","Mill rise","Campus lip","River brow","East bank","South pitch",
            "Quarry lip","North saddle","Pond shoulder","College hump","Ridge step","Home rise"
        };

        readonly Vector2[] side15JumpAt=new Vector2[Side15JumpCount];
        readonly string[] side15JumpName=new string[Side15JumpCount];
        readonly float[] side15JumpHead=new float[Side15JumpCount];
        readonly bool[] side15JumpRamp=new bool[Side15JumpCount];
        readonly GameObject[] side15RampGo=new GameObject[Side15JumpCount];
        bool side15JumpsReady;
        int side15Air,side15Drift,side15Near,side15Two,side15Top,side15ComboCash,side15ComboMul=1;
        float side15AirTime,side15DriftTime,side15TwoTime,side15TopHold,side15ComboLeft,side15LineLeft,side15NearCool;
        float side15BestSpeed,side15PayClock,side15Ride=.48f,side15JumpAir;
        string side15Line="",side15LineDraw="";
        int side15LineCash=-1,side15LineMul=-1,side15JumpLive=-1,side15JumpSettle;
        bool side15WasAir,side15JumpFlying;
        int side15NearSeen;
        const float Side15RampLen=3.8f;

        void Side15StuntsStart(Homecoming game){
            Side15FindJumps(game);
            Side15PlaceRamps(game);
            side15BestSpeed=0;
        }

        void Side15FindJumps(Homecoming game){
            var data=game.TownData;
            for(int i=0;i<Side15JumpCount;i++){
                side15JumpName[i]=Side15JumpFallback[i];side15JumpAt[i]=Vector2.zero;
                side15JumpHead[i]=0;side15JumpRamp[i]=true;
            }
            if(data==null||data.roads==null){side15JumpsReady=true;return;}
            var score=new float[Side15JumpCount];
            int filled=0;
            // Prefer crests whose surveyed grade actually throws the car at 45 to 60 mph.
            filled=Side15ScanJumps(data,score,filled,true);
            filled=Side15ScanJumps(data,score,filled,false);
            int salt=3;
            while(filled<Side15JumpCount&&salt<160){
                int r=Valley.HashInt(salt*19,data.roads.Length);
                var road=data.roads[r];
                salt++;
                if(road==null||road.points==null||road.points.Length<2)continue;
                int mid=road.points.Length/2;
                var p=road.points[mid];
                var dir=mid+1<road.points.Length?road.points[mid+1]-road.points[Mathf.Max(0,mid-1)]:road.points[mid]-road.points[mid-1];
                if(dir.sqrMagnitude<1e-4f)continue;
                dir.Normalize();
                bool far=true;
                for(int k=0;k<filled;k++)if((side15JumpAt[k]-p).sqrMagnitude<50*50)far=false;
                if(!far)continue;
                side15JumpAt[filled]=p;
                side15JumpHead[filled]=WorldData.Heading(dir);
                side15JumpName[filled]=Side15JumpFallback[filled];
                side15JumpRamp[filled]=!Side15JumpLifts(data,p,dir);
                filled++;
            }
            for(int i=0;i<Side15JumpCount;i++){
                var dir=WorldData.Direction(side15JumpHead[i]);
                side15JumpRamp[i]=!Side15JumpLifts(data,side15JumpAt[i],dir);
            }
            side15JumpsReady=true;
        }

        int Side15ScanJumps(WorldData data,float[] score,int filled,bool liftOnly){
            for(int r=0;r<data.roads.Length;r++){
                var road=data.roads[r];
                if(road==null||road.points==null||road.points.Length<3||road.type<1)continue;
                float walked=0;
                for(int i=1;i<road.points.Length;i++){
                    var a=road.points[i-1];var b=road.points[i];
                    float len=Vector2.Distance(a,b);
                    walked+=len;
                    if(len<4||walked<18)continue;
                    var mid=(a+b)*.5f;
                    var dir=(b-a)/len;
                    float h0=data.Height(mid-dir*8),h1=data.Height(mid),h2=data.Height(mid+dir*10);
                    float up=(h1-h0)/8,down=(h2-h1)/10;
                    float crest=up-down;
                    bool lifts=Side15JumpLifts(data,mid,dir);
                    if(liftOnly){if(!lifts)continue;}
                    else if(up<.025f||down>-.01f||crest<.05f)continue;
                    bool far=true;
                    for(int k=0;k<filled;k++)if((side15JumpAt[k]-mid).sqrMagnitude<70*70)far=false;
                    if(!far)continue;
                    int slot=filled<Side15JumpCount?filled:-1;
                    if(slot<0){
                        float worst=score[0];int wi=0;
                        for(int k=1;k<Side15JumpCount;k++)if(score[k]<worst){worst=score[k];wi=k;}
                        float rank=lifts?crest+1f:crest;
                        if(rank<=worst)continue;
                        slot=wi;
                    }else filled++;
                    score[slot]=lifts?crest+1f:crest;
                    side15JumpAt[slot]=mid;
                    side15JumpHead[slot]=WorldData.Heading(dir);
                    string roadName=string.IsNullOrEmpty(road.name)?"Lane":road.name;
                    side15JumpName[slot]=roadName+" jump";
                    side15JumpRamp[slot]=!lifts;
                }
            }
            return filled;
        }

        // Ballistic clearance after the lip at about 50 mph, using terrain height.
        static bool Side15JumpLifts(WorldData data,Vector2 at,Vector2 dir){
            if(data==null)return false;
            const float v=22.4f;
            float hLip=data.Height(at);
            float grade=(hLip-data.Height(at-dir*7f))/7f;
            float vy=v*Mathf.Max(0,grade);
            for(int i=2;i<=9;i++){
                float t=i*.045f;
                float car=hLip+vy*t-.5f*9.81f*t*t;
                float road=data.Height(at+dir*(v*t));
                if(car>road+.4f)return true;
            }
            return false;
        }

        void Side15PlaceRamps(Homecoming game){
            Side15DropRamps();
            var data=game!=null?game.TownData:null;
            if(data==null||side15Ramp==null)return;
            for(int i=0;i<Side15JumpCount;i++){
                if(!side15JumpRamp[i])continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var centre=side15JumpAt[i]-dir*(Side15RampLen*.5f);
                var go=new GameObject("side15 ramp "+i);
                go.transform.SetPositionAndRotation(data.World(centre,.01f),data.Orientation(centre,side15JumpHead[i]));
                var hit=go.AddComponent<MeshCollider>();
                hit.sharedMesh=side15Ramp;
                side15RampGo[i]=go;
            }
        }

        void Side15DropRamps(){
            for(int i=0;i<side15RampGo.Length;i++){
                if(side15RampGo[i]!=null){Object.Destroy(side15RampGo[i]);side15RampGo[i]=null;}
            }
        }

        void Side15DrawRamps(){
            if(!side15JumpsReady||side15Game==null||side15Game.TownData==null)return;
            var data=side15Game.TownData;
            var wood=side15Wood!=null?side15Wood:side15Body;
            for(int i=0;i<Side15JumpCount;i++){
                if(!side15JumpRamp[i]||side15Ramp==null||wood==null)continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var centre=side15JumpAt[i]-dir*(Side15RampLen*.5f);
                if((Valley.PlayerMap-centre).sqrMagnitude>220*220)continue;
                var pose=Matrix4x4.TRS(data.World(centre,.01f),data.Orientation(centre,side15JumpHead[i]),Vector3.one);
                Side15Put(side15Ramp,wood,pose);
            }
        }

        void Side15StuntsTick(Homecoming game,float dt){
            if(dt<=0){Side15LineFade(dt);return;}
            if(game.Side15Walking||!Valley.Motoring){
                if(side15ComboCash>0)Side15StuntBank(game);
                side15WasAir=false;side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;
                Side15LineFade(Valley.RealDt);return;
            }
            if(Side15HitHard(game)){Side15StuntBreak(true);Side15LineFade(dt);return;}

            int grounded=0,left=0,right=0;
            for(int i=0;i<4;i++){
                if(!Valley.WheelGrounded[i])continue;
                grounded++;
                if(i==1||i==3)left++;else right++;
            }
            float speed=Mathf.Abs(game.Side15Speed);
            bool air=Side15Airborne(game,grounded,speed);
            side15PayClock-=dt;
            bool pay=side15PayClock<=0;
            if(pay)side15PayClock=.2f;
            if(air){
                side15AirTime+=dt;
                if(side15AirTime>.28f&&pay)Side15StuntAdd(ref side15Air,"Air",Mathf.RoundToInt(side15AirTime*40));
            }else{
                if(side15WasAir&&side15AirTime>.35f)Side15StuntNote("Air  "+side15AirTime.ToString("0.0")+" s");
                side15AirTime=0;
            }
            Side15JumpCheck(game,air,speed);
            side15WasAir=air;

            float slip=Side15Slip(game);
            if(!air&&speed>9&&Mathf.Abs(slip)>14){
                side15DriftTime+=dt;
                if(side15DriftTime>.35f&&pay)Side15StuntAdd(ref side15Drift,"Drift",Mathf.RoundToInt(Mathf.Abs(slip)*side15DriftTime));
            }else{
                if(side15DriftTime>.5f)Side15StuntNote("Drift  "+Mathf.RoundToInt(Mathf.Abs(slip))+" deg");
                side15DriftTime=0;
            }

            bool two=(left==2&&right==0)||(right==2&&left==0);
            if(two&&speed>7){
                side15TwoTime+=dt;
                if(side15TwoTime>.3f&&pay)Side15StuntAdd(ref side15Two,"Two wheels",Mathf.RoundToInt(side15TwoTime*30));
            }else side15TwoTime=0;

            if(speed>side15BestSpeed+0.4f&&speed>28){
                side15BestSpeed=speed;
                side15TopHold+=dt;
                if(side15TopHold>.4f){Side15StuntAdd(ref side15Top,"Top speed",Mathf.RoundToInt(speed*2.237f));side15TopHold=0;}
            }else side15TopHold=0;

            side15NearCool-=dt;
            if(side15NearCool<=0&&speed>8)Side15NearMiss(game,speed);

            if(side15ComboCash>0){
                side15ComboLeft-=dt;
                if(side15ComboLeft<=0)Side15StuntBank(game);
            }
            Side15LineFade(dt);
        }

        static float Side15Slip(Homecoming game){
            var v=Valley.PlayerVel;
            var f=Valley.PlayerForward;
            float forward=v.x*f.x+v.z*f.z;
            float side=v.x*f.z-v.z*f.x;
            if(forward<3)return 0;
            return Mathf.Atan2(side,forward)*Mathf.Rad2Deg;
        }

        void Side15NearMiss(Homecoming game,float speed){
            var me=game.Side15Player;
            var fwd=WorldData.Direction(game.Side15Heading);
            int count=Valley.CarCount;
            for(int i=0;i<count;i++){
                var c=Valley.Cars[i];
                var d=c.map-me;
                float dist=d.magnitude;
                if(dist<1.7f||dist>3.4f)continue;
                if(Mathf.Abs(Vector2.Dot(d,fwd))>4.5f)continue;
                if(c.speed<2&&speed<12)continue;
                side15NearSeen++;
                side15NearCool=.8f;
                Side15StuntAdd(ref side15Near,"Near miss",25);
                Side15StuntNote("Near miss");
                return;
            }
            // Race rivals count too.
            if(side15RaceOn){
                for(int i=0;i<Side15RivalCount;i++){
                    float dist=(side15Rival[i].map-me).magnitude;
                    if(dist>1.8f&&dist<3.3f){
                        side15NearCool=.8f;
                        Side15StuntAdd(ref side15Near,"Near miss",25);
                        Side15StuntNote("Near miss");
                        return;
                    }
                }
            }
        }

        void Side15StuntAdd(ref int bucket,string name,int points){
            if(points<=0)return;
            int add=Mathf.Max(1,points/8);
            bucket=points;
            side15ComboCash+=add;
            side15ComboMul=Mathf.Min(8,1+side15ComboCash/40);
            side15ComboLeft=2.4f;
            if(side15ComboCash>side15BestCombo)side15BestCombo=side15ComboCash;
            Side15StuntNote(name);
        }

        void Side15StuntNote(string text){
            side15Line=text;
            side15LineLeft=1.6f;
            side15LineCash=-1;
        }

        void Side15StuntBank(Homecoming game){
            if(side15ComboCash<=0){side15ComboMul=1;return;}
            int pay=side15ComboCash*side15ComboMul;
            Side15Pay(game,pay,"stunt");
            side15StuntPays++;
            game.Side15Tell("Stunt  $"+pay+"   x"+side15ComboMul);
            side15ComboCash=0;side15ComboMul=1;side15ComboLeft=0;
            side15Air=side15Drift=side15Near=side15Two=side15Top=0;
        }

        void Side15StuntBreak(bool crash){
            if(crash&&side15ComboCash>0&&side15Game!=null)side15Game.Side15Tell("Combo lost");
            side15ComboCash=0;side15ComboMul=1;side15ComboLeft=0;
            side15AirTime=side15DriftTime=side15TwoTime=0;
            side15Air=side15Drift=side15Near=side15Two=side15Top=0;
            side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;side15JumpSettle=0;
        }

        bool Side15Airborne(Homecoming game,int grounded,float speed){
            if(speed<=6)return false;
            var data=game.TownData;
            float road=data!=null?data.Height(game.Side15Player):Valley.CarPos.y;
            float lift=Valley.CarPos.y-road;
            if(grounded>=2||lift<side15Ride+.08f)side15Ride=Mathf.Lerp(side15Ride,lift,.25f);
            bool lifted=lift>side15Ride+.32f;
            // Wheels stay marked down in classic tests, and a snapped pose never leaves the road.
            if(grounded==0&&lifted)return true;
            if(lifted&&Valley.PlayerVel.y>.15f)return true;
            return grounded==0&&speed>6&&lift>side15Ride+.18f;
        }

        void Side15JumpCheck(Homecoming game,bool air,float speed){
            if(!side15JumpsReady)return;
            var me=game.Side15Player;
            if(side15JumpFlying){
                if(air){side15JumpAir+=Valley.Dt>0?Valley.Dt:Time.deltaTime;side15JumpSettle=0;return;}
                if(++side15JumpSettle<3)return;
                int i=side15JumpLive;
                bool near=i>=0&&i<Side15JumpCount&&(me-side15JumpAt[i]).sqrMagnitude<34*34;
                bool landed=side15JumpAir>=.26f&&near&&speed>8;
                side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;side15JumpSettle=0;
                if(!landed||side15JumpBit[i]!=0)return;
                side15JumpBit[i]=1;side15JumpsFound=Side15Count(side15JumpBit);
                int prize=70+i*8;
                Side15Pay(game,prize,"jump");
                Side15BeginSlow(game);
                Side15ChimePlay(side15FindClip,.5f);
                game.Side15Tell(side15JumpName[i]+"   $"+prize);
                Side15StuntNote(side15JumpName[i]);
                return;
            }
            if(!air||speed<18f)return;
            for(int i=0;i<Side15JumpCount;i++){
                if(side15JumpBit[i]!=0)continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var rel=me-side15JumpAt[i];
                float along=Vector2.Dot(rel,dir);
                if(along<.35f||along>18f)continue;
                if(rel.sqrMagnitude>20*20)continue;
                side15JumpFlying=true;side15JumpLive=i;side15JumpAir=Valley.Dt>0?Valley.Dt:Time.deltaTime;
                return;
            }
        }

        void Side15LineFade(float dt){
            if(side15LineLeft>0)side15LineLeft-=Mathf.Max(dt,Valley.RealDt);
        }
    }
}
