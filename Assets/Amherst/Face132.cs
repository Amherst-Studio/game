using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal sealed partial class Face127Actor
        {
            internal readonly int face132Count;
            readonly float face132Bias,face132Rate;
            float face132Phase,face132Wait;
            Vector2 face132Gaze,face132Goal;
            Face132Eye face132Left,face132Right;
            bool face132Active;

            // An idle frame may reuse the last body pose. Never accumulate the extra turn.
            struct Face132Eye
            {
                internal Transform bone;
                Quaternion before,after;
                internal void Restore(){
                    if(bone&&bone.localRotation==after)bone.localRotation=before;
                }
                internal void Turn(Quaternion turn){
                    if(!bone)return;
                    Restore();
                    before=bone.localRotation;
                    bone.rotation=turn*bone.rotation;
                    after=bone.localRotation;
                }
            }

            void Face132Leave(){
                if(!face132Active)return;
                face132Active=false;
                face132Left.Restore();face132Right.Restore();
                face132Gaze=face132Goal=default;face132Wait=0;
            }
            void Face132Weight(int i,float value){
                if(values[i]==value)return;
                values[i]=value;
                skin.SetBlendShapeWeight(i,100*value);
            }
            void Face132Pose(float dt,float range,float blink,float open,float wide,
                ref float angry,ref float afraid,ref float amused){
                if(range>=20.25f){
                    if(face132Active){
                        Face132Leave();
                        for(int i=6;i<values.Length;i++)Face132Weight(i,0);
                    }
                    return;
                }
                face132Active=true;
                float strength=1-Mathf.SmoothStep(0,1,(range-12.25f)/8);
                face132Phase+=dt*face132Rate;
                float breath=.5f+.5f*Mathf.Sin(face132Phase);
                face132Wait-=dt;
                if(face132Wait<=0){
                    face132Wait=.32f+RandomGap()*(speaking?.62f:1.16f);
                    face132Goal=new Vector2((RandomGap()-.5f)*1.55f,(RandomGap()-.5f)*.86f);
                }
                face132Gaze=Vector2.MoveTowards(face132Gaze,face132Goal,dt*19);
                Vector2 turn=(face132Gaze*strength+Vector2.right*Face315Eyes)*(1-blink);
                if(face132Count==10){
                    Face132Weight(8,turn.x);Face132Weight(9,turn.y);
                }else{
                    var frame=head.rotation*facing;
                    var look=frame*Quaternion.Euler(-3.67f*turn.y,3.67f*turn.x,0)*Quaternion.Inverse(frame);
                    face132Left.Turn(look);face132Right.Turn(look);
                }
                // The brow follows the lid down. Vowels lift it and pull the cheek toward the ear.
                float accent=Mathf.Max(open,.7f*wide);
                angry=Mathf.Min(1,angry+.23f*blink*strength);
                afraid=Mathf.Min(1,afraid+strength*(1-blink)*(.14f*accent+.035f*breath));
                amused=Mathf.Min(1,amused+strength*(1-angry)*(.16f*wide+.045f*open));
                Face132Weight(6,strength*face132Bias*(.58f+.28f*accent+.14f*amused));
                Face132Weight(7,strength*breath*(1-.55f*open));
            }
        }
    }
}
