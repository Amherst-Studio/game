using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal Material LotSurfaceRoad84=>lots10Surface;
    }

    public sealed partial class Events16Host
    {
        // The chain stays attached until the leader pulls it clear.
        internal bool Hitched94=>Events16TakesPart&&events16Phase==2&&Quest84Of(events16Kind) is TowRoad84;
        sealed class TowRoad84:TripRoad84
        {
            internal override string Id=>"tow2";
            internal override string Title=>"Possession";
            protected override Vector2 Corner=>new(-1465,690);
            protected override bool NeedCar=>false;
            protected override bool Open(float hour)=>hour>=20||hour<5;
            protected override int Intro=>17;
            protected override int Duration=>220;
            protected override string Offer=>"{Use} Break the pickup out";
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?320:165;
            static readonly Vector2 Drop=new(-1454,1100);
            Vector2 hook;
            float chase,lure,repath;
            int next;
            readonly WorldData.RouteWork route=new();
            Rigidbody solid;
            Mesh poles;
            Light yardLamp,dropLamp;
            static Light Lamp(WorldData data,Lots10Mesh kit,Vector2 place){
                var foot=place+new Vector2(4.5f,2);
                kit.Pole(foot,Vector2.right);
                var lamp=new GameObject("Pickup lot light").AddComponent<Light>().TownLight();
                lamp.transform.SetPositionAndRotation(data.World(foot,8.2f),Quaternion.LookRotation(Vector3.down,Vector3.forward));
                lamp.type=LightType.Spot;
                lamp.color=new Color(1,.82f,.59f);
                lamp.range=32;lamp.spotAngle=146;lamp.innerSpotAngle=85;
                lamp.shadows=LightShadows.None;
                return lamp;
            }
            protected override void Setup(Homecoming g,float face){
                chase=lure=repath=0;next=0;route.path.Clear();
                Vector2 yard=Corner;
                H.Events20CarAdd(Cars18.Pickup,7,yard,Mathf.PI,true);
                H.Events20CarAdd(Cars18.Pickup,5,yard-Vector2.up*10,Mathf.PI,true);
                H.Events16PropAdd(22,yard+Vector2.up*4,0);
                H.Events16PropAdd(23,yard+new Vector2(4,-2),0);
                H.Events16FolkAdd(4,yard+new Vector2(3,1),0,Color.white);
            }
            protected override void Accept(Homecoming g){
                Say(18);Goal(Prop(0).at,"Chain or key beside the truck");
            }
            internal override bool Reach(Homecoming g){
                var p=g.Events16Player;
                return Phase switch{
                    0=>base.Reach(g),
                    1=>Near(p,Prop(1).at,2.6f)||Near(p,Prop(0).at,6)||Near(p,Actor(1).at,12),
                    3=>H.coop29Mirror<0&&!g.coop29Helper.HasValue&&Near(p,Car(0).at,4)&&g.Events16Afoot,
                    _=>false
                };
            }
            internal override string Prompt(Homecoming g){
                if(Phase==0)return Offer;
                if(!Reach(g))return "";
                if(Phase==3)return Timed("{Use} Leader takes the pickup");
                if(Near(g.Events16Player,Prop(1).at,2.6f))return Timed("{Use} Take key");
                if(H.coop29Mirror<0&&g.DrivingRoad84&&Near(g.DriverRoad84,Prop(0).at,6))return Timed("{Use} Hitch chain to leader's car");
                return Timed("{Use} Distract dog   Key by truck");
            }
            internal override void Use(Homecoming g){
                if(Phase==0){base.Use(g);return;}
                if(!Reach(g))return;
                Help(g);
                if(Phase==3){
                    ref var pickup=ref Car(0);
                    g.TakeRoad84(pickup.at,pickup.face,pickup.paint);
                    pickup.on=false;Phase=4;
                    Say(19);Goal(Drop,"Leader: reach the drop and stop");
                    return;
                }
                if(Near(g.Events16Player,Prop(1).at,2.6f)){Unlock();return;}
                if(g.DrivingRoad84&&Near(g.DriverRoad84,Prop(0).at,6)&&Near(g.Events16Player,Prop(0).at,6)){
                    hook=g.DriverRoad84;H.events16At=hook;Phase=2;Goal(Prop(0).at,"Leader: pull away 7 m");return;
                }
                lure=6;Actor(1).goal=g.Events16Player;
            }
            void Unlock(){
                Phase=3;Prop(0).on=Prop(1).on=false;Actor(1).pace=0;
                Goal(Car(0).at,"Leader: walk to the pickup");
            }
            protected override void Play(Homecoming g,float dt){
                var p=g.DriverRoad84;
                if(Phase<=2){
                    lure-=dt;
                    ref var dog=ref Actor(1);
                    if(lure<=0)dog.goal=Near(p,Prop(1).at,10)?p:Prop(1).at;
                    dog.pace=Near(dog.goal,dog.at,.6f)?0:2.5f;
                    if(lure<=0&&g.Events16Afoot&&Near(p,dog.at,1.2f)){Finish(Prize.None,22);return;}
                    if(Phase==1)Goal(Prop(1).at,"Key or hitch the chain");
                    else if(!g.DrivingRoad84)Phase=1;
                    else{
                        H.events16At=p;Goal(Prop(0).at,"Leader: pull away 7 m");
                        if(!Near(p,hook,7)){g.Events20CrashSound(Prop(0).at);Unlock();}
                    }
                    return;
                }
                if(Phase==3){Goal(Car(0).at,"Leader: walk to the pickup");return;}
                if(!g.PickupRoad84||!g.DrivingRoad84){H.Events16FailKind(g,"left pickup");return;}
                H.events16At=p;
                if(Phase==5){
                    if(!H.events20Asking&&H.events16SayLeft<=0)
                        H.Ask84("Wrong pickup. What now?","Return it","Split the money");
                    return;
                }
                ref var truck=ref Car(1);
                if(elapsed>2){
                    var forward=Forward(truck.face);
                    bool close=Near(truck.at,p,24);
                    var target=p+Forward(g.Events16Heading)*Mathf.Clamp(g.Events16Speed*.35f,0,5);
                    repath-=dt;
                    if(!close){
                        var data=g.TownData;
                        if(repath<=0){
                            data.Route(truck.at,data.Pin(p,Title,route.pin),null,route);
                            next=0;repath=1.8f;
                        }
                        while(next<route.path.Count&&Near(truck.at,route.path[next],7))next++;
                        if(next<route.path.Count)target=route.path[next];
                    }
                    g.DriveRoad79(ref truck.steer79,ref truck.at,ref forward,ref chase,target,close?18:23,truck.type,dt);
                    truck.face=WorldData.Heading(forward);truck.travel=truck.steer79.travel79;
                    truck.parked=false;
                    // The event fleet owns drawing. Only Drive79 advances this truck.
                    truck.goal=truck.at;
                    if(!solid){
                        var obj=new GameObject("Recovery truck");
                        var box=obj.AddComponent<BoxCollider>();
                        box.size=new Vector3(1.94f,1.65f,5.1f);box.center=Vector3.up*.95f;
                        solid=obj.AddComponent<Rigidbody>();solid.isKinematic=true;
                        solid.position=g.TownData.World(truck.at,0);
                    }
                    solid.MovePosition(g.TownData.World(truck.at,0));
                    solid.MoveRotation(g.TownData.Orientation(truck.at,truck.face));
                }
                Goal(Drop,"Leader: get to the drop and stop");
                if(Near(p,Drop,17)&&Mathf.Abs(g.Events16Speed)<3&&Dry(g,p)){
                    Phase=5;Say(20);truck.parked=true;
                }
            }
            internal override void Answer(Homecoming g,int pick){
                if(Phase!=5)return;
                Help(g);
                if(pick>1){H.Ask84("Wrong pickup. What now?","Return it","Split the money");return;}
                H.events20Asking=false;
                if(pick==0){
                    g.Events16OnFoot();
                    Finish(Prize.Complete,22);
                }else Finish(Prize.Keep,21);
            }
            internal override void Draw(Homecoming g,WorldData data){
                base.Draw(g,data);
                if(Valley.Headless)return;
                if(!poles){
                    var kit=new Lots10Mesh{data=data};
                    yardLamp=Lamp(data,kit,Corner);
                    dropLamp=Lamp(data,kit,Drop);
                    poles=kit.Take("Pickup lot poles");
                }
                H.Events16Put(poles,g.TownView.LotSurfaceRoad84,Matrix4x4.identity);
                yardLamp.intensity=dropLamp.intensity=Homecoming.LampLight(520000)*NightRig.Lamps;
                // The scene packs active vehicles contiguously after the pickup leaves.
                ref var truck=ref Car(Car(1).on?1:0);
                var frame=Matrix4x4.TRS(data.spans.Position(truck.at,null,.012f),data.spans.Rotation(truck.at,truck.face,null),Vector3.one);
                Box(frame,H.events16Dark,new Vector3(0,1.23f,-1.46f),new Vector3(1.64f,.35f,1.47f));
                for(int s=-1;s<=1;s+=2){
                    Box(frame,H.events16Dark,new Vector3(.46f*s,1.78f,-1.65f),new Vector3(.16f,.2f,1.94f),30);
                    Box(frame,H.events20GoldMat,new Vector3(.46f*s,1.95f,-.55f),new Vector3(.36f,.13f,.21f));
                }
                Box(frame,H.events16Dark,new Vector3(0,1.45f,-2.46f),new Vector3(.055f,1.39f,.055f));
                Box(frame,H.events16Dark,new Vector3(0,.68f,-2.46f),new Vector3(1.6f,.16f,.19f));
                if(Phase>=3||H.events16PropN<2)return;
                var key=data.World(Prop(1).at,.09f);
                H.Events16Put(H.events16Ball,H.events20GoldMat,Matrix4x4.TRS(key,Quaternion.identity,new Vector3(.13f,.05f,.13f)));
                H.Events16Put(H.events16Ball,H.events20GoldMat,Matrix4x4.TRS(key+Vector3.forward*.11f,Quaternion.identity,new Vector3(.04f,.04f,.19f)));
                var mid=data.World(Prop(0).at,.68f);
                for(int s=-1;s<=1;s+=2)Box(Matrix4x4.identity,H.events16Dark,mid+Vector3.right*(2.5f*s)-Vector3.up*.14f,new Vector3(.15f,1.1f,.15f));
                var end=Phase==2?data.World(H.events16At,.48f):mid+Vector3.right*2.5f;
                var start=mid-Vector3.right*2.5f;
                for(int i=0;i<=42;i++){
                    float t=i/42f;
                    var p=Vector3.Lerp(start,end,t)-Vector3.up*(.27f*4*t*(1-t));
                    H.Events16Put(H.events16Ball,(i&1)==0?H.events16Dark:H.events16CoatD,
                        Matrix4x4.TRS(p,Quaternion.LookRotation(end-start),new Vector3(.065f,.085f,(end-start).magnitude/35)));
                }
            }
            internal override void Cleared(){
                base.Cleared();
                if(solid)Object.Destroy(solid.gameObject);
                if(yardLamp)Object.Destroy(yardLamp.gameObject);
                if(dropLamp)Object.Destroy(dropLamp.gameObject);
                Events16DropMesh(ref poles);
                solid=null;
            }
        }
    }
}
