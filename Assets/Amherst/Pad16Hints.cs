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
            var game=Homecoming.Game;
            bool foot=game==null||game.Pad16Walking;      // E is another button in a car
            if(foot!=pad16Foot){pad16Foot=foot;pad16Cache.Clear();}
            string talk=foot?Name("D-right"):"L-stick click";
            if(pad16Cache.TryGetValue(s,out string hit))return hit;
            string made=s;
            made=made.Replace("ESC TO RESUME",Pad16Hints.Name("Menu")+"  RESUME");
            made=made.Replace("ESC   MENU",Pad16Hints.Name("Menu")+"   MENU");
            made=made.Replace("ESC   CLOSE",Pad16Hints.Name("B")+"   CLOSE");
            made=made.Replace("I  /  ESC    CLOSE",Pad16Hints.Name("B")+"    CLOSE");
            made=Word(made,"M   CLOSE",Pad16Hints.Name("View")+"   CLOSE");
            made=Word(made,"J    CLOSE",Pad16Hints.Name("B")+"    CLOSE");
            made=Word(made,"F   TAKE CAR",Pad16Hints.Name("Y")+"   TAKE CAR");
            made=Word(made,"F   CAR",Pad16Hints.Name("Y")+"   CAR");
            made=Word(made,"F   WALK",Pad16Hints.Name("Y")+"   WALK");
            made=Word(made,"F   Get in, back seat",Pad16Hints.Name("Y")+"   Get in, back seat");
            made=Word(made,"F   Get in, front seat",Pad16Hints.Name("Y")+"   Get in, front seat");
            made=Word(made,"F   Get out",Pad16Hints.Name("Y")+"   Get out");
            made=Word(made,"F   Let me out",Pad16Hints.Name("Y")+"   Let me out");
            made=Word(made,"O   PHONE",Pad16Hints.Name("D-up")+"   PHONE");
            made=Word(made,"N   TRAVELER","LB   TRAVELER");
            made=made.Replace("TAB   INSPECT","LB   INSPECT");
            made=made.Replace("TAB   BACK",Pad16Hints.Name("B")+"   BACK");
            made=Word(made,"C   VIEW",Pad16Hints.Name("B")+"   VIEW");
            made=Word(made,"M   MAP",Pad16Hints.Name("View")+"   MAP");
            made=Word(made,"J   JOURNAL","LB   JOURNAL");
            made=Word(made,"B   CAR","LB   CAR");
            made=Word(made,"K   PAINT","LB   PAINT");
            made=Word(made,"G   GUIDED RIDE","LB + stick: GUIDED");
            made=Word(made,"G   TAKE OVER","LB + stick: TAKE OVER");
            made=Word(made,"E     Talk",talk+"     Talk");
            made=Word(made,"E   ",talk+"   ");
            made=Word(made,"X     Request crossing","LB + stick: Request crossing");
            made=made.Replace("Press U","Hold LB, aim the stick");
            made=Word(made,"U retry","LB + stick: retry");
            made=Word(made,"U   Skip","LB + stick: Skip");
            made=Word(made,"U   Line","LB + stick: Line");
            made=Word(made,"J   See","LB + stick: See");
            made=made.Replace("hold SPACE","hold A");
            made=Word(made,"1     ","LB + stick 1     ");
            made=Word(made,"2     ","LB + stick 2     ");
            made=Gather(made);
            if(made=="E")made=talk;
            if(pad16Cache.Count>=256)pad16Cache.Clear();      // captions with distances change all the time
            pad16Cache[s]=made;
            return made;
        }

        static bool pad16Foot=true;
        static readonly System.Text.RegularExpressions.Regex pad16Wheeled=new System.Text.RegularExpressions.Regex(@"\bLB   ([A-Z]+(?: [A-Z]+)*)(\s{2,}|$)");

        // A row of hints says how the wheel is worked once, followed by what is in it.
        static string Gather(string s){
            var found=pad16Wheeled.Matches(s);
            if(found.Count==0)return s;
            var names=new List<string>();
            foreach(System.Text.RegularExpressions.Match m in found)names.Add(m.Groups[1].Value);
            string rest=pad16Wheeled.Replace(s,"").Trim();
            string wheel="LB + stick: "+string.Join(", ",names);
            return rest.Length==0?wheel:wheel+"     "+rest;
        }

        // Replace a key's name only where it does not continue a word.
        static string Word(string s,string key,string with){
            for(int i=s.IndexOf(key,System.StringComparison.Ordinal);i>=0;i=s.IndexOf(key,i,System.StringComparison.Ordinal)){
                if(i>0&&char.IsLetterOrDigit(s[i-1])){i++;continue;}
                s=s.Substring(0,i)+with+s.Substring(i+key.Length);i+=with.Length;
            }
            return s;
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

        public static void Wheel(float W,float H,string[] a,int na,string[] b,int nb,int pick,int ring,Texture2D dot,GUIStyle style){
            float cx=W*.5f,cy=H*.5f;
            GUI.color=new Color(.02f,.04f,.06f,.55f);GUI.DrawTexture(new Rect(cx-330,cy-220,660,440),dot);GUI.color=Color.white;
            DrawRing(cx,cy,118,a,na,ring==0?pick:-1,style);
            if(nb>0)DrawRing(cx,cy,176,b,nb,ring==1?pick:-1,style);
        }
        static void DrawRing(float cx,float cy,float radius,string[] names,int n,int pick,GUIStyle style){
            if(n<=0)return;
            style.fontSize=13;style.alignment=TextAnchor.MiddleCenter;
            for(int i=0;i<n;i++){
                float ang=i/(float)n*Mathf.PI*2;
                float x=cx+Mathf.Sin(ang)*(radius*1.7f-50f),y=cy-Mathf.Cos(ang)*radius;
                bool hot=i==pick;
                GUI.color=hot?new Color(1,.745f,.234f):new Color(.1f,.16f,.2f,.92f);
                GUI.DrawTexture(new Rect(x-46,y-14,92,28),Texture2D.whiteTexture);GUI.color=Color.white;
                style.normal.textColor=hot?new Color(.045f,.092f,.136f):new Color(1,.956f,.838f);
                GUI.Label(new Rect(x-46,y-14,92,28),names[i],style);
            }
        }
    }
}
