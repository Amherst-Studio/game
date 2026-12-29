#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -height27Probe (with -amherstTest -detail): how tall the player and the townspeople are, the soles on the
// ground, the player at the wheel, and pictures to look at (AMHERST_SHOTS_DIR, or the run's own folder).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Height27Hero=1.78f,Height27HeroWithin=.01f,Height27Sole=.01f,Height27Rim=.03f;
        const float Height27Men=1.78f,Height27Women=1.65f,Height27Mean=.015f,Height27Least=1.50f,Height27Most=1.98f;
        const int Height27People=500;
        int height27Fails;
        float[] height27Made;
        string height27Folder;
        readonly List<Vector3> height27Points=new List<Vector3>(60000);
        Mesh height27Mesh;

        void Height27Line(bool pass,string what){
            if(!pass)height27Fails++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} height27 {what}");
        }
        static string Height27F(System.FormattableString s)=>System.FormattableString.Invariant(s);

        // Highest and lowest point of the skin as it stands this frame, hair left out.
        void Height27Span(Transform body,out Vector3 top,out Vector3 bottom){
            if(height27Mesh==null)height27Mesh=new Mesh();
            top=Vector3.down*1e5f;bottom=Vector3.up*1e5f;
            foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>()){
                if(!skin.enabled||skin.name.Contains("hair"))continue;
                skin.BakeMesh(height27Mesh,true);
                height27Mesh.GetVertices(height27Points);
                var pose=skin.transform.localToWorldMatrix;
                foreach(var point in height27Points){
                    var p=pose.MultiplyPoint3x4(point);
                    if(p.y>top.y)top=p;
                    if(p.y<bottom.y)bottom=p;
                }
            }
        }
        IEnumerator Height27Shot(string name){
            for(int i=0;i<12||town.Queued>0&&i<600;i++)yield return null;
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(height27Folder,name+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        IEnumerator Height27Look(string name,Vector3 eye,Vector3 aim,float fov){
            HoldCamera(eye,aim,fov);
            yield return Height27Shot(name);
        }
        IEnumerator Height27OnFoot(){
            yield return Folk9Start();
            ReleaseCamera();
            FolkClear();folkCheck=1e9f;anchorClock=1e9f;folkTarget=0;
            yield return Settle(60);
        }

        IEnumerator Height27Probe(){
            mute=true;
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            Directory.CreateDirectory(TestFolder);
            height27Folder=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(height27Folder))height27Folder=TestFolder;
            Directory.CreateDirectory(height27Folder);
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            yield return Settle(20);
            yield return Height27Standing();
            yield return Height27Walking();
            Height27Crowd();
            yield return Height27Seated();
            yield return Height27Pictures();
            ReleaseCamera();
            Time.captureDeltaTime=old;
            Debug.Log($"AMHERST height27 probe done, {height27Fails} failed");
        }
        IEnumerator Height27Standing(){
            yield return Height27OnFoot();
            var end=new WaitForEndOfFrame();
            float least=1e5f,most=-1e5f,sum=0,low=1e5f,high=-1e5f;int n=0;
            for(int i=0;i<90;i++){
                yield return end;
                if(i%3!=0)continue;
                Height27Span(activePerson.body,out var top,out var bottom);
                float crown=top.y-FootSurface(activePerson.pelvis.position),sole=bottom.y-FootSurface(bottom);
                least=Mathf.Min(least,crown);most=Mathf.Max(most,crown);sum+=crown;n++;
                low=Mathf.Min(low,sole);high=Mathf.Max(high,sole);
            }
            float mean=sum/n;
            Height27Line(Mathf.Abs(mean-Height27Hero)<=Height27HeroWithin,Height27F($"hero crown standing {mean:F3} m ({least:F3}..{most:F3}), wanted {Height27Hero:F2}"));
            Height27Line(low>=-Height27Sole&&high<=Height27Sole,Height27F($"hero soles standing {low:F3}..{high:F3} m from the ground"));
        }
        IEnumerator Height27Walking(){
            var end=new WaitForEndOfFrame();
            var soles=new List<float>(128);
            for(int i=0;i<120;i++){
                castHeld.Add(Key.W);
                yield return end;castHeld.Clear();
                if(i<30)continue;
                Height27Span(activePerson.body,out _,out var bottom);
                soles.Add(bottom.y-FootSurface(bottom));
            }
            Height27Line(Move10Active,"walking with Move10, as players do");
            soles.Sort();
            float median=soles[soles.Count/2],p5=soles[soles.Count/20],p95=soles[soles.Count*19/20];
            Height27Line(Mathf.Abs(median)<=Height27Sole,Height27F($"hero lower sole walking median {median:F3} m, 5% {p5:F3}, 95% {p95:F3}, lowest {soles[0]:F3}"));
        }
        // The crown of each townsperson's body as made, from the lowest point of the shoes.
        void Height27Crowd(){
            var people=people20.source.people;
            var made=height27Made=new float[people.Length];
            for(int i=0;i<people.Length;i++){
                var body=Instantiate(people[i].prefab,new Vector3(0,-500,0),Quaternion.identity);
                Height27Span(body.transform,out var top,out var bottom);
                made[i]=top.y-bottom.y;
                DestroyImmediate(body);
                Debug.Log(Height27F($"AMHERST height27 body {people[i].name} {made[i]:F3} m as made"));
            }
            FolkClear();folkCentre=FolkEye;
            var at=player+Direction(heading)*20;
            var sum=new float[2];var count=new int[2];var least=new[]{9f,9f};var most=new float[2];
            for(int n=0;n<Height27People;){
                int slot=FolkSlot();
                if(slot<0){FolkClear();continue;}
                var f=FolkMake(slot,at+new Vector2(slot%10,slot/10)*1.5f,0);
                int g=people[f.rig].female?1:0;
                float tall=made[f.rig]*f.scale;
                sum[g]+=tall;count[g]++;least[g]=Mathf.Min(least[g],tall);most[g]=Mathf.Max(most[g],tall);
                n++;
            }
            FolkClear();
            for(int g=0;g<2;g++){
                float mean=sum[g]/Mathf.Max(1,count[g]),wanted=g==0?Height27Men:Height27Women;
                Height27Line(Mathf.Abs(mean-wanted)<=Height27Mean&&least[g]>=Height27Least-.005f&&most[g]<=Height27Most,
                    Height27F($"{(g==0?"men":"women")} {count[g]} drawn: mean {mean:F3} m, {least[g]:F3}..{most[g]:F3}, wanted {wanted:F2} within {Height27Least:F2}..{Height27Most:F2}"));
            }
        }
        // At the wheel of the first car, the coupe and the GT: the wrists where the rim wants them, the head under the roof, the eyes over the wheel.
        IEnumerator Height27Seated(){
            yield return Height27OnFoot();
            walking=false;ChooseTraveler(0);Pose(1);
            var end=new WaitForEndOfFrame();
            for(int car27=0;car27<3;car27++){
                // Set, not switched with the key: that works only for a car the player owns.
                SelectOwn78(car27-1);
                yield return Settle(30);
                for(int who=0;who<Mathf.Min(3,travelers.Length);who++){
                    ChooseTraveler(who);
                    float worst=0,head=1e5f,eyes=1e5f;
                    for(int turn=-1;turn<=1;turn++){
                        float held=turn;
                        for(int i=0;i<20;i++){steering=held;yield return end;}
                        TravelerCabin(out _,out Vector3 wheel,out float radius,out _);
                        var rim=(Taken18?Quaternion.LookRotation(-Cars18.V(Body18.wheelAxis)):Quaternion.Euler(20,0,0))*Quaternion.AngleAxis(CabinSteer,Vector3.forward);
                        var frame=car.rotation*rim;
                        var rig=activePerson;
                        for(int k=0;k<2;k++){
                            var side=k==0?rig.left:rig.right;
                            var outwards=frame*Vector3.right*side.sign;
                            var direction=(frame*Vector3.forward-.11f*outwards).normalized;
                            var goal=car.TransformPoint(wheel)+outwards*radius+.026f*outwards-direction*((side.digits[2,0].position-side.wrist.position).magnitude-.01f);
                            worst=Mathf.Max(worst,(side.wrist.position-goal).magnitude);
                        }
                        Height27Span(rig.body,out var top,out _);
                        float roof=Taken18?Body18.roofInside:touring?1.14f:1.023f;
                        head=Mathf.Min(head,roof-car.InverseTransformPoint(top).y);
                        var eye=rig.left.eye?rig.left.eye.position:rig.head.position;
                        eyes=Mathf.Min(eyes,car.InverseTransformPoint(eye).y-(wheel.y+radius*Mathf.Cos(20*Mathf.Deg2Rad)));
                    }
                    steering=0;
                    string line=Height27F($"at the wheel, car {(FleetOwn78?"hatchback":touring?"coupe":"GT")}, traveler {who}: wrists {worst*100:F1} cm off their place on the rim, {head*100:F1} cm under the roof, eyes {eyes*100:F1} cm over the wheel, reach made up {reachMissing*100:F1} cm, seat raised {sightMissing*100:F1} cm");
                    if(who==0)Height27Line(worst<=Height27Rim&&head>0&&eyes>0,line);
                    else Debug.Log("AMHERST height27 "+line);
                }
                ChooseTraveler(0);
                yield return Settle(10);
                yield return Height27Look("hands-"+car27,car.TransformPoint(new Vector3(.5f,1.12f,.62f)),car.TransformPoint(new Vector3(-.34f,.86f,.3f)),72);
                yield return Height27Look("wheel-"+car27,car.TransformPoint(new Vector3(-2.3f,1.25f,1.3f)),car.TransformPoint(new Vector3(-.15f,.7f,.3f)),42);
                ReleaseCamera();
            }
            SelectOwn78(-1);
            yield return Settle(10);
        }
        float Height27Tall(int rig)=>Stature27.Of(people20.source.people[rig].name);
        IEnumerator Height27Pictures(){
            yield return Height27OnFoot();
            // Beside two townsmen and a townswoman, each at the crowd's middle size.
            var face=bodyAngle;
            var ahead=Direction(face);var right=new Vector2(-ahead.y,ahead.x);
            folkCentre=FolkEye;
            var people=people20.source.people;
            int women=0,men=0,shown=0;
            for(int rig=0;rig<people.Length&&shown<3;rig++){
                if(people[rig].female){if(women++>0)continue;}
                else if(men++>1)continue;
                var p=player+right*(shown==0?-.9f:shown==1?.9f:1.8f);
                var f=FolkMake(shown,p,face);
                f.rig=rig;f.look=0;f.wear=0;f.state=FolkState.Standing;f.act=Doing.Bus;f.clock=1e6f;f.pace=0;f.face=p+ahead;
                f.scale=f.wide=Height27Tall(rig);f.jogger=false;f.lead=-1;f.pinned=true;
                shown++;
            }
            folkTarget=shown;
            var front=player+ahead*5.2f+right*.45f;
            yield return Height27Look("beside-townspeople",data.World(front,1.25f),data.World(player+right*.45f,.95f),40);
            // As the game stands them, against the body as made.
            var end=new WaitForEndOfFrame();
            yield return end;
            for(int k=0;k<shown;k++){
                var f=folks[k];
                if(!f.alive||f.near<0)continue;
                Height27Span(folkPool[f.near].body,out var top,out var bottom);
                float ground=data.Height(f.map)+folkWalks.Lift(f.map);
                Debug.Log(Height27F($"AMHERST height27 standing {people[f.rig].name}: {top.y-ground:F3} m, soles {bottom.y-ground:F3}, made times scale {height27Made[f.rig]*f.scale:F3}"));
            }
            FolkClear();folkTarget=0;
            // Beside the car: door handle and roof.
            var at=player+right*1.7f;
            parked=at;parkedHeading=face;Pose(1);
            yield return Settle(10);
            yield return Height27Look("beside-car",data.World(player+ahead*3.4f-right*1.6f,1.35f),data.World(player+right*.9f,.85f),46);
            // The game's own camera.
            ReleaseCamera();
            for(int i=0;i<60;i++)yield return null;
            yield return Height27Shot("behind");
            // The phone in the hand.
            Raise14();
            for(int i=0;i<45;i++)yield return null;
            yield return Height27Look("phone",data.World(player+ahead*1.5f+right*1.1f,1.6f),data.World(player,1.28f),40);
            Lower14();
            for(int i=0;i<30;i++)yield return null;
            // On the motorcycle.
            ReleaseCamera();
            var stand=player-right*1.2f;
            TriumphParkAt(stand,face);
            TriumphMount();
            for(int i=0;i<60;i++)yield return null;
            var bike=player;
            yield return Height27Look("motorcycle",data.World(bike+right*3.2f+ahead*.6f,1.2f),data.World(bike,.8f),40);
            ReleaseCamera();
        }
    }
}
#endif
