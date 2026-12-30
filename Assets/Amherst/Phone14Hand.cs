using UnityEngine;

namespace Amherst
{
    // The phone in the hand of the traveler: a small slab with its screen lit, held before the chest,
    // the head bent to it. Laid over whatever the legs are doing, so one can walk with it.
    public sealed partial class Homecoming
    {
        Transform slab14;Material slabBody14,slabGlass14;Mesh slabMesh14;
        float hold14;int glassPaper14=-1;

        void HandStart14(){
            var template=Valley.Template("LitEmissive");
            if(template==null)return;
            slabBody14=new Material(template){name="Phone14 body"};
            slabGlass14=new Material(template){name="Phone14 glass"};
            slabBody14.SetTexture("_BaseMap",Texture2D.whiteTexture);slabBody14.SetColor("_BaseColor",new Color(.03f,.03f,.035f));
            slabBody14.SetTexture("_EmissionMap",Texture2D.blackTexture);LitGlow.Set(slabBody14,Color.black);
            slabGlass14.SetTexture("_BaseMap",Texture2D.blackTexture);
            const float w=.0365f,h=.0765f,d=.0042f,e=.002f;
            slabMesh14=new Mesh{name="Phone14"};
            var p=new Vector3[24+4];var n=new Vector3[28];var uv=new Vector2[28];var body=new int[36];
            int v=0,t=0;
            for(int axis=0;axis<3;axis++)for(int s=-1;s<=1;s+=2){
                Vector3 normal=default,a=default,b=default;normal[axis]=s;a[(axis+1)%3]=1;b[(axis+2)%3]=1;
                var half=new Vector3(w,h,d);
                for(int k=0;k<4;k++){
                    float i=k==1||k==2?1:-1,j=k>=2?1:-1;
                    p[v+k]=Vector3.Scale(normal+a*i+b*j,half);n[v+k]=normal;
                }
                int[] o=s>0?new[]{0,1,2,0,2,3}:new[]{0,2,1,0,3,2};
                for(int k=0;k<6;k++)body[t++]=v+o[k];
                v+=4;
            }
            for(int k=0;k<4;k++){
                float i=k==1||k==2?1:-1,j=k>=2?1:-1;
                p[v+k]=new Vector3(i*(w-e),j*(h-e),-d-.0004f);n[v+k]=Vector3.back;uv[v+k]=new Vector2(i*.5f+.5f,j*.5f+.5f);
            }
            slabMesh14.vertices=p;slabMesh14.normals=n;slabMesh14.uv=uv;slabMesh14.subMeshCount=2;
            slabMesh14.SetTriangles(body,0);slabMesh14.SetTriangles(new[]{v,v+2,v+1,v,v+3,v+2},1);
            slabMesh14.RecalculateTangents();slabMesh14.RecalculateBounds();
            var go=new GameObject("Phone in hand");
            go.AddComponent<MeshFilter>().sharedMesh=slabMesh14;
            go.AddComponent<MeshRenderer>().Unbounced().sharedMaterials=new[]{slabBody14,slabGlass14};
            slab14=go.transform;go.SetActive(false);
            Blur129.Track(slab14);
        }
        void HandDispose14(){
            if(slab14!=null)Destroy(slab14.gameObject);
            if(slabBody14!=null)Destroy(slabBody14);if(slabGlass14!=null)Destroy(slabGlass14);if(slabMesh14!=null)Destroy(slabMesh14);
        }
        // After the body has been posed for this frame.
        void Hold14(CastRig rig,float dt){
            if(Selfie132Hand(rig,dt))return;
            if(!live14||slab14==null)return;
            hold14=Mathf.MoveTowards(hold14,(up14||Talk132EarPose)&&!Coop16Riding&&!aboard14&&!Move10Limp&&!Move10Busy?1:0,dt*3.4f);
            bool show=hold14>.35f;
            if(slab14.gameObject.activeSelf!=show)slab14.gameObject.SetActive(show);
            if(hold14<=0)return;
            if(show&&glassPaper14!=paper14){
                glassPaper14=paper14;slabGlass14.SetTexture("_EmissionMap",Icons14.Papers[paper14]);
            }
            if(show)LitGlow.Set(slabGlass14,Color.white*Mathf.Lerp(1500,700,Valley.Night));
            Coop29HoldPhone(rig,walker,slab14,hold14,show,Idle133PhoneMode);
        }
        int Idle133PhoneMode=>Talk132EarPose||up14&&Showing14==Screen14.Call?1:idle133Camera?2:0;
        static void Coop29HoldPhone(CastRig rig,Transform frame,Transform slab,float weight,bool show,int mode=0){
            float w=weight*weight*(3-2*weight);
            var arm=rig.right;
            Vector3 right=frame.right,up=Vector3.up,ahead=frame.forward;
            Quaternion a=arm.upper.rotation,b=arm.lower.rotation,c=arm.wrist.rotation;
            float size=rig.WorldSize;
            // The face first, so that the phone lies on the line of sight.
            rig.head.rotation=Quaternion.AngleAxis((mode==0?15:3)*w,right)*rig.head.rotation;
            var goal=rig.head.position+(ahead*.30f-up*.36f+right*.055f)*Mathf.Clamp(size,.8f,1.2f);
            // Fingers up and across behind the back of the phone, the palm to the face.
            if(mode==1)goal=rig.head.position+(right*.123f+ahead*.039f-up*.04f)*size;
            if(mode==2)goal=rig.head.position+(ahead*.415f+right*.042f-up*.072f)*size;
            goal=Vector3.Lerp(Idle133Pocket(rig),goal,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,1,weight)));
            var tilt=mode==1?Quaternion.AngleAxis(88,up)*Quaternion.AngleAxis(9,right):
                Quaternion.AngleAxis(mode==2?4:32,right);
            Vector3 fingers=tilt*(up*.88f-right*.47f),index=tilt*(right*.88f+up*.47f);
            var digits=arm.digits;
            var palm=Quaternion.LookRotation(digits[2,0].position-arm.wrist.position,digits[1,0].position-digits[4,0].position);
            var flat=Quaternion.LookRotation(fingers,index)*Quaternion.Inverse(palm)*c;
            Reach(arm.upper,arm.lower,arm.wrist,goal-fingers*.085f,right*.55f-up-ahead*.25f);
            Quaternion a1=arm.upper.rotation,b1=arm.lower.rotation;
            arm.upper.rotation=Quaternion.Slerp(a,a1,w);arm.lower.rotation=Quaternion.Slerp(b,b1,w);arm.wrist.rotation=Quaternion.Slerp(c,flat,w);
            if(mode==2)Idle133Hand(rig,rig.left,goal-right*.058f-up*.027f,w);
            if(!show)return;
            var pose=PhonePose77(arm,.0042f);
            slab.SetPositionAndRotation(pose.position,pose.rotation);
        }
        // The case rests on the fingers. The thumb comes around the edge to the glass.
        static UnityEngine.Pose PhonePose77(BodySide arm,float halfDepth){
            var digits=arm.digits;
            var middle=digits[2,0].position;
            var along=(middle-arm.wrist.position).normalized;
            var normal=Vector3.Cross(along,Across77(arm)).normalized;
            var across=Vector3.Cross(normal,along);
            var turn=Quaternion.LookRotation(-normal,along*.88f+across*.47f);
            var center=middle+along*.023f+normal*(halfDepth+Skin77(arm,2)*1.6f);
            for(int finger=1;finger<=4;finger++){
                var start=digits[finger,0].position;
                var depth=Vector3.Dot(center-start,normal)-halfDepth-Skin77(arm,finger);
                var length=(digits[finger,1].position-start).magnitude;
                var direction=along+normal*Mathf.Clamp(depth/Mathf.Max(length,.001f),-.3f,.5f);
                for(int j=0;j<3;j++){
                    var bone=digits[finger,j];
                    var next=j==2?Pad77(arm,finger):digits[finger,j+1].position;
                    bone.rotation=Quaternion.FromToRotation(next-bone.position,j==0?direction:along)*bone.rotation;
                }
            }
            var thumb=digits[0,0];
            var edge=center+turn*new Vector3(.042f,-.028f,0);
            thumb.rotation=Quaternion.FromToRotation(digits[0,1].position-thumb.position,edge-thumb.position)*thumb.rotation;
            var hinge=digits[0,1];
            var touch=center+turn*new Vector3(.018f,-.012f,-halfDepth-Skin77(arm,0));
            hinge.rotation=Quaternion.FromToRotation(Pad77(arm,0)-hinge.position,touch-hinge.position)*hinge.rotation;
            return new UnityEngine.Pose(center,turn);
        }
    }
}
