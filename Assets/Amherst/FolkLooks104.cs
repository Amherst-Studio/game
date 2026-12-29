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
        // Four finishes share one jacket. Each column repeats the same trousers and trim.
        void Fabric105(int key){
            var w=wardrobe105;
            var tile=new Texture2D(256,256,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
            var bump=key==0?new Texture2D(256,256,TextureFormat.RGBA32,true,true):null;
            var pixels=new Color32[65536];
            var normals=bump?new Color32[65536]:null;
            int top=Top104(key),leg=Leg104(key),shoe=Shoe104(key);
            bool plaid=Plaid104(key);
            for(int y=0,i=0;y<256;y++)for(int x=0;x<256;x++,i++){
                int column=x/64,dx=Mathf.Abs(x%64-32);
                int row=y<112?y:y-112;
                int dye=column switch{1=>4,2=>31,3=>row>=27&&row<36?21:20,_=>top};
                float twill=((x+2*y)&7)/7f-.5f;
                int rib=(x+(y/3%2))&3;
                float shade=1+twill*.12f+(rib-1.5f)*.025f;
                bool seam=false;
                if(y<192){
                    if(column==0&&plaid){
                        int a=x%10,b=row%14;
                        if(a<4)shade*=.71f;
                        if(b<5)shade*=.71f;
                        if(a==6||b==9)shade*=1.37f;
                    }
                    seam=row==7||row==9||dx==27;
                    if(y<112){
                        if(dx==0){shade*=row%2==0?1.42f:.51f;seam=true;}
                        if((column==1||column==2||plaid)&&dx<=1&&row%16<=2){dye=19;shade=.88f;}
                        if(row>=24&&row<=44&&dx>=8&&dx<=19)
                            seam|=row==24||row==43||dx==8||dx==19;
                    }
                    if(row<7)shade*=rib==0?.65f:.92f;
                }else if(y<232){
                    dye=leg;seam=y==197||dx==27;
                }else dye=(x%64/8) switch{
                    0=>shoe,1=>16,2=>8,3=>column==2?19:column==1?4:top,
                    4=>(top+5)%12,5=>19,6=>Hair104(key),_=>22
                };
                if(seam)shade*=.69f;
                var c=colors104[dye];
                byte Tint(byte channel)=>(byte)Mathf.Min(255,channel*shade);
                pixels[i]=new Color32(Tint(c.r),Tint(c.g),Tint(c.b),255);
                if(normals!=null)normals[i]=new Color32((byte)(128+12*(rib-1)),(byte)(seam?73:128+32*twill),252,255);
            }
            tile.SetPixels32(pixels);tile.Apply(true,true);w.Keep(folkLooks,tile);
            if(bump){bump.SetPixels32(normals);bump.Apply(true,true);w.Keep(folkLooks,bump);}
            else bump=(Texture2D)w.sets[0,0][1].GetTexture("_BumpMap");
            for(int col=0;col<4;col++){
                var m=Valley.NewMaterial("Lit");
                m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.19f);
                m.SetTexture("_BaseMap",tile);m.SetTextureOffset("_BaseMap",new Vector2(col*.25f,0));
                m.SetTexture("_BumpMap",bump);m.EnableKeyword("_NORMALMAP");
                w.Keep(folkLooks,m);
                w.sets[key,col]=new[]{folkLooks.materials[key][0],m};
            }
        }
        void Fit104(Folk f,int slot,Cut104 cut){
            int key=Key104(f);
            bool dress=Dressed105(cut);
            int next=f.faction28!=0?Factions28LookKey(f):dress?100+key*12+(int)cut:key;
            if(folkPoolLook[slot]==next)return;
            var skin=folkSkins[slot];
            if(next>=1000||folkPoolLook[slot]>=1000)Factions28Fit(f,skin);
            if(wardrobe105!=null){
                var mid=folkPool[slot].person.mid;
                skin.enabled=!dress;
                if(wardrobe105.hair[slot])wardrobe105.hair[slot].enabled=!dress;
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
