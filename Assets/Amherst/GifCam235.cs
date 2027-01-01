#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Keep compression and disk writes out of the action.
        sealed class Gif235Take : IDisposable {
            readonly Homecoming game;
            readonly RenderTexture prior,priorLens,target;
            readonly Texture2D[] frames;
            internal Gif235Take(Homecoming game,int count){
                this.game=game;
                prior=game.auditTarget;priorLens=game.lens.targetTexture;
                frames=new Texture2D[count];
                target=TestPicture(960,540);
                game.auditTarget=game.lens.targetTexture=target;
            }
            internal IEnumerator Prepare(){
                for(int i=0;i<frames.Length;i++){
                    frames[i]=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                    if(i%5==4)yield return null;
                }
            }
            internal bool CaptureBlack(int index){
                var frame=frames[index];
                ReadPicture(target,frame);
                var pixels=frame.GetRawTextureData<byte>();
                for(int i=0;i<pixels.Length;i+=127)if(pixels[i]>8)return false;
                return true;
            }
            internal IEnumerator Save(string path,int count){
                for(int i=0;i<count;i++){
                    File.WriteAllBytes(Path.Combine(path,$"{i+1:0000}.jpg"),frames[i].EncodeToJPG(92));
                    if(i%5==4)yield return null;
                }
            }
            public void Dispose(){
                game.auditTarget=prior;game.lens.targetTexture=priorLens;
                target.Release();Destroy(target);
                foreach(var frame in frames)if(frame)Destroy(frame);
            }
        }

        bool Gif212Inside(Vector3 point){
            var p=lens.WorldToViewportPoint(point);
            return p.z>lens.nearClipPlane&&p.x>0&&p.x<1&&p.y>0&&p.y<1;
        }
        bool Gif212Hidden(){
            var eye=lens.transform.position;
            var chest=Vector3.Lerp(activePerson.pelvis.position,activePerson.head.position,.5f);
            return !ClearTalk32(chest,eye);
        }

        string Gif235Folder(string name){
            string path=Path.Combine(TestFolder,"gif235",name);
            Directory.CreateDirectory(path);
            // Shorter retakes must end at the last new frame.
            foreach(string file in Directory.GetFiles(path,"*.jpg"))
                if(int.TryParse(Path.GetFileNameWithoutExtension(file),out int id)&&id>0&&Path.GetFileName(file)==$"{id:0000}.jpg")
                    File.Delete(file);
            return path;
        }
    }
}
#endif
