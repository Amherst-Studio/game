// bash scripts/wreck31-test.sh
using System;
using D=Amherst.Wreck31Damage;

static void Check(bool ok,string message){
    if(!ok)throw new Exception(message);
    Console.WriteLine("PASS "+message);
}
static void Steps(int count,float amount,bool shot){
    var d=new D();
    int[] marks=shot?new[]{2,5,7,10}:new[]{1,2,3,4};
    int stage=0;
    for(int i=1;i<=count;i++){
        d.Impact(D.Zone.Front,0,amount,shot);
        if(stage>=5||marks[stage]!=i){Check((int)d.Stage==stage,"no early transition "+i);continue;}
        stage+=stage==3?2:1;      // breaking down is catching fire
        Check((int)d.Stage==stage,$"{(shot?"shots":"hits")} {i} {d.Stage} {d.engine:F4}");
        if(stage==3){
            d.Advance(4.1f);Check(d.Stalled&&d.Power==0,"stall");
            d.Advance(2.1f);Check(!d.Stalled&&d.Power>0,"restart");
        }
        if(stage>=4)Check(d.Power==0,"dead engine");
    }
    var cold=D.Load(d.Save());
    Check(cold.Dead&&!cold.Burning&&!cold.exploded,"no saved fire");
    var mirror=D.Load(d.Save());mirror.fire=d.fire;
    Check(!mirror.Advance(16,false)&&mirror.Burning,"guest waits for host");
    d.Impact(D.Zone.Rear,3,1,true);
    Check(!d.Advance(D.Fuse-.1f)&&d.Advance(.11f)&&!d.Advance(50)&&d.exploded&&d.ash==0,"one explosion, burnout");
    Check(D.Load(d.Save()).exploded,"wreck survives save");
}
Check(D.Energy(5)==0&&D.Energy(60)<=.21f,"bumps ignored, impact cap");
Check(D.ContactEnergy(.8f,18,30)==0&&D.ContactEnergy(0,-12,30)==0&&D.ContactEnergy(0,0,30)==0,
    "a nearby, separating or stationary car cannot take a reported impact");
Check(D.ContactEnergy(.02f,11,40)==D.Energy(11)&&D.ContactEnergy(-.01f,20,9)==D.Energy(9),
    "contact uses the lower of closing and reported speeds");
var saved=new D{left=.2f,steeringOffset=-.25f};
saved.wheel[2]=1;
var kept=D.Load(saved.Save());
Check(kept.GarageSave&&!kept.Empty&&kept.Repairable&&kept.Save()==saved.Save(),"garage brings cold damage and flats");
Check(new D().Empty&&new D().Repairable&&!(new D{wheel={ [3]=.1f }}).Empty,"clean repair and wheel-only import");
Check(!new D{exploded=true}.GarageSave&&!new D{cycle=1}.GarageSave&&!new D{ash=2}.GarageSave,
    "reject inconsistent wrecks and live timers");
saved.Impact(D.Zone.Front,0,1);
Check(!saved.GarageSave&&!saved.Repairable,"a burning car cannot be imported or repaired");
var arriving=D.Load(saved.Save());
Check(arriving.GarageSave&&arriving.Dead&&!arriving.Burning,"saved fire arrives cold");
saved.Advance(D.Fuse);
var burnt=D.Load(saved.Save());
Check(burnt.GarageSave&&!burnt.Repairable&&burnt.Flats==15,"a genuine saved wreck stays wrecked");
Steps(5,D.Energy(16),false);
Steps(12,1.001f/12,true);
foreach(int magazine in new[]{2,5,6,12,30}){
    var tank=new D();int n=magazine==2?16:magazine;
    for(int i=0;i<n;i++)tank.Impact(D.Zone.Rear,3,1.001f/n,true);
    Check(tank.Burning,"tank magazine "+magazine);
}
var car=new D();
for(int i=0;i<4;i++){
    // MotorPool.Original puts the right wheel first on each axle.
    var zone=D.Locate(i%2==0?.95f:-.95f,i<2?.6f:-.6f,.31f,out int corner);
    Check(zone==D.Zone.Wheel&&corner==i,"wheel "+i);
    var single=new D();
    single.Impact(zone,corner,.08f,true);
    Check(single.DriveFlats==1<<i&&single.Flats==1<<(i^1)&&
        Math.Sign(single.steeringOffset)==(i%2==0?1:-1),"drive side, street mask and pull "+i);
    Check(D.Load(single.Save(),true).DriveFlats==1<<(i^1),"legacy wheel "+i);
    car.Impact(zone,corner,.08f,true);
}
car.Impact(D.Zone.Left,1,.35f);car.Impact(D.Zone.Roof,0,.19f);
Check(car.Flats==15&&car.left>car.right&&car.steeringOffset<0&&car.Save()==D.Load(car.Save()).Save(),"wheel, suspension and roof save");
for(int i=0;i<10;i++)car.Impact(D.Zone.Water,0,.22f);
Check(car.Dead&&!car.Burning,"flood");
var crushed=new D();
for(int i=0;i<4;i++)crushed.Impact(D.Zone.Front,0,D.Energy(16));
Check(crushed.Dead&&crushed.Burning&&crushed.fire==15,"four heavy impacts stop it, light it and start 15 seconds");
foreach(var zone in new[]{D.Zone.Front,D.Zone.Rear,D.Zone.Left,D.Zone.Right,D.Zone.Roof}){
    var worn=new D();int hits=0;
    while(!worn.Burning&&hits<60){worn.Impact(zone,0,D.Energy(12));hits++;}
    Check(worn.Burning,$"{zone}: {hits} hits at 12 m/s end in fire");
}
var joining=new D{fire=crushed.fire-.1f};
Check(!joining.Advance(16,false)&&joining.Burning&&crushed.Advance(D.Fuse)&&!crushed.Advance(1),
    "late join waits for a single authority blast");
var next=new D();next.Blast(3);next.Advance(5);next.Blast(2);
Check(next.Burning&&!next.Advance(9.9f)&&next.Advance(.11f),"chain does not reset fuse");
foreach(int m in new[]{2,6,12})Check(Math.Abs(D.Harm(m)-(120-10*m))<.001f,$"{m}m harm {D.Harm(m)}");
