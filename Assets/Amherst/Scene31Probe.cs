#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void SceneStep42(Vector2 at,float angle,bool foot){
            if(!crash8Scripted){ParkPhysics();crash8Scripted=true;trafficNone=true;ResetTraffic();}
            if(foot&&!walking){parked=player;parkedHeading=heading;}
            walking=foot;
            player=at;heading=bodyAngle=angle;speed=foot?0:20;
        }

        internal bool SceneBody42(int id,out Vector3 foot){
            foot=default;
            if(events16Cast!=null)foreach(var rig in events16Cast){
                if(rig==null||rig.folk!=id||!rig.root||!rig.root.activeInHierarchy)continue;
                foot=rig.root.transform.position;
                return true;
            }
            return false;
        }
    }

    public sealed partial class Events16Host
    {
        bool OldSpot42(Homecoming game,int seed){
            var here=game.Events16Player;
            var ahead=WorldData.Direction(game.Events16Heading);
            float dist=Mathf.Lerp(60f,140f,Valley.Hash01(seed,41));
            float side=(Valley.Hash01(seed,73)-.5f)*18f;
            var guess=here+ahead*dist+new Vector2(-ahead.y,ahead.x)*side;
            if(!Events16Plant(game,guess,out var at))return false;
            float d=Vector2.Distance(here,at);
            return d>=60&&d<=140&&!Valley.Visible(game.TownData.World(at,1.1f),3.2f);
        }

        bool probing42,forced42;
        long peak42;
        int expected42,starts42,ends42,seen42,fail42,driving42;
        float closest42;
        readonly int[] begins42=new int[Events20TotalKinds],finishes42=new int[Events20TotalKinds],joins42=new int[Events20TotalKinds];

        void Check42(bool ok,string label){
            if(!ok){fail42++;Debug.Log("PROBE FAIL scene31 "+label);}
        }

        void Signal42(int kind,Vector2 at,int phase){
            if(forced42){
                if(phase==0)begins42[kind]++;
                if(phase==1)joins42[kind]++;
                if(phase==2)finishes42[kind]++;
                return;
            }
            if(phase==0){
                starts42++;seen42=0;expected42=0;
                for(int i=0;i<events16FolkN;i++)
                    if(events16Folk[i].role!=4)expected42|=1<<i;
                for(int i=0;i<events20Cars.Length;i++)
                    if(events20Cars[i].on)expected42|=1<<(12+i);
                for(int i=0;i<events16PropN;i++)
                    if(events16Prop[i].kind is 3 or 4)expected42|=1<<(16+i);
                if(kind==Events16Wallet)expected42=1<<28;
                closest42=events16Game.Events16Walking?0:160;
                if(closest42>0)driving42++;
                Check42(Vector2.Distance(at,events16Game.Events16Player)>=closest42,"short lead "+kind);
            }
            if(phase==2){
                ends42++;
                Check42(expected42!=0&&(seen42&expected42)==expected42,$"missing objects kind={kind} expected={expected42} seen={seen42}");
            }
        }

        // The cast builds one rig per frame. Check each at its first appearance.
        void Object42(int slot,Vector3 foot,bool car){
            if((seen42&(1<<slot))!=0)return;
            seen42|=1<<slot;
            var g=events16Game;
            var p=new Vector2(foot.x,-foot.z);
            float d=Vector2.Distance(g.Events16Player,p);
            Check42(d>=closest42,"short object lead "+events16Kind+" "+d);
            Check42(g.Events16Resident(p)&&!g.Events16Indoors(p)&&!g.TownView.Crash8Water(p,.2f)
                &&(car||!Events20OnRoad(g,p))&&Mathf.Abs(foot.y-g.TownData.Height(p))<2,"bad ground "+events16Kind);
            var top=foot+Vector3.up*1.8f;
            Check42(d>=150||!Valley.Visible(top,car?3:1)||g.Cover42(top),"visible arrival "+events16Kind+" "+d);
        }

        void World42(){
            if(!events16LiveOn||forced42||seen42==expected42)return;
            for(int i=0;i<events16FolkN;i++)
                if(events16Game.SceneBody42(i,out var foot))Object42(i,foot,false);
            if(events16Kind==Events16Wallet&&events16Shown){
                var t=events16Shown.transform;
                for(int i=0;i<t.childCount;i++){
                    var item=t.GetChild(i);
                    if(item.gameObject.activeInHierarchy&&item.TryGetComponent<MeshRenderer>(out var view)&&view.enabled
                            &&item.TryGetComponent<MeshFilter>(out var mesh)&&mesh.sharedMesh==events16Wallet)
                        Object42(28,item.position,false);
                }
            }
            if((expected42&0x0ffff000)==0)return;
            foreach(var car in events16Game.TownView.passing){
                Vector3 pos=car.pose.GetColumn(3);
                var p=new Vector2(pos.x,-pos.z);
                for(int i=0;i<events20Cars.Length;i++)
                    if(events20Cars[i].on&&(events20Cars[i].at-p).sqrMagnitude<.01f)Object42(12+i,pos,true);
                for(int i=0;i<events16PropN;i++)
                    if(events16Prop[i].kind is 3 or 4&&(events16Prop[i].at-p).sqrMagnitude<.01f)Object42(16+i,pos,true);
            }
        }

        IEnumerator Probe42(){
            float until=Time.realtimeSinceStartup+60;
            while(!events16Ready||events16Game==null||!events16Game.Events16FolkReady){
                if(Time.realtimeSinceStartup>until){Debug.Log("PROBE FAIL scene31 boot");Application.Quit();yield break;}
                yield return null;
            }
            var g=events16Game;
            Scene31+=Signal42;
            double deadline=Time.realtimeSinceStartupAsDouble+435;
            events16Wait=20;
            float elapsed=0;
            int samples=0,old=0,current=0,next=0,attempt=0,seed=0;
            bool before=false,after=false;
            Vector2 at=g.Events16Player;
            var route=new System.Collections.Generic.List<Vector2>();
            while(elapsed<300&&Time.realtimeSinceStartupAsDouble<deadline){
                if(next>=route.Count){
                    int far=0;
                    var stops=g.TownData.stops;
                    for(int i=1;i<stops.Length;i++)
                        if((stops[i].position-at).sqrMagnitude>(stops[far].position-at).sqrMagnitude)far=i;
                    route=g.TownData.Route(at,far);next=0;
                    if(route.Count==0){Check42(false,"no route");break;}
                }
                bool foot=elapsed>=265;
                float dt=Valley.Dt;
                float left=dt*(foot?1.7f:20);
                float angle=g.Events16Heading;
                while(left>0&&next<route.Count){
                    Vector2 delta=route[next]-at;
                    float length=delta.magnitude;
                    if(length>.001f)angle=WorldData.Heading(delta);
                    if(length>left){at+=delta*(left/length);break;}
                    left-=length;at=route[next++];
                }
                g.SceneStep42(at,angle,foot);
                yield return null;
                // Compare one pair per frame at the same pose. Neither search starts an event.
                if(elapsed>=samples){
                    if(attempt==0){seed=Valley.Frame;before=after=false;}
                    if(!before)before=OldSpot42(g,seed+attempt);
                    if(!after)after=TrySpot42(g,Events16Visitor,attempt,out _,out _);
                    if(++attempt==Attempts42||before&&after){
                        if(before)old++;
                        if(after)current++;
                        samples++;attempt=0;
                    }
                }
                elapsed+=dt;
            }
            Debug.Log($"scene31 seconds with a place old={old}/{samples} ({100f*old/samples:F1}%) new={current}/{samples} ({100f*current/samples:F1}%) starts={starts42} driving={driving42}");
            double peak=1000.0*peak42/System.Diagnostics.Stopwatch.Frequency;
            Debug.Log($"scene31 peak search slice={peak:F3} ms");
            Check42(peak<=.3,"search budget");
            Events16Clear("probe");
            Check42(samples==300&&starts42>=6&&driving42>0&&ends42==starts42,"director counts");
            forced42=true;
            for(int k=0;k<Events20TotalKinds;k++){
                Events16ForceSpot(g,out var point,out var face);
                Check42(Events16Begin(g,k,point,face,true),"force "+k);
                if(k==Events16Bag)Events16Help(g);
                yield return null;
                Events16Clear("probe");
                if(k==Events16Bag||k==Events20Mugger)Check42(joins42[k]==1,"join "+k);
                Check42(begins42[k]==1&&finishes42[k]==1,"signals "+k);
            }
            Scene31-=Signal42;
            Debug.Log($"PROBE {(fail42==0?"PASS":"FAIL")} scene31 errors={fail42}");
            Application.Quit();
        }
    }
}
#endif
