using System;
using UnityEngine;

// Cloud shadows: a tiling pattern on the sun itself (HDRP's directional light cookie), drifting with the wind. The
// pattern hangs in the light's own plane, so it falls on hills, roofs and streets alike and stretches at evening.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int CloudSide=256;
        const float CloudTile=2300;                 // metres before the pattern repeats
        Texture2D cloudMap;
        byte[] cloudCover;                          // 0 open sky, 255 the middle of a cloud
        Color32[] cloudInk;
        Vector2 cloudUv;
        Vector3 cloudFrom;
        float cloudInked=-1,cloudShade;
        float cloudHold=.6f;

        void CloudRig14(){
            cloudCover=new byte[CloudSide*CloudSide];cloudInk=new Color32[CloudSide*CloudSide];
            var raw=new float[CloudSide*CloudSide];
            float Lattice(int x,int y,int period,int seed)=>Valley.Hash01(((x%period+period)%period)+((y%period+period)%period)*997,seed);
            float Noise(float u,float v,int period,int seed){
                float x=u*period,y=v*period;int a=Mathf.FloorToInt(x),b=Mathf.FloorToInt(y);
                x-=a;y-=b;x=x*x*(3-2*x);y=y*y*(3-2*y);
                return Mathf.Lerp(Mathf.Lerp(Lattice(a,b,period,seed),Lattice(a+1,b,period,seed),x),Mathf.Lerp(Lattice(a,b+1,period,seed),Lattice(a+1,b+1,period,seed),x),y);
            }
            for(int y=0;y<CloudSide;y++)for(int x=0;x<CloudSide;x++){
                float u=(x+.5f)/CloudSide,v=(y+.5f)/CloudSide;
                float wu=u+(Noise(u,v,9,31)-.5f)*.05f,wv=v+(Noise(u,v,9,37)-.5f)*.05f;
                raw[y*CloudSide+x]=Noise(wu,wv,7,41)*.56f+Noise(wu,wv,15,43)*.27f+Noise(wu,wv,31,47)*.12f+Noise(wu,wv,63,53)*.05f;
            }
            var sorted=(float[])raw.Clone();Array.Sort(sorted);
            float from=sorted[(int)(sorted.Length*.67f)],to=sorted[(int)(sorted.Length*.80f)];
            for(int i=0;i<raw.Length;i++)cloudCover[i]=(byte)(255*Mathf.SmoothStep(0,1,(raw[i]-from)/(to-from)));
            cloudMap=new Texture2D(CloudSide,CloudSide,TextureFormat.RGBA32,false,true){name="Cloud shadows",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            sun.cookieSize2D=new Vector2(CloudTile,CloudTile);
        }
        // The player stands in the sun and the shadow of a cloud lies across the view some thirty-five metres on and beyond.
        Vector2 CloudStart(Vector3 ahead,Vector3 right,Vector3 up){
            ahead.y=0;ahead=ahead.sqrMagnitude<1e-4f?Vector3.forward:ahead.normalized;
            var best=Vector2.zero;float top=-99;
            var way=new Vector2(Vector3.Dot(ahead,right),Vector3.Dot(ahead,up))*(CloudSide/CloudTile);
            var over=new Vector3(ahead.z,0,-ahead.x);
            var side=new Vector2(Vector3.Dot(over,right),Vector3.Dot(over,up))*(CloudSide/CloudTile);
            for(int y=0;y<CloudSide;y+=5)for(int x=0;x<CloudSide;x+=5){
                float At(float m,float n)=>Cover(x+way.x*m+side.x*n,y+way.y*m+side.y*n);
                float near=At(-5,0)+At(3,0)+At(10,0)+At(17,0)*.6f+At(9,7)+At(9,-7),far=At(34,0)+At(46,14)+At(52,-16)+At(75,0);
                float sunny=1-At(230,40);
                float score=-near*4+Mathf.Min(far,2.6f)+sunny*.6f;
                if(score>top){top=score;best=new Vector2((x+.5f)/CloudSide,(y+.5f)/CloudSide);}
            }
            return best;
        }
        float Cover(float x,float y){
            int a=((int)Mathf.Floor(x)%CloudSide+CloudSide)%CloudSide,b=((int)Mathf.Floor(y)%CloudSide+CloudSide)%CloudSide;
            return cloudCover[b*CloudSide+a]/255f;
        }
        void CloudEnd14(){if(sun)sun.cookie=null;if(cloudMap)Destroy(cloudMap);}
        void CloudTick14(float dt){
            float day=1-Ramp(2,-8,sunElevation);
            cloudShade=L14.Get("cloud",.7f)*skyMix.x*Ramp(1.5f,9,sunElevation)*day;
            var here=lens.transform.position;
            Vector3 right=sun.transform.right,up=sun.transform.up;
            // After a cut the pattern is laid out afresh for the new view, always in the same way.
            if((here-cloudFrom).sqrMagnitude>625||daySnap)cloudHold=.6f;
            float held=cloudHold;cloudHold-=Mathf.Min(Valley.RealDt,.1f);
            // The search is not for every frame: four times while the view settles is enough.
            if(cloudHold>0){if(held>=.6f||(int)(held*6)!=(int)(cloudHold*6))cloudUv=CloudStart(lens.transform.forward,right,up);}
            else{
                // Seven metres a second along the wind, a little more when it is up.
                var wind=Valley.Wind;wind.y=0;
                var way=wind.sqrMagnitude>.01f?wind.normalized:Vector3.right;
                var move=here-cloudFrom-way*((5.5f+wind.magnitude*.7f)*dt);
                cloudUv+=new Vector2(Vector3.Dot(move,right),Vector3.Dot(move,up))/CloudTile;
                cloudUv.x=Mathf.Repeat(cloudUv.x,1);cloudUv.y=Mathf.Repeat(cloudUv.y,1);
            }
            cloudFrom=here;
            if(cloudShade<.02f){if(sun.cookie)sun.cookie=null;return;}
            if(Mathf.Abs(cloudShade-cloudInked)>.035f||cloudInked<0){
                cloudInked=cloudShade;
                Span<Color32> ink=stackalloc Color32[256];
                for(int i=0;i<256;i++){byte b=(byte)Mathf.RoundToInt(255*(1-cloudShade*i/255f));ink[i]=new Color32(b,b,b,255);}
                for(int i=0;i<cloudCover.Length;i++)cloudInk[i]=ink[cloudCover[i]];
                cloudMap.SetPixelData(cloudInk,0);cloudMap.Apply(false);
            }
            if(sun.cookie!=cloudMap)sun.cookie=cloudMap;
            sun.transform.position=here-right*((cloudUv.x-.5f)*CloudTile)-up*((cloudUv.y-.5f)*CloudTile);
        }
        // Share of the sun that reaches a point through the clouds.
        float CloudAt14(Vector3 p){
            if(cloudCover==null||cloudShade<.02f||!sun.cookie)return 1;
            var d=p-sun.transform.position;
            return 1-cloudShade*Cover((Vector3.Dot(d,sun.transform.right)/CloudTile+.5f)*CloudSide,(Vector3.Dot(d,sun.transform.up)/CloudTile+.5f)*CloudSide);
        }
    }
}
