#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        partial void Props32VisitDesk();
        IEnumerator Props32PeopleProbe(){
            Directory.CreateDirectory(TestFolder);
            int failures=0;
            void Check(bool ok,string name){
                if(!ok)failures++;
                Debug.Log("PROBE "+(ok?"PASS":"FAIL")+" props32 people "+name);
            }
            IEnumerator Picture(string name,Vector3 target,Vector3 delta){
                lens.transform.SetPositionAndRotation(target+delta,Quaternion.LookRotation(-delta));
                yield return new WaitForEndOfFrame();
                var picture=CaptureView();
                Check(picture!=null,name+" capture");
                if(picture){
                    File.WriteAllBytes(Path.Combine(TestFolder,"props32-people-"+name+".png"),picture.EncodeToPNG());
                    Destroy(picture);
                }
            }
            Valley.RequestHour(12,true);
            yield return Props32FinishCast();
            Missions13StepOut();
            var center=StandingPoint(player);
            var cast=new List<Missions13Body>();
            IEnumerator Fit(string look,string who,string wear=null){
                string name=wear??who;
                var body=Missions13Person(look,who,wear);
                var outfit=body.outfit;
                var gear=outfit?.gear;
                var root=body.root.transform;
                root.position=center+Vector3.right*50;
                for(int frame=0;frame<1200&&props32Dress.Pending&&(outfit?.pair!=null&&!outfit.pair.far||gear?.fit!=null&&!gear.fit.ready);frame++){
                    props32Dress.Step();
                    yield return null;
                }
                bool loaded=body.rig!=null;
                int low=0,high=0;
                if(Props32Dress.Fabric(wear=="wig"?"judge_sash":wear??look)>=0){
                    loaded&=outfit?.skin!=null;
                    if(outfit?.skin!=null){
                        outfit.Show(25*25);
                        var far=outfit.skin.sharedMesh;
                        low=far?(int)far.GetIndexCount(0)/3:0;
                        outfit.Show(60*60);
                        Check(outfit.skin.enabled==outfit.pair.coat,name+" 60m");
                        outfit.Show(1.5f*1.5f);
                        var near=outfit.skin.sharedMesh;
                        high=near?(int)near.GetIndexCount(0)/3:0;
                        loaded&=outfit.skin.enabled&&outfit.skin.sharedMaterial&&near&&near.name.StartsWith("Props32 ")&&
                            low>0&&low<high&&near.bindposes.Length==body.rig.person.skin.bones.Length;
                    }
                }
                if(Props32Dress.Hat(wear??look)!=null||Props32Dress.Carry(wear??look)!=null){
                    loaded&=gear!=null;
                    if(gear!=null){
                        gear.Show(625);
                        loaded&=gear.filter.sharedMesh==gear.model.far;
                        low+=(int)gear.model.far.GetIndexCount(0)/3;
                        gear.Show(2.25f);
                        loaded&=gear.filter.sharedMesh==gear.model.near;
                        high+=(int)gear.model.near.GetIndexCount(0)/3;
                        if(look=="student_slippers"){
                            outfit.second?.Show(2.25f);
                            loaded&=outfit.second?.filter.sharedMesh==gear.model.near&&gear.filter.transform.parent==body.rig.left.ankle&&outfit.second.filter.transform.parent==body.rig.right.ankle;
                            high*=2;low*=2;
                        }
                    }
                }
                if(wear=="bucket"&&loaded)loaded=body.rig.person.skin.sharedMaterial.name=="Props32 printed shirt";
                Check(loaded&&high>low&&high<=5000,name+" near "+high+" far "+low);
                if(!loaded){Missions13Destroy(body);yield break;}
                cast.Add(body);
                root.SetPositionAndRotation(center,Quaternion.identity);
                Missions13Pose(body,0,false,.04f);
                var target=center+Vector3.up*(look=="student_slippers"?.29f:Props32Dress.Hat(wear??look)!=null?1.43f:1.06f);
                yield return Picture(name+"-front",target,Vector3.forward*1.5f);
                yield return Picture(name+"-side",target,Vector3.right*1.5f);
                if(look=="old_woman_raincoat"){
                    for(int i=0;i<26;i++)Missions13Pose(body,1.35f,false,1f/60);
                    yield return Picture("hattie-walk",target,new Vector3(1,0,1.12f));
                    var actor=new Missions13Actor{kind=Activities.Stuff.Person,body=body,at=player,down=true};
                    Missions13Show(actor,.016f);
                    outfit.Show(4);
                    Check(outfit.skin.sharedMesh==outfit.pair.near&&outfit.skin.rootBone==body.rig.person.skin.rootBone,"coat attached after fall");
                    yield return Picture("hattie-down",root.position-Vector3.forward*.85f,new Vector3(1.35f,1.35f,0));
                }
                body.root.SetActive(false);
            }
            foreach(var person in missions13Book.People){
                if(Props32Dress.Fabric(person.Look)<0&&Props32Dress.Hat(person.Look)==null&&Props32Dress.Carry(person.Look)==null)continue;
                yield return Fit(person.Look,person.Id);
            }
            foreach(string wear in new[]{"vest","bucket","wig","pumpkin","box","placard"})yield return Fit("man_cardigan",Missions13PlayerIsCandido()?"standin":"candido",wear);
            var goose=Missions13Person("goose","goose");
            goose.root.transform.position=center;
            var bird=goose.outfit?.gear;
            bird?.Show(625);
            Check(bird!=null&&bird.filter.sharedMesh==bird.model.far,"goose far");
            bird?.Show(4);
            if(bird!=null){
                Check(bird.filter.sharedMesh==bird.model.near,"goose "+bird.model.near.GetIndexCount(0)/3+" / "+bird.model.far.GetIndexCount(0)/3);
                yield return Picture("goose",center+Vector3.up*.46f,new Vector3(1.18f,.32f,.95f));
            }
            Missions13Destroy(goose);
            // Four columns per shot keep the entire two-row line visible from four meters.
            for(int start=0;start<cast.Count;start+=8){
                int count=Mathf.Min(8,cast.Count-start);
                int columns=(count+1)/2;
                for(int i=0;i<count;i++){
                    var body=cast[start+i];
                    body.root.SetActive(true);
                    var offset=new Vector3((i%columns-(columns-1)*.5f+(i/columns)*.44f)*.89f,0,-(i/columns)*1.2f);
                    body.root.transform.SetPositionAndRotation(center+offset,Quaternion.identity);
                    Missions13Pose(body,0,false,.04f);
                    body.outfit?.Show(16);
                }
                yield return Picture("cast-"+start,center+Vector3.up*.95f,new Vector3(0,.85f,4));
                for(int i=0;i<count;i++)Missions13Destroy(cast[start+i]);
            }
            Check(cast.Count>0,"cast loaded");
            var pumpkin=Missions13Thing("giant_pumpkin");
            var item=pumpkin.thing;
            Check(item!=null,"giant pumpkin loaded");
            if(item!=null){
                pumpkin.root.transform.position=center;
                item.Show(22*22);
                int low=(int)item.filter.sharedMesh.GetIndexCount(0)/3;
                Check(item.filter.sharedMesh==item.far&&low>0&&low<=700,"giant pumpkin far "+low);
                item.Show(4);
                int high=(int)item.filter.sharedMesh.GetIndexCount(0)/3;
                Check(item.filter.sharedMesh==item.near&&high>low&&high<=5000,"giant pumpkin near "+high);
                yield return Picture("giant-pumpkin",center+Vector3.up*.72f,new Vector3(.77f,.65f,1.727f));
                var truck=new Missions13Actor{kind=Activities.Stuff.Vehicle,shape=Missions13ShapeOf("pickup"),
                    paint=3,model="pickup",at=Missions13Spot(player+WorldData.Direction(0)*7)};
                truck.target=truck.at;
                var bed=Missions13Of(truck.shape);
                var ground=data.World(truck.at,-.012f);
                pumpkin.root.transform.position=ground+new Vector3(0,bed.back,bed.backZ);
                missions13Leaving.Add(truck);
                try{
                    for(int settle=0;settle<8;settle++)yield return null;
                    yield return Picture("giant-pumpkin-pickup",ground+Vector3.up*1.5f,new Vector3(0,1.7f,-6));
                }finally{missions13Leaving.Remove(truck);}
            }
            Missions13Destroy(pumpkin);
            Props32VisitDesk();
            yield return new WaitForSeconds(2);
            // Organizer30 is supplied by the join. Locate its placed desk without a
            // compile-time dependency on that worktree or a second copy of its art.
            MeshFilter desk=null;
            foreach(var filter in Resources.FindObjectsOfTypeAll<MeshFilter>()){
                if(!filter.gameObject.scene.IsValid()||!filter.gameObject.activeInHierarchy||!filter.sharedMesh)continue;
                if(filter.sharedMesh.name=="Desk_LOD0"||filter.sharedMesh.name=="Desk_LOD1"){desk=filter;break;}
            }
            Check(desk!=null,"organizer desk in joined scene");
            if(desk){
                var at=desk.transform.position+Vector3.up*.8f;
                var delta=-desk.transform.forward*2.38f+Vector3.up*.765f;
                int near=0,far=0,lamp=0;
                foreach(var mesh in Resources.LoadAll<Mesh>("Props32People/Desk")){
                    int count=(int)mesh.GetIndexCount(0)/3;
                    if(mesh.name=="Desk_LOD0")near=count;
                    if(mesh.name=="Desk_LOD1")far=count;
                    if(mesh.name=="Lamp_LOD0")lamp=count;
                }
                Check(near>far&&near<=2500&&far>0&&far<=400&&lamp>0&&lamp<=700,"desk "+near+" / "+far+" lamp "+lamp);
                var light=desk.GetComponentInChildren<Light>(true);
                foreach(int hour in new[]{12,23}){
                    Valley.RequestHour(hour,true);
                    for(int settle=0;settle<12;settle++){
                        lens.transform.SetPositionAndRotation(at+delta,Quaternion.LookRotation(-delta));
                        yield return new WaitForEndOfFrame();
                    }
                    yield return Picture(hour==12?"desk-day":"desk-night",at,delta);
                    Check(desk.sharedMesh.name=="Desk_LOD0"&&light&&(hour==12||light.enabled&&light.intensity>0),"desk at hour "+hour);
                }
                Valley.RequestHour(12,true);
            }
            Debug.Log($"props32 people probe done, {failures} failures");
        }
    }
}
#endif