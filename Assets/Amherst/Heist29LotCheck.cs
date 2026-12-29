#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using A13=Amherst.Activities;
using P=Amherst.Heist29Page;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void Heist29LotCheckBegin(){
            if(testing&&Valley.Has("-heist29Lot"))StartCoroutine(Heist29LotCheck());
        }
        void Heist29SurfaceCheck(){
            var key=WorldData.Cell(P.Centre);
            var origin=WorldData.Origin(key);
            var page=P.Blank(key,null);
            var lane=new WorldData.Road{points=new[]{P.At(-40,29),P.At(40,29)},type=0};
            P.Stamp(key,page,new[]{lane},new[]{0},origin);
            var rng=new System.Random(29);
            int inside=0,outside=0;
            for(int i=0;i<200;i++){
                float a=(float)rng.NextDouble()*40-20,b=(float)rng.NextDouble()*30-15;
                var p=P.At(a,b);
                if(!P.Clear(p)&&Groundwork.Paved(page,p-origin,0))inside++;
                var q=P.At(i%2==0?-23:23,b);
                if(P.Clear(q)&&!Groundwork.Paved(page,q-origin,0))outside++;
            }
            Missions13Check(inside==200&&outside==200,"gravel and grass exclusion",$"{inside}, {outside}");
            Missions13Check(Groundwork.Paved(page,P.At(-15,25)-origin,0)&&!Groundwork.Owns(page,P.At(-15,27)-origin,out _),"drive stops at road");
            // This site fits in one cell. The two shared samples on all four borders must stay blank.
            bool seam=true;
            for(int i=0;i<Aprons.Side;i++)for(int j=0;j<2;j++){
                int last=Aprons.Side-1-j;
                seam&=page[4*(i*Aprons.Side+j)+3]==0&&page[4*(i*Aprons.Side+last)+3]==0
                    &&page[4*(j*Aprons.Side+i)+3]==0&&page[4*(last*Aprons.Side+i)+3]==0;
            }
            Missions13Check(seam,"shared tile margins");
            var shapes=new Solid8World.CellShapes();
            town.Heist29Poles(new Solid8World(),key,shapes);
            int solids=0;
            foreach(var p in P.Props)foreach(var s in shapes.shapes)
                if(s.c==p&&s.Distance(p,out _)<0&&s.walk>0&&s.y0<data.Height(p)&&s.y1>data.Height(p)+.2f&&s.strength==0)solids++;
            Missions13Check(solids==4,"four solid walker and car shapes",solids.ToString());
        }
        void Heist29ActorCheck(){
            var e=missions13;int job=heist29Job;
            // Exercise the spare with a temporary slot even on a P0-only book.
            int slot=job<0?0:job,old=e.Times[slot];bool open=e.Open[slot];
            heist29Job=slot;
            e.Times[slot]=1;e.Open[slot]=false;Heist29Vicinity(0,false);
            bool absent=!heist29Spare.activeSelf;
            e.Open[slot]=true;Heist29Vicinity(0,false);
            Missions13Check(absent&&heist29Spare.activeSelf&&!heist29Spare.transform.GetChild(0).gameObject.activeSelf,"cooldown and Mark II");
            heist29Job=job;e.Times[slot]=old;e.Open[slot]=open;
            if(job<0){Missions13Note("change_job missing, arm and truck checks pending");return;}
            var act=missions13Book.Activities[job];
            e.Times[job]=0;
            foreach(int before in act.After)e.Times[before]=1;
            if(!Missions13Begin(job)){Missions13Check(false,"begin change_job");return;}
            int arm=System.Array.FindIndex(act.Actors,a=>a.Model=="arm");
            int truck=System.Array.FindIndex(act.Actors,a=>a.Id=="truck");
            int rider=System.Array.FindIndex(act.Actors,a=>a.Id=="candido");
            if(arm<0||truck<0||rider<0){Missions13Check(false,"job actors");return;}
            var gate=missions13Actors[arm];
            int opens=0,load=-1;
            for(int i=0;i<act.Steps.Length;i++){
                if(act.Steps[i].Cargo>0)load=i;
                if(act.Steps[i].Open!=arm)continue;
                e.TestEnter(i);Missions13Drain();
                Heist29Barrier(gate,1);
                if(Heist29Passes(gate)&&heist29Lift==1)opens++;
            }
            Missions13Check(opens>=3,"entry, bay and paid exit open",opens.ToString());
            if(load<0){Missions13Check(false,"load step");return;}
            e.TestEnter(load);Missions13Drain();
            Heist29Barrier(gate,1);
            bool closed=!Heist29Passes(gate)&&heist29Lift==0;
            gate.down=true;Heist29Barrier(gate,.2f);
            bool falling=heist29Fall>.4f&&heist29Fall<.6f;
            Heist29Barrier(gate,.21f);Heist29Barrier(gate,.05f);
            Missions13Check(closed&&falling&&heist29Broken&&heist29Fall==1,"shut arm falls once");
            Missions13TakeWheel(truck);
            var passenger=missions13Actors[rider];
            passenger.aboard=true;passenger.order=A13.Order.Bed;
            Heist29Bed(e.Cargo>=0,false,.016f);
            float error=heist29Load?Vector3.Distance(heist29Load.transform.position,car.position+car.rotation*new Vector3(0,1.26f,-.95f)):999;
            Missions13Check(error<.3f,"meter on borrowed pickup",error.ToString("F3"));
            e.Quit();Missions13Drain();Missions13GiveBack();
        }
        IEnumerator Heist29LotCheck(){
            while(!ready)yield return null;
            int failures=missions13ProbeFails;
            if(!heist29Lines){Debug.LogError("PROBE FAIL lot assets");Application.Quit(3);yield break;}
            Heist29SurfaceCheck();
            double worst=0;
            for(int trip=0;trip<10;trip++){
                Teleport(P.At(-500,0),0);yield return null;yield return null;
                Missions13Check(!heist29Lot&&!heist29Spare&&!heist29Gate,"lot cleared beyond 350 m");
                Teleport(P.At(-240,0),0);
                var watch=System.Diagnostics.Stopwatch.StartNew();
                Heist29Vicinity(240*240,false);
                watch.Stop();worst=System.Math.Max(worst,watch.Elapsed.TotalMilliseconds);
                Missions13Check(heist29Lot&&heist29Gate&&heist29Spare,"lot ready before 200 m");
                Teleport(P.Gate,0);yield return null;
            }
            Missions13Check(worst<=2,"ten lot builds within 2 ms",worst.ToString("F3"));
            int walkers=0,cars=0;
            for(int frame=0;frame<300;frame++){
                yield return null;
                if(solid8==null)continue;
                walkers=cars=0;
                foreach(var p in P.Props){
                    var from=p+P.V*.8f;
                    int count=Solid8Around(from,2);
                    for(int i=0;i<count;i++){
                        var shape=solid8Close[i];
                        if(shape.c!=p||shape.source!=Solid8Source.Prop)continue;
                        if(Solid8Barred(count,from,p))walkers++;
                        if(shape.slot>=0){
                            var slot=solid8Pool[Solid8Kind(shape)][shape.slot];
                            if(slot.shape==shape&&slot.capsule&&slot.capsule.enabled&&slot.t.gameObject.activeInHierarchy)cars++;
                        }
                        break;
                    }
                }
                if(walkers==4&&cars==4)break;
            }
            Missions13Check(walkers==4&&cars==4,"walker blocked and vehicle colliders active",$"{walkers}, {cars}");
            var meshes=heist29Lot.GetComponentsInChildren<MeshFilter>(true);
            long triangles=0;
            foreach(var part in meshes)triangles+=part.sharedMesh.GetIndexCount(0)/3;
            Missions13Check(meshes.Length<=40&&triangles<=40000,"renderer and triangle budgets",$"{meshes.Length}, {triangles}");
            try{Heist29ActorCheck();}
            catch(System.Exception ex){Missions13Check(false,"lot actors",ex.ToString());}
            int failed=missions13ProbeFails-failures;
            Debug.Log($"PROBE Heist29Lot failed {failed}, worst build {worst:F3} ms, {triangles} triangles");
            Application.Quit(failed==0&&heist29Job>=0?0:3);
        }
    }
}
#endif
