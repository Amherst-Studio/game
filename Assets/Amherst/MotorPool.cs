using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        readonly Transform[] coupeWheels=new Transform[4];
        readonly Transform[] coupeCarriers=new Transform[4];
        // Axial centers of the existing 118, 218, 318 and 418 discs in socket space.
        static readonly float[] coupeDiscX={.00102f,-.00161f,.00929f,-.01784f};
        Mesh coupeBrake;
        Transform coupe,concept,parkedModel,parkedGT,steeringRim,gtRim,gtLamps;
        bool touring;
        int enamel;
        readonly Dictionary<int,Material> coachwork=new Dictionary<int,Material>();
        // Coordinates in metres in the common local space of body and chassis.
        static readonly Vector3[] sockets={
            new Vector3(.829f,.361f,1.324f),new Vector3(-.843f,.358f,1.325f),
            new Vector3(.824f,.358f,-1.326f),new Vector3(-.821f,.358f,-1.325f)
        };
        static readonly Vector3 coupeColumn=new Vector3(-.346f,.800f,.526f);
        static readonly Vector3 columnAxis=Quaternion.Euler(20,0,0)*Vector3.forward;
        static Vector3 Original(int i)=>new Vector3((i%2==0?1:-1)*.975f,.3837f,i<2?1.4857f:-1.313f);
        static readonly string[] finishes={"8c0c0b","1b4078","d0cfc7","46494e","dc9012","1f4c3c"};
        // Metal in each of them, and how smooth it lies under the clear coat (Cars18.Flake18).
        static readonly float[] flakes18={0,.35f,0,.5f,0,.3f};
        static void Flaked18(Material m,int finish){m.SetFloat("_Metallic",flakes18[finish]);m.SetFloat("_Smoothness",flakes18[finish]>0?.62f:.22f);}
        static readonly string[] paintNames={"Garnet","Midnight blue","Pearl","Graphite","Amber","Pine"};
        float CabinSteer=>
#if AMHERST_TESTS
            height124Angle?? // A parked car normally stops at 48.4 degrees.
#endif
            -Mathf.Clamp((motoring?steerDegrees:steering*22f)*2.2f,-66f,66f);
        void TravelerCabin(out Vector3 pelvis,out Vector3 wheel,out float radius,out float scale){
            if(Taken18){Cabin18(out pelvis,out wheel,out radius,out scale);return;}
            pelvis=touring?new Vector3(-.355f,.386f,.111f):new Vector3(0,.266f,.499f);
            wheel=touring?coupeColumn:new Vector3(.001f,.653f,.934f);
            radius=touring?.177f:.144f;
            scale=touring?.90f:.85f;
        }
        void Coat(){
            RecordPaint124();
            if(FleetOwn78)return;
            ColorUtility.TryParseHtmlString("#"+finishes[enamel],out var c);
            var m=touring?coachwork[14]:finish[11];
            m.SetColor("_BaseColor",c);Flaked18(m,enamel);
        }
        Material CoupeFinish(int k){
            if(k==9)return windshield;
            if(coachwork.TryGetValue(k,out var old))return old;
            string color="303135";float metal=.08f,smooth=.41f,hidden=0;
            switch(k){
                case 0:color="8e5340";break;
                case 1:case 20:color="a7130c";smooth=.92f;metal=.23f;break;
                case 2:color="36393c";hidden=.6f;break;
                case 3:color="6a7075";metal=.78f;smooth=.54f;break;
                case 4:case 5:case 21:color="d3dfe5";smooth=.85f;metal=.66f;break;
                case 6:color="a56444";smooth=.395f;break;
                case 22:color="503c32";smooth=.26f;break;
                case 23:color="744734";smooth=.33f;break;
                case 7:color="35383a";smooth=.38f;hidden=.5f;break;
                case 8:color="242426";smooth=.19f;hidden=.75f;break;     // tyres
                case 10:color="c8c7c4";smooth=.885f;metal=.93f;break;
                case 11:color="292828";smooth=.08f;hidden=.6f;break;
                case 12:color="292b30";metal=.33f;smooth=.72f;break;
                case 13:color="222124";smooth=.36f;hidden=.8f;break;     // arches, fins and underbody
                case 14:color="8c0c0b";smooth=.22f;metal=0;break;      // paint, under its clear coat
                case 16:color="ca910d";smooth=.81f;break;
                case 17:color="c5c3bf";smooth=.69f;metal=.83f;break;
                case 18:color="898581";smooth=.49f;metal=.61f;break;
                case 19:color="141419";smooth=.4f;hidden=.6f;break;
            }
            var m=k==14?CoatOfPaint18(true):CarSurfaceTemplate(hidden);m.name="Coupe finish "+k;
            ColorUtility.TryParseHtmlString("#"+color,out var albedo);
            m.SetColor("_BaseColor",albedo);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
            if(k==4||k==5||k==20||k==21)Paint133.Surface(m,3);
            if(k==4)LitGlow.Set(m,new Color(1540,1570,1630));
            if(k==5)LitGlow.Set(m,new Color(680,704,755));
            coachwork.Add(k,m);return m;
        }
        static Transform GarageNode(string label, Transform parent){
            var t=new GameObject(label){layer=8}.transform;t.SetParent(parent,false);return t;
        }
        // Measure the tire opening and the outermost spoke while the mesh is still readable.
        readonly Vector2[] blur129Rims=new Vector2[8];
        List<Vector3> blur129Points;
        internal const int Blur131Grid=96;
        Color[][] blur131Samples;
        // Only the garage wheels come as separate finishes. Sample one face before upload.
        void Blur131Face(Mesh mesh,int model,Color color,Quaternion turn,Vector3 center){
            var samples=blur131Samples[model];
            for(int i=0;i<blur129Points.Count;i++){
                var p=turn*(blur129Points[i]-center);
                blur129Points[i]=new Vector3((p.y+.36f)*Blur131Grid/.72f,(p.z+.36f)*Blur131Grid/.72f,p.x+.36f);
            }
            var indices=mesh.triangles;
            for(int i=0;i<indices.Length;i+=3){
                var a=blur129Points[indices[i]];var b=blur129Points[indices[i+1]];var c=blur129Points[indices[i+2]];
                var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                b-=a;c-=a;
                float det=b.x*c.y-b.y*c.x;
                if(Mathf.Abs(det)<1e-5f)continue;
                for(int y=Mathf.Max(0,(int)lo.y);y<Blur131Grid&&y<hi.y;y++)
                for(int x=Mathf.Max(0,(int)lo.x);x<Blur131Grid&&x<hi.x;x++){
                    float dx=x+.5f-a.x,dy=y+.5f-a.y;
                    float u=(dx*c.y-dy*c.x)/det,v=(dy*b.x-dx*b.y)/det;
                    if(u<0||v<0||u+v>1)continue;
                    // Alpha holds depth so the brake shows only through the spokes.
                    color.a=a.z+u*b.z+v*c.z;
                    ref var sample=ref samples[y*Blur131Grid+x];
                    if(color.a>sample.a)sample=color;
                }
            }
        }
        void Blur129Fit(Mesh mesh,int assembly,int key,int model){
            if(assembly<1||assembly>4)return;
            int i=assembly-1;
            ref var fit=ref blur129Rims[model*4+i];
            var center=model==0?sockets[i]:Original(i);
            var turn=model==1&&i<2?Quaternion.Euler(0,30,0):Quaternion.identity;
            bool rubber=model==0?key==8:key==18||key==19;
            mesh.GetVertices(blur129Points);
            foreach(var point in blur129Points){
                var p=turn*(point-center);
                float r2=p.y*p.y+p.z*p.z;
                if(r2<.04f||r2>.09f)continue;
                if(rubber){
                    if(fit.y==0||r2<fit.y*fit.y)fit.y=Mathf.Sqrt(r2);
                }else fit.x=Mathf.Max(fit.x,(i%2==0?p.x:-p.x)+.001f);
            }
            if(i==0&&blur131Samples!=null){
                var material=model==0?CoupeFinish(key):CarFinish(key);
                Blur131Face(mesh,model,material.GetColor("_BaseColor").linear,turn,center);
            }
        }

        void GarageBody(Transform body,string file,bool classic=false){
            foreach(var part in ImportMesh.Read("Afterhours/Cars/"+file)){
                int assembly=part.id/100, key=part.id%100;
                if(file=="Coupe")Blur129Fit(part.mesh,assembly,key,0);
                var t=GarageNode(part.mesh.name,body);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=part.mesh;
                var finish=classic?CarFinish(key):CoupeFinish(key);
                t.gameObject.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=file=="Coupe"?
                    CarSurface(part.mesh,assembly,key,false,finish):finish;
                Doors18.Keep(part.mesh);part.mesh.UploadMeshData(true);fascia.Add(part.mesh);
                if(assembly!=0)t.SetParent(assembly==5?steeringRim:coupeWheels[assembly-1],true);
            }
        }
        // Adapt the Car Concept front caliper (Eric Chadwick / Darmstadt
        // Graphics Group, CC BY 4.0) to the coupe's larger swept annulus.
        // One shared mesh. Read the existing part before its normal GT upload.
        Mesh CoupeBrake(Mesh source){
            var v=source.vertices;
            var normals=source.normals;
            var upright=Quaternion.AngleAxis(46.8f,Vector3.right)*Quaternion.Euler(0,30,0);
            var origin=Original(0);
            for(int i=0;i<v.Length;i++){
                var p=upright*(v[i]-origin);
                float radius=Mathf.Sqrt(p.y*p.y+p.z*p.z);
                var radial=new Vector3(0,p.y,p.z)/radius;
                // At 195 mm blend the radial scale from .90 to .34 over
                // 20 mm. Keep the bridge outside the 217 mm rotor and
                // inside the barrel's narrowest point at 237 mm.
                float d=radius-.195f,t=Mathf.Clamp(d+.01f,0,.02f);
                float fitted=.2205f+.90f*d-.56f*(25*t*t+Mathf.Max(d-.01f,0));
                v[i]=radial*fitted+Vector3.right*((p.x+.0454f)*1.4f);
                // Inverse-transpose in the axial, radial and tangent frame.
                var n=upright*normals[i];
                var axial=Vector3.right*n.x;
                var along=radial*Vector3.Dot(n,radial);
                normals[i]=(axial/1.4f+along/(.90f-28*t)+(n-axial-along)*(radius/fitted)).normalized;
            }
            var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Touring brake",vertices=v,normals=normals,uv=source.uv,triangles=source.triangles};
            mesh.RecalculateBounds();mesh.RecalculateTangents();
            mesh.UploadMeshData(true);fascia.Add(mesh);
            return mesh;
        }
        void MountCoupeBrake(int i){
            var pivot=coupeCarriers[i]=GarageNode("Touring carrier "+i,coupe);
            pivot.localPosition=sockets[i];
            var clamp=GarageNode("Touring caliper "+i,pivot);
            clamp.localPosition=Vector3.right*coupeDiscX[i];
            // Front brakes trail and rear brakes lead. Turn the casting
            // around for the opposite side without reflecting its winding.
            clamp.localRotation=Quaternion.AngleAxis(i<2?-78:78,Vector3.right)*Quaternion.Euler(0,i%2==0?0:180,0);
            clamp.localScale=Vector3.one*(i<2?1:.944f);
            clamp.gameObject.AddComponent<MeshFilter>().sharedMesh=coupeBrake;
            clamp.gameObject.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=CarFinish(16);
        }
        // Only the two parts containing the center steering wheel are replaced
        // by seam-separated meshes. The original CC BY vehicle stays intact.
        IEnumerable<(int id,Mesh mesh)> DriverReadyRoadster(){
            foreach(var part in ImportMesh.Read("Roadster")){
                if(part.id==3||part.id==6){Destroy(part.mesh);continue;}
                if(part.id==116)coupeBrake=CoupeBrake(part.mesh);
                yield return part;
            }
            foreach(var part in ImportMesh.Read("Afterhours/Cars/GTTrim"))yield return part;
        }
        void BuildGarage(){
            blur129Points=new List<Vector3>();
            if(!Valley.Headless)blur131Samples=new[]{new Color[Blur131Grid*Blur131Grid],new Color[Blur131Grid*Blur131Grid]};
            car=new GameObject("Motor pool").transform;
            gtRim=GarageNode("Center steering rim",car);
            gtRim.localPosition=new Vector3(.001f,.653f,.934f);
            concept=BuildRoadster();concept.SetParent(car,false);
            gtRim.SetParent(concept,false);
            // Preserve the light signature when switching the parked body.
            gtLamps=GarageNode("GT lamps",car);
            RearLighting(gtLamps);
            coupe=GarageNode("Touring coupe",car);
            parkedModel=GarageNode("Touring coupe at distance",car);
            parkedGT=GarageNode("Valley GT at distance",car);
            for(int i=0;i<4;i++){
                var hub=coupeWheels[i]=GarageNode("Hub "+i,coupe);
                hub.localPosition=sockets[i];
                if(coupeBrake)MountCoupeBrake(i);
            }
            steeringRim=GarageNode("Steering rim",coupe);steeringRim.localPosition=coupeColumn;
            GarageBody(coupe,"Coupe");
            if(blur131Samples!=null){
                for(int model=0;model<2;model++)town.Blur131Garage(model,blur129Rims[model*4].y,blur131Samples[model]);
                blur131Samples=null;
            }
            GarageBody(parkedModel,"Parked");
            GarageBody(parkedGT,"ParkedGT",true);
            blur129Points=null;
            Blur129.Track(concept);Blur129.Track(coupe);
            CreateChassis();SelectOwn78(-1);
        }
#if AMHERST_TESTS
        // The body-specific handling tests exercise both models without granting keys.
        void SelectVehicle(bool useCoupe)=>SelectOwn78(useCoupe?0:1);
#endif
        void SelectOwn78(int model,int paint=-1){
            ParkPhysics();wheelAngle=0;steering=0;OwnModel78=model;touring=model==0;
            spray78=Mathf.Clamp((Dealer126Parts(GarageSlot78)?.coat78??0)&255,0,Shops15Places.Paints);
            gtLamps.gameObject.SetActive(model==1);
            concept.gameObject.SetActive(model==1);coupe.gameObject.SetActive(touring);
            parkedModel.gameObject.SetActive(false);parkedGT.gameObject.SetActive(false);
            tune18Key=int.MinValue;Tune18Fit();           // wheels, springs and weight of this car (Tune18.cs)
            var shell=chassis.GetComponent<BoxCollider>();
            shell.size=touring?new Vector3(1.93f,.76f,4.32f):new Vector3(1.98f,.74f,4.09f);
            shell.center=new Vector3(0,.64f,touring?.17f:.075f);
            if(FleetOwn78){
                town.Contact=default;
                var b=Cars18.Body(OwnShape78);
                shell.size=new Vector3(b.width*2,.76f,b.length*2);
                shell.center=new Vector3(0,.64f,0);
            }
            enamel=paint<0?Paint124(model):Mathf.Clamp(paint,0,finishes.Length-1);Coat();
        }
        void GarageControls(){
            GarageChange74(I1Tap(Cmd.SwapCar),I1Tap(Cmd.Paint));
        }
        void GarageChange74(bool change,bool paint,int row78=-1){
            if(!change&&!paint)return;
            if(street13Other||missions13Lent||loaned78){Tell("Return to your own car first");return;}
            if(Mathf.Abs(speed)>=.2f||cruise){Tell("Stop first to change cars or paint");return;}
            if(walking&&(parked-player).sqrMagnitude>25){Tell("Walk closer to the car");return;}
            if(change&&Wreck31Current?.Burning==true){Tell("Get clear of the fire first");return;}
            if(change){
                if(OwnCount78==1){Tell("More cars at Zbylut Motor Works");return;}
                int model=ModelAt78(row78<0?(OwnRow78+1)%OwnCount78:row78);
                if(!Owned78(model))return;
                ClaimModel78(model);SelectOwn78(model);Tell(OwnName78);
            }
            if(paint){Clean80();enamel=(enamel+1)%finishes.Length;Coat();Tell(paintNames[enamel]);}
        }
        void MotorPose(float dt,Wreck31Damage damage){
            var distant=touring?parkedModel:parkedGT;
            bool far=walking&&(parked-player).sqrMagnitude>(distant.gameObject.activeSelf?49f*49f:57f*57f);
            if(distant.gameObject.activeSelf!=far){
                distant.gameObject.SetActive(far);(touring?coupe:concept).gameObject.SetActive(!far);
            }
            if(far)return;
            if(!touring){
                gtRim.localRotation=Quaternion.AngleAxis(CabinSteer,columnAxis);
                return;
            }
            wheelAngle=(wheelAngle+speed*dt*159.6f)%360;
            for(int i=0;i<4;i++){
                var hub=coupeWheels[i];
                if(motoring){
                    tires[i].GetWorldPose(out var wheel,out var rotation);hub.SetPositionAndRotation(wheel,rotation);
                    if(coupeCarriers[i]){
                        var up=car.up;
                        var forward=Vector3.Cross(rotation*Vector3.right,up);
                        coupeCarriers[i].SetPositionAndRotation(wheel,Quaternion.LookRotation(forward,up));
                    }
                }else{
                    var steer=Quaternion.Euler(0,i<2?steering*22:0,0);
                    hub.localPosition=sockets[i];hub.localRotation=steer*Quaternion.AngleAxis(wheelAngle,Vector3.right);
                    if(coupeCarriers[i])coupeCarriers[i].SetLocalPositionAndRotation(sockets[i],steer);
                }
                Deform124Hub(damage,i,hub,coupeCarriers[i]);
            }
            steeringRim.localRotation=Quaternion.AngleAxis(CabinSteer,columnAxis);
            LitGlow.Set(coachwork[20],braking?new Color(11200,86,8):new Color(810,8,2));
            LitGlow.Set(coachwork[21],speed<-.18f?new Color(4200,4100,3800):Color.black);
        }
        void ReleaseGarage(){ReleaseCarSurfaces();if(coatTone18){Destroy(coatTone18);Destroy(coatSky18);}foreach(var m in coachwork.Values)Destroy(m);}
    }
}
