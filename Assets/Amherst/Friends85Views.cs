using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int guide85,cursor85;

        // A dedicated server has no camera or animal cells. Use the first nearby player.
        int Guide85(int id){
            var at=coop16Guests[id].map;
            if(!coop16ServerOn&&(player-at).sqrMagnitude<120*120)return 0;
            for(int i=1;i<id;i++){
                var peer=coop16Guests[i];
                if(peer.heard&&peer.here&&(peer.map-at).sqrMagnitude<120*120)return i;
            }
            return id;
        }

        void Pack85(ref Coop29Player p){
            var echo=Echo17Host.Live;
            if(echo!=null&&echo.FigureShown){
                var delta=echo.FigureAt-new Vector2(p.mapX,p.mapY);
                if(delta.sqrMagnitude<119*119){
                    p.echo85=true;p.ex85=delta.x;p.ey85=delta.y;
                    p.turn85=echo.FigureRoot.eulerAngles.y*Mathf.Deg2Rad;
                    p.gait85=Mathf.Clamp(Mathf.RoundToInt(echo.Speed85*50),0,255);
                    p.step85=Mathf.RoundToInt(echo.Step85*255);
                }
            }
#if AMHERST_TESTS
            if(mirror85){
                p.echo85=true;p.ex85=DealerPin78.x-p.mapX;p.ey85=DealerPin78.y-p.mapY;p.turn85=Mathf.PI*.5f;
            }
#endif
            if(wildCells22==null||wildFault22)return;
            // Rotate through nearby groups. The existing animation runs between updates.
            int slots=wildCells22.Length*WildSlots22;
            for(int j=0;j<slots;j++){
                int k=cursor85;cursor85=(k+1)%slots;
                var cell=wildCells22[k/WildSlots22];
                if(cell.tile==null)continue;
                var group=cell.groups[k%WildSlots22];
                if(group.count==0||!WildHours22(group)||!group.shown&&group.state==WildState22.Feeding)continue;
                var origin=new Vector2(p.mapX,p.mapY);
                if((WildMap22(group.bodies[0].feet)-origin).sqrMagnitude>135*135)continue;
                p.seed85=group.seed;p.state85=(int)group.state;p.back85=group.reverse;
                p.clock85=group.clock;p.count85=group.count;
                for(int i=0;i<group.count;i++){
                    ref var b=ref group.bodies[i];
                    var a=WildMap22(b.a)-origin;
                    var end=WildMap22(b.b)-origin;
                    var from=WildMap22(group.state==WildState22.Moving?b.from:b.feet)-origin;
                    if(a.sqrMagnitude>249*249||end.sqrMagnitude>249*249||from.sqrMagnitude>249*249){
                        p.count85=0;return;
                    }
                    p.SetRoute85(i,new Path85{ax85=a.x,ay85=a.y,bx85=end.x,by85=end.y,
                        x85=from.x,y85=from.y,down85=b.down>0?Mathf.Max(.01f,b.down):0});
                }
                return;
            }
        }

        void Hear85(Coop16Guest g,in Coop29Player p){
            if(coop16ServerOn)return;
            var origin=new Vector2(p.mapX,p.mapY);
            g.echoOn85=p.echo85;
            if(p.echo85){
                g.echoAt85=origin+new Vector2(p.ex85,p.ey85);
                g.echoYaw85=p.turn85;g.echoStep85=p.step85/255f;g.echoSpeed85=p.gait85*.02f;
            }
            if(!coop16Client||p.seat!=guide85||p.count85==0||wildCells22==null||wildFault22||
                (origin-player).sqrMagnitude>150*150)return;
            foreach(var cell in wildCells22){
                if(cell.tile==null)continue;
                foreach(var group in cell.groups){
                    if(group.seed!=p.seed85||group.count!=p.count85)continue;
                    // Keep the checked local route. Ignore another site's animals.
                    for(int i=0;i<group.count;i++){
                        var route=p.Route85(i);
                        ref var b=ref group.bodies[i];
                        var a=origin+new Vector2(route.ax85,route.ay85);
                        var end=origin+new Vector2(route.bx85,route.by85);
                        var from=origin+new Vector2(route.x85,route.y85);
                        if((from-WildMap22(b.feet)).sqrMagnitude>90*90)return;
                        if(route.down85>0){
                            if(group.kind!=WildKind22.Deer||(a-end).sqrMagnitude>60*60||
                                (a-WildMap22(b.feet)).sqrMagnitude>55*55)return;
                        }else if((a-WildMap22(b.a)).sqrMagnitude>4||(end-WildMap22(b.b)).sqrMagnitude>4)return;
                    }
#if AMHERST_TESTS
                    herds85++;
#endif
                    bool moving=group.state!=WildState22.Moving||group.reverse!=p.back85;
                    group.state=(WildState22)p.state85;group.reverse=p.back85;
                    if(moving||Mathf.Abs(group.clock-p.clock85)>.3f)group.clock=p.clock85;
                    for(int i=0;i<group.count;i++){
                        ref var b=ref group.bodies[i];var path=p.Route85(i);
                        if(path.down85>0&&b.down<=0){
                            b.a=data.World(origin+new Vector2(path.ax85,path.ay85));
                            b.b=data.World(origin+new Vector2(path.bx85,path.by85));
                            b.down=path.down85;b.stand=b.facing;b.roll=1;
                        }else if(moving&&group.state==WildState22.Moving)
                            b.from=data.World(origin+new Vector2(path.x85,path.y85));
                    }
                    return;
                }
            }
        }

        void ShowEcho85(Coop16Guest g,bool late){
            if(!g.echoOn85||late||(g.echoAt85-player).sqrMagnitude>130*130){
                if(g.double85!=null&&g.double85.body.gameObject.activeSelf)g.double85.body.gameObject.SetActive(false);
                return;
            }
            if(g.double85==null||g.echoPerson85!=g.person){
                if(g.double85!=null)Destroy(g.double85.body.gameObject);
                g.double85=new CastRig(g.person,coop16Root);g.echoPerson85=g.person;
                var look=coop29Looks[g.coop29Id];
                if(coop29Dressed[g.coop29Id]&&!Coop29Plain(look))
                    Shops15Host.Coop29Wear(g.double85.body,look.hair,look.coat,look.trousers,look.band,look.pin);
            }
            var rig=g.double85;
            if(!rig.body.gameObject.activeSelf)rig.body.gameObject.SetActive(true);
            rig.body.SetPositionAndRotation(data.World(g.echoAt85,Echo17Lift(g.echoAt85)+.009f),
                Quaternion.Euler(0,g.echoYaw85*Mathf.Rad2Deg,0));
            rig.idle.Apply(Valley.Time/rig.idle.duration);
            if(g.echoSpeed85>0)rig.walk.Apply(g.echoStep85,Mathf.Clamp01(g.echoSpeed85/1.1f));
            if(g.echoSpeed85>2.2f)rig.run.Apply(g.echoStep85,Mathf.Clamp01((g.echoSpeed85-2.2f)/1.2f));
        }
    }
}
