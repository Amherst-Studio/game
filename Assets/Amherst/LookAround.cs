using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        bool inspecting;
        int previousView=-1;
        void CameraCut(bool eyes){
            // Reuse history through ordinary driving, orbit and continuous zoom.
            // Hard cuts must discard the previous body's temporal silhouette.
            int view=inspecting?4:walking?(eyes?2:1):hood?3:0;
            if(walking)view|=8;
            if(previousView>=0&&(previousView!=view||(inspecting&&Tap(Key.Z))))
                CutHistory();
            previousView=view;
        }
        float orbit,tilt,detail;
        int inspectPaint=-1;
        Color paintChip;

        // This is the normal game camera. Nothing gets teleported, spawned
        // or lit separately for inspection. Moving restores the chase view.
        void InspectControls(){
            if(rooms19Room!=null){inspecting=false;return;}      // no orbit in a room (Rooms19Walk.cs)
            bool moving=cruise||Mathf.Abs(speed)>.2f;
            if(Tap(Key.Tab)){
                if(moving)Tell("Stop to look around the car");
                else {
                    inspecting=!inspecting;
                    orbit=(walking?bodyAngle:heading)-(walking?.34f:touring?.86f:.56f);
                    tilt=walking?.054f:touring?.198f:.268f;
                    detail=0;
                }
            }
            if(!inspecting)return;
            if(moving||Held(Key.W)||Held(Key.S)||Held(Key.A)||Held(Key.D)||
               Held(Key.LeftArrow)||Held(Key.RightArrow)||Held(Key.UpArrow)||Held(Key.DownArrow)||
               Tap(Key.C)||Tap(Key.F)||Tap(Key.H)||Tap(Key.G)||Tap(Key.R)||Tap(Key.P))
                inspecting=false;
        }
        void OrbitInput(Mouse mouse,float dt){
            orbit+=((Held(Key.E)?1:0)-(Held(Key.Q)?1:0))*dt*1.62f;
            if(Tap(Key.Z))detail=detail<.5f?1:0;
            if(mouse==null){Pad16.Orbit(this,dt);return;}
            if(mouse.leftButton.isPressed||mouse.rightButton.isPressed){
                Vector2 d=mouse.delta.ReadValue();
                orbit-=d.x*.0042f;
                tilt=Mathf.Clamp(tilt-d.y*.0036f,-.12f,.98f);
            }
            detail=Mathf.Clamp01(detail+Mathf.Clamp(mouse.scroll.ReadValue().y,-10,10)*.018f);Pad16.Orbit(this,dt);
        }
        void InspectCamera(float dt){
            if(shotCamera||Time.inFixedTimeStep){
                SuspendCamera67();
                return;
            }
            if(!brain67)BuildCamera67();
            var v=walking?(inspectFoot67??=MakeView67("Inspect on foot",Rig67.InspectFoot)):
                (inspectCar67??=MakeView67("Inspect car",Rig67.InspectCar));
            var focus=walking?walker.position+Vector3.up*.872f:car.position+car.up*.63f;
            var head=TravelerBone("Bip01 Head").position;
            focus=Vector3.Lerp(focus,head+Vector3.up*(walking?-.086f:.009f),detail);
            // The orbit's zero angle is behind the focus. Ease past the touring car's A-pillar.
            float angle=orbit+Mathf.PI+(!walking&&touring?.60f*detail:0);
            SelectCamera67(v,focus,dt,angle);
            v.orbit.Radius=walking?Mathf.Lerp(3.21f,1.88f,detail):Mathf.Lerp(6.08f,3.55f,detail);
            v.orbit.VerticalAxis.Value=tilt*Mathf.Rad2Deg;
            v.camera.Lens.FieldOfView=walking?Mathf.Lerp(40,24,detail):Mathf.Lerp(38,22,detail);
            ApplyCamera67(dt);
        }
        void InspectPanel(){
            // Keep the hero silhouette free and the input hints in one line.
            var dark=new Color(.03f,.065f,.084f,.83f);
            float y=H-99;
            Fill(30,y,303,69,dark);Fill(30,y,4,69,Gold);
            Text(walking?"ON FOOT":"PARKED",49,y+8,122,20,13,Mint,bold);
            Right(StreetName(),136,y+8,180,20,14,Milk);
            Text(walking?Switch30Name(traveler):Radar15RideName(),48,y+24,224,37,26,Milk,bold);
            if(!walking){
                if(inspectPaint!=enamel){
                    inspectPaint=enamel;
                    ColorUtility.TryParseHtmlString("#"+finishes[enamel],out paintChip);
                }
                Fill(274,y+35,41,13,Muted);Fill(275,y+36,39,11,paintChip);
            }
            bool nearby=!walking||(player-parked).sqrMagnitude<=25;
            string hints=!nearby?Pad16Hints.Either("{Traveler} SWITCH","{Wheel} + {Look}: SWITCH"):
                walking?Pad16Hints.Either("{Traveler} SWITCH      {SwapCar} CAR      {Paint} PAINT      {EnterExit} ENTER","{Wheel} + {Look}: SWITCH, CAR, PAINT      {Board} ENTER"):
                Pad16Hints.Either("{Traveler} SWITCH      {SwapCar} CAR      {Paint} PAINT      {EnterExit} STEP OUT","{Wheel} + {Look}: SWITCH, CAR, PAINT      {Board} STEP OUT");
            Fill(W-488,y,458,69,dark);
            Right(Pad16.Text(hints),W-600,y+7,552,25,15,Milk,bold);
            Right(Pad16.Text(Pad16Hints.Either("{Primary} DRAG OR {LookBack} {Interact} ORBIT       {Scroll} OR {Zoom} ZOOM       {Inspect} BACK","{Look} ORBIT       {Brake} {Gas} ZOOM       {LeaveInspect} BACK")),W-600,y+34,552,25,14,Mint,bold);
            Text("© OpenStreetMap contributors  ·  ODbL",30,H-27,272,22,12,Milk);
        }
    }
}
