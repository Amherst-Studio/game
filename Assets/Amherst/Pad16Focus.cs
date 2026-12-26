using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    public sealed class Pad16Focus
    {
        readonly Pad16Host pad16Host;
        const int Pad16Max=96;
        readonly string[] pad16Label=new string[Pad16Max];
        readonly Rect[] pad16Rect=new Rect[Pad16Max];
        // This frame's controls are still being drawn when the pad is read, so moving uses the last frame's.
        readonly string[] pad16LastLabel=new string[Pad16Max];
        readonly Rect[] pad16LastRect=new Rect[Pad16Max];
        int pad16Count,pad16LastCount,pad16Drawn,pad16LastPage=-1;
        bool pad16HasHot;Rect pad16HotRect;string pad16HotName="";
        float pad16Repeat,pad16HoldDir;
        int pad16Dir;
        bool pad16South,pad16East;
        Vector2 pad16Left,pad16Right,pad16Cursor=new Vector2(640,360);
        float pad16Lt,pad16Rt;
        bool pad16MenuPage;
        int pad16Page;
        internal bool pad16Keyboard;
        int pad16KeyRow,pad16KeyCol,pad16FieldKind;
        string pad16FieldName="";
        bool pad16Click,pad16RightClick,pad16ClickWas,pad16RightWas;
        float pad16Wheel;
        static readonly string[] Pad16Keys={
            "A","B","C","D","E","F","G","H","I","J",
            "K","L","M","N","O","P","Q","R","S","T",
            "U","V","W","X","Y","Z","0","1","2","3",
            "4","5","6","7","8","9",".",":"," ","DEL","OK"};

        public Pad16Focus(Pad16Host host){pad16Host=host;}

        public void Note(string label,Rect rect){
            if(pad16Count>=Pad16Max||Event.current==null)return;
            if(pad16Host.pad16Settings&&!pad16Host.pad16InSettings)return;      // the card behind the panel is out of reach
            if(Event.current.type!=EventType.Repaint)return;
            pad16Label[pad16Count]=label??"";
            pad16Rect[pad16Count]=rect;
            pad16Count++;
        }

        public bool Press(string label,Rect rect){
            Note(label,rect);
            if(!pad16South||!pad16HasHot||pad16Keyboard||!Same(pad16HotRect,rect)||pad16Host.pad16Settings&&!pad16Host.pad16InSettings)return false;
            pad16South=false;pad16Click=false;      // used: the hidden map cursor must not take it as a click too
            return true;
        }

        public bool Field(string label,Rect rect){
            bool pressed=Press(label,rect);      // notes the box, too
            if(pad16Keyboard||!pressed&&!(pad16Page==1&&pad16Click&&rect.Contains(pad16Cursor)))return false;      // the cursor exists on the map only
            pad16Keyboard=true;pad16FieldName=label??"";
            pad16KeyRow=0;pad16KeyCol=0;
            pad16FieldKind=label!=null&&(label.IndexOf("NAME",System.StringComparison.OrdinalIgnoreCase)>=0||label.IndexOf("CODE",System.StringComparison.OrdinalIgnoreCase)>=0||label.IndexOf("ADDRESS",System.StringComparison.OrdinalIgnoreCase)>=0)?2:1;
            var game=Homecoming.Game;
            if(game!=null&&pad16FieldKind==1)game.Pad16Typing=true;
            if(game!=null&&pad16FieldKind==2){
                if(label.IndexOf("NAME",System.StringComparison.OrdinalIgnoreCase)>=0)game.Pad16OpenCoopField(1);
                else if(label.IndexOf("ADDRESS",System.StringComparison.OrdinalIgnoreCase)>=0)game.Pad16OpenCoopField(2);
                else game.Pad16OpenCoopField(3);
            }
            pad16Click=false;
            return true;
        }

        internal void Pad16Pad(Vector2 left,Vector2 right,bool south,bool east,bool west,float lt,float rt,bool menuPage,int page){
            pad16Left=left;pad16Right=right;pad16Lt=lt;pad16Rt=rt;
            pad16MenuPage=menuPage;pad16Page=page;
            pad16South=south;pad16East=east;      // a press lasts one frame, so it cannot fire something drawn later
            pad16Click=south;pad16RightClick=west;
            pad16Wheel=rt-lt;
        }

        // The pad has gone: the stick stops moving things, and the on-screen keyboard goes with it.
        internal void Pad16LetGo(){
            pad16Left=pad16Right=Vector2.zero;pad16Lt=pad16Rt=pad16Wheel=0;
            pad16South=pad16East=pad16Click=pad16RightClick=pad16ClickWas=pad16RightWas=false;
            pad16Dir=0;pad16HoldDir=pad16Repeat=0;pad16Keyboard=false;
        }

        public void Tick(Homecoming game,float dt){
            if(pad16Drawn!=Time.frameCount){
                if(pad16Count>0){
                    System.Array.Copy(pad16Label,pad16LastLabel,pad16Count);
                    System.Array.Copy(pad16Rect,pad16LastRect,pad16Count);
                }
                pad16LastCount=pad16Count;pad16Count=0;pad16Drawn=Time.frameCount;
            }
            if(pad16Page!=pad16LastPage){pad16LastPage=pad16Page;pad16HasHot=false;}
            if(pad16Keyboard){TickKeyboard(game,dt);return;}
            if(!pad16MenuPage){
                pad16HasHot=false;pad16South=pad16East=false;pad16Click=pad16RightClick=false;
                return;
            }
            if(pad16Page==1)TickCursor(game,dt);
            else if(pad16HasHot&&pad16LastCount>0&&Find(pad16HotRect)<0)Choose(Nearest(pad16HotRect.center));      // its button has gone
            TickFocus(dt);
            if(pad16East){
                pad16East=false;
                if(pad16Host.pad16Settings){pad16Host.pad16Settings=false;pad16Host.Pad16Save();}
                else if(Pad16.OverMenu){Shops15Host.Pad16CloseMenu();Homes16Host.Pad16CloseMenu();}
                else if(game!=null){
                    if(game.Pad16Typing)game.Pad16Typing=false;
                    else if(game.Pad16Page==1)game.Pad16Page=0;
                    else if(game.Pad16Page==3)game.Pad16Page=0;
                    else if(game.Pad16Page!=0)game.Pad16Page=game.Pad16Page==Valley.PagePlay||game.Pad16Page==31?3:0;
                }
            }
            if(pad16Right.y>.4f)pad16Wheel=-1;
            else if(pad16Right.y<-.4f)pad16Wheel=1;
        }

        void TickFocus(float dt){
            int dir=0;
            if(pad16Page!=1){      // on the map the stick drives the cursor; the D-pad steps the focus
                if(pad16Left.y>.55f)dir=1;
                if(pad16Left.x>.55f)dir=2;
                if(pad16Left.y<-.55f)dir=3;
                if(pad16Left.x<-.55f)dir=4;
            }
            var pad=Gamepad.current;
            if(pad16Host.pad16Virtual!=null&&pad16Host.pad16Virtual.added)pad=pad16Host.pad16Virtual;
            if(pad!=null){
                var d=pad.dpad.ReadValue();
                if(d.y>.5f)dir=1;else if(d.x>.5f)dir=2;else if(d.y<-.5f)dir=3;else if(d.x<-.5f)dir=4;
            }
            if(dir==0){pad16Dir=0;pad16HoldDir=0;return;}
            if(dir!=pad16Dir){Move(dir);pad16Dir=dir;pad16HoldDir=0;pad16Repeat=0;return;}
            pad16HoldDir+=dt;
            if(pad16HoldDir>=.35f){
                pad16Repeat+=dt;
                if(pad16Repeat>=.12f){Move(dir);pad16Repeat=0;}
            }
        }

        void Move(int dir){
            if(pad16LastCount==0)return;
            int hot=Find(pad16HotRect);
            if(!pad16HasHot||hot<0){Choose(0);return;}
            var from=pad16LastRect[hot].center;
            int best=-1;float bestScore=1e9f;
            for(int i=0;i<pad16LastCount;i++){
                if(i==hot)continue;
                var to=pad16LastRect[i].center;
                float dx=to.x-from.x,dy=to.y-from.y;
                bool ok=dir==1&&dy<-8||dir==2&&dx>8||dir==3&&dy>8||dir==4&&dx<-8;
                if(!ok)continue;
                float along=dir==1||dir==3?Mathf.Abs(dy):Mathf.Abs(dx);
                float side=dir==1||dir==3?Mathf.Abs(dx):Mathf.Abs(dy);
                float score=along+side*2.2f;
                if(score<bestScore){bestScore=score;best=i;}
            }
            if(best>=0)Choose(best);
        }
        int Nearest(Vector2 to){
            int best=0;
            for(int i=1;i<pad16LastCount;i++)if((pad16LastRect[i].center-to).sqrMagnitude<(pad16LastRect[best].center-to).sqrMagnitude)best=i;
            return best;
        }
        static bool Same(Rect a,Rect b)=>Mathf.Abs(a.x-b.x)<=1&&Mathf.Abs(a.y-b.y)<=1;
        int Find(Rect r){for(int i=0;i<pad16LastCount;i++)if(Same(pad16LastRect[i],r))return i;return -1;}
        void Choose(int i){pad16HasHot=true;pad16HotRect=pad16LastRect[i];pad16HotName=pad16LastLabel[i];}

        void TickCursor(Homecoming game,float dt){
            pad16Cursor+=pad16Left*dt*420f;
            pad16Cursor.x=Mathf.Clamp(pad16Cursor.x,8,1272);
            pad16Cursor.y=Mathf.Clamp(pad16Cursor.y,8,712);
            float snap=28;int near=-1;float best=snap*snap;
            for(int i=0;i<pad16LastCount;i++){
                float d=(pad16LastRect[i].center-pad16Cursor).sqrMagnitude;
                if(d<best){best=d;near=i;}
            }
            if(near>=0){
                pad16Cursor=Vector2.Lerp(pad16Cursor,pad16LastRect[near].center,1-Mathf.Exp(-dt*8));
                Choose(near);
            }else if(pad16Left.sqrMagnitude>.04f)pad16HasHot=false;
            if(game==null)return;
            if(pad16Cursor.x>400){
                if(pad16Left.sqrMagnitude>.2f&&(pad16Cursor.x<430||pad16Cursor.x>1240||pad16Cursor.y<40||pad16Cursor.y>680))
                    game.Pad16Pan(pad16Left*dt*180f/Mathf.Max(.02f,game.Pad16Zoom));
            }
        }

        public void Map(Homecoming game){
            if(game==null||!Pad16.UsingPad&&pad16Host.pad16Virtual==null)return;
            if(Mathf.Abs(pad16Wheel)>.05f)game.Pad16ZoomBy(pad16Wheel);
            if(pad16RightClick&&!pad16RightWas){
                var region=new Rect(383,0,897,720);
                if(region.Contains(pad16Cursor)){
                    var map=game.Pad16MapCenter+(pad16Cursor-region.center)/Mathf.Max(.001f,game.Pad16Zoom);
                    game.Pad16PinAt(map);
                }
            }
            pad16RightWas=pad16RightClick;pad16ClickWas=pad16Click;
        }

        void TickKeyboard(Homecoming game,float dt){
            int rows=(Pad16Keys.Length+9)/10;
            var pad=pad16Host.pad16Virtual!=null&&pad16Host.pad16Virtual.added?pad16Host.pad16Virtual:Gamepad.current;
            var d=pad!=null?pad.dpad.ReadValue():Vector2.zero;
            if(pad16Left.x>.55f||pad16Right.x>.55f||d.x>.5f){if(pad16HoldDir<=0)pad16KeyCol=(pad16KeyCol+1)%10;pad16HoldDir+=dt;}
            else if(pad16Left.x<-.55f||d.x<-.5f){if(pad16HoldDir<=0)pad16KeyCol=(pad16KeyCol+9)%10;pad16HoldDir+=dt;}
            else if(pad16Left.y>.55f||d.y>.5f){if(pad16HoldDir<=0)pad16KeyRow=(pad16KeyRow+rows-1)%rows;pad16HoldDir+=dt;}
            else if(pad16Left.y<-.55f||d.y<-.5f){if(pad16HoldDir<=0)pad16KeyRow=(pad16KeyRow+1)%rows;pad16HoldDir+=dt;}
            else pad16HoldDir=0;
            pad16KeyCol=Mathf.Min(pad16KeyCol,Pad16Keys.Length-1-pad16KeyRow*10);      // the last row is short
            if(pad16East){pad16East=false;Type(game,'\b');}
            if(pad16South){
                pad16South=false;pad16Click=false;      // the press belongs to the key, not to what lies under the cursor
                string k=Pad16Keys[pad16KeyRow*10+pad16KeyCol];
                if(k=="OK"){pad16Keyboard=false;if(game!=null&&pad16FieldKind==1)game.Pad16Listen('\n');}
                else if(k=="DEL")Type(game,'\b');
                else Type(game,k[0]);
            }
            if(pad16Host.PadTap(Key.Escape))pad16Keyboard=false;
        }

        void Type(Homecoming game,char c){
            if(game==null)return;
            if(pad16FieldKind==2)game.Pad16CoopType(c);
            else game.Pad16Listen(c);
        }

        public void Draw(float W,float H,Texture2D dot,GUIStyle style,Font bold=null){
            if(pad16HasHot&&pad16MenuPage&&!pad16Keyboard){
                var r=pad16HotRect;
                GUI.color=new Color(1,.745f,.234f,.95f);
                GUI.DrawTexture(new Rect(r.x-3,r.y-3,r.width+6,3),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x-3,r.yMax,r.width+6,3),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x-3,r.y-3,3,r.height+6),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.xMax,r.y-3,3,r.height+6),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            if(pad16Page==1&&Pad16.UsingPad&&!pad16Keyboard){
                GUI.color=new Color(1,.745f,.234f,.95f);
                GUI.DrawTexture(new Rect(pad16Cursor.x-7,pad16Cursor.y-7,14,14),dot);
                GUI.color=Color.white;
            }
            if(!pad16Keyboard)return;
            float left=(W-640)*.5f,top=H-280;
            GUI.color=new Color(.045f,.092f,.136f,.96f);GUI.DrawTexture(new Rect(left,top,640,260),Texture2D.whiteTexture);GUI.color=Color.white;
            if(bold!=null)style.font=bold;
            style.alignment=TextAnchor.MiddleCenter;style.fontSize=14;style.normal.textColor=new Color(1,.956f,.838f);
            for(int i=0;i<Pad16Keys.Length;i++){
                int row=i/10,col=i%10;
                var r=new Rect(left+16+col*62,top+16+row*48,56,40);
                bool hot=row==pad16KeyRow&&col==pad16KeyCol;
                GUI.color=hot?new Color(1,.745f,.234f):new Color(.16f,.232f,.26f);
                GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
                style.normal.textColor=hot?new Color(.045f,.092f,.136f):new Color(1,.956f,.838f);
                GUI.Label(r,Pad16Keys[i],style);
            }
        }

        internal bool Pad16SouthPulse{get{bool v=pad16South;return v;}}
        internal void Pad16ClearSouth(){pad16South=false;}
        internal Vector2 Pad16Cursor{get=>pad16Cursor;set=>pad16Cursor=value;}
        internal bool Pad16Click=>pad16Click;
        internal bool Pad16HotStands=>!pad16HasHot||Find(pad16HotRect)>=0;
        internal string Pad16HotLabel=>pad16HasHot?pad16HotName:"";
    }

    public sealed partial class Homecoming
    {
        internal void Pad16Pan(Vector2 delta){mapCenter-=delta;mapCenter.x=Mathf.Clamp(mapCenter.x,-10600,21200);mapCenter.y=Mathf.Clamp(mapCenter.y,-9200,13600);}
        internal void Pad16ZoomBy(float wheel){
            float old=zoom;
            zoom=Mathf.Clamp(zoom*Mathf.Pow(1.11f,-wheel),.019f,1.25f);
        }
    }
}
