using System;
using System.Collections.Generic;
using UnityEngine;
using Debug=UnityEngine.Debug;
using Clock=System.Diagnostics.Stopwatch;
using K=Amherst.FrontKind22;
using Part=Amherst.FrontArt22.Part;

namespace Amherst {
    internal struct FrontFrame22 {
        internal int sites,waiting,ground,lights,tv,porches,flags,workshops,cars,laundry,rakes,hoses,
            signs,open,boards,tables,plumes,vents,instances;
        internal float motion;
        internal long ticks,bytes;
    }

    public sealed partial class Homecoming {
        // One visual shop worker. Rooms19 owns the standing animation and
        // wardrobe. This figure never takes a pedestrian slot or a network id.
        Rooms19Guest front32Worker;
        internal void Front32Garage(bool active,Vector3 at,Quaternion turn){
            if(!active){
                if(front32Worker!=null&&front32Worker.body&&front32Worker.body.activeSelf)
                    front32Worker.body.SetActive(false);
                return;
            }
            if(front32Worker==null||!front32Worker.body){
                if(!folk9On||folk9Library==null||folk9Bodies==0||walker==null)return;
                int who=Valley.HashInt(32023,folk9Bodies);
                var rig=new CastRig(folk9Prefabs[who],transform,1923);
                front32Worker=new Rooms19Guest{
                    spot=new Rooms19Spot{staff=true},body=rig.body.gameObject,rig=rig,
                    skeleton=new Folk9Body(folk9Library,folk9Female[who],rig.body,rig.named),
                    clips=folk9Library.sets[folk9Female[who]]
                };
                rig.person.Wear(Valley.HashInt(32034,People20Rig.Outfits));
            }
            var worker=front32Worker;
            if(!worker.body.activeSelf)worker.body.SetActive(true);
            worker.floor=at;
            worker.turn=turn;
            Rooms19PoseGuest(worker,Valley.Dt);
            var head=((CastRig)worker.rig).head;
            if(head)head.rotation=Quaternion.AngleAxis(19,turn*Vector3.right)*head.rotation;
        }

        internal void Front32Release(){
            if(front32Worker!=null&&front32Worker.body)Destroy(front32Worker.body);
            front32Worker=null;
        }

        internal bool FrontPasser22(Vector2 p,float radius=9.5f){
            if((player-p).sqrMagnitude<radius*radius)return true;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++)
                if(Coop16Player(i,out var guest,out _)&&(guest-p).sqrMagnitude<radius*radius)return true;
            float near=Mathf.Min(8,radius);
            foreach(int i in NearPeople22(p,near))
                if((folks[i].map-p).sqrMagnitude<near*near)return true;
            return false;
        }
    }

    public sealed partial class Neighborhood {
        FrontArt22 frontArt22;
        internal FrontFrame22 frontFrame22;
        static readonly bool frontTiming22=Valley.Probe("-front22Probe");
        bool frontFault22;
        int frontLampCount22;
        FrontSite22[] frontLamps22;
        Quaternion frontView22;
        Vector3 frontEye22;
        Vector3 frontWind22;
        float frontCold22;
        Vector3 frontShare22;
        Plane[] frontLast22;
        bool frontCut22;

        float front32Distance;
        Vector3 front32At;
        Quaternion front32Turn;
        void FrontRelease22(){
            if(host)host.Front32Release();
            frontArt22?.Release();frontArt22=null;
            frontLampCount22=0;frontLamps22=null;frontHits22=null;frontLast22=null;
        }
        void FrontError22(Exception e){
            frontFault22=true;FrontSite22.Fail(e);Homecoming.FeatureFault22("front22",e);FrontRelease22();
        }
        void FrontDraw22(Camera cam){
            if(frontFault22||host==null||Valley.Headless)return;
            if(!FrontSite22.Reading){
                if(FrontSite22.failure!=null)FrontError22(FrontSite22.failure);
                return;
            }
            frontFrame22=default;frontLampCount22=0;
            long start=frontTiming22?Clock.GetTimestamp():0,bytes=frontTiming22?GC.GetAllocatedBytesForCurrentThread():0;
            try{
                var view=cam.transform;
                frontCut22=frontLast22==null||(view.position-frontEye22).sqrMagnitude>60*60;
                if(frontArt22==null){
                    frontArt22=new FrontArt22();frontArt22.Build(host.kerbside);
                    frontHits22=new List<KerbsideProps.Hit>(64);
                    frontLast22=new Plane[6];frontLamps22=new FrontSite22[32];
                    Debug.Log("AMHERST front22 ready: streamed facades and yards");
                }
                frontEye22=view.position;frontView22=view.rotation;
                frontShare22=HomeHours.At(Valley.Hour);
                // October chill follows dawn, dusk, cloud and wet weather.
                float hour=Valley.Hour;
                frontCold22=(FrontPeriod22(hour,4.6f,6,8.6f,10)+FrontPeriod22(hour,16.3f,18.1f,21.8f,23.8f))*
                    Mathf.Clamp01(.64f+.28f*Valley.Wet+(Valley.Weather==0?0:.17f));
                var wind=Valley.Wind;wind.y=0;
                frontWind22=Vector3.ClampMagnitude(wind,8);
                front32Distance=30*30;
                frontArt22.Begin();
                var home=WorldData.Cell(FrontMap22(frontEye22));
                bool worked=false;
                // Nearest page first. Fabric measures from the cell edge. The
                // second ring covers wide buildings crossing a page boundary.
                for(int ring=0;ring<=2;ring++)for(int j=-ring;j<=ring;j++)for(int i=-ring;i<=ring;i++){
                    if(Mathf.Max(Mathf.Abs(i),Mathf.Abs(j))!=ring)continue;
                    var key=home+new Vector2Int(i,j);
                    int index=((key.x%5+5)%5+5*((key.y%5+5)%5))*2;
                    active.TryGetValue(key,out var block);
                    var shops=block?.front22;
                    var houses=block!=null&&fabricLive.TryGetValue(key,out var live)&&live.nearShown&&
                        live.bounds.SqrDistance(frontEye22)<=138*138?live.front22:null;
                    frontArt22.Track(index,shops);
                    frontArt22.Track(index+1,houses);
                    if(shops!=null)FrontPage22(shops,ref worked);
                    if(houses!=null)FrontPage22(houses,ref worked);
                }
                frontArt22.Draw();
                host.Front32Garage(front32Distance<30*30,front32At,front32Turn);
                frontFrame22.instances=frontArt22.instances;
                Array.Copy(planes,frontLast22,6);
            }catch(Exception e){FrontError22(e);}
            if(frontTiming22){
                frontFrame22.ticks=Clock.GetTimestamp()-start;
                frontFrame22.bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            }
        }
        static float FrontPeriod22(float h,float a,float b,float c,float d)=>NightRig.Ramp(a,b,h)*(1-NightRig.Ramp(c,d,h));
        static bool FrontSeen22(Plane[] p,Vector3 at,float radius){
            for(int i=0;i<6;i++)if(p[i].GetDistanceToPoint(at)<-radius)return false;
            return true;
        }
        static bool FrontWanted22(in FrontSite22 s,float hour){
            switch(s.kind){
                case K.Board:return s.Open(hour);
                case K.Table:return s.Open(hour)&&Valley.Rain<.27f;
                case K.Drive:return s.Home(hour);
                case K.Workshop:return hour>=8+s.roll*2&&hour<17+s.roll*2&&Valley.Rain<.55f;
                case K.Laundry:return hour>=8&&hour<17.6f&&Valley.Rain<.08f;
                default:return true;
            }
        }
        void FrontPage22(List<FrontSite22> page,ref bool worked){
            for(int n=0;n<page.Count;n++){
                var s=page[n];
                if(s.attempt==FrontRejected22)continue;
                float d2=(s.at-frontEye22).sqrMagnitude;
                if(d2>=100*100&&s.drawnScale>0){s.Hide();page[n]=s;}
                if(d2>128*128)continue;
                if((s.Ground||s.kind==K.Workshop)&&s.attempt!=FrontPlaced22){
                    if(!worked&&FrontPlace22(ref s,page)){worked=true;page[n]=s;}
                    if(s.attempt!=FrontPlaced22){
                        if(s.attempt!=FrontRejected22)frontFrame22.waiting++;
                        continue;
                    }
                    d2=(s.at-frontEye22).sqrMagnitude;
                }
                if(d2>105*105)continue;
                frontFrame22.sites++;
                if(s.attempt==FrontPlaced22)frontFrame22.ground++;
                if(s.kind==K.Porch){
                    FrontSensor22(ref s,d2);page[n]=s;continue;
                }
                float radius=s.kind==K.Flue?11:s.kind==K.Drive||s.kind==K.Workshop?4:2.7f;
                bool seen=FrontSeen22(planes,s.at,radius);
                // Like street parking, hold physical changes until out of sight.
                // Check the previous frustum too, so turning to a newly loaded
                // page never leaves the first visible side of a street empty.
                bool soft=s.kind==K.Flue||s.kind==K.Window;
                if(!soft){
                    bool want=FrontWanted22(s,Valley.Hour);
                    bool hidden=frontCut22||!seen||!FrontSeen22(frontLast22,s.at,radius)||d2>100*100;
                    // The near mesh may arrive many frames after a teleport.
                    // Fade in that first view even with a stationary camera.
                    bool late=s.hold==0&&s.kind!=K.Drive;
                    if(want!=s.shown&&(hidden||late)){
                        if(want&&s.kind==K.Drive&&(host.FrontPasser22(s.Map,4.5f)||
                           (Valley.CarPos-s.at).sqrMagnitude<30))continue;
                        if(!want)s.Hide();
                        s.shown=want;s.glow=hidden?1:0;page[n]=s;
                    }
                    if(s.kind==K.Shop){
                        float target=s.Open(Valley.Hour)?1:-1;
                        if(s.flip!=target){
                            s.flip=hidden||s.hold==0?target:Mathf.MoveTowards(s.flip,target,3.2f*Valley.Dt);
                            page[n]=s;
                        }
                    }
                    if(s.hold==0){s.hold=1;page[n]=s;}
                    if(!s.shown)continue;
                }
                if(s.glow<1){
                    s.glow=frontCut22||!seen?1:Mathf.Min(1,s.glow+Valley.Dt*1.7f);page[n]=s;
                }
                if((!seen&&(soft||s.kind==K.Drive))||d2>=100*100)continue;
                float scale=1-NightRig.Ramp(64,100,Mathf.Sqrt(d2));
                if(scale<.002f||s.kind==K.Shop&&Vector3.Dot(frontEye22-s.at,s.face)<=0){
                    if(s.drawnScale>0){s.Hide();page[n]=s;}
                    continue;
                }
                if(soft)scale*=Mathf.SmoothStep(0,1,s.glow);
                if(s.kind==K.Flue){
                    if(frontCold22>.001f)FrontPlume22(s,scale*frontCold22,false);
                    continue;
                }
                if(s.kind==K.Window){
                    if(Valley.Night>.01f&&Vector3.Dot(frontEye22-s.at,s.face)>0)FrontWindow22(s,scale);
                    continue;
                }
                frontArt22.fade=Mathf.SmoothStep(0,1,s.glow);
                if(s.kind!=K.Drive&&(s.drawnScale!=scale||s.drawnFade!=frontArt22.fade||s.drawnFlip!=s.flip)){
                    if(s.main==null&&!frontArt22.Room(s.kind))continue;
                    FrontKeep22(ref s,scale);
                    page[n]=s;
                }
                if(s.kind==K.Workshop&&s.glow>=.99f&&s.second!=null&&FrontWanted22(s,Valley.Hour)){
                    float distance=(Valley.PlayerPos-s.at).sqrMagnitude;
                    if(distance<front32Distance){
                        front32Distance=distance;
                        var rotation=FrontRotation22(s);
                        front32At=s.at+rotation*(new Vector3(.03f,.006f,-.82f)*Mathf.Min(1,s.height/1.94f));
                        front32Turn=rotation*Quaternion.Euler(0,-36,0);
                    }
                }
                if(seen)FrontSolid22(s,scale);
            }
        }

        // Call HomePorch only between the existing Begin and Draw of the wash
        // batch. A sensor never changes the selection of the real spot lights.
        void FrontSensor22(ref FrontSite22 s,float d2){
            if(!homesOn||HomeDark<=0||d2>42*42){s.hold=s.glow=0;return;}
            float dt=Valley.Dt;
            if(host.FrontPasser22(s.Map+FrontMap22(s.face)*2.2f))s.hold=5+4*s.roll;
            else s.hold=Mathf.Max(0,s.hold-dt);
            s.glow=Mathf.MoveTowards(s.glow,s.hold>0?1:0,dt*(s.hold>0?2.3f:.63f));
            if(s.glow<=0||s.rank/255f<frontShare22.z||frontLampCount22>=frontLamps22.Length)return;
            frontLamps22[frontLampCount22++]=s;
        }
        void FrontSpill22(){
            if(frontLampCount22==0||frontFault22)return;
            long start=frontTiming22?Clock.GetTimestamp():0,bytes=frontTiming22?GC.GetAllocatedBytesForCurrentThread():0;
            try{
                for(int i=0;i<frontLampCount22;i++){
                    var s=frontLamps22[i];
                    float fade=1-NightRig.Ramp(24,42,Vector3.Distance(frontEye22,s.at));
                    HomePorch(s.at,s.face,HomeDark*fade,Mathf.SmoothStep(0,1,s.glow));frontFrame22.porches++;
                }
            }catch(Exception e){FrontError22(e);}
            if(frontTiming22){
                frontFrame22.ticks+=Clock.GetTimestamp()-start;
                frontFrame22.bytes+=GC.GetAllocatedBytesForCurrentThread()-bytes;
            }
        }

        void FrontPlume22(in FrontSite22 s,float scale,bool steam){
            if(scale<.002f)return;
            var source=s.at+(steam?s.face*.23f:Vector3.zero);
            float t=RoadTime*(steam?.44f:.19f)+s.roll;
            for(int j=0;j<9;j++){
                float age=Mathf.Repeat(t+j/9f,1);
                float envelope=FrontPeriod22(age,0,.11f,.56f,1);
                float size=(steam?.19f+.7f*age:.38f+1.82f*age)*envelope*scale;
                if(size<.004f)continue;
                float curl=age*6+s.roll*36+j*.43f;
                var at=source+Vector3.up*(age*(steam?1.45f:4.7f));
                at+=frontWind22*(age*age*(steam?.25f:.83f));
                if(steam){
                    at+=s.face*(.38f*age);
                    at+=s.face*Mathf.Max(0,size*.5f-Vector3.Dot(at-source,s.face));
                }
                at+=new Vector3(Mathf.Sin(curl),0,Mathf.Cos(curl))*(age*(steam?.06f:.28f));
                frontArt22.Add(Part.Mist,Matrix4x4.TRS(at,frontView22,new Vector3(size,size*1.24f,1)));
                frontFrame22.motion+=at.x-source.x+at.y-source.y;
            }
            if(steam)frontFrame22.vents++;else frontFrame22.plumes++;
        }

        void FrontWindow22(in FrontSite22 s,float scale){
            if(!homesOn||!HomeHours.Lit(s.rank,frontShare22))return;
            float h=Valley.Hour;
            // Match the house and individual sash thresholds from HomeHours.
            float wake=Mathf.Min(frontShare22.x-((s.rank>>4)+.5f)/16,frontShare22.y-((s.rank&15)+.5f)/16);
            scale*=NightRig.Ramp(0,.025f,wake)*NightRig.Ramp(.01f,.34f,Valley.Night);
            if(scale<.004f)return;
            bool tv=s.roll<.48f&&(h>17||h<1);
            float phase=RoadTime*(3.4f+4*s.roll)+s.roll*154;
            float mix=tv?FrontPeriod22(h<1?h+24:h,17,18,23.4f,25):0;
            float level=.77f+.14f*Mathf.Sin(phase)+.085f*Mathf.Sin(phase*2.37f);
            var turn=Quaternion.LookRotation(-s.face);
            if(mix<.998f)frontArt22.Add(Part.Warm,Matrix4x4.TRS(s.at,turn,new Vector3(s.width,s.height,1)*((1-mix)*scale)));
            if(mix>.002f)frontArt22.Add(Part.TV,Matrix4x4.TRS(s.at,turn,new Vector3(s.width,s.height,1)*(mix*level*scale)));
            frontFrame22.lights++;
            if(tv){frontFrame22.tv++;frontFrame22.motion+=level;}
        }

        static Quaternion FrontRotation22(in FrontSite22 s){
            var q=Quaternion.LookRotation(-s.face);
            return s.attempt==FrontPlaced22&&s.kind!=K.Workshop?Quaternion.FromToRotation(Vector3.up,s.normal)*q:q;
        }

        // The near page owns the geometry. Revisit only when a schedule,
        // initial reveal, turning sign or distance fade changes its appearance.
        void FrontKeep22(ref FrontSite22 s,float scale){
            var m=Matrix4x4.TRS(s.at,FrontRotation22(s),Vector3.one*scale);
            if(s.kind==K.Shop)m*=Matrix4x4.Scale(Vector3.one*Mathf.Clamp(s.width,.75f,1));
            if(s.drawnScale!=scale||s.drawnFade!=frontArt22.fade){
                switch(s.kind){
                    case K.Shop:
                        frontArt22.Keep(ref s.main,Part.Hours,m);
                        int minutes=Mathf.RoundToInt(s.close*60);
                        void Digit(ref Props22.Slot slot,int value,float x)=>frontArt22.Keep(ref slot,Part.Digit+value,
                            m*Matrix4x4.Translate(new Vector3(x,-.045f,0)));
                        Digit(ref s.second,minutes/600,.019f);Digit(ref s.tens,minutes/60%10,.067f);
                        Digit(ref s.ones,minutes%60/10,.163f);Digit(ref s.minute,minutes%10,.211f);
                        break;
                    case K.Workshop:
                        frontArt22.Keep(ref s.main,Part.Bay,m*Matrix4x4.Scale(new Vector3(s.width,s.height,1)));
                        frontArt22.Keep(ref s.second,Part.Bench,m*Matrix4x4.Scale(Vector3.one*Mathf.Min(1,s.height/1.94f)));
                        break;
                    case K.Board:frontArt22.Keep(ref s.main,Part.Board,m*Matrix4x4.Rotate(Quaternion.Euler(0,66,0)));break;
                    case K.Vent:frontArt22.Keep(ref s.main,Part.Vent,m);break;
                    case K.Flag:frontArt22.Keep(ref s.main,Part.Pole,m);break;
                    case K.Banner:frontArt22.Keep(ref s.main,Part.Bracket,m);break;
                    case K.Laundry:frontArt22.Keep(ref s.main,Part.Line,m);break;
                    case K.Rake:frontArt22.Keep(ref s.main,Part.Rake,m);break;
                    case K.Hose:frontArt22.Keep(ref s.main,Part.Hose,m);break;
                    case K.Table:frontArt22.Keep(ref s.main,Part.Table,m);break;
                }
            }
            if(s.kind==K.Shop){
                float flip=Mathf.Sin(Mathf.Abs(s.flip)*Mathf.PI*.5f);
                var word=m*Matrix4x4.TRS(Vector3.up*.052f,Quaternion.identity,new Vector3(1,Mathf.Max(.001f,flip),1));
                frontArt22.Keep(ref s.word,s.flip>0?Part.Open:Part.Closed,word);
            }
            s.drawnScale=scale;s.drawnFade=frontArt22.fade;s.drawnFlip=s.flip;
        }

        void FrontSolid22(in FrontSite22 s,float scale){
            if(s.main!=null)frontArt22.instances+=s.kind==K.Shop?6:s.kind==K.Workshop?2:1;
            switch(s.kind){
                case K.Shop:frontFrame22.signs++;if(s.flip>0)frontFrame22.open++;break;
                case K.Vent:
                    FrontPlume22(s,scale*frontArt22.fade*FrontPeriod22(Valley.Hour,6.7f,7.3f,s.close-.22f,s.close+.08f),true);
                    break;
                case K.Flag:case K.Banner:case K.Laundry:
                    bool wash=s.kind==K.Laundry,flag=s.kind==K.Flag;
                    var q=FrontRotation22(s);
                    // Shear about the entire pinned seam. The flagstaff rises
                    // .65 m per 1.23 m, the banner rod is level.
                    float phase=RoadTime*(2.35f+1.7f*s.roll)+s.roll*51;
                    float gust=Mathf.Sin(phase)+.42f*Mathf.Sin(phase*2.73f);
                    float wave=.029f*Vector3.Dot(frontWind22,q*(wash?Vector3.forward:Vector3.right))+
                        (.048f+.061f*Valley.Gust)*gust;
                    var cloth=Matrix4x4.identity;
                    if(wash){cloth.m21=wave;cloth.m23=-1.72f*wave;}
                    else{
                        cloth.m01=wave;cloth.m02=flag?wave*.44f/.84f:0;
                        cloth.m13=flag?.18f:0;cloth.m23=flag?-.34f:-.16f;
                    }
                    frontArt22.Wave(wash?Part.Washing:flag?Part.Flag:Part.Banner,Matrix4x4.TRS(s.at,q,Vector3.one*scale)*cloth);
                    if(wash)frontFrame22.laundry++;else frontFrame22.flags++;
                    frontFrame22.motion+=wave;
                    break;
                case K.Workshop:frontFrame22.workshops++;break;
                case K.Drive:
                    var m=Matrix4x4.TRS(s.at,FrontRotation22(s),Vector3.one*scale);
                    fleet.Add(FrontCar22(s),m,(int)(s.roll*12),false,false,0,frontEye22,planes);
                    frontFrame22.cars++;break;
                case K.Rake:frontFrame22.rakes++;break;
                case K.Hose:frontFrame22.hoses++;break;
                case K.Board:frontFrame22.boards++;break;
                case K.Table:frontFrame22.tables++;break;
            }
        }
    }
}
