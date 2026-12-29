using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class DogView81
        {
            internal readonly GameObject root81;
            internal readonly Transform coat81,head81,jaw81,tail81,paw81;
            internal readonly Transform[] upper81=new Transform[4],lower81=new Transform[4],feet81=new Transform[4];
            internal readonly Vector3[] anchors81=new Vector3[4];
            internal readonly bool[] grounded81=new bool[4];
            internal bool planted81;
            internal float sit81,bank81,yaw81;

            internal readonly bool lawn;
            internal DogView81(Transform parent,MeshFilter[] parts,Material fur,Mesh coat=null){
                lawn=coat!=null;
                root81=new GameObject(lawn?"Fetch dog":"Police shepherd");
                root81.transform.SetParent(parent,false);
                root81.SetActive(false);
                Transform Part81(string name){
                    var go=new GameObject(name);
                    go.transform.SetParent(root81.transform,false);
                    foreach(var part in parts)if(part.name==name){
                        go.AddComponent<MeshFilter>().sharedMesh=lawn&&name=="Coat81"?coat:part.sharedMesh;
                        go.AddComponent<MeshRenderer>().sharedMaterial=fur;
                        break;
                    }
                    return go.transform;
                }
                coat81=Part81("Coat81");head81=Part81("Head81");
                jaw81=Part81("Jaw81");tail81=Part81("Tail81");
                for(int i=0;i<4;i++){
                    upper81[i]=Part81(i<2?"Front81":"Rear81");
                    lower81[i]=Part81(i<2?"Foreleg81":"Hindleg81");
                    feet81[i]=Part81("Paw81");
                }
                paw81=feet81[0];
                Blur129.Track(root81.transform);
            }

            internal void Show81(bool visible){
                if(root81.activeSelf==visible)return;
                root81.SetActive(visible);
                if(visible)return;
                sit81=bank81=0;planted81=false;
                System.Array.Clear(grounded81,0,4);
            }
        }

        void StartViews81(){
            if(Valley.Headless)return;
            var model=Resources.Load<GameObject>("Props32Town/Shepherd81");
            var fur=Resources.Load<Material>("Props32Town/Wild");
            if(!model||!fur){Debug.LogError("Police shepherd or coat material missing");return;}
            var parts=model.GetComponentsInChildren<MeshFilter>(true);
            foreach(var d in dogs81)d.view81=new DogView81(street13Root,parts,fur);
        }

        static float Lift81(Dog81 d){
            float t=d.time81;
            switch(d.mode81){
                case DogMode81.Exit:return .48f*(1-Mathf.Clamp01(t/.42f))+.26f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.42f));
                case DogMode81.Leap:return .39f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.36f));
                case DogMode81.Toss:return .46f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.54f));
                case DogMode81.Dodge:return .33f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.32f));
                default:return d.hop81>0?d.height81*Mathf.Sin(Mathf.PI*Mathf.Clamp01(d.hop81/.4f)):0;
            }
        }

        // Fetch lanes have already excluded every raised walk.
        Vector3 DogFloor81(DogView81 v,Vector2 p)=>v.lawn?data.World(p,.009f):Ground81(p);

        void DrawDog81(Dog81 d,float dt,Vector3 bitePoint){
            var v=d.view81;
            if(v==null)return;
            var mode=d.mode81;
            float t=d.time81,phase=d.phase81,cycle=phase*(2*Mathf.PI);
            bool bite=mode==DogMode81.Bite,limp=mode==DogMode81.Limp;
            bool roll=mode==DogMode81.Toss&&t<.54f,fast=d.speed81>6;
            bool air=roll||mode==DogMode81.Exit||mode==DogMode81.Dodge||mode==DogMode81.Leap||d.hop81>0;
            bool move=!air&&d.speed81>.05f;
            bool sitting=mode==DogMode81.Guard||mode==DogMode81.Sit||mode==DogMode81.Toss&&t>.9f;
            float yaw=d.yaw81*Mathf.Rad2Deg;
            if(!v.root81.activeSelf){v.yaw81=yaw;v.Show81(true);}
            float lean=move?-Mathf.Clamp(Mathf.DeltaAngle(v.yaw81,yaw)/Mathf.Max(.001f,dt)*.038f,-16,16):0;
            v.bank81=Mathf.MoveTowards(v.bank81,lean,160*dt);
            v.yaw81=yaw;
            v.sit81=Mathf.MoveTowards(v.sit81,sitting?1:0,dt*3.6f);
            float sit=v.sit81;
            float breath=Mathf.Sin(5*t),pull=Mathf.Cos((d==event81?elapsed81:t)*2*Mathf.PI/.45f);
            float bark=sitting?Mathf.Pow(Mathf.Max(0,Mathf.Cos(t*5)),8):0;
            float bob=move?(fast?-.047f*Mathf.Cos(2*cycle-1.4f):-.019f*Mathf.Cos(2*cycle-2)):0;
            float pitch=-29*sit+(move&&fast?9*Mathf.Cos(cycle-.76f):0);
            float bank=v.bank81;
            if(limp){bob-=.036f*(1+Mathf.Cos(cycle));bank+=10;}
            if(air)pitch=mode==DogMode81.Leap?-18:mode==DogMode81.Exit?13:0;
            if(roll)bank=360*t/.54f;
            if(mode==DogMode81.Toss&&!roll)bob-=.2f*Mathf.Clamp01((1.24f-t)*1.7f);
            if(bite){pitch=d.leg81?19:-24;bank=(d==event81&&Right81?-1:1)*9*pull;}
            var ground=DogFloor81(v,d.map81);
            var facing=Quaternion.Euler(0,yaw,0);
            var body=facing*Quaternion.Euler(pitch,0,bank);
            var center=ground+Vector3.up*(.52f+Lift81(d)+bob-.153f*sit+.005f*breath);
            float look=0;
            if(!coop16Client&&d.seen81&&(d.last81-d.map81).sqrMagnitude>.02f)
                look=Mathf.Clamp(Mathf.DeltaAngle(yaw,Heading(d.last81-d.map81)*Mathf.Rad2Deg),-48,48);
            else if(mode==DogMode81.Search)look=36*Mathf.Sin(t*4);
            float nod=bite?(d.leg81?37:-12):move?9:mode==DogMode81.Search?27:-6-15*bark;
            var head=facing*Quaternion.Euler(nod,look,bite?pull*11:bank*.35f);
            if(roll||air)head=body;
            var neck=body*new Vector3(0,.16f,.35f);
            // Rotate the body around the teeth so each pull stays on the limb.
            if(bite&&bitePoint!=default){
                body*=Quaternion.Euler(5*pull,8*pull,0);
                neck=body*new Vector3(0,.16f,.35f);
                center=bitePoint-head*new Vector3(0,.011f,.218f)-neck;
            }
            var skull=center+neck;
            v.coat81.SetPositionAndRotation(center-body*Vector3.up*.52f,body);
            v.head81.SetPositionAndRotation(skull,head);
            float open=bite?13+3*pull:mode==DogMode81.Leap?39:move?19+6*Mathf.Sin(cycle*2):5+28*bark;
            v.jaw81.SetPositionAndRotation(skull+head*new Vector3(0,.025f,.09f),head*Quaternion.Euler(open,0,0));
            v.tail81.SetPositionAndRotation(center+body*new Vector3(0,-.01f,-.355f),
                body*Quaternion.Euler(54*sit+(fast?24:0)+7*breath,17*Mathf.Sin(t*8),0));
            for(int i=0;i<4;i++)Leg81(v,i,d.map81,ground,center,body,facing,phase,move,fast,air,bite,limp,roll);
            v.planted81=v.grounded81[0];
        }

        void Leg81(DogView81 v,int i,Vector2 map,Vector3 ground,Vector3 center,Quaternion body,Quaternion facing,
            float phase,bool move,bool fast,bool air,bool bite,bool limp,bool roll){
            bool fore=i<2,left=(i&1)==0;
            float sign=fore?1:-1,side=left?-.085f:.085f;
            var hip=center+body*new Vector3(side,0,sign*.25f);
            var forward=facing*Vector3.forward;
            // Offset the trailing pair by half a cycle. At trot, diagonal pairs land together.
            float offset=fast?i*.077f+(fore?0:.346f):fore==left?0:.5f;
            float p=Mathf.Repeat(phase-offset,1),stance=fast?.175f:.414f;
            float swing=Mathf.Clamp01((p-stance)/(1-stance));
            float stride=fast?3.15f:1.24f;
            float reach=move?stride*(p<stance?stance*.5f-p:-stance*.5f*Mathf.Cos(Mathf.PI*swing)):0;
            float up=move?(fast?.28f:.115f)*Mathf.Sin(Mathf.PI*swing):0;
            bool hurt=limp&&i==0;
            if(hurt){up=.165f;reach=.09f;}
            if(!fore)reach+=v.sit81*.12f;
            var foot=ground+facing*new Vector3(side,.04f+up,sign*.25f+reach);
            if(air||bite&&fore){
                var local=roll?new Vector3(0,-.23f,-sign*.13f):new Vector3(0,-.24f,sign*(bite?.18f:.37f));
                foot=hip+body*local;
                if(!roll)foot.y=Mathf.Max(foot.y,ground.y+.04f);
            }
            // A hanging dog must follow a running victim without stretching its hind legs.
            if(bite&&!fore){
                foot=hip+body*new Vector3(0,-.43f,-.12f);
                foot.y=Mathf.Max(ground.y+.04f,foot.y);
            }
            bool contact=!air&&!hurt&&!bite&&(!move||p<stance);
            if(contact){
                // Keep a world anchor through the stance, even when the dog turns.
                if(!v.grounded81[i]||(v.anchors81[i]-foot).sqrMagnitude>.36f){
                    var delta=foot-ground;
                    foot.y=DogFloor81(v,map+new Vector2(delta.x,-delta.z)).y+.04f;
                    v.anchors81[i]=foot;
                }
                foot=v.anchors81[i];
            }
            if(contact&&move&&fore&&!v.grounded81[i])
                WaterStep107(foot,foot.y-.04f,new Vector2(forward.x,-forward.z),fast?5:2,.4f);
            v.grounded81[i]=contact;
            var axis=foot-hip;
            float length=Mathf.Max(.001f,axis.magnitude);
            axis/=length;
            var joint=Vector3.ProjectOnPlane((roll?body*Vector3.forward:forward)*-sign,axis).normalized;
            float along=Mathf.Clamp((length*length+.25f*.25f-.26f*.26f)/(2*length),0,length);
            float bend=Mathf.Sqrt(Mathf.Max(0,.25f*.25f-along*along));
            var knee=hip+axis*along+joint*bend;
            var basis=roll?body:facing;
            var down=basis*Vector3.down;
            var scale=new Vector3(1,Mathf.Max(1,length/.51f),1);
            v.upper81[i].localScale=v.lower81[i].localScale=scale;
            v.upper81[i].SetPositionAndRotation(hip,Quaternion.FromToRotation(down,knee-hip)*basis);
            v.lower81[i].SetPositionAndRotation(knee,Quaternion.FromToRotation(down,foot-knee)*basis);
            v.feet81[i].SetPositionAndRotation(foot,basis*Quaternion.Euler(up*180,0,0));
        }
    }
}
