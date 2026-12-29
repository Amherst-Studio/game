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
        int height27Fails;
        float[] height27Made;
        string height27Folder;
        readonly List<Vector3> height27Points=new List<Vector3>(60000);
        readonly List<SkinnedMeshRenderer> height124Skins=new();
        readonly List<int> height124Indices=new();
        Transform height124Body;
        float? height124Angle;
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
            if(height124Body!=body){
                height124Body=body;
                body.GetComponentsInChildren(false,height124Skins);
                height124Skins.RemoveAll(s=>s.name.Contains("hair"));
            }
            foreach(var skin in height124Skins){
                if(!skin.enabled)continue;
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
            Destroy(height27Mesh);
            ReleaseCamera();
            Time.captureDeltaTime=old;
            Debug.Log($"AMHERST height27 probe done, {height27Fails} failed");
        }
        IEnumerator Height27Standing(){
            yield return Height27OnFoot();
            var end=new WaitForEndOfFrame();
            float least=1e5f,most=-1e5f,sum=0,low=1e5f,high=-1e5f;int n=0;
            float bone=0,groundDelta=0;
            for(int i=0;i<90;i++){
                yield return end;
                if(i%3!=0)continue;
                Height27Span(activePerson.body,out var top,out var bottom);
                float crown=top.y-FootSurface(activePerson.pelvis.position),sole=bottom.y-FootSurface(bottom);
                least=Mathf.Min(least,crown);most=Mathf.Max(most,crown);sum+=crown;n++;
                if(sole<low){
                    low=sole;
                    bone=Mathf.Min(TravelerSole(true),TravelerSole(false));
                    groundDelta=FootSurface(bottom)-Move10Base(new Vector2(bottom.x,-bottom.z));
                }
                high=Mathf.Max(high,sole);
            }
            float mean=sum/n;
            Height27Line(Mathf.Abs(mean-Height27Hero)<=Height27HeroWithin,Height27F($"hero crown standing {mean:F3} m ({least:F3}..{most:F3}), wanted {Height27Hero:F2}"));
            Height27Line(low>=-Height27Sole&&high<=Height27Sole,Height27F($"hero soles standing {low:F3}..{high:F3} m from the ground, at lowest mesh point bone estimate {bone:F4} m, ground minus Move10 {groundDelta:F4} m"));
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
            var sum=new double[2];var count=new int[2];var least=new[]{9f,9f};var most=new float[2];
            // Keep one of each look per block. Clearing the whole pool would restart the height seed.
            int block=people.Length*FolkLooks.PerRig;
            folkSerial=0;
            for(int batch=0;batch<200;batch++){
                for(int slot=0;slot<block;slot++){
                    var f=FolkMake(slot,at+new Vector2(slot%10,slot/10)*1.5f,0);
                    int g=people[f.rig].female?1:0;
                    float tall=made[f.rig]*f.scale;
                    sum[g]+=tall;count[g]++;least[g]=Mathf.Min(least[g],tall);most[g]=Mathf.Max(most[g],tall);
                }
                for(int slot=0;slot<block;slot++)FolkRemove(slot);
            }
            FolkClear();
            for(int g=0;g<2;g++){
                float mean=(float)(sum[g]/Mathf.Max(1,count[g])),wanted=g==0?Height27Men:Height27Women;
                Height27Line(Mathf.Abs(mean-wanted)<=Height27Mean&&least[g]>=Height27Least-.005f&&most[g]<=Height27Most,
                    Height27F($"{(g==0?"men":"women")} {count[g]} drawn: mean {mean:F3} m, {least[g]:F3}..{most[g]:F3}, wanted {wanted:F2} within {Height27Least:F2}..{Height27Most:F2}"));
            }
        }
        // A vertex alone can miss a sloping face, two crossing edges or a cut through the frame.
        readonly struct Height124Face {
            internal readonly Vector3 a,b,c,min,max;
            internal Height124Face(Vector3 a,Vector3 b,Vector3 c){
                this.a=a;this.b=b;this.c=c;
                min=Vector3.Min(a,Vector3.Min(b,c));max=Vector3.Max(a,Vector3.Max(b,c));
            }
            static float Edges(Vector3 p,Vector3 q,Vector3 a,Vector3 b){
                Vector3 u=q-p,v=b-a,w=p-a;
                float uu=u.sqrMagnitude,vv=v.sqrMagnitude,uv=Vector3.Dot(u,v),uw=Vector3.Dot(u,w),vw=Vector3.Dot(v,w);
                float det=uu*vv-uv*uv;
                float s=det>0?Mathf.Clamp01((uv*vw-vv*uw)/det):0;
                float t=vv>0?Mathf.Clamp01((uv*s+vw)/vv):0;
                if(uu>0)s=Mathf.Clamp01((uv*t-uw)/uu);
                return (w+s*u-t*v).sqrMagnitude;
            }
            float ToFace(Vector3 p,Vector3 q,Vector3 n){
                float x=Vector3.Dot(p-a,n),y=Vector3.Dot(q-a,n);
                if(x*y<0){p+=(q-p)*(x/(x-y));x=0;}
                if(Vector3.Dot(Vector3.Cross(b-a,p-a),n)<0||Vector3.Dot(Vector3.Cross(c-b,p-b),n)<0||
                   Vector3.Dot(Vector3.Cross(a-c,p-c),n)<0)return float.PositiveInfinity;
                return x*x/n.sqrMagnitude;
            }
            float Faces(in Height124Face other){
                var n=Vector3.Cross(b-a,c-a);
                if(n.sqrMagnitude==0)return float.PositiveInfinity;
                return Mathf.Min(ToFace(other.a,other.b,n),Mathf.Min(ToFace(other.b,other.c,n),ToFace(other.c,other.a,n)));
            }
            float ToEdges(Vector3 p,Vector3 q)=>Mathf.Min(Edges(p,q,a,b),Mathf.Min(Edges(p,q,b,c),Edges(p,q,c,a)));
            internal float DistanceSquared(in Height124Face other){
                float d=Mathf.Min(Faces(other),other.Faces(this));
                d=Mathf.Min(d,ToEdges(other.a,other.b));
                return Mathf.Min(d,Mathf.Min(ToEdges(other.b,other.c),ToEdges(other.c,other.a)));
            }
        }
        // GarageBody discards the CPU copy after upload. Read the same parts once, in car space.
        IEnumerator Height124Frame(List<Height124Face> frame){
            foreach(var part in ImportMesh.Read("Afterhours/Cars/Coupe")){
                // Only fixed trim above the dash on the driver's side. Part 9 is glass.
                if(part.id<100&&part.id!=9&&part.mesh.bounds.max.y>.94f){
                    part.mesh.GetVertices(height27Points);
                    part.mesh.GetTriangles(height124Indices,0);
                    for(int i=0;i<height124Indices.Count;i+=3){
                        var f=Height124Triangle(i);
                        if(f.max.y>.94f&&f.max.z>.10f&&f.min.z<.85f&&f.min.x<-.06f)frame.Add(f);
                    }
                }
                Destroy(part.mesh);
                yield return null;
            }
            frame.Sort((a,b)=>a.min.z.CompareTo(b.min.z));
        }
        Height124Face Height124Triangle(int i)=>new(height27Points[height124Indices[i]],height27Points[height124Indices[i+1]],height27Points[height124Indices[i+2]]);
        float Height124Gap(List<Height124Face> frame,CastRig rig,float best){
            float limit=best*best;
            float neck=car.InverseTransformPoint(rig.named["Bip01 Neck"].position).y;
            var head=car.InverseTransformPoint(rig.head.position);
            foreach(var skin in height124Skins){
                if(!skin.enabled)continue;
                skin.BakeMesh(height27Mesh,true);
                height27Mesh.GetVertices(height27Points);
                var pose=car.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                for(int i=0;i<height27Points.Count;i++)height27Points[i]=pose.MultiplyPoint3x4(height27Points[i]);
                for(int sub=0;sub<height27Mesh.subMeshCount;sub++){
                    height27Mesh.GetTriangles(height124Indices,sub);
                    for(int i=0;i<height124Indices.Count;i+=3){
                        var h=Height124Triangle(i);
                        // A hand on the high side of the rim can also be above the neck.
                        if(h.max.y<neck||h.min.z>head.z+.20f||h.max.z<head.z-.20f||
                           h.min.x>head.x+.18f||h.max.x<head.x-.18f)continue;
                        foreach(var f in frame){
                            if(f.min.z>h.max.z+best)break;
                            var delta=Vector3.Max(Vector3.zero,Vector3.Max(f.min-h.max,h.min-f.max));
                            if(delta.sqrMagnitude>=limit)continue;
                            float d=h.DistanceSquared(f);
                            if(d<limit){limit=d;best=Mathf.Sqrt(d);}
                        }
                    }
                }
            }
            return best;
        }

        // At the wheel of the first car, the coupe and the GT.
        IEnumerator Height27Seated(){
            yield return Height27OnFoot();
            walking=false;ChooseTraveler(0);Pose(1);
            var end=new WaitForEndOfFrame();
            var frame124=new List<Height124Face>();
            var side124=new Texture2D(auditTarget.width,auditTarget.height,TextureFormat.RGB24,false);
            Height27Line(travelers.Length>=3,"three drivers available");
            for(int car27=0;car27<3;car27++){
                // Set, not switched with the key: that works only for a car the player owns.
                SelectOwn78(car27-1);
                if(touring){
                    yield return Height124Frame(frame124);
                    HoldCamera(car.TransformPoint(new Vector3(-1.7f,1.12f,.24f)),car.TransformPoint(new Vector3(-.355f,1.01f,.24f)),32);
                }
                yield return Settle(30);
                for(int who=0;who<Mathf.Min(3,travelers.Length);who++){
                    ChooseTraveler(who);
                    // The first second still moves the seat. Wait for the next fully posed frame.
                    do{yield return end;}while(Valley.Time<=reachUntil);
                    var rig=activePerson;
                    if(touring){
                        height124Body=null; // Include the hair at the windshield.
                        rig.body.GetComponentsInChildren(false,height124Skins);
                    }
                    TravelerCabin(out _,out Vector3 wheel,out float radius,out _);
                    float worst=0,head=float.PositiveInfinity,eyes=1e5f;
                    int closest=0;
                    for(int angle=-66;angle<=66;angle++){
                        height124Angle=angle;steering=-angle/66f;
                        yield return end;
                        var rim=(Taken18?Quaternion.LookRotation(-Cars18.V(Body18.wheelAxis)):Quaternion.Euler(20,0,0))*Quaternion.AngleAxis(CabinSteer,Vector3.forward);
                        var frame=car.rotation*rim;
                        for(int k=0;k<2;k++){
                            var side=k==0?rig.left:rig.right;
                            var outwards=frame*Vector3.right*side.sign;
                            var direction=(frame*Vector3.forward-.11f*outwards).normalized;
                            var goal=car.TransformPoint(wheel)+outwards*radius+.026f*outwards-direction*((side.digits[2,0].position-side.wrist.position).magnitude-.01f);
                            worst=Mathf.Max(worst,(side.wrist.position-goal).magnitude);
                        }
                        if(touring){
                            float gap=Height124Gap(frame124,rig,head);
                            if(gap<head){
                                head=gap;closest=angle;
                                // Keep the measured frame. Replaying the angle would change the driver's idle pose.
                                var saved=RenderTexture.active;
                                RenderTexture.active=auditTarget;
                                side124.ReadPixels(new Rect(0,0,side124.width,side124.height),0,0,false);
                                RenderTexture.active=saved;
                            }
                        }else{
                            Height27Span(rig.body,out var top,out _);
                            head=Mathf.Min(head,(Taken18?Body18.roofInside:1.023f)-car.InverseTransformPoint(top).y);
                        }
                        var eye=rig.left.eye?rig.left.eye.position:rig.head.position;
                        eyes=Mathf.Min(eyes,car.InverseTransformPoint(eye).y-(wheel.y+radius*Mathf.Cos(20*Mathf.Deg2Rad)));
                    }
                    height124Angle=null;steering=0;
                    if(touring&&!float.IsInfinity(head))
                        File.WriteAllBytes(Path.Combine(height27Folder,$"coupe-side-{who}.png"),side124.EncodeToPNG());
                    string clearance=touring?$"from the frame at {closest} degrees":"under the roof";
                    string line=Height27F($"at the wheel, car {(FleetOwn78?"hatchback":touring?"coupe":"GT")}, traveler {who}: wrists {worst*100:F1} cm off their place on the rim, {head*100:F2} cm {clearance}, eyes {eyes*100:F1} cm over the wheel, reach made up {reachMissing*100:F1} cm, seat raised {sightMissing*100:F1} cm");
                    Height27Line(worst<=Height27Rim&&head>0&&!float.IsInfinity(head)&&eyes>0,line);
                }
                ChooseTraveler(0);
                yield return Settle(10);
                yield return Height27Look("hands-"+car27,car.TransformPoint(new Vector3(.5f,1.12f,.62f)),car.TransformPoint(new Vector3(-.34f,.86f,.3f)),72);
                yield return Height27Look("wheel-"+car27,car.TransformPoint(new Vector3(-2.3f,1.25f,1.3f)),car.TransformPoint(new Vector3(-.15f,.7f,.3f)),42);
                ReleaseCamera();
            }
            Destroy(side124);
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
