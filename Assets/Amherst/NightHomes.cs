using System;
using System.Collections.Generic;
using UnityEngine;

// Homes after dark: which record-built houses and windows are lit as the evening goes on, the porch lamp beside
// each front door, and the warm light both throw on wall, porch, steps and ground.
namespace Amherst {
    // A source recorded on the original window or fixture geometry.
    internal struct HomeLight {
        internal Vector3 at,ahead;
        internal float size;
        internal byte rank;
        internal HomeLightKind kind;
    }
    internal enum HomeLightKind : byte { Window, Porch, ShopWindow, Sign, WallPack }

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
        // High nibble: the house. Low nibble: the window within it.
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
        const int HomeRealLights=16;
        const float HomeFixtureReach=85;
        static readonly int FixtureEmission=Shader.PropertyToID("_EmissionColor");
        static readonly Color PorchColour=new Color(1,.68f,.36f);
        static readonly Color ShopColour=new Color(1,.8f,.56f);
        static readonly Color WallPackColour=new Color(1,.79f,.44f);
        bool homesOn;
        Light homeSpot;
        Light[] homeLights;
        GameObject homeRoot;
        Props22 homeLenses;
        Mesh homeLens;
        Material homeLensMaterial;
        MaterialPropertyBlock homeLensProperties;
        readonly float[] homeNearest=new float[HomeRealLights];
        readonly float[] homeNearestLevel=new float[HomeRealLights];
        readonly HomeLight[] homeNearestAt=new HomeLight[HomeRealLights];
        int homeWindowsLit,homePorchesLit;
        bool homeAnnounced;
        Vector3 homeShare;

        void HomesInit(){
            homesOn=!Valley.Failed("night");
            if(!homesOn||Valley.Headless)return;
            var fixture=Resources.Load<GameObject>("TownLight/FixtureSpot");
            if(!fixture||!fixture.TryGetComponent(out homeSpot)||homeSpot.type!=LightType.Spot){
                Debug.LogError("AMHERST night: the home and shop Light prefab is missing or invalid");
                return;
            }
            homeRoot=new GameObject("Home and shop fixtures");
            homeRoot.transform.SetParent(transform,false);
            homeLights=new Light[HomeRealLights];
            for(int i=0;i<HomeRealLights;i++){
                var light=Instantiate(homeSpot,homeRoot.transform).TownLight();
                light.name="Fixture light "+i;
                homeLights[i]=light;
            }

            var primitive=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            primitive.SetActive(false);
            homeLens=primitive.GetComponent<MeshFilter>().sharedMesh;
            Destroy(primitive);
            homeLenses=new Props22("Fixture lenses",96,false);
            homeLensMaterial=Valley.NewMaterial("FabricGlow");
            homeLensMaterial.SetColor("_BaseColor",new Color(.4f,.35f,.27f));
            homeLensMaterial.SetFloat("_Smoothness",.66f);
            LitGlow.Shown(homeLensMaterial,Color.white);
            homeLensProperties=new MaterialPropertyBlock();
        }
        void HomesRelease(){
            homeLenses?.Dispose();
            if(homeLensMaterial)Destroy(homeLensMaterial);
            if(homeRoot)Destroy(homeRoot);
        }
        static float HomeDark=>NightRig.Ramp(.02f,.55f,Valley.Night);

        void HomesBegin(){
            if(!homesOn)return;
            homeShare=HomeHours.At(Valley.Hour);
            NightTownShares();
        }

        void HomePorch(in HomeLight source,Vector3 focus,float level){
            HomeNearest(source,focus,level);
            HomeLens(source.at,source.ahead,new Vector3(.095f,.14f,.024f),PorchColour,2.1f*level);
            homePorchesLit++;
        }
        bool HomeLens(Vector3 at,Vector3 ahead,Vector3 size,Color colour,float level){
            if(level<=.002f||!Valley.Visible(at,.3f))return false;
            var slot=homeLenses.Rent();
            if(slot==null)return false;
            homeLensProperties.SetColor(FixtureEmission,colour*level);
            slot.Bind(homeLens,homeLensMaterial,homeLensProperties);
            slot.Place(Matrix4x4.TRS(at,Quaternion.LookRotation(ahead),size));
            return true;
        }

        void HomesDraw(Camera cam){
            if(homeLights==null)return;
            float dark=HomeDark;
            homeWindowsLit=homePorchesLit=0;
            Array.Fill(homeNearest,float.MaxValue);
            var eye=cam.transform.position;
            var forward=cam.transform.forward;forward.y=0;
            var focus=eye+forward.normalized*8;
            if(dark>0){
                foreach(var live in fabricLive.Values){
                    if(!live.nearShown||live.lights==null||live.bounds.SqrDistance(eye)>HomeFixtureReach*HomeFixtureReach)continue;
                    foreach(var source in live.lights){
                        float d2=(source.at-eye).sqrMagnitude;
                        if(d2>HomeFixtureReach*HomeFixtureReach)continue;
                        float fade=dark*(1-NightRig.Ramp(62,HomeFixtureReach,Mathf.Sqrt(d2)));
                        if(source.kind==HomeLightKind.Window){
                            if(!HomeHours.Lit(source.rank,homeShare))continue;
                            homeWindowsLit++;
                            HomeNearest(source,focus,.7f*fade);
                        }else if(source.rank/255f<homeShare.z){
                            HomePorch(source,focus,fade);
                        }
                    }
                }
                GatherOldPorches(eye,focus,dark);
                HandMadeHome(eye,focus,dark);
                FrontPorchLights22(focus);
            }
            ShopLights(eye,focus);
            Shops12Fixtures(eye,focus);
            homeLenses.End();
            ApplyHomeLights();
            if(!homeAnnounced&&dark>.5f&&Queued==0&&homePorchesLit+homeWindowsLit>0){
                homeAnnounced=true;
                Debug.Log(FormattableString.Invariant($"AMHERST night homes: hour {Valley.Hour:F1}, homes {homeShare.x:F2}, windows {homeShare.y:F2}, porches {homeShare.z:F2}; near the camera {homeWindowsLit} lit ground windows, {homePorchesLit} porch lamps"));
            }
        }

        void ApplyHomeLights(){
            // Fade the outermost fixtures before reusing the slots.
            float edge=Mathf.Min(ShopReach,Mathf.Sqrt(homeNearest[HomeRealLights-1]));
            for(int i=0;i<HomeRealLights;i++){
                var light=homeLights[i];
                float level=homeNearestLevel[i]*(1-NightRig.Ramp(edge*.6f,edge,Mathf.Sqrt(homeNearest[i])));
                bool on=level>.002f;
                if(light.enabled!=on)light.enabled=on;
                if(!on)continue;
                var source=homeNearestAt[i];
                var ahead=source.ahead;
                var aim=ahead*.55f+Vector3.down;
                float offset=.06f,angle=homeSpot.spotAngle,range=homeSpot.range,intensity=homeSpot.intensity;
                Color colour=homeSpot.color;
                switch(source.kind){
                    case HomeLightKind.Window:
                        range=3.8f;intensity=Homecoming.LampLight(620);offset=.15f;angle=120;
                        break;
                    case HomeLightKind.ShopWindow:
                        range=11;intensity=Homecoming.LampLight(3000);offset=.18f;colour=ShopColour;
                        break;
                    case HomeLightKind.Sign:
                        range=4.5f;intensity=Homecoming.LampLight(920);angle=115;aim=Vector3.down-ahead*.4f;
                        break;
                    case HomeLightKind.WallPack:
                        range=7;intensity=Homecoming.LampLight(1950);angle=130;colour=WallPackColour;
                        break;
                }
                light.transform.SetPositionAndRotation(source.at+ahead*offset,Quaternion.LookRotation(aim));
                light.range=range;light.spotAngle=angle;
                light.innerSpotAngle=angle*(homeSpot.innerSpotAngle/homeSpot.spotAngle);
                light.color=colour;light.intensity=intensity*level;
            }
        }

        void HomeNearest(in HomeLight source,Vector3 focus,float level){
            if(level<=.002f||source.ahead.sqrMagnitude<.25f)return;
            float d=(source.at-focus).sqrMagnitude;
            if(d>=ShopReach*ShopReach)return;
            for(int i=0;i<HomeRealLights;i++){
                if(d>=homeNearest[i])continue;
                for(int k=HomeRealLights-1;k>i;k--){
                    homeNearest[k]=homeNearest[k-1];
                    homeNearestAt[k]=homeNearestAt[k-1];
                    homeNearestLevel[k]=homeNearestLevel[k-1];
                }
                homeNearest[i]=d;homeNearestAt[i]=source;homeNearestLevel[i]=level;
                return;
            }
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
                HomePaneUv(built,t,n,rank);
                t+=n;
            }
        }
        // Each rank has one tile in the Lit base map and one texel in the emission mask.
        void HomePaneUv(FabricBuilt built,int from,int count,byte rank){
            var index=built.indices;var vertex=built.vertices;
            uint packed=vertex[(int)index[from]].normal;
            var along=new Vector3(-(sbyte)(packed>>16),0,(sbyte)packed).normalized;
            float left=float.MaxValue,right=float.MinValue,low=float.MaxValue,high=float.MinValue;
            for(int i=0;i<count;i++){
                var p=vertex[(int)index[from+i]].position;
                float s=Vector3.Dot(p,along);
                left=Mathf.Min(left,s);right=Mathf.Max(right,s);low=Mathf.Min(low,p.y);high=Mathf.Max(high,p.y);
            }
            float width=Mathf.Max(right-left,.01f),height=Mathf.Max(high-low,.01f);
            for(int i=0;i<count;i++){
                var v=vertex[(int)index[from+i]];
                v.at=FabricVertex.Pane(rank,(Vector3.Dot(v.position,along)-left)/width,(v.position.y-low)/height);
                vertex[(int)index[from+i]]=v;
            }
        }
        // Scheduled and motion-triggered light share the same glass.
        void Porch158Lamp(FabricBuilt built,int building,Vector3 at,Vector3 face){
            var cell=built.cell;
            byte rank=(byte)(Valley.Hash01(cell.x*31+cell.y*977,building+11)*255);
            homeFound.Add(new HomeLight{kind=HomeLightKind.Porch,at=at,ahead=face,rank=rank});
            if(FrontSite22.Reading)built.AddFront22(FrontKind22.Porch,at,face,Valley.Hash01(at.x,at.z,220),rank:rank);
        }

        byte HomePiece(FabricKit kit,Vector2Int cell,int building,float ground,in Matrix4x4 pose){
            string name=kit.name;
            Vector3 ahead=-(Vector3)pose.GetColumn(2).normalized,foot=pose.GetColumn(3);
            float height=kit.height*((Vector3)pose.GetColumn(1)).magnitude;
            var local=foot-new Vector3(cell.x*144+72,0,-(cell.y*144+72));
            var centre=local+Vector3.up*(height*.5f);
            float above=centre.y-ground;
            byte rank=HomeHours.Rank(HomeHouse(cell,building),HomeWindow(cell,centre,above));
            if(name.StartsWith("storefront"))rank=HomeHours.Shop;
            if(above<3)homeFound.Add(new HomeLight{kind=HomeLightKind.Window,ahead=ahead,at=foot+Vector3.up*(height*.5f),rank=rank});
            return rank;
        }
        static bool HomeGlazed(string name)=>name.StartsWith("win")||name.StartsWith("dorm_window")||name.StartsWith("lab_window")||
            name.StartsWith("storefront")||name.StartsWith("punched_")||name.StartsWith("ribbon_")||name.StartsWith("curtain_");
    }
    sealed partial class FabricBuilt { internal HomeLight[] lights; }
}
