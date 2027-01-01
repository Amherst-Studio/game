using System;
using UnityEngine;
namespace Amherst {
    public sealed partial class Homecoming {
        // Project the sampled pose onto the dressed body. No writes above the
        // upper arm, no bone translation, and no width or scale driven by contact.
        sealed class ArmRest {
            readonly Transform ribs,hips,gearRoot;
            readonly Matrix4x4 gearBind;
            Matrix4x4 gearFrame,gearWorld;
            readonly Matrix4x4 ribBind,hipBind;
            readonly bool broad;
            readonly float elbow,wrist,bicep;
            Matrix4x4 top,baseFrame;
            internal ArmRest(CastRig rig,bool bo){
                broad=bo;
                rig.person.patrol=rig.person.animator.GetComponent<PatrolRig>();
                if(!rig.person.patrol)throw new InvalidOperationException("Missing authored patrol rig");
                rig.person.patrol.left.limitTargetSpeed=rig.person.patrol.right.limitTargetSpeed=!bo;
                // Effective radii from the Creator circumference measurements.
                elbow=(bo?.339f:.234f)/(2*Mathf.PI);
                wrist=(bo?.2255f:.1544f)/(2*Mathf.PI);
                bicep=(bo?.4589f:.2572f)/(2*Mathf.PI);
                var shirt=Array.Find(rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true),s=>s.name.EndsWith("_uniform",StringComparison.Ordinal));
                var equipment=Array.Find(rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true),s=>s.name.Contains("_Belt_Webbing"));
                int idx=Array.FindIndex(equipment.bones,b=>b.name=="spine_01"||b.name=="Equipment support");
                if(idx<0)throw new InvalidOperationException("No belt support on "+equipment.name);
                gearRoot=equipment.bones[idx];
                gearBind=equipment.sharedMesh.bindposes[idx]*equipment.transform.worldToLocalMatrix*rig.person.animator.transform.localToWorldMatrix;
                var bones=shirt.bones;var bind=shirt.sharedMesh.bindposes;
                var fromBody=shirt.transform.worldToLocalMatrix*rig.person.animator.transform.localToWorldMatrix;
                int hi=Array.FindIndex(bones,b=>b.name=="spine_04"),lo=Array.FindIndex(bones,b=>b.name=="spine_01");
                if(lo<0)lo=Array.FindIndex(bones,b=>b.name=="pelvis");
                ribs=bones[hi];hips=bones[lo];ribBind=bind[hi]*fromBody;hipBind=bind[lo]*fromBody;
            }
            // Sections move with the chest and pelvis. Smoothly turn the contact
            // normal forward or back so that the hand can cross in front of the body.
            Vector3 Contact(Vector3 world,float r,int sign){
                var low=baseFrame.MultiplyPoint3x4(world);
                var high=top.MultiplyPoint3x4(world);
                float mix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.015f,1.222f,low.y));
                var p=Vector3.Lerp(low,high,mix);
                if(p.y<.56f||p.y>1.49f)return Vector3.zero;
                float Smooth(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
                float belt=1-Smooth(.037f,.125f,Mathf.Abs(low.y-(broad?1.016f:1.047f)));
                float hip=1-Smooth(.88f,1.176f,p.y);
                float x=broad?.211f+.028f*hip+.028f*belt:.151f+.054f*hip+.042f*belt;
                float z=broad?.194f:.135f;
                float mid=broad?.040f:.026f;
                // Bring the side contact around the radio and cuff case to the front.
                // Their heights and depths are independent of the rib cage.
                float h=sign<0?(broad?1.213f:1.239f):(broad?1.093f:1.118f);
                float gear=Smooth(.898f,.978f,low.y)*(1-Smooth(h,h+.075f,low.y))*Smooth(-.019f,.097f,low.z);
                float holster=Smooth(.849f,.931f,low.y)*(1-Smooth(1.098f,1.190f,low.y))*(1-Smooth(.005f,.129f,low.z));
                float box=sign<0?(broad?.222f:.187f):(broad?.232f:.204f);
                float outer=Mathf.Max(x,Mathf.Lerp(x,box,gear));
                outer=Mathf.Max(outer,Mathf.Lerp(x,sign>0?(broad?.221f:.237f):.215f,holster));
                float dz=p.z-mid;
                float front=Mathf.Max(z,(broad?.205f:.185f)*gear);
                float sx=Mathf.Max(0,p.x*sign)/(outer+r);
                float sz=dz/(front+r);
                // Rounded rectangle. The flatter sides allow a relaxed vertical forearm.
                float q=sx*sx, t=sz*sz;
                float norm=Mathf.Sqrt(Mathf.Sqrt(q*q+t*t));
                float need=(1-norm)*Mathf.Max(front+r,outer+r)+.004f;
                need=Mathf.Max(0,need);
                var delta=new Vector3(sign*Mathf.Max(.035f,q*sx),0,t*sz).normalized*need;
                var push=Vector3.Lerp(hipWorld.MultiplyVector(delta),ribWorld.MultiplyVector(delta),mix);
                var g=gearFrame.MultiplyPoint3x4(world);
                // Outer contours of the cuff case, lamp, radio and first-aid pouch.
                // A rounded edge keeps the wrist moving as it turns the corner.
                void Pocket(float edge,float y0,float y1,float z0,float z1){
                    float dy=Mathf.Max(0,Mathf.Max(y0-g.y,g.y-y1));
                    float dzBox=Mathf.Max(0,Mathf.Max(z0-g.z,g.z-z1));
                    float allowance=r+.014f;
                    float sq=allowance*allowance-dy*dy-dzBox*dzBox;
                    if(sq<=0)return;
                    float d=edge+Mathf.Sqrt(sq)-g.x*sign;
                    if(d<=0||g.x*sign<.04f)return;
                    float factor=Smooth(.04f,.118f,g.x*sign)*Smooth(0,.013f,Mathf.Sqrt(sq));
                    var lateral=gearWorld.MultiplyVector(new Vector3(sign,0,0));
                    push+=lateral*Mathf.Max(0,d*factor-Vector3.Dot(push,lateral)/lateral.sqrMagnitude);
                }
                if(sign<0){
                    // The left buckle protrudes behind the radio, especially on the smaller belt.
                    if(!broad)Pocket(.226f,1.003f,1.084f,-.133f,.129f);
                    Pocket(broad?.207f:.218f,.97f,broad?1.072f:1.102f,-.18f,-.045f);
                    Pocket(broad?.219f:.18f,.98f,broad?1.213f:1.239f,.135f,.221f);
                }else{
                    Pocket(broad?.20f:.192f,.95f,broad?1.094f:1.125f,-.138f,-.052f);
                    Pocket(broad?.23f:.196f,.982f,broad?1.093f:1.118f,.127f,.224f);
                }
                return push;
            }
            Matrix4x4 hipWorld,ribWorld;
            // Rate-limit the incoming swing in shoulder space, before projecting
            // it out of the body. A stop or a skipped animation starts fresh.
            struct Swing {
                int frame;
                Quaternion upper,lower;
                public void Step(BodySide side,float dt,bool authored){
                    if(dt>0 && frame>0 && frame+1==Time.frameCount){
                        side.upper.localRotation=Quaternion.RotateTowards(upper,side.upper.localRotation,dt*(authored?415:570));
                        side.lower.localRotation=Quaternion.RotateTowards(lower,side.lower.localRotation,dt*(authored?402:540));
                    }
                    frame=Time.frameCount;
                    upper=side.upper.localRotation;lower=side.lower.localRotation;
                }
            }
            Swing leftSwing,rightSwing;
            internal void Apply(CastRig rig,float dt=0){
                hipWorld=hips.localToWorldMatrix*hipBind;ribWorld=ribs.localToWorldMatrix*ribBind;
                gearWorld=gearRoot.localToWorldMatrix*gearBind;gearFrame=gearWorld.inverse;
                baseFrame=hipWorld.inverse;top=ribWorld.inverse;
                bool authored=rig.person.patrol.ArmWeight>.001f;
                if(!broad){
                    leftSwing.Step(rig.left,dt,authored);rightSwing.Step(rig.right,dt,authored);
                }
                Solve(rig.left);Solve(rig.right);
            }
            void Solve(BodySide arm){
                var u=arm.upper;var l=arm.lower;var w=arm.wrist;
                var a=u.position;
                var b=l.position;var original=w.position;
                // Preserve the clip's swing and elbow bend until there is contact.
                // First free the bicep and elbow, then pivot the forearm independently.
                Vector3 Larger(Vector3 x,Vector3 y)=>x.sqrMagnitude>y.sqrMagnitude?x:y;
                for(int i=0;i<3;i++){
                    var push=Contact(b,elbow+.004f,arm.sign);
                    var upper=Contact(Vector3.Lerp(a,b,.75f),Mathf.Lerp(bicep,elbow,.48f),arm.sign)/.75f;
                    push=Larger(push,upper);
                    // Support a low arm above the pouch. Correcting only at the elbow
                    // amplifies a small obstruction under it into a large wrist arc.
                    if(!broad){
                        var toward=Quaternion.FromToRotation(l.position-a,b-a);
                        var fore=toward*(original-l.position);
                        float hang=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.17f,-fore.y));
                        var support=Contact(b+fore*.32f,elbow+.009f,arm.sign);
                        push=Larger(push,support*(.92f*hang));
                    }
                    if(push.sqrMagnitude<1e-8f)break;
                    var q=Quaternion.FromToRotation(b-a,b+push-a);
                    b=a+q*(b-a);
                }
                var turn=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(l.position-a,b-a),23f);
                u.rotation=turn*u.rotation;
                b=l.position;var c=w.position;var palm=Arms29Palm(arm);var tip=arm.digits[2,2].position;
                // An abducted upper arm must not drag a relaxed wrist away from the hip.
                float hanging=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.217f,b.y-c.y));
                var relax=Quaternion.FromToRotation(c-b,Vector3.Lerp(c,original,(broad?.71f:1f)*hanging)-b);
                c=b+relax*(c-b);palm=b+relax*(palm-b);tip=b+relax*(tip-b);
                for(int i=0;i<5;i++){
                    var push=Contact(c,wrist+.014f,arm.sign);
                    push=Larger(push,Contact(Vector3.Lerp(b,c,.32f),elbow+.004f,arm.sign)*(broad?2.85f:1.64f));
                    push=Larger(push,Contact((b+c)*.5f,Mathf.Lerp(elbow,wrist,.28f),arm.sign)*2);
                    push=Larger(push,Contact(palm,wrist+.021f,arm.sign)*.81f);
                    push=Larger(push,Contact(tip,.041f,arm.sign)*.65f);
                    push=Larger(push,Contact((tip+palm)*.5f,wrist+.013f,arm.sign)*.72f);
                    if(push.sqrMagnitude<1e-8f)break;
                    var q=Quaternion.FromToRotation(c-b,c+push-b);
                    c=b+q*(c-b);palm=b+q*(palm-b);tip=b+q*(tip-b);
                }
                l.rotation=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(w.position-b,c-b),36f)*l.rotation;
            }
        }
    }
}
