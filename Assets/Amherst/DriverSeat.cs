using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    // Carfeel: the living chase camera, look back, the driver's seat view and the gear readout.
    public sealed partial class Homecoming {
        bool nearDeckDoor;
        bool EastRearEyes(Vector2 p){
            if(p.x<704||p.x>717||p.y< -1014||p.y> -1005)return nearDeckDoor=false;
            var q=Neighborhood.EastLot(p);
            return nearDeckDoor=q.x> -6.67f&&q.x< -1.81f&&q.y< -5.35f&&q.y>(nearDeckDoor?-9.02f:-6.71f);
        }
        static void EastRearAim(Vector2 p,float feet,float range,float pitch,ref Vector3 eye,ref Vector3 aim){
            if(p.x<704||p.x>717||p.y< -1014||p.y> -1005)return;
            var q=Neighborhood.EastLot(p);
            float w=Mathf.SmoothStep(0,1,(q.y+11.21f)/1.1f)*Mathf.SmoothStep(0,1,(-q.y-5.35f)/.91f)*
                Mathf.SmoothStep(0,1,q.x+7.64f)*Mathf.SmoothStep(0,1,-.82f-q.x);
            if(w==0)return;
            float h=Mathf.Max(eye.y,feet+1.97f+pitch);
            eye.y=Mathf.Lerp(eye.y,h,w);
            float center=feet+1.01f;
            aim.y=Mathf.Lerp(aim.y,center+2.34f*(center-h)/Mathf.Max(1.22f,range),w);
        }

        bool cockpit,lookingBack,hoodBefore;
        float surge,surgeRate,lag,lagRate,camLean,seatFov,seatTurn,camHeading;
        bool camFresh=true,seatFresh=true;
        Vector3 headSeat,headScale;
        Transform hiddenHead;
        static readonly string[] gearNames={"R","N","1","2","3","4","5","6","7"};

        void ResetSeat(){
            surge=surgeRate=lag=lagRate=camLean=seatTurn=0;
            camFresh=seatFresh=true;hoodBefore=hood;lookingBack=false;
        }
        // C goes chase, bonnet, driver's seat. The game's own key handling has already flipped
        // 'hood' this frame; only the third step is added here.
        void ViewKeys(){
            if(!walking&&Tap(Key.C)){
                if(cockpit){cockpit=false;hood=false;CutCamera();}
                else if(hoodBefore&&!hood){cockpit=true;seatFresh=true;CutCamera();}
            }
            hoodBefore=hood;
        }
        void CutCamera(){CutHistory();}
        bool SeatView=>cockpit&&!walking&&!hood&&!inspecting;
        void ShowHead(){
            if(hiddenHead){hiddenHead.localScale=headScale;hiddenHead=null;}
        }
        void SeatLate(){
            if(!SeatView)ShowHead();
            else Valley.FirstPerson=true;
        }
        static Vector3 Turned(Vector3 v,float radians){
            float c=Mathf.Cos(radians),s=Mathf.Sin(radians);
            return new Vector3(v.x*c+v.z*s,v.y,v.z*c-v.x*s);
        }
        partial void CarFeelCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled){
            if(!feelReady||walking||view>1||!car||activePerson==null)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            bool back=Held(Key.Q);
            if(back!=lookingBack){lookingBack=back;CutCamera();}
            float v=Mathf.Abs(speed);
            float turning=0;
            if(camFresh){camHeading=heading;camFresh=false;}
            else if(dt>0)turning=Mathf.Clamp(Angle(camHeading,heading)/dt,-1.6f,1.6f);
            camHeading=heading;
            for(float left=dt;left>0;left-=.01f){
                float s=Mathf.Min(.01f,left);
                surgeRate+=(30*(Mathf.Clamp(swayAccel*.05f,-.24f,.24f)-surge)-9.5f*surgeRate)*s;
                surge+=surgeRate*s;
                lagRate+=(42*(Mathf.Clamp(turning*.11f,-.1f,.1f)-lag)-11*lagRate)*s;
                lag+=lagRate*s;
            }
            float ease=1-Mathf.Exp(-dt*5);
            camLean=Mathf.Lerp(camLean,Mathf.Clamp(swaySide,-8,8),ease);
            // The closed GT has no view aft from the seat: it looks back from behind its canopy.
            bool rearCamera=lookingBack&&cockpit&&!touring;
            if(view==0&&cockpit&&!rearCamera){
                SeatCamera(dt,v,turning,ref eye,ref aim,ref fov);
                handled=true;
            }else if(lookingBack){
                LookBehind(rearCamera?1:view,ref eye,ref aim);
                handled=true;
            }else if(view==0){
                Vector3 pivot=car.position,forward=car.forward;forward.y=0;forward.Normalize();
                Vector3 side=new Vector3(forward.z,0,-forward.x);
                Vector3 moved=pivot+Turned(eye-pivot,-lag)-forward*surge-side*(camLean*.018f);
                Vector3 target=pivot+Turned(aim-pivot,-lag*.4f);
                // A small road shiver above about 55 mph.
                float rush=Mathf.SmoothStep(0,1,(v-24)/17);
                if(rush>0){
                    float t=Valley.Time;
                    moved+=side*((Mathf.PerlinNoise(t*13,.37f)-.5f)*.022f*rush)
                        +Vector3.up*((Mathf.PerlinNoise(.81f,t*17)-.5f)*.026f*rush);
                }
                if(!town.InBuilding(new Vector2(moved.x,-moved.z))){eye=moved;aim=target;}
                fov+=4.5f*Mathf.SmoothStep(0,1,(v-9)/32)+Mathf.Clamp(swayAccel,0,8)*.16f-(Drive10On?Mathf.Clamp(-swayAccel,0,11)*.22f:0);
                handled=true;
            }
            feelTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
        }
        void LookBehind(int view,ref Vector3 eye,ref Vector3 aim){
            Vector3 pivot=car.position,forward=car.forward;forward.y=0;forward.Normalize();
            if(view==1){
                eye=car.TransformPoint(new Vector3(0,1.36f,-1.55f));
                aim=eye-forward*20+Vector3.down*1.2f;
                return;
            }
            Vector3 from=Turned(eye-pivot,Mathf.PI),at=Turned(aim-pivot,Mathf.PI);
            // Stay this side of any wall that is in front of the car.
            float reach=1;
            while(reach>.45f&&town.InBuilding(new Vector2(pivot.x+from.x*reach,-(pivot.z+from.z*reach))))reach-=.1f;
            eye=pivot+new Vector3(from.x*reach,from.y,from.z*reach);
            eye.y=Mathf.Max(eye.y,data.Height(new Vector2(eye.x,-eye.z))+1.53f);
            aim=pivot+at;
        }
        void SeatCamera(float dt,float v,float turning,ref Vector3 eye,ref Vector3 aim,ref float fov){
            var head=activePerson.head;
            if(hiddenHead!=head){ShowHead();hiddenHead=head;headScale=head.localScale;}
            Vector3 local=car.InverseTransformPoint(head.position);
            if(seatFresh){headSeat=local;seatTurn=0;seatFresh=false;}
            else headSeat=Vector3.Lerp(headSeat,local,1-Mathf.Exp(-dt*3));
            head.localScale=headScale*.001f;
            // Eyes sit a little above and ahead of the head joint, under the roof lining.
            // The GT's cowl is high and its canopy long, so its driver is seated taller.
            Vector3 eyes=headSeat+(touring||Taken18?new Vector3(0,.085f,.075f):new Vector3(0,.19f,-.01f));
            if(Taken18)eyes.y+=seatDrop18;      // the view stays as high as it was
            eyes.y=Mathf.Min(eyes.y,Taken18?Eye18:touring?1.085f:1.065f);
            seatTurn=Mathf.Lerp(seatTurn,Mathf.Clamp(turning*.24f,-.16f,.16f),1-Mathf.Exp(-dt*4));
            eyes.x+=Mathf.Clamp(camLean*.004f,-.03f,.03f);
            float yawLook=gaze+seatTurn;
            // Looking back, the driver rises and leans inboard to see past the headrest.
            if(lookingBack){yawLook=Mathf.PI;eyes.x=touring?.02f:.22f;eyes.y+=touring?.12f:.07f;eyes.z-=.12f;}
            var lean=SwayRotation;
            eye=car.TransformPoint(Swayed(eyes,lean));
            float down=Mathf.Clamp((lookingBack?8f:touring?5.5f:9f)-pitch*9,-24,30)*Mathf.Deg2Rad;
            var ahead=new Vector3(Mathf.Sin(yawLook)*Mathf.Cos(down),-Mathf.Sin(down),Mathf.Cos(yawLook)*Mathf.Cos(down));
            // Follow the body a little; the camera itself never rolls, so the horizon stays level.
            aim=eye+(car.rotation*Quaternion.Slerp(Quaternion.identity,lean,.6f))*ahead*12;
            fov=(touring?62:66)-(View17?5:0)+Mathf.Min(v,42)*.14f;
        }
        partial void CarFeelHud(){
            if(!feelReady||walking)return;
            var set=Gears;
            string label=gearNames[Mathf.Clamp(gear+1,0,gearNames.Length-1)];
            float x=W-144,y=H-126;
            Right(label,W-192,y-18,34,36,30,Ink,bold);Right(label,W-194,y-20,34,36,30,Milk,bold);
            const int cells=23;
            float lit=Mathf.Clamp01(rpm/set.redline)*cells;
            for(int i=0;i<cells;i++){
                bool red=i>=cells-3;
                Color c=i<lit?(red?new Color(.93f,.27f,.19f):Gold):red?new Color(.36f,.09f,.08f,.95f):Ink;
                float h=4+i*.3f;
                Fill(x+i*5,y+9-h,3.6f,h,c);
            }
            Text("RPM",x,y-19,40,13,10,Milk,bold);
            if(cockpit)Right("DRIVER'S SEAT",x+15,y-19,100,13,10,Muted,bold);
        }
    }
}
