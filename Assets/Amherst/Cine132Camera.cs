using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Cine132Angle { Wide, Shoulder, Portrait }
        struct Cine132Shot {
            internal Cine132Angle angle;
            internal ViewTalk32 view;
            internal int take;
        }
        readonly Cine132Shot[] cine132Shots=new Cine132Shot[3];
        int cine132Count,cine132Cut;
        int cine134CutFrame=-2;

        void Cine134Cut(){
            cine134CutFrame=Time.frameCount;
            Blur129.cut=true;
            CutHistory();
        }
        float cine132Time,cine132Length,cine132Held;
        UnityEngine.InputSystem.Controls.ButtonControl cine132Button;
        Vector3 cine132Face,cine132Hero,cine132Axis,cine132Mark;
        Missions13Body cine132Body;
        bool cine132Own,cine132Camera;
        string cine132Who,cine132Title,cine132Line;
        float cine132LineLeft;

        Missions13Actor Cine132Actor(string who){
            if(candidoMan?.body?.rig!=null&&candidoMan.name==who)return candidoMan;
            foreach(var actor in missions13Actors)
                if(actor.here&&!actor.down&&actor.name==who&&actor.body?.rig!=null)return actor;
            for(int i=missions13Leaving.Count-1;i>=0;i--){
                var actor=missions13Leaving[i];
                if(actor.name==who&&actor.body?.rig!=null&&actor.body.doll==null)return actor;
            }
            foreach(var giver in missions13Givers)
                if(giver!=null&&giver.name==who&&giver.body?.rig!=null)return giver;
            return null;
        }

        bool Cine132Prepare(){
            var row=Cine132Book[cine132Row];
            int job=missions13Book.Find(row.id);
            var a=job>=0?missions13Book.Activities[job]:null;
            var line=cine132End?a?.Ending[0]:row.step?a.Steps[0].Lines[0]:null;
            A13.Person person=null;
            if(a!=null)person=missions13Book.People[line?.Who??a.Giver];
            // Tomas places the call for Jasper's timed run.
            if(a==null||!cine132End&&row.id=="vega_hearing_run"){
                string caller=a==null?"candido":"tomas";
                foreach(var p in missions13Book.People)if(p.Id==caller){person=p;break;}
            }
            if(person==null)return false;
            cine132Who=person.Name;
            cine132Title=a!=null?a.Texts[a.Title]:"The Vintage";
            cine132Line=null;cine132LineLeft=0;
            var actor=Cine132Actor(cine132Who);
            Vector2 mark=cine132Site;
            int place=a!=null?missions13Book.FindPlace(cine132End?row.finish:row.start):-1;
            if(place>=0&&row.id!="rides"){
                var spot=Missions13Kerb(missions13Book.Places[place]);
                if((spot-mark).sqrMagnitude<18*18)mark=spot;
            }
            if(actor!=null&&(actor.at-mark).sqrMagnitude<20*20)mark=actor.at;
            else actor=null;
            if(!Cine132Stand(ref mark))return false;
            cine132Mark=StandingPoint(mark);
            var direction=player-mark;
            cine132Axis=new Vector3(direction.x,0,-direction.y).normalized;
            cine132Hero=walking?walker.position+Vector3.up*(1.62f*PlayerSize):data.World(player,1.2f);
            cine132Own=actor==null;
            string wear=null;
            if(a!=null)foreach(var def in a.Actors)
                if(def.Who>=0&&missions13Book.People[def.Who]==person){wear=def.Wear;break;}
            cine132Body=actor?.body??Missions13Person(person.Look,person.Id,wear);
            if(cine132Body?.rig?.head==null)return false;
            cine132Time=cine132Held=0;cine132Cut=-1;cine132Button=null;
            cine132Body.rig.steps48.Clear48();
            Cine132Pose(0);
            cine132Face=EyesTalk32(cine132Body.rig);
            Cine134Obstacles();
            cine132Count=0;
            if(!Cine132Add(cine132End?Cine132Angle.Portrait:Cine132Angle.Wide))return false;
            if(walking&&direction.sqrMagnitude>=1&&direction.sqrMagnitude<=16)
                Cine132Add(Cine132Angle.Shoulder);
            if(!Cine132Add(cine132End?Cine132Angle.Wide:Cine132Angle.Portrait))return false;

            // Let the actual Say event drive the mouth and subtitles. A phone offer
            // has no Say, and might already be playing when the player accepts.
            if(a!=null&&(line==null||cine132FirstWords!=null)&&missions13SaidLeft<=0){
                cine132Line=cine132FirstWords??a.Texts[a.Message];
                cine132LineLeft=A13.Engine.Reading(cine132Line);
                cine132LineLeft=Voice133Line(cine132Who,cine132Line,cine132LineLeft,cine132Body.rig.head);
            }else if(missions13SaidLeft>0&&missions13Speaker==cine132Who)face127MissionPending=true;
            float speech=cine132LineLeft>0?cine132LineLeft:line!=null?A13.Engine.Reading(a.Texts[line.Text]):0;
            cine132Length=Mathf.Clamp(Mathf.Max(speech,missions13SaidLeft)+1.9f,cine132Count==3?7.2f:5.8f,12);
            return true;
        }

        bool Cine132Stand(ref Vector2 at){
            float gap=walking?1.05f:3.2f;
            for(int i=-1;i<24;i++){
                var p=i<0?at:at+WorldData.Direction(i*Mathf.PI/4)*(gap+i/8);
                if((p-player).sqrMagnitude<gap*gap||town.Tile(p)==null||!Missions13Free(p)||ParkedAt(p,.46f))continue;
                if(Cine132Crowded(p,p,.58f))continue;
                at=p;return true;
            }
            return false;
        }

        // A pose belongs to the picture only. Orders, riders and network positions keep advancing.
        void Cine132Pose(float dt){
            var body=cine132Body;
            if(!body.root)return;
            body.root.SetActive(true);
            body.root.transform.SetPositionAndRotation(cine132Mark,Quaternion.LookRotation(cine132Axis));
            var rig=body.rig;
            bool speaking=missions13SaidLeft>0?missions13Speaker==cine132Who:cine132LineLeft>0;
            string clip=speaking?(cine132End?"gestic_talk_relaxed_01":"gestic_talk_neutral_01"):
                (cine132End?"gestic_listen_accept_02":"gestic_listen_neutral_01");
            body.clock+=dt;
            FolkSteps48(rig,body.clock,dt,0,folk9Library.sets[rig.person.female?1:0][clip],cadence59:1);
            body.outfit?.Hold(rig);
            body.outfit?.Show(1);
        }

        bool Cine132Crowded(Vector2 start,Vector2 end,float width){
            var delta=end-start;
            float len=Mathf.Max(.001f,delta.sqrMagnitude);
            bool InWay(Vector2 p){
                var v=p-start;
                return (v-delta*Mathf.Clamp01(Vector2.Dot(delta,v)/len)).sqrMagnitude<width*width;
            }
            if(folkReady)foreach(var f in folks)if(f.alive&&InWay(f.map))return true;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i!=Coop16Me&&g.here&&g.heard&&InWay(g.map))return true;
            }
            foreach(var o in street13Officers)if(o!=null&&o.on&&InWay(o.map))return true;
            foreach(var a in missions13Actors)
                if(a.here&&!a.aboard&&a.kind==A13.Stuff.Person&&a.name!=cine132Who&&InWay(a.at))return true;
            foreach(var a in missions13Leaving)
                if(a.kind==A13.Stuff.Person&&a.name!=cine132Who&&InWay(a.at))return true;
            foreach(var a in missions13Givers)
                if(a!=null&&a.name!=cine132Who&&InWay(a.at))return true;
            return false;
        }

        void Cine134Obstacles(){
            var mark=Move10Map(cine132Mark);
            town.NearObstacles(mark,Outlook+4,slideWalls,slidePosts);
            if(solid8==null)return;
            // Street furniture can have a narrow collider outside the camera's tree list.
            int count=solid8.Query(mark,9,solid8Found);
            for(int i=0;i<count;i++){
                var s=solid8Found[i];
                if(s.dead||(s.c-mark).sqrMagnitude>81||s.y1<cine132Face.y-.55f||s.y0>cine132Face.y+.25f)continue;
                if(s.source is Solid8Source.Pole or Solid8Source.Post||
                    s.source==Solid8Source.Prop&&s.Reach<.6f)
                    slidePosts.Add(new Vector3(s.c.x,s.c.y,s.Reach));
            }
        }

        bool Cine132Clear(in ViewTalk32 view,Cine132Angle angle){
            if(!Heads160Clear(view,EyesTalk32(cine132Body.rig)))return false;
            var eye=view.eye;
            Vector2 from=Move10Map(eye),to=Move10Map(cine132Face);
            if(Cine132Crowded(from,to,.36f))return false;
            var delta=to-from;
            var near=from+delta*Mathf.Clamp01(Vector2.Dot(player-from,delta)/Mathf.Max(.01f,delta.sqrMagnitude));
            if((near-player).sqrMagnitude<(walking?.24f*.24f:1.36f*1.36f))return false;
            var edge=Vector3.Cross(Vector3.up,(cine132Face-eye).normalized)*.15f;
            if(!ClearTalk32(cine132Face,eye)||!Guns27Sight(eye-edge,cine132Face-edge)||
                !Guns27Sight(eye+edge,cine132Face+edge))return false;
            if(Screened(from,delta.normalized,delta.magnitude))return false;
            if(!walking||angle==Cine132Angle.Portrait)return true;
            if(Vector3.Dot(view.turn*Vector3.forward,cine132Hero-eye)<=0)return angle==Cine132Angle.Wide;
            // A thin pole can fall between all three rays.
            if(Posts36(view,cine132Face,cine132Hero,foreground:true)!=0)return false;
            var middle=(cine132Face+cine132Hero)*.5f;
            return !Cine132Crowded(from,Move10Map(cine132Hero),.32f)&&
                ClearTalk32(cine132Hero,eye)&&ClearTalk32(middle,eye);
        }
        bool Cine132Add(Cine132Angle angle){
            var shot=new Cine132Shot{angle=angle};
            if(!Cine132Place(ref shot))return false;
            cine132Shots[cine132Count++]=shot;
            return true;
        }
        bool Cine132Place(ref Cine132Shot shot){
            // Match eyelines across the cut. Try the reverse side before tightening the frame.
            for(;shot.take<12;shot.take++){
                float sign=((shot.take+cine132Row)&1)==0?1:-1;
                var side=Vector3.Cross(Vector3.up,cine132Axis)*sign;
                int pair=shot.take/2;
                ViewTalk32 view;
                if(shot.angle==Cine132Angle.Shoulder){
                    if(pair>0)return false;
                    view=ShoulderView36(cine132Face,cine132Hero,side);
                }else{
                    bool wide=shot.angle==Cine132Angle.Wide;
                    int step=pair%3;
                    float distance=wide?5.1f-step*.9f:1.55f-step*.22f;
                    float degrees=wide?65+step*24:23+step*14;
                    if(pair>=3)degrees+=wide?-12:21;
                    var back=Quaternion.AngleAxis(degrees*sign,Vector3.up)*cine132Axis;
                    var eye=cine132Face+back*distance+Vector3.up*(wide?.32f:.025f);
                    var aim=cine132Face-Vector3.up*(wide?.62f:.13f)+cine132Axis*(wide?.55f:.1f);
                    view=new ViewTalk32(eye,Quaternion.LookRotation(aim-eye),wide?42+step*5:30+step*4);
                }
                if(!Cine132Clear(view,shot.angle))continue;
                shot.view=view;return true;
            }
            return false;
        }

        bool Cine132Frame(float dt){
            if(!cine132Body.root||!cine132Body.rig.head)return false;
            if(cine132Cut>=0)Cine134Obstacles();
            var button=Actions.Cine132Held(Cmd.Cancel)??Actions.Cine132Held(Cmd.Phone);
            if(button!=cine132Button){cine132Button=button;cine132Held=0;}
            if(button!=null)cine132Held+=Time.unscaledDeltaTime;
            cine132Time+=dt;
            cine132LineLeft-=dt;
            if(cine132Held>=.8f){
                // The east button is also the driver's view control.
                StartCoroutine(Cine132Release(button));
                if(missions13SaidLeft>0&&missions13Speaker==cine132Who){
                    Face127Stop(missions13Said1);
                    Voice76.Hush76(Voice133Channel);
                    missions13SaidLeft=0;
                }
                return false;
            }
            if(cine132Time>=cine132Length||(player-cine132Site).sqrMagnitude>3600)return false;
            float t=cine132Time/cine132Length;
            int cut=cine132Count==2?(t<(cine132End?.58f:.36f)?0:1):
                t<(cine132End?.42f:.26f)?0:t<(cine132End?.68f:.56f)?1:2;
            ref var shot=ref cine132Shots[cut];
            bool changed=cut!=cine132Cut;
            if(!Cine132Clear(shot.view,shot.angle)){
                shot.take++;
                if(!Cine132Place(ref shot)){
                    shot.angle=Cine132Angle.Portrait;
                    shot.take=0;
                    cine132Face=EyesTalk32(cine132Body.rig);
                    if(!Cine132Place(ref shot))return false;
                }
                changed=true;
            }
            cine132Cut=cut;
            var v=shot.view;
            HoldCamera(v.eye,v.eye+v.turn*Vector3.forward*10,v.fov);
            if(changed)Cine134Cut();
            cine132Camera=true;
            FocusTalk32((v.eye-cine132Face).magnitude,shot.angle==Cine132Angle.Wide?0:.72f);
            return true;
        }

        System.Collections.IEnumerator Cine132Release(UnityEngine.InputSystem.Controls.ButtonControl button){
            var actions=Actions.Intro30SkipButton(button);
            while(button.device.added&&button.isPressed)yield return null;
            foreach(var action in actions)action.Enable();
        }

        void Cine132Stop(){
            cine132Row=-1;cine136StartStamp=-1;
            if(cine132Camera){
                ReleaseCamera();Cine134Cut();FocusTalk32(0,0);
                cine132Camera=false;
            }
            if(cine132Body==null)return;
            if(cine132Own)Missions13Destroy(cine132Body);
            else cine132Body.rig?.steps48.Clear48();
            cine132Body=null;
            if(cine132Line!=null){
                Face127Stop(cine132Line);
                Voice76.Hush76(Voice133Channel);
                cine132LineLeft=0;
                cine132Line=null;
            }
        }
    }
}
