using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // Extension points of the detail pass. A system implements the partial
    // methods that carry its own name in a NEW partial-class file; a method
    // nobody implements compiles away and the game behaves exactly as before.
    // Every dispatch below is guarded: a hook that throws is logged once as
    // "AMHERST <system> disabled: <message>" and that system receives no
    // further calls in this run. In classic mode (Valley.Classic) nothing here
    // dispatches at all.
    public sealed partial class Homecoming
    {
        // ---------------------------------------------------------------
        // Lifecycle, one set per system. Order of dispatch is always
        // light, night, folk, traffic, carfeel, audio, kerbside, roadwear,
        // nature, play, errands.
        // ---------------------------------------------------------------
        // Start: once, after the town, car, travelers and sound exist and the player is placed. Log your "ready" line here.
        partial void LightStart();partial void NightStart();partial void FolkStart();partial void TrafficStart();
        partial void CarFeelStart();partial void AudioStart();partial void KerbsideStart();partial void RoadwearStart();
        partial void NatureStart();partial void PlayStart();partial void ErrandsStart();
        // Tick: every playing frame (never while paused), after the player and traffic moved, before the camera is posed.
        partial void LightTick(float dt);partial void NightTick(float dt);partial void FolkTick(float dt);partial void TrafficTick(float dt);
        partial void CarFeelTick(float dt);partial void AudioTick(float dt);partial void KerbsideTick(float dt);partial void RoadwearTick(float dt);
        partial void NatureTick(float dt);partial void PlayTick(float dt);partial void ErrandsTick(float dt);
        // Late: every frame, also while paused (dt is then 0), after the camera pose is final and the blackboard is complete.
        // Submit Graphics.RenderMeshInstanced batches and update audio here.
        partial void LightLate(float dt);partial void NightLate(float dt);partial void FolkLate(float dt);partial void TrafficLate(float dt);
        partial void CarFeelLate(float dt);partial void AudioLate(float dt);partial void KerbsideLate(float dt);partial void RoadwearLate(float dt);
        partial void NatureLate(float dt);partial void PlayLate(float dt);partial void ErrandsLate(float dt);
        // Reset: the player was teleported (map jump, recover, load, harness). Drop anything tied to the old place.
        partial void LightReset();partial void NightReset();partial void FolkReset();partial void TrafficReset();
        partial void CarFeelReset();partial void AudioReset();partial void KerbsideReset();partial void RoadwearReset();
        partial void NatureReset();partial void PlayReset();partial void ErrandsReset();
        // Dispose: OnDestroy. Destroy meshes, materials, textures, buffers and GameObjects you created.
        partial void LightDispose();partial void NightDispose();partial void FolkDispose();partial void TrafficDispose();
        partial void CarFeelDispose();partial void AudioDispose();partial void KerbsideDispose();partial void RoadwearDispose();
        partial void NatureDispose();partial void PlayDispose();partial void ErrandsDispose();
        // Save: whenever the game saves (every 12 s, on quit, on focus loss). Never called under -amherstTest.
        partial void LightSave(Valley.Store store);partial void NightSave(Valley.Store store);partial void FolkSave(Valley.Store store);
        partial void TrafficSave(Valley.Store store);partial void CarFeelSave(Valley.Store store);partial void AudioSave(Valley.Store store);
        partial void KerbsideSave(Valley.Store store);partial void RoadwearSave(Valley.Store store);partial void NatureSave(Valley.Store store);
        partial void PlaySave(Valley.Store store);partial void ErrandsSave(Valley.Store store);
        // Load: once, right after your Start. The store is empty on a first run and under -amherstTest.
        partial void LightLoad(Valley.Store store);partial void NightLoad(Valley.Store store);partial void FolkLoad(Valley.Store store);
        partial void TrafficLoad(Valley.Store store);partial void CarFeelLoad(Valley.Store store);partial void AudioLoad(Valley.Store store);
        partial void KerbsideLoad(Valley.Store store);partial void RoadwearLoad(Valley.Store store);partial void NatureLoad(Valley.Store store);
        partial void PlayLoad(Valley.Store store);partial void ErrandsLoad(Valley.Store store);

        // ---------------------------------------------------------------
        // Streaming. A 144 m cell became resident / is about to be released.
        // CellAttached is replayed for every resident cell right after Start.
        // cell.tile.pixels and the walk field are valid until CellRetired returns.
        // ---------------------------------------------------------------
        partial void NightCellAttached(in Valley.Cell cell);partial void NightCellRetired(in Valley.Cell cell);
        partial void FolkCellAttached(in Valley.Cell cell);partial void FolkCellRetired(in Valley.Cell cell);
        partial void TrafficCellAttached(in Valley.Cell cell);partial void TrafficCellRetired(in Valley.Cell cell);
        partial void KerbsideCellAttached(in Valley.Cell cell);partial void KerbsideCellRetired(in Valley.Cell cell);
        partial void RoadwearCellAttached(in Valley.Cell cell);partial void RoadwearCellRetired(in Valley.Cell cell);
        partial void NatureCellAttached(in Valley.Cell cell);partial void NatureCellRetired(in Valley.Cell cell);
        partial void ErrandsCellAttached(in Valley.Cell cell);partial void ErrandsCellRetired(in Valley.Cell cell);

        // ---------------------------------------------------------------
        // Lighting (Lighting.cs). These three may run before LightStart.
        // ---------------------------------------------------------------
        // End of SetLighting, before the first preset: the camera "lens", the "sun" and the global Volume exist. The town does not yet.
        partial void LightRig();
        // First statement of LightingPreset. Set handled=true to replace the whole two-pose preset (sun, sky, exposure, fog, grading).
        // You must then call town.Sky(...) yourself when town!=null, and own Valley.Hour/Night/Dusk/SunDir (Valley.ClockOwned=true).
        partial void LightPreset(ref bool handled);
        // Last statement of LightingPreset when the original body ran: adjust what it set (for example rotate the sun).
        partial void LightApplied();
        // After every lighting change, whoever applied it. Lamps, lit windows and leaf tints refresh here.
        partial void NightLighting();
        partial void NatureLighting();

        // ---------------------------------------------------------------
        // Input (Homecoming.Update, the one place the controls are read).
        // gas: +1 throttle .. -1 brake/reverse. turn: -1 left .. +1 right; on foot gas/turn are forward and strafe.
        // handbrake and run start false each frame and are OR-ed with Space and Shift.
        // Not called while a page is open. Do not read devices when Valley.Testing.
        // ---------------------------------------------------------------
        partial void PlayInput(float dt,ref float gas,ref float turn,ref bool handbrake,ref bool run);
        // Runs after PlayInput: errands may lock or script the controls.
        partial void ErrandsInput(float dt,ref float gas,ref float turn,ref bool handbrake,ref bool run);
        // Augment Tap(key) / Held(key) for every existing key binding (gamepad buttons, rebinding). Only ever turn the flag on.
        partial void PlayTap(Key key,ref bool pressed);
        partial void PlayHeld(Key key,ref bool held);

        // ---------------------------------------------------------------
        // Driving (Handling.Motor, 100 Hz while the chassis simulates).
        // ---------------------------------------------------------------
        // Before the wheel loop. torque is the engine torque in N·m shared .87/1.13 front/rear, brake the base brake torque per wheel.
        partial void CarFeelTorque(float gas,float forwardSpeed,bool handbrake,ref float torque,ref float brake);
        // After Physics.Simulate, the bounds tests and the player pose update of one clear step.
        partial void CarFeelStep(float step);
        // The car entered a building, bridge rail, deep water or a hook-reported obstacle. Unhandled, the game stops the car dead.
        // To handle it, put the chassis somewhere legal (impact.safePosition/safeRotation), set its velocities, and set handled=true.
        partial void CarFeelImpact(in Valley.Impact impact,ref bool handled);
        // Told about every impact, handled or not.
        partial void AudioImpact(in Valley.Impact impact);
        // Extra obstacles for the car: set blocked=true when a body centred at centre (map space, facing forward) overlaps yours.
        partial void TrafficDriveBlocked(Vector2 centre,Vector2 forward,float forwardSpeed,ref bool blocked);
        partial void KerbsideDriveBlocked(Vector2 centre,Vector2 forward,float forwardSpeed,ref bool blocked);
        partial void FolkDriveBlocked(Vector2 centre,Vector2 forward,float forwardSpeed,ref bool blocked);
        // Extra obstacles on foot: the step from 'from' to 'to' (map space, .24 m body radius) is refused when blocked=true.
        partial void KerbsideWalkBlocked(Vector2 from,Vector2 to,ref bool blocked);
        partial void FolkWalkBlocked(Vector2 from,Vector2 to,ref bool blocked);
        partial void ErrandsWalkBlocked(Vector2 from,Vector2 to,ref bool blocked);

        // ---------------------------------------------------------------
        // Camera. Called right after Pose(dt) each playing frame with the pose the game chose.
        // view: 0 chase, 1 bonnet, 2 on foot third person, 3 on foot first person, 4 inspect orbit.
        // Change eye/aim/fov and set handled=true to apply them. Order: carfeel, play, errands.
        // ---------------------------------------------------------------
        partial void CarFeelCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled);
        partial void PlayCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled);
        partial void ErrandsCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled);

        // ---------------------------------------------------------------
        // Characters. The player's foot touched down. side: -1 left, +1 right. pace: 0 walk .. 1 run.
        // ---------------------------------------------------------------
        partial void AudioFootfall(int side,Vector3 position,Valley.Ground ground,float pace);
        partial void NatureFootfall(int side,Vector3 position,Valley.Ground ground,float pace);

        // ---------------------------------------------------------------
        // HUD and menus (IMGUI on the 1280x720 virtual canvas W x H).
        // ---------------------------------------------------------------
        // Inside Dashboard(), Repaint only, page 0, after the stock HUD and before the hint line.
        partial void LightHud();partial void CarFeelHud();partial void PlayHud();partial void ErrandsHud();
        // Full-screen pages. Set page=Valley.PagePlay+n (4..7) or Valley.PageErrands+n (8..11) to open one; the game pauses,
        // Esc returns to play. Called for every IMGUI event, so Button(...) works.
        partial void PlayPage(int page);
        partial void ErrandsPage(int page);
        // The twelfth system, after errands: the written activities (Missions13*.cs).
        partial void MissionsStart();partial void MissionsTick(float dt);partial void MissionsLate(float dt);partial void MissionsReset();partial void MissionsDispose();
        partial void MissionsSave(Valley.Store store);partial void MissionsLoad(Valley.Store store);partial void MissionsInput(float dt,ref float gas,ref float turn,ref bool handbrake,ref bool run);
        partial void MissionsWalkBlocked(Vector2 from,Vector2 to,ref bool blocked);partial void MissionsCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled);
        partial void MissionsHud();partial void MissionsPage(int page);partial void MissionsPause(Rect panel);partial void MissionsMap(in Valley.MapView view);
        // Inside PauseMenu(), after the three stock buttons. panel is the 788x594 dark card.
        partial void PlayPause(Rect panel);
        partial void ErrandsPause(Rect panel);
        // Inside Chart(), Repaint only, after the stock markers. Draw with view.Project(mapPoint).
        partial void PlayMap(in Valley.MapView view);
        partial void ErrandsMap(in Valley.MapView view);

        // ===============================================================
        // Foundation state
        // ===============================================================
        // The one game object, for classes that are not part of Homecoming. Null until the first frame.
        internal static Homecoming Game{get;private set;}
        const string ExtrasKey="amherst.valley.v1";
        readonly Valley.Store extras=new Valley.Store();
        // started: the system's Start hook was entered (it gets a Dispose). live: its Start and Load returned.
        readonly bool[] started=new bool[Valley.SystemCount],live=new bool[Valley.SystemCount];
        bool valleyOn;
        float hourChoice=-1,regionClock,governClock,governLoad;
        bool governorOff;
        bool handbrakeInput,runInput;
        Vector3 safePosition;Quaternion safeRotation=Quaternion.identity;float safeStamp=-9;
        bool footLeft,footRight;
        Vector3 lastPlayerPos;bool lastPlayerKnown;
        Vector2 surfaceAt=new Vector2(1e9f,1e9f);
        // Fixed camera used by the shot harness (and any other harness that sets it).
        bool shotCamera;Vector3 shotEye;Quaternion shotRotation=Quaternion.identity;float shotFov=60;

        bool On(int system)=>live[system]&&!Valley.Off(system);
        static void Fault(int system,Exception e){
            bool first=!Valley.Off(system);
            Valley.Disable(system,e.GetType().Name+": "+e.Message);
            if(first)Debug.LogException(e);
        }

        // ===============================================================
        // Read access for the builders. Cost is noted on every line.
        // ===============================================================
        // The loaded town data: roads, stops, heights, signals (data.controls), bridges (data.spans). Free.
        internal WorldData TownData=>data;
        // The streamed world renderer. Free.
        internal Neighborhood TownView=>town;
        // The game camera, the sun light. Free.
        internal Camera GameCamera=>lens;
        internal Light SunLight=>sun;
        // Surveyed ground height at a map point (bilinear, no allocation, about 60 ns).
        internal float GroundHeight(Vector2 map)=>data.Height(map);
        // World position on the bare ground, lifted by 'lift' metres. Same cost.
        internal Vector3 GroundPoint(Vector2 map,float lift=0)=>data.World(map,lift);
        // World position on the surface a person stands on: bridge decks and raised sidewalks included.
        // Scans the cell's sidewalk triangles (tens of microseconds): use for a few points per frame, not for bulk placement.
        internal Vector3 StandingPoint(Vector2 map,float lift=0){
            var deck=data.spans.At(map);
            if(deck!=null&&floor==deck)return data.spans.Position(map,deck,lift);
            return data.World(map,lift+(town!=null?town.WalkLift(map):0));
        }
        // What the ground is made of at a map point. precise=false reads only the half-metre rasters (about .1 µs);
        // precise=true also tests sand, open water and the nearest road (a few µs). Unloaded cells answer Asphalt.
        internal Valley.Ground GroundKind(Vector2 map,bool precise=true){
            var tile=town!=null?town.Tile(map):null;
            if(tile==null)return Valley.Ground.Asphalt;
            int paving=town.Paving(map);
            if(paving==2)return Valley.Ground.Concrete;
            if(paving==1)return Valley.Ground.Asphalt;
            if(precise){
                if(town.OnSand(map))return Valley.Ground.Sand;
                if(data.lakes.Nearby(tile.cell)&&data.lakes.Distance(map)>0)return Valley.Ground.Water;
                var road=data.Nearest(tile,map);
                if(road.distance<=road.width)return Valley.Ground.Asphalt;
            }
            Color32 c=tile.At(map);
            if(c.a==2)return Valley.Ground.Asphalt;
            if(c.g>c.b*1.35f&&c.g>=c.r)return paving<0&&tile.houses.Count==0?Valley.Ground.Forest:Valley.Ground.Grass;
            if(c.r>c.b*1.46f)return Valley.Ground.Dirt;
            return Valley.Ground.Asphalt;
        }
        // The nearest road centreline within the point's own cell: point, distance from the centreline, heading (radians),
        // half width, name, type (0 lane .. 4 highway) and id (index into TownData.roads). False when the cell is not resident
        // or holds no road. About 1 µs.
        internal bool RoadNear(Vector2 map,out Match road){
            var tile=town!=null?town.Tile(map):null;
            road=tile!=null?data.Nearest(tile,map):default;
            return tile!=null&&road.distance<1e6f&&!float.IsInfinity(road.distance);
        }
        // The centre of the right-hand driving lane nearest to a map point, heading the way that best matches 'toward'.
        internal bool LaneNear(Vector2 map,Vector2 toward,out Vector2 lane,out float bearing){
            lane=map;bearing=0;
            if(!RoadNear(map,out var road))return false;
            var dir=Direction(road.heading);
            if(Vector2.Dot(dir,toward)<0)dir=-dir;
            lane=data.LanePoint(road.id,road.point,dir);bearing=Heading(dir);
            return true;
        }
        // A point on the paved sidewalk beside the nearest road, on the side of 'map'. Walks outward from the kerb in
        // half-metre steps through the walk field (up to 7 m). False where the street has no mapped sidewalk.
        internal bool SidewalkNear(Vector2 map,out Vector2 walk){
            walk=map;
            if(!RoadNear(map,out var road))return false;
            var across=map-road.point;
            var axis=Direction(road.heading);
            var normal=new Vector2(-axis.y,axis.x);
            if(Vector2.Dot(normal,across)<0)normal=-normal;
            for(float d=road.width+.5f;d<road.width+7;d+=.5f){
                var p=road.point+normal*d;
                if(town.Paving(p)!=2)continue;
                walk=p+normal*.5f;
                if(town.Paving(walk)!=2)walk=p;
                return true;
            }
            return false;
        }
        // A drivable route between two map points along lane centres (A*, allocates a list, up to a millisecond or more).
        // Call it on demand, never per frame.
        internal List<Vector2> RouteBetween(Vector2 from,Vector2 to)=>data.Route(from,data.Pin(to,"Valley"));
        // The part of town a map point belongs to. Pure arithmetic plus one dictionary lookup.
        internal Valley.District DistrictOf(Vector2 map){
            if((map-new Vector2(662,-1016)).sqrMagnitude<230*230)return Valley.District.Home;
            if((map-new Vector2(-250,-2900)).sqrMagnitude<330*330)return Valley.District.Waterside;
            if((map-new Vector2(-380,1560)).sqrMagnitude<430*430)return Valley.District.Downtown;
            if((map-new Vector2(-213,2112)).sqrMagnitude<330*330)return Valley.District.College;
            if((map-new Vector2(-1155,83)).sqrMagnitude<760*760)return Valley.District.Campus;
            if((map-new Vector2(-2689,3491)).sqrMagnitude<620*620)return Valley.District.Commercial;
            var tile=town!=null?town.Tile(map):null;
            if(tile==null)return Valley.District.Rural;
            if(data.lakes.Nearby(tile.cell)&&data.lakes.Distance(map)>-40)return Valley.District.Waterside;
            int homes=tile.houses.Count;
            if(homes>=5)return Valley.District.Residential;
            return homes==0&&town.Paving(map)<0?Valley.District.Woods:Valley.District.Rural;
        }
        // Move the player (and the car) to a map point, facing 'bearing' radians. Streams the destination at once.
        internal void Teleport(Vector2 map,float bearing)=>Place(map,bearing);
        // Open one of the extra pages (Valley.PagePlay.., Valley.PageErrands..) or return to play with 0.
        internal void OpenPage(int index){page=Mathf.Clamp(index,0,15);}
        // Fix the camera at a world pose until ReleaseCamera. The simulation keeps running.
        internal void HoldCamera(Vector3 eye,Vector3 aim,float fov){
            if((aim-eye).sqrMagnitude<1e-6f)return;
            Shader.SetGlobalVector("_AmherstLeafCut",Vector4.zero);
            shotCamera=true;shotEye=eye;shotRotation=Quaternion.LookRotation(aim-eye);shotFov=fov;
        }
        internal void ReleaseCamera(){shotCamera=false;}

        // ===============================================================
        // Blackboard
        // ===============================================================
        // Homecoming.Update, immediately after dt is known.
        void BeginHooks(float dt,float elapsed){
            Game=this;
            bool paused=page!=0&&!Coop16Runs||World16Frozen;
            Valley.Page=page;Valley.Paused=paused;Valley.Muted=mute||page!=0;
            Valley.RealDt=elapsed;Valley.Dt=paused?0:dt;Valley.Time+=Valley.Dt;Valley.Frame++;
            if(Valley.TakeWeather(out int wanted,out bool jump)){
                if(wanted!=weather){weather=wanted;LightingPreset();}
                if(jump)rain=weather==2?1:0;
            }
            if(!Valley.ClockOwned&&Valley.TakeHour(out float hour,out _)){
                hourChoice=hour;
                bool day=Valley.DayAt(hour);
                if(day!=clearDay){clearDay=day;LightingPreset();}
            }
            FillClimate();
            if(!Valley.Classic&&!governorOff)Govern(elapsed);
        }
        // The blackboard must never take the game down with it: a fault here stops the refresh and is reported once.
        bool boardOff;
        void BoardFault(Exception e){
            boardOff=true;
            Debug.LogWarning("AMHERST valley disabled: "+e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
        }
        void FillClimate(){
            if(boardOff)return;
            try{ReadClimate();}catch(Exception e){BoardFault(e);}
        }
        void FillPlayer(){
            if(boardOff)return;
            try{ReadPlayer();}catch(Exception e){BoardFault(e);}
        }
        void ReadClimate(){
            Valley.Weather=weather;Valley.Rain=rain;
            if(!Valley.WetOwned)Valley.Wet=rain;
            if(!Valley.ClockOwned){
                // Without a day cycle the game has two poses of the sun. A requested hour picks the nearer one
                // and is reported as asked, so lamps and windows can still follow it.
                if(hourChoice>=0&&Valley.DayAt(hourChoice)!=clearDay)hourChoice=-1;
                float h=hourChoice>=0?hourChoice:clearDay?13f:17.75f;
                Valley.Hour=h;Valley.Night=Valley.NightAt(h);Valley.Dusk=Valley.DuskAt(h);
                if(sun!=null)Valley.SunDir=-sun.transform.forward;
                Color haze=weather==3?new Color(.66f,.69f,.71f):weather==2?new Color(.47f,.51f,.55f):
                    weather==1?new Color(.6f,.64f,.69f):clearDay?new Color(.62f,.72f,.84f):new Color(.78f,.62f,.5f);
                Valley.FogColor=Color.Lerp(haze,new Color(.035f,.045f,.07f),Valley.Night);
                Valley.FogDensity=1f/(weather==3?113f:weather==2?375f:weather==1?1060f:2260f);
            }
            if(!Valley.WindOwned){
                float t=season22!=null?town.RoadTime:Valley.Time;
                float bearing=1.1f+.35f*Mathf.Sin(t*.013f)+.12f*Mathf.Sin(t*.071f+1.7f);
                float gust=Mathf.Clamp01(.5f+.3f*Mathf.Sin(t*.21f)+.2f*Mathf.Sin(t*.57f+.9f)+.12f*Mathf.Sin(t*1.31f));
                float strength=(weather==2?5.2f:weather==1?3.4f:weather==3?.9f:2.2f)*(.65f+.7f*gust);
                Valley.Gust=gust;
                Valley.Wind=new Vector3(Mathf.Sin(bearing),0,Mathf.Cos(bearing))*strength;
            }
        }
        // The frame governor. Lowers Valley.Quality when the work of a frame outlasts the pace and restores
        // it slowly. Resting, menus and pause are slow on purpose and are not judged at all.
        internal static void Pace17Aims(float hz,out float aim,out float longest){
            float frame=Mathf.Clamp(Mathf.RoundToInt(hz/60),1,4)*1000/hz;
            aim=.73f*frame;longest=.73f*frame;   // thins above .77 of the frame, fills again below .62
        }
        internal static float Pace17Governor(ref float load,ref float clock,bool idle,float busy,float aim,float longest,float dt){
            if(idle){load=clock=0;return 0;}
            busy=Mathf.Min(busy,4*longest);
            load=load>0?Mathf.Lerp(load,busy,.05f):Mathf.Min(busy,.9f*aim);
            clock+=dt;
            if(load>1.05f*longest&&clock>1.5f){clock=0;return -.08f;}
            if(load<.85f*aim&&clock>6){clock=0;return .04f;}
            return 0;
        }
        void Govern(float elapsed){
            if(elapsed<=0||elapsed>.25f)return;
            Pace17Screen(updateStart);
            // Thinner streets at about 60 are better than full ones at 30, so the streets give way first: before
            // the pacing steps down (.85 of the frame), and far enough for it to step up again (.78).
            float aim,longest,shown;
            if(paceDisplay){
                Pace17Aims(pace17Hz,out aim,out longest);
                shown=driveSync*1000/pace17Hz;
            }
            else{
                aim=Mathf.Max(1000f/60,QualitySettings.vSyncCount*1000/pace17Hz);
                if(Application.targetFrameRate>0)aim=Mathf.Max(aim,1000f/Application.targetFrameRate);
                longest=shown=aim;
            }
            float ms=elapsed*1000,busy=Pace17Measure();
            // With no time from the card, a frame far past the pace is the only sign that it is behind.
            if(!pace17Card&&ms>1.25f*shown)busy=Mathf.Max(busy,Pace17Mac&&!pace19Off?3*ms:ms);
            else if(busy<=0)busy=QualitySettings.vSyncCount==0&&Application.targetFrameRate<=0?ms:.7f*aim;
            float change=Pace17Governor(ref governLoad,ref governClock,page!=0||cleanFrame||paceDisplay&&pace17Resting,busy,aim,longest,elapsed);
            // On a Mac streets fill up again on foot only: more of them on the way would make pictures late again.
            if(change>0&&Pace17Mac&&!walking&&!pace19Off)return;
            if(change!=0)Valley.Quality+=change;
        }
        void ReadPlayer(){
            if(lens==null||car==null||walker==null)return;
            var view=lens.transform;
            Valley.Cam=lens;Valley.CamPos=view.position;Valley.CamForward=view.forward;
            Valley.OnFoot=walking;Valley.PlayerMap=player;Valley.PlayerHeading=heading;
            var ahead=Direction(heading);
            Valley.PlayerForward=new Vector3(ahead.x,0,-ahead.y);
            Vector3 at=walking?walker.position:car.position;
            Valley.PlayerPos=at;
            if(motoring&&!walking)Valley.PlayerVel=chassis.linearVelocity;
            else if(walking){
                if(lastPlayerKnown&&Valley.Dt>0){
                    var v=(at-lastPlayerPos)/Valley.Dt;
                    Valley.PlayerVel=v.sqrMagnitude<400?v:Vector3.zero;
                }else if(!lastPlayerKnown)Valley.PlayerVel=Vector3.zero;
            }else Valley.PlayerVel=Valley.PlayerForward*speed;
            lastPlayerPos=at;lastPlayerKnown=true;
            Valley.Speed=walking?new Vector2(Valley.PlayerVel.x,Valley.PlayerVel.z).magnitude:speed;
            Valley.OnBridge=floor!=null;Valley.Cruise=cruise;Valley.Motoring=motoring&&!walking;
            Valley.FirstPerson=walking?!walker.gameObject.activeSelf:hood;
            Valley.CarPos=car.position;Valley.CarRot=car.rotation;Valley.CarBody=car;
            if(Valley.Classic)return;
            GeometryUtility.CalculateFrustumPlanes(lens,Valley.Planes);
            if((player-surfaceAt).sqrMagnitude>.09f){
                surfaceAt=player;
                Valley.OnSurface=floor!=null?Valley.Ground.Concrete:
                    walking&&(FrontDeck(player)>.02f||Neighborhood.AtFootbridge(player))?Valley.Ground.Wood:GroundKind(player);
            }
            if(!Valley.RegionOwned&&Valley.Time>=regionClock){regionClock=Valley.Time+.5f;Valley.Region=DistrictOf(player);}
            if(!Valley.EngineOwned){
                float v=Mathf.Abs(speed);
                int band=v<7?0:v<13?1:v<20?2:v<28?3:v<37?4:5;
                float low=band==0?0:band==1?7:band==2?13:band==3?20:band==4?28:37,high=band==0?7:band==1?13:band==2?20:band==3?28:band==4?37:48;
                float pedal=walking?0:motoring?throttle:cruise?.3f:0;
                Valley.Throttle=pedal;Valley.Load=Mathf.Abs(pedal);
                Valley.Gear=walking?0:speed<-.3f?-1:band+1;
                Valley.Rpm=walking?0:850+3100*Mathf.Clamp01((v-low)/(high-low))+650*Mathf.Abs(pedal);
                Valley.Steer=steering;Valley.Braking=braking;
            }
            bool rolling=motoring&&!walking;
            for(int i=0;i<4;i++){
                var tire=tires[i];
                if(tire==null)continue;
                if(rolling&&tire.GetGroundHit(out var hit)){
                    Valley.WheelGrounded[i]=true;Valley.WheelLoad[i]=hit.force;Valley.WheelPoint[i]=hit.point;
                    Valley.WheelSlipForward[i]=hit.forwardSlip;Valley.WheelSlipSide[i]=hit.sidewaysSlip;
                    Valley.WheelSlip[i]=Mathf.Sqrt(hit.forwardSlip*hit.forwardSlip+hit.sidewaysSlip*hit.sidewaysSlip);
                    Valley.WheelSurface[i]=floor!=null?Valley.Ground.Concrete:GroundKind(new Vector2(hit.point.x,-hit.point.z),false);
                }else{
                    var socket=tire.transform.localPosition;socket.y=0;
                    Valley.WheelGrounded[i]=!rolling;Valley.WheelLoad[i]=rolling?0:3650;
                    Valley.WheelPoint[i]=car.TransformPoint(socket);
                    Valley.WheelSlip[i]=Valley.WheelSlipForward[i]=Valley.WheelSlipSide[i]=0;
                    if(!rolling)Valley.WheelSurface[i]=Valley.OnSurface;
                }
            }
            if(!Valley.CarsOwned){
                int n=0;
                for(int i=0;i<traffic.Count&&n<Valley.Cars.Length;i++){
                    var item=traffic[i];
                    if(item==null||item.road==null)continue;
                    ref var c=ref Valley.Cars[n++];
                    c.map=item.lane;c.forward=new Vector3(item.forward.x,0,-item.forward.y);
                    c.pos=data.spans.Position(item.lane,item.deck,0);
                    c.heading=Heading(item.forward);c.speed=item.speed;
                    c.braking=item.speed<item.startSpeed-.0005f||item.speed<.1f;
                    c.upper=item.deck!=null;c.type=item.type;c.id=RuntimeHelpers.GetHashCode(item);
                    int shape=Mathf.Clamp(item.type,0,Valley.CarLength.Length-1);
                    c.length=Valley.CarLength[shape];c.width=Valley.CarWidth[shape];
                }
                Valley.CarCount=n;
            }
        }

        // ===============================================================
        // Dispatch
        // ===============================================================
        // Homecoming.Start, once everything the original game creates exists.
        void StartHooks(){
            try{StartSystems();}
            catch(Exception e){
                valleyOn=false;
                if(town!=null)town.host=null;
                Debug.LogWarning("AMHERST valley disabled: "+e.GetType().Name+": "+e.Message);
                Debug.LogException(e);
            }
        }
        void StartSystems(){
            Game=this;
            lastPlayerKnown=false;
            FillClimate();FillPlayer();
            if(Valley.Classic)return;
            governorOff=testing||Valley.Has("-quality")||Valley.Off("governor");
            town.host=this;
            if(!testing&&!coop16ServerOn&&PlayerPrefs.HasKey(ExtrasKey)){
                try{extras.FromJson(PlayerPrefs.GetString(ExtrasKey));}
                catch(Exception e){Debug.LogWarning("AMHERST valley save unreadable: "+e.Message);}
            }
            valleyOn=true;
            for(int i=0;i<Valley.SystemCount;i++){
                if(Valley.Off(i))continue;
                started[i]=true;
                try{
                    switch(i){
                        case Valley.Sys.Light:LightStart();LightLoad(extras);break;
                        case Valley.Sys.Night:NightStart();NightLoad(extras);break;
                        case Valley.Sys.Folk:FolkStart();FolkLoad(extras);break;
                        case Valley.Sys.Traffic:TrafficStart();TrafficLoad(extras);break;
                        case Valley.Sys.CarFeel:CarFeelStart();CarFeelLoad(extras);break;
                        case Valley.Sys.Audio:AudioStart();AudioLoad(extras);break;
                        case Valley.Sys.Kerbside:KerbsideStart();KerbsideLoad(extras);break;
                        case Valley.Sys.Roadwear:RoadwearStart();RoadwearLoad(extras);break;
                        case Valley.Sys.Nature:NatureStart();NatureLoad(extras);break;
                        case Valley.Sys.Play:PlayStart();PlayLoad(extras);break;
                        case Valley.Sys.Errands:ErrandsStart();ErrandsLoad(extras);break;
                        case Valley.Sys.Missions:MissionsStart();MissionsLoad(extras);break;
                    }
                    live[i]=true;
                }catch(Exception e){Fault(i,e);}
            }
            int cells=town.ReplayCells();
            SeasonStart22();
            LightingChanged(false);
            int running=0;
            for(int i=0;i<Valley.SystemCount;i++)if(On(i))running++;
            Debug.Log($"AMHERST valley ready: {running} systems, {cells} cells, quality {Valley.Quality:F2}, hour {Valley.Hour:F2}, weather {Valley.Weather}");if(Valley.Testing)Debug.Log(Kerb17.Line());
        }
        // Homecoming.Update, playing frames only, between UpdateTraffic and Pose.
        void TickHooks(float dt){
            if(!valleyOn)return;
            long t13=Load13.Begin();if(On(Valley.Sys.Light))try{LightTick(dt);}catch(Exception e){Fault(Valley.Sys.Light,e);}Load13.End(Load13.SysTick+0,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Night))try{NightTick(dt);}catch(Exception e){Fault(Valley.Sys.Night,e);}Load13.End(Load13.SysTick+1,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Folk))try{FolkTick(dt);}catch(Exception e){Fault(Valley.Sys.Folk,e);}Load13.End(Load13.SysTick+2,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Traffic))try{TrafficTick(dt);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}Load13.End(Load13.SysTick+3,t13);
            t13=Load13.Begin();if(On(Valley.Sys.CarFeel))try{CarFeelTick(dt);}catch(Exception e){Fault(Valley.Sys.CarFeel,e);}Load13.End(Load13.SysTick+4,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Audio))try{AudioTick(dt);}catch(Exception e){Fault(Valley.Sys.Audio,e);}Load13.End(Load13.SysTick+5,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Kerbside))try{KerbsideTick(dt);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}Load13.End(Load13.SysTick+6,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Roadwear))try{RoadwearTick(dt);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}Load13.End(Load13.SysTick+7,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Nature))try{NatureTick(dt);}catch(Exception e){Fault(Valley.Sys.Nature,e);}Load13.End(Load13.SysTick+8,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Play))try{PlayTick(dt);}catch(Exception e){Fault(Valley.Sys.Play,e);}Load13.End(Load13.SysTick+9,t13);
            if(Life21On)try{Life21Tick(dt);}catch(Exception e){Life21Fault(e);}
            t13=Load13.Begin();if(On(Valley.Sys.Errands))try{ErrandsTick(dt);}catch(Exception e){Fault(Valley.Sys.Errands,e);}Load13.End(Load13.SysTick+10,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Missions))try{MissionsTick(dt);}catch(Exception e){Fault(Valley.Sys.Missions,e);}Load13.End(Load13.SysTick+11,t13);
        }
        // Homecoming.Update, every frame, after the play block and before streaming and drawing.
        void LateHooks(float dt){
            if(shotCamera&&lens!=null){lens.transform.SetPositionAndRotation(shotEye,shotRotation);lens.fieldOfView=shotFov;}
            FillPlayer();
            if(Valley.Classic)return;
            Shader.SetGlobalVector(Valley.TimeId,new Vector4(Valley.Time,Valley.Dt,Time.unscaledTime,Valley.Quality));
            Shader.SetGlobalVector(Valley.WindId,new Vector4(Valley.Wind.x,Valley.Wind.y,Valley.Wind.z,Valley.Gust));
            Shader.SetGlobalVector(Valley.ClimateId,new Vector4(Valley.Night,Valley.Dusk,Valley.Wet,Valley.Rain));
            Shader.SetGlobalVector(Valley.SunId,new Vector4(Valley.SunDir.x,Valley.SunDir.y,Valley.SunDir.z,Valley.Hour));
            Shader.SetGlobalVector(Valley.FogId,new Vector4(Valley.FogColor.r,Valley.FogColor.g,Valley.FogColor.b,Valley.FogDensity));
            if(Valley.TakeToast(out string message,out float seconds))Tell(message,seconds);
            if(!valleyOn)return;
            long t13=Load13.Begin();if(On(Valley.Sys.Light))try{LightLate(dt);}catch(Exception e){Fault(Valley.Sys.Light,e);}Load13.End(Load13.SysLate+0,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Night))try{NightLate(dt);}catch(Exception e){Fault(Valley.Sys.Night,e);}Load13.End(Load13.SysLate+1,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Folk))try{FolkLate(dt);}catch(Exception e){Fault(Valley.Sys.Folk,e);}Load13.End(Load13.SysLate+2,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Traffic))try{TrafficLate(dt);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}Load13.End(Load13.SysLate+3,t13);
            t13=Load13.Begin();if(On(Valley.Sys.CarFeel))try{CarFeelLate(dt);}catch(Exception e){Fault(Valley.Sys.CarFeel,e);}Load13.End(Load13.SysLate+4,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Audio))try{AudioLate(dt);}catch(Exception e){Fault(Valley.Sys.Audio,e);}Load13.End(Load13.SysLate+5,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Kerbside))try{KerbsideLate(dt);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}Load13.End(Load13.SysLate+6,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Roadwear))try{RoadwearLate(dt);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}Load13.End(Load13.SysLate+7,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Nature))try{NatureLate(dt);}catch(Exception e){Fault(Valley.Sys.Nature,e);}Load13.End(Load13.SysLate+8,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Play))try{PlayLate(dt);}catch(Exception e){Fault(Valley.Sys.Play,e);}Load13.End(Load13.SysLate+9,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Errands))try{ErrandsLate(dt);}catch(Exception e){Fault(Valley.Sys.Errands,e);}Load13.End(Load13.SysLate+10,t13);
            t13=Load13.Begin();if(On(Valley.Sys.Missions))try{MissionsLate(dt);}catch(Exception e){Fault(Valley.Sys.Missions,e);}Load13.End(Load13.SysLate+11,t13);
            WildLate22(dt);
            SeasonFrame22(dt);
        }
        // Homecoming.Place, after the new position is streamed and posed.
        void ResetHooks(){
            WildReset22();
            lastPlayerKnown=false;safeStamp=-9;surfaceAt=new Vector2(1e9f,1e9f);regionClock=0;
            season22?.Reset();
            if(!valleyOn)return;
            FillPlayer();
            if(On(Valley.Sys.Light))try{LightReset();}catch(Exception e){Fault(Valley.Sys.Light,e);}
            if(On(Valley.Sys.Night))try{NightReset();}catch(Exception e){Fault(Valley.Sys.Night,e);}
            if(Life21On)Life21Reset("moved");
            if(On(Valley.Sys.Folk))try{FolkReset();}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            if(On(Valley.Sys.Traffic))try{TrafficReset();}catch(Exception e){Fault(Valley.Sys.Traffic,e);}
            if(On(Valley.Sys.CarFeel))try{CarFeelReset();}catch(Exception e){Fault(Valley.Sys.CarFeel,e);}
            if(On(Valley.Sys.Audio))try{AudioReset();}catch(Exception e){Fault(Valley.Sys.Audio,e);}
            if(On(Valley.Sys.Kerbside))try{KerbsideReset();}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}
            if(On(Valley.Sys.Roadwear))try{RoadwearReset();}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}
            if(On(Valley.Sys.Nature))try{NatureReset();}catch(Exception e){Fault(Valley.Sys.Nature,e);}
            if(On(Valley.Sys.Play))try{PlayReset();}catch(Exception e){Fault(Valley.Sys.Play,e);}
            if(On(Valley.Sys.Errands))try{ErrandsReset();}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(On(Valley.Sys.Missions))try{MissionsReset();}catch(Exception e){Fault(Valley.Sys.Missions,e);}
        }
        // Homecoming.OnDestroy. Runs for every system that was started, even one that faulted later.
        void DisposeHooks(){
            WildDispose22();
            SeasonDispose22();
            if(!valleyOn)return;
            if(Life21On)Life21Reset("closing");
            valleyOn=false;
            if(town!=null)town.host=null;
            for(int i=0;i<live.Length;i++)live[i]=false;
            if(started[Valley.Sys.Light])try{LightDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Night])try{NightDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Folk])try{FolkDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Traffic])try{TrafficDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.CarFeel])try{CarFeelDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Audio])try{AudioDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Kerbside])try{KerbsideDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Roadwear])try{RoadwearDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Nature])try{NatureDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Play])try{PlayDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Errands])try{ErrandsDispose();}catch(Exception e){Debug.LogException(e);}
            if(started[Valley.Sys.Missions])try{MissionsDispose();}catch(Exception e){Debug.LogException(e);}
            if(Game==this)Game=null;
        }
        // Homecoming.Save, just before PlayerPrefs.Save().
        void SaveHooks(){
            if(!valleyOn)return;
            if(On(Valley.Sys.Light))try{LightSave(extras);}catch(Exception e){Fault(Valley.Sys.Light,e);}
            if(On(Valley.Sys.Night))try{NightSave(extras);}catch(Exception e){Fault(Valley.Sys.Night,e);}
            if(On(Valley.Sys.Folk))try{FolkSave(extras);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            if(On(Valley.Sys.Traffic))try{TrafficSave(extras);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}
            if(On(Valley.Sys.CarFeel))try{CarFeelSave(extras);}catch(Exception e){Fault(Valley.Sys.CarFeel,e);}
            if(On(Valley.Sys.Audio))try{AudioSave(extras);}catch(Exception e){Fault(Valley.Sys.Audio,e);}
            if(On(Valley.Sys.Kerbside))try{KerbsideSave(extras);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}
            if(On(Valley.Sys.Roadwear))try{RoadwearSave(extras);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}
            if(On(Valley.Sys.Nature))try{NatureSave(extras);}catch(Exception e){Fault(Valley.Sys.Nature,e);}
            if(On(Valley.Sys.Play))try{PlaySave(extras);}catch(Exception e){Fault(Valley.Sys.Play,e);}
            if(On(Valley.Sys.Errands))try{ErrandsSave(extras);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(On(Valley.Sys.Missions))try{MissionsSave(extras);}catch(Exception e){Fault(Valley.Sys.Missions,e);}
            try{PlayerPrefs.SetString(ExtrasKey,extras.ToJson());}
            catch(Exception e){Debug.LogWarning("AMHERST valley save skipped: "+e.Message);}
        }
        // Called by Neighborhood when a cell is attached or about to be retired.
        internal void CellAttachedHooks(in Valley.Cell cell){
            if(!valleyOn)return;
            if(On(Valley.Sys.Night))try{NightCellAttached(in cell);}catch(Exception e){Fault(Valley.Sys.Night,e);}
            if(On(Valley.Sys.Folk))try{FolkCellAttached(in cell);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            if(On(Valley.Sys.Traffic))try{TrafficCellAttached(in cell);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}
            if(On(Valley.Sys.Kerbside))try{KerbsideCellAttached(in cell);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}
            if(On(Valley.Sys.Roadwear))try{RoadwearCellAttached(in cell);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}
            if(On(Valley.Sys.Nature))try{NatureCellAttached(in cell);}catch(Exception e){Fault(Valley.Sys.Nature,e);}
            if(On(Valley.Sys.Errands))try{ErrandsCellAttached(in cell);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
        }
        internal void CellRetiredHooks(in Valley.Cell cell){
            if(!valleyOn)return;
            if(On(Valley.Sys.Night))try{NightCellRetired(in cell);}catch(Exception e){Fault(Valley.Sys.Night,e);}
            if(On(Valley.Sys.Folk))try{FolkCellRetired(in cell);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            if(On(Valley.Sys.Traffic))try{TrafficCellRetired(in cell);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}
            if(On(Valley.Sys.Kerbside))try{KerbsideCellRetired(in cell);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}
            if(On(Valley.Sys.Roadwear))try{RoadwearCellRetired(in cell);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}
            if(On(Valley.Sys.Nature))try{NatureCellRetired(in cell);}catch(Exception e){Fault(Valley.Sys.Nature,e);}
            if(On(Valley.Sys.Errands))try{ErrandsCellRetired(in cell);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
        }

        // ---- lighting ----
        void RigHooks(){
            if(Valley.Classic||Valley.Off(Valley.Sys.Light))return;
            try{LightRig();}catch(Exception e){Fault(Valley.Sys.Light,e);}
        }
        bool PresetTaken(){
            if(Valley.Classic||Valley.Off(Valley.Sys.Light))return false;
            bool handled=false;
            try{LightPreset(ref handled);}catch(Exception e){Fault(Valley.Sys.Light,e);handled=false;}
            if(handled)LightingChanged(false);
            return handled;
        }
        void PresetHooks(){LightingChanged(true);}
        void LightingChanged(bool original){
            Valley.LightingSerial++;
            if(Valley.Classic)return;
            if(original&&On(Valley.Sys.Light))try{LightApplied();}catch(Exception e){Fault(Valley.Sys.Light,e);}
            if(!valleyOn)return;
            if(On(Valley.Sys.Night))try{NightLighting();}catch(Exception e){Fault(Valley.Sys.Night,e);}
            if(On(Valley.Sys.Nature))try{NatureLighting();}catch(Exception e){Fault(Valley.Sys.Nature,e);}
        }

        // ---- input ----
        void InputHooks(float dt,ref float gas,ref float turn){
            handbrakeInput=runInput=false;
            if(!valleyOn)return;
            if(On(Valley.Sys.Play))try{PlayInput(dt,ref gas,ref turn,ref handbrakeInput,ref runInput);}catch(Exception e){Fault(Valley.Sys.Play,e);}
            if(On(Valley.Sys.Errands))try{ErrandsInput(dt,ref gas,ref turn,ref handbrakeInput,ref runInput);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(On(Valley.Sys.Missions))try{MissionsInput(dt,ref gas,ref turn,ref handbrakeInput,ref runInput);}catch(Exception e){Fault(Valley.Sys.Missions,e);}
            gas=float.IsNaN(gas)?0:Mathf.Clamp(gas,-1,1);turn=float.IsNaN(turn)?0:Mathf.Clamp(turn,-1,1);
        }
        bool ExtraTap(Key key){
            if(!valleyOn||testing&&!Pad16.Testing)return false;
            bool pressed=PadKey(key,false);      // the pad is not part of play: it works with play off
            if(On(Valley.Sys.Play))try{PlayTap(key,ref pressed);}catch(Exception e){Fault(Valley.Sys.Play,e);}
            return pressed;
        }
        bool ExtraHeld(Key key){
            if(!valleyOn||testing&&!Pad16.Testing)return false;
            bool held=PadKey(key,true);
            if(On(Valley.Sys.Play))try{PlayHeld(key,ref held);}catch(Exception e){Fault(Valley.Sys.Play,e);}
            return held;
        }
        static bool PadKey(Key key,bool held){
            try{return held?Pad16.Held(key):Pad16.Tap(key);}
            catch(Exception e){
                Valley.Disable("pad",e.GetType().Name+": "+e.Message);Debug.LogException(e);
                Pad16.Host.pad16Live=false;Pad16.Host.Pad16Silence();
                return false;
            }
        }

        // ---- driving ----
        void TorqueHooks(float gas,float forwardSpeed,bool handbrake,ref float torque,ref float brake){
            if(!valleyOn||!On(Valley.Sys.CarFeel))return;
            float t=torque,b=brake;
            try{CarFeelTorque(gas,forwardSpeed,handbrake,ref t,ref b);}catch(Exception e){Fault(Valley.Sys.CarFeel,e);return;}
            if(!float.IsNaN(t)&&!float.IsInfinity(t))torque=t;
            if(!float.IsNaN(b)&&!float.IsInfinity(b))brake=Mathf.Max(0,b);
        }
        void StepHooks(){
            safePosition=chassis.position;safeRotation=chassis.rotation;safeStamp=Valley.Time;
            if(!valleyOn||!On(Valley.Sys.CarFeel))return;
            try{CarFeelStep(Step);}catch(Exception e){Fault(Valley.Sys.CarFeel,e);}
        }
        bool DriveBarred(Vector2 centre,float nose,float forwardSpeed){
            if(!valleyOn)return false;
            bool blocked=false;
            var forward=Direction(nose);
            if(On(Valley.Sys.Traffic))try{TrafficDriveBlocked(centre,forward,forwardSpeed,ref blocked);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}
            if(!blocked&&On(Valley.Sys.Kerbside))try{KerbsideDriveBlocked(centre,forward,forwardSpeed,ref blocked);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}
            if(!blocked&&On(Valley.Sys.Folk))try{FolkDriveBlocked(centre,forward,forwardSpeed,ref blocked);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            return blocked;
        }
        bool ImpactHandled(Vector2 centre,float nose,float forwardSpeed){
            if(!valleyOn||(!On(Valley.Sys.CarFeel)&&!On(Valley.Sys.Audio)))return false;
            var forward=Direction(nose);
            float reach=forwardSpeed<0?-1.83f:1.92f;
            var probe=centre+forward*reach;
            bool recent=Valley.Time-safeStamp<.3f;
            var impact=new Valley.Impact{point=centre,probe=probe,heading=nose,forwardSpeed=forwardSpeed,
                front=forwardSpeed>=0,rear=forwardSpeed<0,velocity=chassis.linearVelocity,
                safePosition=recent?safePosition:chassis.position,safeRotation=recent?safeRotation:chassis.rotation};
            bool middle=false;
            try{
                impact.bridge=BridgeBarrier(centre,.94f)||BridgeBarrier(probe,.82f);
                middle=BridgeBarrier(centre,.94f)||town.Blocked(centre,.91f);
            }catch(Exception e){Debug.LogException(e);}
            var back=new Vector2(impact.safePosition.x,-impact.safePosition.z)-centre;
            impact.normal=middle&&back.sqrMagnitude>1e-6f?back.normalized:-forward*Mathf.Sign(reach);
            bool handled=false;
            if(On(Valley.Sys.CarFeel))try{CarFeelImpact(in impact,ref handled);}catch(Exception e){Fault(Valley.Sys.CarFeel,e);handled=false;}
            if(On(Valley.Sys.Audio))try{AudioImpact(in impact);}catch(Exception e){Fault(Valley.Sys.Audio,e);}
            return handled;
        }
        bool WalkBarred(Vector2 to){
            if(!valleyOn)return false;
            bool blocked=false;
            if(On(Valley.Sys.Kerbside))try{KerbsideWalkBlocked(player,to,ref blocked);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}
            if(!blocked&&On(Valley.Sys.Folk))try{FolkWalkBlocked(player,to,ref blocked);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            if(!blocked&&On(Valley.Sys.Errands))try{ErrandsWalkBlocked(player,to,ref blocked);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(!blocked&&On(Valley.Sys.Missions))try{MissionsWalkBlocked(player,to,ref blocked);}catch(Exception e){Fault(Valley.Sys.Missions,e);}
            return blocked;
        }

        // ---- camera ----
        void CameraHooks(float dt){
            if(!valleyOn||lens==null||shotCamera)return;
            var view=lens.transform;
            Vector3 eye=view.position,aim=eye+view.forward*10;
            float fov=lens.fieldOfView;
            bool handled=false;
            int mode=inspecting?4:walking?(walker!=null&&walker.gameObject.activeSelf?2:3):hood?1:0;
            if(On(Valley.Sys.CarFeel))try{CarFeelCamera(dt,mode,ref eye,ref aim,ref fov,ref handled);}catch(Exception e){Fault(Valley.Sys.CarFeel,e);}
            if(On(Valley.Sys.Play))try{PlayCamera(dt,mode,ref eye,ref aim,ref fov,ref handled);}catch(Exception e){Fault(Valley.Sys.Play,e);}
            if(On(Valley.Sys.Errands))try{ErrandsCamera(dt,mode,ref eye,ref aim,ref fov,ref handled);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(On(Valley.Sys.Missions))try{MissionsCamera(dt,mode,ref eye,ref aim,ref fov,ref handled);}catch(Exception e){Fault(Valley.Sys.Missions,e);}
            if(!handled)return;
            var gaze3=aim-eye;
            if(gaze3.sqrMagnitude<1e-6f||float.IsNaN(gaze3.x+gaze3.y+gaze3.z+eye.x+eye.y+eye.z))return;
            view.SetPositionAndRotation(eye,Quaternion.LookRotation(gaze3));
            if(fov>1&&fov<170)lens.fieldOfView=fov;
        }

        // ---- characters ----
        void FootHooks(CastRig rig){
            if(rig==null||rig!=activePerson||rig.left==null||rig.right==null)return;
            bool left=rig.left.planted,right=rig.right.planted;
            if(valleyOn&&walking&&pace>.3f){
                if(left&&!footLeft&&rig.left.toe!=null)Footfall(-1,rig.left.toe.position);
                if(right&&!footRight&&rig.right.toe!=null)Footfall(1,rig.right.toe.position);
            }
            footLeft=left;footRight=right;
        }
        void Footfall(int side,Vector3 position){
            Valley.FootfallCount++;Valley.FootfallSide=side;Valley.FootfallPos=position;Valley.FootfallGround=Valley.OnSurface;
            if(On(Valley.Sys.Audio))try{AudioFootfall(side,position,Valley.OnSurface,runWeight);}catch(Exception e){Fault(Valley.Sys.Audio,e);}
            if(On(Valley.Sys.Nature))try{NatureFootfall(side,position,Valley.OnSurface,runWeight);}catch(Exception e){Fault(Valley.Sys.Nature,e);}
        }

        // ---- HUD and menus ----
        void HudHooks(){
            if(!valleyOn||Event.current==null||Event.current.type!=EventType.Repaint)return;
            if(On(Valley.Sys.Light))try{LightHud();}catch(Exception e){Fault(Valley.Sys.Light,e);}
            if(On(Valley.Sys.CarFeel))try{CarFeelHud();}catch(Exception e){Fault(Valley.Sys.CarFeel,e);}
            if(On(Valley.Sys.Play))try{PlayHud();}catch(Exception e){Fault(Valley.Sys.Play,e);}
            if(On(Valley.Sys.Errands))try{ErrandsHud();}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(On(Valley.Sys.Missions))try{MissionsHud();}catch(Exception e){Fault(Valley.Sys.Missions,e);}
        }
        bool ExtraPage(){
            if(page<Valley.PagePlay)return false;
            int system=page<Valley.PageErrands?Valley.Sys.Play:page<Valley.PageMissions?Valley.Sys.Errands:Valley.Sys.Missions;
            if(!valleyOn||!On(system)){page=0;return false;}
            try{if(system==Valley.Sys.Play)PlayPage(page);else if(system==Valley.Sys.Errands)ErrandsPage(page);else MissionsPage(page);}
            catch(Exception e){
                // IMGUI ends a layout pass with an ExitGUIException: that is not a fault.
                if(e is ExitGUIException)throw;
                Fault(system,e);page=0;
            }
            return true;
        }
        void PauseHooks(Rect panel){
            if(!valleyOn)return;
            if(On(Valley.Sys.Play))try{PlayPause(panel);}catch(Exception e){if(e is ExitGUIException)throw;Fault(Valley.Sys.Play,e);}
            if(On(Valley.Sys.Errands))try{ErrandsPause(panel);}catch(Exception e){if(e is ExitGUIException)throw;Fault(Valley.Sys.Errands,e);}
            if(On(Valley.Sys.Missions))try{MissionsPause(panel);}catch(Exception e){if(e is ExitGUIException)throw;Fault(Valley.Sys.Missions,e);}
        }
        void MapHooks(Vector2 mid,Vector2 center,float zoom,float width,float height,bool small){
            if(!valleyOn||Event.current==null||Event.current.type!=EventType.Repaint)return;
            var view=new Valley.MapView(mid,center,zoom,width,height,small);
            if(On(Valley.Sys.Play))try{PlayMap(in view);}catch(Exception e){Fault(Valley.Sys.Play,e);}
            if(On(Valley.Sys.Errands))try{ErrandsMap(in view);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(On(Valley.Sys.Missions))try{MissionsMap(in view);}catch(Exception e){Fault(Valley.Sys.Missions,e);}
            Events16Map(in view);      // the encounters start themselves and need no system
        }
    }
}
