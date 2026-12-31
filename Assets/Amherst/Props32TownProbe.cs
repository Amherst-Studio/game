#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst {
    internal sealed partial class Autumn21 {
        internal Mesh Props32Mesh(int kind,bool far)=>(far?farMeshes:nearMeshes)[kind];
        internal int Props32StandCount=>plannedStands.Count;
        internal Vector2 Props32Road(int i)=>plannedStands[i].roadPoint;
        internal Transform Props32Counter(int i){
            if(!sites.TryGetValue(plannedStands[i].cell,out var site)||!site.root)return null;
            return site.root.transform.Find("Counter");
        }

        internal readonly System.Collections.Generic.List<(GameObject yard,Vector3 center,Vector3 facing)> props32Porches=new();
        void Props32RememberPorch(GameObject yard){
            Vector3 mum=default,wreath=default,front=default;
            foreach(var prop in group){
                if(prop.kind==Mum)mum=prop.pos;
                if(prop.kind==Autumn21Mesh.Wreath){wreath=prop.pos;front=prop.rot*Vector3.forward;}
            }
            if(mum==default||wreath==default)return;
            props32Porches.RemoveAll(p=>!p.yard);
            props32Porches.Add((yard,(mum+wreath)*.5f,front));
        }

        internal void Props32Counts(){
            int near=0,far=0,groups=0;
            foreach(var site in sites.Values)foreach(var mesh in site.meshes){
                if(!mesh)continue;
                if((groups++&1)==0)near+=(int)mesh.GetIndexCount(0)/3;
                else far+=(int)mesh.GetIndexCount(0)/3;
            }
            Debug.Log($"props32-town resident yards {groups/2}, triangles {near}/{far}, shared materials {ink} and {foliage}");
        }
    }

    public sealed partial class Neighborhood {
        internal Mesh Props32Front(FrontArt22.Part part,bool far)=>frontArt22?.Props32Part(part,far);
    }

    public sealed partial class Homes16Host {
        // Preview only the visual state. Never buy a property or touch the save.
        int props32PreviewPlace=-1;
        bool props32PreviewOwned;
        internal static bool Props32Preview(int place,bool owned){
            if(!homes16Live||!homes16Live.homes16Paint)return false;
            homes16Live.props32PreviewPlace=place;
            homes16Live.props32PreviewOwned=owned;
            return true;
        }
        internal static Mesh Props32RealtyMesh(int i,int lod)=>homes16Live.homes16Art[i,lod];
    }

    public sealed partial class Homecoming {
        int props32TownFailures;
        void Props32TownCheck(bool ok,string detail){
            if(!ok)props32TownFailures++;
            Debug.Log("PROBE "+(ok?"PASS":"FAIL")+" props32-town "+detail);
        }

        IEnumerator Props32TownPhoto(string name,Vector3 eye,Vector3 target,float fov,int hour){
            Valley.RequestHour(hour,true);
            HoldCamera(eye,target,fov);
            for(int i=0;i<18;i++)yield return null;
            yield return new WaitForEndOfFrame();
            var shot=CaptureView();
            Props32TownCheck(shot!=null,name);
            if(!shot)yield break;
            File.WriteAllBytes(Path.Combine(TestFolder,"props32-town-"+name+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }

        static int Props32TownTriangles(Mesh mesh){
            int count=0;
            if(mesh)for(int i=0;i<mesh.subMeshCount;i++)count+=(int)mesh.GetIndexCount(i)/3;
            return count;
        }

        IEnumerator Props32TownAnimals(){
            foreach(var kind in new[]{WildKind22.Squirrel,WildKind22.Crow,WildKind22.Pigeon,WildKind22.Chicken,WildKind22.Dog}){
                var model=Resources.Load<GameObject>("Props32Town/"+kind);
                int near=0,far=0;
                if(model)foreach(var part in model.GetComponentsInChildren<MeshFilter>(true)){
                    int copies=part.name.Contains("_Lead_")?4:part.name.Contains("_Fore_")||part.name.Contains("_Hind_")?2:1;
                    int count=copies*Props32TownTriangles(part.sharedMesh);
                    if(part.name.EndsWith("_LOD0"))near+=count;
                    else if(part.name.EndsWith("_LOD1"))far+=count;
                }
                int limit=kind==WildKind22.Squirrel?2000:kind==WildKind22.Dog?3500:kind==WildKind22.Chicken?1600:1200;
                Props32TownCheck(near>0&&far>0&&near<=limit&&far<=limit/3&&wildModels22.HasRig32(kind),$"{kind} {near}/{far}");
            }
            IEnumerator Photo(WildGroup22 group,string label){
                WildLook22(group,3);
                yield return null;
                yield return new WaitForEndOfFrame();
                var shot=CaptureView();
                Props32TownCheck(shot!=null,label);
                if(shot){
                    File.WriteAllBytes(Path.Combine(TestFolder,"props32-town-"+label+".png"),shot.EncodeToPNG());
                    Destroy(shot);
                }
            }
            WildVisitProbe22(new Vector2(662,-1016));
            for(int i=0;i<360;i++){
                yield return null;
                if(i>80&&WildPick22(WildKind22.Squirrel)!=null&&WildPick22(WildKind22.Crow)!=null)break;
            }
            var crow=WildPick22(WildKind22.Crow);
            Props32TownCheck(crow!=null,"crow");
            if(crow!=null)yield return Photo(crow,"crow");
            var squirrel=WildPick22(WildKind22.Squirrel);
            Props32TownCheck(squirrel!=null,"squirrel");
            if(squirrel!=null){
                yield return Photo(squirrel,"squirrel-rest");
                WildShot22(squirrel.site.a);
                bool running=false;
                for(int i=0;i<240;i++){
                    yield return null;
                    if(!running&&squirrel.bodies[0].speed>2){running=true;yield return Photo(squirrel,"squirrel-run");}
                    if(squirrel.state==WildState22.Perched)break;
                }
                Props32TownCheck(running&&squirrel.state==WildState22.Perched,"squirrel run and climb");
                if(squirrel.state==WildState22.Perched)yield return Photo(squirrel,"squirrel-bark");
            }
            WildVisitProbe22(new Vector2(-398,1650));
            for(int i=0;i<300;i++){
                yield return null;
                if(i>90&&WildPick22(WildKind22.Pigeon)!=null&&System.Array.Exists(wildDogs22,d=>d.active))break;
            }
            bool walkingDog=false;
            foreach(var dog in wildDogs22){
                if(!dog.active||!folks[dog.owner].alive||dog.id!=folks[dog.owner].id)continue;
                walkingDog=true;
                yield return Props32TownPhoto("dog",dog.feet+dog.facing*new Vector3(2.5f,1,1.3f),dog.feet+Vector3.up*.71f,40,13);
                break;
            }
            Props32TownCheck(walkingDog,"leashed dog");
            var flock=WildPick22(WildKind22.Pigeon);
            Props32TownCheck(flock!=null,"pigeon");
            if(flock!=null){
                yield return Photo(flock,"pigeon-walk");
                WildShot22(WildMap22(flock.bodies[0].feet));
                for(int i=0;i<180&&flock.bodies[0].flight<.85f;i++)yield return null;
                Props32TownCheck(flock.bodies[0].flight>=.85f,"pigeon flight");
                if(flock.bodies[0].flight>=.85f)yield return Photo(flock,"pigeon-flight");
            }
            WildVisitProbe22(new Vector2(121,-933),12,2);
            for(int i=0;i<280;i++){
                yield return null;
                if(i>30&&WildPick22(WildKind22.Chicken)!=null)break;
            }
            var hens=WildPick22(WildKind22.Chicken);
            Props32TownCheck(hens!=null,"hens");
            if(hens!=null){
                for(int i=0;i<120&&hens.bodies[0].alert>.24f;i++)yield return null;
                yield return Photo(hens,"hens");
            }
            ReleaseCamera();
        }


        IEnumerator Props32TownSeason(){
            Props32TownCheck(autumn21!=null,"autumn active");
            if(autumn21==null)yield break;
            for(int k=0;k<Autumn21Mesh.KindCount;k++){
                string name=Autumn21Mesh.Authored(k);
                if(name==null)continue;
                var close=autumn21.Props32Mesh(k,false);
                var simple=autumn21.Props32Mesh(k,true);
                int n=Props32TownTriangles(close),f=Props32TownTriangles(simple);
                Props32TownCheck(close&&simple&&close.name.StartsWith(name+"_LOD0")&&simple.name.StartsWith(name+"_LOD1")&&
                    n>f&&f>0&&close.subMeshCount==1&&simple.subMeshCount==1,$"{name} kind {k} {n}/{f}");
            }
            bool porch=false;
            foreach(var place in new[]{new Vector2(-770,3092),new Vector2(662,-1016),new Vector2(121,-933),new Vector2(-550,1780)}){
                Teleport(place,0);
                for(int i=0;i<420&&!porch;i++){
                    yield return null;
                    if(i<90||i%20!=0)continue;
                    foreach(var p in autumn21.props32Porches){
                        if(!p.yard)continue;
                        Vector3 center=default;
                        float best=25;
                        foreach(var cell in kerbside.cells.Values)if(cell.done)foreach(var prop in cell.placed){
                            if(prop.kind!=Kind.CornStalks)continue;
                            var point=data.World(prop.position,prop.lift+1);
                            float d=(point-p.center).sqrMagnitude;
                            if(d>=best)continue;
                            center=(point+p.center)*.5f;
                            best=d;
                        }
                        if(best==25)continue;
                        porch=true;
                        autumn21.Props32Counts();
                        foreach(int hour in new[]{13,23})foreach(int distance in new[]{2,10}){
                            string label="porch-"+distance+(hour==13?"-day":"-night");
                            yield return Props32TownPhoto(label,center+p.facing*distance+Vector3.up*.64f,center,distance==2?80:42,hour);
                        }
                        ReleaseCamera();
                        break;
                    }
                }
                if(porch)break;
            }
            Props32TownCheck(porch,"corn, mum and wreath together");
            Transform counter=null;
            for(int i=0;i<autumn21.Props32StandCount&&!counter;i++){
                Teleport(autumn21.Props32Road(i),0);
                for(int f=0;f<360&&!counter;f++){
                    yield return null;
                    counter=autumn21.Props32Counter(i);
                }
            }
            Props32TownCheck(counter,"roadside farm stand");
            if(counter){
                var front=counter.forward;
                yield return Props32TownPhoto("counter",counter.position+front*1.46f+Vector3.up*1.53f,
                    counter.position+Vector3.up*1.08f,68,12);
                yield return Props32TownPhoto("road",counter.position+front*15+Vector3.up*1.52f,
                    counter.position+Vector3.up*1.18f,39,12);
                ReleaseCamera();
            }
        }

        IEnumerator Props32TownMarket(){
            if(draw22==null){Props32TownCheck(false,"market drawer");yield break;}
            for(int i=0;i<4;i++){
                int n=Props32TownTriangles(draw22.MarketMesh(i,0));
                int f=Props32TownTriangles(draw22.MarketMesh(i,1));
                Props32TownCheck(n>f&&f>0&&n<=(i==3?150:5000)&&f<=600,$"market model {i} {n}/{f}");
            }
            yield return Visit22(new Vector2(-357,1630),5,9);
            // Look away until every pitch has had a chance to open off camera.
            yield return RoutineWatch22(new Vector2(-357,1630),new Vector2(-357,1610));
            int open=0;
            for(int i=0;i<300;i++){
                open=0;
                foreach(var stall in market22)if(stall.open)open++;
                if(open==market22.Length)break;
                yield return null;
            }
            yield return RoutineWatch22(new Vector2(-370,1650),new Vector2(-354,1650),3.5f);
            Props32TownCheck(Now22.Market&&stallDrawn22==5,$"Saturday row {stallDrawn22} open {open}");
            if(stallDrawn22==0){ReleaseCamera();yield break;}
            for(int i=0;i<75;i++)yield return null;
            foreach(var stall in market22)if(stall.open){
                var p=new Vector3(stall.map.x,stall.height,-stall.map.y);
                yield return Props32TownPhoto("stall",p+new Vector3(-2.24f,1.54f,0),p+Vector3.up*1.12f,65,9);
                break;
            }
            var row=data.World(new Vector2(-354,1650),1.25f);
            yield return Props32TownPhoto("row",row+new Vector3(-16,2.25f,0),row,58,9);
            ReleaseCamera();
        }

        IEnumerator Props32TownShops(){
            var at=new Vector2(-261.29f,1119.17f);
            Valley.RequestHour(12,true);
            Teleport(at,0);
            for(int i=0;i<360;i++){
                yield return null;
                if(i>80&&town.FrontFind22(FrontKind22.Shop,at,out _))break;
            }
            for(int i=0;i<13;i++){
                var part=i==0?FrontArt22.Part.Open:i==1?FrontArt22.Part.Closed:i==2?FrontArt22.Part.Hours:FrontArt22.Part.Digit+(i-3);
                var mesh=town.Props32Front(part,false);
                int n=Props32TownTriangles(mesh),f=Props32TownTriangles(town.Props32Front(part,true));
                Props32TownCheck(mesh&&mesh.name.StartsWith("Shop_")&&n>=f&&f>0,$"shop {part} {n}/{f}");
            }
            if(!town.FrontFind22(FrontKind22.Shop,at,out var site)){Props32TownCheck(false,"shop door");yield break;}
            foreach(int hour in new[]{12,18,2}){
                Valley.RequestHour(hour,true);
                HoldCamera(site.at+site.face*.8f,site.at,42);
                for(int i=0;i<110;i++)yield return null;
                bool exists=town.FrontFind22(FrontKind22.Shop,site.Map,out var live);
                Props32TownCheck(exists&&live.word!=null&&(live.flip>0)==live.Open(hour),"shop flip "+hour);
                yield return Props32TownPhoto(hour==12?"open":hour==18?"dusk":"closed",site.at+site.face*.8f,site.at,42,hour);
            }
            ReleaseCamera();
        }

        IEnumerator Props32TownWorkshop(){
            var bench=town.Props32Front(FrontArt22.Part.Bench,false);
            int n=Props32TownTriangles(bench),f=Props32TownTriangles(town.Props32Front(FrontArt22.Part.Bench,true));
            Props32TownCheck(bench&&bench.name=="Garage_LOD0"&&n<=4000&&n>f&&f>0&&f<=500,$"garage {n}/{f}");
            // The hens visit leaves it raining, which closes the workshop.
            Valley.RequestWeather(0,true);
            Valley.RequestHour(12,true);
            foreach(var at in new[]{new Vector2(-770,3092),new Vector2(-1283,2654),new Vector2(662,-1016),new Vector2(-550,1780)}){
                Teleport(at,0);
                for(int i=0;i<300;i++){
                    yield return null;
                    if(i>90&&town.FrontFind22(FrontKind22.Workshop,at,out _))break;
                }
                if(!town.FrontFind22(FrontKind22.Workshop,at,out var site))continue;
                var front=site.face;
                Teleport(site.Map+new Vector2(front.x,-front.z)*9,0);
                for(int i=0;i<120;i++)yield return null;
                Props32TownCheck(front32Worker!=null&&front32Worker.body&&front32Worker.body.activeInHierarchy&&
                    (front32Worker.floor-site.at).sqrMagnitude<2,"garage worker");
                foreach(int hour in new[]{12,17}){
                    yield return Props32TownPhoto(hour==12?"garage-day":"garage-dusk",
                        site.at+front*4+Vector3.up*1.52f,site.at+Vector3.up*.96f,41,hour);
                }
                ReleaseCamera();
                yield break;
            }
            Props32TownCheck(false,"open garage");
        }

        IEnumerator Props32TownHomes(){
            if(!Homes16Host.Props32Preview(-1,false)){Props32TownCheck(false,"real estate active");yield break;}
            for(int i=0;i<5;i++){
                var near=Homes16Host.Props32RealtyMesh(i,0);
                int n=Props32TownTriangles(near),f=Props32TownTriangles(Homes16Host.Props32RealtyMesh(i,1));
                Props32TownCheck(near&&near.name.StartsWith("Realty_")&&n>0&&f>0,$"real estate part {i} {n}/{f}");
            }
            try{
                foreach(int index in new[]{0,Homes16Places.Homes}){
                    var place=Homes16Places.All[index];
                    var at=Homes16Places.Homes16Beside(index);
                    var f=(place.park-place.door).normalized;
                    Teleport(at+f*9,0);
                    for(int i=0;i<240&&(i<90||town.Queued>0);i++)yield return null;
                    var dir=new Vector3(f.x,0,-f.y);
                    var center=data.World(at,.88f)+Vector3.Cross(dir,Vector3.up)*.3f;
                    foreach(bool sold in new[]{false,true}){
                        Homes16Host.Props32Preview(index,sold);
                        string key=(place.kind==Homes16Places.Home?"house":"business")+(sold?"-sold":"-sale");
                        yield return Props32TownPhoto(key,center+dir*2+Vector3.up*.49f,center,59,13);
                    }
                }
            }finally{Homes16Host.Props32Preview(-1,false);ReleaseCamera();}
        }

        static int props32BeforeRestart=-1;
        IEnumerator Props32TownFurniture(){
            foreach(var kind in new[]{Kind.Bench,Kind.LitterBin,Kind.Firewood,Kind.HoseReel,Kind.CornStalks}){
                var mesh=kerbside.field.Near((int)kind);
                var mat=kerbside.field.Look((int)kind);
                Props32Town.Furniture(kind,out var b);
                Props32TownCheck(mesh&&mesh.name.StartsWith(kind+"_LOD0")&&mat&&mat!=kerbside.field.material&&
                    (mesh.bounds.size-b.size).magnitude<.01f,kind+" registration");
                bool wood=kind==Kind.CornStalks||kind==Kind.Firewood||kind==Kind.HoseReel;
                var street=wood?new Vector2(-770,3092):new Vector2(-397,1530);
                Teleport(street,0);
                KerbsideProps.Placed found=default;
                Vector2Int key=default;
                float best=180*180;
                for(int i=0;i<480;i++){
                    yield return null;
                    foreach(var pair in kerbside.cells)if(pair.Value.done)foreach(var p in pair.Value.placed){
                        if(p.kind!=kind)continue;
                        float d=(p.position-street).sqrMagnitude;
                        if(d<best){best=d;found=p;key=pair.Key;}
                    }
                    if(best<180*180&&i>90)break;
                }
                Props32TownCheck(best<180*180,kind+" placement "+found.position);
                if(best>=180*180)continue;
                Teleport(found.position+found.forward*8,0);
                var at=data.World(found.position,found.lift+.49f);
                var dir=new Vector3(found.forward.x,0,-found.forward.y);
                string label=(props32BeforeRestart>=0?"restart-":"")+kind.ToString().ToLowerInvariant();
                yield return Props32TownPhoto(label,at+dir+Vector3.up*.57f,at,73,12);
                if(!wood)yield return Props32TownPhoto(label+"-pleasant-night",at+dir*2+Vector3.Cross(dir,Vector3.up)*3+Vector3.up,at,60,23);
                yield return Props32TownCompare(key,found,dir,label);
                ReleaseCamera();
            }
        }

        IEnumerator Props32TownCompare(Vector2Int key,KerbsideProps.Placed found,Vector3 dir,string label){
            LODGroup group=null;
            for(int frame=0;frame<180&&!group;frame++){
                yield return null;
                if(!kerbside.cells.TryGetValue(key,out var cell)||!cell.done)continue;
                var items=kerbside.field.Cell(key).items;
                var part=items.solid18;
                if(part==null)continue;
                for(int i=0;i<part.Made;i++){
                    var item=items[i];
                    if(item.type!=(int)found.kind||new Vector2(item.center.x,-item.center.z)!=found.position)continue;
                    group=part[i].GetComponent<LODGroup>();
                    break;
                }
            }
            var levels=group?group.GetLODs():null;
            Props32TownCheck(levels?.Length==2,label+" live levels");
            if(levels?.Length!=2)yield break;
            Valley.RequestHour(12,true);
            var near=levels[0].renderers;
            if(near.Length!=1||!near[0]){Props32TownCheck(false,label+" near renderer");yield break;}
            var bounds=near[0].bounds;
            HoldCamera(bounds.center+(dir+Vector3.up*.42f)*Mathf.Max(1,bounds.extents.magnitude*2),bounds.center,58);
            for(int level=0;level<2;level++){
                var renderers=levels[level].renderers;
                var r=renderers.Length==1?renderers[0]:null;
                string name=label+"-lod"+level;
                if(!r||!r.enabled||!r.gameObject.activeInHierarchy){Props32TownCheck(false,name+" renderer");continue;}
                var filter=r.GetComponent<MeshFilter>();
                var mesh=filter?filter.sharedMesh:null;
                Props32TownCheck(mesh&&mesh.name.EndsWith("_LOD"+level)&&Props32TownTriangles(mesh)>0&&
                    r.sharedMaterial==kerbside.field.Look((int)found.kind),name+" live mesh and material");
                Texture2D on=null,off=null,again=null;
                try{
                    group.ForceLOD(level);
                    // A second on frame rejects changes caused by moving scenery.
                    for(int pass=0;pass<3;pass++){
                        r.enabled=pass!=1;
                        for(int i=0;i<10;i++)yield return null;
                        yield return new WaitForEndOfFrame();
                        var image=CaptureView();
                        if(pass==0)on=image;else if(pass==1)off=image;else again=image;
                        if(image&&pass<2)File.WriteAllBytes(Path.Combine(TestFolder,"props32-town-"+name+(pass==0?"-on.png":"-off.png")),image.EncodeToPNG());
                    }
                    int changed=0;
                    if(on&&off&&again&&on.width==off.width&&on.height==off.height&&on.width==again.width&&on.height==again.height){
                        var a=on.GetPixels32();var b=off.GetPixels32();var c=again.GetPixels32();
                        for(int y=on.height/4;y<on.height*3/4;y++)for(int x=on.width/4;x<on.width*3/4;x++){
                            int i=y*on.width+x;
                            if(Gap(a[i],c[i])<18&&Gap(a[i],b[i])>60&&Gap(c[i],b[i])>60)changed++;
                        }
                    }
                    Props32TownCheck(on&&changed>on.width*on.height/1000,name+" changed pixels "+changed);
                }finally{
                    if(r)r.enabled=true;
                    if(group)group.ForceLOD(-1);
                    if(on)Destroy(on);
                    if(off)Destroy(off);
                    if(again)Destroy(again);
                }
            }
            static int Gap(Color32 a,Color32 b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b);
        }

        IEnumerator Props32TownProbe(){
            Directory.CreateDirectory(TestFolder);
            page=0;mute=true;
            Valley.RequestWeather(0,true);
            if(props32BeforeRestart>=0){
                props32TownFailures=props32BeforeRestart;
                var distant=Resources.Load<Texture2D>("DistantStreets");
                Props32TownCheck(distant&&distant.width==8192&&distant.height==8192&&town.HasDistant312(distant),"second scene draws the distant streets");
                yield return Props32TownFurniture();
                Debug.Log($"props32-town probe done, {props32TownFailures} failures");
                yield break;
            }
            var common=new Vector2(-385,1613);
            Teleport(common+Vector2.right*6,0);
            for(int i=0;i<360&&(!town.Resident30(WorldData.Cell(common))||town.Queued>0);i++)yield return null;
            Post30 lamp=null;
            var posts=town.Posts30At(WorldData.Cell(common));
            if(posts!=null)foreach(var p in posts)if(p.kind==Lamps30.Acorn&&(p.map-common).sqrMagnitude<.01f&&p.body){lamp=p;break;}
            Props32TownCheck(lamp!=null,"acorn in Common tile");
            if(lamp!=null){
                var body=lamp.body;
                int near=0,far=0;
                foreach(var mf in body.GetComponentsInChildren<MeshFilter>(true)){
                    if(mf.name.EndsWith("_LOD0"))near+=Props32TownTriangles(mf.sharedMesh);
                    else if(mf.name.EndsWith("_LOD1"))far+=Props32TownTriangles(mf.sharedMesh);
                }
                Props32TownCheck(near>0&&near<=1800&&far>0&&far<=250&&body.GetComponent<LODGroup>(),$"lamp {lamp.map} {near}/{far}");
                var eye=lamp.foot+new Vector3(2,2.2f,0);var target=lamp.foot+Vector3.up*2.8f;
                yield return Props32TownPhoto("acorn-day",eye,target,107,12);
                yield return Props32TownPhoto("acorn-night",eye,target,107,23);
                var f=WorldData.Direction(0);
                Teleport(lamp.map-f*(shellLength*.5f+shellShift+.28f),0);
                yield return null;
                // Teleport parks the car. Engage places the chassis and starts the sweep.
                speed=10;
                Engage();
                var step=new WaitForFixedUpdate();
                for(int i=0;i<90&&lamp.body;i++)yield return step;
                Props32TownCheck(!lamp.body&&solid8.broken.Contains(Key30(lamp.map,Solid8Source.Pole)),"car broke acorn");
                if(!lamp.body)yield return Props32TownPhoto("acorn-broken",lamp.foot+new Vector3(4,2,0),lamp.foot+Vector3.up*.65f,65,12);
            }
            ReleaseCamera();
            yield return Props32TownFurniture();
            yield return Props32TownAnimals();
            yield return Props32TownSeason();
            yield return Props32TownShops();
            yield return Props32TownWorkshop();
            yield return Props32TownHomes();
            yield return Props32TownMarket();
            // Reload the game scene so disposal runs before the imported meshes are registered again.
            props32BeforeRestart=props32TownFailures;
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex);
            throw new System.InvalidOperationException("Old town survived reload");
        }
    }
    public sealed partial class Neighborhood
    {
        internal bool HasDistant312(Texture2D distant)=>land&&land==distant;
    }
}
#endif
