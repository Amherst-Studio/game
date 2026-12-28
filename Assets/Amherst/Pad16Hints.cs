using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Amherst
{
    public static class Pad16Hints
    {
        static readonly Dictionary<string,string> pad16Cache=new Dictionary<string,string>(64);

        static int i1Revision=-1;
        static bool i1Bike,i1Pad;
        static readonly Regex i1Tokens=new Regex(@"\b(WASD|ARROWS|ESC|F3|SPACE|Space|SHIFT|Shift|TAB|[A-Z0-9])\b");

        // Replace tokens in one pass, so swapping two controls cannot rewrite the first result.
        internal static string KeyboardText(string s){
            if(!Actions.Custom)return s;
            if(s.Contains("Click to swing"))s=s.Replace("Click to swing",Actions.Label(Cmd.Primary,"Click")+" to swing");
            return i1Tokens.Replace(s,m=>{
                string token=m.Value;
                if(token=="H"&&(s.Contains("KNIFE")||s.Contains("H to draw")||s.Contains("H NEXT")||s=="H DRAW"))return Actions.Label(Cmd.Knife,"H");
                switch(token){
                    case "WASD":return KeyboardText("W A S D");
                    case "ARROWS":return Actions.Label(Cmd.Up,"↑")+" "+Actions.Label(Cmd.Previous,"←")+" "+
                        Actions.Label(Cmd.Down,"↓")+" "+Actions.Label(Cmd.Next,"→");
                    case "ESC":return Actions.Label(Cmd.Pause,token);
                    case "TAB":return Actions.Label(Cmd.Inspect,token);
                    case "Space":case "SPACE":return Actions.Label(Cmd.JumpBrake,token);
                    case "Shift":case "SHIFT":return Actions.Label(Cmd.Run,token);
                }
                if((token=="A"||token=="I")&&m.Length+m.Index<s.Length&&
                    !s.Contains("W A S D")&&!s.Contains("A D Lean")&&!s.Contains(token+"  "))return token;
                if(char.IsDigit(token[0])){
                    if(!s.Contains("Hold "+token)&&!s.Contains(token+"  ")&&!s.Contains(token+" starts"))return token;
                    token="Digit"+token;
                }
                return System.Enum.TryParse(token,out Key key)?Actions.Label(Actions.Command(key),m.Value):m.Value;
            });
        }

        static string ButtonName(string which){
            Cmd action=which switch {
                "Menu"=>Cmd.Menu,"View"=>Cmd.OpenMap,"D-up"=>Cmd.Raise,"D-right"=>Cmd.Talk,
                "A"=>Valley.Page==1?Cmd.Click:i1Bike?Cmd.RearBrake:pad16Foot?Cmd.Sprint:Cmd.Handbrake,
                "B"=>i1Bike?Cmd.BikeView:Cmd.View,
                "X"=>Valley.Page==1?Cmd.Pin:Cmd.Punch,
                "Y"=>i1Bike?Cmd.Dismount:Cmd.Board,_=>Cmd.None
            };
            return Actions.Label(action,Name(which));
        }

        // A face button's name on the pad in hand, whatever it is bound to in the street.
        internal static string Face(string which)=>Name(which);

        public static string Text(string s){
            if(string.IsNullOrEmpty(s))return s;
            var game=Homecoming.Game;
            bool foot=game==null||game.Pad16Walking&&!game.Pad16Riding;      // E and C are other buttons in a car or on the bike
            bool bike=game!=null&&game.Pad16Riding,pad=Pad16.UsingPad;
            int kind=pad?Kind():0;
            if(foot!=pad16Foot||kind!=pad16Named||bike!=i1Bike||pad!=i1Pad||i1Revision!=Actions.Revision){
                pad16Foot=foot;pad16Named=kind;i1Bike=bike;i1Pad=pad;i1Revision=Actions.Revision;pad16Cache.Clear();
            }
            if(!pad){
                if(!Actions.Custom)return s;
                if(pad16Cache.Count>=256)pad16Cache.Clear();
                if(!pad16Cache.TryGetValue(s,out var keys))pad16Cache[s]=keys=KeyboardText(s);
                return keys;
            }
            string talk=foot?ButtonName("D-right"):Actions.Label(Cmd.Horn,"L-stick click");
            if(pad16Cache.TryGetValue(s,out string hit))return hit;
            string made=s;
            for(int i=0;i<pad16Phrases.GetLength(0);i++)
                if(made.IndexOf(pad16Phrases[i,0],System.StringComparison.Ordinal)>=0)made=made.Replace(pad16Phrases[i,0],Buttons(pad16Phrases[i,1]));
            made=made.Replace("ESC TO RESUME",ButtonName("Menu")+"  RESUME");
            made=made.Replace("ESC   MENU",ButtonName("Menu")+"   MENU");
            made=made.Replace("ESC   CLOSE",Actions.Label(Cmd.Close,Name("B"))+"   CLOSE");
            made=made.Replace("I  /  ESC    CLOSE",Actions.Label(Cmd.Close,Name("B"))+"    CLOSE");
            made=Word(made,"M   CLOSE",ButtonName("View")+"   CLOSE");
            made=Word(made,"J    CLOSE",Actions.Label(Cmd.Close,Name("B"))+"    CLOSE");
            made=Word(made,"F   TAKE CAR",ButtonName("Y")+"   TAKE CAR");
            made=Word(made,"F   CAR",ButtonName("Y")+"   CAR");
            made=Word(made,"F   WALK",ButtonName("Y")+"   WALK");
            made=Word(made,"F   Get in, back seat",ButtonName("Y")+"   Get in, back seat");
            made=Word(made,"F   Get in, front seat",ButtonName("Y")+"   Get in, front seat");
            made=Word(made,"F   Get out",ButtonName("Y")+"   Get out");
            made=Word(made,"F   Let me out",ButtonName("Y")+"   Let me out");
            made=Word(made,"O   PHONE",ButtonName("D-up")+"   PHONE");
            if(made.Contains("KNIFE")||made.Contains("H to draw")){
                string knife=Actions.Label(Cmd.PadKnife,Name("D-down"));
                made=Word(made,"H DRAW",knife+" DRAW");
                made=Word(made,"H SHEATH",knife+" SHEATH");
                made=Word(made,"H to draw",knife+" to draw");
            }
            made=made.Replace("N   HOLD TO CHOOSE","Hold LB on Switch");
            made=Word(made,"N   SWITCH","LB   SWITCH");
            made=made.Replace("TAB   INSPECT","LB   INSPECT");
            made=made.Replace("TAB   BACK",Actions.Label(Cmd.LeaveInspect,Name("B"))+"   BACK");
            made=Word(made,"C   VIEW",foot?"LB   VIEW":ButtonName("B")+"   VIEW");      // on foot B is the menu
            made=Word(made,"M   MAP",ButtonName("View")+"   MAP");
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
            made=made.Replace("hold SPACE","hold "+Actions.Label(Cmd.Handbrake,Name("A")));
            made=Word(made,"1     ","LB + stick 1     ");
            made=Word(made,"2     ","LB + stick 2     ");
            made=Gather(made).Replace("LB",Actions.Label(Cmd.Wheel,"LB"));
            if(kind==1)made=Pad16Sense.Own(made);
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
            {"WASD   Walk    /    Shift   Run    /    N   Switch / hold to choose    /    F   Get in","Left stick   Walk    /    {A}   Run    /    LB + stick: Switch / hold to choose    /    {Y}   Get in"},
            {"WASD Drive  /  F Step out","{RT} Drive  /  Left stick Steer  /  {Y} Step out"},
            {"W Throttle  /  S Brake  /  A D Lean  /  Space Rear brake  /  Shift Edge  /  C View  /  F Get off",
                "{RT} Throttle / {LT} Brake / Left stick Lean / {A} Rear brake / LB Push / {B} View / {Y} Get off"},
            {"N   Switch / hold to choose    /    B   Car    /    K   Paint","LB + stick: Switch / hold to choose, Swap car, Paint"},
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
            {"C   Camera view    /    P   Photo","LB + stick: View, Postcard"},
            {"DRAG OR Q E","RIGHT STICK"},{"SCROLL OR Z","TRIGGERS"},
            {"M opens","{View} opens"},{"O  phone","{D-up}  phone"},
            {"I     All activities","LB + stick: Activities"},
            {"0  /  ESC   CLOSE","{Menu}   CLOSE"},
            {"Drag to pan    /    Scroll to zoom    /    Right-click to pin","Left stick to move    /    Triggers to zoom    /    {A} to pin"},
            {"Right-click the map to move the pin","On the map, {A} moves the pin"},
            {"Click to swing","{X} to swing"},
            {"Hold 5 again to stop the fare shift","Hold Taxi on the LB wheel again to stop the fare shift"},
            {"Hold 6 again to stop the supper run","Hold Supper on the LB wheel again to stop the supper run"},
            {"Hold 5 taxi    Hold 6 supper    8 race    7 this page","LB wheel: Taxi, Supper (hold), Race, Side stats"},
            {"    9 leaves","    LB: Leave race"},{"8 starts the race","Race on the LB wheel starts it"},{"8 starts    best","LB: Race    best"},
        };
        static string Buttons(string s){
            foreach(string b in new[]{"A","B","X","Y","RT","LT","View","Menu","D-up"})s=s.Replace("{"+b+"}",ButtonName(b));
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
            if(which=="Menu")return kind==1?"Options":"Menu";
            if(which=="View")return kind==1?"Create":"View";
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
            if(Pad16Sense.Sony(pad))return 1;
            string n=pad.displayName??pad.name??"";
            if(n.IndexOf("Dual",System.StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("PlayStation",System.StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Wireless Controller",System.StringComparison.OrdinalIgnoreCase)>=0)return 1;
            if(n.IndexOf("Switch",System.StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Pro Controller",System.StringComparison.OrdinalIgnoreCase)>=0)return 2;
            return 0;
        }
    }
    // The action wheel: two rings of names, the chosen one in gold. Drawn again only when something on it changes.
    public sealed class Pad16Wheel : VisualElement
    {
        static readonly Color Gold=new Color(1,.745f,.234f),Ink=new Color(.045f,.092f,.136f,.95f),
            Glass=new Color(.025f,.055f,.082f,.82f),Milk=new Color(1,.956f,.838f),Shade=new Color(.02f,.04f,.06f,.55f);
        int first,second,pick,ring;

        public Pad16Wheel(){generateVisualContent+=Paint;}

        internal void Pad16Set(string[] a,int na,string[] b,int nb,int pick,int ring){
            bool moved=first!=na||second!=nb||this.pick!=pick||this.ring!=ring;
            first=na;second=nb;this.pick=pick;this.ring=ring;
            while(childCount<na+nb){
                var label=new Label{pickingMode=PickingMode.Ignore};
                label.AddToClassList("wheel-name");
                Add(label);
                moved=true;
            }
            for(int i=0;i<childCount;i++){
                var label=(Label)this[i];
                bool shown=i<na+nb;
                ScreenLayer.Show(label,shown);
                if(!shown)continue;
                ScreenLayer.Say(label,i<na?a[i]:b[i-na]);
                if(!moved)continue;
                var at=Place(i);
                label.style.left=new Length(50,LengthUnit.Percent);label.style.top=new Length(50,LengthUnit.Percent);
                label.style.marginLeft=at.x-50;label.style.marginTop=at.y-14;
                label.style.color=Picked(i)?Ink:Milk;
            }
            if(moved)MarkDirtyRepaint();
        }
        // From the middle of the screen, clockwise from the top.
        Vector2 Place(int i){
            bool inner=i<first;
            float radius=inner?120:210,angle=(inner?i/(float)first:(i-first)/(float)second)*Mathf.PI*2;
            return new Vector2(Mathf.Sin(angle)*(radius*1.7f-50),-Mathf.Cos(angle)*radius);
        }
        bool Picked(int i)=>pick>=0&&(ring==0?i==pick:i==first+pick);

        void Paint(MeshGenerationContext context){
            var painter=context.painter2D;
            var mid=contentRect.size*.5f;
            painter.fillColor=Shade;
            painter.BeginPath();
            for(int i=0;i<64;i++){
                float angle=i*Mathf.PI/32;
                var p=mid+new Vector2(Mathf.Cos(angle)*392,Mathf.Sin(angle)*256);
                if(i==0)painter.MoveTo(p);else painter.LineTo(p);
            }
            painter.ClosePath();painter.Fill();
            for(int i=0;i<first+second;i++){
                var p=mid+Place(i);
                painter.fillColor=Picked(i)?Gold:Glass;
                painter.BeginPath();
                painter.MoveTo(p+new Vector2(-50,-14));painter.LineTo(p+new Vector2(50,-14));
                painter.LineTo(p+new Vector2(50,14));painter.LineTo(p+new Vector2(-50,14));
                painter.ClosePath();painter.Fill();
            }
        }
    }
}
