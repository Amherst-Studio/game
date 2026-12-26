using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The dark where things stand on the ground, worked out from footprints instead of traced in the picture: cars from
// the fleet's own list, people from the townsfolk's, trunks, poles, bins, benches and boxes from the solid world.
// One instanced draw (Resources/Light14/Contact14.shader) in place of the old flat blobs.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int ContactMost=1000;
        readonly Matrix4x4[] contactPose=new Matrix4x4[ContactMost],contactThing=new Matrix4x4[700];
        readonly Solid8Shape[] contactFound=new Solid8Shape[4096];
        Material contactMaterial;Mesh contactBox;
        int contactThings,contactBuilds=-1;
        Vector3 contactAt=new Vector3(1e9f,0,0);

        void ContactRig14(){
            // A saved material, or the build drops the shader's instanced variant.
            var saved=Resources.Load<Material>("Light14/Contact14Material");
            if(!saved){Debug.LogWarning("AMHERST light14: contact material missing, keeping the old blobs");return;}
            contactMaterial=new Material(saved);
            var v=new Vector3[8];
            for(int i=0;i<8;i++)v[i]=new Vector3((i&1)*2-1,(i>>1&1)*2-1,(i>>2&1)*2-1);
            contactBox=new Mesh{name="Contact box",vertices=v,triangles=new[]{
                0,2,3,0,3,1, 4,5,7,4,7,6, 0,1,5,0,5,4, 2,6,7,2,7,3, 0,4,6,0,6,2, 1,3,7,1,7,5}};
            contactBox.bounds=new Bounds(Vector3.zero,Vector3.one*2);
            Neighborhood.ContactCars14=ContactCars14;
        }
        void ContactEnd14(){
            Neighborhood.ContactCars14=null;
            if(contactMaterial)Destroy(contactMaterial);if(contactBox)Destroy(contactBox);
        }
        static void ContactSet(ref Matrix4x4 m,Vector3 x,Vector3 z,Vector3 centre,float halo,float strength,float radius){
            m.m00=x.x;m.m10=x.y;m.m20=x.z;m.m30=0;m.m01=halo;m.m11=strength;m.m21=radius;m.m31=0;
            m.m02=z.x;m.m12=z.y;m.m22=z.z;m.m32=0;m.m03=centre.x;m.m13=centre.y;m.m23=centre.z;m.m33=1;
        }
        void ContactDraw(int count){
            if(count==0)return;
            var args=new RenderParams(contactMaterial){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                worldBounds=new Bounds(lens.transform.position,Vector3.one*400)};
            Graphics.RenderMeshInstanced(args,contactBox,0,contactPose,count);
        }
        // Each pose: x and z axes are the body's half width and length, the origin 4 cm above the ground.
        bool ContactCars14(List<Matrix4x4> cars){
            if(!light14Shown||!contactMaterial||L14.Get("contact",1)<=0)return false;
            int n=Mathf.Min(cars.Count,ContactMost);
            for(int i=0;i<n;i++){
                var m=cars[i];
                Vector3 x=m.GetColumn(0),z=m.GetColumn(2),up=((Vector3)m.GetColumn(1)).normalized;
                ContactSet(ref contactPose[i],x*.97f,z*.97f,(Vector3)m.GetColumn(3)-up*.042f,L14.Get("carHalo",.52f),L14.Get("car",.9f)*L14.Get("contact",1),-.45f);
            }
            ContactDraw(n);
            return true;
        }
        // The townsfolk's blobs: origin at the feet, x and z scaled by the person's size.
        bool ContactFolk14(Matrix4x4[] blobs,int count){
            if(plainLight)return true;
            if(!light14Shown||!contactMaterial||L14.Get("contact",1)<=0)return false;
            int n=Mathf.Min(count,ContactMost);
            for(int i=0;i<n;i++){
                var m=blobs[i];
                Vector3 x=m.GetColumn(0),z=m.GetColumn(2);
                ContactSet(ref contactPose[i],x*.24f,z*.27f,(Vector3)m.GetColumn(3)-Vector3.up*.012f,.24f,L14.Get("folk",.68f),.17f);
            }
            ContactDraw(n);
            return true;
        }
        void ContactProps14(){
            if(!contactMaterial||solid8==null||data==null||L14.Get("contact",1)<=0)return;
            var eye=lens.transform.position;
            if((eye-contactAt).sqrMagnitude>9||solid8.builds!=contactBuilds){
                contactAt=eye;contactBuilds=solid8.builds;contactThings=0;
                int found=solid8.Query(new Vector2(eye.x,-eye.z),48,contactFound);
                for(int i=0;i<found&&contactThings<contactThing.Length;i++){
                    var s=contactFound[i];
                    if(s.dead||s.source!=Solid8Source.Tree&&s.source!=Solid8Source.Pole&&s.source!=Solid8Source.Post&&s.source!=Solid8Source.Prop&&s.source!=Solid8Source.Mailbox)continue;
                    float hx=s.circle?s.r:s.hx,hz=s.circle?s.r:s.hz;
                    if(hx>3||hz>3)continue;
                    float h=GroundHeight(s.c);
                    if(s.y0>h+.6f||s.y1<h)continue;
                    float hE=GroundHeight(s.c+new Vector2(.6f,0)),hS=GroundHeight(s.c+new Vector2(0,.6f));
                    var up=new Vector3(h-hE,.6f,hS-h).normalized;
                    var x=Vector3.ProjectOnPlane(new Vector3(s.axis.x,0,-s.axis.y),up);
                    if(s.circle||x.sqrMagnitude<.01f)x=Vector3.ProjectOnPlane(Vector3.right,up);
                    x.Normalize();var z=Vector3.Cross(x,up);
                    bool tree=s.source==Solid8Source.Tree;
                    float halo=tree?Mathf.Clamp(s.r*1.7f,.18f,.75f):Mathf.Clamp(Mathf.Min(hx,hz)*1.1f,.09f,.34f);
                    // Things on legs, such as benches and tables, let some light under.
                    float strong=tree?.62f:s.source==Solid8Source.Prop?.72f:.6f;
                    ContactSet(ref contactThing[contactThings++],x*hx,z*hz,new Vector3(s.c.x,h,-s.c.y),halo,strong*L14.Get("prop",1),s.circle?hx:Mathf.Min(hx,hz)*.4f);
                }
            }
            Array.Copy(contactThing,contactPose,contactThings);
            ContactDraw(contactThings);
        }
    }
    public sealed partial class Neighborhood
    {
        // Takes the cars' ground shade over from the fleet; false leaves it to the old one.
        internal static Func<List<Matrix4x4>,bool> ContactCars14;
    }
}
