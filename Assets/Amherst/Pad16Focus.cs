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
        int pad16Count,pad16Hot=-1,pad16Drawn;
        float pad16Repeat,pad16HoldDir;
        int pad16Dir;
        bool pad16South,pad16East,pad16West,pad16Menu;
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
            if(Event.current.type!=EventType.Repaint)return;
            pad16Label[pad16Count]=label??"";
            pad16Rect[pad16Count]=rect;
            pad16Count++;
        }

        public bool Press(string label,Rect rect){
            Note(label,rect);
            if(!pad16South||pad16Hot<0||pad16Keyboard)return false;
            var r=pad16Rect[pad16Hot];
            if(Mathf.Abs(r.x-rect.x)>1||Mathf.Abs(r.y-rect.y)>1)return false;
            pad16South=false;
            return true;
        }

        public bool Field(string label,Rect rect){
            Note(label,rect);
            if(!Press(label,rect)&&!(pad16Click&&rect.Contains(pad16Cursor)))return false;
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

        internal void Pad16Pad(Vector2 left,Vector2 right,bool south,bool east,bool west,bool back,bool lb,bool rb,float lt,float rt,bool menuPage,int page){
            pad16Left=left;pad16Right=right;pad16Lt=lt;pad16Rt=rt;
            pad16MenuPage=menuPage;pad16Page=page;
            if(south)pad16South=true;
            if(east||back)pad16East=true;
            if(west)pad16West=true;
            pad16Click=south;pad16RightClick=west;
            pad16Wheel=rt-lt;
        }

        public void Tick(Homecoming game,float dt){
            if(pad16Drawn!=Time.frameCount){pad16Count=0;pad16Drawn=Time.frameCount;}
            if(pad16Keyboard){TickKeyboard(game,dt);return;}
            if(!pad16MenuPage){
                pad16Hot=-1;pad16South=pad16East=pad16West=false;pad16Click=pad16RightClick=false;
                return;
            }
            if(pad16Page==1)TickCursor(game,dt);
            TickFocus(dt);
            if(pad16East){
                pad16East=false;
                if(game!=null){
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
            if(pad16Left.y>.55f||Keyboard.current!=null&&false)dir=1;
            if(pad16Left.x>.55f)dir=2;
            if(pad16Left.y<-.55f)dir=3;
            if(pad16Left.x<-.55f)dir=4;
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
            if(pad16Count==0)return;
            if(pad16Hot<0||pad16Hot>=pad16Count){pad16Hot=0;return;}
            var from=pad16Rect[pad16Hot].center;
            int best=-1;float bestScore=1e9f;
            for(int i=0;i<pad16Count;i++){
                if(i==pad16Hot)continue;
                var to=pad16Rect[i].center;
                float dx=to.x-from.x,dy=to.y-from.y;
                bool ok=dir==1&&dy<-8||dir==2&&dx>8||dir==3&&dy>8||dir==4&&dx<-8;
                if(!ok)continue;
                float along=dir==1||dir==3?Mathf.Abs(dy):Mathf.Abs(dx);
                float side=dir==1||dir==3?Mathf.Abs(dx):Mathf.Abs(dy);
                float score=along+side*2.2f;
                if(score<bestScore){bestScore=score;best=i;}
            }
            if(best>=0)pad16Hot=best;
        }

        void TickCursor(Homecoming game,float dt){
            pad16Cursor+=pad16Left*dt*420f;
            pad16Cursor.x=Mathf.Clamp(pad16Cursor.x,8,1272);
            pad16Cursor.y=Mathf.Clamp(pad16Cursor.y,8,712);
            float snap=28;int near=-1;float best=snap*snap;
            for(int i=0;i<pad16Count;i++){
                float d=(pad16Rect[i].center-pad16Cursor).sqrMagnitude;
                if(d<best){best=d;near=i;}
            }
            if(near>=0){
                pad16Cursor=Vector2.Lerp(pad16Cursor,pad16Rect[near].center,1-Mathf.Exp(-dt*8));
                pad16Hot=near;
            }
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
            if(pad16Left.x>.55f||pad16Right.x>.55f){if(pad16HoldDir<=0)pad16KeyCol=(pad16KeyCol+1)%10;pad16HoldDir+=dt;}
            else if(pad16Left.x<-.55f){if(pad16HoldDir<=0)pad16KeyCol=(pad16KeyCol+9)%10;pad16HoldDir+=dt;}
            else if(pad16Left.y>.55f){if(pad16HoldDir<=0)pad16KeyRow=(pad16KeyRow+3)%4;pad16HoldDir+=dt;}
            else if(pad16Left.y<-.55f){if(pad16HoldDir<=0)pad16KeyRow=(pad16KeyRow+1)%4;pad16HoldDir+=dt;}
            else pad16HoldDir=0;
            if(pad16East){pad16East=false;Type(game,'\b');}
            if(pad16South){
                pad16South=false;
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

        public void Draw(float W,float H,Texture2D dot,GUIStyle style){
            if(pad16Hot>=0&&pad16Hot<pad16Count&&pad16MenuPage&&!pad16Keyboard){
                var r=pad16Rect[pad16Hot];
                GUI.color=new Color(1,.745f,.234f,.95f);
                GUI.DrawTexture(new Rect(r.x-3,r.y-3,r.width+6,3),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x-3,r.yMax,r.width+6,3),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x-3,r.y-3,3,r.height+6),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.xMax,r.y-3,3,r.height+6),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            if(pad16Page==1&&Pad16.UsingPad){
                GUI.color=new Color(1,.745f,.234f,.95f);
                GUI.DrawTexture(new Rect(pad16Cursor.x-7,pad16Cursor.y-7,14,14),dot);
                GUI.color=Color.white;
            }
            if(!pad16Keyboard)return;
            float left=(W-640)*.5f,top=H-250;
            GUI.color=new Color(.045f,.092f,.136f,.96f);GUI.DrawTexture(new Rect(left,top,640,230),Texture2D.whiteTexture);GUI.color=Color.white;
            style.fontSize=14;style.normal.textColor=new Color(1,.956f,.838f);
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
        internal int Pad16Hot=>pad16Hot;
        internal int Pad16Count=>pad16Count;
        internal string Pad16HotLabel=>pad16Hot>=0&&pad16Hot<pad16Count?pad16Label[pad16Hot]:"";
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
