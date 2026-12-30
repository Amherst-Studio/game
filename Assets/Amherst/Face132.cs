using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Amherst
{
    // Each pore dies out before its cell edge so the tile repeats without a seam.
    [BurstCompile]
    struct Face132Pores : IJobParallelFor
    {
        [WriteOnly] public NativeArray<Color32> pixels;
        public void Execute(int i){
            int x=i&63,y=i>>6;
            uint seed=unchecked((uint)((x>>3)+8*(y>>3)+1)*2654435761u);
            seed=unchecked((seed^(seed>>16))*2246822519u);
            float u=((x&7)-3.5f+((seed&255)-127f)*.009f)*.4f;
            float v=((y&7)-3.5f+(((seed>>8)&255)-127f)*.009f)*.4f;
            float pit=Mathf.Max(0,1-u*u-v*v);
            float slope=pit*pit*(175+80*(seed>>24)/255f);
            pixels[i]=new Color32((byte)(128+u*slope),(byte)(128+v*slope),(byte)(255*pit*pit),255);
        }
    }

    public sealed partial class Homecoming
    {
        JobHandle face132Job;
        NativeArray<Color32> face132Pixels;
        Texture2D face132Pores;
        MaterialPropertyBlock face132Block;
        MaterialPropertyBlock Face132Surface(){
            if(face132Block!=null)return face132Block;
            if(!face132Pixels.IsCreated){
                face132Pixels=new NativeArray<Color32>(4096,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
                face132Job=new Face132Pores{pixels=face132Pixels}.Schedule(4096,256);
                return null;
            }
            if(!face132Job.IsCompleted)return null;
            face132Job.Complete();
            face132Pores=new Texture2D(64,64,TextureFormat.RGBA32,true,true){
                name="Face132 pores",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear
            };
            face132Pores.SetPixelData(face132Pixels,0);
            face132Pores.Apply(true,true);
            face132Pixels.Dispose();
            face132Block=new MaterialPropertyBlock();
            face132Block.SetTexture("_Face132Pores",face132Pores);
            face132Block.SetFloat("_Face132Near",1);
            return face132Block;
        }
        void Face132Release(){
            if(face132Pixels.IsCreated){face132Job.Complete();face132Pixels.Dispose();}
            if(face132Pores)Destroy(face132Pores);
            face132Block=null;
        }

        internal sealed partial class Face127Actor
        {
            internal readonly int face132Count;
            readonly SkinnedMeshRenderer face132Hair,face132EyeL,face132EyeR;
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

            void Face132Surface(MaterialPropertyBlock block){
                face132Active=block!=null;
                if(skin)skin.SetPropertyBlock(block);
                if(face132Hair)face132Hair.SetPropertyBlock(block);
                if(face132EyeL)face132EyeL.SetPropertyBlock(block);
                if(face132EyeR)face132EyeR.SetPropertyBlock(block);
            }
            void Face132Leave(){
                if(!face132Active)return;
                Face132Surface(null);
                face132Left.Restore();face132Right.Restore();
                face132Gaze=face132Goal=default;face132Wait=0;
            }
            void Face132Weight(int i,float value){
                if(values[i]==value)return;
                values[i]=value;
                skin.SetBlendShapeWeight(i,100*value);
            }
            void Face132Pose(Homecoming game,float dt,float range,float blink,float open,float wide,
                ref float angry,ref float afraid,ref float amused){
                if(range>=20.25f){
                    if(face132Active){
                        Face132Leave();
                        for(int i=6;i<values.Length;i++)Face132Weight(i,0);
                    }
                    return;
                }
                if(!face132Active){
                    var block=game.Face132Surface();
                    if(block==null)return;
                    Face132Surface(block);
                }
                float strength=1-Mathf.SmoothStep(0,1,(range-12.25f)/8);
                face132Phase+=dt*face132Rate;
                float breath=.5f+.5f*Mathf.Sin(face132Phase);
                face132Wait-=dt;
                if(face132Wait<=0){
                    face132Wait=.32f+RandomGap()*(speaking?.62f:1.16f);
                    face132Goal=new Vector2((RandomGap()-.5f)*1.55f,(RandomGap()-.5f)*.86f);
                }
                face132Gaze=Vector2.MoveTowards(face132Gaze,face132Goal,dt*19);
                Vector2 turn=face132Gaze*(strength*(1-blink));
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
