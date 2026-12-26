using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    public static class Pad16Hints
    {
        static readonly Dictionary<string,string> pad16Cache=new Dictionary<string,string>(64);

        public static string Text(string s){
            if(string.IsNullOrEmpty(s)||!Pad16.UsingPad)return s;
            if(pad16Cache.TryGetValue(s,out string hit))return hit;
            string made=s;
            made=made.Replace("ESC TO RESUME",Pad16Hints.Name("Menu")+"  RESUME");
            made=made.Replace("ESC   MENU",Pad16Hints.Name("Menu")+"   MENU");
            made=made.Replace("ESC   CLOSE",Pad16Hints.Name("B")+"   CLOSE");
            made=made.Replace("I  /  ESC    CLOSE",Pad16Hints.Name("B")+"    CLOSE");
            made=made.Replace("M   CLOSE",Pad16Hints.Name("View")+"   CLOSE");
            made=made.Replace("J    CLOSE",Pad16Hints.Name("B")+"    CLOSE");
            made=made.Replace("F   TAKE CAR",Pad16Hints.Name("Y")+"   TAKE CAR");
            made=made.Replace("F   CAR",Pad16Hints.Name("Y")+"   CAR");
            made=made.Replace("F   WALK",Pad16Hints.Name("Y")+"   WALK");
            made=made.Replace("F   Get in, back seat",Pad16Hints.Name("Y")+"   Get in, back seat");
            made=made.Replace("F   Get in, front seat",Pad16Hints.Name("Y")+"   Get in, front seat");
            made=made.Replace("F   Get out",Pad16Hints.Name("Y")+"   Get out");
            made=made.Replace("F   Let me out",Pad16Hints.Name("Y")+"   Let me out");
            made=made.Replace("O   PHONE",Pad16Hints.Name("D-up")+"   PHONE");
            made=made.Replace("N   TRAVELER", "LB   TRAVELER");
            made=made.Replace("TAB   INSPECT","LB   INSPECT");
            made=made.Replace("TAB   BACK",Pad16Hints.Name("B")+"   BACK");
            made=made.Replace("C   VIEW",Pad16Hints.Name("B")+"   VIEW");
            made=made.Replace("M   MAP",Pad16Hints.Name("View")+"   MAP");
            made=made.Replace("J   JOURNAL","LB   JOURNAL");
            made=made.Replace("B   CAR","LB   CAR");
            made=made.Replace("K   PAINT","LB   PAINT");
            made=made.Replace("G   GUIDED RIDE","LB   GUIDED RIDE");
            made=made.Replace("G   TAKE OVER","LB   TAKE OVER");
            made=made.Replace("E     Talk","D-pad right     Talk");
            made=made.Replace("E   ","D-pad right   ");
            made=made.Replace("X     Request crossing","LB     Request crossing");
            made=made.Replace("Press U","Use the wheel");
            made=made.Replace("U retry","wheel retry");
            made=made.Replace("U   Skip","LB   Skip");
            made=made.Replace("U   Line","LB   Line");
            made=made.Replace("hold SPACE","hold A");
            made=made.Replace("1     ","LB 1     ");
            made=made.Replace("2     ","LB 2     ");
            if(made=="E")made=Pad16Hints.Name("D-right");
            pad16Cache[s]=made;
            return made;
        }

        public static string Name(string which){
            int kind=Kind();
            if(which=="Menu")return "Menu";
            if(which=="View")return "View";
            if(which=="D-up")return "D-up";
            if(which=="D-right")return "D-right";
            if(kind==1){
                if(which=="A")return "Cross";
                if(which=="B")return "Circle";
                if(which=="X")return "Square";
                if(which=="Y")return "Triangle";
            }
            if(kind==2){
                if(which=="A")return "B";
                if(which=="B")return "A";
                if(which=="X")return "Y";
                if(which=="Y")return "X";
            }
            return which;
        }

        public static int Kind(){
            var pad=Pad16.Host!=null&&Pad16.Host.pad16Virtual!=null?Pad16.Host.pad16Virtual:Gamepad.current;
            if(pad==null)return 0;
            string n=pad.displayName??pad.name??"";
            if(n.IndexOf("Dual",System.StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("PlayStation",System.StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Wireless Controller",System.StringComparison.OrdinalIgnoreCase)>=0)return 1;
            if(n.IndexOf("Switch",System.StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Pro Controller",System.StringComparison.OrdinalIgnoreCase)>=0)return 2;
            return 0;
        }

        public static Texture2D Dot(){
            var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){
                float dx=x-15.5f,dy=y-15.5f;
                tex.SetPixel(x,y,dx*dx+dy*dy<15*15?Color.white:Color.clear);
            }
            tex.Apply();return tex;
        }

        public static void Glyphs(float W,float H,Texture2D dot,GUIStyle style){
            // Small legend, clear of the taken corners: just above the hint row, left of the speed block.
            float x=430,y=H-62;
            DrawGlyph(x,y,"Y",dot,style);
            DrawGlyph(x+36,y,"A",dot,style);
            DrawGlyph(x+72,y,"X",dot,style);
        }

        public static void DrawGlyph(float x,float y,string face,Texture2D dot,GUIStyle style){
            int kind=Kind();
            Color c=new Color(.2f,.22f,.26f);
            string letter=face;
            if(kind==1){
                if(face=="A"){c=new Color(.35f,.55f,.95f);letter="";}
                else if(face=="B"){c=new Color(.9f,.3f,.3f);letter="";}
                else if(face=="X"){c=new Color(.85f,.4f,.75f);letter="";}
                else if(face=="Y"){c=new Color(.3f,.75f,.4f);letter="";}
            }else{
                if(face=="A")c=new Color(.35f,.72f,.32f);
                else if(face=="B")c=new Color(.86f,.28f,.24f);
                else if(face=="X")c=new Color(.25f,.48f,.9f);
                else if(face=="Y")c=new Color(.92f,.78f,.2f);
                if(kind==2)letter=Name(face);
            }
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,22,22),dot);GUI.color=Color.white;
            style.fontSize=12;style.alignment=TextAnchor.MiddleCenter;style.normal.textColor=Color.white;
            if(kind==1)DrawShape(x,y,face);
            else GUI.Label(new Rect(x,y,22,22),letter,style);
        }

        static void DrawShape(float x,float y,string face){
            GUI.color=Color.white;
            if(face=="A"){
                GUI.DrawTexture(new Rect(x+6,y+10,10,2),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x+10,y+6,2,10),Texture2D.whiteTexture);
            }else if(face=="B"){
                GUI.DrawTexture(new Rect(x+7,y+7,8,8),Texture2D.whiteTexture);
            }else if(face=="X"){
                GUI.DrawTexture(new Rect(x+6,y+6,10,10),Texture2D.whiteTexture);
            }else{
                GUI.DrawTexture(new Rect(x+10,y+5,2,12),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x+6,y+12,10,2),Texture2D.whiteTexture);
            }
            GUI.color=Color.white;
        }

        public static void Wheel(float W,float H,string[] a,int na,string[] b,int nb,int pick,int ring,Texture2D dot,GUIStyle style){
            float cx=W*.5f,cy=H*.5f;
            GUI.color=new Color(.02f,.04f,.06f,.55f);GUI.DrawTexture(new Rect(cx-210,cy-210,420,420),dot);GUI.color=Color.white;
            DrawRing(cx,cy,118,a,na,ring==0?pick:-1,style);
            if(nb>0)DrawRing(cx,cy,176,b,nb,ring==1?pick:-1,style);
        }
        static void DrawRing(float cx,float cy,float radius,string[] names,int n,int pick,GUIStyle style){
            if(n<=0)return;
            style.fontSize=13;style.alignment=TextAnchor.MiddleCenter;
            for(int i=0;i<n;i++){
                float ang=i/(float)n*Mathf.PI*2;
                float x=cx+Mathf.Sin(ang)*radius,y=cy-Mathf.Cos(ang)*radius;
                bool hot=i==pick;
                GUI.color=hot?new Color(1,.745f,.234f):new Color(.1f,.16f,.2f,.92f);
                GUI.DrawTexture(new Rect(x-46,y-14,92,28),Texture2D.whiteTexture);GUI.color=Color.white;
                style.normal.textColor=hot?new Color(.045f,.092f,.136f):new Color(1,.956f,.838f);
                GUI.Label(new Rect(x-46,y-14,92,28),names[i],style);
            }
        }
    }
}
