using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        sealed class CowRoad84:TripRoad84
        {
            internal override string Id=>"cow";
            internal override string Title=>"Duchess";
            protected override Vector2 Corner=>new(886.7f,5135);
            protected override bool NeedCar=>false;
            protected override int Intro=>12;
            protected override string Offer=>"{Use} Take the $100 bet";
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?35:100;
            Vector2 gate,axis,urge;
            float whistle,stubborn;
            int honks;
            Manners22Vehicles coach;
            protected override void Setup(Homecoming g,float face){
                g.RoadNear(Corner,out var lane);
                axis=Forward(lane.heading);
                if(axis.y>0)axis=-axis;
                float yaw=WorldData.Heading(axis);
                var side=Right(yaw);
                var cow=lane.point+side*1.3f;
                gate=cow+axis*56;
                if(g.RoadNear(new Vector2(889.6f,5079.1f),out var home))gate=home.point+side*(home.width+.6f);
                H.Events16PropAdd(20,cow,yaw);
                H.Events16PropAdd(21,cow+axis*93-side*3.4f,yaw+Mathf.PI);
                H.Events16PropAdd(27,gate,yaw);
                honks=0;whistle=stubborn=0;
            }
            protected override void Accept(Homecoming g){
                Say(13);Goal(Prop(0).at,"Get behind Duchess");
            }
            internal override bool Reach(Homecoming g)=>Phase==0?base.Reach(g):Phase<30&&Near(g.Events16Player,Prop(0).at,17);
            internal override string Prompt(Homecoming g)=>Phase==0?Offer:Reach(g)?Timed(Phase==2?"{Use} Call her away from the bus":honks>=8?"Easy! More noise costs you":"{Use} Honk or call from behind"):"";
            internal override void Use(Homecoming g){
                if(Phase==0){base.Use(g);return;}
                if(!Reach(g)||whistle>.8f)return;
                Help(g);urge=g.Events16Player;whistle=1.5f;honks++;
                if(!g.Events16Walking){g.Events20PlayHorn();}
            }
            protected override void Meet(Homecoming g,float dt)=>Traffic(g,dt);
            void Traffic(Homecoming g,float dt){
                ref var bus=ref Prop(1);
                var f=Forward(bus.face);
                float left=Vector2.Dot(Prop(0).at-bus.at,f);
                float want=Phase<2?Mathf.Clamp((left-48)*.35f,0,7):left>0&&left<12?3:8;
                bus.speed=Mathf.MoveTowards(bus.speed,want,dt*3);
                if(bus.speed<.01f||left< -60)return;
                float step=bus.speed*dt;
                bus.steer79.Lane79(ref bus.at,ref f,bus.at-axis*step,-axis,step,Cars18.BoxTruck,dt,g);
                bus.face=WorldData.Heading(f);
            }
            protected override void Play(Homecoming g,float dt){
                ref var c=ref Prop(0);
                Traffic(g,dt);
                var p=g.DriverRoad84;
                var diff=c.at-p;
                if(g.DrivingRoad84&&Mathf.Abs(Vector2.Dot(diff,Right(g.Events16Heading)))<1.4f&&
                   Mathf.Abs(Vector2.Dot(diff,Forward(g.Events16Heading)))<3.1f){
                    Finish(Prize.None,16);return;
                }
                if(Phase==1&&Near(c.at,gate,36)){
                    Phase=2;Say(14);stubborn=7;whistle=0;
                }
                whistle-=dt;stubborn-=dt;
                var away=whistle>0?c.at-urge:diff;
                float push=Vector2.Dot(away.normalized,axis);
                bool press=whistle>0||diff.sqrMagnitude<(g.Events16Walking?20:61);
                Vector2 target=gate;
                if(Phase==2){
                    if(whistle>0&&push>.15f||stubborn<=0)Phase=3;
                    else target=Prop(1).at;
                }
                float want=Phase==2?.32f:press&&push>.15f?(whistle>0?2.4f:1.05f):0;
                var course=(target-c.at).normalized;
                if(Phase!=2)course=(course+away.normalized*.28f).normalized;
                c.speed=Mathf.MoveTowards(c.speed,want,dt*1.6f);
                c.face+=Mathf.Clamp(Events16Angle(c.face,WorldData.Heading(course)),-dt*1.6f,dt*1.6f)*Mathf.Clamp01(c.speed*3);
                var step=Forward(c.face)*(c.speed*dt);
                if(Dry(g,c.at+step))c.at+=step;
                Goal(gate,Phase==2?"Call her back!":"Herd her to the farm stand");
                if(Near(c.at,gate,3))Finish(honks>10?Prize.Keep:Prize.Complete,15);
            }
            sealed class Duchess88
            {
                readonly GameObject root=new GameObject("Duchess");
                readonly Transform[] bones=new Transform[16];
                Material coat;
                float cycle,walk,graze;

                internal Duchess88(){
                    var model=Resources.Load<GameObject>("Props32Town/Duchess88");
                    var parts=model.GetComponentsInChildren<MeshFilter>(true);
                    coat=Valley.NewMaterial("Lit");
                    coat.SetTexture("_BaseMap",Resources.Load<Texture2D>("Props32Town/Duchess88_Base"));
                    coat.SetFloat("_Smoothness",.16f);
                    string[] names={"Barrel","Neck","Skull","Switch","Shoulder","Knee","Hoof","Shoulder","Knee","Hoof",
                        "Rump","Hock","Hoof","Rump","Hock","Hoof"};
                    var lods=new LOD[2];
                    for(int level=0;level<2;level++){
                        var renderers=new Renderer[bones.Length];
                        for(int i=0;i<bones.Length;i++){
                            if(level==0){
                                bones[i]=new GameObject(names[i]).transform;
                                bones[i].SetParent(root.transform,false);
                            }
                            var name=names[i]+(level==0?"Near":"Far");
                            var obj=new GameObject(name);
                            obj.transform.SetParent(bones[i],false);
                            foreach(var p in parts)if(p.name==name){
                                obj.AddComponent<MeshFilter>().sharedMesh=p.sharedMesh;
                                break;
                            }
                            var r=obj.AddComponent<MeshRenderer>();
                            r.sharedMaterial=coat;
                            renderers[i]=r;
                        }
                        lods[level]=new LOD(level==0?.102f:.004f,renderers);
                    }
                    var group=root.AddComponent<LODGroup>();
                    group.SetLODs(lods);
                    group.localReferencePoint=new Vector3(0,.85f,.25f);
                    group.size=2.85f;
                }

                internal void Pose(Vector3 at,Quaternion face,float speed,bool curious){
                    root.transform.SetPositionAndRotation(at,face);
                    float dt=Time.deltaTime,t=Time.time;
                    cycle=Mathf.Repeat(cycle+dt*speed/1.42f,1);
                    walk=Mathf.MoveTowards(walk,speed>.05f?1:0,dt*4);
                    float idle=Mathf.Sin(.58f*t);
                    graze=Mathf.MoveTowards(graze,speed<.05f&&!curious&&idle>.22f?1:0,dt*(speed>.05f?2:.7f));
                    float bend=Mathf.SmoothStep(0,1,graze);
                    float beat=Mathf.Sin(4*Mathf.PI*cycle)*walk;
                    var rise=Vector3.up*(.012f*beat+.005f*Mathf.Sin(t*2));
                    bones[0].localPosition=rise;
                    var shoulder=rise+new Vector3(0,1.145f,.55f);
                    float turn=(1-bend)*(curious?20*Mathf.Sin(2*t):13*Mathf.Sin(t*.91f)*(1-walk));
                    var neck=Quaternion.Euler(79*bend+3*beat,turn*.48f,0);
                    bones[1].SetLocalPositionAndRotation(shoulder,neck);
                    var skull=shoulder+neck*new Vector3(0,.19f,.56f);
                    var look=Quaternion.Euler(44*bend+2*Mathf.Sin(t*3)+(curious?-11:0),turn,3*Mathf.Sin(1.4f*t));
                    bones[2].SetLocalPositionAndRotation(skull,look);
                    bones[3].SetLocalPositionAndRotation(rise+new Vector3(0,1.332f,-.861f),
                        Quaternion.Euler(4+3*Mathf.Sin(t*3),0,Mathf.Sin(t*3.7f)*(8+12*Mathf.Max(0,idle))));
                    for(int i=0;i<4;i++){
                        bool front=i<2;
                        float side=(i&1)==0?-1:1;
                        float p=Mathf.Repeat(cycle+(side<0?.5f:0)+(front?0:.22f),1);
                        float swing=Mathf.Clamp01((p-.57f)/.43f);
                        float reach=1.42f*(p<.57f?.285f-p:-.285f*Mathf.Cos(Mathf.PI*swing));
                        float lift=.13f*Mathf.Sin(swing*Mathf.PI)*walk;
                        float x=side*(front?.199f:.216f),z=front?.565f:-.597f;
                        float step=Mathf.Lerp(side*(front?-.082f:.106f),reach,walk);
                        var hip=rise+new Vector3(x,1,z);
                        var joint=new Vector3(x,.445f+lift*.49f,(front?.574f:-.728f)+step*.48f+(front?lift:-lift));
                        var foot=new Vector3(x,.086f+lift,z+step);
                        int j=4+3*i;
                        Segment(bones[j],hip,joint,new Vector3(0,-.555f,front?.009f:-.131f));
                        Segment(bones[j+1],joint,foot,new Vector3(0,-.359f,front?-.009f:.131f));
                        bones[j+2].SetLocalPositionAndRotation(foot,Quaternion.Euler(lift*135,0,0));
                    }
                }

                static void Segment(Transform bone,Vector3 a,Vector3 b,Vector3 rest){
                    var delta=b-a;
                    float stretch=Mathf.Sqrt(Mathf.Max(.01f,delta.sqrMagnitude-rest.z*rest.z))/-rest.y;
                    var axis=new Vector3(0,rest.y*stretch,rest.z);
                    bone.SetLocalPositionAndRotation(a,Quaternion.FromToRotation(axis,delta));
                    bone.localScale=new Vector3(1,stretch,1);
                }

                internal void Clear(){
                    Object.Destroy(root);
                    Events16Drop(ref coat);
                }
            }
            Duchess88 duchess;
            internal override void Draw(Homecoming g,WorldData data){
                base.Draw(g,data);
                ref var c=ref Prop(0);
                g.YieldRoad84(c.at,c.at+Forward(c.face)*c.speed);
                if(!Valley.Headless){
                    duchess??=new Duchess88();
                    duchess.Pose(data.World(c.at),data.Orientation(c.at,c.face),c.speed,Phase==2);
                }
                var fence=Matrix4x4.TRS(data.World(Prop(2).at,0),Quaternion.Euler(0,Prop(2).face*Mathf.Rad2Deg,0),Vector3.one);
                for(int side=-1;side<=1;side+=2){
                    Box(fence,H.events16Wood,new Vector3(0,.64f,2.6f*side),new Vector3(.17f,1.28f,.17f));
                    Box(fence,H.events16CoatD,new Vector3(0,1.25f,2.6f*side),new Vector3(.2f,.13f,.2f));
                }
                ref var bus=ref Prop(1);
                coach??=new Manners22Vehicles();
                coach.Begin();
                float busTravel=Vector2.Dot(bus.at-Start,Forward(bus.face));
                coach.Add(-84,2,Matrix4x4.TRS(data.World(bus.at,.01f),data.Orientation(bus.at,bus.face),Vector3.one),busTravel,0);
                coach.Draw();
            }
            internal override void Cleared(){base.Cleared();coach?.Dispose();coach=null;duchess?.Clear();duchess=null;}
        }
    }
}
