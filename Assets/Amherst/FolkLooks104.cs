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
            if(baseline104)return Cut104.Original;
#endif
            if(sheets104==null||f.faction28!=0||(f.wear&Child22)!=0)return Cut104.Original;
            if(!Coop29OwnCrowd&&f.park100==null&&f.coat>=Shared104){
                int cut=(f.coat-Shared104)/10;
                if(cut<=(int)Cut104.Skirt)return (Cut104)cut;
            }
            return Choose104(f);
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

        // The cloth mesh and the body sheet sample the same sRGB swatches.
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
        Material[][] sheets104;
        Material[] hair104,originalHair104;
        SkinnedMeshRenderer[] strands104;
        Cloth104 cloth104;
        readonly Joints104[,] joints104=new Joints104[12,FolkLooks.Frames];
        void Load104(){
            sheets104=new Material[folkLooks.materials.Length][];
            hair104=new Material[sheets104.Length];
            strands104=new SkinnedMeshRenderer[folkPool.Length];
            originalHair104=new Material[folkPool.Length];
            for(int s=0;s<folkPool.Length;s++)
                foreach(var part in folkPool[s].body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(part.name.EndsWith("_hair",System.StringComparison.Ordinal)){
                        strands104[s]=part;originalHair104[s]=part.sharedMaterial;break;
                    }
            cloth104=new Cloth104(folkRoot,folkLooks);
        }
        // Only the civilian sheet changes. The original face, eyes and hands stay in place.
        void Sheet104(int key){
            const int size=288;
            var set=sheets104[key]=(Material[])folkLooks.materials[key].Clone();
            var source=set[0];
            var pixels=Factions28Pixels(source.GetTexture("_BaseMap"),size);
            var top=colors104[Top104(key)];var leg=colors104[Leg104(key)];var shoe=colors104[Shoe104(key)];
            Color hair=colors104[Hair104(key)];
            var strand=originalHair104[key/folk9Looks*folkRigsPerPerson];
            if(strand){
                var copy=hair104[key]=new Material(strand);
                Color tint=hair.linear;tint.a=strand.GetColor("_BaseColor").a;
                copy.SetColor("_BaseColor",tint);folkLooks.Own104(copy);
            }
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                int i=y*size+x;
                float u=(x+.5f)/size,v=(y+.5f)/size;
                var old=pixels[i];
                float l=(old.r+old.g*2+old.b)/1020f;
                Color32 dye;float shade=1;
                if(u>.5f&&v>.5f){
                    dye=top;
                    shade=.76f+.5f*l;
                    if(Plaid104(key)){
                        int a=x%16,b=y%16;
                        if(a<6)shade*=.71f;
                        if(b<6)shade*=.71f;
                        if(a==9||b==9)shade*=1.37f;
                    }
                }else if(u>.75f&&v>.25f){dye=hair;shade=.68f+.68f*l;}
                else if(u>.75f){dye=shoe;shade=.54f+.6f*l;}
                else if(u>.5f&&v>.25f){dye=leg;shade=.9f+.35f*l;}
                else if(Factions28Leg(u,v))dye=leg;
                else continue;
                shade+=((x*13+y*7)%11-5)*.006f;
                byte Dye(byte c)=>(byte)Mathf.Min(255,c*shade);
                pixels[i]=new Color32(Dye(dye.r),Dye(dye.g),Dye(dye.b),old.a);
            }
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
            map.SetPixels32(pixels);map.Apply(true,true);
            var mat=new Material(source);
            mat.SetTexture("_BaseMap",map);
            if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",map);
            if(mat.HasProperty("_HairTone"))mat.SetColor("_HairTone",hair.linear);
            folkLooks.Own104(mat);folkLooks.Own104(map);
            System.Array.Fill(set,mat);
        }
        static bool Layer104(Cut104 cut)=>cut!=Cut104.Original&&cut!=Cut104.Light;
        void Fit104(Folk f,int slot,Cut104 cut){
            int key=Key104(f);
            bool layer=Layer104(cut);
            int next=f.faction28!=0?Factions28LookKey(f):key+(layer?100:0);
            if(folkPoolLook[slot]==next)return;
            var skin=folkSkins[slot];
            if(next>=1000||folkPoolLook[slot]>=1000)Factions28Fit(f,skin);
            if(next<1000)skin.sharedMaterials=layer?sheets104[key]:folkLooks.materials[key];
            if(strands104!=null&&strands104[slot])
                strands104[slot].sharedMaterial=layer&&hair104[key]?hair104[key]:originalHair104[slot];
            folkPoolLook[slot]=next;
        }
    }
}
