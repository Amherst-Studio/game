using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Amherst
{
    public sealed partial class Pad16Host
    {
        bool pad16ProbeStarted;
        GamepadState pad16ProbeState;

        void LateUpdate(){
            if(!pad16Probe||pad16ProbeStarted)return;
            if(Homecoming.Game==null||!Homecoming.Game.Pad16Ready)return;
            pad16ProbeStarted=true;
            StartCoroutine(Pad16ProbeRun());
        }

        IEnumerator Pad16ProbeRun(){
            pad16Virtual=InputSystem.AddDevice<Gamepad>();
            pad16UsingPad=true;
            yield return Pad16Wait(20);
            var game=Homecoming.Game;
            if(game==null){Pad16Line(false,"game",0,0);Application.Quit();yield break;}
            if(!game.Pad16Walking){
                yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,40);
                yield return Pad16Tap(north:true);
                yield return Pad16Wait(24);
            }

            // Walk 10 m in the pushed direction after the camera turns 90 degrees.
            game.Pad16Face(game.Pad16Heading+Mathf.PI*.5f);
            yield return Pad16Wait(4);
            Vector2 start=game.Pad16Player;
            Vector3 cam=Valley.CamForward;cam.y=0;if(cam.sqrMagnitude<.01f)cam=Vector3.forward;
            Vector2 want=new Vector2(cam.x,-cam.z).normalized;
            yield return Pad16HoldStick(new Vector2(0,1),Vector2.zero,0,0,90);
            Vector2 delta=game.Pad16Player-start;
            float along=Vector2.Dot(delta,want);
            float dist=delta.magnitude;
            Pad16Line(along>8f&&dist>9f,"walk 10 m",along,dist);

            // Run: hold A and full stick, pace should beat a walk.
            start=game.Pad16Player;
            yield return Pad16HoldStick(new Vector2(0,1),Vector2.zero,0,0,40,south:true);
            float ran=(game.Pad16Player-start).magnitude;
            Pad16Line(ran>4.5f,"run",ran,Valley.Speed);

            // Get in.
            yield return Pad16Tap(south:false,north:true);
            yield return Pad16Wait(20);
            Pad16Line(!game.Pad16Walking,"get in",game.Pad16Walking?1:0,game.Pad16Speed);

            // Half trigger then full trigger: speeds must differ.
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,.0f,.5f,70);
            float half=Mathf.Abs(game.Pad16Speed);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,0,25);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,1,70);
            float full=Mathf.Abs(game.Pad16Speed);
            Pad16Line(full>half+.4f,"drive half and full",half,full);

            // Steer half and full.
            float head0=game.Pad16Heading;
            yield return Pad16HoldStick(new Vector2(.5f,0),Vector2.zero,0,.4f,35);
            float halfTurn=Mathf.Abs(Mathf.DeltaAngle(head0*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg));
            head0=game.Pad16Heading;
            yield return Pad16HoldStick(new Vector2(1,0),Vector2.zero,0,.4f,35);
            float fullTurn=Mathf.Abs(Mathf.DeltaAngle(head0*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg));
            Pad16Line(fullTurn>halfTurn+.4f,"steer half and full",halfTurn,fullTurn);

            // Brake.
            float before=Mathf.Abs(game.Pad16Speed);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,40);
            float after=Mathf.Abs(game.Pad16Speed);
            Pad16Line(after<before-.3f||after<.4f,"brake",before,after);

            // Change view.
            bool hood=game.Pad16Hood;
            yield return Pad16Tap(east:true);
            yield return Pad16Wait(8);
            Pad16Line(game.Pad16Hood!=hood,"change view",hood?1:0,game.Pad16Hood?1:0);

            // Get out.
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,30);
            yield return Pad16Tap(north:true);
            yield return Pad16Wait(20);
            Pad16Line(game.Pad16Walking,"get out",game.Pad16Walking?1:0,game.Pad16Speed);

            // Phone, one app, close.
            yield return Pad16Dpad(0,1);
            yield return Pad16Wait(12);
            bool up=game.Pad16PhoneUp;
            yield return Pad16Tap(south:true);
            yield return Pad16Wait(10);
            int depth=game.Pad16PhoneDepth;
            yield return Pad16Tap(east:true);
            yield return Pad16Wait(6);
            yield return Pad16Dpad(0,1);
            yield return Pad16Wait(10);
            Pad16Line(up&&depth>0&&!game.Pad16PhoneUp,"phone app",up?1:0,depth);

            // Map, cursor, pin.
            yield return Pad16View();
            yield return Pad16Wait(12);
            Pad16Line(game.Pad16Page==1,"open map",game.Pad16Page,1);
            Vector2 cursor0=pad16Focus.Pad16Cursor;
            yield return Pad16HoldStick(new Vector2(.8f,0),Vector2.zero,0,0,20);
            float moved=(pad16Focus.Pad16Cursor-cursor0).magnitude;
            Pad16Line(moved>8f,"move cursor",moved,pad16Focus.Pad16Cursor.x);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,0,2,west:true);
            yield return Pad16Wait(6);
            Pad16Line(game.Pad16Pinned,"set pin",game.Pad16Page,moved);

            // Pause, focus through buttons, back.
            yield return Pad16Menu();
            yield return Pad16Wait(10);
            Pad16Line(game.Pad16Page==3,"pause menu",game.Pad16Page,3);
            int seen=0;string first=pad16Focus.Pad16HotLabel;
            for(int i=0;i<12;i++){
                yield return Pad16Dpad(1,0);
                yield return Pad16Wait(3);
                if(pad16Focus.Pad16HotLabel!=first)seen++;
            }
            yield return Pad16Tap(east:true);
            yield return Pad16Wait(8);
            Pad16Line(seen>=2&&game.Pad16Page==0,"pause focus and back",seen,game.Pad16Page);

            // Search: three letters.
            yield return Pad16View();
            yield return Pad16Wait(10);
            game.Pad16Typing=true;
            pad16Focus.Field("Find a place",new Rect(23,72,338,37));
            pad16Focus.Pad16ClearSouth();
            game.Pad16Listen('p');game.Pad16Listen('i');game.Pad16Listen('n');
            yield return Pad16Wait(4);
            int q=game.Pad16Query!=null?game.Pad16Query.Length:0;
            Pad16Line(q>=3,"type three letters",q,3);

            // Two wheel entries.
            game.Pad16Page=0;game.Pad16Typing=false;
            yield return Pad16Wait(6);
            yield return Pad16WheelPick(new Vector2(0,1));
            yield return Pad16Wait(6);
            yield return Pad16WheelPick(new Vector2(1,0));
            yield return Pad16Wait(6);
            Pad16Line(pad16WheelUsed>=2,"two wheel entries",pad16WheelUsed,pad16WheelPick);

            // Disconnect pauses.
            if(pad16Virtual!=null){InputSystem.RemoveDevice(pad16Virtual);pad16Virtual=null;}
            yield return Pad16Wait(20);
            Pad16Line(game.Pad16Page==3||pad16Lost,"pause on disconnect",game.Pad16Page,pad16Lost?1:0);

            Application.Quit();
        }

        static void Pad16Line(bool pass,string what,float a,float b){
            if(pass)Debug.Log("PROBE PASS "+what);
            else Debug.Log("PROBE FAIL "+what+" "+a.ToString("0.###")+" "+b.ToString("0.###"));
        }

        IEnumerator Pad16Wait(int frames){
            for(int i=0;i<frames;i++)yield return null;
        }

        IEnumerator Pad16HoldStick(Vector2 left,Vector2 right,float lt,float rt,int frames,bool south=false,bool west=false){
            for(int i=0;i<frames;i++){
                Pad16Queue(left,right,lt,rt,south,false,west,false,false,false,0,0);
                yield return null;
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
        }

        IEnumerator Pad16Tap(bool south=false,bool east=false,bool west=false,bool north=false){
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,south,east,west,north,false,false,0,0);
            yield return null;
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
        }

        IEnumerator Pad16Dpad(float x,float y){
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,x,y);
            yield return null;
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
        }

        IEnumerator Pad16View(){
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,true,0,0);
            yield return null;
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
        }

        IEnumerator Pad16Menu(){
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,true,false,0,0);
            yield return null;
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
        }

        IEnumerator Pad16WheelPick(Vector2 right){
            for(int i=0;i<8;i++){
                Pad16Queue(Vector2.zero,right,0,0,false,false,false,false,false,false,0,0,lb:true);
                yield return null;
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
        }

        void Pad16Queue(Vector2 left,Vector2 right,float lt,float rt,bool south,bool east,bool west,bool north,bool menu,bool view,float dx,float dy,bool lb=false){
            if(pad16Virtual==null)return;
            var state=new GamepadState{leftStick=left,rightStick=right,leftTrigger=lt,rightTrigger=rt};
            if(south)state=state.WithButton(GamepadButton.South);
            if(east)state=state.WithButton(GamepadButton.East);
            if(west)state=state.WithButton(GamepadButton.West);
            if(north)state=state.WithButton(GamepadButton.North);
            if(menu)state=state.WithButton(GamepadButton.Start);
            if(view)state=state.WithButton(GamepadButton.Select);
            if(lb)state=state.WithButton(GamepadButton.LeftShoulder);
            if(dx<-.5f)state=state.WithButton(GamepadButton.DpadLeft);
            if(dx>.5f)state=state.WithButton(GamepadButton.DpadRight);
            if(dy>.5f)state=state.WithButton(GamepadButton.DpadUp);
            if(dy<-.5f)state=state.WithButton(GamepadButton.DpadDown);
            InputSystem.QueueStateEvent(pad16Virtual,state);
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Pad16Ready=>ready;
        internal void Pad16Face(float h){heading=bodyAngle=h;}
    }
}
