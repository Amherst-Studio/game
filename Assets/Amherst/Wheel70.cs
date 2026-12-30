using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool wheelOpen70;
        bool wheelPending70;
        float wheelAt70,wheelScale70;
        int wheelPick70,wheelLast70;
        Vector2 wheelMouse70;
        readonly int[] wheelRows70=new int[8];
        static readonly string[] wheelNames70={"FISTS","MELEE","KNIFE","HANDGUN","SHOTGUN","RIFLE","SMG","SPECIAL"};
        internal bool ActionHeld70=>Actions.Held(Pad16Walking&&!Pad16Riding&&!Pad16Aboard?Cmd.Tune:Cmd.Wheel);
        static int WheelSlot70(int row)=>row switch {0=>0,1=>2,<7=>1,7 or 8=>3,9=>4,10 or Arms29.Carbine81=>5,11=>6,_=>7};

        static readonly string[] wheelMore70={"","+1","+2","+3","+4","+5","+6","+7","+8","+9"};
        // How many others share this place in the wheel.
        int WheelMore70(int slot,int shown){
            int n=0;
            if(slot>0&&shown>0)for(int row=1;row<Arms29.Count;row++)if(row!=shown&&WheelSlot70(row)==slot&&Arms29Holdable(row))n++;
            return Mathf.Min(n,wheelMore70.Length-1);
        }
        int WheelNext70(int slot,int from,int step){
            for(int n=1;n<=Arms29.Count;n++){
                int row=(from+n*step+Arms29.Count)%Arms29.Count;
                if(WheelSlot70(row)==slot&&Arms29Holdable(row))return row;
            }
            return 0;
        }

        internal void WheelClose70(){
            wheelPending70=wheelOpen70=false;
            if(wheelScale70>0&&Time.timeScale==.25f)Time.timeScale=wheelScale70;
            wheelScale70=0;
        }

        int WheelTap70(){
            if(wheelLast70!=arms29Held&&Arms29Holdable(wheelLast70))return wheelLast70;
            if(arms29Held!=0)return 0;
            if(Arms29Holdable(arms29Recent))return arms29Recent;
            for(int row=1;row<Arms29.Count;row++)if(Arms29Holdable(row))return row;
            return 0;
        }

        bool WheelInput70(){
            if(!WheelAllowed70||!Arms29CanHold){WheelClose70();return true;}
            if(!wheelPending70){
                if(!Knife20Pressed())return false;
                wheelPending70=true;
                wheelAt70=Time.unscaledTime+Arms29HoldFirst;
            }
            if(!Arms29Holding()){
                int row=wheelOpen70?wheelRows70[wheelPick70]:WheelTap70();
                bool take=!wheelOpen70||wheelPick70==0||Arms29Holdable(row);
                WheelClose70();
                if(take){Arms29Choose(row);Ui76("equip");}
                else Ui76("error");
                return true;
            }
            if(Time.unscaledTime<wheelAt70)return true;
            if(!wheelOpen70){
                wheelOpen70=true;Ui76("wheel");
                wheelMouse70=Vector2.zero;
                wheelPick70=WheelSlot70(arms29Held);
                for(int i=1;i<8;i++){
                    // A new find can share the slot of the weapon still in hand.
                    if(Arms29Holdable(wheelRows70[i])&&WheelSlot70(wheelRows70[i])==i)continue;
                    wheelRows70[i]=i==wheelPick70&&Arms29Holdable(arms29Held)?arms29Held:WheelNext70(i,0,1);
                }
            }
            if(!Coop16Runs&&Time.timeScale==1){wheelScale70=Time.timeScale;Time.timeScale=.25f;}
            if(Coop16Runs&&wheelScale70>0){if(Time.timeScale==.25f)Time.timeScale=wheelScale70;wheelScale70=0;}
            int previous76=wheelPick70,row76=wheelRows70[wheelPick70];
            Vector2 move=Mouse132Motion;
            Vector2 stick=Pad16.On?Pad16.Host.wheelStick70:Vector2.zero;
            if(stick.sqrMagnitude>.12f)wheelMouse70=stick.normalized;
            else if(move.sqrMagnitude>0)wheelMouse70=Vector2.ClampMagnitude(wheelMouse70+move/80,1);
            if(wheelMouse70.sqrMagnitude>.04f)
                wheelPick70=Mathf.RoundToInt(Mathf.Atan2(wheelMouse70.x,wheelMouse70.y)*4/Mathf.PI)&7;
            float scroll=Actions.Vector(Cmd.Scroll).y;
            int step=scroll>0||Actions.Tap(Cmd.LeftStep)?-1:scroll<0||Actions.Tap(Cmd.RightStep)?1:0;
            if(step!=0&&wheelPick70!=0)
                wheelRows70[wheelPick70]=WheelNext70(wheelPick70,wheelRows70[wheelPick70],step);
            if(previous76!=wheelPick70||row76!=wheelRows70[wheelPick70])Ui76("tick");
            return true;
        }

        RenderTexture wheelAtlas70;
        // One side view per mesh. Flatten depth so even long tools fit the pixel projection.
        void WheelAtlas70(){
            if(Valley.Headless)return;
            const int width=176,height=88;
            wheelAtlas70=new RenderTexture(width*(Arms29.Count-1),height,0){name="Weapon profiles",wrapMode=TextureWrapMode.Clamp};
            wheelAtlas70.Create();
            var ink=Valley.NewMaterial("UnlitTransparent");
            using var commands=new CommandBuffer{name="Weapon profiles"};
            try{
                commands.SetRenderTarget(wheelAtlas70);
                commands.ClearRenderTarget(false,true,Color.clear);
                var projection=Matrix4x4.Ortho(0,wheelAtlas70.width,0,height,-1,1);
                commands.SetViewProjectionMatrices(Matrix4x4.identity,projection);
                ink.SetColor("_BaseColor",Color.white);
                ink.SetTexture("_BaseMap",Texture2D.whiteTexture);
                for(int row=1;row<Arms29.Count;row++){
                    Wheels32Piece[] parts;
                    if(row==1||row==7)parts=new[]{new Wheels32Piece{mesh=row==1?knife20Mesh:guns27Mesh,local=Matrix4x4.identity}};
                    else if(row==Arms29.SpecialTown84)parts=ProfileTown84();
                    else parts=Wheels32Load(Arms29.Rows[row].art)?[0];
                    if(parts==null||parts.Length==0||!parts[0].mesh)continue;
                    var bounds=new Bounds(parts[0].local.MultiplyPoint3x4(parts[0].mesh.bounds.center),Vector3.zero);
                    foreach(var piece in parts){
                        var b=piece.mesh.bounds;
                        for(int k=0;k<8;k++)bounds.Encapsulate(piece.local.MultiplyPoint3x4(new Vector3(
                            (k&1)==0?b.min.x:b.max.x,(k&2)==0?b.min.y:b.max.y,(k&4)==0?b.min.z:b.max.z)));
                    }
                    float scale=Mathf.Min((width-10)/bounds.size.z,(height-8)/bounds.size.y);
                    var pose=Matrix4x4.TRS(new Vector3((row-.5f)*width,height*.5f,0),Quaternion.Euler(0,90,0),
                        new Vector3(.01f,scale,scale))*Matrix4x4.Translate(-bounds.center);
                    foreach(var part in parts)
                        for(int i=0;i<part.mesh.subMeshCount;i++)commands.DrawMesh(part.mesh,pose*part.local,ink,i,0);
                }
                Graphics.ExecuteCommandBuffer(commands);
            }finally{Destroy(ink);}
        }

        static readonly string[] wheelNumbers70=WheelNumbers70();
        static string[] WheelNumbers70(){
            int max=0;
            foreach(var row in Arms29.Rows)max=Mathf.Max(max,row.most);
            var numbers=new string[max+1];
            for(int i=0;i<=max;i++)numbers[i]=i.ToString();
            return numbers;
        }
        void WheelHud70(){
            var layer=Hud.Layer("pad");
            float x=Hud.W*.5f,y=Hud.H*.5f;
            var ring=layer.Element<WheelRing70>(x-280,y-280,560,560);
            int mask=1;
            for(int i=1;i<8;i++)if(wheelRows70[i]!=0)mask|=1<<i;
            ring.Set70(wheelPick70,mask);
            for(int i=0;i<8;i++){
                int row=wheelRows70[i];
                float a=i*Mathf.PI/4,cx=x+Mathf.Sin(a)*203,cy=y-Mathf.Cos(a)*203;
                bool chosen=i==wheelPick70;
                Color color=row==0&&i!=0?Muted:chosen?Ink:Milk;
                var icon=layer.Element<Image>(cx-46,cy-33,92,46);
                if(icon.image!=wheelAtlas70)icon.image=wheelAtlas70;
                if(row>0){
                    var uv=new Rect((row-1f)/(Arms29.Count-1),0,1f/(Arms29.Count-1),1);
                    if(icon.uv!=uv)icon.uv=uv;
                }
                if(icon.tintColor!=color)icon.tintColor=color;
                if(icon.style.opacity.keyword!=StyleKeyword.Undefined||icon.style.opacity.value!=(row==0?0:1))icon.style.opacity=row==0?0:1;
                bool gun=row>=Arms29.FirstGun;
                string caption=gun?"/":wheelNames70[i];
                layer.Word(caption,cx-60,cy+(row==0&&i!=0?-11:13),120,22,15,color,"heavy",TextAnchor.MiddleCenter);
                layer.Word(wheelMore70[WheelMore70(i,row)],cx+34,cy-42,34,20,14,chosen?Ink:Gold,"heavy");
                if(i>=3){
                    int mag=gun?arms29Mag[row]:0,spare=gun?arms29Rounds[row]-mag:0;
                    layer.Word(gun?wheelNumbers70[mag]:"",cx-52,cy+13,42,22,15,color,"heavy",TextAnchor.MiddleRight);
                    layer.Word(gun?wheelNumbers70[spare]:"",cx+10,cy+13,42,22,15,color,"heavy");
                }
            }
            int held=wheelRows70[wheelPick70];
            string title=held!=0?Arms29.Rows[held].hud:wheelPick70==0?"FISTS":"EMPTY";
            layer.Word(title,x-119,y-29,238,32,21,Gold,"heavy",TextAnchor.MiddleCenter);
            string hint=held!=0&&WheelNext70(wheelPick70,held,1)!=held?
                (Pad16.UsingPad?Pad16.Text("{LeftStep}   CHANGE   {RightStep}"):"SCROLL TO CHANGE"):Pad16.Text("RELEASE {Draw}");
            layer.Word(hint,x-104,y+7,208,24,13,Milk,"heavy",TextAnchor.MiddleCenter);
        }

        sealed class WheelRing70:VisualElement
        {
            int pick70=-1,mask70;
            public WheelRing70(){generateVisualContent+=Paint70;}
            internal void Set70(int pick,int mask){
                if(pick==pick70&&mask==mask70)return;
                pick70=pick;mask70=mask;MarkDirtyRepaint();
            }
            void Paint70(MeshGenerationContext context){
                var p=context.painter2D;
                var mid=new Vector2(280,280);
                p.fillColor=new Color(.018f,.03f,.044f,.92f);
                p.BeginPath();p.Arc(mid,127,0,360);p.ClosePath();p.Fill();
                for(int i=0;i<8;i++){
                    bool live=(mask70&(1<<i))!=0;
                    p.fillColor=i==pick70&&live?Gold:new Color(.025f,.055f,.082f,live?.9f:.54f);
                    float a=i*45-90;
                    p.BeginPath();p.Arc(mid,272,a-22,a+22);
                    p.Arc(mid,132,a+22,a-22,ArcDirection.CounterClockwise);
                    p.ClosePath();p.Fill();
                    if(i==pick70){
                        p.strokeColor=Gold;p.lineWidth=4;
                        p.BeginPath();p.Arc(mid,277,a-21,a+21);p.Stroke();
                    }
                }
                // Four knuckles and a folded thumb mark the empty hand.
                p.strokeColor=pick70==0?Ink:Milk;
                p.lineWidth=8;p.lineCap=LineCap.Round;
                p.BeginPath();
                for(int i=0;i<4;i++){
                    float x=263+i*11;
                    p.MoveTo(new Vector2(x,51+Mathf.Abs(i-1)*3));
                    p.LineTo(new Vector2(x,65+Mathf.Abs(i-1)*2));
                }
                p.MoveTo(new Vector2(301,63));p.LineTo(new Vector2(297,79));p.LineTo(new Vector2(269,79));
                p.Stroke();
            }
        }
    }
}
