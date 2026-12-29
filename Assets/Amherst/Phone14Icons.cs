using System;
using UnityEngine;

namespace Amherst
{
    // Pictures of the phone, all made here: simple shapes drawn from distances, so that they stay
    // sharp, and three backgrounds after the ridges around the valley.
    public static class Icons14
    {
        public static Texture2D Call,Chat,Pin,Camera,Gear,Car,Next,Prev,Down,Sun,Cloud,Rain,Fog,Moon,Disc,Shade,Glow,Wheel,Market,Quad,Quests74;
        public static readonly Texture2D[] Papers=new Texture2D[3];
        public static readonly string[] PaperNames={"Morning on the Notch","Evening on the river","Night over the hills"};
        const int N=128;

        static float Len(float x,float y)=>Mathf.Sqrt(x*x+y*y);
        static float Box(float x,float y,float w,float h,float r){
            float a=Mathf.Abs(x)-w+r,b=Mathf.Abs(y)-h+r;
            return Mathf.Min(Mathf.Max(a,b),0)+Len(Mathf.Max(a,0),Mathf.Max(b,0))-r;
        }
        static float Bar(float x,float y,float ax,float ay,float bx,float by,float r){
            float px=x-ax,py=y-ay,dx=bx-ax,dy=by-ay;
            float t=Mathf.Clamp01((px*dx+py*dy)/(dx*dx+dy*dy));
            return Len(px-dx*t,py-dy*t)-r;
        }
        // Points run from -1 to 1, y up; a negative distance is inside.
        static Texture2D Draw(string name,Func<float,float,float> shape){
            var pixels=new Color32[N*N];
            for(int j=0;j<N;j++)for(int i=0;i<N;i++){
                float d=shape((i+.5f)/N*2-1,(j+.5f)/N*2-1)*N*.5f;
                pixels[j*N+i]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(.5f-d)));
            }
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,true){name="Phone14 "+name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }
        public static void Make(){
            if(Call!=null)return;
            // A receiver: a thick arc with two pads, its back toward -u.
            float Receiver(float u,float v){
                float r=Len(u-.62f,v),arc=Mathf.Abs(r-.86f)-.13f;
                float cut=Mathf.Abs(v)-.52f;
                float body=Mathf.Max(Mathf.Max(arc,cut),u-.62f);     // only the near side of the ring
                float a=Box(u+.02f,v-.50f,.25f,.17f,.09f),b=Box(u+.02f,v+.50f,.25f,.17f,.09f);
                return Mathf.Min(body,Mathf.Min(a,b));
            }
            Call=Draw("call",(x,y)=>Receiver((x+y)*.7071f,(y-x)*.7071f));
            Down=Draw("down",(x,y)=>Receiver(-y-.12f,x));
            Chat=Draw("chat",(x,y)=>{
                float body=Box(x,y-.10f,.70f,.50f,.26f);
                float tail=Mathf.Max(Mathf.Max(-(x+.46f),y+.30f),(x+.46f)*.62f+(-y-.72f)*.8f);
                float d=Mathf.Min(body,tail);
                for(int k=-1;k<=1;k++)d=Mathf.Max(d,.085f-Len(x-k*.30f,y-.10f));
                return d;
            });
            Quests74=Draw("Quests",(x,y)=>Mathf.Min(
                Mathf.Abs(Box(x,y,.79f,.84f,.22f))-.065f,
                Mathf.Min(Bar(x,y,-.46f,0,-.12f,-.35f,.1f),Bar(x,y,-.12f,-.35f,.47f,.39f,.1f))));
            Pin=Draw("pin",(x,y)=>{
                float head=Len(x,y-.24f)-.50f;
                float side=Mathf.Abs(x)*.86f+(-.72f-y)*.51f;     // two flanks meeting in the tip
                float cone=Mathf.Max(side,y-.02f);
                return Mathf.Max(Mathf.Min(head,cone),.19f-Len(x,y-.24f));
            });
            Camera=Draw("camera",(x,y)=>{
                float body=Mathf.Min(Box(x,y+.06f,.74f,.47f,.14f),Box(x,y-.42f,.27f,.17f,.09f));
                float ring=Mathf.Abs(Len(x,y+.06f)-.27f)-.062f;
                return Mathf.Max(Mathf.Max(body,-ring),.05f-Len(x-.55f,y-.24f));
            });
            Gear=Draw("gear",(x,y)=>{
                float r=Len(x,y),a=Mathf.Atan2(y,x),k=Mathf.PI/4;
                a=Mathf.Repeat(a+k*.5f,k)-k*.5f;
                float tooth=Box(r*Mathf.Cos(a)-.60f,r*Mathf.Sin(a),.17f,.125f,.04f);
                return Mathf.Max(Mathf.Min(r-.54f,tooth),.225f-r);
            });
            Car=Draw("car",(x,y)=>{
                // From ahead: roof, bonnet, wheels, with glass and lamps left open.
                float roof=Mathf.Max(Box(x,y-.30f,.52f,.36f,.12f),(Mathf.Abs(x)-.60f)*.93f+(y-.10f)*.37f);
                float body=Box(x,y+.18f,.72f,.31f,.13f);
                float wheels=Box(Mathf.Abs(x)-.52f,y+.52f,.13f,.17f,.06f);
                float d=Mathf.Min(roof,Mathf.Min(body,wheels));
                float glass=Mathf.Max(Box(x,y-.30f,.42f,.20f,.05f),(Mathf.Abs(x)-.47f)*.93f+(y-.16f)*.37f);
                d=Mathf.Max(d,-glass);
                return Mathf.Max(d,.105f-Len(Mathf.Abs(x)-.47f,y+.13f));
            });
            Next=Draw("next",(x,y)=>Mathf.Min(Bar(x,y,-.22f,.46f,.24f,0,.10f),Bar(x,y,-.22f,-.46f,.24f,0,.10f)));
            Prev=Draw("prev",(x,y)=>Mathf.Min(Bar(x,y,.22f,.46f,-.24f,0,.10f),Bar(x,y,.22f,-.46f,-.24f,0,.10f)));
            float SunShape(float x,float y,float cx,float cy,float size){
                x=(x-cx)/size;y=(y-cy)/size;
                float r=Len(x,y),a=Mathf.Atan2(y,x),k=Mathf.PI/4;
                a=Mathf.Repeat(a+k*.5f,k)-k*.5f;
                return Mathf.Min(r-.38f,Bar(r*Mathf.Cos(a),r*Mathf.Sin(a),.60f,0,.82f,0,.07f))*size;
            }
            float CloudShape(float x,float y)=>Mathf.Min(Box(x,y+.22f,.66f,.22f,.22f),Mathf.Min(Len(x+.20f,y-.05f)-.34f,Len(x-.24f,y+.02f)-.27f));
            Sun=Draw("sun",(x,y)=>SunShape(x,y,0,0,1));
            Moon=Draw("moon",(x,y)=>Mathf.Max(Len(x+.05f,y)-.66f,.60f-Len(x-.30f,y-.22f)));
            Cloud=Draw("cloud",CloudShape);
            Rain=Draw("rain",(x,y)=>{
                float d=CloudShape(x,y-.22f);
                for(int k=-1;k<=1;k++)d=Mathf.Min(d,Bar(x,y,k*.34f+.05f,-.44f,k*.34f-.06f,-.76f,.055f));
                return d;
            });
            Fog=Draw("fog",(x,y)=>Mathf.Min(Bar(x,y,-.52f,.42f,.52f,.42f,.075f),Mathf.Min(Bar(x,y,-.72f,.14f,.40f,.14f,.075f),
                Mathf.Min(Bar(x,y,-.40f,-.14f,.72f,-.14f,.075f),Bar(x,y,-.56f,-.42f,.48f,-.42f,.075f)))));
            Disc=Draw("disc",(x,y)=>Len(x,y)-.96f);
            Wheel=Draw("wheel",(x,y)=>{
                float r=Len(x,y),d=Mathf.Min(Mathf.Abs(r-.70f)-.10f,r-.20f);
                return Mathf.Min(d,Mathf.Min(Bar(x,y,-.66f,.06f,.66f,.06f,.075f),Bar(x,y,0,0,0,-.66f,.075f)));
            });
            Market=Draw("market",(x,y)=>{
                float d=Bar(x,y,-.62f,.42f,-.22f,.08f,.09f);
                d=Mathf.Min(d,Bar(x,y,-.22f,.08f,.18f,.28f,.09f));
                d=Mathf.Min(d,Bar(x,y,.18f,.28f,.62f,-.38f,.09f));
                d=Mathf.Min(d,Bar(x,y,-.70f,.58f,.70f,.58f,.07f));
                return d;
            });
            Quad=Draw("quad",(x,y)=>{
                float a=Box(x+.34f,y-.34f,.24f,.24f,.08f);
                float b=Box(x-.34f,y-.34f,.24f,.24f,.08f);
                float c=Box(x+.34f,y+.34f,.24f,.24f,.08f);
                float d=Len(x-.34f,y+.34f)-.24f;
                return Mathf.Min(Mathf.Min(a,b),Mathf.Min(c,d));
            });
            // Light from above on tiles and cards.
            Shade=Ramp("shade",(t)=>new Color(1,1,1,1)*Mathf.Lerp(.80f,1.06f,t)+new Color(0,0,0,1));
            Glow=Ramp("glow",(t)=>new Color(0,0,0,Mathf.SmoothStep(0,.62f,t)));
            for(int i=0;i<Papers.Length;i++)Papers[i]=Paper(i);
        }
        static Texture2D Ramp(string name,Func<float,Color> f){
            var tex=new Texture2D(1,64,TextureFormat.RGBA32,false){name="Phone14 "+name,wrapMode=TextureWrapMode.Clamp};
            for(int j=0;j<64;j++)tex.SetPixel(0,j,f(j/63f));
            tex.Apply(false,true);return tex;
        }
        static Texture2D Paper(int kind){
            const int W=300,H=640;
            var top=new[]{new Color(.42f,.63f,.80f),new Color(.20f,.21f,.42f),new Color(.012f,.025f,.065f)}[kind];
            var low=new[]{new Color(.98f,.86f,.68f),new Color(.98f,.55f,.33f),new Color(.075f,.13f,.22f)}[kind];
            var far=new[]{new Color(.56f,.68f,.72f),new Color(.47f,.28f,.42f),new Color(.055f,.10f,.17f)}[kind];
            var near=new[]{new Color(.09f,.20f,.17f),new Color(.075f,.055f,.115f),new Color(.008f,.017f,.032f)}[kind];
            var pixels=new Color32[W*H];
            float Ridge(float x,int k){
                // Long quiet backs with a notch, as seen from the fields.
                float s=k*13.7f,y=.47f-k*.075f;
                y+=.050f*Mathf.Sin(x*3.1f+s)+.026f*Mathf.Sin(x*7.3f+s*1.7f)+.009f*Mathf.Sin(x*17+s*.6f)+.0035f*Mathf.Sin(x*61+s);
                if(k==1)y-=.045f*Mathf.Exp(-Mathf.Pow((x-.62f)/.055f,2));
                return y;
            }
            for(int i=0;i<W;i++){
                float x=i/(float)W;
                for(int j=0;j<H;j++){
                    float y=j/(float)H;
                    var c=Color.Lerp(low,top,Mathf.Pow(Mathf.Clamp01((y-.36f)/.62f),.72f));
                    if(kind==1){float d=Len(x-.70f,(y-.505f)*2.13f);c=Color.Lerp(c,new Color(1,.86f,.58f),Mathf.Clamp01((.062f-d)*180)*.95f+.30f*Mathf.Exp(-d*d*26));}
                    if(kind==2){
                        int h=unchecked((i*73856093)^(j*19349663));h=unchecked(h*(h>>13|1))&0xffff;
                        if(h<42&&y>.5f)c+=Color.white*(.25f+.6f*(h/42f))*Mathf.Clamp01((y-.5f)*3);
                    }
                    for(int k=0;k<5;k++){
                        float edge=(Ridge(x,k)-y)*H;
                        if(edge<=-.5f)continue;
                        var body=Color.Lerp(far,near,k/4f);
                        // Haze lies in the valleys between.
                        body=Color.Lerp(body,low,(kind==2?.10f:.30f)*(1-k/4f)*Mathf.Clamp01(edge/70));
                        c=Color.Lerp(c,body,Mathf.Clamp01(edge+.5f));
                    }
                    c.a=1;pixels[j*W+i]=c;
                }
            }
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,true){name="Phone14 paper "+kind,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }
    }
}
