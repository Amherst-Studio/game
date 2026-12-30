using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        CastRig readerVerse127;
        Props32Dress.Outfit vestVerse127;
        Material velvetVerse127;
        internal void ClearVerse127(){
            if(vestVerse127?.skin)Destroy(vestVerse127.skin.gameObject);
            if(velvetVerse127)Destroy(velvetVerse127);
            readerVerse127=null;vestVerse127=null;velvetVerse127=null;
        }
        void DressVerse127(CastRig rig){
            if(readerVerse127!=rig){
                ClearVerse127();
                readerVerse127=rig;
                vestVerse127=props32Dress.Put(rig,"vest");
                // The work vest comes with a hard hat. Keep just the fitted cloth.
                if(vestVerse127?.gear?.filter){
                    Destroy(vestVerse127.gear.filter.gameObject);
                    vestVerse127.gear=null;
                }
                if(vestVerse127?.skin){
                    velvetVerse127=Valley.NewMaterial("Lit");
                    velvetVerse127.SetColor("_BaseColor",new Color(.34f,.065f,.14f));
                    velvetVerse127.SetFloat("_Smoothness",.16f);
                    vestVerse127.skin.sharedMaterial=velvetVerse127;
                }
            }
            props32Dress.Step();
            // Show defers unfinished cuts close to the camera.
            if(vestVerse127?.pair?.far)vestVerse127.Show((rig.body.position-Valley.CamPos).sqrMagnitude);
        }
        partial void PoseVerse127(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if((uint)folk>1)return;
            var h=Events16Host.Live;
            float t=h.Exhibits124Beat;
            var tr=rig.body;
            var up=Vector3.up;
            var right=tr.right;
            var front=tr.forward;
            float wave=Mathf.Sin(4*t+folk);
            bool reader=kind==62;
            if(reader&&folk==1)DressVerse127(rig);
            if(reader&&act==4&&Events16Host.Sit215Verse){
                // Both hips must land on the cushion even on a sloping verge.
                float sit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,2.5f,t));
                var hip=rig.pelvis.position;
                rig.seat.Apply(.3f,sit,.32f);
                h.Verse127Seat(folk,out var target,out var turn);
                tr.rotation=Quaternion.Slerp(tr.rotation,turn,sit);
                tr.position+=Vector3.Lerp(hip,target,sit)-rig.pelvis.position;
                front=tr.forward;right=tr.right;
            }else if(reader&&act is 1 or 7){
                // Freeze halfway through a stride until someone grants a breath.
                rig.walk.Apply(folk==0?.18f:.68f);
                rig.spine.RotateAround(rig.spine.position,right,9+3*wave);
            }else if(reader&&act==6){
                rig.spine.RotateAround(rig.spine.position,right,-16*Events16Host.Campus124Beat(t,0,2));
            }else if(!reader){
                rig.spine.RotateAround(rig.spine.position,right,act==6?21:6+4*wave);
                rig.head.RotateAround(rig.head.position,right,act==4?10*wave:4*wave);
            }
            var hand=rig.right;
            var point=hand.upper.position+front*.4f-up*.22f;
            if(act==7||act==2)point=hand.upper.position+(h.Exhibits124Target-hand.upper.position).normalized*.63f;
            else if(act==1||act==5)point+=right*(.19f*wave)+up*(.45f+.12f*wave);
            else if(act==6)point=rig.spine.position+front*.23f+up*.09f;
            else if(act==4&&!reader)point+=front*.08f+up*(wave*.14f);
            Grip77(hand,point,right-up,front,up,.026f);
            if(reader&&folk==0){
                var grip=rig.left.upper.position+front*.37f-right*.05f-up*(act==4?.27f:.14f);
                Grip77(rig.left,grip,-right-up,up,front,.03f);
            }else if(act==1||act==5)Wave31(rig,Mathf.Repeat(t,1.55f));
            ref var pose=ref h.exhibits124Pose[folk];
            pose.left=Center77(rig.left,.03f);
            pose.turn=tr.rotation;
            pose.head=Break61Mouth(rig,out _);pose.face=rig.head.rotation*rig.face61;
            pose.frame=Time.frameCount;
        }
    }

    public sealed partial class Events16Host
    {
        internal void Verse127Seat(int folk,out Vector3 hip,out Quaternion turn){
            var data=events16Game.TownData;
            var p=events16At;
            turn=data.Orientation(p,events16Prop[0].face);
            hip=data.World(p,events16Game.TownView.WalkLift(p))+turn*new Vector3(2.75f+.61f*folk,.637f,-.24f);
        }

        sealed partial class ReadingVerse127
        {
            internal override void Cleared(){
                host.events16Game?.ClearVerse127();
                base.Cleared();
            }
            protected override int Cue=>Phase switch{3 or 6=>1,4 or 7=>2,21 or 22=>0,_=>-1};
            protected override void Animate(Homecoming g,WorldData data){
                float t=Beat;
                for(int i=0;i<2;i++){
                    bool raised=Phase==(i==0?3:6);
                    float tilt=Phase==0?42*Campus124Beat(Mathf.Repeat(t+3*i,6),0,2.5f):
                        raised?Ease(0,.34f,t)*(20+4*Mathf.Sin(t*5)):
                        Phase==(i==0?4:7)?20*(1-Ease(0,.23f,t)):0;
                    Set(i==0?"Pedal0":"Pedal1",new Vector3(i==0?-1.6f:1.04f,.097f,-.405f),Quaternion.Euler(-tilt,0,0));
                }
                float turn=Ending?Ease(0,1.2f,t):0;
                Set("Dot",new Vector3(3.05f,0,-.25f),Quaternion.Euler(0,360*turn,0));
                float lean=Ending?(Other?0:-90*turn):0;
                float sway=Phase==0?15*Mathf.Sin(t*Mathf.PI/1.5f):0;
                Set("Hook",new Vector3(3.05f,.44f,-.79f),Quaternion.Euler(lean,Other?360*turn:0,sway))
                    .localScale=Vector3.one*(1.42f-.42f*turn);
                Wear("Folio",First.left+First.turn*new Vector3(.109f,.095f,0),First.turn*Quaternion.Euler(-18,12,0),First.Seen);
            }
        }

        sealed partial class ListVerse127
        {
            protected override int Cue=>Phase switch{3 or 5 or 22=>0,4=>1,6 or 21=>2,_=>-1};
            protected override void Animate(Homecoming g,WorldData data){
                float t=Beat;
                float feed=Phase<3?.16f+.04f*Mathf.Sin(t*Mathf.PI):
                    Phase==3?.16f+.84f*Ease(0,7.6f,t):Phase==5?1-.32f*Events16Host.Campus124Beat(t,0,3):1;
                float lift=Phase<6?0:Phase==6?Ease(.35f,2.65f,t):1;
                float print=Ending?Ease(.25f,2.1f,t):0;
                float march=Other?Ease(2,9.6f,t):0;
                float strip=feed*(1-(Other?.96f*Ease(0,7.4f,t):.89f*print));
                Set("Crank",new Vector3(-3.55f,1.45f,.348f),Quaternion.Euler(0,0,strip*1440));
                Set("Tape",new Vector3(-2.72f,.915f,0),Straight).localScale=new Vector3(strip,1,1);
                Set("Stop",new Vector3(3.61f,1.04f+(Phase==4?.055f*Mathf.Abs(Mathf.Sin(t*4)):Phase==6?-.056f:0),.02f),Straight);
                Set("Hood",new Vector3(2.6f,1.83f+.5f*lift,.287f),Straight,lift<1).localScale=new Vector3(1,1-lift,1);
                float center=2.6f-4.25f*march;
                for(int i=0;i<2;i++){
                    ref var pose=ref host.exhibits124Pose[i];
                    Wear(i==0?"Mask0":"Mask1",pose.head+pose.face*new Vector3(0,-.02f,.009f),pose.face,pose.Seen);
                    float step=Mathf.Sin(march*28*Mathf.PI+i*Mathf.PI);
                    var foot=new Vector3(center+(i==0?-.52f:.52f),.887f+.026f*Mathf.Max(0,step),0);
                    float bob=Other?.034f*step:Ending&&i==0?.066f*Mathf.Sin(8*t):.014f*Mathf.Sin(t*4+i);
                    Set(i==0?"Boot0":"Boot1",foot,Quaternion.Euler(0,0,Other?3*step:0));
                    Set(i==0?"Tin0":"Tin1",foot+Up*bob,Quaternion.Euler(9*bob,Other?-22*print:11*Mathf.Sin(2*t+i),0));
                    // Local X reads right to left from the road.
                    Set(i==0?"Badge1":"Badge0",foot+new Vector3(0,.13f+bob,.244f),Straight,Ending&&!Other)
                        .localScale=Vector3.one*print;
                }
                Set("Title",new Vector3(center,1.21f,.249f),Straight,Other).localScale=new Vector3(print,1,1);
            }
        }
    }
}
