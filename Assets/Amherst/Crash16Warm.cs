using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Prime the particle materials behind the opening card without damaging a live car.
    public sealed partial class Homecoming
    {
        internal double crash16Warm;
        // The player compiles a method when it is first called: a hit calls a few hundred new ones in one step.
        IEnumerator Crash16Warm(){
            if(Valley.Headless||chassis==null||lens==null)yield break;
            status="Preparing the drive";
            // With no window the whole scene is drawn here for the first time: not this step's cost.
            if(Application.isBatchMode){yield return null;lens.Render();}
            var clock=System.Diagnostics.Stopwatch.StartNew();
            var spare=new List<UnityEngine.Object>();
            var loose=new List<Transform>();
            var carAt=car.position;
            Vector3 at=default;
            try{
                // The rigidbody takes its settings only while it is awake.
                bool asleep=!chassis.gameObject.activeSelf;
                if(asleep)chassis.gameObject.SetActive(true);
                if(!crash8Built)Crash8Build();
                if(crash8Cars[0]==null)Crash8CarsBuild();
                if(asleep)chassis.gameObject.SetActive(false);
                crash8Touring=!touring;      // the first step sets the live body up again
                at=lens.transform.position+lens.transform.forward*4;
                town.Crash16Loose((mesh,material)=>{
                    var go=new GameObject("Crash16 warm"){layer=Solid8DebrisLayer};
                    go.transform.position=at;go.transform.localScale=Vector3.one*.02f;
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var all=new Material[mesh.subMeshCount];
                    for(int i=0;i<all.Length;i++)all[i]=material;
                    go.AddComponent<MeshRenderer>().Unbounced().sharedMaterials=all;
                    spare.Add(go);loose.Add(go.transform);
                });
            }catch(Exception e){UnityEngine.Debug.LogWarning("AMHERST crashwarm disabled: "+e.Message);}
            double ready=clock.Elapsed.TotalMilliseconds;
            // Something that moves is also drawn into the motion picture, so everything shifts a little each frame.
            for(int frame=0;frame<4;frame++){
                Deform129Prime(frame);
                var step=Vector3.up*(.01f*frame);
                car.position=carAt+step*.5f;
                foreach(var t in loose)t.position=at+step;
                if(OnSpray18){
                    for(int kind=0;kind<Crash8Kinds&&frame==0;kind++)
                        for(int i=0;i<3;i++)Crash8Emit(kind,at+Crash8Scatter()*.3f,Vector3.up,.1f,5);
                    CrashFrameSpray18(.01f);
                }
                crash8Blinker??=new EffectCards(Valley.NewMaterial("CarLampGlow"),EffectCards.Shape.Lamp);
                crash8Blinker.Begin(lens);
                crash8Blinker.Quad(at,lens.transform.right*.03f,lens.transform.up*.03f,Color.white);
                crash8Blinker.Draw(lens);
                if(frame==0&&!coop16ServerOn)town.WarmFlight44(lens,player,gfx15.preset!=0);
                if(frame==1&&!coop16ServerOn)town.Switch30FloorDrop();
                yield return null;
                if(Application.isBatchMode)lens.Render();      // no window: nothing is drawn by itself
            }
            // All of it put back.
            car.position=carAt;
            foreach(var thing in spare)Destroy(thing);
            crash8Seed=0;crash8DentWorst=0;car10PaintWorst=car10LoadWorst=0;
            crash16Warm=clock.Elapsed.TotalMilliseconds;
            UnityEngine.Debug.Log($"AMHERST crash warm: {loose.Count} loose parts, {crash16Warm:F0} ms behind the card, {ready:F0} of them preparing effects");
        }
    }
    public sealed partial class Neighborhood
    {
        // One mesh for every paint a knocked over thing can wear (Solid8Hide).
        internal void Crash16Loose(Action<Mesh,Material> add){
            void Add(Mesh mesh,Material paint){if(mesh&&paint)add(mesh,paint);}
            Add(models[highResWood],bark);Add(models[highResLeaves],foliage);
            Add(solids[1],metal);Add(solids[0],metal);Add(solids[0],black);
            if(postKit<models.Count)Add(models[postKit],walls);
            if(host!=null&&host.kerbside!=null)Add(host.kerbside.field.Near((int)KerbsideKit.Kind.Mailbox),host.kerbside.field.material);
            lake27Moored?.Warm36(add);
            if(!plants13)return;
            var seen=new HashSet<Material>();
            foreach(var k in kinds18){
                if(seen.Add(k.trunk))Add(k.wood,k.trunk);
                if(seen.Add(k.leaf))Add(k.leaves,k.leaf);
            }
        }
    }
}
