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

        internal struct EdgeHand374 {
            internal float weight,rawFlex,flex,change;
            internal bool sampled,behind;
            internal int frame;
            internal Vector3 pole,edge;
        }

        static float Elbow374(BodySide arm)=>
            Vector3.Angle(arm.lower.position-arm.upper.position,arm.wrist.position-arm.lower.position);

        static Vector3 ClearPoint374(Vector3 point,Vector3 edge,Vector3 forward,float depth){
            float into=Vector3.Dot(point-edge,forward);
            float below=edge.y-point.y;
            if(into<=0||into>=depth||below<=0)return point;
            float back=depth-into;
            // Push out through the nearest face so a releasing hand never cuts through the wall or ledge.
            if(below<=into&&below<=back)point.y=edge.y;
            else if(into<=back)point-=forward*into;
            else point+=forward*back;
            return point;
        }

        static Vector3 ClearWall374(Vector3 wrist,Vector3 padOffset,Vector3 shoulder,float target,bool pushOut,
            Vector3 edge,Vector3 forward,float depth){
            var before=wrist;
            wrist=ClearPoint374(wrist,edge,forward,depth);
            var pad=wrist+padOffset;
            var clear=ClearPoint374(pad,edge,forward,depth);
            wrist+=clear-pad;
            // If lifting off the top ledge shortened an arm that cannot bend faster, slide along the ledge surface.
            if(pushOut&&wrist.y>before.y+.0001f){
                float dy=wrist.y-shoulder.y;
                float needSq=target*target-dy*dy;
                var flat=new Vector3(wrist.x-shoulder.x,0,wrist.z-shoulder.z);
                if(needSq>0&&flat.sqrMagnitude<needSq){
                    var dir=flat.sqrMagnitude>1e-6f?flat.normalized:-forward;
                    float need=Mathf.Sqrt(needSq);
                    wrist.x=shoulder.x+dir.x*need;
                    wrist.z=shoulder.z+dir.z*need;
                }
            }
            return wrist;
        }

        // Near extension a small shift turns the elbow fast. During release let the hand give way
        // toward the clip's hand without cutting through the wall or ledge.
        static Vector3 ReleaseElbow374(BodySide arm,in EdgeHand374 hand,Vector3 clipWrist,Vector3 goal,
            float w,Vector3 padOffset,Vector3 edge,Vector3 forward,float depth,out bool behind){
            behind=false;
            var shoulder=arm.upper.position;
            float u=(arm.lower.position-shoulder).magnitude,v=(clipWrist-arm.lower.position).magnitude;
            var desired=w>0?Vector3.Lerp(clipWrist,goal,w):clipWrist;
            var line=desired-shoulder;
            float far=line.magnitude;
            if(far<.0001f||u<.001f||v<.001f)return desired;
            float flex=Mathf.Acos(Mathf.Clamp((far*far-u*u-v*v)/(2*u*v),-1,1))*Mathf.Rad2Deg;
            float held=Mathf.Clamp(flex,Mathf.Max(5,hand.flex-hand.change),Mathf.Min(175,hand.flex+hand.change));
            behind=held!=flex;
            if(!behind)return ClearWall374(desired,padOffset,shoulder,far,false,edge,forward,depth);
            float target=Mathf.Sqrt(Mathf.Max(0,u*u+v*v+2*u*v*Mathf.Cos(held*Mathf.Deg2Rad)));
            Vector3 eased;
            if(held>flex){
                // Arm would open too fast: give way from desired toward the clip's hand.
                var toClip=clipWrist-desired;
                float clipSq=(clipWrist-shoulder).sqrMagnitude;
                float bb=toClip.sqrMagnitude;
                if(clipSq<=target*target&&bb>1e-8f){
                    float ab=Vector3.Dot(line,toClip);
                    float c=far*far-target*target;
                    float s=(-ab-Mathf.Sqrt(Mathf.Max(0,ab*ab-bb*c)))/bb;
                    eased=desired+toClip*Mathf.Clamp01(s);
                }else{
                    var toward=clipSq<far*far?clipWrist-shoulder:line;
                    float len=toward.magnitude;
                    eased=len>.0001f?shoulder+toward*(target/len):desired;
                }
            }else{
                // Arm would close too fast: extend radially like FreeKnee347 so the upper arm stays smooth.
                eased=shoulder+line*(target/far);
            }
            return ClearWall374(eased,padOffset,shoulder,target,held<flex,edge,forward,depth);
        }

        // Solve after the body blend. A second shoulder correction would move the first palm.
        static void Move277Press(BodySide arm,Vector3 goal,Quaternion flat,Vector3 forward,float w,Vector3 pole=default){
            var hand=arm.wrist.rotation;
            var upper=arm.upper.rotation;
            var elbow=arm.lower.localRotation;
            if(pole==default)pole=Vector3.ProjectOnPlane(arm.lower.position-arm.upper.position,arm.wrist.position-arm.upper.position);
            if(pole.sqrMagnitude<.0001f)pole=Vector3.Cross(Vector3.up,forward)*arm.sign-forward*.62f-Vector3.up*.24f;
            Reach(arm.upper,arm.lower,arm.wrist,goal,pole);
            arm.upper.rotation=Quaternion.Slerp(upper,arm.upper.rotation,w);
            arm.lower.localRotation=Quaternion.Slerp(elbow,arm.lower.localRotation,w);
            arm.wrist.rotation=Quaternion.Slerp(hand,flat,w);
        }

        static void EdgeArm374(BodySide arm,Vector3 goal,Vector3 point,Quaternion flat,
            Vector3 edge,Vector3 forward,float depth,float w,float dt){
            ref var hand=ref arm.edge374;
            int now=Time.frameCount;
            bool continuous=dt>0&&hand.sampled&&hand.frame==now-1&&(edge-hand.edge).sqrMagnitude<.01f;
            float rawFlex=Elbow374(arm);
            float change=continuous?Mathf.Abs(rawFlex-hand.rawFlex)+dt*180:180;
            bool late=continuous&&w<=0&&Mathf.Abs(rawFlex-hand.flex)>change;
            // Limit the elbow while a grip opens, and into the next one until the arm has caught up.
            // A hand that only reaches out needs no limit, and full-weight grips stay on the palm point.
            bool limited=continuous&&(w>0&&w<.999f&&(w<hand.weight||hand.behind)||late);
            if(limited){
                var clipWrist=arm.wrist.position;
                var wristLocal=arm.wrist.localRotation;
                var clipPad=Move277Pad(arm)-clipWrist;
                var padOffset=w>0?Vector3.Lerp(clipPad,point-goal,w):clipPad;
                hand.change=change;
                var target=ReleaseElbow374(arm,hand,clipWrist,goal,w,padOffset,edge,forward,depth,out hand.behind);
                var bend=Vector3.ProjectOnPlane(arm.lower.position-arm.upper.position,clipWrist-arm.upper.position);
                var fallback=Vector3.Cross(Vector3.up,forward)*arm.sign-forward*.62f-Vector3.up*.24f;
                if(bend.sqrMagnitude<.0009f)bend=hand.pole==default?fallback:hand.pole;
                if(hand.pole!=default)bend=Vector3.RotateTowards(hand.pole,bend.normalized,dt*12,1);
                hand.pole=bend.normalized;
                Reach(arm.upper,arm.lower,arm.wrist,target,hand.pole);
                if(w>0)arm.wrist.localRotation=Quaternion.Slerp(wristLocal,Quaternion.Inverse(arm.lower.rotation)*flat,w);
                hand.flex=Elbow374(arm);
            }else if(w>0){
                var bend=Vector3.ProjectOnPlane(arm.lower.position-arm.upper.position,arm.wrist.position-arm.upper.position);
                var fallback=Vector3.Cross(Vector3.up,forward)*arm.sign-forward*.62f-Vector3.up*.24f;
                if(bend.sqrMagnitude<.0009f)bend=continuous&&hand.pole!=default?hand.pole:fallback;
                if(continuous&&hand.pole!=default)bend=Vector3.RotateTowards(hand.pole,bend.normalized,dt*12,1);
                hand.pole=bend.normalized;
                if(w<.999f){
                    // Approach extension gradually while reaching. A closed grip needs the exact mark.
                    var line=goal-arm.upper.position;
                    float length=Vector3.Distance(arm.upper.position,arm.lower.position)+Vector3.Distance(arm.lower.position,arm.wrist.position);
                    float give=.065f*length*(1-Move10Ease(.68f,1,w));
                    float start=length-give;
                    float distance=line.magnitude;
                    if(give>.00001f&&distance>start)
                        goal=arm.upper.position+line*((start+give*(1-Mathf.Exp((start-distance)/give)))/distance);
                }
                Move277Press(arm,goal,flat,forward,w,hand.pole);
                hand.flex=Elbow374(arm);
            }else{
                hand.pole=default;
                hand.flex=rawFlex;
            }
            hand.behind&=limited;
            hand.rawFlex=rawFlex;
            hand.weight=w;
            hand.change=change;
            hand.sampled=dt>0;
            hand.frame=now;
            hand.edge=edge;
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

        // Approach and leave a brace over neighboring samples without moving its pin.
        static float BraceWeight478(Folk9Clip clip,float frame,int bit){
            const int span=5;
            int at=(int)frame;
            if((clip.contact[at]&bit)!=0)return 1;
            float distance=span;
            for(int i=1;i<=span;i++){
                if(at>=i&&(clip.contact[at-i]&bit)!=0)distance=Mathf.Min(distance,frame-(at-i+1));
                if(at+i<clip.shelf&&(clip.contact[at+i]&bit)!=0)distance=Mathf.Min(distance,at+i-frame);
            }
            return 1-Move10Ease(0,span,distance);
        }
        static void Brace308(BodySide leg,Vector3 forward,Vector3 edge,float weight){
            if(weight<=0)return;
            float offset=Vector3.Dot(edge-leg.toe.position,forward)-leg.toeHeight;
            var ankle=leg.ankle.position;
            var bend=Vector3.ProjectOnPlane(leg.knee.position-leg.thigh.position,ankle-leg.thigh.position);
            var rotation=leg.ankle.rotation;
            Reach(leg.thigh,leg.knee,leg.ankle,ankle+forward*(Mathf.Clamp(offset,-.08f,.08f)*weight),bend);
            leg.ankle.rotation=rotation;
        }

        static Vector3 ShelfFoot478(BodySide leg,float scale){
            var point=leg.ankle.position;
            point.y=Mathf.Min(point.y-leg.heelHeight*scale,leg.toe.position.y-leg.toeHeight*scale);
            return point;
        }

        // The body follows the weight transfer while the feet keep their separate marks.
        static float ShelfLoad478(Folk9Clip clip,float frame){
            int first=clip.shelf;
            float right=0,total=0;
            for(int i=(int)frame-4;i<=(int)frame+5;i++){
                byte feet=clip.contact[Mathf.Clamp(i,first,clip.contact.Length-1)];
                float weight=Mathf.Max(0,5-Mathf.Abs(i-frame));
                if((feet&1)!=0)total+=weight;
                if((feet&2)!=0){right+=weight;total+=weight;}
            }
            return total>0?right/total:0;
        }

        // Match the visible root only. The motor owns the capsule and camera.
        void Edge308(CastRig rig,Folk9Clip clip,float t,Vector3 edge,Vector3 forward,bool climb,
            float floor,bool hands,bool measure,float depth=9,float? landing=null,float dt=-1,bool guest=false,byte down=0,Vector3? palm=null){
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
            float shoe=enter*Move10Ease(clip.shelf-(climb?10:6),clip.shelf,frame);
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
                    float rise=prev>=0&&grip.first-prev<16?Move10Ease((prev+grip.first)*.5f,(prev+grip.first)*.5f+9,frame):
                        Move10Ease(grip.first-8,grip.first,frame);
                    // Let the last palm open through the rise to standing.
                    float release=climb&&next<0?Mathf.Min(grip.last+19,clip.contact.Length):grip.last+(climb?11:8);
                    float fall=next>=0&&next-grip.last<16?1-Move10Ease((grip.last+next)*.5f-9,(grip.last+next)*.5f,frame):
                        1-Move10Ease(grip.last,release,frame);
                    float weight=lead*rise*fall;
                    if(weight<=0)continue;
                    // Use the planner's chosen palm point when the default right-hand offset missed a narrow top.
                    var point=!climb&&!grip.left&&palm.HasValue?palm.Value:Point308(grip,edge,forward,depth,rig.WorldSize);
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
            }
            // Transfer weight to the shelf before solving the last overlapping hand.
            if(shoe>0){
                float scale=body.lossyScale.y;
                float load=ShelfLoad478(clip,frame);
                var support=Vector3.Lerp(ShelfFoot478(rig.left,scale),ShelfFoot478(rig.right,scale),load);
                var correction=up*((climb?edge.y:end)-support.y);
                if(climb)correction+=forward*Mathf.Max(0,Mathf.Min(.12f,depth*.5f)-Vector3.Dot(support-edge,forward));
                body.position+=correction*(shoe*(1-Move10Ease(.92f,1,t)));
            }
            // The shelf can move the shoulder past full reach while the palm is still loaded.
            if(left>0)Move10Draw(rig,rig.left,l,left,.08f);
            if(right>0)Move10Draw(rig,rig.right,r,right,.08f);
            if(dt>=0){
                // Pin wall braces at their own height rather than dropping them to the ground below.
                var step=new Step443{vault478=!climb};
                bool wall=climb&&frame<clip.shelf;
                if(wall){
                    step.leftBrace478=enter*BraceWeight478(clip,frame,1);
                    step.rightBrace478=enter*BraceWeight478(clip,frame,2);
                    Brace308(rig.left,forward,edge,step.leftBrace478);
                    Brace308(rig.right,forward,edge,step.rightBrace478);
                }else if(climb)step.stand478=Move10Ease(clip.contact.Length-12,clip.contact.Length-3,frame);
                if(wall){
                    step.wallFeet489=clip.Contact(phase);
                    step.floor489=floor;
                }
                bool brace=step.wallFeet489!=0;
                Support308(rig,dt,guest,down,frame>=clip.shelf?end:brace?float.NaN:floor,step);
            }
            EdgeArm374(rig.left,l,lPoint,lFlat,edge,forward,depth,left,dt);
            EdgeArm374(rig.right,r,rPoint,rFlat,edge,forward,depth,right,dt);
            if(measure&&left>=.999f)Move10Measure(Vector3.Distance(Move277Pad(rig.left),lPoint));
            if(measure&&right>=.999f)Move10Measure(Vector3.Distance(Move277Pad(rig.right),rPoint));
        }
    }
}
