using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Cine132Ring : VisualElement {
            float value;
            public Cine132Ring(){generateVisualContent+=Draw;}
            void Draw(MeshGenerationContext context)=>Arc72(context,0,value);
            internal void Set(float amount){
                if(amount==value)return;
                value=amount;MarkDirtyRepaint();
            }
        }

        void Cine132Hud(){
            var panel=Hud.Layer("caption36");
            float w=Hud.W,h=Hud.H,left=Intro278?float.MaxValue:cine132Length-cine132Time;
            float slide=Mathf.SmoothStep(0,1,Mathf.Min(left,Intro278?introShotTime:cine132Time)/.36f);
            float bar=Mathf.Clamp(h*.065f,38,72)*slide;
            panel.Block(0,0,w,bar,0,Color.black);
            panel.Block(0,h-bar,w,bar,0,Color.black);
            var ring=panel.Element<Cine132Ring>(w-174,h-36,26,26);
            ring.Set(Mathf.Clamp01(cine132Held/.8f));
            panel.Word(Pad16.Text(Pad16Hints.Either("Hold {Phone}  Skip","Hold {Cancel}  Skip")),
                w-139,h-42,130,38,15,Milk,"heavy");

            bool live=missions13SaidLeft>0;
            string words=live?missions13Said1:null;
            string speaker=live?missions13Speaker:cine132Who;
            if(introShotIndex==Street278&&Events16Host.Live!=null){
                words=Events16Host.Live.Words278;speaker=Events16Host.Live.Who278;
            }
            float width=Mathf.Min(w-120,860),x=(w-width)*.5f;
            if(!string.IsNullOrEmpty(words)){
                float y=Answers278?Top278(Count278)-164:h-176;
                panel.Word(speaker,x+1,y+2,width,24,17,Color.black,"heavy",TextAnchor.MiddleCenter);
                panel.Word(speaker,x,y,width,24,17,Mint,"heavy",TextAnchor.MiddleCenter);
                panel.Word(words,x+1,y+30,width,94,23,Color.black,"heavy",TextAnchor.UpperCenter,true);
                panel.Word(words,x,y+28,width,94,23,Milk,"heavy",TextAnchor.UpperCenter,true);
            }
            if(Answers278)Choices278(panel);
            if(left>1.85f)return;
            float alpha=Mathf.SmoothStep(0,1,Mathf.Min(1.85f-left,left)/.32f);
            float top=h*.18f;
            var gold=Gold;gold.a=alpha;
            panel.Block(57,top,48,3,0,gold);
            panel.Word(cine132End?"MISSION COMPLETE":"MISSION",57,top+10,w-114,24,16,gold,"heavy");
            panel.Word(cine132Title,58,top+36,w-114,60,41,new Color(0,0,0,.85f*alpha),"heavy");
            var milk=Milk;milk.a=alpha;
            panel.Word(cine132Title,56,top+34,w-114,60,41,milk,"heavy");
        }
    }
}
