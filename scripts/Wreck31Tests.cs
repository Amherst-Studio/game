// bash scripts/wreck31-test.sh
using System;
using D=Amherst.Wreck31Damage;

static void Check(bool ok,string message){
    if(!ok)throw new Exception(message);
    Console.WriteLine("PASS "+message);
}
static void Steps(int count,float amount,bool shot){
    var d=new D();
    int[] marks=shot?new[]{2,5,7,10,12}:new[]{1,2,3,4,5};
    int stage=0;
    for(int i=1;i<=count;i++){
        d.Impact(D.Zone.Front,0,amount,shot);
        if(marks[stage]!=i){Check((int)d.Stage==stage,"no early transition "+i);continue;}
        stage++;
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
    Check(!mirror.Advance(11,false)&&mirror.Burning,"guest waits for host");
    d.Impact(D.Zone.Rear,3,1,true);
    Check(!d.Advance(9.9f)&&d.Advance(.11f)&&!d.Advance(50)&&d.exploded&&d.ash==0,"one explosion, burnout");
    Check(D.Load(d.Save()).exploded,"wreck survives save");
}
Check(D.Energy(5)==0&&D.Energy(60)<=.21f,"bumps ignored, impact cap");
Steps(5,D.Energy(16),false);
Steps(12,1.001f/12,true);
foreach(int magazine in new[]{2,5,6,12,30}){
    var tank=new D();int n=magazine==2?16:magazine;
    for(int i=0;i<n;i++)tank.Impact(D.Zone.Rear,3,1.001f/n,true);
    Check(tank.Burning,"tank magazine "+magazine);
}
var car=new D();
for(int i=0;i<4;i++){
    var zone=D.Locate(i%2==0?-.95f:.95f,i<2?.6f:-.6f,.31f,out int corner);
    Check(zone==D.Zone.Wheel&&corner==i,"wheel "+i);
    car.Impact(zone,corner,.08f,true);
}
car.Impact(D.Zone.Left,0,.35f);car.Impact(D.Zone.Roof,0,.19f);
Check(car.Flats==15&&car.left>car.right&&car.steeringOffset<0&&car.Save()==D.Load(car.Save()).Save(),"wheel, suspension and roof save");
for(int i=0;i<10;i++)car.Impact(D.Zone.Water,0,.22f);
Check(car.Dead&&!car.Burning,"flood");
var crushed=new D();
for(int i=0;i<4;i++)crushed.Impact(D.Zone.Front,0,D.Energy(16));
Check(crushed.Dead&&!crushed.Burning,"four heavy impacts disable");
crushed.Advance(4);
Check(crushed.Burning&&crushed.fire==D.Fuse,"hot engine ignites after stopping");
var next=new D();next.Blast(3);next.Advance(5);next.Blast(2);
Check(next.Burning&&!next.Advance(4.9f)&&next.Advance(.11f),"chain does not reset fuse");
foreach(int m in new[]{2,6,12})Check(Math.Abs(D.Harm(m)-(120-10*m))<.001f,$"{m}m harm {D.Harm(m)}");
