using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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
        // High nibble: the house. Low nibble: the window within it. Painted glass looks up these two ranks in a 16 by 16 emission map.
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
        Material homeGlass,homeShell;
        PaneBatch homePanes;
        Texture2D homeRanks;
        readonly Color32[] homePixels=new Color32[256];
        int homeMask=-1;
        EffectCards homeWashes;
        int homeCount;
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
            homeGlass=Valley.NewMaterial("HomeGlass");homeShell=Valley.NewMaterial("HomeGlass");var homeSpill=Valley.NewMaterial("HomeSpill");
            if(homeGlass==null||homeShell==null||homeSpill==null||!homeGlass.shader.isSupported||homeGlass.shader.name!="Universal Render Pipeline/Lit"||!homeSpill.shader.isSupported){
                Debug.LogWarning("AMHERST night homes: shader materials missing, staying off");homesOn=false;return;
            }
            if(!Valley.Off("paneglow")){
                homePanes=new PaneBatch(homeGlass,false);
                homeRanks=new Texture2D(16,16,TextureFormat.RGBA32,false,true){name="House ranks",filterMode=FilterMode.Point};
                homeShell.SetTexture("_BaseMap",homeRanks);
                homeShell.SetTexture("_EmissionMap",homeRanks);
                homeMask=-1;
            }
            homeWashes=new EffectCards(homeSpill,EffectCards.Shape.Pool);
            homeRoot=new GameObject("Porch lamps");
            homeLights=new Light[HomeRealLights];
            for(int i=0;i<HomeRealLights;i++){
                var go=new GameObject("Porch lamp "+i);go.transform.SetParent(homeRoot.transform,false);
                var light=go.AddComponent<Light>();light.type=LightType.Spot;
                light.spotAngle=165;light.innerSpotAngle=80;light.range=6.5f;
                light.color=new Color(1,.68f,.36f);light.useColorTemperature=false;light.shadows=LightShadows.None;
                light.intensity=0;light.enabled=false;
                homeLights[i]=light;
            }
        }
        void HomesRelease(){
            homePanes?.Release();homePanes=null;if(homeRanks)Destroy(homeRanks);
            if(homeGlass)Destroy(homeGlass);if(homeShell)Destroy(homeShell);homeWashes?.Release();
            if(homeRoot)Destroy(homeRoot);
        }
        // 0 by day .. 1 in the dark, continuous with the clock.
        static float HomeDark=>NightRig.Ramp(.02f,.55f,Valley.Night);

        // Before the houses are drawn: this frame's shares.
        void HomesBegin(){
            if(!homesOn)return;
            homeShare=HomeHours.At(Valley.Hour);
            if(homePanes!=null&&HomeDark>0)HomeRankMap();
            NightTownShares();
        }
        // Colour, radius and strength of one light, into the spill batch.
        void HomeSpillAdd(Vector3 at,Vector3 ahead,Vector3 colour,float radius,float back,float gain){
            if(homeCount>=HomeSpills||!Valley.Visible(at,radius*1.75f))return;
            homeCount++;
            // Approximate the two receivers separately. The wall wash is narrower
            // than the outer pool so it stays close to the window or porch.
            var side=Vector3.Cross(Vector3.up,ahead).normalized;
            float fog=Mathf.Exp(-Vector3.Distance(at,Valley.CamPos)*Valley.FogDensity);
            var tint=new Color(colour.x,colour.y,colour.z,fog*Mathf.Min(back,1)*1.6f);
            float width=radius*.55f;
            homeWashes.Quad(at,side*width,Vector3.up*width,tint);
            var centre=at+ahead*(radius*.34f);
            float Height(Vector3 pos)=>Data.Height(new Vector2(pos.x,-pos.z));
            centre.y=Height(centre)+.06f;
            float h=Mathf.Abs(at.y-centre.y);
            if(h>=radius)return;
            float reach=Mathf.Sqrt(radius*radius-h*h);
            var x=side*(reach*.78f);
            var z=ahead*(reach*.65f);
            x.y=(Height(centre+x)-Height(centre-x))*.5f;
            z.y=(Height(centre+z)-Height(centre-z))*.5f;
            float fall=1-h*h/(radius*radius);
            tint.a=fog*fall*fall*1.6f/(1+.22f*h*h);
            // Estimate the old destination gain against a dim neutral surface.
            tint.r+=gain*.012f;tint.g+=gain*.012f;tint.b+=gain*.012f;
            homeWashes.Quad(centre,x,z,tint);
        }
        void HomePorch(Vector3 at,Vector3 ahead,float fade,float power){
            float wet=1+.25f*Valley.Rain;
            // the wash on wall, floor and step close by, then the wider, weaker spread onto lawn and walk
            HomeSpillAdd(at,ahead,new Vector3(.17f,.08f,.024f)*(fade*power*wet),3.6f,.75f,6.5f*fade*power);
            HomeSpillAdd(at+ahead*1.3f+Vector3.down*.55f,ahead,new Vector3(.052f,.028f,.009f)*(fade*power*wet),5.4f,.6f,2.8f*fade*power);
            if(nightRig!=null&&homeCoronaCount<HomeSpills&&Valley.Visible(at,1)){
                float g=fade*power;
                homeCoronaCount++;nightRig.porches.Night(at,.17f,.22f,0,2.1f*g,1.3f*g,.56f*g);
            }
        }
        // After NightDraw and FabricDraw: gather and draw everything that lands.
        void HomesDraw(Camera cam){
            if(!homesOn)return;
            float dark=HomeDark;
            homeCount=homeCoronaCount=0;homeWindowsLit=homePorchesLit=0;
            for(int i=0;i<HomeRealLights;i++)homeNearest[i]=float.MaxValue;
            if(dark>0){
                homeWashes.Begin(cam);nightRig?.porches.Begin(cam);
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
                homeWashes.Draw(cam);
                if(homeCoronaCount>0)nightRig.porches.Draw(cam);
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
                        light.intensity=Homecoming.LampLight(2600)*level;
                    }
                }
                light.enabled=level>.002f;
            }
            if(!homeAnnounced&&dark>.5f&&Queued==0&&homePorchesLit+homeWindowsLit>0){
                homeAnnounced=true;
                Debug.Log(FormattableString.Invariant($"AMHERST night homes: hour {Valley.Hour:F1}, homes {homeShare.x:F2}, windows {homeShare.y:F2}, porches {homeShare.z:F2}; near the camera {homeWindowsLit} lit ground windows, {homePorchesLit} porch lamps, {homeCount} light washes"));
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
        static float HomeSeed(float x,float y,float z){
            x=Mathf.Repeat(x*.1031f,1);y=Mathf.Repeat(y*.1031f,1);z=Mathf.Repeat(z*.1031f,1);
            float d=x*(z+31.32f)+y*(y+31.32f)+z*(x+31.32f);
            x+=d;y+=d;z+=d;
            return Mathf.Repeat((x+y)*z,1);
        }
        void HomeKitLight(FabricShape shape,in Matrix4x4 m,Vector3 eye){
            float x=Mathf.Floor(m.m03*4+.5f),y=Mathf.Floor(m.m13*4+.5f),z=Mathf.Floor(m.m23*4+.5f);
            float seed=HomeSeed(x,y,z),style=HomeSeed(z+17,x+17,y+17);
            int tint=seed>=.95f?3:seed>=.8f?2:seed>.275f?1:0;
            int cloth=style<.34f?0:style<.56f?1:style<.72f?2:3;
            float level=Mathf.Repeat(seed*13.7f,1);
            for(int s=0,start=0;s<shape.slots.Length;start+=shape.counts[s],s++){
                if(!fabric.slots[shape.slots[s]].EndsWith("glass"))continue;
                for(int j=start;j<start+shape.counts[s];j++){
                    var p=shape.position[shape.index[j]];
                    homePanes.Add(m.MultiplyPoint3x4(p),new Vector2(p.x+.5f,p.y/1.45f),tint,cloth,level,eye);
                }
            }
        }
        // The shader used inclusive half-bin thresholds for painted panes. Update
        // the tiny lookup only when a row or column actually switches.
        void HomeRankMap(){
            int rows=Mathf.FloorToInt(homeShare.x*16+.5f),cols=Mathf.FloorToInt(homeShare.y*16+.5f);
            LitGlow.Shown(homeShell,Color.white*(.47f*HomeDark*1.12f));
            if(homeMask==rows*17+cols)return;
            homeMask=rows*17+cols;
            for(int r=0;r<256;r++){
                float seed=HomeSeed(r,r*.37f,7);
                var tone=Color.Lerp(new Color(1,.38f,.07f),new Color(1,.55f,.2f),NightRig.Ramp(0,.55f,seed));
                if(seed>=.8f)tone=seed>=.95f?new Color(.46f,.6f,.95f):new Color(1,.72f,.42f);
                tone*=(.5f+.62f*Mathf.Repeat(seed*13.7f,1))/1.12f;
                tone.a=1;
                homePixels[r]=(r>>4)<rows&&(r&15)<cols?tone:Color.clear;
            }
            homeRanks.SetPixels32(homePixels);homeRanks.Apply(false,false);
        }
        // Keep the daytime palette and day-glass UVs untouched. Build just the
        // painted triangles once at stream-in, slightly clear of the wall.
        Mesh HomeOverlay(FabricBuilt built){
            var positions=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();
            for(int s=0,start=0;s<built.slots.Length;start+=built.counts[s],s++){
                if(!fabric.slots[built.slots[s]].EndsWith("glass"))continue;
                for(int j=start;j<start+built.counts[s];j++){
                    var v=built.vertices[(int)built.indices[j]];
                    uint packed=v.normal;
                    var normal=new Vector3((sbyte)packed,(sbyte)(packed>>8),(sbyte)(packed>>16)).normalized;
                    int rank=127+(sbyte)(packed>>24);
                    positions.Add(v.position+normal*.014f);normals.Add(normal);
                    uv.Add(new Vector2(((rank&15)+.5f)/16,((rank>>4)+.5f)/16));
                }
            }
            if(positions.Count==0)return null;
            var mesh=new Mesh{name="Painted window light",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            var indices=new int[positions.Count];
            for(int i=0;i<indices.Length;i++)indices[i]=i;
            mesh.SetTriangles(indices,0);mesh.UploadMeshData(true);
            return mesh;
        }
        void HomeShellDraw(FabricLive live,Vector2Int cell){
            var mesh=live.nearShown?live.nearGlass:live.farGlass;
            if(!mesh||(!live.nearShown&&(live.far==null||!live.far.activeSelf)))return;
            var args=new RenderParams(homeShell){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            var at=Matrix4x4.Translate(new Vector3(cell.x*144+72,0,-(cell.y*144+72)));
            Graphics.RenderMesh(args,mesh,0,at);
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
