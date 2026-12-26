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
            bool foot=game==null||game.Pad16Walking&&!game.Pad16Riding;      // E and C are other buttons in a car or on the bike
            int kind=Kind();
            if(foot!=pad16Foot||kind!=pad16Named){pad16Foot=foot;pad16Named=kind;pad16Cache.Clear();}
            string talk=foot?Name("D-right"):"L-stick click";
            if(pad16Cache.TryGetValue(s,out string hit))return hit;
            string made=s;
            for(int i=0;i<pad16Phrases.GetLength(0);i++)
                if(made.IndexOf(pad16Phrases[i,0],System.StringComparison.Ordinal)>=0)made=made.Replace(pad16Phrases[i,0],Buttons(pad16Phrases[i,1]));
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
            made=Word(made,"H DRAW",Pad16Hints.Name("D-down")+" DRAW");
            made=Word(made,"H SHEATH",Pad16Hints.Name("D-down")+" SHEATH");
            made=made.Replace("H to draw",Pad16Hints.Name("D-down")+" to draw");
            made=made.Replace("Press H","Press "+Pad16Hints.Name("D-down"));
            made=made.Replace("(E / 1)","("+talk+" / LB+1)");
            made=made.Replace("(2 / Click)","(LB+2 / "+Name("X")+")");
            made=Word(made,"N   TRAVELER","LB   TRAVELER");
            made=made.Replace("TAB   INSPECT","LB   INSPECT");
            made=made.Replace("TAB   BACK",Pad16Hints.Name("B")+"   BACK");
            made=Word(made,"C   VIEW",foot?"LB   VIEW":Name("B")+"   VIEW");      // on foot B is the menu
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
        static int pad16Named=-1;

        // Whole messages and parts of them, longest first where one holds another. {Y} is the button's own name.
        static readonly string[,] pad16Phrases={
            {"WASD Walk  /  Shift Run  /  Space Jump, climb  /  F Get in","Left stick Walk  /  {A} Run  /  LB + stick: Jump  /  {Y} Get in"},
            {"WASD   Walk    /    Shift   Run    /    N   Traveler    /    F   Get in","Left stick   Walk    /    {A}   Run    /    LB + stick: Traveler    /    {Y}   Get in"},
            {"WASD Drive  /  F Step out","{RT} Drive  /  Left stick Steer  /  {Y} Step out"},
            {"W Throttle  /  S Brake  /  A D Lean  /  Space Rear brake  /  Shift Edge  /  C View  /  F Get off",
                "{RT} Throttle / {LT} Brake / Left stick Lean / {A} Rear brake / LB Push / {B} View / {Y} Get off"},
            {"N   Traveler    /    B   Car    /    K   Paint","LB + stick: Traveler, Swap car, Paint"},
            {"F   Step out","{Y}   Step out"},{"F   ENTER","{Y}   ENTER"},{"F   STEP OUT","{Y}   STEP OUT"},
            {"press F to pick it up","press {Y} to pick it up"},{"press F to step out","press {Y} to step out"},
            {"Press F to step out","Press {Y} to step out"},{"Press F to get out","Press {Y} to get out"},{"Step out with F.","Step out with {Y}."},
            {"F to get on","{Y} to get on"},{"F to get out","{Y} to get out"},{"F to step out","{Y} to step out"},
            {"press X.","use Crossing on the LB wheel."},
            {"R   Right the car","LB + stick: Recover, to right the car"},
            {"Reverse out or press R to return to the road","Reverse out, or use Recover on the LB wheel"},
            {"Press R to return to the road first","Use Recover on the LB wheel to reach the road first"},
            {"or press R to bring it here","or use Recover on the LB wheel to bring it"},
            {"press P by the pond","use Postcard on the LB wheel by the pond"},
            {"press P to keep a postcard","use Postcard on the LB wheel to keep a postcard"},
            {"Press P for postcards","Use Postcard on the LB wheel for postcards"},
            {"Press U when the marker hits green","Stones on the LB wheel when the marker is green"},
            {"then press U","then use Stones on the LB wheel"},
            {"Y   Weather     T   Time of day","LB + stick: Weather, Time of day"},
            {"C   Third person    /    P   Photo","LB + stick: View (third person), Postcard"},
            {"C   First person    /    P   Photo","LB + stick: View (first person), Postcard"},
            {"DRAG OR Q E","RIGHT STICK"},{"SCROLL OR Z","TRIGGERS"},
            {"M opens","{View} opens"},{"O  phone","{D-up}  phone"},
            {"I     All activities","LB + stick: Activities"},
            {"0  /  ESC   CLOSE","{Menu}   CLOSE"},
            {"Drag to pan    /    Scroll to zoom    /    Right-click to pin","Left stick to move    /    Triggers to zoom    /    {X} to pin"},
            {"Right-click the map to move the pin","On the map, {X} moves the pin"},
            {"Click to swing","{X} to swing"},
            {"Hold 5 again to stop the fare shift","Hold Taxi on the LB wheel again to stop the fare shift"},
            {"Hold 6 again to stop the supper run","Hold Supper on the LB wheel again to stop the supper run"},
            {"Hold 5 taxi    Hold 6 supper    8 race    7 this page","LB wheel: Taxi, Supper (hold), Race, Side stats"},
            {"    9 leaves","    LB: Leave race"},{"8 starts the race","Race on the LB wheel starts it"},{"8 starts    best","LB: Race    best"},
        };
        static string Buttons(string s){
            foreach(string b in new[]{"A","B","X","Y","RT","LT","View","Menu","D-up"})s=s.Replace("{"+b+"}",Name(b));
            return s;
        }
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
            if(which=="D-down")return "D-down";
            if(which=="D-right")return "D-right";
            if(which=="RT")return kind==1?"R2":kind==2?"ZR":"RT";
            if(which=="LT")return kind==1?"L2":kind==2?"ZL":"LT";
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

        static readonly Color Pad17Gold=new Color(1,.745f,.234f),Pad17Ink=new Color(.045f,.092f,.136f,.95f),
            Pad17Glass=new Color(.025f,.055f,.082f,.82f),Pad17Milk=new Color(1,.956f,.838f);

        public static void Wheel(float W,float H,string[] a,int na,string[] b,int nb,int pick,int ring,Texture2D dot,GUIStyle style,Font bold=null){
            float cx=W*.5f,cy=H*.5f;
            GUI.color=new Color(.02f,.04f,.06f,.55f);GUI.DrawTexture(new Rect(cx-392,cy-256,784,512),dot);GUI.color=Color.white;
            DrawRing(cx,cy,120,a,na,ring==0?pick:-1,style,bold);
            if(nb>0)DrawRing(cx,cy,210,b,nb,ring==1?pick:-1,style,bold);
        }
        static void DrawRing(float cx,float cy,float radius,string[] names,int n,int pick,GUIStyle style,Font bold){
            if(n<=0)return;
            if(bold!=null)style.font=bold;
            style.fontSize=14;style.alignment=TextAnchor.MiddleCenter;
            for(int i=0;i<n;i++){
                float ang=i/(float)n*Mathf.PI*2;
                float x=cx+Mathf.Sin(ang)*(radius*1.7f-50f),y=cy-Mathf.Cos(ang)*radius;
                bool hot=i==pick;
                GUI.color=hot?Pad17Gold:Pad17Glass;
                GUI.DrawTexture(new Rect(x-50,y-14,100,28),Texture2D.whiteTexture);GUI.color=Color.white;
                style.normal.textColor=hot?Pad17Ink:Pad17Milk;
                GUI.Label(new Rect(x-50,y-14,100,28),names[i],style);
            }
        }
    }
}
