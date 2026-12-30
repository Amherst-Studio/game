using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    internal static class Paint165 {
        internal static readonly int Grain=Shader.PropertyToID("_Paint133Grain"),Wet=Shader.PropertyToID("_Paint133Wet");
        static Shader body,pane;

        // Saved materials keep both instanced variants in the player.
        internal static Material Surface(Material m,int kind,bool glass=false){
            if(glass){
                if(!pane)pane=Resources.Load<Material>("Paint133Pane").shader;
                m.shader=pane;
            }else{
                if(!body)body=Resources.Load<Material>("Paint133Body").shader;
                m.shader=body;
            }
            m.enableInstancing=true;
            m.SetFloat("_Paint133Kind",kind);
            // A clean finish needs no per-instance dirt table. Keep the existing paint batches.
            m.SetVector("_Paint133State",new Vector4(0,.5f,.93f,0));
            m.SetVector("_Paint133Shape",kind==2?new Vector4(1.05f,2.32f,1.486f,-1.313f):new Vector4(.94f,2.24f,1.324f,-1.326f));
            return m;
        }
    }

    public sealed partial class Neighborhood {
        sealed partial class StreetFleet {
            IEnumerator<bool> paint165Start;
            float paint165Wet=-1;
            void Paint165Tick(){
                if(Valley.Headless)return;
                if(paint165Start!=null&&!paint165Start.MoveNext()){
                    paint165Start.Dispose();
                    paint165Start=null;
                }
                if(paint165Wet!=Valley.Wet)Shader.SetGlobalFloat(Paint165.Wet,paint165Wet=Valley.Wet);
            }

            static uint Paint165Hash(int key){
                unchecked{
                    uint h=(uint)key;
                    h=(h^(h>>16))*0x7feb352d;
                    h=(h^(h>>15))*0x846ca68b;
                    return h^(h>>16);
                }
            }
            IEnumerator<bool> Paint165Prepare(){
                Shader.SetGlobalTexture(Paint165.Grain,Texture2D.grayTexture);
                Shader.SetGlobalTexture("_Paint133Rows",Texture2D.blackTexture);
                const int size=128;
                var grain=Keep(new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                    name="Flake and beads",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat});
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++){
                    for(int x=0;x<size;x++){
                        int i=y*size+x;
                        uint h=Paint165Hash(i+683);
                        pixels[i]=new Color32(128,128,(byte)(h&255),(byte)((h>>8)&255));
                    }
                    if(y%32==31)yield return true;
                }
                // Wrapped cap slopes share the flake tile. Neutral mips lose the small highlights.
                for(int i=1;i<=360;i++){
                    if(i%90==0)yield return true;
                    uint h=Paint165Hash(i);
                    int u=(int)(h&127),v=(int)(h>>8&127);
                    float radius=1.1f+2.6f*Mathf.Pow((h>>16)/65535f,4);
                    for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){
                        float r=(x*x+y*y)/(radius*radius);
                        if(r>=1)continue;
                        int j=((v+y)&127)*size+((u+x)&127);
                        float slope=116*Mathf.Clamp01((1-r)*4)/radius;
                        pixels[j].r=(byte)(128+x*slope);pixels[j].g=(byte)(128+y*slope);
                    }
                }
                grain.SetPixels32(pixels);grain.Apply(true,true);
                Shader.SetGlobalTexture(Paint165.Grain,grain);
            }
        }
    }
}
