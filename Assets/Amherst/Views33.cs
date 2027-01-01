using UnityEngine;

namespace Amherst {
    // The camera angles. C (or View on the pad) steps through them, in the car and on foot; both choices are kept.
    public sealed partial class Homecoming {
        const int ViewNormal=0,ViewClose=1,ViewFar=2,ViewLow=3,ViewBonnet=4,ViewSeat=5,ViewCinema=6;
        static readonly string[] driveViews={"Normal","Close","Far","Low","Bonnet","Driver's seat","Cinematic"};
        static readonly string[] footViews={"Normal","Close","Far","First person"};
        int chase33,stroll33;       // the outside view in the car (never bonnet or seat) and on foot (never first person)
        internal int View33=>walking?onFootView?3:stroll33:hood?ViewBonnet:cockpit?ViewSeat:chase33;

        // Against the normal view: distance, lift and composition.
        float ChaseRange33=>chase33==ViewClose?.72f:chase33==ViewFar?1.5f:chase33==ViewLow?.82f:1;
        float ChaseLift33(float normal)=>chase33==ViewClose?normal*.82f:chase33==ViewFar?normal*1.55f:chase33==ViewLow?.72f:normal;
        float ChaseAim33=>chase33==ViewLow?1.12f:.92f;
        float StrollRange33=>stroll33==1?.68f:stroll33==2?1.55f:1;
        float StrollLift33=>stroll33==1?1.72f:stroll33==2?2.3f:1.78f;
        float StrollAim33=>stroll33==1?1.02f:.61f;

        void NextView33(){
            if(walking){
                // On the motorcycle and inside a room there is one outside view.
                if(triumphState==TriumphState.Riding||lake27Riding||rooms19Room!=null){onFootView=!onFootView;return;}
                SetView33((View33+1)%footViews.Length);
            }else SetView33((View33+1)%driveViews.Length);
            Tell("Camera   "+(walking?footViews:driveViews)[View33],1.6f);
        }
        void SetView33(int view){
            if(walking){
                onFootView=view==3;
                if(!onFootView)stroll33=Mathf.Clamp(view,0,2);
                return;
            }
            bool cut=hood||cockpit||cinemaOn||view>=ViewBonnet;
            hood=view==ViewBonnet;cockpit=view==ViewSeat;
            if(cockpit)seatFresh=true;
            if(!hood&&!cockpit)chase33=view==ViewCinema?view:Mathf.Clamp(view,0,ViewLow);
            cinemaOn=false;
            if(cut)CutCamera();
        }

        // Cinematic: the camera stands beside the road ahead, follows the car with a long lens as it comes past, and
        // moves on to the next place. Where nothing is free (a bridge, a narrow lane) the normal view stays.
        bool cinemaOn;
        Vector3 cinemaAt;
        float cinemaAge,cinemaHidden,cinemaLook,cinemaRest;
        int cinemaTurn;
        bool Hidden33(Vector2 from,Vector2 to){
            var line=to-from;float length=line.magnitude;
            for(float d=0;d<length-2.5f;d+=1.5f)if(town.InBuilding(from+line*(d/length)))return true;
            return false;
        }
        bool Cinema33(float dt){
            var body=car.position+Vector3.up*.75f;
            var here=new Vector2(body.x,-body.z);
            cinemaAge+=dt;cinemaLook-=dt;cinemaRest-=dt;
            float gone=Vector3.Distance(cinemaAt,body),v=Mathf.Abs(speed);
            if(cinemaOn&&cinemaLook<=0){
                cinemaLook=.15f;
                cinemaHidden=Hidden33(new Vector2(cinemaAt.x,-cinemaAt.z),here)?cinemaHidden+.15f:0;
            }
            if(!cinemaOn||gone>58||gone<1.9f||cinemaHidden>.5f||cinemaAge>9&&v>3){
                if(cinemaRest>0)return false;
                bool was=cinemaOn;
                cinemaOn=FindCinema33(here,v);
                if(cinemaOn||was)CutCamera();
                if(!cinemaOn){cinemaRest=.6f;return false;}
            }
            SuspendCamera67();
            lens.transform.SetPositionAndRotation(cinemaAt,Quaternion.LookRotation(body-cinemaAt));
            lens.fieldOfView=Mathf.Clamp(2*Mathf.Atan(3.6f/Mathf.Max(1,Vector3.Distance(cinemaAt,body)))*Mathf.Rad2Deg,15,56);
            return true;
        }
        bool FindCinema33(Vector2 here,float v){
            if(Mathf.Abs(car.position.y-data.Height(here))>2.2f)return false;       // on a deck
            var ahead=WorldData.Direction(speed<-1?heading+Mathf.PI:heading);
            var across=new Vector2(-ahead.y,ahead.x);
            float reach=Mathf.Clamp(v*1.7f,7,36);
            cinemaTurn++;
            for(int k=0;k<12;k++){
                float side=((k+cinemaTurn)%2==0?1:-1)*(5.4f+k/2*.9f);
                var at=here+ahead*(reach*(1-.06f*k))+across*side;
                if(town.Blocked(at,.45f)||town.InBuilding(at)||Hidden33(at,here))continue;
                cinemaAt=data.World(at,cinemaTurn%3==0?3.4f:cinemaTurn%3==1?1.05f:1.75f);
                cinemaAge=cinemaHidden=0;cinemaLook=.15f;
                return true;
            }
            return false;
        }
    }
}
