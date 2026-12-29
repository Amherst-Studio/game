using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly Swim30State[] strokesPond84={new(),new()};
        readonly float[] splashPond84=new float[2];
        internal bool RigPond84(int folk,out Transform body,out Transform head){
            body=head=null;
            if(events16Cast==null)return false;
            foreach(var s in events16Cast)if(s.seen&&s.folk==folk&&s.held is CastRig cr){
                body=cr.body;head=cr.head;return true;
            }
            return false;
        }
        partial void PosePond84(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            var host=Events16Host.Live;
            var tr=rig.body;
            var f=tr.forward;var r=tr.right;var u=Vector3.up;
            if(kind==22&&folk==0&&act is 1 or 3||kind==23&&act==2){
                rig.seat.Apply(.3f,1,.32f);
                var seat=tr.position+u*(kind==22?.59f:.9f)+f*(kind==22?-.06f:.15f)+r*(kind==22?0:.36f);
                tr.position+=seat-rig.pelvis.position;
                return;
            }
            if(kind>21)return;
            if(folk==1||folk==2){
                if(act==10){
                    var bag=rig.right.upper.position+r*.12f-u*.51f+f*.15f;
                    Grip77(rig.right,bag,r-u,f,r,.023f);
                    host.BagPond84(bag,tr.rotation);
                }
                return;
            }
            if(folk==0&&act==0){
                if(kind==20)tr.RotateAround(rig.pelvis.position,f,6*Mathf.Sin(Valley.Time*2.3f));
                var cup=rig.right.upper.position+r*.13f-u*.31f+f*.32f;
                Grip77(rig.right,cup,r-u,f,u,.044f);
                host.CupPond84(cup,Quaternion.LookRotation(f));
            }
            if(act>=2){
                int i=folk==0?0:1;
                var s=strokesPond84[i];
                if(s.owner!=rig||s.clock==0)s.Start();
                float level=Neighborhood.Swim21PondLevel(false);
                Vector2 map=new(tr.position.x,-tr.position.z);
                rig.idle.Apply(0);
                float pace=act switch {2=>1.45f,3=>2.12f,4=>.85f,_=>0};
                Swim30Shape(s,rig,f,r,pace,pace>.4f,level,data.Height(map),act==6?.58f:act==8?.42f:0,0,dt);
                if(act is 7 or 8){
                    var grip=rig.head.position+f*.49f-u*.35f;
                    Reach(rig.right.upper,rig.right.lower,rig.right.wrist,grip+r*.16f,r-u);
                    Reach(rig.left.upper,rig.left.lower,rig.left.wrist,grip-r*.16f,-r-u);
                }
                if(act!=6&&(splashPond84[i]-=dt)<=0){
                    Swim21Splash(map,level,act==3?7:3,.55f);splashPond84[i]=pace>0?.8f/pace:1.3f;
                }
                if(folk==3)host.SnorkelPond84(rig.head.position,f,r,level,act==6);
            }
            if(folk==0){
                host.ShortsPond84(rig.pelvis.position,rig.left.thigh.position,rig.left.knee.position,rig.right.thigh.position,rig.right.knee.position);
                if(kind==21&&act>=2){
                    host.FinPond84(rig.left.ankle.position,rig.left.toe.position);
                    host.FinPond84(rig.right.ankle.position,rig.right.toe.position);
                }
            }
        }
    }

    public sealed partial class Events16Host
    {
        Mesh cubePond84,cupPond84;
        Material redPond84,bluePond84,orangePond84;
        static Material DyePond84(Color color){
            var m=Valley.NewMaterial("Lit");
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.28f);return m;
        }
        void ReadyPond84(){
            if(cubePond84)return;
            var v=new List<Vector3>(96);var t=new List<int>(240);
            Events16BoxAdd(v,t,Vector3.one*-.5f,Vector3.one*.5f);
            cubePond84=Events16Finish("Upholstery",v,t);
            v.Clear();t.Clear();
            // Tapered outside, lip, inside and bottom.
            for(int i=0;i<20;i++){
                var d=Quaternion.Euler(0,18*i,0)*Vector3.forward;
                v.Add(d*.034f-Vector3.up*.065f);v.Add(d*.05f+Vector3.up*.065f);
                v.Add(d*.046f+Vector3.up*.065f);v.Add(d*.03f-Vector3.up*.06f);
            }
            for(int i=0;i<20;i++){
                int a=i*4,b=(i+1)%20*4;
                for(int j=0;j<3;j++){
                    var normal=j==1?Vector3.up:v[a]*(j==0?1:-1);
                    Events16Tri(v,t,a+j,b+j,a+j+1,normal);
                    Events16Tri(v,t,a+j+1,b+j,b+j+1,normal);
                }
                Events16Tri(v,t,0,a,b,Vector3.down);Events16Tri(v,t,3,a+3,b+3,Vector3.up);
            }
            cupPond84=Events16Finish("Party cup",v,t);
            redPond84=DyePond84(new Color(.85f,.035f,.04f));
            bluePond84=DyePond84(new Color(.025f,.26f,.32f));
            orangePond84=DyePond84(new Color(1,.42f,.025f));
        }
        void DropPond84(){
            Events16DropMesh(ref cubePond84);Events16DropMesh(ref cupPond84);
            Events16Drop(ref redPond84);Events16Drop(ref bluePond84);Events16Drop(ref orangePond84);
        }
        void PartPond84(Vector3 p,Quaternion q,Vector3 size,Material m,bool soft=false){
            events20Props.Put(soft?events16Ball:cubePond84,m,Matrix4x4.TRS(p,q,size),cast:true);
        }
        internal void BagPond84(Vector3 p,Quaternion turn){
            ReadyPond84();
            PartPond84(p,turn,new(.27f,.045f,.045f),events16Strap);
            for(int sign=-1;sign<=1;sign+=2)
                PartPond84(p+turn*new Vector3(sign*.12f,-.075f,0),turn,new(.04f,.16f,.04f),events16Strap);
            PartPond84(p-Vector3.up*.26f,turn,new(.52f,.31f,.31f),bluePond84,true);
        }
        internal void CupPond84(Vector3 center,Quaternion q){
            ReadyPond84();
            events20Props.Put(cupPond84,redPond84,Matrix4x4.TRS(center,q,Vector3.one));
            PartPond84(center+Vector3.up*.06f,q,new(.103f,.009f,.103f),events16Lit,true);
        }
        internal void FinPond84(Vector3 heel,Vector3 toe){
            var d=(toe-heel).normalized;
            PartPond84(toe+d*.115f,Quaternion.LookRotation(d),new(.14f,.035f,.36f),orangePond84);
        }
        internal void ShortsPond84(Vector3 hip,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            ReadyPond84();
            var q=Quaternion.LookRotation(Vector3.Cross(c-a,hip-(b+d)*.5f),hip-(b+d)*.5f);
            PartPond84(hip,q,new(.41f,.26f,.32f),bluePond84,true);
            Leg(a,b);Leg(c,d);
            void Leg(Vector3 top,Vector3 knee){
                var turn=Quaternion.FromToRotation(Vector3.down,knee-top);
                PartPond84(Vector3.Lerp(top,knee,.28f),turn,new(.231f,.405f,.265f),bluePond84,true);
                PartPond84(Vector3.Lerp(top,knee,.52f),turn,new(.21f,.052f,.23f),orangePond84,true);
            }
        }
        internal void SnorkelPond84(Vector3 p,Vector3 f,Vector3 r,float level,bool hidden){
            ReadyPond84();
            var q=Quaternion.LookRotation(f);
            PartPond84(p+f*.11f,q,new(.21f,.088f,.086f),events16Dark,true);
            p+=r*.13f;
            float h=hidden?Mathf.Max(.42f,level+.23f-p.y):.43f;
            PartPond84(p+Vector3.up*h*.5f,q,new(.033f,h,.033f),orangePond84);
            PartPond84(p+Vector3.up*h,q,new(.045f,.068f,.045f),redPond84);
            if(hidden)for(int i=-2;i<=2;i++){
                var reed=p+r*(.14f*i)+f*.3f;reed.y=level;
                PartPond84(reed,q*Quaternion.Euler(0,0,i*8),new(.021f,.73f,.021f),events16CoatA);
            }
        }
        void DrawPond84(Homecoming g,WorldData data){
            ReadyPond84();
            var u=Vector3.up;var id=Quaternion.identity;
            var lead=events16Folk[0];
            Quaternion turn=Quaternion.Euler(0,lead.face*Mathf.Rad2Deg,0);
            if(events16Kind<=21){
                var p=new Vector3(events16Goal.x,Neighborhood.Swim21PondLevel(false),-events16Goal.y);
                PartPond84(p,id,new(1.1f,.85f,1.1f),orangePond84,true);
                PartPond84(p+u*.55f,id,new(.18f,1.25f,.18f),events16Lit);
                PartPond84(p+u*1.14f+Vector3.right*.29f,id,new(.71f,.39f,.04f),redPond84);
                for(int i=1;i<=2;i++){
                    var v=events16Folk[i];
                    PartPond84(data.World(v.at,.04f),id,new(.8f,.05f,1.66f),i==1?bluePond84:redPond84);
                }
            }else if(events16Kind==22){
                var p=data.World(events16Home,.01f);
                if(lead.act84 is 0 or 2)turn=Quaternion.LookRotation(new Vector3(events16Goal.x-events16Home.x,0,events16Home.y-events16Goal.y));
                void Pad(Vector3 offset,Vector3 size,Material mat,bool round=false)=>PartPond84(p+turn*offset,turn,size,mat,round);
                Pad(new(0,.29f,0),new(1.96f,.24f,.94f),bluePond84);
                Pad(new(0,.7f,-.39f),new(1.94f,.77f,.24f),bluePond84);
                for(int i=-1;i<=1;i++){
                    float loose=lead.act84==3?Mathf.Abs(i):0;
                    Pad(new(i*(.55f+.74f*loose),.47f-.37f*loose,.085f+.55f*loose),new(.54f,.18f,.72f),bluePond84);
                }
                for(int i=-1;i<=1;i+=2){
                    Pad(new(i*.92f,.58f,0),new(.21f,.44f,.95f),bluePond84);
                    for(int j=-1;j<=1;j+=2)Pad(new(i*.8f,.12f,j*.34f),new(.105f,.255f,.255f),events16Dark,true);
                    var v=events16Goal-events16At;
                    var atEnd=Quaternion.LookRotation(new Vector3(v.x,0,-v.y));
                    var end=data.World(events16Goal,.4f)+atEnd*new Vector3(i*(lead.act84==3?1.65f:.75f),0,.95f);
                    PartPond84(end,atEnd,new(1.47f,.8f,.86f),events16Wood);
                    for(int j=-1;j<=1;j+=2)PartPond84(end+atEnd*Vector3.right*j*.43f,atEnd,new(.045f,.82f,.88f),events16Strap);
                }
            }else if(events16Kind==23&&g.RigPond84(0,out var body,out var head)){
                var f=body.forward;var r=body.right;
                var p=head.position+u*.18f;
                PartPond84(p,turn,new(.69f,.73f,.72f),events16Lit,true);
                PartPond84(p+f*.42f-u*.06f,turn,new(.42f,.145f,.51f),orangePond84,true);
                PartPond84(p+f*.42f-u*.08f,turn,new(.39f,.02f,.52f),events16Dark,true);
                PartPond84(p-u*.61f,turn,new(.78f,.88f,.69f),events16Lit,true);
                for(int j=-1;j<=1;j+=2){
                    PartPond84(p+r*(j*.22f)+f*.25f+u*.07f,turn,Vector3.one*.095f,events16Dark,true);
                    PartPond84(p+r*(j*.36f)-u*.62f,turn*Quaternion.Euler(-24,0,j*18),new(.25f,.68f,.39f),events16CoatD,true);
                }
                if(lead.act84!=3)PartPond84(p-u*.86f-f*.39f,turn*Quaternion.Euler(-30,0,0),new(.32f,.24f,.52f),events16Lit,true);
            }else if(events16Kind==24&&events16Phase<=3){
                var p=new Vector3(events16Goal.x,Neighborhood.Swim21PondLevel(true)+.035f,-events16Goal.y);
                PartPond84(p,id,new(.32f,.1f,.29f),orangePond84,true);
                PartPond84(p+u*.09f,id,new(.17f,.12f,.15f),redPond84);
                if(events16Phase<3)PartPond84(p+u*.125f,id,new(.176f,.015f,.16f),events16Lit);
                else{
                    PartPond84(p+u*.2f-Vector3.right*.07f,id,new(.012f,.16f,.16f),redPond84);
                    PartPond84(p+u*.165f,id,new(.12f,.045f,.045f),events16Dark,true);
                    PartPond84(p+u*.19f,id,new(.017f,.01f,.017f),orangePond84,true);
                }
            }
        }
    }
}
