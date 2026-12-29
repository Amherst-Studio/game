using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Amherst {
    public sealed partial class Neighborhood {
        internal void Materials72(Homecoming game,Vector2 at){
            foreach(var entry in active){
                if(Gap2(entry.Key,at)>22500)continue;
                game.Collect72(entry.Value.root);
                if(streetHomes.TryGetValue(entry.Key,out var group)&&group.near!=null)
                    foreach(var house in group.near)if(house&&house.activeSelf)game.Collect72(house);
            }
            var eye=new Vector3(at.x,0,-at.y);
            foreach(var entry in fabricLive){
                if(FabricGap(entry.Key,eye)>450)continue;
                var live=entry.Value;
                game.Collect72(live.nearShown?live.near:live.far);
            }
        }
        internal Homecoming.Wait72 Missing72(Vector2 at){
            var missing=(Homecoming.Wait72)0;
            // Attach publishes the ground layers and grove together with the cell.
            // Far surfaces stay pending until somebody comes near them. Only those around the player count.
            bool ground=Intro32HomeReady(at);
            foreach(var item in u2Pending)if(item.Gap(at)<=60*60){ground=false;break;}
            if(!ground)missing|=Homecoming.Wait72.CellsAndGround;
            if(waitingHomes72)missing|=Homecoming.Wait72.HouseDetails;
            if(fabric!=null){
                if(fabricPending!=0||!fabricDone.IsEmpty||fabricUpload36!=null)missing|=Homecoming.Wait72.HouseShells;
                foreach(var live in fabricLive.Values){
                    var page=live.houses68;
                    if(live.nearShown&&page!=null&&page.next68<page.parts68.Count){
                        missing|=Homecoming.Wait72.HouseDetails;
                        break;
                    }
                }
            }
            if(grass9Waiting>0||under18!=null&&under18.waiting>0||yardAsks21.Count>0)
                missing|=Homecoming.Wait72.Plants;
            return missing;
        }
    }

    public sealed partial class Homecoming {
        [System.Flags] internal enum Wait72 {
            None=0,CellsAndGround=1,HouseShells=2,HouseDetails=4,Plants=8,Shaders=16,Mips=32,
            People=64,Cars=128,Sound=256,Poses=512,Lighting=1024,Join=2048,Defeat=4096,Route=8192
        }
        int carsFrame72=-1,folkFrame72=-1;
        bool use72,active72,bus72,joining72,skipZoom72,passed72,timedOut72;
        UIDocument cover72;
        VisualElement curtain72,waitRing72;
        float black72,poseTime72,plantTime72,fade72,zoom72;
        int renders72,stage72;
        double deadline72;
        Wait72 missing72;
        Vector3 high72,shoulder72;
        Quaternion facing72;
        const float duration72=3;
        readonly List<Renderer> renderers72=new List<Renderer>(256);
        readonly List<Material> materials72=new List<Material>(32);
        readonly List<int> properties72=new List<int>(64);
        readonly HashSet<Material> seen72=new HashSet<Material>();
        readonly HashSet<Texture2D> textures72=new HashSet<Texture2D>();
        bool sampled72;

        // Unity may finish the queue at a coarser mip to stay within its budget.
        internal void Collect72(GameObject root){
            if(!root)return;
            root.GetComponentsInChildren(false,renderers72);
            foreach(var renderer in renderers72){
                renderer.GetSharedMaterials(materials72);
                foreach(var material in materials72){
                    if(!material||!seen72.Add(material))continue;
                    material.GetTexturePropertyNameIDs(properties72);
                    foreach(int id in properties72)
                        if(material.GetTexture(id) is Texture2D t&&t.streamingMipmaps)textures72.Add(t);
                }
            }
        }
        bool Resident72(){
            if(!QualitySettings.streamingMipmapsActive)return true;
            if(Texture.streamingTexturePendingLoadCount!=0||Texture.streamingTextureLoadingCount!=0)return false;
            if(!sampled72){
                town.Materials72(this,player);
                Collect72(walker.gameObject);Collect72(car.gameObject);
                sampled72=true;
            }
            foreach(var t in textures72)
                if(t&&t.desiredMipmapLevel>=0&&(t.loadedMipmapLevel<0||t.loadedMipmapLevel>t.desiredMipmapLevel))return false;
            return true;
        }

        void Cover72(){
            if(!cover72){
                var go=new GameObject("Arrival72");
                go.transform.SetParent(transform,false);
                go.SetActive(false);
                cover72=go.AddComponent<UIDocument>();
                cover72.panelSettings=Resources.Load<PanelSettings>("AmherstPanel");
                cover72.visualTreeAsset=Resources.Load<VisualTreeAsset>("Intro30");
                cover72.sortingOrder=99;
                go.SetActive(true);
                var root=cover72.rootVisualElement;
                root.styleSheets.Add(Resources.Load<StyleSheet>("Intro30Styles"));
                curtain72=root.Q("cinema");
                waitRing72=root.Q("loading72");
                waitRing72.generateVisualContent+=DrawWait72;
                RenderPipelineManager.endCameraRendering+=Rendered72;
            }
            curtain72.style.display=DisplayStyle.Flex;
            curtain72.style.backgroundColor=Color.black;
            waitRing72.style.display=DisplayStyle.Flex;
            black72=1;
        }
        void Rendered72(ScriptableRenderContext context,Camera camera){
            if(camera==lens&&active72)renders72++;
        }
        void Dispose72(){
            RenderPipelineManager.endCameraRendering-=Rendered72;
            if(cover72)Destroy(cover72.gameObject);
            cover72=null;
        }
        void Begin72(bool bus,bool joining){
            Cover72();
            active72=true;bus72=bus;joining72=joining;
            skipZoom72=passed72=timedOut72=false;
            poseTime72=fade72=zoom72=0;
            renders72=stage72=0;
            sampled72=false;
            seen72.Clear();textures72.Clear();
            deadline72=Time.realtimeSinceStartupAsDouble+25;plantTime72=0;
            if(bus)return;
            if(!intro30Blocked){Actions.Intro30Gameplay(false);intro30Blocked=true;}
            if(!joining&&page==Coop16PageId)Coop16ClosePage(0);
            // Keep the car at its saved spot. Arrive beside the driver's door.
            if(!walking){
                parked=player;parkedHeading=heading;parkFloor=floor;
                ParkPhysics();
                var side=WorldData.Direction(heading+Mathf.PI*.5f)*1.94f;
                bool Free72(Vector2 p)=>!town.Blocked(p,.35f)&&!BridgeBarrier(p,.35f)&&
                    !BoltwoodDoorBlocked(p)&&(floor==null||floor.Contains(p));
                if(Free72(player-side))player-=side;
                else if(Free72(player+side))player+=side;
                else if(SidewalkNear(player,out var walk)&&Free72(walk))player=walk;
                else{
                    for(int i=0;i<32;i++){
                        var spot=parked+WorldData.Direction(heading+i*2.4f)*(2.6f+i*.12f);
                        if(!Free72(spot))continue;
                        player=spot;break;
                    }
                }
                walking=true;lastPose=player;bodyAngle=heading;
            }
            onFootView=hood=cruise=false;
            speed=pace=runWeight=0;
            if(Move10On)Move10Begin();
            Pose(1);
            flightPeak41=gfx15.preset==0?320:180;
        }
        void Uncover72(){
            if(curtain72!=null)curtain72.style.display=DisplayStyle.None;
            black72=0;active72=false;
            seen72.Clear();textures72.Clear();materials72.Clear();renderers72.Clear();
            if(!bus72){
                if(hint72!=null)hint72.style.display=DisplayStyle.None;
                intro30Input?.Dispose();intro30Input=null;
                hint72=null;
                Intro30Handover();
            }
        }
        Wait72 Check72(float dt){
            var wait=town.Missing72(player);
            if(joining72)wait|=Wait72.Join;
            if(street13Outcome!=0)wait|=Wait72.Defeat;
            foreach(var state in warmed)
                if(state.completedWarmupCount<state.totalGraphicsStateCount)wait|=Wait72.Shaders;
            if((wait&(Wait72.CellsAndGround|Wait72.HouseShells|Wait72.HouseDetails))==0&&!Resident72())wait|=Wait72.Mips;
            // The bus shot freezes the simulation and poses its own actors.
            if(!bus72){
                if(!folkReady||folkFrame72!=Time.frameCount-1||folkPrefill>0||coop16Client&&!Coop29OwnCrowd&&!coop16FolkHeard||
                    !coop16Client&&folkTarget>0&&folkAlive==0)wait|=Wait72.People;
                if(!trafficLive||carsFrame72!=Time.frameCount||coop16Client&&!coop16CarsHeard||
                    !coop16Client&&trafficTarget>0&&traffic.Count==0)wait|=Wait72.Cars;
                if((wait&(Wait72.People|Wait72.Cars|Wait72.Join|Wait72.CellsAndGround))!=0)poseTime72=0;
                else poseTime72+=Mathf.Min(dt,.066f);
                if(poseTime72<1)wait|=Wait72.Poses;
            }
            if(mix==null||mix.town==null||townAudio==null||!townAudio.Live)wait|=Wait72.Sound;
            // A patch the ground refuses is never made. From 180 m up nobody misses it, so plants alone hold the start 2 s at most.
            if(wait==Wait72.Plants&&(plantTime72+=dt)>2)wait=0;
            if(wait!=0)renders72=0;
            if(renders72<8)wait|=Wait72.Lighting;
            return wait;
        }

        void Frame72(){
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(!Application.isFocused&&!testing)dt=0;
            if(joining72&&coop16==null)joining72=false;
            if(bus72){
                walker.gameObject.SetActive(false);
                SchoolCamera(0,SchoolTravel(0),0);
            }
            shoulder72=lens.transform.position;
            if(!passed72){
                missing72=Check72(dt);
                if(!bus72&&stage72<3){
                    if(missing72==0){stage72++;renders72=0;sampled72=false;}
                    missing72|=Wait72.Route;
                }
                bool expired=Time.realtimeSinceStartupAsDouble>=deadline72;
                if(!Intro30Covers&&(missing72==0||expired)&&(!soundFading72||bus72)){
                    timedOut72=missing72!=0;
                    if(timedOut72)Debug.LogWarning($"AMHERST start72 timeout 25s missing={missing72} stage={stage72} frames={renders72}");
                    passed72=true;
                    stage72=3;
                    waitRing72.style.display=DisplayStyle.None;
                    if(!bus72){
                        if(Intro30Playing)Intro30Close();
                        BindHint72(cover72.rootVisualElement);
                        intro30Input=Actions.Intro30Listen(Intro30Press);
                        intro30Skip=false;
                    }
                }
                if(!bus72&&stage72>0)Descent72(stage72==1?.51f:stage72==2?1.04f:Switch30Up);
                high72=lens.transform.position;facing72=lens.transform.rotation;
                return;
            }
            if(black72>0){
                // Keep one fully exposed frame before the first step.
                fade72+=dt;
                black72=1-Mathf.SmoothStep(0,1,fade72/.75f);
                curtain72.style.backgroundColor=new Color(0,0,0,black72);
                lens.transform.SetPositionAndRotation(high72,facing72);
                if(!bus72)lens.fieldOfView=60;
                return;
            }
            if(bus72){Uncover72();return;}
            zoom72=skipZoom72?duration72:Mathf.Min(duration72,zoom72+dt);
            if(zoom72>=duration72){Uncover72();return;}
            Descent72(Switch30Up*(1-zoom72/duration72));
        }
        void Descent72(float step){
            var cam=lens.transform;
            float h=Switch30Altitude(step);
            var focus=walker.position+Vector3.up*1.35f;
            FlightPose72(step,focus,cam.eulerAngles.y+22,cam.position,cam.rotation,lens.fieldOfView,
                out var eye,out var rotation,out float fov);
            var map=new Vector2(eye.x,-eye.z);
            float ground=data.Height(map);
            if(eye.y<ground+25&&town.InBuilding(map)){
                eye.x=focus.x;eye.z=focus.z;
                eye.y=Mathf.Max(focus.y,eye.y);
            }
            eye.y=Mathf.Max(eye.y,ground+.45f);
            cam.SetPositionAndRotation(eye,rotation);
            lens.fieldOfView=fov;
        }
    }
}
