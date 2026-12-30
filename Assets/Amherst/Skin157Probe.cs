#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool skin157Passed;
        bool heads160Audit,heads160Missing,heads160Passed;
        int heads160Baked,still163Dressed,still163Split;
        bool still163Reported;

        bool Still163OnScreen(Vector3 head){
            var v=lens.WorldToViewportPoint(head);
            return v.z>=lens.nearClipPlane&&v.z<=lens.farClipPlane&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1;
        }

        void Still163Baked(Folk f,int frame,Vector3 head,bool dressed,bool split,Mesh body,Mesh face,bool drawn){
            if(!Still163OnScreen(head))return;
            heads160Baked++;
            if(split)still163Split++;
            else if(dressed)still163Dressed++;
            if(!drawn)Still163Miss(f,split?"split":dressed?"dressed":"baked",head,body,face,frame);
        }

        void Still163Miss(Folk f,string kind,Vector3 head,Mesh body,Mesh face,int pose=-1){
            heads160Missing=true;
            if(still163Reported)return;
            still163Reported=true;
            string Describe(Mesh m)=>m?$"{m.name} ({m.vertexCount} vertices, {m.subMeshCount} submeshes)":"none";
            Debug.Log($"heads160 missing person {f.id} rig {f.rig} kind {kind} pose {pose} distance {Vector3.Distance(head,lens.transform.position):F2} m body {Describe(body)} head {Describe(face)}");
        }

        IEnumerator Heads160Probe(){
            double limit=Time.realtimeSinceStartupAsDouble+120;
            while((!ready||!folkReady)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
            Require(ready&&folkReady&&!Valley.Headless,"heads160 needs a rendered crowd");
            Talk16ProbeTakeControl();
            testing=true;
            Valley.RequestHour(14,true);
            var center=new Vector2(-389.5f,1575);
            Talk16ProbeStand(center,0);
            var end=new WaitForEndOfFrame();
            int frames=0,missing=0,near=0,baked=0,minimum=int.MaxValue;
            still163Reported=false;
            still163Dressed=still163Split=0;
            try{
                var eye=data.World(center,1.7f+town.WalkLift(center));
                HoldCamera(eye,eye+Vector3.forward,78);
                limit=Time.realtimeSinceStartupAsDouble+45;
                while((folkAlive<40||town.Queued>0)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
                Require(folkAlive>=40,"heads160 fewer than 40 townspeople");
                double start=Time.timeAsDouble;
                heads160Audit=true;
                do{
                    heads160Missing=false;heads160Baked=0;
                    var turn=Quaternion.Euler(3,(float)(Time.timeAsDouble-start)*18,0);
                    HoldCamera(eye,eye+turn*Vector3.forward,78);
                    yield return end;
                    minimum=Mathf.Min(minimum,folkAlive);
                    for(int i=0;i<folkPool.Length;i++){
                        int slot=folkPoolUser[i];
                        if(slot<0)continue;
                        var f=folks[slot];
                        var rig=folkPool[i];
                        // Hidden drivers belong to figures23, outside the pedestrian pool.
                        if(!f.alive||f.near!=i||!Still163OnScreen(rig.head.position))continue;
                        near++;
                        var skin=rig.person.skin;
                        var mesh=skin?skin.sharedMesh:null;
                        var material=skin?skin.sharedMaterial:null;
                        if(!skin||!skin.enabled||skin.forceRenderingOff||!skin.gameObject.activeInHierarchy||
                            skin.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly||
                            !mesh||mesh.vertexCount==0||mesh.subMeshCount==0||mesh.GetIndexCount(0)==0||
                            !material||!material.shader||!material.shader.isSupported||
                            skin.bounds.SqrDistance(rig.head.position)>.04f){
                            var mid=rig.person.mid;
                            Still163Miss(f,"near",rig.head.position,mid&&mid.enabled?mid.sharedMesh:mesh,mesh);
                        }
                    }
                    baked+=heads160Baked;
                    if(heads160Missing&&missing++==0){
                        string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
                        if(string.IsNullOrWhiteSpace(folder))folder=TestFolder;
                        Directory.CreateDirectory(folder);
                        Course18Save(folder,"heads160-missing");
                    }
                    frames++;
                }while(Time.timeAsDouble-start<20);
                Debug.Log($"heads160 20 s minimum crowd {minimum}, near {near}, baked {baked}, missing frames {missing}/{frames}, plain {baked-still163Dressed-still163Split}, dressed {still163Dressed}, split {still163Split}");
                Require(minimum>=40&&near>0&&baked>0&&missing==0,"heads160 crowd coverage or missing head");
                heads160Passed=true;
                Debug.Log("PROBE PASS heads160");
            }finally{heads160Audit=false;ReleaseCamera();}
        }

        // Read the imported maps through the GPU. Compression and streaming affect the samples.
        static Color Skin157Sample(Material m,string slot,float u,float v){
            var map=m.GetTexture(slot);
            if(!map)return Color.white;
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1,1,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            var read=new Texture2D(1,1,TextureFormat.RGBAHalf,false,true);
            try{
                Graphics.Blit(map,rt,Vector2.zero,new Vector2(u,v));
                RenderTexture.active=rt;
                read.ReadPixels(new Rect(0,0,1,1),0,0,false);
                return read.GetPixel(0,0);
            }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Destroy(read);}
        }

        void Skin157Report(CastRig rig){
            var parts=rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Material Find(string name){
                foreach(var part in parts)foreach(var mat in part.sharedMaterials)
                    if(mat&&mat.name.Equals(name,StringComparison.OrdinalIgnoreCase))return mat;
                throw new InvalidOperationException("skin157 missing "+name);
            }
            void Log(string label,Color c,float smooth){
                Debug.Log($"skin157 {label} linear albedo ({c.r:F4}, {c.g:F4}, {c.b:F4}) estimated frontal perceptual roughness {1-smooth:F3}");
            }
            var head=Find("head");
            void Skin(string label,float u,float v,float surface,float warmth){
                var c=Skin157Sample(head,"_BaseMap",u,v)*head.GetColor("_BaseColor").linear;
                float gloss=Skin157Sample(head,"_MaskMap",u,v).a*head.GetFloat("_Smoothness");
                Log(label,c*new Color(1+.115f*warmth,1-.035f*warmth,1-.043f*warmth),.3f*gloss+.7f*surface);
            }
            Skin("forehead",.5f,.764f,.54f,0);
            Skin("cheek",.645f,.53f,.36f,.32f);
            var eye=Find("headeyeL");
            var white=Skin157Sample(eye,"_BaseMap",.72f,.5f)*eye.GetColor("_BaseColor").linear;
            float L(Color c)=>Vector3.Dot(new Vector3(c.r,c.g,c.b),new Vector3(.2126f,.7152f,.0722f));
            Log("eye white",white*(1-.12f*Mathf.Clamp01(2*L(white))),.82f);
            var hair=Find("hair");
            var tone=hair.GetColor("_BaseColor").linear;
            var strand=Skin157Sample(hair,"_BaseMap",.5f,.76f);
            float grain=Mathf.Clamp(L(strand)/Mathf.Max(.0001f,tone.a),.35f,2);
            Log("hair",tone*Mathf.Lerp(1,grain,.58f),.29f+.15f*(grain-.35f)/1.65f);
            var coat=Find("coat");
            Log("cloth",Skin157Sample(coat,"_BaseMap",.5f,.5f)*coat.GetColor("_BaseColor").linear,
                Skin157Sample(coat,"_MetallicGlossMap",.5f,.5f).a*coat.GetFloat("_Smoothness"));
        }

        // Look past the subject to pavement, with room for the edges of the shot.
        bool Still163Street(Vector2 p,Vector2 front,float width){
            var behind=new Vector3(-front.x,0,front.y);
            var face=data.World(p,1.65f+town.WalkLift(p));
            var edge=Vector3.Cross(Vector3.up,behind)*width;
            for(int meters=12;meters>=6;meters-=2){
                if(!FolkOnRoad(p-front*meters))continue;
                var far=face+behind*meters;
                return ClearTalk32(face,far)&&ClearTalk32(face-edge,far-edge)&&ClearTalk32(face+edge,far+edge);
            }
            return false;
        }

        IEnumerator Skin157Probe(){
            double limit=Time.realtimeSinceStartupAsDouble+120;
            while((!ready||!folkReady)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
            Require(ready&&folkReady&&!Valley.Headless,"skin157 needs the rendered cast");
            Talk16ProbeTakeControl();
            testing=trafficNone=true;
            if(traveler!=0)ChooseTraveler(0);
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            var old=auditTarget;
            var previous=lens.targetTexture;
            var rt=TestPicture(1280,720);
            var photo=new Texture2D(1280,720,TextureFormat.RGB24,false);
            var stage=new GameObject("Skin157 portraits");
            var end=new WaitForEndOfFrame();
            int shots=0;
            void Save(string name){
                File.WriteAllBytes(Path.Combine(dir,"skin157-"+name+".png"),photo.EncodeToPNG());
                shots++;
            }
            IEnumerator Settle(){
                int quiet=0;
                double until=Time.realtimeSinceStartupAsDouble+45;
                while(quiet<24&&Time.realtimeSinceStartupAsDouble<until){
                    yield return null;
                    quiet=town.Queued==0?quiet+1:0;
                }
                Require(quiet==24,"skin157 stream timeout");
            }
            IEnumerator Frame(Vector3 at,Vector3 aim,float fov){
                Require(ClearTalk32(aim,at),"skin157 obstructed portrait");
                HoldCamera(at,aim,fov);CutHistory();
                for(int i=0;i<14;i++)yield return end;
                Require(Vector3.Distance(lens.transform.position,at)<.05f,"skin157 camera moved");
                ReadPicture(rt,photo);
            }
            var center=new Vector2(-389.5f,1568);
            try{
                lens.targetTexture=auditTarget=rt;
                Valley.RequestHour(15,true);
                Talk16ProbeStand(center,0);
                yield return Settle();
                var sun=-RenderSettings.sun.transform.forward;
                var toward=Night148Map(sun).normalized;
                town.NearObstacles(center,70,slideWalls,slidePosts);
                bool Walk(Vector2 p)=>folkWalks.Kind(p)==FolkWalks.Walk&&!town.InBuilding(p)&&!town.Blocked(p,.42f);
                Vector3 Axis(Vector2 d)=>new Vector3(d.x,0,-d.y);
                bool Clear(Vector3 a,Vector3 b){
                    var edge=Vector3.Cross(Vector3.up,(b-a).normalized)*.23f;
                    return ClearTalk32(a,b)&&ClearTalk32(a-edge,b-edge)&&ClearTalk32(a+edge,b+edge);
                }
                bool Lane(Vector2 p,Vector2 d,bool group){
                    if(town.InBuilding(p+d*4)||!Still163Street(p,d,group?1.2f:.65f))return false;
                    var face=data.World(p,1.65f+town.WalkLift(p));
                    if(!Clear(face,face+Axis(d)*4.25f))return false;
                    if(!group)return true;
                    var side=new Vector2(-d.y,d.x)*.65f;
                    for(int sign=-1;sign<=1;sign+=2){
                        var mark=p+side*sign;
                        var at=face+Axis(side)*sign;
                        if(!Walk(mark)||!Clear(at,face+Axis(d)*2)||town.Guns27Built(at,sun,0,60)<60||
                            !ClearTalk32(at,at+(at-face-Axis(d)*2).normalized*7))return false;
                    }
                    return true;
                }
                (Vector2,Vector2) Site(bool shade){
                    for(int k=1;k<=48;k++)for(int j=0;j<48;j++){
                        var p=center+Direction(j*Mathf.PI/24)*k;
                        if(!Walk(p))continue;
                        var face=data.World(p,1.65f+town.WalkLift(p));
                        if((town.Guns27Built(face,sun,0,60)<60)!=shade)continue;
                        for(int a=0;a<=14;a++){
                            float offset=((a+1)/2)*(a%2==0?1:-1)*Mathf.PI/18;
                            var d=Direction(Heading(shade?-toward:toward)+offset);
                            if(Lane(p,d,!shade))return (p,d);
                        }
                    }
                    throw new InvalidOperationException("skin157 missing clear sidewalk, shade="+shade);
                }
                var (lit,front)=Site(false);
                var (shadow,back)=Site(true);
                foreach(string label in new[]{"sun","shade","lamp"}){
                    var at=label=="shade"?shadow:lit;
                    var look=label=="shade"?back:front;
                    NightRig.Lamp pole=null;
                    if(label=="lamp"){
                        Valley.RequestHour(22.5f,true);
                        yield return Settle();
                        bool found=false;
                        float best=45*45;
                        foreach(var cell in nightRig.lamps)foreach(var candidate in cell.Value){
                            var basePoint=Night148Map(candidate.ground);
                            float range=(basePoint-center).sqrMagnitude;
                            if(range>=best||candidate.lit<=0)continue;
                            for(int a=0;a<36;a++){
                                var radial=Direction(a*Mathf.PI/18);
                                var mark=basePoint-radial*1.8f;
                                if(!Walk(mark))continue;
                                for(int b=-1;b<=1;b+=2){
                                    var dirLamp=Direction(Heading(radial)+b*.83f);
                                    if(!Lane(mark,dirLamp,false))continue;
                                    look=dirLamp;at=mark;pole=candidate;best=range;found=true;
                                    break;
                                }
                                if(pole==candidate)break;
                            }
                        }
                        Require(found,"skin157 no clear lamp sidewalk");
                    }
                    Talk16ProbeStand(at,Heading(look));
                    yield return Settle();
                    foreach(float distance in new[]{1.6f,4f}){
                        var aim=Break61Mouth(activePerson,out _)+Vector3.up*.05f;
                        var forward=Axis(look);
                        Require(Clear(aim,aim+forward*distance),"skin157 obstructed "+label);
                        yield return Frame(aim+forward*distance,aim,19);
                        if(pole!=null)Require(pole.lit>0,"skin157 lamp unlit");
                        Save(label+(distance<2?"-near":"-four"));
                        if(distance<2)yield return Heads160Motion(label);
                    }
                    if(label!="sun")continue;
                    Skin157Report(activePerson);
                    var side=new Vector2(-front.y,front.x);
                    Talk16ProbeStand(lit,Heading(side));
                    yield return Settle();
                    var crown=activePerson.head.position+Vector3.up*.092f;
                    yield return Frame(crown+Axis(front)*1.6f,crown,14);
                    Save("hair");
                    var axis=-Axis(front);
                    var camera=data.World(lit,1.65f+town.WalkLift(lit))-axis*2;
                    Talk16ProbeStand(lit+front*4,Heading(front));
                    yield return Settle();
                    string[] names={"Grace","Jorge","Omari"};
                    for(int i=0;i<3;i++){
                        int index=Array.FindIndex(folk9Prefabs,p=>p.name==names[i]);
                        Require(index>=0,"skin157 missing "+names[i]);
                        var actor=new CastRig(folk9Prefabs[index],stage.transform,index);
                        var ray=Quaternion.AngleAxis((i-1)*18,Vector3.up)*axis;
                        Require(Clear(camera+ray*2,camera),"skin157 blocked lineup");
                        actor.body.SetPositionAndRotation(camera+ray*2-Vector3.up*1.65f,Quaternion.LookRotation(-ray));
                        actor.body.gameObject.SetActive(true);
                        actor.idle.Apply(.2f);
                        actor.body.position+=camera+ray*2-(Break61Mouth(actor,out _)+Vector3.up*.05f);
                    }
                    yield return Frame(camera,camera+axis,30);
                    Save("town");
                    stage.SetActive(false);
                }
                Require(shots==8,"skin157 missing portrait");
                skin157Passed=true;
                Debug.Log("PROBE PASS skin157 eight frames");
            }finally{
                ReleaseCamera();
                lens.targetTexture=previous;auditTarget=old;
                Destroy(stage);Destroy(photo);rt.Release();Destroy(rt);
            }
        }
    }
}
#endif
