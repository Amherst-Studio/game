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
            int fps=Time.captureFramerate;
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
                // Check the whole camera path as well as the ray from the face to the sun.
                (Vector2,Vector2) Site(bool shade){
                    for(int k=1;k<=24;k++)for(int j=0;j<24;j++){
                        var p=center+Direction(j*Mathf.PI/12)*k;
                        if(town.Blocked(p,.45f))continue;
                        var face=data.World(p,1.65f+town.WalkLift(p));
                        if((town.Guns27Built(face,sun,0,42)<42)!=shade)continue;
                        var dir=shade?-toward:toward;
                        if(town.CameraRange(p,dir,4.4f,true)>=4.3f)return (p,dir);
                    }
                    throw new InvalidOperationException("skin157 missing portrait site");
                }
                var (lit,front)=Site(false);
                var (shadow,back)=Site(true);
                Color[] hair=null;
                foreach(string label in new[]{"sun","shade","lamp"}){
                    var at=label=="shade"?shadow:lit;
                    var look=label=="shade"?back:front;
                    NightRig.Lamp pole=null;
                    if(label=="lamp"){
                        Valley.RequestHour(22.5f,true);
                        pole=Night148Nearest(center,1,100);
                        Require(pole!=null,"skin157 no lamp");
                        var basePoint=Night148Map(pole.ground);
                        look=(basePoint-center).normalized;
                        at=basePoint-look*1.6f;
                    }
                    Talk16ProbeStand(at,Heading(look));
                    yield return Settle();
                    foreach(float distance in new[]{1.6f,4f}){
                        var aim=Break61Mouth(activePerson,out var forward)+Vector3.up*.05f;
                        yield return Frame(aim+forward*distance,aim,19);
                        if(pole!=null)Require(pole.lit>0,"skin157 lamp unlit");
                        Save(label+(distance<2?"-near":"-four"));
                    }
                    if(label!="sun")continue;
                    Skin157Report(activePerson);
                    var side=new Vector2(-front.y,front.x);
                    Talk16ProbeStand(lit,Heading(side));
                    yield return Settle();
                    var crown=activePerson.head.position+Vector3.up*.092f;
                    yield return Frame(crown-new Vector3(front.x,0,-front.y)*1.6f,crown,14);
                    hair=photo.GetPixels(320,0,640,720);
                    // Keep the player behind the camera so the head fade cannot cover the lineup.
                    var camera=data.World(lit,1.65f+town.WalkLift(lit));
                    var axis=new Vector3(front.x,0,-front.y);
                    Talk16ProbeStand(lit-front*2,Heading(front));
                    yield return Settle();
                    string[] names={"Grace","Jorge","Omari"};
                    for(int i=0;i<3;i++){
                        int index=Array.FindIndex(folk9Prefabs,p=>p.name==names[i]);
                        Require(index>=0,"skin157 missing "+names[i]);
                        var actor=new CastRig(folk9Prefabs[index],stage.transform,index);
                        var ray=Quaternion.AngleAxis((i-1)*18,Vector3.up)*axis;
                        actor.body.SetPositionAndRotation(camera+ray*2-Vector3.up*1.65f,Quaternion.LookRotation(-ray));
                        actor.body.gameObject.SetActive(true);
                        actor.idle.Apply(.2f);
                        actor.body.position+=camera+ray*2-(Break61Mouth(actor,out _)+Vector3.up*.05f);
                    }
                    yield return Frame(camera,camera+axis,30);
                    Save("town");
                    stage.SetActive(false);
                }
                Valley.RequestHour(13,true);
                Require(ProbeRoad(),"skin157 no road");
                board18Shown=move10Scripted=move10Known=move10On=crash8Scripted=true;
                Crash8Straight();
                var spot=Crash8At(20,0);
                Course18Take(Cars18.Sedan);
                Place(spot,Heading(crash8Along));
                street13OwnMap=spot+crash8Along*30;street13OwnHeading=heading;street13OwnDeck=null;
                Time.captureFramerate=60;
                yield return Settle();
                Board18Ask();ToggleCar();
                yield return null;
                yield return end;
                Require(Playing55&&!board18In,"skin157 exit did not start");
                bool contact=false;
                for(int i=0;i<180&&Playing55;i++){
                    yield return end;
                    float phase=board18Time-board18Walk;
                    if(phase<Boarding52.Take55||phase>Open18Long)continue;
                    var palm=Arms29Palm(motion52.outer);
                    var drawn=Neighborhood.Player18.shown52;
                    int door=motion52.door;
                    if(drawn==null||door<0||door>=drawn.Length||!drawn[door])continue;
                    var grip=drawn[door].TransformPoint(motion52.GripPoint(false));
                    HoldCamera(grip+car.rotation*new Vector3(-motion52.side*.25f,.49f,-.42f),grip,37);
                    if(phase<.39f||Vector3.Distance(grip,palm)>.03f)continue;
                    ReadPicture(rt,photo);
                    var hand=photo.GetPixels(320,0,640,720);
                    photo.SetPixels(0,0,640,720,hand);photo.SetPixels(640,0,640,720,hair);
                    Save("door-hair");contact=true;break;
                }
                Require(contact&&shots==8,"skin157 missing door contact or portrait");
                skin157Passed=true;
                Debug.Log("PROBE PASS skin157 eight frames");
            }finally{
                ReleaseCamera();Time.captureFramerate=fps;
                lens.targetTexture=previous;auditTarget=old;
                Destroy(stage);Destroy(photo);rt.Release();Destroy(rt);
            }
        }
    }
}
#endif
