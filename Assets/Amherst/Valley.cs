using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // The shared blackboard of the detail pass. Every new system reads the
    // town's state from here instead of reaching into another system.
    // Homecoming (Hooks.cs) refreshes it twice a frame: before the simulation
    // step (weather, clock, wind) and after it (player, camera, wheels, traffic).
    // Map space is Vector2 (x east, y south) in metres. World space is
    // (x, height, -y). Fields named *Map are map space, all others are world.
    public static class Valley
    {
        // ---------------------------------------------------------------
        // Systems and switches
        // ---------------------------------------------------------------
        // The eleven systems of the detail pass. Use these ids with Off(int).
        public static class Sys {
            public const int Light=0,Night=1,Folk=2,Traffic=3,CarFeel=4,Audio=5,Kerbside=6,Roadwear=7,Nature=8,Play=9,Errands=10,Missions=11;
        }
        public const int SystemCount=12;
        // Lower-case system names, indexed by the Sys constants. "-no<name>" on the command line turns one off.
        public static readonly string[] SystemNames={"light","night","folk","traffic","carfeel","audio","kerbside","roadwear","nature","play","errands","missions"};
        static readonly string[] args=Environment.GetCommandLineArgs();
        static readonly bool[] systemOff=new bool[SystemCount];
        static readonly Dictionary<string,bool> named=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> t1Failures=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static float quality=1;

        // True under -amherstTest: scripted input, no saves. New systems must stay deterministic.
        public static readonly bool Testing;
        // True when every new system must stay off: -classic, or any -amherstTest harness that passes neither -shotTour nor -detail.
        public static readonly bool Classic;
        // True when there is no graphics device: a dedicated server, or -batchmode -nographics.
        // Read once, when the game starts (not in a static constructor: Unity forbids that). Drawing passes return at the top when this is true. A normal game leaves it false.
        public static bool Headless{get;private set;}
        // Not in the static constructor: a worker thread can run that one, and asking for the device there crashes the player.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ReadHeadless(){Headless=SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null;}
        // Density and detail scalar, .35 (lowest) to 1 (full). A frame governor drives it; "-quality x" pins the start value.
        public static float Quality{get=>quality;set=>quality=Mathf.Clamp(value,.35f,1);}

        static Valley(){
            Testing=Has("-amherstTest");
            Classic=Has("-classic")||(Testing&&!Has("-shotTour")&&!Has("-detail"));
            for(int i=0;i<SystemCount;i++)systemOff[i]=Classic||Has("-no"+SystemNames[i]);
            int q=Array.FindIndex(args,a=>string.Equals(a,"-quality",StringComparison.OrdinalIgnoreCase));
            if(q>=0&&q+1<args.Length&&float.TryParse(args[q+1],System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,out float pinned))Quality=pinned;
            for(int i=0;i<WheelSurface.Length;i++)WheelSurface[i]=Ground.Asphalt;
        }
        // True when the exact flag (case-insensitive) is on the command line.
        public static bool Has(string flag){
            for(int i=0;i<args.Length;i++)if(string.Equals(args[i],flag,StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }
        // True when one of the eleven systems is off: classic mode, "-no<name>", or it faulted. No allocation.
        public static bool Off(int system)=>system<0||system>=SystemCount||systemOff[system];
        // Same test by name. Also accepts any feature name of your own ("leaffall" honours -noLeafFall). No allocation after the first call.
        public static bool Off(string system){
            if(Classic||string.IsNullOrEmpty(system))return true;
            if(named.TryGetValue(system,out bool off))return off;
            int index=Array.FindIndex(SystemNames,n=>string.Equals(n,system,StringComparison.OrdinalIgnoreCase));
            off=index>=0?systemOff[index]:Has("-no"+system);
            if(index<0)named[system]=off;
            return off;
        }
        public static bool Failed(string name)=>t1Failures.Contains(name);
        // Turn a system or feature off for the rest of the run and log "AMHERST <name> disabled: <reason>" once.
        public static void Disable(string system,string reason){
            if(string.IsNullOrEmpty(system))return;
            t1Failures.Add(system);
            int index=Array.FindIndex(SystemNames,n=>string.Equals(n,system,StringComparison.OrdinalIgnoreCase));
            bool already=index>=0?systemOff[index]:named.TryGetValue(system,out bool off)&&off;
            if(index>=0)systemOff[index]=true;else named[system]=true;
            if(!already)Debug.LogWarning("AMHERST "+system.ToLowerInvariant()+" disabled: "+reason);
        }
        internal static void Disable(int system,string reason){
            if(system>=0&&system<SystemCount)Disable(SystemNames[system],reason);
        }

        // ---------------------------------------------------------------
        // Clock, sun and weather
        // ---------------------------------------------------------------
        // Hour of the day, 0..24. DayCycle writes it; without one it is 13 (day preset) or 17.75 (evening preset).
        public static float Hour=13;
        // 0 in daylight .. 1 at full night. Drives lamps, lit windows, headlights.
        public static float Night;
        // 0..1, peaking around sunrise and sunset.
        public static float Dusk;
        // Unit vector from the ground toward the sun (or the moon at night once DayCycle says so).
        public static Vector3 SunDir=new Vector3(.3f,.74f,.6f);
        // Set true by DayCycle once it owns Hour, Night, Dusk, SunDir, FogColor: the foundation stops writing them.
        public static bool ClockOwned;
        // Goes up by one every time the lighting rig is re-applied (time of day or weather changed). Poll it to refresh.
        public static int LightingSerial;
        // The existing weather index: 0 fair, 1 overcast, 2 rain, 3 valley fog.
        public static int Weather;
        // 0..1 rainfall ramp (the existing "rain" value).
        public static float Rain;
        // 0..1 surface wetness. Equals Rain until a system sets WetOwned and writes a slower drying curve.
        public static float Wet;
        public static bool WetOwned;
        // World-space wind: direction times strength in m/s. A calm deterministic default until ValleyWind sets WindOwned.
        public static Vector3 Wind=new Vector3(2.1f,0,-.7f);
        // 0..1 gust envelope riding on Wind.
        public static float Gust;
        public static bool WindOwned;
        // Colour of distant haze as it appears on screen (display-referred, linear) and its extinction per metre.
        public static Color FogColor=new Color(.6f,.7f,.82f);
        public static float FogDensity=.0005f;

        static float hourRequest=-1;
        static int weatherRequest=-1;
        static bool hourSnap,weatherSnap;
        // Ask for a time of day (menus, harnesses, errands). snap=true means apply at once, with no cross-fade.
        public static void RequestHour(float hour,bool snap=false){hourRequest=Mathf.Repeat(hour,24);hourSnap=snap;}
        // Ask for a weather index 0..3. The foundation applies it on the next frame; snap=true also jumps Rain to its target.
        public static void RequestWeather(int weather,bool snap=false){weatherRequest=Mathf.Clamp(weather,0,3);weatherSnap=snap;}
        // The clock owner calls this every tick; returns true once per request.
        public static bool TakeHour(out float hour,out bool snap){
            hour=hourRequest;snap=hourSnap;
            if(hourRequest<0)return false;
            hourRequest=-1;return true;
        }
        internal static bool TakeWeather(out int weather,out bool snap){
            weather=weatherRequest;snap=weatherSnap;
            if(weatherRequest<0)return false;
            weatherRequest=-1;return true;
        }
        // The default night curve: 0 from 06:30 to 18:15, 1 from 20:00 to 04:45. Use it so every system agrees.
        public static float NightAt(float hour){
            hour=Mathf.Repeat(hour,24);
            return hour<12?1-Mathf.SmoothStep(0,1,(hour-4.75f)/1.75f):Mathf.SmoothStep(0,1,(hour-18.25f)/1.75f);
        }
        // The default twilight curve: 1 at 05:45 and 18:45, fading to 0 about 1.6 hours either side.
        public static float DuskAt(float hour){
            hour=Mathf.Repeat(hour,24);
            float d=Mathf.Min(Mathf.Abs(hour-5.75f),Mathf.Abs(hour-18.75f));
            return 1-Mathf.SmoothStep(0,1,d/1.6f);
        }
        // True for the hours the two-preset game shows as "day" (07:30 to 16:45).
        public static bool DayAt(float hour){hour=Mathf.Repeat(hour,24);return hour>=7.5f&&hour<16.75f;}

        // ---------------------------------------------------------------
        // Frame clock
        // ---------------------------------------------------------------
        // Simulation seconds since the game became playable. Stops while a menu, the map or a postcard is up.
        public static float Time;
        // This frame's simulation step (0 while paused, capped at .066).
        public static float Dt;
        // This frame's real step, also while paused.
        public static float RealDt;
        // Frames since the game became playable.
        public static int Frame;
        // True while a page other than play is open, or a clean postcard frame is being taken.
        public static bool Paused;
        // True when sound must be silent (player mute, or paused).
        public static bool Muted;
        // The open page: 0 play, 1 map, 2 journal, 3 pause, 4..7 play builder pages, 8..11 errands, 12..15 missions.
        public static int Page;
        public const int PagePlay=4,PageErrands=8,PageMissions=12;

        // ---------------------------------------------------------------
        // Player and camera (written after the simulation step)
        // ---------------------------------------------------------------
        // Where the player is: the car while driving, the traveler on foot. World space, on the surface.
        public static Vector3 PlayerPos;
        // The same point in map space.
        public static Vector2 PlayerMap;
        // World-space velocity in m/s.
        public static Vector3 PlayerVel;
        // Heading in radians, map convention: WorldData.Direction(h) is the forward vector in map space.
        public static float PlayerHeading;
        // Unit forward vector in world space.
        public static Vector3 PlayerForward=Vector3.forward;
        // True while walking.
        public static bool OnFoot;
        // Signed forward speed in m/s (walking pace on foot).
        public static float Speed;
        // True on an upper bridge deck (ground height then comes from data.spans, not data.Height).
        public static bool OnBridge;
        // True while the guided ride is steering the car.
        public static bool Cruise;
        // True while the physical chassis is simulating (manual driving). False when parked, on foot or on a guided ride.
        public static bool Motoring;
        // True for the cockpit / bonnet view (C while driving) and the first-person view on foot.
        public static bool FirstPerson;
        // The car, wherever it is parked. World pose.
        public static Vector3 CarPos;
        public static Quaternion CarRot=Quaternion.identity;
        // The car's render root. Read only: do not parent anything to it without checking SelectVehicle.
        public static Transform CarBody;
        // The game camera and its final pose for this frame.
        public static Camera Cam;
        public static Vector3 CamPos;
        public static Vector3 CamForward=Vector3.forward;
        // The camera's frustum planes for this frame (left, right, bottom, top, near, far). Valid in Late and Draw hooks.
        public static readonly Plane[] Planes=new Plane[6];
        // True when a world-space box or sphere may be on screen. Use it before every instanced batch.
        public static bool Visible(in Bounds box)=>GeometryUtility.TestPlanesAABB(Planes,box);
        // A dedicated server has no camera: what is near one of its players counts as seen.
        static Vector2[] watchers;static int watching;
        public static void Watch(Vector2[] maps,int count){watchers=maps;watching=count;}
        public static bool Visible(Vector3 center,float radius){
            if(watchers!=null){
                for(int i=0;i<watching;i++){float x=center.x-watchers[i].x,z=-center.z-watchers[i].y;if(x*x+z*z<150*150)return true;}
                return false;
            }
            for(int i=0;i<6;i++)if(Planes[i].GetDistanceToPoint(center)<-radius)return false;
            return true;
        }
        // Squared horizontal distance from the camera, for distance fades and density falloff.
        public static float CamDistance2(Vector3 world){float x=world.x-CamPos.x,z=world.z-CamPos.z;return x*x+z*z;}
        // What the player stands or drives on.
        public static Ground OnSurface=Ground.Asphalt;
        // The part of town around the player, refreshed twice a second.
        public static District Region=District.Residential;
        public static bool RegionOwned;

        // ---------------------------------------------------------------
        // Drivetrain and wheels (carfeel writes, audio and effects read)
        // ---------------------------------------------------------------
        // Engine speed in rev/min. A speed-band estimate until Drivetrain sets EngineOwned.
        public static float Rpm=800;
        // -1 reverse, 0 neutral, 1.. forward gears.
        public static int Gear=1;
        // -1..1 pedal after the existing smoothing (negative is reverse throttle).
        public static float Throttle;
        // 0..1 engine load.
        public static float Load;
        // Raw steering command -1..1 after the rack filter.
        public static float Steer;
        // True while the service brake or handbrake is on.
        public static bool Braking;
        public static bool EngineOwned;
        // Per wheel: 0 right front, 1 left front, 2 right rear, 3 left rear.
        // Combined slip magnitude (0 rolling .. 1+ sliding), and its two signed parts.
        public static readonly float[] WheelSlip=new float[4];
        public static readonly float[] WheelSlipForward=new float[4];
        public static readonly float[] WheelSlipSide=new float[4];
        // Suspension force in newtons (0 in the air).
        public static readonly float[] WheelLoad=new float[4];
        public static readonly bool[] WheelGrounded=new bool[4];
        // World contact point of each tyre.
        public static readonly Vector3[] WheelPoint=new Vector3[4];
        public static readonly Ground[] WheelSurface=new Ground[4];

        // ---------------------------------------------------------------
        // Other road users
        // ---------------------------------------------------------------
        public struct Car {
            public Vector3 pos,forward;   // world position on the road and unit forward
            public Vector2 map;           // map position
            public float heading,speed;   // map heading (radians), m/s
            public bool braking,upper;    // slowing down; on a bridge deck
            public int type,id;           // fleet shape 0..5; stable id while the car lives
            public float length,width;    // metres
        }
        // Live moving traffic this frame. Refreshed after the traffic step; valid in Late, Draw and the next Tick.
        public static readonly Car[] Cars=new Car[64];
        public static int CarCount;
        // Set by the traffic builder when it fills Cars itself.
        public static bool CarsOwned;
        // Largest number of moving cars the spawner may keep. 6 is the original game; scale it with Quality.
        public static int TrafficCap=6;
        // Fleet body sizes by shape. Nominal until the traffic builder writes the real ones.
        public static readonly float[] CarLength=new float[Cars18.Count];
        public static readonly float[] CarWidth=new float[Cars18.Count];
        public struct Walker {
            public Vector3 pos;      // world position at the feet
            public Vector2 map,vel;  // map position and velocity (m/s)
            public bool crossing;    // on a carriageway: traffic should yield
        }
        // Ambient pedestrians. The folk builder writes these every Tick; traffic, audio and errands read them.
        public static readonly Walker[] Walkers=new Walker[128];
        public static int WalkerCount;

        // The player's most recent footfall. Count goes up by one per step; poll it, or implement AudioFootfall.
        public static int FootfallCount;
        public static int FootfallSide;
        public static Vector3 FootfallPos;
        public static Ground FootfallGround;

        // ---------------------------------------------------------------
        // Shared types
        // ---------------------------------------------------------------
        public enum Ground {Asphalt,Concrete,Grass,Dirt,Sand,Wood,Forest,Water}
        // Coarse districts for ambience, pedestrians and props. Rural is the fallback.
        public enum District {Rural,Residential,Home,Downtown,College,Campus,Commercial,Woods,Waterside}
        // One streamed 144 m block, as handed to CellAttached / CellRetired.
        public readonly struct Cell {
            public readonly Vector2Int key;     // WorldData.Cell coordinates
            public readonly Vector2 origin;     // map position of the low corner (key*144)
            public readonly Bounds bounds;      // world bounds used for frustum tests
            public readonly WorldData.Tile tile;// land raster, walk field, road ids, footprints
            public Cell(Vector2Int key,Bounds bounds,WorldData.Tile tile){
                this.key=key;origin=WorldData.Origin(key);this.bounds=bounds;this.tile=tile;
            }
        }
        // The map chart being drawn (full map or minimap), handed to the map hooks. Coordinates are inside the chart's GUI group.
        public readonly struct MapView {
            public readonly Vector2 mid,center; // chart centre in GUI units; map position shown there
            public readonly float zoom,width,height; // GUI units per metre; chart size
            public readonly bool small;         // true for the corner minimap
            public MapView(Vector2 mid,Vector2 center,float zoom,float width,float height,bool small){
                this.mid=mid;this.center=center;this.zoom=zoom;this.width=width;this.height=height;this.small=small;
            }
            public Vector2 Project(Vector2 map)=>mid+(map-center)*zoom;
            public bool Inside(Vector2 gui,float margin=0)=>gui.x>-margin&&gui.y>-margin&&gui.x<width+margin&&gui.y<height+margin;
        }
        // What the car hit, handed to CarFeelImpact while the chassis is still in its penetrating pose.
        public struct Impact {
            public Vector2 point,probe,normal; // car centre, the blocked probe, estimated way out (all map space)
            public float heading,forwardSpeed; // candidate heading (radians) and signed speed along it
            public bool front,rear,bridge;     // which end struck; true when a bridge rail or abutment did it
            public Vector3 velocity;           // chassis velocity at contact
            public Vector3 safePosition;       // last chassis pose that was clear of everything
            public Quaternion safeRotation;
        }
        // Extra progress, saved beside (never inside) the original save. Keys are "<system>.<name>".
        public sealed class Store {
            [Serializable] sealed class Page {public List<string> keys=new List<string>(),values=new List<string>();}
            readonly Dictionary<string,string> map=new Dictionary<string,string>();
            static readonly System.Globalization.CultureInfo plain=System.Globalization.CultureInfo.InvariantCulture;
            public bool Has(string key)=>map.ContainsKey(key);
            public void Remove(string key)=>map.Remove(key);
            public void SetString(string key,string value)=>map[key]=value??"";
            public string GetString(string key,string fallback="")=>map.TryGetValue(key,out string v)?v:fallback;
            public void SetFloat(string key,float value)=>map[key]=value.ToString("R",plain);
            public float GetFloat(string key,float fallback=0)=>
                map.TryGetValue(key,out string v)&&float.TryParse(v,System.Globalization.NumberStyles.Float,plain,out float f)?f:fallback;
            public void SetInt(string key,int value)=>map[key]=value.ToString(plain);
            public int GetInt(string key,int fallback=0)=>
                map.TryGetValue(key,out string v)&&int.TryParse(v,System.Globalization.NumberStyles.Integer,plain,out int i)?i:fallback;
            public void SetBool(string key,bool value)=>map[key]=value?"1":"0";
            public bool GetBool(string key,bool fallback=false)=>map.TryGetValue(key,out string v)?v=="1":fallback;
            internal string ToJson(){
                var page=new Page();
                foreach(var pair in map){page.keys.Add(pair.Key);page.values.Add(pair.Value);}
                return JsonUtility.ToJson(page);
            }
            internal void FromJson(string json){
                map.Clear();
                if(string.IsNullOrEmpty(json))return;
                var page=JsonUtility.FromJson<Page>(json);
                if(page?.keys==null||page.values==null)return;
                for(int i=0;i<page.keys.Count&&i<page.values.Count;i++)map[page.keys[i]]=page.values[i];
            }
        }

        // ---------------------------------------------------------------
        // Notifications
        // ---------------------------------------------------------------
        static string toast;
        static float toastSeconds;
        // Show the standard top-of-screen toast from any class. Inside partial class Homecoming call Tell(...) directly.
        public static void Toast(string message,float seconds=3){toast=message;toastSeconds=seconds;}
        internal static bool TakeToast(out string message,out float seconds){
            message=toast;seconds=toastSeconds;toast=null;
            return message!=null;
        }

        // ---------------------------------------------------------------
        // Deterministic placement
        // ---------------------------------------------------------------
        // Integer avalanche hash. Stable across runs and machines.
        public static uint Hash(uint x){
            unchecked{x^=x>>16;x*=0x7feb352dU;x^=x>>15;x*=0x846ca68bU;x^=x>>16;return x;}
        }
        // 0 <= value < 1 from an integer id.
        public static float Hash01(int id)=>(Hash(unchecked((uint)id))>>8)*(1f/16777216f);
        // 0 <= value < 1 from two integers (cell, index, salt).
        public static float Hash01(int a,int b)=>(Hash(unchecked((uint)a*0x9E3779B9U^Hash(unchecked((uint)b))))>>8)*(1f/16777216f);
        // 0 <= value < 1 from a map or world position, quantised to 12.5 cm so float noise cannot change the result.
        public static float Hash01(float x,float z)=>Hash01(Mathf.RoundToInt(x*8),Mathf.RoundToInt(z*8));
        // A further independent value for the same position: pass a different salt for every decision.
        public static float Hash01(float x,float z,int salt)=>
            Hash01(unchecked(Mathf.RoundToInt(x*8)*73856093^salt*83492791),Mathf.RoundToInt(z*8));
        // 0 <= value < count.
        public static int HashInt(int id,int count)=>count<=0?0:(int)(Hash(unchecked((uint)id))%(uint)count);

        // ---------------------------------------------------------------
        // Materials (see Editor/BuildExtras.cs for the serialized templates)
        // ---------------------------------------------------------------
        static readonly Dictionary<string,Material> templates=new Dictionary<string,Material>();
        // The shared serialized template "Resources/Fx/<name>.mat". Never modify it: clone it with NewMaterial.
        public static Material Template(string name){
            if(templates.TryGetValue(name,out var found)&&found!=null)return found;
            found=Resources.Load<Material>("Fx/"+name);
            if(found==null){
                Debug.LogWarning("AMHERST material template Fx/"+name+" missing, using TownSurface");
                found=Resources.Load<Material>("TownSurface");
            }
            templates[name]=found;
            return found;
        }
        // A private instanced clone of a template. The caller owns it and must Destroy it in its Dispose hook.
        public static Material NewMaterial(string template){
            var source=Template(template);
            return source==null?null:new Material(source){enableInstancing=true};
        }

        // Global shader values pushed once a frame (not in classic mode). Declare them in a custom shader to use them.
        internal static readonly int TimeId=Shader.PropertyToID("_ValleyTime"),WindId=Shader.PropertyToID("_ValleyWind"),
            ClimateId=Shader.PropertyToID("_ValleyClimate"),SunId=Shader.PropertyToID("_ValleySun"),FogId=Shader.PropertyToID("_ValleyFog");
    }
}
