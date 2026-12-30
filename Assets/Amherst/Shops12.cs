using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

// Shop fronts, main thread: the materials for lit names and shop glass, and what a lit name does to the night
// (the wash on the wall below, the little lamps over painted names). See Shops12Data.cs.
namespace Amherst {
    public sealed partial class Neighborhood {
        const float Shops12Reach=95;
        const int Shops12Glows=256;
        readonly Material[] shops12Signs=new Material[4];
        Material shops12Glass;
        Texture2D shops12Palette;
        readonly float[] shops12Level={-1,-1,-1,-1};
        readonly Dictionary<Vector2Int,Shops12Mark[]> shops12Marks=new Dictionary<Vector2Int,Shops12Mark[]>(64);
        readonly Stopwatch shops12Watch=new Stopwatch();
        double shops12Sum,shops12Worst;
        int shops12Frames,shops12Washes,shops12Lamps,shops12Still;
        bool shops12Probe,shops12Probed;

        void Shops12Materials(){
            Shops12Book.First=-1;
            shops12Probe=Valley.Probe("-shops12Probe");
            try{
                if(!Shops12Book.Load(Path.Combine(Application.streamingAssetsPath,"Amherst","shops12.bin"))){Debug.LogError("AMHERST shops12 absent: no shops12.bin");return;}
                // Lit names glow in their own colour: a second palette with every colour brought up to a lamp's strength.
                var pixels=new Color32[256*128];
                for(int i=0;i<fabric.palette.Length&&i<pixels.Length;i++)pixels[i]=Shops12Glow(fabric.palette[i]);
                shops12Palette=new Texture2D(256,128,TextureFormat.RGBA32,false,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                shops12Palette.SetPixels32(pixels);shops12Palette.Apply(false,true);
                int first=fabric.slots.Length,plain=Array.IndexOf(fabric.slots,"glass");
                var slots=new string[first+Shops12Book.Slots];var periods=new float[first+Shops12Book.Slots];
                var mats=new Material[first+Shops12Book.Slots];
                Array.Copy(fabric.slots,slots,first);Array.Copy(fabric.periods,periods,first);Array.Copy(fabricMats,mats,first);
                for(int k=0;k<4;k++){
                    var m=Valley.NewMaterial("FabricGlow");
                    m.name="Fabric "+Shops12Book.SlotNames[k];m.enableInstancing=true;
                    m.SetTexture("_BaseMap",fabricPalette);m.SetColor("_BaseColor",Color.white);
                    m.SetTexture("_EmissionMap",k==Shops12Book.Lamp?fabricPalette:shops12Palette);
                    LitGlow.Shown(m,Color.black);
                    m.SetFloat("_Smoothness",.42f);m.SetFloat("_Metallic",0);
                    shops12Signs[k]=m;slots[first+k]=Shops12Book.SlotNames[k];mats[first+k]=m;
                }
                shops12Glass=Valley.NewMaterial("Shops12GlassLook");
                bool glass=shops12Glass!=null&&shops12Glass.shader.isSupported&&shops12Glass.shader.name=="Amherst/Fx/Shops12Glass";
                Shops12Book.rooms=glass;
                if(!glass){Debug.LogError("AMHERST shops12: no shop glass shader in this build");if(shops12Glass)Destroy(shops12Glass);shops12Glass=null;}
                else Glass18.Add(shops12Glass,Glass18.Shop);
                slots[first+Shops12Book.Glass]="shopfront";mats[first+Shops12Book.Glass]=glass?shops12Glass:mats[plain];
                slots[first+Shops12Book.Fronts128Glass]=Shops12Book.Fronts128Slot;
                slots[first+Shops12Book.Fronts129Paint]=Shops12Book.SlotNames[Shops12Book.Fronts129Paint];
                bool day=fabricShown==fabricMats;
                fabric.slots=slots;fabric.periods=periods;
                var other=new Material[mats.Length];
                Array.Copy(fabricDayMats,other,first);Array.Copy(mats,first,other,first,Shops12Book.Slots);
                fabricDayMats=other;
                fabricMats=mats;
                if(day)fabricShown=fabricMats;
                Shops12Book.First=first;
                Debug.Log($"AMHERST shops12 ready: {Shops12Book.buildings.Count} buildings listed, {Shops12Book.signsListed} names, {Shops12Book.shopsListed} with shop glass, rooms {(glass?"on":"off")}");
            }catch(Exception e){
                Debug.LogException(e);Shops12Book.First=-1;
            }
        }
        // The strongest channel raised to full; black letters are white acrylic behind a dark face.
        static Color32 Shops12Glow(Color32 c){
            float r=c.r/255f,g=c.g/255f,b=c.b/255f,max=Mathf.Max(r,Mathf.Max(g,b)),min=Mathf.Min(r,Mathf.Min(g,b));
            if(max<.3f&&max-min<.1f)return new Color32(235,238,245,255);
            float k=1/Mathf.Max(max,.001f);
            // pale cream and white stay pale; strong colours keep their hue
            float deep=Mathf.Clamp01((max-min)/Mathf.Max(max,.001f)*1.4f);
            var lit=new Color(r*k,g*k,b*k);
            var shown=new Color(Mathf.Pow(lit.r,1+deep*.6f),Mathf.Pow(lit.g,1+deep*.6f),Mathf.Pow(lit.b,1+deep*.6f));
            // deep blue reads far darker than the rest: lift it a little toward white
            if(shown.b>shown.g&&shown.r<.3f)shown=Color.Lerp(shown,Color.white,.22f*deep);
            else if(shown.b>shown.r&&shown.r>shown.g){shown.r*=.72f;shown.g*=.6f;shown.b*=.86f;}       // purple stays purple
            return shown;
        }
        // Signs come on with the street lamps; the small shops switch theirs off first.
        static float Shops12Closes(int cls)=>cls==Shops12Book.Early?22f:cls==Shops12Book.Late?23.75f:cls==Shops12Book.Lamp?23.25f:99;
        static float Shops12Lit(int cls){
            float hour=Valley.Hour<12?Valley.Hour+24:Valley.Hour;
            if(cls!=Shops12Book.Night&&cls!=Shops12Book.WallPack&&hour>=Shops12Closes(cls)&&hour<31)return 0;
            return NightRig.Lamps;
        }
        void Shops12Publish(FabricBuilt built){
            if(!built.near)return;
#if AMHERST_TESTS
            View132Publish(built);
#endif
            if(built.shops12==null||built.shops12.Length==0&&built.shops12Panes==0)shops12Marks.Remove(built.cell);
            else shops12Marks[built.cell]=built.shops12;
            shops12Stats[built.cell]=new Vector4(built.shops12Signs,built.shops12Listed,built.shops12Panes,built.shops12Rooms);
            shops12Gone[built.cell]=built.shops12Gone;
            shops12Packs[built.cell]=built.shops12Packs;
        }
        readonly Dictionary<Vector2Int,Vector4> shops12Stats=new Dictionary<Vector2Int,Vector4>(64);
        readonly Dictionary<Vector2Int,int> shops12Gone=new Dictionary<Vector2Int,int>(64);
        readonly Dictionary<Vector2Int,int> shops12Packs=new Dictionary<Vector2Int,int>(64);
        void Shops12Frame(Camera cam){
            if(Shops12Book.First<0)return;
            shops12Watch.Restart();
            Fronts129Daylight();
            for(int k=0;k<4;k++){
                float level=Shops12Lit(k)*(k==Shops12Book.Lamp?.55f:k==Shops12Book.Night?1.15f:1.2f);
                if(Mathf.Abs(level-shops12Level[k])<.004f)continue;
                shops12Level[k]=level;
                LitGlow.Shown(shops12Signs[k],new Color(level,level,level));
            }
            // The little lamps over painted names.
            shops12Lamps=0;
            float lamps=Shops12Lit(Shops12Book.Lamp);
            if(lamps>0&&nightRig!=null){
                nightRig.shops.Begin(cam);
                var eye=cam.transform.position;
                foreach(var pair in shops12Marks){
                    if(!fabricLive.TryGetValue(pair.Key,out var live)||!live.nearShown)continue;
                    var marks=pair.Value;
                    for(int i=0;i<marks.Length;i++){
                        var m=marks[i];
                        if(m.cls==Shops12Book.WallPack){
                            if(shops12Lamps<Shops12Glows&&(m.at-eye).sqrMagnitude<150*150&&Valley.Visible(m.at,.4f)){
                                nightRig.shops.Night(m.at+m.ahead*.14f,.11f,.3f,0,2.4f*lamps,1.9f*lamps,1.05f*lamps);
                                shops12Lamps++;
                            }
                            continue;
                        }
                        if(m.cls!=Shops12Book.Lamp||m.height<.24f||(m.at-eye).sqrMagnitude>Shops12Reach*Shops12Reach)continue;
                        int n=Mathf.Max(2,Mathf.RoundToInt(m.width/1.5f));
                        for(int j=0;j<n&&shops12Lamps<Shops12Glows;j++){
                            var at=m.at+m.along*(-m.width*.5f+m.width*(j+.5f)/n)+m.ahead*.38f+Vector3.up*(m.height*1.22f+.06f);
                            if(!Valley.Visible(at,.3f))continue;
                            nightRig.shops.Night(at,.07f,.12f,0,2.2f*lamps,1.5f*lamps,.72f*lamps);
                            shops12Lamps++;
                        }
                    }
                }
                nightRig.shops.Draw(cam);
            }
            double ms=shops12Watch.Elapsed.TotalMilliseconds;
            shops12Sum+=ms;shops12Frames++;shops12Worst=Math.Max(shops12Worst,ms);
#if AMHERST_TESTS
            if(shops12Probe)Shops12ProbeStep(cam);
#endif
        }
        // From ShopSpill: a soft wash on the wall below each lit name.
        void Shops12Spill(Vector3 eye){
            shops12Washes=0;
            if(Shops12Book.First<0)return;
            foreach(var pair in shops12Marks){
                if(!fabricLive.TryGetValue(pair.Key,out var live)||!live.nearShown)continue;
                var marks=pair.Value;
                for(int i=0;i<marks.Length;i++){
                    var m=marks[i];
                    float on=Shops12Lit(m.cls);
                    if(on<=0||m.height<.3f)continue;
                    float x=m.at.x-eye.x,z=m.at.z-eye.z,d2=x*x+z*z;
                    if(d2>Shops12Reach*Shops12Reach)continue;
                    if(m.cls==Shops12Book.WallPack){
                        float near=on*(1-NightRig.Ramp(Shops12Reach-30,Shops12Reach,Mathf.Sqrt(d2)));
                        HomeSpillAdd(m.at+m.ahead*.25f,m.ahead,new Vector3(.13f,.095f,.05f)*near,3.6f,1.2f,4.2f*near);
                        shops12Washes++;
                        continue;
                    }
                    float fade=on*(1-NightRig.Ramp(Shops12Reach-30,Shops12Reach,Mathf.Sqrt(d2)));
                    var tone=m.cls==Shops12Book.Lamp?new Color(1,.72f,.42f):(Color)Shops12Glow(m.colour);
                    tone=Color.Lerp(tone.linear,Color.white,.25f);
                    var colour=new Vector3(tone.r,tone.g,tone.b)*((m.cls==Shops12Book.Lamp?.07f:.05f)*fade);
                    int n=Mathf.Clamp(Mathf.CeilToInt(m.width/5),1,4);
                    for(int j=0;j<n;j++){
                        var at=m.at+m.along*(-m.width*.5f+m.width*(j+.5f)/n)+m.ahead*.3f+Vector3.up*(m.cls==Shops12Book.Lamp?m.height*1.1f:-.15f);
                        HomeSpillAdd(at,m.ahead,colour,Mathf.Clamp(m.width/n*.7f+.6f,1.4f,3.4f),.9f,2.2f*fade);
                        shops12Washes++;
                    }
                }
            }
        }
#if AMHERST_TESTS
        // -shops12Probe: once the cells around a still camera are in, say what is there and what it costs.
        Vector3 shops12ProbeEye;
        void Shops12ProbeStep(Camera cam){
            var eye=cam.transform.position;
            if((eye-shops12ProbeEye).sqrMagnitude>1){shops12ProbeEye=eye;shops12Still=0;shops12Probed=false;return;}
            if(fabricPending>0){shops12Still=Math.Min(shops12Still,60);return;}
            if(++shops12Still!=200||shops12Probed)return;
            shops12Probed=true;
            float found=0,listed=0,panes=0,rooms=0;int gone=0,marks=0,lit=0,packs=0;
            foreach(var pair in shops12Stats){
                if(!fabricLive.TryGetValue(pair.Key,out var live)||!live.nearShown)continue;
                found+=pair.Value.x;listed+=pair.Value.y;panes+=pair.Value.z;rooms+=pair.Value.w;gone+=shops12Gone[pair.Key];packs+=shops12Packs[pair.Key];
                if(shops12Marks.TryGetValue(pair.Key,out var list))foreach(var m in list){if(m.cls==Shops12Book.WallPack)continue;marks++;if(Shops12Lit(m.cls)>0)lit++;}
            }
            bool night=NightRig.Lamps>.9f,day=NightRig.Lamps<=0;
            string F(bool ok)=>ok?"PASS":"FAIL";
            Debug.Log(FormattableString.Invariant($"AMHERST shops12 probe at {eye.x:F0},{-eye.z:F0} hour {Valley.Hour:F1}: signs {F(listed==0||found/listed>=.9f)} found {found}/{listed}, lit {F(day?lit==0:!night||listed==0||lit>0)} {lit}/{marks}, shop panes with rooms {F(panes==0||rooms/panes>=.95f)} {rooms}/{panes}, cut-outs removed {gone}, washes {shops12Washes}, lamps drawn {shops12Lamps}, rear wall lamps loaded {packs}"));
            double frame=shops12Frames>0?shops12Sum/shops12Frames:0,apply=Shops12Book.applied>0?Shops12Book.applySum/Shops12Book.applied:0;
            Debug.Log(FormattableString.Invariant($"AMHERST shops12 cost {F(frame<.2)} main thread mean {frame:F3} ms worst {shops12Worst:F2} ms; loading thread mean {apply:F2} ms worst {Shops12Book.applyWorst:F2} ms over {Shops12Book.applied} cells"));
            shops12Sum=shops12Worst=0;shops12Frames=0;
        }
#endif
        void Shops12Release(){
            if(shops12Palette)Destroy(shops12Palette);
            if(fronts129Base)Destroy(fronts129Base);
            if(fronts129Goods)Destroy(fronts129Goods);
            Shops12Book.First=-1;
        }
    }
}
