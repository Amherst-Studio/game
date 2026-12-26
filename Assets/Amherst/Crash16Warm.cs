using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // One crash behind the opening card. The first draw of a material makes Metal compile its
    // pipeline on the spot, so sparks, dust, glass, scrapes, cracks, a dented car and a knocked
    // over sapling together froze the first hit for a second. Here they are all drawn once, small
    // and just in front of the lens, before the player has the wheel. -nocrashwarm leaves it out.
    public sealed partial class Homecoming
    {
        internal double crash16Warm;
        // The player compiles a method when it is first called: a hit calls a few hundred new ones in one step.
        IEnumerator Crash16Warm(){
            if(!Crash8On||Valley.Off("crashwarm")||chassis==null||lens==null)yield break;
            status="Preparing the drive";
            // With no window the whole scene is drawn here for the first time: not this step's cost.
            if(Application.isBatchMode){yield return null;lens.Render();}
            var clock=System.Diagnostics.Stopwatch.StartNew();
            var spare=new List<UnityEngine.Object>();
            var loose=new List<Transform>();
            var carAt=car.position;
            Mesh bent=null;Vector3 at=default;
            try{
                // The rigidbody takes its settings only while it is awake.
                bool asleep=!chassis.gameObject.activeSelf;
                if(asleep)chassis.gameObject.SetActive(true);
                if(!crash8Built)Crash8Build();
                if(crash8Cars[0]==null)Crash8CarsBuild();
                if(asleep)chassis.gameObject.SetActive(false);
                crash8Touring=!touring;      // the first step sets the live body up again
                at=lens.transform.position+lens.transform.forward*4;
                // Everything the player's car can show: folded panels, scrapes, a cracked screen, a dead lamp.
                if(!Valley.Off("dents"))
                    crash8Blows.Enqueue(new Crash8Blow{which=touring?1:0,centre=new Vector3(.6f,.55f,2.2f),inward=Vector3.back,dv=16});
                var shell=town.Crash8FleetShell(0);
                if(shell!=null){
                    spare.Add(bent=Instantiate(shell));
                    crash8Folds.Enqueue(new Crash8Fold{mesh=bent,slot=0,rest=shell.vertices,verts=shell.vertices,normals=shell.normals,triangles=shell.triangles,
                        centre=new Vector3(0,.8f,2),inward=Vector3.back,push=.15f,seed=1});
                }
                town.Crash16Loose((mesh,material)=>{
                    var go=new GameObject("Crash16 warm"){layer=Solid8DebrisLayer};
                    go.transform.position=at;go.transform.localScale=Vector3.one*.02f;
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var all=new Material[mesh.subMeshCount];
                    for(int i=0;i<all.Length;i++)all[i]=material;
                    go.AddComponent<MeshRenderer>().sharedMaterials=all;
                    spare.Add(go);loose.Add(go.transform);
                });
            }catch(Exception e){UnityEngine.Debug.LogWarning("AMHERST crashwarm disabled: "+e.Message);}
            while(clock.ElapsedMilliseconds<4000&&(crash8Task!=null||crash8Blows.Count>0||crash8Folds.Count>0)){
                Crash8DamageTick();
                if(crash8Task!=null&&!crash8Task.IsCompleted)yield return null;
            }
            double ready=clock.Elapsed.TotalMilliseconds;
            // Something that moves is also drawn into the motion picture, so everything shifts a little each frame.
            var quad=new Mesh{name="Warm lamp",vertices=new[]{new Vector3(-1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0),new Vector3(1,-1,0)},triangles=new[]{0,1,2,0,2,3}};
            spare.Add(quad);
            for(int frame=0;frame<4;frame++){
                var step=Vector3.up*(.01f*frame);
                car.position=carAt+step*.5f;
                foreach(var t in loose)t.position=at+step;
                for(int kind=0;kind<Crash8Kinds&&frame==0;kind++)
                    for(int i=0;i<3;i++)Crash8Emit(kind,at+Crash8Scatter()*.3f,Vector3.up,.1f,5);
                Crash8Particles(.01f);
                Crash8Blinking();
                var one=new[]{Matrix4x4.TRS(at,lens.transform.rotation,Vector3.one*.1f)};
                Graphics.RenderMeshInstanced(new RenderParams(crash8Blinker){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                    worldBounds=new Bounds(at,Vector3.one*800)},quad,0,one,1);
                if(bent!=null)town.Crash16Fleet(bent,Matrix4x4.TRS(at+step,Quaternion.identity,Vector3.one*.02f),Matrix4x4.TRS(at,Quaternion.identity,Vector3.one*.02f));
                yield return null;
                if(Application.isBatchMode)lens.Render();      // no window: nothing is drawn by itself
            }
            // All of it put back.
            car.position=carAt;
            foreach(var thing in spare)Destroy(thing);
            Array.Clear(crash8Bits,0,crash8Bits.Length);Array.Clear(crash8Next,0,crash8Next.Length);
            crash8Seed=0;crash8Alive=0;crash8DentWorst=0;car10PaintWorst=car10LoadWorst=0;
            Crash8Mend();
            crash16Warm=clock.Elapsed.TotalMilliseconds;
            UnityEngine.Debug.Log($"AMHERST crash warm: {loose.Count} loose parts, {crash16Warm:F0} ms behind the card, {ready:F0} of them reading and folding");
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
            if(!plants13)return;
            var seen=new HashSet<Material>();
            for(int k=0;k<Trees13;k++){
                if(seen.Add(flora[k].bark))Add(flora[k].wood[0],flora[k].bark);
                if(seen.Add(flora[k].leaf))Add(flora[k].leaves[0],flora[k].leaf);
            }
        }
        internal void Crash16Fleet(Mesh shell,Matrix4x4 now,Matrix4x4 was)=>fleet.Dented(shell,fleet.Paints[0],now,was);
    }
}
