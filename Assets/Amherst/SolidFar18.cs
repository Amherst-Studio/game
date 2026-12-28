using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Issue 118, second part: solid things above and beyond the street are ordinary MeshRenderers, so that Unity's GPU
// Resident Drawer batches and culls them. Nothing here is drawn by hand; this file only makes the objects a few per
// frame, hides them and hands them back.
//
// What the GPU Resident Drawer takes (URP 17.7.0: GRDExclusionReason in GPUResidentDrawerDebug.cs, ProcessRenderer in
// InstanceCullingBatcherBurst.cs, and the manual page "GPU Resident Drawer"):
//   materials  a shader with DOTS_INSTANCING_ON (URP Lit and Shader Graph have it), no empty slot, 128 at most
//   renderer   no MaterialPropertyBlock, no sorting order, no light probe volume or anchor, no OnWillRenderObject
//   meshes     any, also those made while playing. Every sub-mesh becomes a draw of its own, even an empty one:
//              that is why the 23 slot meshes get a second copy with only the slots they use (Compact18)
// The old drawing used no light or reflection probes and camera motion only (the defaults of RenderParams): kept.
namespace Amherst
{
    // Many of one mesh. The poses are shared with whoever owns them, never copied.
    struct FarLot18 { public Mesh mesh; public Material[] coat; public Matrix4x4[] poses; }
    struct FarPiece18 { public MeshRenderer view; public MeshFilter form; }

    // Makes the objects and keeps the spare ones. "effort" is what may still be done in this frame.
    sealed class FarStore18
    {
        const int Fresh=3,Spare=4096;      // a new object costs about three times a used one
        readonly Stack<FarPiece18> idle=new Stack<FarPiece18>();
        readonly GameObject root;
        readonly int perFrame;
        internal int effort;
        internal FarStore18(Transform parent,string title,int perFrame){
            this.perFrame=perFrame;
            root=new GameObject(title);root.transform.SetParent(parent,false);
        }
        internal Transform Root=>root.transform;
        internal void Show(bool on){if(root.activeSelf!=on)root.SetActive(on);}
        // All at once only where a loading picture or a cut hides it: at the start, after a jump.
        internal void Begin(bool all){effort=all?int.MaxValue:perFrame;}
        // Bounced light: far, small and thin parts receive it and give none back (BOUNCE.md).
        internal static void Settle(MeshRenderer view,bool receive){
            view.Unbounced();
            view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=receive;
            view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
            view.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
        }
        internal FarPiece18 Take(in FarLot18 lot,in Matrix4x4 pose,ShadowCastingMode cast,bool receive,bool shown){
            FarPiece18 p;
            if(idle.Count>0){p=idle.Pop();effort--;}
            else{
                var go=new GameObject("Far part");
                go.transform.SetParent(root.transform,false);
                p.form=go.AddComponent<MeshFilter>();p.view=go.AddComponent<MeshRenderer>();
                p.view.enabled=false;Settle(p.view,receive);
                effort-=Fresh;
            }
            var t=p.view.transform;
            t.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);t.localScale=pose.lossyScale;
            p.form.sharedMesh=lot.mesh;p.view.sharedMaterials=lot.coat;
            p.view.receiveShadows=receive;p.view.shadowCastingMode=cast;p.view.enabled=shown;
            return p;
        }
        internal void Give(in FarPiece18 p){
            effort--;
            if(idle.Count>=Spare){Object.Destroy(p.view.gameObject);return;}
            p.view.enabled=false;idle.Push(p);
        }
    }

    // Parts that come and go together.
    sealed class FarSet18
    {
        readonly FarLot18[] lots;
        readonly bool receive;
        FarPiece18[] made;
        bool[] hidden;                     // single ones that are out while the set is shown
        int count,lot,at,shaded,hiding;    // made so far, the next one to make, shadow flags set so far
        bool shown=true;
        ShadowCastingMode cast=ShadowCastingMode.Off;
        internal readonly int total;
#if AMHERST_TESTS
        internal MeshRenderer View44(int index)=>index<count?made[index].view:null;
#endif
        internal int Shown=>shown?total-hiding:0;
        internal FarSet18(List<FarLot18> parts,bool receive){
            lots=parts.ToArray();this.receive=receive;
            foreach(var part in lots)total+=part.poses.Length;
        }
        // At once: a silhouette leaves in the frame in which the real block arrives.
        internal void Show(bool on){
            if(shown==on)return;
            shown=on;
            for(int k=0;k<count;k++)made[k].view.enabled=on&&(hidden==null||!hidden[k]);
        }
        internal void Hide(int k,bool off){
            if(hidden==null){if(!off)return;hidden=new bool[total];}
            if(hidden[k]==off)return;
            hidden[k]=off;hiding+=off?1:-1;
            if(k<count)made[k].view.enabled=shown&&!off;
        }
        internal void Cast(ShadowCastingMode mode){if(cast==mode)return;cast=mode;shaded=0;}
        // One bit nearer to standing (want) or gone. True when nothing is left to do.
        internal bool Step(FarStore18 store,bool want){
            if(want){
                if(count==total&&shaded==count)return true;
                made??=new FarPiece18[total];
                for(;shaded<count&&store.effort>0;shaded++,store.effort--)made[shaded].view.shadowCastingMode=cast;
                while(count<total&&store.effort>0){
                    ref var part=ref lots[lot];
                    made[count]=store.Take(part,part.poses[at],cast,receive,shown&&(hidden==null||!hidden[count]));
                    if(shaded==count)shaded++;
                    count++;
                    if(++at==part.poses.Length){lot++;at=0;}
                }
                return count==total&&shaded==count;
            }
            while(count>0&&store.effort>0){
                if(at==0)at=lots[--lot].poses.Length;
                at--;count--;
                store.Give(made[count]);made[count]=default;
            }
            if(shaded>count)shaded=count;
            return count==0;
        }
    }

    // Paving that has one mesh for each place of the far terrain's grid (PublishRidgeLot).
    sealed class FarGround18
    {
        readonly MeshRenderer view;
        readonly MeshFilter form;
        readonly Mesh[] grids;
        readonly Material[][] coats;
        int grid=-1;
        bool shown;
        internal FarGround18(Transform root,string title,Mesh[] grids,Material[][] coats){
            this.grids=grids;this.coats=coats;
            var go=new GameObject(title);go.transform.SetParent(root,false);
            form=go.AddComponent<MeshFilter>();view=go.AddComponent<MeshRenderer>();
            view.enabled=false;FarStore18.Settle(view,false);
        }
        internal void Show(bool on,int now){
            if(on&&grid!=now){grid=now;form.sharedMesh=grids[now];view.sharedMaterials=coats[now];}
            if(shown!=on){shown=on;view.enabled=on;}
        }
    }

    public sealed partial class Neighborhood
    {
        static readonly Matrix4x4[] AsMade18={Matrix4x4.identity};
        readonly List<Mesh> compact18=new List<Mesh>();
        // The same vertices and triangles with only the slots that are drawn.
        Mesh Compact18(SurfaceBuffers from,int[] slots){
            var mesh=UploadSurface(from,-3,slots);
            compact18.Add(mesh);return mesh;
        }
        Material[] Coat18(int[] slots)=>System.Array.ConvertAll(slots,slot=>fronts[slot]);

        // ---- Roofs, houses and paving out to FarCells (Skyline, Rooflines, EastDistant, PorchDistance)
        sealed class FarCell18
        {
            internal Vector2Int key;
            internal FarSet18 sky,loop,homes;  // loop: silhouettes that give way to the modelled homes of Cherry Lane
            internal ResidentialCell town;
            internal bool near,mixed,loopWas;
        }
        FarStore18 farStore18;
        Dictionary<Vector2Int,FarCell18> farCells18;
        readonly List<FarCell18> farNear18=new List<FarCell18>();
        FarGround18 ridgeFar18,eastFar18,porchFar18,propFar18;
        Vector2Int farHere18;
        bool farOn18;

        // While the town loads: what stands in which cell. The objects themselves come later (Far18).
        void PlanFar18(){
            if(Valley.Headless)return;
            farStore18=new FarStore18(transform,"Far town",24);
            farCells18=new Dictionary<Vector2Int,FarCell18>();
            FarCell18 At(Vector2Int k){
                if(!farCells18.TryGetValue(k,out var c))farCells18[k]=c=new FarCell18{key=k};
                return c;
            }
            var sky=new Dictionary<Vector2Int,List<FarLot18>>();
            List<FarLot18> Parts(Vector2Int k){
                if(!sky.TryGetValue(k,out var list))sky[k]=list=new List<FarLot18>();
                return list;
            }
            var wall=new[]{walls};int parts=0;
            foreach(var pair in skyline)for(int t=0;t<SkyTypes;t++){
                var poses=pair.Value[t];var k=pair.Key;
                if(poses==null||poses.Count==0)continue;
                if(t==1&&k.x>=3&&k.x<=5&&k.y>=-9&&k.y<=-7){
                    var homes=poses.FindAll(p=>loopHomes.Contains(Address(p.m03,-p.m23)));
                    if(homes.Count>0){
                        At(k).loop=new FarSet18(new List<FarLot18>{new FarLot18{mesh=silhouette[t],coat=wall,poses=homes.ToArray()}},false);
                        parts+=homes.Count;
                        poses=poses.FindAll(p=>!loopHomes.Contains(Address(p.m03,-p.m23)));
                        if(poses.Count==0)continue;
                    }
                }
                Parts(k).Add(new FarLot18{mesh=silhouette[t],coat=wall,poses=poses.ToArray()});
            }
            for(int i=0;i<ridgeBlocks.Count;i++){
                if((uint)(i-firstRidgeLot)<9u)continue;
                var (mesh,slots)=ridgeCompact18[i];
                Parts(ridgeBlocks[i].Key).Add(new FarLot18{mesh=mesh,coat=Coat18(slots),poses=AsMade18});
            }
            foreach(var pair in sky){var set=At(pair.Key).sky=new FarSet18(pair.Value,false);parts+=set.total;}
            var paint=new[]{skin};
            foreach(var pair in streetHomes){
                // One lot for each house, in the order of the sites: Hide(n) is house n.
                var list=new List<FarLot18>(pair.Value.sites.Count);
                foreach(var site in pair.Value.sites)
                    list.Add(new FarLot18{mesh=houseShell[site.slot],coat=paint,poses=new[]{site.matrix}});
                var c=At(pair.Key);c.town=pair.Value;c.homes=new FarSet18(list,true);parts+=list.Count;
            }
            var lots=new Mesh[9];var coats=new Material[9][];var paving=new Material[9][];
            for(int i=0;i<9;i++){
                var (mesh,slots)=ridgeCompact18[firstRidgeLot+i];
                lots[i]=mesh;coats[i]=Coat18(slots);paving[i]=Coat18(FarPaving18);
            }
            ridgeFar18=new FarGround18(farStore18.Root,"Cherry Lane 989 + 2047",lots,coats);
            eastFar18=new FarGround18(farStore18.Root,"Cherry Lane 1078 + 2427",eastCompact18,paving);
            porchFar18=new FarGround18(farStore18.Root,"Cherry Lane drive 1077 and walk 2428",porchCompact18,paving);
            propFar18=new FarGround18(farStore18.Root,"Cherry Lane drive support",new[]{porchSupport},new[]{wall});
            Debug.Log($"AMHERST far solids ready: {parts} parts in {farCells18.Count} cells, {compact18.Count} compact meshes");
        }
        // Once a frame, after StandHomes. Restore the root after testHideDistance.
        void Far18(){
            farStore18.Show(true);
            bool all=!farOn18||Distance(previous,farHere18)>1;
            bool flight44=host!=null&&host.Flying44;
            // A switch moves the stream in one step while the camera is still rolling.
            farStore18.Begin(all&&!flight44);
            if(!farOn18||previous!=farHere18){
                farOn18=true;farHere18=previous;
                for(int j=-FarCells;j<=FarCells;j++)for(int i=-FarCells;i<=FarCells;i++)
                    if(farCells18.TryGetValue(previous+new Vector2Int(i,j),out var c)&&!c.near){c.near=true;farNear18.Add(c);}
            }
            // The numbers for the CSV of PlayCheck count what stands in range, not what is in view; faces stay 0.
            closeCount=distantCount=skinFaces=oldFaces=sameBlock=farOnly=activeSwaps=0;
            bool loop=cherry.activeSelf;
            // Newly requested landing cells are at the back of this list.
            // Give the visible departure shells first use of the same budget.
            if(host!=null&&(host.Rising49||host.Switch30Strip))foreach(var cell in farNear18){
                if(cell.homes!=null&&InTakeoff49(cell.key))cell.homes.Step(farStore18,true);
            }
            for(int n=farNear18.Count-1;n>=0;n--){
                var c=farNear18[n];
                bool want=Distance(previous,c.key)<=FarCells,live=active.ContainsKey(c.key),done=true;
                if(flight44&&(Gap2(c.key,host.Eye44)<=host.ReachSquared44||InTakeoff49(c.key)))want=true;
                if(c.sky!=null){c.sky.Show(!live);done&=c.sky.Step(farStore18,want);}
                if(c.loop!=null){c.loop.Show(!live&&!loop);done&=c.loop.Step(farStore18,want);}
                if(c.homes!=null){Shells18(c,live,loop);done&=c.homes.Step(farStore18,want);}
                if(want||!done)continue;
                c.near=false;
                farNear18[n]=farNear18[farNear18.Count-1];farNear18.RemoveAt(farNear18.Count-1);
            }
            var lot=ridgeBlocks[firstRidgeLot].Key;
            ridgeFar18.Show(Distance(previous,lot)<=FarCells&&!active.ContainsKey(lot),visibleRidgeLot);
            eastFar18.Show(eastShell.activeSelf&&!eastNear.activeSelf,eastGrid);
            bool porch=porchHome.activeSelf&&!porchNear.activeSelf;
            porchFar18.Show(porch,eastGrid);propFar18.Show(porch,0);
        }
        // Keep the shell visible until StandingHomes activates the full house.
        void Shells18(FarCell18 c,bool live,bool loop){
            var stand=c.town.near;int close=0;
            if(stand!=null||c.mixed||c.loopWas!=loop){
                var sites=c.town.sites;
                for(int n=0;n<sites.Count;n++){
                    bool full=stand!=null&&stand[n]&&stand[n].activeSelf;
                    if(full)close++;
                    c.homes.Hide(n,full||loop&&sites[n].custom);
                }
                c.mixed=stand!=null;c.loopWas=loop;
            }
            int shells=c.homes.Shown;
            closeCount+=close;distantCount+=shells;
            if(live){sameBlock+=close+shells;activeSwaps+=shells;}else farOnly+=close+shells;
        }
        void ReleaseFar18(){foreach(var mesh in compact18)Destroy(mesh);}

        // ---- Graves (North) and shore stones (BankStones): thousands of small ones
        sealed class StoneBed18{internal GameObject block;internal Vector2 origin;internal FarSet18 set;}
        readonly List<StoneBed18> stoneBeds18=new List<StoneBed18>();
        FarStore18 stoneStore18;
        FarSet18[] graves18;
        Vector3 stoneEye18;
        bool stoneOn18;

        // When a block loads. The stones are made once the player is within their range, and go back to the store after
        // the block has gone: destroying some thousand objects in one frame would be a freeze.
        void BedStones18(Block block,Vector2 origin){
            if(Valley.Headless||block.shingle==null)return;
            var list=new List<FarLot18>(block.shingle.Count);var coat=new[]{mineral};
            foreach(var group in block.shingle)list.Add(new FarLot18{mesh=stones[group.shape],coat=coat,poses=group.poses});
            stoneBeds18.Add(new StoneBed18{block=block.root,origin=origin,set=new FarSet18(list,true)});
        }
        // Once a frame, from DrawNorth, which is always called. Ranges and shadow distances are those of the old way.
        void Stones18(Vector3 eye,bool around){
            if(testHideDistance)farStore18?.Show(false);       // DrawSkyline is not called then
            stoneStore18??=new FarStore18(transform,"Graves and shore stones",36);
            stoneStore18.Begin(!stoneOn18||(eye-stoneEye18).sqrMagnitude>144*144);
            stoneOn18=true;stoneEye18=eye;
            if(graves18==null){
                graves18=new FarSet18[northDraw.Count];var coat=new[]{northStone};
                for(int i=0;i<graves18.Length;i++)
                    graves18[i]=new FarSet18(new List<FarLot18>{new FarLot18{mesh=northDraw[i].mesh,coat=coat,poses=northDraw[i].transforms}},true);
            }
            for(int i=0;i<graves18.Length;i++){
                float d=northDraw[i].box.SqrDistance(eye);
                if(around&&d<=505*505)graves18[i].Cast(d>144*144?ShadowCastingMode.Off:ShadowCastingMode.On);
                graves18[i].Step(stoneStore18,around&&d<=505*505);
            }
            for(int n=stoneBeds18.Count-1;n>=0;n--){
                var bed=stoneBeds18[n];bool gone=!bed.block;
                float dx=Mathf.Max(0,Mathf.Abs(bed.origin.x+72-eye.x)-72),dz=Mathf.Max(0,Mathf.Abs(bed.origin.y+72+eye.z)-72),d=dx*dx+dz*dz;
                bool want=!gone&&d<=308*308;
                if(want)bed.set.Cast(d<88*88?ShadowCastingMode.On:ShadowCastingMode.Off);
                if(!bed.set.Step(stoneStore18,want)||!gone)continue;
                stoneBeds18[n]=stoneBeds18[stoneBeds18.Count-1];stoneBeds18.RemoveAt(stoneBeds18.Count-1);
            }
        }
    }
}
