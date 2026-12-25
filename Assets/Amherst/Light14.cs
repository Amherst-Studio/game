using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Sprint 14 light: a pale daylight sky, a filmic curve, eyes that adapt a little, drifting cloud shadows, sun
// shadows past the last cascade and a tight dark contact under cars, people and street furniture.
//   -nolight14                 the old picture
//   -light14Tune key=v,key=v   change any number below for one run
// Light14Clouds.cs, Light14Far.cs, Light14Contact.cs and Light14Lab.cs hold the parts.
namespace Amherst
{
    static class L14 {
        static readonly Dictionary<string,float> set=new Dictionary<string,float>();
        public static void Clear()=>set.Clear();
        public static float Get(string key,float standard)=>set.Count>0&&set.TryGetValue(key,out float v)?v:standard;
        public static void Read(string list){
            if(string.IsNullOrEmpty(list))return;
            foreach(var item in list.Split(',')){
                var pair=item.Split('=');
                if(pair.Length==2&&float.TryParse(pair[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v))set[pair[0].Trim()]=v;
            }
        }
    }

    public sealed partial class Homecoming
    {
        bool light14,light14Shown;      // built for this run; drawn now (the bench hides it)
        float light14Stop;              // stops the day is exposed below the old picture
        Tonemapping light14Curve;
        static readonly int L14Id=Shader.PropertyToID("_L14"),L14SunId=Shader.PropertyToID("_L14Sun"),L14ZenId=Shader.PropertyToID("_L14Zen"),
            L14HorId=Shader.PropertyToID("_L14Hor"),L14GroundId=Shader.PropertyToID("_L14Ground"),L14GoldZenId=Shader.PropertyToID("_L14GoldZen"),
            L14GoldHorId=Shader.PropertyToID("_L14GoldHor"),L14GoldAwayId=Shader.PropertyToID("_L14GoldAway");

        // Called before the sky's material is made: which shader paints it.
        static string Light14Sky()=>Valley.Off("light14")||Resources.Load<Shader>("Light14/Sky14")==null?"SkyBlend":"Light14/Sky14";
        void Light14Rig(){
            Shader.SetGlobalVector("_L14FarFrame",Vector4.zero);
            if(Valley.Off("light14")||skyBlend.shader.name!="Hidden/Amherst/Sky14")return;
            L14.Read(ScatterWord("-light14Tune"));
            light14=light14Shown=true;
            GetComponent<Volume>().profile.TryGet(out light14Curve);
            CloudRig14();FarRig14();ContactRig14();
            Debug.Log("AMHERST light14 ready: daylight sky, filmic curve, adaptation, cloud shadows, far shadows, contact");
        }
        void Light14Dispose(){
            Shader.SetGlobalVector("_L14FarFrame",Vector4.zero);
            if(!light14)return;
            light14=light14Shown=false;
            CloudEnd14();FarEnd14();ContactEnd14();
            Light14Costs();
        }
        void Light14Show(bool on){
            if(!light14)return;
            light14Shown=on;skyDirty=true;
            if(!on){
                light14Curve.mode.Override(TonemappingMode.ACES);
                sun.cookie=null;Shader.SetGlobalVector("_L14FarFrame",Vector4.zero);eyeStop=0;
            }
        }

        // The sky's recipe, right after the old one has been worked out and before it is painted.
        void Light14Paint(float el,Vector3 sunAt,float fair,float grey){
            if(!light14)return;
            if(!light14Shown){skyBlend.SetVector(L14Id,Vector4.zero);return;}
            float photo=Ramp(-6,2.5f,el),golden=1-Ramp(L14.Get("goldFrom",3),L14.Get("goldTo",17),el),low=1-Ramp(8,24,el),day=1-Ramp(2,-8,el);
            light14Stop=day*(Mathf.Lerp(L14.Get("noonStop",.6f),Mathf.Lerp(L14.Get("duskStop",-.45f),L14.Get("lowStop",-1.8f),Ramp(-1,5,el)),low)*(1-grey)+L14.Get("greyStop",-.3f)*grey);
            skyBlend.SetVector(L14Id,new Vector4(fair*(1-golden)*photo,fair*golden*photo,L14.Get("over",2.4f),1));
            var toSun=Lifted(sunAt,1);
            skyBlend.SetVector(L14SunId,new Vector4(toSun.x,toSun.y,toSun.z,Mathf.Pow(2,light14Stop)));
            Vector4 Tint(string key,float r,float g,float b,float w){float k=L14.Get(key,1);return new Vector4(r*k,g*k,b*k,w);}
            skyBlend.SetVector(L14ZenId,Tint("zenith",.17f,.43f,1.06f,L14.Get("fall",3.4f)));
            skyBlend.SetVector(L14HorId,Tint("horizon",.92f,1.115f,1.345f,L14.Get("puff",.92f)));
            skyBlend.SetVector(L14GroundId,Tint("below",.36f,.37f,.34f,L14.Get("white",2.2f)));
            skyBlend.SetVector(L14GoldZenId,Tint("goldZenith",.38f,.56f,.92f,L14.Get("thin",.22f)));
            skyBlend.SetVector(L14GoldHorId,Tint("goldRim",2.5f,1.55f,.74f,L14.Get("thick",.55f)));
            skyBlend.SetVector(L14GoldAwayId,Tint("goldAway",1.5f,1.12f,.93f,0));
        }
        // The last word on the day's values, after GradeDay.
        void Light14Grade(float dt,float low,float dark,float grey,float mist,float shower){
            if(!light14||!light14Shown)return;
            float day=1-dark,sunny=day*(1-grey);
            var curve=light14Curve;
            curve.mode.Override(L14.Get("aces",0)>.5f?TonemappingMode.ACES:TonemappingMode.Custom);
            curve.toeStrength.Override(Mathf.Lerp(L14.Get("toe",.45f),L14.Get("toeNight",.35f),dark));curve.toeLength.Override(L14.Get("toeLen",.42f));
            curve.shoulderStrength.Override(L14.Get("knee",.55f));curve.shoulderLength.Override(L14.Get("kneeLen",2.2f));
            curve.shoulderAngle.Override(L14.Get("kneeAngle",.35f));curve.gamma.Override(L14.Get("gamma",1));
            sun.intensity*=Mathf.Lerp(1,Mathf.Lerp(L14.Get("sun",2.1f),L14.Get("lowSun",3.4f),low),sunny);
            cameraExposure.fixedExposure.Override(cameraExposure.fixedExposure.value+light14Stop+eyeStop);
            indirect.indirectDiffuseLightingMultiplier.Override(indirect.indirectDiffuseLightingMultiplier.value
                *Mathf.Lerp(Mathf.Lerp(1,L14.Get("greyFill",.62f),grey*day),Mathf.Lerp(L14.Get("fill",1.22f),Mathf.Lerp(L14.Get("duskFill",1.05f),L14.Get("lowFill",1.7f),Ramp(-1,5,sunElevation)),low),sunny));
            indirect.reflectionLightingMultiplier.Override(indirect.reflectionLightingMultiplier.value*Mathf.Lerp(1,L14.Get("shine",1f),sunny));
            if(!gradeOn)return;
            atmosphere.tint.Override(Color.Lerp(atmosphere.tint.value,Color.Lerp(new Color(.93f,.985f,1.06f),new Color(L14.Get("hazeR",1.14f),.98f,L14.Get("hazeB",.82f)),low),sunny));
            atmosphere.meanFreePath.Override(atmosphere.meanFreePath.value/Mathf.Lerp(1,Mathf.Lerp(L14.Get("haze",1.15f),L14.Get("lowHaze",1.7f),low),sunny));
            grading.saturation.Override(grading.saturation.value+Mathf.Lerp(L14.Get("sat",5),L14.Get("lowSat",7),low)*sunny+L14.Get("greySat",4)*day*grey);
            grading.contrast.Override(grading.contrast.value+L14.Get("con",8)*sunny*(1-.6f*low));
            gradeBalance.temperature.Override(Mathf.Lerp(gradeBalance.temperature.value,L14.Get("warm",4),sunny*(1-low)));
            var cool=gradeTones.shadows.value;
            gradeTones.shadows.Override(Vector4.Lerp(cool,new Vector4(Mathf.Lerp(L14.Get("shR",.985f),1,low),1,Mathf.Lerp(L14.Get("shB",.99f),1,low),L14.Get("lift",0)),day));
            gradeTones.highlights.Override(Vector4.Lerp(gradeTones.highlights.value,new Vector4(.98f,1.0f,.99f,0),sunny*(1-low)));
        }
        // Light for the bounce field must not follow the eye.
        float Light14Meter()=>light14&&light14Shown?dayExposure:cameraExposure.fixedExposure.value;

        void Light14Late(float dt){
            if(!light14)return;
            light14Clock.Restart();
            EyeTick14();
            if(light14Shown){
                CloudTick14(dt);double a=light14Clock.Elapsed.TotalMilliseconds;
                FarTick14();double b=light14Clock.Elapsed.TotalMilliseconds;
                ContactProps14();double c=light14Clock.Elapsed.TotalMilliseconds;
                if(light14Frames>600&&GC.CollectionCount(0)==light14Swept)light14Peaks=Vector3.Max(light14Peaks,new Vector3((float)a,(float)(b-a),(float)(c-b)));
            }
            double ms=light14Clock.Elapsed.TotalMilliseconds;
            light14Sum+=ms;light14Frames++;
            // A frame the garbage collector stopped in is not this code's own time.
            int swept=GC.CollectionCount(0);bool own=swept==light14Swept;light14Swept=swept;
            if(light14Frames>600){if(!own)light14Stopped++;else{if(ms>light14Worst)light14Worst=ms;if(ms>2)light14Slow++;}}
        }
        readonly System.Diagnostics.Stopwatch light14Clock=new System.Diagnostics.Stopwatch();
        double light14Sum,light14Worst;Vector3 light14Peaks;long light14Frames;int light14Swept,light14Slow,light14Stopped;
        void Light14Costs(){
            if(light14Frames>0)Debug.Log(FormattableString.Invariant($"AMHERST light14 cost: main thread mean {light14Sum/light14Frames:F3} ms worst {light14Worst:F2} ms (clouds {light14Peaks.x:F2}, far {light14Peaks.y:F2}, contact {light14Peaks.z:F2}), over 2 ms {light14Slow} of {light14Frames} frames, collector frames {light14Stopped}, far fields {farBuilds}, worker mean {farWork/Math.Max(1,farBuilds):F1} ms, eye stop {eyeStop:F2}"));
        }

        // ---- the eye ----
        // The meter is the bounce field: how much sun and sky the ground gets where the camera looks. Nothing is read
        // back from the picture, so the same place at the same hour always gives the same exposure.
        float[] eyeSun,eyeSky;
        Vector4 eyeFrame;
        float eyeStop,eyeGoal,eyeHold;
        Vector3 eyeAt;
        int eyeSerial,eyeWanted;
        // From BounceField, when a finished field is published.
        void Light14Meters(float[] sunSeen,float[] skySeen,Vector4 frame){
            if(!light14)return;
            if(eyeSun==null){eyeSun=new float[sunSeen.Length];eyeSky=new float[skySeen.Length];}
            Array.Copy(sunSeen,eyeSun,sunSeen.Length);Array.Copy(skySeen,eyeSky,skySeen.Length);
            eyeFrame=frame;eyeSerial++;
        }
        static readonly float[] EyeAhead={2,5,9,14,20,28},EyeSide={-.35f,0,.35f};
        void EyeTick14(){
            float real=Mathf.Min(Valley.RealDt,.1f);
            var at=lens.transform.position;
            bool cut=(at-eyeAt).sqrMagnitude>625;
            eyeAt=at;
            if(cut){eyeHold=1.5f;eyeWanted=eyeSerial+1;}
            if(!light14Shown){eyeStop=0;return;}
            if(eyeSun!=null){
                var ahead=lens.transform.forward;ahead.y=0;
                ahead=ahead.sqrMagnitude<1e-4f?Vector3.forward:ahead.normalized;
                var side=new Vector3(ahead.z,0,-ahead.x);
                float rise=Mathf.Max(0,-sun.transform.forward.y);
                float direct=sun.intensity*rise*Mathf.Lerp(1,.35f,1-sun.shadowStrength),sky=Mathf.Pow(2,dayExposure)*2;
                float sum=0,weight=0;
                foreach(float far in EyeAhead)foreach(float turn in EyeSide){
                    var p=at+ahead*far+side*(far*turn);
                    float x=(p.x-eyeFrame.x)*eyeFrame.z,z=(p.z-eyeFrame.y)*eyeFrame.z;
                    if(x<0||x>=1||z<0||z>=1)continue;
                    int i=(int)(z*BounceSide)*BounceSide+(int)(x*BounceSide);
                    float open=(direct*eyeSun[i]*CloudAt14(p)+sky*eyeSky[i])/(direct+sky);
                    float w=far<4?.6f:far>18?.7f:1;
                    sum+=w*Mathf.Log(Mathf.Max(open,.05f),2);weight+=w;
                }
                float day=1-Ramp(2,-8,sunElevation);
                float mean=weight>0?sum/weight:0;
                // Open ground sits a little above nothing: only the part under it opens the eye.
                float goal=Mathf.Clamp((mean+L14.Get("eyeOpen",.35f))*L14.Get("eyeGain",.42f),-L14.Get("eyeDark",.7f),L14.Get("eyeBright",.3f));
                eyeGoal=goal*day*Mathf.Lerp(1,.5f,1-skyMix.x);
            }
            eyeHold-=real;
            // After a cut the eye is where it would have been; it only starts to move with the next field in place.
            if(eyeHold>0||eyeSerial<eyeWanted||hourBlend<1&&daySnap){eyeStop=eyeGoal;return;}
            float gap=eyeGoal-eyeStop;
            // Quick towards bright, slow into shade, and never faster than the eye would forgive.
            float rate=gap>0?L14.Get("eyeUp",.9f):L14.Get("eyeDown",.38f);
            float step=gap*(1-Mathf.Exp(-real*rate));
            float most=(gap>0?.55f:.28f)*real;
            eyeStop+=Mathf.Clamp(step,-most,most);
        }
    }
}
