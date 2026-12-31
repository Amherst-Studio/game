using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static Vector3 Move277Pad(BodySide arm){
            var pad=Arms29Palm(arm);
            return pad+Vector3.Cross(Along77(arm),Across77(arm))*(arm.sign*.25f);
        }

        static Vector3 Move277Wrist(BodySide arm,Vector3 point,Vector3 forward,out Quaternion flat){
            var old=arm.wrist.rotation;
            Palm64(arm,forward,Vector3.down);
            flat=arm.wrist.rotation;
            var goal=point+arm.wrist.position-Move277Pad(arm);
            arm.wrist.rotation=old;
            return goal;
        }

        // Solve after the body blend. A second shoulder correction would move the first palm.
        static void Move277Press(BodySide arm,Vector3 goal,Quaternion flat,Vector3 forward,float w){
            var hand=arm.wrist.rotation;
            var upper=arm.upper.rotation;
            var elbow=arm.lower.localRotation;
            var pole=Vector3.ProjectOnPlane(arm.lower.position-arm.upper.position,arm.wrist.position-arm.upper.position);
            if(pole.sqrMagnitude<.0001f)pole=Vector3.Cross(Vector3.up,forward)*arm.sign-forward*.62f-Vector3.up*.24f;
            Reach(arm.upper,arm.lower,arm.wrist,goal,pole);
            arm.upper.rotation=Quaternion.Slerp(upper,arm.upper.rotation,w);
            arm.lower.localRotation=Quaternion.Slerp(elbow,arm.lower.localRotation,w);
            arm.wrist.rotation=Quaternion.Slerp(hand,flat,w);
        }

        // Test the same supporting palm the animation will use on angled rails.
        Vector3 VaultPalm308(CastRig rig,Vector3 edge,Vector3 forward,float depth){
            var clip=folk9Library.players[rig.person.female?1:0].clips["own_vault"];
            foreach(var grip in clip.hands)if(!grip.left)
                return Point308(grip,edge,forward,depth,rig.WorldSize);
            throw new System.InvalidOperationException("Missing vault palm");
        }

        static Vector3 Point308(People20Library.Grip grip,Vector3 edge,Vector3 forward,float depth,float size)=>
            edge+Vector3.Cross(Vector3.up,forward)*(grip.side*size)+forward*Mathf.Min(grip.depth,depth*.8f);

        // Only the toes bearing weight against the wall need a depth correction.
        static void Brace308(BodySide leg,Vector3 forward,Vector3 edge,float weight){
            float offset=Vector3.Dot(edge-leg.toe.position,forward)-leg.toeHeight;
            var ankle=leg.ankle.position;
            var bend=Vector3.ProjectOnPlane(leg.knee.position-leg.thigh.position,ankle-leg.thigh.position);
            var rotation=leg.ankle.rotation;
            Reach(leg.thigh,leg.knee,leg.ankle,ankle+forward*(Mathf.Clamp(offset,-.08f,.08f)*weight),bend);
            leg.ankle.rotation=rotation;
        }

        // Match the visible root only. The motor owns the capsule and camera.
        void Edge308(CastRig rig,Folk9Clip clip,float t,Vector3 edge,Vector3 forward,bool climb,
            float floor,bool hands,bool measure,float depth=9,float? landing=null,float dt=-1,bool guest=false,byte down=0){
            float height=edge.y-floor;
            float phase=climb?clip.ClimbPhase(t,height):t;
            float frame=phase*clip.contact.Length;
            float end=landing??(climb?edge.y:floor);
            var up=Vector3.up;
            var body=rig.body;
            float plant=clip.hands[0].first;
            float lastHand=0;
            foreach(var grip in clip.hands)if(!grip.left)lastHand=Mathf.Max(lastHand,grip.last);
            float enter=Move10Ease(0,plant,t*clip.contact.Length);
            // Return horizontal travel to the motor in flight, before the landing mark.
            float leave=climb?Move10Ease(clip.shelf,clip.contact.Length,frame):Move10Ease(lastHand,clip.shelf,frame);
            float match=enter*(1-leave);
            var target=edge+forward*clip.Forward(phase);
            // The vault's lift is in the hips. The climb also moves the stage.
            target.y=climb?edge.y+clip.Rise(phase)-clip.height:
                Mathf.Lerp(floor,end,t)+Mathf.Max(height-clip.height,0);
            var stage=Vector3.Lerp(body.position,target,match);
            if(!climb)stage.y=Mathf.Lerp(body.position.y,target.y,enter*(1-Move10Ease(clip.shelf,clip.contact.Length,frame)));
            body.position=stage;
            float shoe=enter*Move10Ease(clip.shelf-6,clip.shelf,frame);
            float left=0,right=0;
            Vector3 lPoint=default,rPoint=default;
            if(hands&&height>=.6f){
                for(int i=0;i<clip.hands.Length;i++){
                    var grip=clip.hands[i];
                    if(!climb&&grip.left)continue;
                    // Wait until the outgoing ground stance releases before hand drag lifts the body.
                    float lead=climb?Move10Ease(8,22,t*clip.contact.Length):enter;
                    float prev=-1,next=-1;
                    for(int j=0;j<clip.hands.Length;j++){
                        if(j==i||clip.hands[j].left!=grip.left)continue;
                        if(clip.hands[j].last<=grip.first)prev=Mathf.Max(prev,clip.hands[j].last);
                        if(clip.hands[j].first>=grip.last)next=next<0?clip.hands[j].first:Mathf.Min(next,clip.hands[j].first);
                    }
                    // Keep consecutive grips on the same hand disjoint so the next grip cannot overwrite the outgoing one.
                    float rise=prev>=0&&grip.first-prev<16?Mathf.InverseLerp((prev+grip.first)*.5f,(prev+grip.first)*.5f+9,frame):
                        Move10Ease(grip.first-8,grip.first,frame);
                    float fall=next>=0&&next-grip.last<16?1-Mathf.InverseLerp((grip.last+next)*.5f-9,(grip.last+next)*.5f,frame):
                        1-Move10Ease(grip.last,grip.last+8,frame);
                    float weight=lead*rise*fall;
                    if(weight<=0)continue;
                    var point=Point308(grip,edge,forward,depth,rig.WorldSize);
                    if(grip.left){left=weight;lPoint=point;}
                    else{right=weight;rPoint=point;}
                }
            }
            Vector3 l=default,r=default;
            Quaternion lFlat=default,rFlat=default;
            if(left+right>0){
                if(left>0)l=Move277Wrist(rig.left,lPoint,forward,out lFlat);
                if(right>0)r=Move277Wrist(rig.right,rPoint,forward,out rFlat);
                var error=((l-rig.left.wrist.position)*left+(r-rig.right.wrist.position)*right)/(left+right);
                body.position+=error*(Mathf.Max(left,right)*(1-shoe));
                if(left>0)Move10Draw(rig,rig.left,l,left,.08f);
                if(right>0)Move10Draw(rig,rig.right,r,right,.08f);
            }
            // Transfer weight to the shelf before solving the last overlapping hand.
            if(shoe>0){
                var leg=rig.left;
                byte feet=clip.Contact(Mathf.Min(.99999f,phase));
                if((feet&1)==0&&(feet&2)!=0)leg=rig.right;
                float scale=body.lossyScale.y;
                float bottom=Mathf.Min(leg.ankle.position.y-leg.heelHeight*scale,leg.toe.position.y-leg.toeHeight*scale);
                var correction=up*((climb?edge.y:end)-bottom);
                if(climb)correction+=forward*Mathf.Max(0,Mathf.Min(.12f,depth*.5f)-Vector3.Dot(leg.ankle.position-edge,forward));
                body.position+=correction*(shoe*(1-Move10Ease(.92f,1,t)));
            }
            if(dt>=0){
                // Pin wall braces at their own height rather than dropping them to the ground below.
                byte wall=climb&&frame<clip.shelf?clip.Contact(phase):(byte)0;
                bool brace=wall!=0;
                // Bring the toes to the wall first, so that the pin holds them there.
                if((wall&1)!=0)Brace308(rig.left,forward,edge,enter);
                if((wall&2)!=0)Brace308(rig.right,forward,edge,enter);
                Support308(rig,dt,guest,down,frame>=clip.shelf?end:brace?float.NaN:floor);
            }
            if(left>0)Move277Press(rig.left,l,lFlat,forward,left);
            if(right>0)Move277Press(rig.right,r,rFlat,forward,right);
            if(measure&&left>=.999f)Move10Measure(Vector3.Distance(Move277Pad(rig.left),lPoint));
            if(measure&&right>=.999f)Move10Measure(Vector3.Distance(Move277Pad(rig.right),rPoint));
        }
    }
}
