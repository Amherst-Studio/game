#if AMHERST_TESTS
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Weight134RearW=368,Weight134RearH=207;
        RenderTexture Weight134Play;
        Texture2D Weight134Rear;

        // Read the actual play view after URP, including its framing and any camera obstruction.
        void Weight134Behind(int n){
            var before=RenderTexture.active;
            ScreenCapture.CaptureScreenshotIntoRenderTexture(Weight134Play);
            var small=RenderTexture.GetTemporary(Weight134RearW,Weight134RearH,0,RenderTextureFormat.ARGB32);
            Graphics.Blit(Weight134Play,small);
            RenderTexture.active=small;
            Weight134Rear.ReadPixels(new Rect(0,0,Weight134RearW,Weight134RearH),n*Weight134RearW,0,false);
            RenderTexture.active=before;
            RenderTexture.ReleaseTemporary(small);
        }

        struct Weight134Gauge
        {
            bool down,tip,ready;
            Vector3 pin;
            Quaternion calf;
            float y,knee;
            internal float slip,fall,turn,flex;
            internal void Read(BodySide side,in Folk9Foot foot){
                bool toe=foot.OnToe;
                var ankle=side.ankle.position;
                var at=toe?side.toe.position:ankle;
                float bend=Vector3.Angle(side.knee.position-side.thigh.position,ankle-side.knee.position);
                if(down&&foot.Planted&&toe==tip)slip=Mathf.Max(slip,Vector3.Distance(at,pin)*1000);
                else pin=at;
                down=foot.Planted;
                tip=toe;
                if(ready){
                    flex=Mathf.Max(flex,Mathf.Abs(knee-bend));
                    fall=Mathf.Max(fall,1000*(y-ankle.y));
                    turn=Mathf.Max(turn,Quaternion.Angle(side.knee.rotation,calf));
                }
                knee=bend;
                calf=side.knee.rotation;
                y=ankle.y;
                ready=true;
            }
        }

        struct Weight134Posture
        {
            internal Weight134Gauge left,right;
            internal float pitch,knee,head,low,back,arm,stepRise;
            internal float sumTorso,sumKnee,sumHead;
            internal int samples,treads;
            internal float face,palm;
            bool measuring;
            float previousTread,previousHip,hipDrop;
            static float Bend(BodySide side)=>Vector3.Angle(side.knee.position-side.thigh.position,
                side.ankle.position-side.knee.position);
            internal void Read(Homecoming game,string name,int n,int drive,float demand){
                var rig=game.activePerson;
                var f=game.walker.forward;
                var shoulders=Weight134Shoulders(rig);
                var hip=rig.pelvis.position;
                if(n>0)hipDrop=Mathf.Max(hipDrop,previousHip-hip.y);
                previousHip=hip.y;
                pitch=Weight134Angle(shoulders-hip,f);
                head=Vector3.Dot(rig.head.position-shoulders,f);
                ref var b=ref game.Weight134Motion;
                left.Read(rig.left,game.folk9Left);
                right.Read(rig.right,game.folk9Right);
                knee=Bend(b.Support<0?rig.left:rig.right);
                var shoe=b.Support<0?game.Weight134Left:game.Weight134Right;
                bool mid=shoe.Planted&&shoe.Stance>.32f&&shoe.Stance<.67f;
                bool steady=mid&&n<drive&&b.Speed>=demand*.94f&&!b.Braking;
                if(name=="down"||name=="up")steady=mid&&n>65&&n<drive;
                if(steady){
                    sumTorso+=pitch;
                    sumKnee+=knee;
                    sumHead+=head;
                    samples++;
                }
                if(n>=drive&&n<=drive+40){
                    back=Mathf.Min(pitch,back);
                    low=Mathf.Max(low,game.walker.position.y+b.Height*.54f-hip.y);
                }
                if(shoe.Planted){
                    if(measuring&&Mathf.Abs(shoe.Site.Y-previousTread)>.14f){
                        stepRise=Mathf.Max(stepRise,Mathf.Abs(shoe.Site.Y-previousTread));
                        treads++;
                    }
                    previousTread=shoe.Site.Y;
                    measuring=true;
                }
                if(name=="wall"){
                    var solid=game.m10Block;
                    float clearance=solid.Distance(new Vector2(rig.head.position.x,-rig.head.position.z),out _);
                    float near=Mathf.Min(solid.Distance(new Vector2(rig.left.wrist.position.x,-rig.left.wrist.position.z),out _),
                        solid.Distance(new Vector2(rig.right.wrist.position.x,-rig.right.wrist.position.z),out _));
                    face=n==0?clearance:Mathf.Min(face,clearance);
                    palm=n==0?near:Mathf.Min(palm,near);
                    if(clearance>.45f)arm=Mathf.Max(arm,game.Weight134Brace);
                }
            }

            internal void Report(Homecoming game,string name){
                float p=sumTorso/Mathf.Max(1,samples),k=sumKnee/Mathf.Max(1,samples),h=sumHead/Mathf.Max(1,samples);
                float slip=Mathf.Max(left.slip,right.slip);
                float turn=Mathf.Max(left.turn,right.turn);
                float drop=Mathf.Max(left.fall,right.fall);
                float flex=Mathf.Max(left.flex,right.flex);
                bool good=slip<15;
                if(name=="walk"||name=="jog"||name=="sprint")
                    good&=hipDrop<(name=="walk"?.038f:.065f)&&flex<28;
                if(name=="walk")good&=samples>=5&&p>=2&&p<=4&&k>=5&&k<=15&&h<.068f;
                if(name=="jog")good&=samples>=4&&p>=4&&p<=14&&k>=11&&k<=46;
                if(name=="down")good&=samples>=4&&p<2&&k>14;
                if(name=="wall")good&=face>.125f&&palm>=-.01f&&palm<.15f&&arm>.1f;
                if(name=="stop-sprint")good&=back< -4&&low>.075f;
                if(name=="stairs"||name=="stairs-down")good&=treads>=5&&stepRise<.25f&&turn<19.5f&&drop<=63.75f;
                game.Move10Line(good,Move10F($"weight134 pose {name} mid={samples} trunk={p:F2} knee={k:F2} head={h*1000:F1}mm brakePitch={back:F1} sink={low:F3} lock={slip:F2}mm calf={turn:F2}deg bendDelta={flex:F2}deg hipDrop={hipDrop*1000:F1}mm drop={drop:F1}mm treads={treads} maxRise={stepRise:F3}m face={face:F3} wrist={palm:F3} earlyBrace={arm:F2}"));
            }
        }

        void Weight134Rest(){
            var rig=activePerson;
            var shoulders=Weight134Shoulders(rig);
            var f=walker.forward;
            float pitch=Weight134Angle(shoulders-rig.pelvis.position,f);
            float head=Vector3.Dot(rig.head.position-shoulders,f);
            float left=Vector3.Angle(rig.left.knee.position-rig.left.thigh.position,rig.left.ankle.position-rig.left.knee.position);
            float right=Vector3.Angle(rig.right.knee.position-rig.right.thigh.position,rig.right.ankle.position-rig.right.knee.position);
            Move10Line(Mathf.Abs(pitch)<3&&Mathf.Min(left,right)>4&&Mathf.Max(left,right)<18&&Mathf.Abs(head)<.062f,
                Move10F($"weight134 rest trunk={pitch:F2} knee={left:F2}/{right:F2} head={head*1000:F1}mm"));
        }
    }
}
#endif
