using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Homes after dark: which record-built houses and windows are lit as the evening goes on, the porch lamp beside
// each front door, and the warm light both throw on wall, porch, steps and ground. -nonighthomes turns it off
// (together with the extra street lamps and the softer moonlight).
namespace Amherst {
    // One source of spilled light. Kind 0 is a ground floor window, 1 a porch lamp.
    internal struct HomeLight {
        internal Vector3 at,ahead;
        internal float size;
        internal byte rank,kind;
    }
    internal static class HomeHours {
        // Share of houses with somebody up, share of their windows lit, share of porch lamps on.
        static readonly float[] Hour={12,16,17,18,19,21,22,23,25,27,29,31,32,36};
        static readonly float[] Home={.12f,.2f,.5f,.74f,.88f,.84f,.66f,.42f,.14f,.07f,.14f,.44f,.22f,.12f};
        static readonly float[] Window={.2f,.25f,.38f,.48f,.56f,.52f,.42f,.3f,.2f,.18f,.25f,.38f,.26f,.2f};
        static readonly float[] Porch={.3f,.35f,.5f,.66f,.72f,.68f,.58f,.45f,.28f,.24f,.24f,.3f,.2f,.3f};
        internal static Vector3 At(float clock){
            float h=clock<12?clock+24:clock;
            int i=1;
            while(i<Hour.Length-1&&h>Hour[i])i++;
            float t=Mathf.Clamp01((h-Hour[i-1])/(Hour[i]-Hour[i-1]));
            return new Vector3(Mathf.Lerp(Home[i-1],Home[i],t),Mathf.Lerp(Window[i-1],Window[i],t),Mathf.Lerp(Porch[i-1],Porch[i],t));
        }
        // High nibble: the house. Low nibble: the window within it. The same test runs in HomeGlass.shader.
        // 255 is a shop window: lit while shops are open, not by the house's hours.
        internal static bool Lit(byte rank,in Vector3 share)=>rank==Shop?ShopsOpen:((rank>>4)+.5f)/16<share.x&&((rank&15)+.5f)/16<share.y;
        internal const byte Shop=255;
        internal static bool ShopsOpen;
        internal static byte Rank(float house,float window){
            int r=Mathf.Clamp((int)(house*16),0,15)*16+Mathf.Clamp((int)(window*16),0,15);
            return (byte)Mathf.Min(r,254);
        }
    }

    public sealed partial class Neighborhood {
        const int HomeSpills=384,HomeRealLights=3;
        const float HomeSpillRange=85;
        bool homesOn;
        Material homeGlass,homeShell,homeSpill,homeSpillSoft;
        Mesh homeBox;
        readonly Matrix4x4[] homePoses=new Matrix4x4[HomeSpills];
        int homeCount;
        readonly Matrix4x4[] homeCoronas=new Matrix4x4[HomeSpills];
        int homeCoronaCount;
        readonly List<Vector4> homeOldPorches=new List<Vector4>(64);   // porch lamps of the older house kit
        readonly List<Vector3> homeOldAhead=new List<Vector3>(64);
        Light[] homeLights;
        GameObject homeRoot;
        readonly float[] homeNearest=new float[HomeRealLights];
        readonly HomeLight[] homeNearestAt=new HomeLight[HomeRealLights];
        int homeWindowsLit,homePorchesLit;
        bool homeAnnounced;
        Vector3 homeShare;

        void HomesInit(){
            homesOn=!Valley.Off("nighthomes")&&!Valley.Off(Valley.Sys.Night);
            if(!homesOn)return;
            homeGlass=Valley.NewMaterial("HomeGlass");homeShell=Valley.NewMaterial("HomeGlass");homeSpill=Valley.NewMaterial("HomeSpill");
            if(homeGlass==null||homeSpill==null||homeGlass.shader.name!="Amherst/Fx/HomeGlass"||homeSpill.shader.name!="Amherst/Fx/HomeSpill"){
                Debug.LogWarning("AMHERST night homes: shader materials missing, staying off");homesOn=false;return;
            }
            homeShell.SetFloat("_Shell",1);
            var v=new Vector3[8];
            for(int i=0;i<8;i++)v[i]=new Vector3((i&1)*2-1,(i>>1&1)*2-1,(i>>2&1)*2-1);
            // Faces wound to look outward, so that Cull Front leaves the far side.
            homeBox=new Mesh{name="Home light box",vertices=v,triangles=new[]{
                0,2,3,0,3,1, 4,5,7,4,7,6, 0,1,5,0,5,4, 2,6,7,2,7,3, 0,4,6,0,6,2, 1,3,7,1,7,5}};
            homeBox.bounds=new Bounds(Vector3.zero,Vector3.one*2);
            homeRoot=new GameObject("Porch lamps");
            homeLights=new Light[HomeRealLights];
            for(int i=0;i<HomeRealLights;i++){
                var go=new GameObject("Porch lamp "+i);go.transform.SetParent(homeRoot.transform,false);
                var light=go.AddComponent<Light>();light.type=LightType.Spot;
                var hd=go.AddComponent<HDAdditionalLightData>();
                light.lightUnit=LightUnit.Candela;light.spotAngle=165;light.innerSpotAngle=80;light.range=6.5f;
                light.color=new Color(1,.68f,.36f);light.useColorTemperature=false;light.shadows=LightShadows.None;
                light.intensity=0;hd.volumetricDimmer=0;hd.affectsVolumetric=false;light.enabled=false;
                homeLights[i]=light;
            }
        }
        void HomesRelease(){
            if(homeGlass)Destroy(homeGlass);if(homeShell)Destroy(homeShell);if(homeSpill)Destroy(homeSpill);
            if(homeBox)Destroy(homeBox);if(homeRoot)Destroy(homeRoot);
        }
        // 0 by day .. 1 in the dark, continuous with the clock.
        static float HomeDark=>NightRig.Ramp(.02f,.55f,Valley.Night);

        // Before the houses are drawn: this frame's shares.
        void HomesBegin(){
            if(!homesOn)return;
            homeShare=HomeHours.At(Valley.Hour);
            var v=new Vector4(homeShare.x,homeShare.y,.47f*HomeDark,0);
            homeGlass.SetVector("_Homes",v);homeShell.SetVector("_Homes",v);
            NightTownShares();
        }
        // Colour, radius and strength of one light, into the spill batch.
        void HomeSpillAdd(Vector3 at,Vector3 ahead,Vector3 colour,float radius,float back,float gain){
            if(homeCount>=HomeSpills||!Valley.Visible(at,radius*1.75f))return;
            ref var m=ref homePoses[homeCount++];
            m.m00=ahead.x;m.m10=ahead.y;m.m20=ahead.z;m.m30=0;
            m.m01=colour.x;m.m11=colour.y;m.m21=colour.z;m.m31=0;
            m.m02=radius;m.m12=back;m.m22=gain;m.m32=0;
            m.m03=at.x;m.m13=at.y;m.m23=at.z;m.m33=1;
        }
        void HomePorch(Vector3 at,Vector3 ahead,float fade,float power){
            float wet=1+.25f*Valley.Rain;
            // the wash on wall, floor and step close by, then the wider, weaker spread onto lawn and walk
            HomeSpillAdd(at,ahead,new Vector3(.17f,.08f,.024f)*(fade*power*wet),3.6f,.75f,6.5f*fade*power);
            HomeSpillAdd(at+ahead*1.3f+Vector3.down*.55f,ahead,new Vector3(.052f,.028f,.009f)*(fade*power*wet),5.4f,.6f,2.8f*fade*power);
            if(homeCoronaCount<homeCoronas.Length&&Valley.Visible(at,1)){
                float g=fade*power;
                NightInstance(ref homeCoronas[homeCoronaCount++],at,.17f,.22f,0,2.1f*g,1.3f*g,.56f*g,0);
            }
        }
        // After NightDraw and FabricDraw: gather and draw everything that lands.
        void HomesDraw(Camera cam){
            if(!homesOn)return;
            float dark=HomeDark;
            homeCount=homeCoronaCount=0;homeWindowsLit=homePorchesLit=0;
            for(int i=0;i<HomeRealLights;i++)homeNearest[i]=float.MaxValue;
            if(dark>0){
                var eye=cam.transform.position;
                var forward=cam.transform.forward;forward.y=0;
                var focus=eye+forward.normalized*8;
                foreach(var live in fabricLive.Values){
                    if(!live.nearShown||live.lights==null||live.bounds.SqrDistance(eye)>HomeSpillRange*HomeSpillRange)continue;
                    foreach(var light in live.lights){
                        float x=light.at.x-eye.x,z=light.at.z-eye.z,d2=x*x+z*z;
                        if(d2>HomeSpillRange*HomeSpillRange)continue;
                        float fade=dark*(1-NightRig.Ramp(62,HomeSpillRange,Mathf.Sqrt(d2)));
                        if(light.kind==0){
                            if(!HomeHours.Lit(light.rank,homeShare))continue;
                            homeWindowsLit++;
                            HomeSpillAdd(light.at+light.ahead*.3f,light.ahead,new Vector3(.068f,.035f,.01f)*(fade*(1+.25f*Valley.Rain)),
                                3.1f+light.size,.62f,3.4f*fade);
                        }else{
                            if(light.rank/255f>=homeShare.z)continue;
                            homePorchesLit++;
                            HomePorch(light.at,light.ahead,fade,1);
                            HomeNearest(light,focus);
                        }
                    }
                }
                for(int i=0;i<homeOldPorches.Count;i++){
                    var at=(Vector3)homeOldPorches[i];
                    homePorchesLit++;
                    HomePorch(at,homeOldAhead[i],dark,homeOldPorches[i].w);
                    HomeNearest(new HomeLight{at=at,ahead=homeOldAhead[i]},focus);
                }
                HandMadeHome(eye,focus,dark);
                ShopSpill(eye);
                if(homeCount>0){
                    var args=new RenderParams(homeSpill){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                        worldBounds=new Bounds(eye,Vector3.one*600)};
                    Graphics.RenderMeshInstanced(args,homeBox,0,homePoses,homeCount);
                }
                if(homeCoronaCount>0&&nightRig!=null){
                    var args=NightArgs(nightRig.glow);args.worldBounds=new Bounds(eye,Vector3.one*600);
                    Graphics.RenderMeshInstanced(args,nightRig.quad,0,homeCoronas,homeCoronaCount);
                }
            }
            homeOldPorches.Clear();homeOldAhead.Clear();
            // Real light for the nearest few porches only, faded by distance so a change of porch is not seen.
            for(int i=0;i<HomeRealLights;i++){
                var light=homeLights[i];
                float level=0;
                if(homeNearest[i]<float.MaxValue){
                    var source=homeNearestAt[i];
                    level=dark*(1-NightRig.Ramp(16,28,Mathf.Sqrt(homeNearest[i])));
                    if(level>.002f){
                        light.transform.SetPositionAndRotation(source.at+source.ahead*.12f,
                            Quaternion.LookRotation((source.ahead*.55f+Vector3.down).normalized,Vector3.up));
                        light.intensity=2600*level;
                    }
                }
                light.enabled=level>.002f;
            }
            if(!homeAnnounced&&dark>.5f&&Queued==0&&homePorchesLit+homeWindowsLit>0){
                homeAnnounced=true;
                Debug.Log(FormattableString.Invariant($"AMHERST night homes: hour {Valley.Hour:F1}, homes {homeShare.x:F2}, windows {homeShare.y:F2}, porches {homeShare.z:F2}; near the camera {homeWindowsLit} lit ground windows, {homePorchesLit} porch lamps, {homeCount} light volumes"));
            }
        }
        void HomeNearest(in HomeLight light,Vector3 focus){
            float d=(light.at-focus).sqrMagnitude;
            for(int i=0;i<HomeRealLights;i++){
                if(d>=homeNearest[i])continue;
                for(int k=HomeRealLights-1;k>i;k--){homeNearest[k]=homeNearest[k-1];homeNearestAt[k]=homeNearestAt[k-1];}
                homeNearest[i]=d;homeNearestAt[i]=light;
                return;
            }
        }
        // The painted glass of a shell mesh.
        void HomeShellDraw(FabricLive live,Vector2Int cell){
            var mesh=live.nearShown?live.nearMesh:live.farMesh;
            var subs=live.nearShown?live.nearGlass:live.farGlass;
            if(mesh==null||subs==null||(!live.nearShown&&(live.far==null||!live.far.activeSelf)))return;
            var args=new RenderParams(homeShell){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            var at=Matrix4x4.Translate(new Vector3(cell.x*144+72,0,-(cell.y*144+72)));
            foreach(int s in subs)Graphics.RenderMesh(args,mesh,s,at);
        }
    }

    // Worker side: rank every pane and note where light should land.
    sealed partial class FabricReader {
        readonly List<HomeLight> homeFound=new List<HomeLight>();
        readonly HashSet<int> homeDoors=new HashSet<int>();
        static float HomeHouse(Vector2Int cell,int building)=>Valley.Hash01(cell.x*7919+cell.y*104729,building+5);
        // Lower rooms are lit more often than upper ones.
        static float HomeWindow(Vector2Int cell,Vector3 centre,float above){
            float pick=Valley.Hash01(Mathf.FloorToInt((cell.x*144+72+centre.x)/2.2f)*8191+Mathf.FloorToInt(above/2.8f),
                Mathf.FloorToInt((-(cell.y*144+72)+centre.z)/2.2f));
            return Mathf.Min(.999f,pick*(above<3?.82f:1.2f));
        }
        // Two triangles that share an edge are one painted pane.
        void HomePanes(FabricBuilt built,Vector2Int cell,int building,float ground,int from,int count){
            var index=built.indices;var vertex=built.vertices;
            float house=HomeHouse(cell,building);
            for(int t=from;t+2<from+count;){
                int n=3;
                if(t+5<from+count){
                    int shared=0;
                    for(int i=0;i<3;i++)for(int j=3;j<6;j++)if(index[t+i]==index[t+j])shared++;
                    if(shared>=2)n=6;
                }
                Vector3 centre=Vector3.zero;
                for(int i=0;i<n;i++)centre+=vertex[(int)index[t+i]].position;
                centre/=n;
                byte rank=HomeHours.Rank(house,HomeWindow(cell,centre,centre.y-ground));
                if(set.paneUv)HomePaneUv(built,t,n);
                for(int i=0;i<n;i++){
                    var v=vertex[(int)index[t+i]];
                    v.normal=(v.normal&0x00ffffffu)|(uint)(byte)(sbyte)(rank-127)<<24;
                    vertex[(int)index[t+i]]=v;
                }
                t+=n;
            }
        }
        // For the day glass (FabricGlass.shader): where on its pane each corner is, 0..1 along and up, plus twice
        // the pane's size in centimetres. Along is the same direction as the vertex tangent.
        void HomePaneUv(FabricBuilt built,int from,int count){
            var index=built.indices;var vertex=built.vertices;
            uint packed=vertex[(int)index[from]].normal;
            var along=new Vector3(-(sbyte)(packed>>16),0,(sbyte)packed).normalized;
            float left=float.MaxValue,right=float.MinValue,low=float.MaxValue,high=float.MinValue;
            for(int i=0;i<count;i++){
                var p=vertex[(int)index[from+i]].position;
                float s=Vector3.Dot(p,along);
                left=Mathf.Min(left,s);right=Mathf.Max(right,s);low=Mathf.Min(low,p.y);high=Mathf.Max(high,p.y);
            }
            float wide=Mathf.Round((right-left)*100),tall=Mathf.Round((high-low)*100);
            if(wide<1||tall<1)return;   // lying flat: the shader reads it as plain glass
            for(int i=0;i<count;i++){
                var v=vertex[(int)index[from+i]];
                v.uv=new Vector2((Vector3.Dot(v.position,along)-left)/(right-left)+wide*2,(v.position.y-low)/(high-low)+tall*2);
                vertex[(int)index[from+i]]=v;
            }
        }
        // One kit piece: the rank of a window, and the light of a ground floor window or a front door.
        byte HomePiece(FabricKit kit,Vector2Int cell,int building,float ground,in Matrix4x4 pose){
            string name=kit.name;
            Vector3 right=pose.GetColumn(0),ahead=-(Vector3)pose.GetColumn(2).normalized,foot=pose.GetColumn(3);
            float width=kit.width*right.magnitude,height=kit.height*((Vector3)pose.GetColumn(1)).magnitude;
            var local=foot-new Vector3(cell.x*144+72,0,-(cell.y*144+72));
            if(name.StartsWith("door_")){
                if(foot.y-ground<2.6f&&homeDoors.Add(building))
                    homeFound.Add(new HomeLight{kind=1,size=width,ahead=ahead,
                        at=foot+right.normalized*(width*.5f+.24f)+Vector3.up*2.02f+ahead*.16f,
                        rank=(byte)(Valley.Hash01(cell.x*31+cell.y*977,building+11)*255)});
                return 0;
            }
            var centre=local+Vector3.up*(height*.5f);
            float above=centre.y-ground;
            byte rank=HomeHours.Rank(HomeHouse(cell,building),HomeWindow(cell,centre,above));
            if(name.StartsWith("storefront")&&!Valley.Off("shopfronts"))rank=HomeHours.Shop;
            if(above<3)homeFound.Add(new HomeLight{kind=0,size=width,ahead=ahead,at=foot+Vector3.up*(height*.5f),rank=rank});
            return rank;
        }
        static bool HomeGlazed(string name)=>name.StartsWith("win")||name.StartsWith("dorm_window")||name.StartsWith("lab_window")||
            name.StartsWith("storefront")||name.StartsWith("punched_")||name.StartsWith("ribbon_")||name.StartsWith("curtain_");
    }
    sealed partial class FabricBuilt { internal HomeLight[] lights; }
}
