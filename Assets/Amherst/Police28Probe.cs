#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using static Amherst.WorldData;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    internal sealed class Police28Host:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Valley.Has("-police28Probe"))return;
            var go=new GameObject("Police28Probe");
            DontDestroyOnLoad(go);go.AddComponent<Police28Host>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(!game||!game.Side15Alive||Valley.Frame<60)return;
            enabled=false;game.Police28Start();
        }
    }

    public sealed partial class Homecoming
    {
        int police28Fails,police28Shots;
        string police28Folder;
        internal void Police28Start()=>StartCoroutine(ShotGuard(Police28Probe()));
        bool Police28Check(bool pass,string message,string detail=""){
            if(!pass)police28Fails++;
            Debug.Log((pass?"PROBE PASS ":"PROBE FAIL ")+"police28 "+message+(detail==""?"":" "+detail));
            return pass;
        }

        static bool Police28Uniform(CastRig rig){
            var mid=rig.person.mid.sharedMaterials;
            if(mid.Length==3)
                return mid[2]&&mid[2].name=="Duty"&&mid[1]&&mid[1].name=="Patrol"&&rig.body.Find("Holster")&&
                    rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s=>s.name.EndsWith("_uniform")&&s.sharedMaterial&&s.sharedMaterial.name=="Carry44"&&s.sharedMesh.blendShapeCount>=4);
            return mid.Length==2&&mid[1]&&mid[1].name=="Patrol"&&rig.body.Find("Holster")&&
                rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s=>s.name.EndsWith("_uniform")&&s.sharedMaterial==mid[1]);
        }
        // Submesh zero is the original skin atlas in both LODs. Fingers can hang below the belt.
        static int Police28Legs(CastRig rig,SkinnedMeshRenderer skin,Mesh baked){
            skin.BakeMesh(baked,true);
            var v=baked.vertices;var bones=skin.bones;var weights=skin.sharedMesh.boneWeights;
            var bad=new bool[v.Length];
            for(int i=0;i<v.Length;i++){
                var bone=bones[weights[i].boneIndex0];
                bool arm=bone.IsChildOf(rig.left.upper)||bone.IsChildOf(rig.right.upper);
                bad[i]=!arm&&skin.transform.TransformPoint(v[i]).y<rig.pelvis.position.y+.07f;
            }
            var index=skin.sharedMesh.GetTriangles(0);
            int count=0;
            for(int i=0;i<index.Length;i+=3)if(bad[index[i]]||bad[index[i+1]]||bad[index[i+2]])count++;
            return count;
        }

        void Police28Inspect(int slot){
            var prefab=Police28Prefab(slot);
            var rig=street13Officers[slot].rig;
            var body=rig.body;body.gameObject.SetActive(true);
            var baked=new Mesh();
            try{
                rig.idle.Apply(.1f);
                var lod=body.GetComponent<LODGroup>().GetLODs();
                float lo=float.MaxValue,hi=float.MinValue;
                foreach(var renderer in lod[0].renderers){
                    var skin=(SkinnedMeshRenderer)renderer;
                    skin.BakeMesh(baked,true);
                    foreach(var v in baked.vertices){
                        float y=skin.transform.TransformPoint(v).y;
                        lo=Mathf.Min(lo,y);hi=Mathf.Max(hi,y);
                    }
                }
                int bare=Police28Legs(rig,rig.person.skin,baked)+Police28Legs(rig,rig.person.mid,baked);
                int shell=body.Find("Holster").GetComponent<SkinnedMeshRenderer>().sharedMesh.triangles.Length/3;
                int Cost(LOD l)=>shell+l.renderers.Sum(s=>((SkinnedMeshRenderer)s).sharedMesh.triangles.Length/3);
                float height=hi-lo;
                Police28Check(Police28Uniform(rig)&&rig.person.female==(prefab.name!="BoPatrol"&&slot%2==0)&&
                    prefab.GetComponent<People20Rig>().skin.sharedMesh==rig.person.skin.sharedMesh&&
                    !people20.source.people.Any(p=>p.prefab==prefab||p.name==prefab.name)&&
                    height>1.46f&&height<2.04f&&bare==0&&shell>0&&Cost(lod[0])<=30000&&Cost(lod[1])<=5000,
                    $"{prefab.name} height {height:F3}m, skin triangles below waist {bare}, holster {shell}, LODs {Cost(lod[0])}/{Cost(lod[1])}");
            }finally{Destroy(baked);body.gameObject.SetActive(false);}
        }

        IEnumerator Police28Pursuit(Vector2 spot){
            StreetSetStars(0);
            Place(spot,0);parked=spot+Vector2.right*14;walking=true;
            traffic.Clear();
            yield return Street13Wait(2);
            int before=street13Arrests;
            bool foot=false,driver=false,passenger=false,distant=false,wrong=false;
            StreetSetStars(2);
            for(float t=0;t<80&&before==street13Arrests;t+=Mathf.Min(.066f,Time.deltaTime)){
                yield return null;
                foreach(var o in street13Officers)if(o.on&&!foot){
                    foot=o.rig.body.gameObject.activeInHierarchy&&Police28Uniform(o.rig);
                    wrong|=!foot;
                }
                for(int j=0;j<sitterCount23;j++){
                    var s=sitters23[j];
                    if(!rides23[s.ride].police)continue;
                    if(s.rig!=Police28Seat(s.key,s.seat)){wrong=true;continue;}
                    if(!s.full){
                        if(!distant)foreach(var still in stills23)
                            if(still.root.gameObject.activeInHierarchy&&still.rig==s.rig&&still.filter.sharedMesh==meshes23[2*s.rig+(int)s.seat]){
                                distant=still.renderer.sharedMaterials.Any(m=>m&&m.name=="Patrol");wrong|=!distant;break;
                            }
                        continue;
                    }
                    if(s.seat==Seat23.Driver?driver:passenger)continue;
                    foreach(var g in figures23)if(g!=null&&g.key==s.key&&g.seat==s.seat){
                        wrong|=g.body!=s.rig||!Police28Uniform(g.rig);
                        if(s.seat==Seat23.Driver)driver=true;else passenger=true;
                    }
                }
            }
            Police28Check(!wrong&&foot&&driver&&passenger&&distant&&street13Arrests>before,
                $"pursuit driver={driver} passenger={passenger} distant={distant} foot={foot} wrong={wrong} arrests={street13Arrests-before}");
            yield return Street13Wait(4);
            StreetSetStars(0);
        }

        // Compare warmed script work for four running rigs and the same occupied seats.
        // The renderer, GPU and loading the pool are outside this interval.
        void Police28Measure(){
            var old=new CastRig[4];var dressed=new CastRig[4];
            for(int i=0;i<4;i++){
                old[i]=new CastRig(1+i%2,street13Root);
                dressed[i]=street13Officers[i].rig;
                old[i].body.gameObject.SetActive(true);dressed[i].body.gameObject.SetActive(true);
            }
            void Step(CastRig[] cast,int frame){
                foreach(var rig in cast)rig.run.Apply((frame%60)/60f);
                frame23++;sitterCount23=0;
                for(int i=0;i<rideCount23;i++){
                    Drivers23Seated(i,ref rides23[i],Seat23.Driver);
                    Drivers23Seated(i,ref rides23[i],Seat23.Passenger);
                }
                Drivers23Place(1f/60);
            }
            long before=GC.GetAllocatedBytesForCurrentThread();
            var sample=new byte[1024];
            bool counting=GC.GetAllocatedBytesForCurrentThread()-before>=sample.Length;
            GC.KeepAlive(sample);
            long allocated=0;
            double TimeSet(CastRig[] cast,bool police){
                rideCount23=0;
                // Use distinct keys so a cached civilian figure cannot survive into the timed patrol run.
                for(int i=0;i<4;i++){
                    Drivers23Add((police?-100:-500)-i,Street13PoliceType,Vector3.forward*(8+11*i),Quaternion.identity,5,Vector3.zero,true);
                    rides23[i].police=police;
                }
                for(int j=0;j<64;j++)Step(cast,j);
                long from=Stopwatch.GetTimestamp(),mem=GC.GetAllocatedBytesForCurrentThread();
                for(int j=0;j<64;j++)Step(cast,j);
                if(police)allocated+=GC.GetAllocatedBytesForCurrentThread()-mem;
                return Drivers23Ms(from)/64;
            }
            var delta=new double[5];
            for(int i=0;i<delta.Length;i++){
                double baseline=TimeSet(old,false);
                delta[i]=TimeSet(dressed,true)-baseline;
            }
            Array.Sort(delta);
            foreach(var rig in old)Destroy(rig.body.gameObject);
            foreach(var rig in dressed)rig.body.gameObject.SetActive(false);
            Drivers23Cars();Drivers23Sitters();Drivers23Place(0);
            Police28Check(delta[2]<=.1&&allocated==0,$"median additional script time {delta[2]:F4} ms, {allocated} B over 320 ticks, allocation counter={(counting?"on":"not in this build, so the bytes are unproven")}");
        }

        IEnumerator Police28Shot(string label,Vector3 eye,Vector3 aim,float fov){
            HoldCamera(eye,aim,fov);CutHistory();
            for(int i=0;i<12;i++){missions13Offer=missions13Later=-1;yield return null;}      // no call over the picture
            yield return new WaitForEndOfFrame();
            var shot=CaptureView();
            try{
                File.WriteAllBytes(Path.Combine(police28Folder,"police28-"+label+".png"),shot.EncodeToPNG());
                police28Shots++;
            }finally{Destroy(shot);ReleaseCamera();}
        }

        // Flat open ground in the light of the lamp, with room for four side by side and nothing before the camera.
        bool Police28Stage(Vector2 lamp,out Vector2 spot){
            for(float d=3;d<=9;d+=.75f)for(int k=0;k<24;k++){
                spot=lamp+WorldData.Direction(k*Mathf.PI/12)*d;
                float y=GroundPoint(spot).y;bool clear=true;
                for(float x=-2.4f;clear&&x<=2.4f;x+=.6f)for(float z=-1.2f;clear&&z<=1.2f;z+=.6f){
                    var q=spot+new Vector2(x,z);
                    clear=!town.Blocked(q,.5f)&&!ParkedAt(q,.5f)&&Mathf.Abs(GroundPoint(q).y-y)<.06f;
                }
                var chest=GroundPoint(spot)+Vector3.up;
                // Parked cars can be drawn without a collider. Check each sight line through the lens position.
                bool Open124Police(Vector3 way){
                    if(Physics.CheckCapsule(chest,chest+way,.35f,~0,QueryTriggerInteraction.Ignore))return false;
                    int steps=Mathf.CeilToInt(way.magnitude*2);
                    for(int i=0;i<=steps;i++){
                        var p=chest+way*((float)i/steps);
                        var q=new Vector2(p.x,-p.z);
                        if(ParkedAt(q,.6f)||(q-parked).sqrMagnitude<3.5f*3.5f)return false;
                    }
                    return true;
                }
                clear=clear&&Open124Police(Vector3.forward*7)&&Open124Police(Vector3.back*3)&&
                    Open124Police(Vector3.left*3)&&Open124Police((Vector3.right+Vector3.forward).normalized*3);
                if(clear)return true;
            }
            spot=lamp;return false;
        }

        // An ordinary car of the patrol model in traffic has a civilian at the wheel, and nobody in the crowd wears the
        // mugger's dark clothes.
        IEnumerator Police28Traffic(Vector2 road){
            int counted=police28Shots;
            clearDay=true;LightingPreset();Valley.RequestHour(12,true);
            frozenTraffic=hiddenTraffic=false;player=lastPose=road;
            yield return Street13Wait(6);
            Neighbor car=null;
            foreach(var c in traffic)if(c.duty22==Duty22.None&&c.bus30Leg<0&&(c.position-road).sqrMagnitude<80*80&&(car==null||(c.position-road).sqrMagnitude<(car.position-road).sqrMagnitude))car=c;
            if(Police28Check(car!=null,"a car in traffic")){
                car.type=Street13PoliceType;frozenTraffic=true;
                yield return null;
                var at=data.World(car.position,0);var f=data.World(car.position+car.forward,0)-at;f.y=0;f.Normalize();var side=Vector3.Cross(Vector3.up,f);
                yield return Police28Shot("traffic-car",at-side*3.2f+f*2.6f+Vector3.up*1.5f,at+Vector3.up*1.1f,36);
                var seat=figures23.FirstOrDefault(g=>g!=null&&g.key==car.uid&&g.seat==Seat23.Driver);
                Police28Check(seat!=null&&seat.body<folk9Bodies&&!Police28Uniform(seat.rig),"civilian at the wheel in traffic",$"body={(seat==null?-1:seat.body)} of {folk9Bodies}");
            }
            int people=0,dark=0,with=0;
            foreach(var rig in FindObjectsByType<People20Rig>(FindObjectsInactive.Exclude)){
                people++;if(rig.dark)with++;
                if(rig.dark&&rig.skin&&rig.skin.sharedMaterial==rig.dark)dark++;
            }
            Police28Check(people>0&&dark==0,"nobody in the crowd in the mugger's clothes",$"people={people} of his model={with} in dark={dark}");
            police28Shots=counted;
        }

        IEnumerator Police28Gallery(Vector2 spot,bool night){
            string prefix=night?"night-":"day-";
            clearDay=!night;weather=0;rain=0;LightingPreset();
            Valley.RequestHour(night?22:12,true);
            yield return Street13Wait(1);
            var forward=Vector3.forward;var right=Vector3.right;var up=Vector3.up;
            var centre=GroundPoint(spot)+up*.95f;
            var aside=spot+Vector2.right*8;
            player=lastPose=aside;
            for(int i=0;i<4;i++){
                var o=street13Officers[i];var rig=o.rig;
                string id=prefix+i+"-";
                rig.body.gameObject.SetActive(true);
                o.map=spot;o.heading=o.clock=o.phase=0;
                Street13Stand(o,0);
                var aim=rig.body.position+up*.95f;
                yield return Police28Shot(id+"front",aim+forward*3,aim,40);
                yield return Police28Shot(id+"side",aim-right*3,aim,40);
                yield return Police28Shot(id+"back",aim-forward*3,aim,40);
                var face=rig.head.position+forward*.1f+up*.045f;
                yield return Police28Shot(id+"face",face+forward,face,24);
                var badge=Vector3.Lerp(rig.pelvis.position,rig.head.position,.69f)-right*.08f+forward*.13f;
                yield return Police28Shot(id+"badge",badge+forward,badge,22);
                if(!night&&Valley.Has("-police28Views")){
                    // The pistol on the belt and in the hands, close up: one holster, one pistol. Not among the 74 pictures.
                    int counted=police28Shots;
                    var hip=rig.pelvis.position;
                    o.on=true;o.cop=i;street13Spawn=100;
                    yield return Police28Shot(id+"holster",hip+right*1.1f+forward*.5f+up*.1f,hip,34);
                    Police28Check(!o.guns27Drawn&&o.draw77==0,id+"pistol on the belt",$"draw={o.draw77:F2}");
                    for(float t=0;t<.6f;t+=Time.deltaTime){o.guns27Drawn=true;Street13Stand(o,0);yield return null;}
                    HoldCamera(aim+(right+forward).normalized*2.4f+up*.2f,aim,38);
                    for(int k=0;k<12;k++){o.guns27Drawn=true;Street13Stand(o,0);yield return null;}
                    float drawn=o.draw77;o.guns27Drawn=true;
                    yield return new WaitForEndOfFrame();
                    var view=CaptureView();
                    File.WriteAllBytes(Path.Combine(police28Folder,"police28-"+id+"drawn.png"),view.EncodeToPNG());Destroy(view);
                    for(float t=0;t<.8f;t+=Time.deltaTime){o.guns27Drawn=false;yield return null;}
                    ReleaseCamera();
                    Police28Check(drawn>.95f&&o.draw77==0,id+"draws and puts it back",$"drawn={drawn:F2} after={o.draw77:F2}");
                    o.on=false;Street13Stand(o,0);
                    police28Shots=counted;
                }
                rig.run.Apply(.17f);
                yield return Police28Shot(id+"running",aim+(right+forward).normalized*3,aim,42);

                // Let the real arrest clock run up to the photograph.
                StreetSetStars(2);street13Spawn=100;
                player=lastPose=spot+Vector2.down*1.15f;
                o.cop=i;o.on=true;o.arrest=0;
                yield return Police28Shot(id+"arrest",aim-right*3+forward*.6f,aim+forward*.6f,43);
                Police28Check(o.arrest>0,id+"arrest in progress");
                StreetSetStars(0);player=lastPose=aside;

                // Hold a patrol car on the lamp mark with both seats occupied.
                var c=street13Cops[i];
                StreetSetStars(2);street13Spawn=100;Collide16Drop(i);
                c.on=c.sent=true;c.map=spot;c.forward=Vector2.down;c.speed=0;c.route=null;
                Street13Place(c);
                yield return Police28Shot(id+"car",c.at+c.turn*new Vector3(-1.8f,1.45f,1.25f),c.at+up*1.13f,40);
                Police28Check(figures23.Any(g=>g!=null&&g.key==-100-i&&g.seat==Seat23.Driver&&
                    g.body==folk9Bodies+i&&Police28Uniform(g.rig)),id+"seated driver");
                StreetSetStars(0);

                o.on=true;rig.body.gameObject.SetActive(true);o.map=spot;
                Street13Stand(o,0);Street13Floor(o,right*2);
                if(Police28Check(o.rag!=null,id+"ragdoll")){
                    yield return Street13Wait(2);
                    var hips=rig.pelvis.position;
                    yield return Police28Shot(id+"down",hips+up*2.75f+forward*1.4f,hips,42);
                }
                Street13Dismiss(o);
            }
            for(int i=0;i<4;i++){
                var o=street13Officers[i];
                o.rig.body.gameObject.SetActive(true);
                o.map=spot+Vector2.right*((i-1.5f)*1.15f);o.heading=0;
                Street13Stand(o,0);
            }
            yield return Police28Shot(prefix+"row",centre+forward*6.5f,centre,34);
            foreach(var o in street13Officers)o.rig.body.gameObject.SetActive(false);
        }

        IEnumerator Police28Probe(){
            mute=true;page=0;testThrottle=false;castHeld.Clear();castTaps.Clear();
            police28Folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??TestFolder;
            Directory.CreateDirectory(police28Folder);
            for(int i=0;i<900&&(!Rag10On||built23<Police28Bodies||!street13On);i++)yield return null;
            if(!Police28Check(Rag10On&&built23==Police28Bodies&&street13On,"police, drivers and physics ready")){
                Application.Quit(3);yield break;
            }
            for(int i=0;i<4;i++)Police28Inspect(i);
            Police28Measure();
            frozenTraffic=hiddenTraffic=true;
            var road=data.Snap(new Vector2(-398,1500));
            yield return Police28Pursuit(road);
            if(!Application.isBatchMode){
                Place(road,0);walking=true;parked=road+Vector2.left*18;
                traffic.Clear();
                yield return Street13Wait(3);
                var lamp=nightRig?.lamps.Values.SelectMany(arr=>arr).Where(l=>l.height>6.5f)
                    .OrderBy(l=>(l.ground-GroundPoint(road)).sqrMagnitude)
                    .FirstOrDefault(l=>!town.Blocked(new Vector2(l.ground.x,-l.ground.z),.5f));
                if(Police28Check(lamp!=null,"street lamp")){
                    if(!Police28Check(Police28Stage(new Vector2(lamp.ground.x,-lamp.ground.z),out var mark),"open ground beside the lamp")){Application.Quit(3);yield break;}
                    yield return Police28Gallery(mark,false);
                    yield return Police28Gallery(mark,true);
                    Police28Check(lamp.lit>0&&police28Shots==74,$"lamp {lamp.lit:F2}, pictures {police28Shots}/74");
                    if(Valley.Has("-police28Views"))yield return Police28Traffic(road);
                }
            }
            Debug.Log($"AMHERST police28 finished, {police28Fails} failed");
            Application.Quit(police28Fails==0?0:3);
        }
    }
}
#endif
