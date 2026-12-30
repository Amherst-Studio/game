using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Cut104 { Original, Light, Hoodie, Flannel, Denim, Puffer, Knit, Office, Apron, Safety, Rain, Skirt }
        // The town calendar is fixed in October. The host picks the weight at spawn.
        internal bool summer104;
        const int Light104=10, Office104=20, Cafe104=30, Work104=40, Shared104=100;
        void District104(Folk f,Valley.District district){
            if(summer104)f.coat+=Light104;
            else if(!f.jogger&&Valley.Hash01(f.id&65535,104)<.32f){
                foreach(var shop in Shops15Places.All){
                    if((shop.door-f.map).sqrMagnitude>=16*16)continue;
                    if(shop.kind==Shops15Places.Food){f.coat+=Cafe104;return;}
                    if(shop.kind==Shops15Places.Garage){f.coat+=Work104;return;}
                }
                foreach(var shop in Homes16Places.All)
                    if(shop.trade==Homes16Places.Yard&&(shop.door-f.map).sqrMagnitude<24*24){
                        f.coat+=Work104;return;
                    }
                if(district==Valley.District.Downtown)f.coat+=Office104;
            }
        }
        static int Key104(Folk f)=>f.rig*folk9Looks+f.look;
        static bool Plaid104(int key)=>key%5==2;
        static bool Gray104(int key)=>key%13==4;
        static int Roll104(Folk f,int salt,int n)=>Valley.HashInt((f.id&65535)*137+salt,n);
        Cut104 Style104(Folk f){
#if AMHERST_TESTS
            if(f.preview105!=0)return (Cut104)(f.preview105-1);
            if(baseline104)return Cut104.Original;
#endif
            if(wardrobe105==null||f.faction28!=0||(f.wear&Child22)!=0)return Cut104.Original;
            if(!Coop29OwnCrowd&&f.park100==null&&f.coat>=Shared104){
                int cut=(f.coat-Shared104)/10;
                if(cut<=(int)Cut104.Skirt)return VisibleCut105(f,(Cut104)cut);
            }
            return VisibleCut105(f,Choose104(f));
        }
        // The keeper knows who is scripted. The last digit remains StreetKit's color.
        int Coat104(Folk f)=>Shared104+10*(int)Choose104(f)+f.coat%10;
        Cut104 Choose104(Folk f){
            if(f.life21!=0||f.pinned||(f.wear&Child22)!=0)return Cut104.Original;
            if((f.wear&Worker22)!=0)return Cut104.Safety;
            bool lawn=f.park100!=null;
            int role=lawn?0:f.coat-f.coat%10;
            if(role==Work104)return Cut104.Safety;
            if(Valley.Weather==2||Has(f,StreetKit.Item.Umbrella))return Cut104.Rain;
            if(role==Light104||lawn&&summer104)return Cut104.Light;
            if(role==Cafe104)return Cut104.Apron;
            if(role==Office104)return Cut104.Office;
            bool student=(f.wear&(Pack22|Student22))!=0;
            if((f.jogger||student)&&(f.id&7)==3)return Cut104.Light;
            if(student||f.jogger)return Cut104.Hoodie;
            if(Plaid104(Key104(f)))return Cut104.Flannel;
            if(!lawn&&folk9Female[f.rig]!=0&&Roll104(f,85,5)==0)return Cut104.Skirt;
            return Roll104(f,72,5) switch{0=>Cut104.Hoodie,1=>Cut104.Denim,2=>Cut104.Puffer,_=>Cut104.Knit};
        }

        // Fabric and trim use the same sRGB swatches.
        static readonly Color32[] colors104={
            new(49,54,62,255),new(113,47,50,255),new(53,78,68,255),new(176,139,82,255),
            new(74,93,116,255),new(121,103,112,255),new(170,80,43,255),new(55,91,96,255),
            new(190,177,153,255),new(61,59,82,255),new(151,154,144,255),new(104,112,80,255),
            new(49,66,87,255),new(115,96,72,255),new(39,39,43,255),new(78,88,99,255),
            new(65,45,35,255),new(32,29,30,255),new(103,70,46,255),new(195,188,169,255),
            new(207,216,54,255),new(221,222,204,255),new(30,33,36,255),new(180,83,35,255),
            new(47,35,30,255),new(84,59,43,255),new(143,103,69,255),new(149,144,133,255),
            new(188,153,99,255),new(99,54,37,255),new(222,160,41,255),new(40,51,68,255)
        };
        static int Top104(int key)=>(key*7+key/12*5)%12;
        static int Leg104(int key)=>12+(key*7+key/4)%4;
        static int Shoe104(int key)=>16+(key*5+key/3)%4;
        static int Hair104(int key)=>Gray104(key)?27:(key*17%36) switch{<15=>24,<26=>25,<30=>26,<34=>28,_=>29};
        sealed partial class Folk {
            internal int wearer105;
            internal Cut104 worn105;
#if AMHERST_TESTS
            internal int preview105;
#endif
        }
        Cut104 VisibleCut105(Folk f,Cut104 next){
            if(next==Cut104.Skirt&&(f.park100!=null||f.state==FolkState.Sitting))next=Cut104.Knit;
            if(f.wearer105==f.id&&next!=f.worn105&&
                (f.rag!=null||((next==Cut104.Rain||f.worn105==Cut104.Rain)&&next!=Cut104.Original&&
                f.worn105!=Cut104.Original&&Valley.Visible(data.World(f.map,1),2))))return f.worn105;
            f.wearer105=f.id;
            return f.worn105=next;
        }
        static bool Dressed105(Cut104 cut)=>cut>Cut104.Light;
        Wardrobe105 wardrobe105;
        sealed class Wardrobe105 {
            internal readonly Mesh[,] close=new Mesh[FolkLooks.Rigs,12];
            internal readonly Mesh[,,] poses=new Mesh[FolkLooks.Rigs,3,FolkLooks.Frames];
            internal readonly Material[,][] sets=new Material[FolkLooks.Rigs*folk9Looks,4][];
            internal readonly Material[,][] baked=new Material[FolkLooks.Rigs*folk9Looks,4][];
            internal readonly Matrix4x4[,] headPose=new Matrix4x4[FolkLooks.Rigs,FolkLooks.Frames],toHead=new Matrix4x4[FolkLooks.Rigs,2];
            internal readonly Texture2D[] weave=new Texture2D[2];
            internal Texture2D grain;
            internal Color32[] facePixels;
            internal readonly Mesh[] full=new Mesh[FolkLooks.Rigs],face=new Mesh[FolkLooks.Rigs],locks=new Mesh[FolkLooks.Rigs];
            internal readonly Mesh[,] cards=new Mesh[FolkLooks.Rigs,3];
            internal readonly SkinnedMeshRenderer[] hair=new SkinnedMeshRenderer[FolkLooks.Rigs*folk9PerBody];
            internal readonly System.Collections.Generic.List<Object> assets=new();
            internal double seconds;
            internal int nearMax,farMax;
            internal void Keep(FolkLooks owner,Object asset){
                assets.Add(asset);owner.Own104(asset);
            }
        }
        static int Shape105(Cut104 c)=>c==Cut104.Rain?1:c==Cut104.Skirt?2:0;
        void Load104(){
            double t=Time.realtimeSinceStartupAsDouble;
            var w=wardrobe105=new Wardrobe105();
            for(int s=0;s<folkPool.Length;s++)
                foreach(var part in folkPool[s].body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(part.name.EndsWith("_hair",System.StringComparison.Ordinal))w.hair[s]=part;
            w.seconds+=Time.realtimeSinceStartupAsDouble-t;
        }
        static int Finish105(Cut104 cut)=>cut switch{
            Cut104.Denim=>1,Cut104.Office=>2,Cut104.Safety=>3,_=>0
        };
        // The same stitch spacing runs across both panels. Dye varies by wearer.
        const int BoltWidth106=768,BoltHeight106=2304;
        System.Collections.IEnumerable Weave106(int pattern){
            var w=wardrobe105;
            var map=new Texture2D(BoltWidth106,BoltHeight106,TextureFormat.RGBA32,true,true){
                wrapMode=TextureWrapMode.Clamp,anisoLevel=4,filterMode=FilterMode.Trilinear};
            w.Keep(folkLooks,map);w.weave[pattern]=map;
            var pixels=new Color32[BoltWidth106*32];
            for(int y=0;y<BoltHeight106;y+=32){
                for(int i=0;i<pixels.Length;i++){
                    int x=i%BoltWidth106,v=y+i/BoltWidth106,row=v%1024;
                    int dx=Mathf.Abs(x-384);
                    int value=128+(((x+2*v)&7)-4)*(pattern==0?3:2);
                    if(v<2048){
                        if(pattern==1){
                            int a=dx%128,b=row%128;
                            if(a<36)value=value*7/10;
                            if(b<36)value=value*7/10;
                            if(a>=61&&a<=64||b>=61&&b<=64)value+=50;
                        }
                        if(row==37||row==42||dx==328)value-=35;
                        if(v<1024){
                            if(dx==14||dx==17)value-=36;
                            if(dx<2)value-=42;
                            if(row>=180&&row<=335&&dx>=94&&dx<=244&&
                                (row<=182||row>=333||dx<=96||dx>=242))value-=32;
                            int dy=row%110-55;
                            int radius=dx*dx+dy*dy;
                            if(radius<=49&&row>90&&row<920)
                                value=radius>35?63:Mathf.Abs(dx-2)<=1&&Mathf.Abs(dy)<=1?58:175+dy*5;
                        }
                    }else if(v>=2160)value=128+((x+((v/5)&1))%6-3)*8;
                    byte gray=(byte)(x<6?128:Mathf.Clamp(value,0,255));
                    pixels[i]=new Color32(gray,gray,gray,255);
                }
                map.SetPixels32(0,y,BoltWidth106,32,pixels);
                yield return null;
            }
            map.Apply(true,true);
            if(pattern!=0)yield break;
            var grain=w.grain=new Texture2D(128,256,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp};
            var threads=new Color32[128*256];
            for(int i=0;i<threads.Length;i++){
                int d=i%128==0?0:((i+2*(i/128))&7)-4;
                threads[i]=new Color32((byte)(128+d),(byte)(128-d),255,255);
            }
            grain.SetPixels32(threads);grain.Apply(true,true);w.Keep(folkLooks,grain);
        }
        // Keep the original skin atlas beside the dyes so baked poses need one draw.
        void Fabric105(int key){
            var w=wardrobe105;
            var skin=folkLooks.materials[key][0];
            if(key%folk9Looks==0){
                var active=RenderTexture.active;
                var rt=RenderTexture.GetTemporary(64,128,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var read=new Texture2D(64,128,TextureFormat.RGBA32,false);
                try{
                    Graphics.Blit(skin.GetTexture("_BaseMap"),rt);
                    RenderTexture.active=rt;read.ReadPixels(new Rect(0,0,64,128),0,0,false);
                    w.facePixels=read.GetPixels32();
                }finally{
                    RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Destroy(read);
                }
            }
            var dyes=new Color32[64*128];
            for(int col=0;col<4;col++){
                int top=col switch{1=>4,2=>31,3=>20,_=>Top104(key)};
                for(int y=0,i=0;y<128;y++)for(int x=0;x<64;x++,i++){
                    int dye=y>=124?(top+5)%12:y<114?col==3&&y%57>=13&&y%57<18?21:top:y<120?Leg104(key):
                        (x/8) switch{0=>Shoe104(key),1=>16,2=>8,3=>top,4=>(top+5)%12,5=>19,6=>Hair104(key),_=>22};
                    dyes[i]=colors104[dye];
                }
                var tile=new Texture2D(128,128,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
                tile.SetPixels32(0,0,64,128,w.facePixels);tile.SetPixels32(64,0,64,128,dyes);
                tile.Apply(true,true);w.Keep(folkLooks,tile);
                var m=Valley.NewMaterial("Lit");
                m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.19f);
                m.SetTexture("_BaseMap",tile);
                m.SetTexture("_DetailAlbedoMap",w.weave[col==0&&Plaid104(key)?1:0]);
                m.SetTextureScale("_DetailAlbedoMap",new Vector2(2,1));
                m.SetTextureOffset("_DetailAlbedoMap",Vector2.left);
                m.SetTexture("_DetailNormalMap",w.grain);m.SetFloat("_DetailNormalMapScale",.25f);
                m.SetFloat("_DetailAlbedoMapScale",1);m.EnableKeyword("_DETAIL_SCALED");
                w.Keep(folkLooks,m);
                w.sets[key,col]=new[]{m,skin};
                w.baked[key,col]=new[]{m,skin,w.hair[key/folk9Looks*folk9PerBody].sharedMaterial};
                foreach(var material in w.baked[key,col])Blur129.MaterialPass(material);
            }
        }
        void Fit104(Folk f,int slot,Cut104 cut){
            int key=Key104(f);
            bool dress=Dressed105(cut);
            int next=f.faction28!=0?Factions28LookKey(f):dress?100+key*12+(int)cut:key;
            if(folkPoolLook[slot]==next)return;
            var skin=folkSkins[slot];
            // Keep the current outfit intact until its separate head and torso can draw together.
            if(dress){
                var w=wardrobe105;
                var head=w.face[f.rig];
                if(!head||head.vertexCount==0||!w.close[f.rig,(int)cut]||
                    !folkLooks.materials[key][0]||w.sets[key,Finish105(cut)]==null)return;
            }
            if(folkPool[slot].body.TryGetComponent<Blur129>(out var history))history.Blur129Restart();
            if(next>=1000||folkPoolLook[slot]>=1000)Factions28Fit(f,skin);
            if(wardrobe105!=null){
                var mid=folkPool[slot].person.mid;
                var w=wardrobe105;
                if(next<1000){
                    var bounds=skin.localBounds;
                    skin.sharedMesh=dress?w.face[f.rig]:w.full[f.rig];
                    skin.localBounds=bounds;
                }
                if(dress)skin.sharedMaterials=folkLooks.materials[key];
                var hair=w.hair[slot];
                if(hair)hair.sharedMesh=dress?w.cards[f.rig,cut==Cut104.Knit?1:cut==Cut104.Rain?2:0]:w.locks[f.rig];
                if(dress){
                    mid.sharedMesh=wardrobe105.close[f.rig,(int)cut];
                    mid.sharedMaterials=wardrobe105.sets[key,Finish105(cut)];
                }
                mid.enabled=dress;
            }
            if(!dress&&next<1000)skin.sharedMaterials=folkLooks.materials[key];
            folkPoolLook[slot]=next;
        }
    }
}
