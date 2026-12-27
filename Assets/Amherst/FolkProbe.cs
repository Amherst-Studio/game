#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -folkProbe (with -amherstTest -detail): drives the pedestrians and logs numbers.
    public sealed partial class Homecoming
    {
        IEnumerator FolkStand(Vector2 at,float bearing,float hour,int weather){
            Valley.RequestHour(hour,true);Valley.RequestWeather(weather,true);
            page=0;
            Place(at,bearing);
            yield return Settle(6);
            walking=true;cruise=hood=onFootView=false;speed=gaze=pitch=0;bodyAngle=heading;
            ParkAside(at-Direction(bearing)*30,Direction(bearing));
            Pose(1);
            FolkReset();
            yield return Settle(20);
        }
        // Independent of the pedestrians' own raster: the town's walk field and sidewalk triangles.
        bool FolkProbePaved(Vector2 p){
            int paving=town.Paving(p);
            if(paving==2||paving==1)return true;
            var tile=town.Tile(p);
            if(tile!=null&&FolkWalks.Footpath(tile.At(p)))return true;
            var key=Cell(p);var w=new Vector2(p.x,-p.y);
            for(int i=-1;i<=2;i++)for(int j=-1;j<=1;j++){
                var list=i==2?folkWalks.PondWalks(key):town.WalkTriangles(key+new Vector2Int(i,j));
                if(list==null)continue;
                for(int k=0;k+2<list.Count;k+=3){
                    Vector3 a=list[k];
                    float dx=w.x-a.x,dz=w.y-a.z;
                    if(dx>30||dx<-30||dz>30||dz<-30)continue;
                    Vector3 b=list[k+1]-a,c=list[k+2]-a;
                    float det=b.x*c.z-b.z*c.x;
                    if(Mathf.Abs(det)<1e-7f)continue;
                    float u=(dx*c.z-dz*c.x)/det,v=(dz*b.x-dx*b.z)/det;
                    if(u>=-.05f&&v>=-.05f&&u+v<=1.05f)return true;
                }
            }
            return false;
        }
        IEnumerator FolkWatch(string label,float seconds){
            int samples=0,people=0,paved=0,road=0,other=0,drive=0,inside=0,crossingNow=0,moving=0;
            float minPair=1e9f,speedSum=0;
            int lane=0,laneWalk=0;
            int startCross=folkCrossings;
            folkCostSum=folkCostPeak=0;folkCostFrames=folkHitches=0;
            float began=Valley.Time,next=Valley.Time+1;
            int minCount=999,maxCount=0;
            while(Valley.Time-began<seconds){
                yield return null;
                if(page!=0)page=0;
                if(Valley.Time<next)continue;
                next+=1;samples++;
                int n=0,p=0,r=0,o=0,d=0,b=0,c=0;float close=1e9f;
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive)continue;
                    n++;
                    if(f.state==FolkState.Crossing&&folkWalks.Kind(f.map)!=FolkWalks.Walk)c++;
                    else if(FolkProbePaved(f.map))p++;
                    else if(folkWalks.Kind(f.map)==FolkWalks.Drive)d++;
                    else if(FolkOnRoad(f.map))r++;
                    else o++;
                    if(town.InBuilding(f.map))b++;
                    // Inside the carriageway, more than a shoulder's width from its edge.
                    var under=town.Tile(f.map);
                    if(f.state!=FolkState.Crossing&&under!=null){
                        var street=data.Nearest(under,f.map);
                        if(street.distance<street.width-1){lane++;if(folkWalks.Kind(f.map)==FolkWalks.Walk)laneWalk++;}
                    }
                    if(f.state==FolkState.Walking&&f.pace>.5f){speedSum+=f.vel.magnitude;moving++;}
                    for(int j=i+1;j<folks.Length;j++)if(folks[j].alive)close=Mathf.Min(close,(folks[j].map-f.map).magnitude);
                }
                people+=n;paved+=p;road+=r;other+=o;drive+=d;inside+=b;crossingNow+=c;minPair=Mathf.Min(minPair,close);
                minCount=Mathf.Min(minCount,n);maxCount=Mathf.Max(maxCount,n);
                if(samples%5==1)Debug.Log($"AMHERST folk probe {label} t {samples} count {n} target {folkTarget} paved {p} drive {d} road {r} grass {o} crossing {c} inbuilding {b} mindist {close:F2} rigs {folkNearCount} mid {folkDrawnMid} far {folkDrawnFar} published {Valley.WalkerCount}");
            }
            int off=people-crossingNow;
            Debug.Log($"AMHERST folk lanes {label}: {lane} of {off} person samples in a traffic lane ({100f*lane/Mathf.Max(1,off):F1}%, {laneWalk} of them on a mapped walk) district {DistrictOf(folkCentre)}");
            Debug.Log($"AMHERST folk probe SUMMARY {label}: samples {samples} count {minCount}..{maxCount} paved {100f*paved/Mathf.Max(1,off):F1}% drive {100f*drive/Mathf.Max(1,off):F1}% road {100f*road/Mathf.Max(1,off):F1}% grass {100f*other/Mathf.Max(1,off):F1}% (crossing samples {crossingNow}) inbuilding {inside} mindist {minPair:F2} speed {speedSum/Mathf.Max(1,moving):F2} crossings started {folkCrossings-startCross} cpu mean {folkCostSum/Mathf.Max(1,folkCostFrames):F3} ms peak {folkCostPeak:F2} ms (at peak: survey {folkPeakParts.x:F1} spawn {folkPeakParts.y:F1} step {folkPeakParts.z:F1} gc {folkPeakParts.w:F0}) frames {folkCostFrames} over5ms {folkHitches}");
        }
        // Pictures of actual people: a camera 3 m from the three with the most company,
        // then the same view two seconds later.
        IEnumerator FolkCloseups(string label){
            for(int shot=0;shot<3;shot++){
                int pick=-1,most=-1;
                for(int i=0,seen=0;i<folks.Length;i++){
                    if(!folks[i].alive||(folks[i].map-folkCentre).sqrMagnitude>60*60)continue;
                    int around=0;
                    for(int j=0;j<folks.Length;j++)if(folks[j].alive&&(folks[j].map-folks[i].map).sqrMagnitude<8*8)around++;
                    around=around*10+(folks[i].id*7+shot*3)%10;
                    if((folks[i].id%3)==shot&&around>most){most=around;pick=i;}
                }
                if(pick<0)continue;
                var f=folks[pick];
                Vector2 dir=Direction(f.heading+.5f),eye=f.map+dir*4.2f;
                for(int turn=0;turn<12&&town.InBuilding(eye);turn++)eye=f.map+Direction(f.heading+turn*.55f)*4.2f;
                HoldCamera(data.World(eye,f.lift+1.7f),data.World(f.map,f.lift+.95f),45);
                yield return Settle(20);
                Debug.Log($"AMHERST folk probe closeup {label}{shot} at {f.map.x:F1},{f.map.y:F1} state {f.state} rig {f.rig} look {f.look} near {f.near} lift {f.lift:F2}");
                yield return Shot($"folk-{label}{shot}a");
                yield return Settle(40);
                yield return Shot($"folk-{label}{shot}b");
                ReleaseCamera();
            }
        }
        IEnumerator FolkProbe(){
            mute=true;
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            Directory.CreateDirectory(TestFolder);
            yield return Settle(20);
            if(Valley.Has("-folkLanes")){
                var spots=new[]{new Vector2(-525,2172),new Vector2(-201,2112),new Vector2(-1021,113)};
                var names=new[]{"woodside","college","umass"};
                for(int k=0;k<spots.Length;k++){
                    yield return FolkStand(spots[k],Heading(new Vector2(17,-33)),14,0);
                    yield return FolkWatch(names[k],30);
                }
                Debug.Log("AMHERST folk probe passed");
                yield break;
            }
            var downtown=new Vector2(-389.5f,1575);
            yield return FolkStand(downtown,Heading(new Vector2(-2.5f,-68)),12,0);
            yield return FolkWatch("downtown-noon",60);
            yield return FolkCloseups("near");
            // Stand in a walker's way and see it go round; then try to walk into one.
            int passes=0,through=0;float nearest=1e9f;
            for(int trial=0;trial<6&&passes<4;trial++){
                int pick=-1;float best=1e9f;
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive||f.state!=FolkState.Walking||f.jogger)continue;
                    float d=(f.map-folkCentre).sqrMagnitude+(f.id*7+trial*13)%11*40;
                    if(FolkRun(f.map,Direction(f.heading),7)>=7&&d<best){best=d;pick=i;}
                }
                if(pick<0){yield return Settle(30);continue;}
                var who=folks[pick];int id=who.id;
                Vector2 ahead=Direction(who.heading),spot=who.map+ahead*4.5f;
                player=spot;speed=0;Pose(1);
                float began=Valley.Time,closest=1e9f;bool past=false;
                while(Valley.Time-began<9&&who.alive&&who.id==id){
                    yield return null;
                    closest=Mathf.Min(closest,(who.map-player).magnitude);
                    if(Vector2.Dot(who.map-spot,ahead)>.8f)past=true;
                }
                passes++;nearest=Mathf.Min(nearest,closest);if(past)through++;
                Debug.Log($"AMHERST folk probe pass {passes}: walker closest {closest:F2} m to the player, got past {past}");
            }
            int barred=0,tried=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                tried++;
                var from=player;player=f.map+Vector2.right*.6f;
                if(WalkBarred(f.map+Vector2.right*.2f))barred++;
                player=from;
            }
            Debug.Log($"AMHERST folk probe player: passes {passes} got past {through} closest {nearest:F2} m, walking into a person barred {barred}/{tried}");
            yield return FolkStand(new Vector2(-389.5f,1575),0,3,0);
            yield return FolkWatch("downtown-3h",8);
            yield return FolkStand(new Vector2(-389.5f,1575),0,12,2);
            yield return FolkWatch("downtown-rain",8);
            yield return FolkStand(new Vector2(670,-1040),Mathf.PI*1.5f,12,0);
            yield return FolkWatch("residential-noon",20);
            yield return FolkStand(new Vector2(-201,2112),Mathf.PI*1.7f,10,0);
            yield return FolkWatch("college-10h",20);
            yield return FolkCloseups("college");
            yield return FolkStand(new Vector2(-1021,113),Heading(new Vector2(88,-71)),10,0);
            yield return FolkWatch("umass-10h",20);
            yield return FolkCloseups("umass");
            Debug.Log("AMHERST folk probe passed");
        }
    }
}
#endif
