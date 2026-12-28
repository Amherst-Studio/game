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
        }
        void HandDispose14(){
            if(slab14!=null)Destroy(slab14.gameObject);
            if(slabBody14!=null)Destroy(slabBody14);if(slabGlass14!=null)Destroy(slabGlass14);if(slabMesh14!=null)Destroy(slabMesh14);
        }
        // After the body has been posed for this frame.
        void Hold14(CastRig rig,float dt){
            if(!live14||slab14==null)return;
            hold14=Mathf.MoveTowards(hold14,up14&&!aboard14&&!Move10Limp&&!Move10Busy?1:0,dt*3.4f);
            bool show=hold14>.35f;
            if(slab14.gameObject.activeSelf!=show)slab14.gameObject.SetActive(show);
            if(hold14<=0)return;
            if(show&&glassPaper14!=paper14){
                glassPaper14=paper14;slabGlass14.SetTexture("_EmissionMap",Icons14.Papers[paper14]);
            }
            if(show)LitGlow.Set(slabGlass14,Color.white*Mathf.Lerp(1500,700,Valley.Night));
            Coop29HoldPhone(rig,walker,slab14,hold14,show);
        }
        static void Coop29HoldPhone(CastRig rig,Transform frame,Transform slab,float weight,bool show){
            float w=weight*weight*(3-2*weight);
            var arm=rig.right;
            Vector3 right=frame.right,up=Vector3.up,ahead=frame.forward;
            Quaternion a=arm.upper.rotation,b=arm.lower.rotation,c=arm.wrist.rotation;
            float size=rig.WorldSize;
            // The face first, so that the phone lies on the line of sight.
            rig.head.rotation=Quaternion.AngleAxis(20*w,right)*rig.head.rotation;
            var goal=rig.head.position+(ahead*.30f-up*.36f+right*.055f)*Mathf.Clamp(size,.8f,1.2f);
            // Fingers up and across behind the back of the phone, the palm to the face.
            var tilt=Quaternion.AngleAxis(32,right);
            Vector3 fingers=tilt*(up*.88f-right*.47f),index=tilt*(right*.88f+up*.47f);
            var digits=arm.digits;
            var palm=Quaternion.LookRotation(digits[2,0].position-arm.wrist.position,digits[1,0].position-digits[4,0].position);
            var flat=Quaternion.LookRotation(fingers,index)*Quaternion.Inverse(palm)*c;
            Reach(arm.upper,arm.lower,arm.wrist,goal-fingers*.085f,right*.55f-up-ahead*.25f);
            Quaternion a1=arm.upper.rotation,b1=arm.lower.rotation;
            arm.upper.rotation=Quaternion.Slerp(a,a1,w);arm.lower.rotation=Quaternion.Slerp(b,b1,w);arm.wrist.rotation=Quaternion.Slerp(c,flat,w);
            if(!show)return;
            // The glass faces the head; the slab lies on the palm.
            Vector3 centre=arm.wrist.position+arm.wrist.rotation*Quaternion.Inverse(flat)*(fingers*.105f+tilt*-ahead*.024f+tilt*up*.02f);
            var look=arm.wrist.rotation*Quaternion.Inverse(flat)*Quaternion.LookRotation(tilt*ahead,tilt*up);
            slab.SetPositionAndRotation(centre,look);
        }
    }
}
