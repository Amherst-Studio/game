#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
        IEnumerator Rooms128Probe(){
            Directory.CreateDirectory(Folder);
            yield return Seconds(3);
            foreach(float hour in new[]{13f,22f}){
                string when=hour==13?"day":"night";
                foreach(string name in new[]{"antonios","diner","store"}){
                    int index=Index(name);
                    string tag="rooms128-"+name+"-"+when;
                    Valley.RequestHour(hour,true);
                    yield return Arrive(index,0);
                    yield return Calls();
                    yield return StepIn(index,0);
                    var room=inside;
                    if(room==null||room!=live[index]){Check(false,tag+" entry");continue;}
                    Rooms19Guest door=null,lead=null,reply=null,walker=null,phone=null;
                    int props=0,triangles=0;
                    foreach(var g in room.guests){
                        if(g.Rooms128Door)door=g;
                        if(g.Rooms128Walk)walker=g;
                        if(g.Counter125Lead==g)lead=g;
                        else if(g.Counter125Lead!=null)reply=g;
                        if(!g.Rooms128Item)continue;
                        if(!g.Rooms128Cup)phone=g;
                        foreach(var filter in g.Rooms128Item.GetComponentsInChildren<MeshFilter>()){
                            props++;
                            triangles+=(int)filter.sharedMesh.GetIndexCount(0)/3;
                        }
                    }
                    Check(door!=null&&room.guests.Count<=8,tag+" roster",
                        $"{room.guests.Count} people, {props} props, {triangles} extra triangles");
                    Vector3 eye=name=="antonios"?room.World(.62f,2.84f,1.66f):
                        name=="diner"?room.World(-2.35f,2.12f,1.65f):room.World(-.65f,2.05f,1.64f);
                    if(door!=null){
                        game.HoldCamera(eye,door.floor+Vector3.up*1.42f,46);
                        float end=Time.realtimeSinceStartup+1.55f;
                        float yaw=0,jaw=0;
                        bool shot=false,heard=false;
                        while(Time.realtimeSinceStartup<end){
                            yaw=Mathf.Max(yaw,door.Counter125Head);
                            jaw=Mathf.Max(jaw,game.Rooms128Jaw(door));
                            heard|=Voice76.Speaking76(door.Rooms128Speaker);
                            if(!shot&&door.clock-door.Counter125Start>.54f){
                                yield return Shot(tag+"-hello");
                                shot=true;
                            }
                            yield return null;
                        }
                        Check(yaw>3&&jaw>.02f,tag+" entry turn",$"head {yaw:F1} deg, jaw {jaw:F2}, recorded {heard}");
                        game.ReleaseCamera();
                    }
                    if(name=="antonios"){
                        Check(lead!=null&&reply!=null&&reply.Counter125Lead==lead&&
                            Mathf.Abs(lead.spot.x-reply.spot.x)<.05f&&
                            Mathf.Abs(Mathf.Abs(lead.spot.y-reply.spot.y)-.71f)<.05f&&
                            Mathf.Abs(Mathf.DeltaAngle(lead.spot.yaw,reply.spot.yaw))<5&&
                            lead.Counter125Yaw*reply.Counter125Yaw<0&&
                            Mathf.Abs(lead.Counter125Yaw)<=55&&Mathf.Abs(reply.Counter125Yaw)<=55,
                            tag+" neighboring bar stools");
                        if(lead!=null&&reply!=null){
                            game.HoldCamera(room.World(-1.28f,(lead.spot.y+reply.spot.y)*.5f,1.48f),
                                (lead.floor+reply.floor)*.5f+Vector3.up*1.32f,67);
                            float end=Time.realtimeSinceStartup+11;
                            bool a=false,b=false,turnA=false,turnB=false;
                            long before=counter125Bytes;
                            while(Time.realtimeSinceStartup<end&&(!a||!b||!turnA||!turnB)){
                                turnA|=lead.Counter125Head>10;
                                turnB|=reply.Counter125Head>10;
                                if(!a&&game.Rooms128Jaw(lead)>.06f){a=true;yield return Shot(tag+"-ask");}
                                if(!b&&game.Rooms128Jaw(reply)>.06f){b=true;yield return Shot(tag+"-reply");}
                                yield return null;
                            }
                            Check(a&&b&&turnA&&turnB&&reply.Rooms128Cup,tag+" talking pair");
                            Check(counter125Bytes==before,tag+" warm poses",$"{counter125Bytes-before} bytes");
                            game.ReleaseCamera();
                        }
                        if(hour==13){
                            Check(phone!=null&&props==3&&triangles==280,tag+" held objects");
                            if(phone!=null){
                                game.HoldCamera(room.World(-1.27f,phone.spot.y+.45f,1.58f),phone.floor+Vector3.up*1.16f,52);
                                yield return Seconds(.35f);
                                yield return Shot(tag+"-phone");
                                game.ReleaseCamera();
                            }
                        }
                        if(door?.Counter125Desk!=null){
                            var desk=door.Counter125Desk;
                            game.Counter125Stand(room.room,new Vector2(desk.x,desk.y),door.Counter125At);
                            // The entry hello and counter turn share a cooldown.
                            float deadline=Time.realtimeSinceStartup+3;
                            while(door.Counter125Seen==0&&Time.realtimeSinceStartup<deadline)yield return null;
                            float start=door.Counter125Start;
                            int seen=door.Counter125Seen;
                            int shop=ShopOf(room.room,door.Counter125Desk);
                            bool open=Shops15Host.Rooms19Open(shop,room.room.title,false);
                            yield return Seconds(.5f);
                            yield return Shot(tag+"-shop");
                            Shops15Host.Rooms19Close();
                            yield return Seconds(.45f);
                            Check(open&&Shops15Host.Rooms19Shown==""&&inside==room&&seen!=0&&
                                seen==door.Counter125Seen&&start==door.Counter125Start,
                                tag+" same greeting across preview",
                                $"open {open}, seen {seen}->{door.Counter125Seen}, start {start:F2}->{door.Counter125Start:F2}");
                            yield return Shot(tag+"-return");
                        }
                    }else if(walker!=null){
                        bool diner=name=="diner";
                        game.HoldCamera(diner?room.World(6.7f,2.45f,1.88f):room.World(-1.48f,5.48f,1.96f),
                            diner?room.World(1.45f,2.1f,1.09f):room.World(-1.18f,2.95f,1.12f),68);
                        yield return null;
                        yield return Shot(tag+"-aisle");
                        var from=walker.Counter125At;
                        float phase=walker.Rooms128Phase;
                        float end=Time.realtimeSinceStartup+12;
                        bool clear=true;
                        while(Time.realtimeSinceStartup<end&&(walker.Counter125At-from).sqrMagnitude<1){
                            var p=walker.Counter125At;
                            clear&=room.room.Walkable(p.x,p.y);
                            yield return null;
                        }
                        var to=walker.Counter125At;
                        Check(clear&&room.room.Walkable(to.x,to.y)&&(to-from).sqrMagnitude>=1,tag+" clear walk",
                            $"clear {clear}, {from}->{to}, road time {phase:F2}->{walker.Rooms128Phase:F2}");
                        yield return Shot(tag+"-walk");
                        game.ReleaseCamera();
                    }else Check(false,tag+" walker");
                    Leave();
                    yield return Settle();
                }
            }
            Debug.Log("PROBE DONE rooms128 fails "+probeFails);
            Application.Quit();
        }
    }

    public sealed partial class Homecoming
    {
        internal float Rooms128Jaw(Rooms19Guest g)=>Face127Read((CastRig)g.rig,out float open,out _)?open:0;
    }
}
#endif
