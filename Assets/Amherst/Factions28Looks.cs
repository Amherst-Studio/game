using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Factions28: clothes. Twelve outfits, made during loading: a copy of the body's first colour sheet with the group's
// shirt (Resources/Factions28) over the shirt quarter and, for some, other trousers. The sheets are Epic's and stay out
// of Git; only the two shirts are ours. Until an outfit is there, a member wears what anybody wears.
// The outfits have no alpha (half the memory): the sheet's own smoothness becomes one value for the whole body.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The twelve, in the order of the roster: Overdues 0-5, Loose Gravel 6-11. Trousers: linear colour, a: 0 keeps.
        static readonly string[] factions28Bodies={"Zuri","Jorge","Aoi","Omari","Bo","Jorge","Walter","Sunita","Vivian","Grace","Walter","Grace"};
        static readonly Color[] factions28Trousers={
            new Color(.022f,.023f,.027f),new Color(.022f,.023f,.027f),new Color(.14f,.145f,.155f),
            new Color(.022f,.023f,.027f),new Color(.14f,.145f,.155f),new Color(.14f,.145f,.155f),
            default,default,default,default,new Color(.012f,.012f,.013f),new Color(.16f,.11f,.055f)};
        Material[][] factions28Outfits;
        readonly int[] factions28OutfitRig=new int[12];
        readonly List<Object> factions28Clothes=new List<Object>(24);
        const int factions28Sheet=1024;

        void Factions28LooksStart(){                                           // during loading: make the outfits here
            if(!folkReady||folkLooks==null||people20==null||Valley.Headless||factions28Outfits!=null)return;
            float began=Time.realtimeSinceStartup;
            int made=0;
            try{
                var shirts=new Color32[2][];
                shirts[0]=Factions28Read("Factions28/overdues");
                shirts[1]=Factions28Read("Factions28/gravel");
                factions28Outfits=new Material[12][];
                var people=people20.source.people;
                string last=null;Color32[] sheet=null;Material source=null;
                for(int m=0;m<12;m++){
                    factions28OutfitRig[m]=-1;
                    int rig=-1;
                    for(int i=0;i<people.Length;i++)if(people[i].prefab.name==factions28Bodies[m]){rig=i;break;}
                    var shirt=shirts[m/6];
                    if(rig<0||shirt==null||people[rig].looks.Length==0)continue;
                    if(last!=factions28Bodies[m]){
                        last=factions28Bodies[m];source=people[rig].looks[0];
                        var map=source?source.GetTexture("_BaseMap"):null;
                        sheet=map?Factions28Pixels(map,factions28Sheet):null;
                    }
                    if(sheet==null)continue;
                    var cloth=Factions28Dress(sheet,shirt,factions28Trousers[m]);
                    cloth.name="Factions28 sheet "+m;
                    var material=new Material(source){name="Factions28 clothes "+m};
                    material.SetTexture("_BaseMap",cloth);
                    material.SetFloat("_Smoothness",.18f);
                    if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",cloth);
                    factions28Clothes.Add(cloth);factions28Clothes.Add(material);
                    var set=(Material[])folkLooks.materials[rig*FolkLooks.PerRig].Clone();
                    for(int s=0;s<set.Length;s++)set[s]=material;
                    factions28Outfits[m]=set;factions28OutfitRig[m]=rig;made++;
                }
            }catch(Exception e){Debug.LogException(e);}
            Debug.Log($"AMHERST factions28 clothes: {made} of 12 outfits in {(Time.realtimeSinceStartup-began)*1000:F0} ms");
        }
        static Color32[] Factions28Read(string name){
            var texture=Resources.Load<Texture2D>(name);
            if(!texture){Debug.LogError("AMHERST factions28: Resources/"+name+" is missing");return null;}
            var pixels=Factions28Pixels(texture,512);
            Resources.UnloadAsset(texture);
            return pixels;
        }
        // Any texture's pixels at a size, bottom row first, in the sRGB values it was drawn with.
        static Color32[] Factions28Pixels(Texture source,int size){
            var active=RenderTexture.active;
            var target=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var read=new Texture2D(size,size,TextureFormat.RGBA32,false);
            try{
                Graphics.Blit(source,target);
                RenderTexture.active=target;
                read.ReadPixels(new Rect(0,0,size,size),0,0,false);
                return read.GetPixels32();
            }finally{
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(read);
            }
        }
        static Texture2D Factions28Dress(Color32[] sheet,Color32[] shirt,Color trousers){
            const int size=factions28Sheet,half=size/2,quarter=size/4;
            var linear=new float[256];
            for(int i=0;i<256;i++)linear[i]=Mathf.GammaToLinearSpace(i/255f);
            var gamma=new byte[4097];
            for(int i=0;i<gamma.Length;i++)gamma[i]=(byte)Mathf.RoundToInt(255*Mathf.LinearToGammaSpace(i/4096f));
            byte Back(float v)=>gamma[(int)(Mathf.Clamp01(v)*4096)];
            float Light(Color32 c)=>.2126f*linear[c.r]+.7152f*linear[c.g]+.0722f*linear[c.b];
            float Mean(int x0,int y0,int x1,int y1){
                float sum=0;int n=0;
                for(int y=y0;y<y1;y+=4)for(int x=x0;x<x1;x+=4){sum+=Light(sheet[y*size+x]);n++;}
                return Mathf.Max(.01f,sum/n);
            }
            var pixels=(Color32[])sheet.Clone();
            // The shirt quarter is top right. The folds of the old cloth stay: its light over its mean.
            float cloth=Mean(half+40,half+32,half+240,half+252);
            for(int y=0;y<half;y++)for(int x=0;x<half;x++){
                var c=shirt[y*half+x];
                if(c.a==0)continue;
                int k=(half+y)*size+half+x;
                var s=sheet[k];
                float fold=Mathf.Clamp(Light(s)/cloth,.45f,1.3f),a=c.a/255f;
                pixels[k]=new Color32(Back(linear[c.r]*fold*a+linear[s.r]*(1-a)),
                    Back(linear[c.g]*fold*a+linear[s.g]*(1-a)),Back(linear[c.b]*fold*a+linear[s.b]*(1-a)),s.a);
            }
            if(trousers.a>0){
                float worn=Mean(half+18,quarter+18,half+238,quarter+238);
                for(int y=quarter;y<half;y++)for(int x=half;x<half+quarter;x++){
                    int k=y*size+x;
                    float fold=Mathf.Min(2.5f,Light(sheet[k])/worn);
                    pixels[k]=new Color32(Back(trousers.r*fold),Back(trousers.g*fold),Back(trousers.b*fold),sheet[k].a);
                }
            }
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true){wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
            texture.SetPixels32(pixels);
            texture.Apply(true);
            texture.Compress(true);
            texture.Apply(false,true);
            return texture;
        }
        void Factions28LooksReset(){}                                          // any teleport
        void Factions28LooksDispose(){                                         // free what Start made
            foreach(var made in factions28Clothes)if(made)Destroy(made);
            factions28Clothes.Clear();factions28Outfits=null;
        }
        // The member's own outfit, if there is one and it was cut for this body.
        bool Factions28Dressed(Folk f){
            int m=f.faction28-1;
            return factions28Outfits!=null&&(uint)m<12&&factions28Outfits[m]!=null&&factions28OutfitRig[m]==f.rig;
        }
        Material[] Factions28Set(Folk f)=>Factions28Dressed(f)?factions28Outfits[f.faction28-1]:folkLooks.materials[f.rig*FolkLooks.PerRig+f.look];
        int Factions28LookKey(Folk f)=>Factions28Dressed(f)?1000+f.faction28-1:f.rig*FolkLooks.PerRig+f.look;          // for folkPoolLook. Own clothes: 1000+member
    }
}
