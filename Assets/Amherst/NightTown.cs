using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Night light on the hand-built parts of town, and on wet streets:
//   -nohomewindows  hourly window light and the porch lamps of the hand-made houses on Cherry Lane
//   -noshopfronts   lit shops, their light on the sidewalk, lamp heads lit at sunset
//   -nowetstreets   streaked reflections in rain, puddle contrast, glossier walks, rain easier to see
namespace Amherst {
    public sealed partial class Neighborhood {
        static readonly int ValleyHomesId=Shader.PropertyToID("_ValleyHomes"),ValleyShopsId=Shader.PropertyToID("_ValleyShops");

        // 175 Cherry Lane, in world axes (x east, z north). Front door between its two sidelights.
        static readonly Vector3 HandDoor=new Vector3(660.83f,-10.7f,1021.48f),HandOut=new Vector3(.286f,0,.958f),HandAlong=new Vector3(.958f,0,-.286f);
        // Its front ground floor windows: centre, and the pane key CherryGlass chooses by.
        static readonly Vector4[] HandWindows={
            new Vector4(655.68f,1022.92f,181),new Vector4(658.24f,1022.16f,157),new Vector4(663.35f,1020.63f,109),
            new Vector4(665.91f,1019.86f,85),new Vector4(668.46f,1019.1f,60)};

        static float Noise1(float a){
            float F(float v)=>v-Mathf.Floor(v);
            return F(29.75f*F(a*.131f)*F(a*.257f));
        }
        float ShopHour=>Valley.Hour<12?Valley.Hour+24:Valley.Hour;
        static float ShopCloses(int shop){
            float s=Noise1(shop+5);
            return s<.75f?21.75f+s*.66f:23+(s-.75f)*4;
        }

        // Once a frame, before anything lit is drawn.
        void NightTownShares(){
            bool hand=!Valley.Off("homewindows"),shops=!Valley.Off("shopfronts");
            Shader.SetGlobalVector(ValleyHomesId,new Vector4(homeShare.x,homeShare.y,0,hand?1:0));
            Shader.SetGlobalVector(ValleyShopsId,new Vector4(ShopHour,shops?1:0,0,0));
            HomeHours.ShopsOpen=shops&&(ShopHour<22||ShopHour>31);
        }

        void HandMadeHome(Vector3 eye,Vector3 focus,float dark){
            if(Valley.Off("homewindows"))return;
            float far=Vector3.Distance(eye,HandDoor);
            if(far>HomeSpillRange)return;
            float fade=dark*(1-NightRig.Ramp(62,HomeSpillRange,far));
            // On with the first porches, off before midnight.
            float porch=fade*NightRig.Ramp(.36f,.46f,homeShare.z);
            if(porch>0){
                var at=HandDoor+Vector3.up*1.3f+HandOut*.3f;
                HomePorch(at,HandOut,porch,1);
                HomeNearest(new HomeLight{at=at,ahead=HandOut},focus);
                // The two lanterns beside the door.
                for(int side=-1;side<=1;side+=2){
                    if(homeCoronaCount>=homeCoronas.Length)break;
                    NightInstance(ref homeCoronas[homeCoronaCount++],HandDoor+HandAlong*(1.2f*side)+Vector3.up*.62f+HandOut*.22f,
                        .13f,.2f,0,1.9f*porch,1.15f*porch,.48f*porch,0);
                }
                homePorchesLit++;
            }
            if(.3f>=homeShare.x)return;
            foreach(var w in HandWindows){
                if(Noise1(w.z+13)>homeShare.y*1.3f)continue;
                HomeSpillAdd(new Vector3(w.x,-10.4f,w.y)+HandOut*.3f,HandOut,new Vector3(.06f,.031f,.009f)*fade,3.6f,.62f,3*fade);
                homeWindowsLit++;
            }
        }

        // Shop windows of a block's landmark mesh: one source of light for about five metres of frontage.
        // The pools are kept small and near: their overdraw is most of this feature's GPU cost.
        void ShopsRead(Block block,SurfaceBuffers src){
            block.shops=null;
            if(Valley.Off("shopfronts")||src.groupCount<=9||src.groups[9].Count<3||src.normals==null)return;
            var found=new Dictionary<Vector3Int,(Vector3 at,Vector3 ahead,int count,int shop)>();
            var ix=src.groups[9];
            for(int k=0;k+2<ix.Count;k+=3){
                int a=ix[k],b=ix[k+1],c=ix[k+2];
                var uv=src.uv[a];
                if(uv.x<1000||uv.x>=3000&&uv.x<4000)continue;
                float above=(src.uv[a].y+src.uv[b].y+src.uv[c].y)/3;
                if(above>3.2f)continue;
                var centre=(src.vertices[a]+src.vertices[b]+src.vertices[c])/3;
                var ahead=src.normals[a];ahead.y=0;
                if(ahead.sqrMagnitude<.25f)continue;
                var key=new Vector3Int(Mathf.FloorToInt(centre.x/4.5f),Mathf.RoundToInt((centre.y-above)/3),Mathf.FloorToInt(centre.z/4.5f));
                found.TryGetValue(key,out var sum);
                centre.y+=1.5f-above;
                found[key]=(sum.at+centre,sum.ahead+ahead.normalized,sum.count+1,(int)(uv.x%1000));
            }
            if(found.Count==0)return;
            var list=new HomeLight[found.Count];
            int n=0;
            foreach(var f in found.Values)
                list[n++]=new HomeLight{at=f.at/f.count,ahead=f.ahead.normalized,size=f.shop,kind=2};
            block.shops=list;
        }
        // 0 by day, up from sunset with the lights inside.
        static float ShopDark=>Mathf.Max(NightRig.Ramp(.02f,.45f,Valley.Night),.6f*NightRig.Ramp(.7f,.95f,Valley.Dusk));
        const float ShopReach=44;
        void ShopSpill(Vector3 eye){
            Shops12Spill(eye);
            if(Valley.Off("shopfronts"))return;
            float dark=ShopDark,hour=ShopHour;
            if(dark<=0)return;
            foreach(var block in active.Values){
                if(block.shops==null)continue;
                foreach(var shop in block.shops){
                    float x=shop.at.x-eye.x,z=shop.at.z-eye.z,d2=x*x+z*z;
                    if(d2>ShopReach*ShopReach||hour>=ShopCloses((int)shop.size)&&hour<31)continue;
                    float fade=dark*(1-NightRig.Ramp(ShopReach-12,ShopReach,Mathf.Sqrt(d2)))*(1+.2f*Valley.Rain);
                    // Down on the sidewalk in front of the glass.
                    HomeSpillAdd(shop.at+shop.ahead*.55f,shop.ahead,new Vector3(.085f,.052f,.022f)*fade,3.5f,.55f,4.5f*fade);
                }
            }
        }

        // ---- wet streets ----
        // There is no screen space reflection in this project's pipeline asset, so lamps and shop windows are
        // mirrored by hand: a box laid from the light toward the camera, shaded where its mirror image falls.
        const int WetStreaks=160;
        readonly Matrix4x4[] wetPoses=new Matrix4x4[WetStreaks];
        int wetCount;
        Material wetSheen;
        Mesh wetBox;
        bool wetAnnounced,wetMissing;
        void NightTownRelease(){
            Shader.SetGlobalVector(ValleyHomesId,Vector4.zero);Shader.SetGlobalVector(ValleyShopsId,Vector4.zero);
            if(wetSheen)Destroy(wetSheen);if(wetBox)Destroy(wetBox);
        }
        void WetAdd(Vector3 eye,Vector3 source,float ground,Vector3 colour,float halfWidth){
            float x=source.x-eye.x,z=source.z-eye.z,far=Mathf.Sqrt(x*x+z*z);
            if(wetCount>=WetStreaks||far<3||far>95)return;
            colour*=1-NightRig.Ramp(65,95,far);
            var along=new Vector3(x/far,0,z/far);
            // Mirrored in flat ground, the light sits this share of the way out from the eye.
            float high=Mathf.Max(1.2f,eye.y-ground),share=high/(high+Mathf.Max(.3f,source.y-ground));
            float from=far*share*.45f,to=Mathf.Min(far*.96f,far*share*2.6f+4);
            var centre=new Vector3(eye.x,ground+.05f,eye.z)+along*((from+to)*.5f);
            var half=new Vector3(halfWidth*2.2f,1.1f,(to-from)*.5f);
            if(!Valley.Visible(centre,half.z+half.x))return;
            ref var m=ref wetPoses[wetCount++];
            m.m00=source.x;m.m10=source.y;m.m20=source.z;m.m30=0;
            m.m01=colour.x;m.m11=colour.y;m.m21=colour.z;m.m31=0;
            m.m02=half.x;m.m12=half.z;m.m22=halfWidth;m.m32=0;
            m.m03=centre.x;m.m13=centre.y;m.m23=centre.z;m.m33=1;
        }
        void WetDraw(Camera cam){
            if(wetMissing||Valley.Off("wetstreets")||nightRig==null)return;
            float wet=Mathf.Clamp01(damp),lamps=NightRig.Lamps,shops=Valley.Off("shopfronts")?0:ShopDark;
            if(wet<=.02f||lamps<=0&&shops<=0)return;
            if(wetSheen==null){
                wetSheen=Valley.NewMaterial("WetSheen");
                if(wetSheen==null||wetSheen.shader.name!="Amherst/Fx/WetSheen"){
                    Debug.LogWarning("AMHERST wet streets: shader material missing, staying off");wetMissing=true;return;
                }
                var v=new Vector3[8];
                for(int i=0;i<8;i++)v[i]=new Vector3((i&1)*2-1,(i>>1&1)*2-1,(i>>2&1)*2-1);
                wetBox=new Mesh{name="Wet streak box",vertices=v,triangles=new[]{
                    0,2,3,0,3,1, 4,5,7,4,7,6, 0,1,5,0,5,4, 2,6,7,2,7,3, 0,4,6,0,6,2, 1,3,7,1,7,5}};
                wetBox.bounds=new Bounds(Vector3.zero,Vector3.one*2);
            }
            wetCount=0;
            var eye=cam.transform.position;
            if(lamps>0)foreach(var pair in nightRig.lamps)foreach(var lamp in pair.Value)
                WetAdd(eye,lamp.lens,lamp.ground.y,new Vector3(.62f,.43f,.21f)*(lamps*wet),.32f);
            if(shops>0){
                float hour=ShopHour;
                foreach(var block in active.Values){
                    if(block.shops==null)continue;
                    foreach(var shop in block.shops){
                        if(hour>=ShopCloses((int)shop.size)&&hour<31)continue;
                        WetAdd(eye,shop.at+shop.ahead*.1f,shop.at.y-1.5f,new Vector3(.17f,.105f,.045f)*(shops*wet),1.05f);
                    }
                }
            }
            if(wetCount==0)return;
            var args=new RenderParams(wetSheen){camera=cam,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                worldBounds=new Bounds(eye,Vector3.one*600)};
            Graphics.RenderMeshInstanced(args,wetBox,0,wetPoses,wetCount);
            if(!wetAnnounced&&wet>.9f){
                wetAnnounced=true;
                Debug.Log($"AMHERST wet streets: {wetCount} reflected lights");
            }
        }
    }
}
