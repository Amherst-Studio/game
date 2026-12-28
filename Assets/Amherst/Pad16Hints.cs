using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Amherst
{
    // Every hint is written where it is shown, with each control named in braces: a command of Actions, such as
    // {EnterExit} or {Board}, which becomes the picture of whatever is bound to it. Nothing else in a sentence is touched.
    // Text() is asked each time the hint is drawn, so it follows the device in hand.
    public static class Pad16Hints
    {
        static readonly Dictionary<string,string> cache=new Dictionary<string,string>(64);
        static readonly Regex token=new Regex(@"\{([A-Za-z<][^{}]*)\}");
        static int cachedStamp=-1,layouts;
        static bool cachedFoot=true,cachedBike,cachedPlay70;
        static readonly Dictionary<(string keys,string pad),string> pairs=new Dictionary<(string,string),string>(64);

        // A hint that reads differently with a pad than with the keyboard. Asked for in drawing code every frame, so
        // each pair is joined once.
        internal static string Either(string keys,string pad){
            if(pairs.TryGetValue((keys,pad),out string both))return both;
            return pairs[(keys,pad)]="\u0001"+keys+"\u0002"+pad+"\u0003";
        }

        // Another keyboard layout: the caps carry other letters.
        internal static void Relabel()=>layouts++;

        // Changes whenever hints must be written again: another device or kind of pad, sticks swapped, a new binding.
        internal static int Stamp=>(Actions.Revision+layouts)*16+(Pad16.UsingPad?1+Kind()+(Southpaw?4:0):0);
        static bool Southpaw=>Pad16.Host!=null&&Pad16.Host.pad16Southpaw;

        public static string Text(string s){
            if(string.IsNullOrEmpty(s))return s;
            var game=Homecoming.Game;
            bool foot=game==null||game.Pad16Walking&&!game.Pad16Riding&&!game.Pad16Aboard;      // talking is another button in a car
            bool bike=game!=null&&game.Pad16Riding&&Valley.Page==0;          // the pause card lists both buttons itself
            int stamp=Stamp;
            if(stamp!=cachedStamp||foot!=cachedFoot||bike!=cachedBike||cachedPlay70!=(Valley.Page==0)){cachedPlay70=Valley.Page==0;cachedStamp=stamp;cachedFoot=foot;cachedBike=bike;cache.Clear();}
            if(cache.TryGetValue(s,out string hit))return hit;
            string made=Make(s,foot,bike);
            if(cache.Count>=256)cache.Clear();      // captions with distances change all the time
            cache[s]=made;
            return made;
        }

        // Apart from Text(): the closure here is made only for a string not yet in the cache.
        static string Make(string made,bool foot,bool bike){
            bool pad=Pad16.UsingPad;
            for(int from=made.IndexOf('\u0001');from>=0;from=made.IndexOf('\u0001',from)){
                int split=made.IndexOf('\u0002',from),end=made.IndexOf('\u0003',from);
                if(split<0||end<split)break;
                string one=pad?made.Substring(split+1,end-split-1):made.Substring(from+1,split-from-1);
                made=made.Substring(0,from)+one+made.Substring(end+1);
            }
            return token.Replace(made,m=>Picture(m.Groups[1].Value,pad,foot,bike)??m.Value);
        }

        static string Picture(string name,bool pad,bool foot,bool bike){
            if(name[0]=='<')return PadGlyph.Path(name);
            // Talk, shop, go in: the same key everywhere, but with a pad it is another button in a car.
            if(name=="Use")name=!pad?"Interact":foot?"Talk":"Horn";
            if(name=="Wheel"&&foot&&Valley.Page==0)name="Tune";
            if(name=="Draw")name=pad?"PadKnife":"Knife";
            if(!System.Enum.TryParse(name,out Cmd command))return null;
            // On the motorcycle a pad's north and east buttons are other commands (Pad16.cs).
            if(pad&&bike)command=command==Cmd.Board?Cmd.Dismount:command==Cmd.View?Cmd.BikeView:command;
            if(pad&&Southpaw&&(command==Cmd.Move||command==Cmd.Look))command=command==Cmd.Move?Cmd.Look:Cmd.Move;
            return Actions.Label(command);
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
