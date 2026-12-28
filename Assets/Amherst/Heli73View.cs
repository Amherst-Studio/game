using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Form = Amherst.KerbsideKit.Builder;
using Paint = Amherst.KerbsideKit.Paint;
using V = UnityEngine.Vector3;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal static int ActiveLights73 { get; private set; }

        sealed class HeliView73
        {
            const float Rps73=6;
            const int Blades73=3;
            readonly Homecoming game73;
            readonly GameObject root73=new GameObject("Air patrol 73");
            readonly List<Object> made73=new List<Object>();
            internal Transform Speaker76=>root73.transform;
            readonly Transform hub73,tail73,disc73,beacon73,haze73;
            readonly Light spot73;
            readonly AudioSource engine73;
            readonly int slot73;
            readonly ParticleSystem dust73;
            float turn73,rate73=1,age73;

            T Keep73<T>(T item) where T:Object {made73.Add(item);return item;}
            static Transform Child73(string name,Transform parent,V at){
                var part=new GameObject(name).transform;
                part.SetParent(parent,false);
                part.localPosition=at;
                return part;
            }
            MeshRenderer Part73(string name,Mesh mesh,Material finish,Transform parent,V at,bool shadow=true){
                var go=Child73(name,parent,at).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh=Keep73(mesh);
                var view=go.AddComponent<MeshRenderer>().Unbounced();
                view.sharedMaterial=finish;
                if(!shadow)view.shadowCastingMode=ShadowCastingMode.Off;
                return view;
            }
            Material Tint73(string kind,Color color){
                var m=Keep73(Valley.NewMaterial(kind));
                m.SetColor("_BaseColor",color);
                return m;
            }
            Material Livery73(){
                var map=Keep73(new Texture2D(8,4,TextureFormat.RGBA32,false){filterMode=FilterMode.Point});
                void Tint(Paint p,byte r,byte g,byte b)=>map.SetPixel((int)p%8,(int)p/8,new Color32(r,g,b,255));
                Tint(Paint.White,234,239,242);Tint(Paint.MailDark,18,39,73);Tint(Paint.MailBlue,41,104,169);
                Tint(Paint.Black,23,27,32);Tint(Paint.Silver,143,153,156);Tint(Paint.Glass,46,73,90);
                Tint(Paint.Orange,246,164,36);Tint(Paint.Wood,179,123,91);
                map.Apply(false,true);
                return Keep73(Neighborhood.NewLit(map,.59f));
            }

            // Cross sections follow the boom up to the transmission, then round off at the chin.
            static readonly Vector4[] rings73={
                new Vector4(-6.35f,.54f,.08f,.11f),new Vector4(-5.8f,.48f,.15f,.18f),
                new Vector4(-2.14f,.23f,.34f,.37f),new Vector4(-1.6f,.13f,.61f,.63f),
                new Vector4(-.8f,.04f,.89f,.84f),new Vector4(.27f,0,.98f,.94f),
                new Vector4(1.35f,-.02f,.94f,.91f),new Vector4(2.04f,-.1f,.77f,.71f),
                new Vector4(2.46f,-.18f,.46f,.46f),new Vector4(2.63f,-.22f,0,0)
            };
            static V Point73(int section,float angle){
                var r=rings73[section];
                return new V(r.z*Mathf.Sin(angle),r.y+r.w*Mathf.Cos(angle),r.x);
            }
            static void Hull73(Form shell,Form glass,int level){
                int n=level==0?32:level==1?16:8;
                for(int k=0;k<rings73.Length-1;k++){
                    for(int i=0;i<n;i++){
                        float a=2*Mathf.PI*i/n,b=2*Mathf.PI*(i+1)/n;
                        bool window=k>=5&&Mathf.Cos((a+b)*.5f)>-.42f;
                        var paint=window?Paint.Glass:k<3||Mathf.Cos((a+b)*.5f)<-.38f?Paint.MailDark:Paint.White;
                        if(!window&&k>=3&&Mathf.Cos((a+b)*.5f)<-.16f&&paint==Paint.White)paint=Paint.MailBlue;
                        var part=window&&level==0?glass:shell;
                        part.Quad(Point73(k,a),Point73(k,b),Point73(k+1,b),Point73(k+1,a),
                            new V(Mathf.Sin((a+b)*.5f),Mathf.Cos((a+b)*.5f),0),paint);
                    }
                }
                shell.Box(new V(0,.88f,-5.98f),new V(.12f,1.94f,.82f),Paint.White,Quaternion.Euler(-15,0,0),1,.48f);
                shell.Box(new V(0,.53f,-4.78f),new V(2.14f,.075f,.45f),Paint.MailDark);
                shell.Tube(new V(0,.73f,-1.43f),new V(0,.76f,.57f),.29f,.44f,Paint.White,n);
                shell.Cyl(0,0,.92f,1.49f,.087f,Paint.Black,n);
                shell.Cyl(0,0,1.41f,1.51f,.22f,Paint.Silver,n);
                shell.Ball(new V(0,-.85f,1.65f),.245f,.24f,Paint.Black,12,7);
                for(int side=-1;side<=1;side+=2){
                    float x=side;
                    shell.Tube(new V(x,-1.23f,-1.54f),new V(x,-1.23f,1.72f),.055f,.055f,Paint.Black,8);
                    shell.Tube(new V(x,-1.23f,1.72f),new V(x,-1.04f,2.05f),.055f,.044f,Paint.Black,8);
                    for(int s=-1;s<=1;s+=2){
                        float z=.14f+s*.93f;
                        shell.Tube(new V(.45f*x,-.43f,z),new V(x,-1.23f,z),.064f,.05f,Paint.Silver,6);
                    }
                    if(level==2)continue;
                    shell.Tube(new V(.39f*x,.74f,-1.04f),new V(.39f*x,.78f,-1.68f),.18f,.14f,Paint.Silver,10);
                    shell.Tube(new V(.39f*x,.78f,-1.68f),new V(.39f*x,.78f,-1.69f),.12f,.12f,Paint.Black,10);
                    for(int i=0;i<10;i++){
                        float a=x*Mathf.PI/16;
                        shell.Tube(Point73(5,a*i),Point73(5,a*(i+1)),.036f,.036f,Paint.White,5);
                    }
                    if(level!=0)continue;
                    // The visor and headset frame each face against the dark seat.
                    float seat=x*.405f;
                    shell.Box(new V(seat,.02f,.79f),new V(.5f,.99f,.17f),Paint.Black,Quaternion.Euler(-12,0,0),.71f);
                    shell.Ball(new V(seat,.017f,1.09f),.256f,.4f,Paint.MailDark,12,8);
                    shell.Ball(new V(seat,.433f,1.14f),.151f,.185f,Paint.Wood,12,8);
                    shell.Ball(new V(seat,.506f,1.115f),.177f,.16f,Paint.White,12,8);
                    shell.Ball(new V(seat,.457f,1.22f),.161f,.092f,Paint.Black,12,6);
                    for(int arm=-1;arm<=1;arm+=2){
                        float hand=seat+arm*.18f;
                        shell.Ball(new V(hand,.42f,1.1f),.053f,.092f,Paint.Black,8,6);
                        shell.Tube(new V(hand,.17f,1.09f),new V(hand,-.063f,1.54f),.082f,.055f,Paint.MailDark,8);
                    }
                    shell.Box(new V(seat,-.18f,1.84f),new V(.69f,.34f,.31f),Paint.Black,Quaternion.Euler(19,0,0));
                }
                // Give the observer a view through the starboard door.
                if(level==0){
                    shell.Box(new V(.871f,.12f,-.29f),new V(.073f,.91f,.89f),Paint.Black);
                    shell.Ball(new V(.91f,.03f,-.31f),.224f,.32f,Paint.MailDark,12,7);
                    shell.Ball(new V(.96f,.367f,-.27f),.147f,.167f,Paint.Wood,10,7);
                    shell.Ball(new V(.95f,.435f,-.29f),.17f,.14f,Paint.White,12,7);
                    shell.Ball(new V(1.046f,.397f,-.2f),.104f,.073f,Paint.Black,10,6);
                    for(int side=-1;side<=1;side+=2)
                        shell.Tube(new V(.92f,.18f,-.3f+side*.19f),new V(1.09f,.04f,.02f),.078f,.061f,Paint.MailDark,7);
                }
                for(int k=5;k<9;k++)shell.Tube(Point73(k,0),Point73(k+1,0),.034f,.034f,Paint.White,6);
            }
            Mesh Mark73(){
                var v=new List<V>();var uv=new List<Vector2>();var t=new List<int>();
                for(int side=-1;side<=1;side+=2){
                    int first=v.Count;
                    Props32Letters.Append("POLICE",V.zero,1.63f,.30f,v,uv,t);
                    for(int i=first;i<v.Count;i++){
                        var p=v[i];float z=-3.38f+p.x*side;
                        float u=(z+5.8f)/3.66f;
                        v[i]=new V(side*(.16f+.19f*u),.48f-.25f*u+p.y,z);
                    }
                }
                var mesh=new Mesh{name="Boom lettering",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();
                return mesh;
            }

            Transform Bulb73(string name,V at,Color color,float radius,Transform parent){
                var shape=new Form();
                shape.Ball(V.zero,radius,radius,Paint.White,8,5);
                var ink=Tint73("LitEmissive",color);
                LitGlow.Shown(ink,color*13);
                return Part73(name,shape.Make(name),ink,parent,at,false).transform;
            }
            internal HeliView73(Homecoming game){
                game73=game;
                root73.SetActive(false);
                var root=root73.transform;
                var paint=Livery73();
                var window=Tint73("LitTransparent",new Color(.13f,.31f,.42f,.31f));
                window.SetFloat("_Smoothness",.94f);
                var details=new LOD[3];
                for(int level=0;level<3;level++){
                    var shell=new Form{far=level>0};
                    var glass=new Form();
                    Hull73(shell,glass,level);
                    var hull=shell.Make("Patrol hull");
                    Debug.Assert(hull.bounds.max.z>2.6f&&hull.bounds.min.z< -6.3f);
                    var body=Part73("Cabin",hull,paint,root,V.zero);
                    if(level==0){
                        var screen=Part73("Canopy",glass.Make("Glass"),window,root,V.zero,false);
                        var letters=Part73("Police",Mark73(),Resources.Load<Material>(Props32Path+"Circuit"),root,V.zero,false);
                        details[level]=new LOD(.093f,new Renderer[]{body,screen,letters});
                    }else details[level]=new LOD(level==1?.038f:.002f,new Renderer[]{body});
                }
                var lod=root73.AddComponent<LODGroup>();
                lod.SetLODs(details);lod.RecalculateBounds();
                var rotor=new Form();
                for(int i=0;i<Blades73;i++){
                    var q=Quaternion.Euler(0,360f*i/Blades73,0);
                    // The prop builder omits the underside of pieces that touch its floor.
                    rotor.Box(q*new V(0,.085f,2.55f),new V(.203f,.049f,4.98f),Paint.Black,q);
                    rotor.Box(q*new V(0,.085f,5.15f),new V(.203f,.049f,.22f),Paint.Orange,q);
                }
                hub73=Part73("Rotor",rotor.Make("Blades"),paint,root,new V(0,1.4f,0),false).transform;
                var disk=new Form();
                disk.Tube(V.zero,V.up*.003f,5.26f,5.26f,Paint.Black,64,true);
                disc73=Part73("Sweep",disk.Make("Sweep"),Tint73("UnlitTransparent",new Color(.08f,.09f,.11f,.14f)),root,new V(0,1.48f,0),false).transform;
                var tail=new Form();
                tail.Tube(V.left*.35f,V.right*.06f,.08f,.08f,Paint.Silver,8,true);
                tail.Box(V.zero,new V(.05f,1.58f,.125f),Paint.Black);
                for(int s=-1;s<=1;s+=2)tail.Box(V.up*(s*.76f),new V(.055f,.09f,.129f),Paint.White);
                tail73=Part73("Anti-torque",tail.Make("Tail rotor"),paint,root,new V(.26f,.67f,-6),false).transform;
                var red=new Color(1,.025f,.01f);
                Bulb73("Port",new V(-1.07f,.53f,-4.78f),red,.068f,root);
                Bulb73("Starboard",new V(1.07f,.53f,-4.78f),new Color(.02f,1,.17f),.068f,root);
                Bulb73("Stern",new V(0,.54f,-6.41f),Color.white,.063f,root);
                beacon73=Bulb73("Beacon",new V(0,1.82f,-6.23f),red,.095f,root);
                spot73=Child73("Searchlight",root,new V(0,-.85f,1.65f)).gameObject.AddComponent<Light>();
                spot73.type=LightType.Spot;spot73.shadows=LightShadows.None;
                spot73.range=150;spot73.spotAngle=22;spot73.innerSpotAngle=14;
                spot73.color=new Color(.81f,.91f,1);spot73.bounceIntensity=0;
                spot73.enabled=false;
                Bulb73("Lens",V.forward*.235f,spot73.color,.133f,spot73.transform);
                var beam=new Form();
                beam.Tube(V.forward*.003f,V.forward,.0015f,.194f,Paint.White,40,false,false);
                var haze=Tint73("UnlitTransparent",new Color(.79f,.9f,1,.052f));
                haze.SetInt("_Cull",0);
                haze73=Part73("Haze",beam.Make("Beam"),haze,spot73.transform,V.zero,false).transform;
                spot73.gameObject.SetActive(false);

                slot73=System.Array.IndexOf(game.fleet73,game.heli73);
                dust73=Child73("Dust",root,V.zero).gameObject.AddComponent<ParticleSystem>();
                dust73.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=dust73.main;
                main.playOnAwake=false;main.maxParticles=140;main.startSpeed=12;main.startLifetime=1.25f;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.startSize=new ParticleSystem.MinMaxCurve(.8f,3.7f);
                var shape=dust73.shape;
                shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=84;shape.radius=3;shape.radiusThickness=.02f;
                var emission=dust73.emission;emission.rateOverTime=95;
                var puff=Tint73("UnlitTransparent",new Color(.43f,.32f,.19f,.095f));
                var soft=Keep73(new Texture2D(32,32,TextureFormat.RGBA32,false));
                for(int x=0;x<32;x++)for(int y=0;y<32;y++){
                    float a=Mathf.Clamp01(1-new Vector2(x-15.5f,y-15.5f).sqrMagnitude/225);
                    soft.SetPixel(x,y,new Color(1,1,1,a*a));
                }
                soft.Apply(false,true);puff.SetTexture("_BaseMap",soft);
                dust73.GetComponent<ParticleSystemRenderer>().sharedMaterial=puff;
                engine73=root73.AddComponent<AudioSource>();
                engine73.playOnAwake=false;engine73.loop=true;
                engine73.spatialBlend=1;engine73.dopplerLevel=1;engine73.minDistance=42;engine73.maxDistance=420;
                engine73.clip=Keep73(Loop73());
            }

            // Whole revolutions keep the loop phase continuous, including the turbine whine.
            static AudioClip Loop73(){
                const int rate=22050;
                var samples=new float[rate*2];
                var random=new System.Random(73);
                float noise=0;
                for(int i=0;i<samples.Length;i++){
                    float t=i/(float)rate;
                    float phase=t*Blades73*Rps73;
                    float u=phase-Mathf.Floor(phase);
                    float slap=Mathf.Exp(-u*7)*Mathf.Sin(u*Mathf.PI*2*5);
                    noise+=.23f*((float)random.NextDouble()*2-1-noise);
                    float angle=t*Mathf.PI*2;
                    float turbine=Mathf.Sin(694*angle+.68f*Mathf.Sin(6*angle))+.37f*Mathf.Sin(1536*angle);
                    samples[i]=(.61f*slap+.11f*Mathf.Sin(54*angle)+noise*(.26f+.47f*slap)+.06f*turbine)*
                        Mathf.Clamp01(Mathf.Min(i,samples.Length-1-i)/110f);
                }
                var clip=AudioClip.Create("Air patrol",samples.Length,1,rate,false);
                clip.SetData(samples,0);
                return clip;
            }

            void Light73(bool on){
                if(spot73.enabled==on)return;
                ActiveLights73+=on?1:-1;
                spot73.enabled=on;spot73.gameObject.SetActive(on);
            }
            internal void Show73(V pos,Quaternion rot,V beamTarget,bool light,bool falling,bool wreck,float dt){
                root73.transform.SetPositionAndRotation(pos,rot);
                if(!root73.activeSelf){
                    root73.SetActive(true);
                    rate73=wreck?0:1;age73=0;engine73.volume=0;engine73.Play();
                }
                age73+=dt;
                rate73=Mathf.MoveTowards(rate73,wreck?0:falling?.69f:1,dt*(wreck?.54f:.17f));
                turn73=Mathf.Repeat(turn73+360*Rps73*dt*rate73,360);
                hub73.localRotation=Quaternion.Euler(0,turn73,0);
                tail73.localRotation=Quaternion.Euler(turn73*5,0,0);
                bool fast=rate73>.56f;
                if(disc73.gameObject.activeSelf!=fast)disc73.gameObject.SetActive(fast);
                bool flash=!wreck&&age73%1.17f<.117f;
                if(beacon73.gameObject.activeSelf!=flash)beacon73.gameObject.SetActive(flash);
                var eye=game73.lens.transform.position;
                V ray=beamTarget-spot73.transform.position;
                Light73(light&&!falling&&!wreck&&ray.sqrMagnitude>1&&(eye-pos).sqrMagnitude<300*300);
                if(spot73.enabled){
                    float reach=Mathf.Min(ray.magnitude,150);
                    spot73.transform.rotation=Quaternion.LookRotation(ray);
                    spot73.intensity=LampLight(2050*reach*reach);
                    haze73.localScale=V.one*reach;
                }
                float front=Vector3.Dot(rot*V.forward,(eye-pos).normalized);
                engine73.volume=Valley.Muted||Valley.Paused?0:MixBus.EngineVolume*(.67f+.22f*front)*rate73*Mathf.Clamp01(age73*4);
                engine73.pitch=Mathf.Max(.28f,rate73);
                if(rate73==0&&engine73.isPlaying)engine73.Stop();
                float y=game73.Plane20Ground(pos);
                bool low=pos.y-y<25&&fast&&!wreck;
                if(low){
                    var surface=new V(pos.x,y+.25f,pos.z);
                    dust73.transform.SetPositionAndRotation(surface,Quaternion.Euler(-90,0,0));
                }
                game73.town.SetWash73(slot73,pos,low?Mathf.Clamp01(1-(pos.y-y)/25):0);
                if(dust73.isEmitting!=low){
                    if(low)dust73.Play();else dust73.Stop(true,ParticleSystemStopBehavior.StopEmitting);
                }
            }
            internal void Hide73(){
                if(!root73.activeSelf)return;
                Light73(false);engine73.Stop();
                game73.town?.SetWash73(slot73,V.zero,0);
                dust73.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                root73.SetActive(false);
            }
            internal void Dispose73(){
                if(root73){Hide73();Destroy(root73);}
                foreach(var item in made73)if(item)Destroy(item);
            }
        }
    }

    public sealed partial class Neighborhood
    {
        readonly Vector4[] wake73=new Vector4[Net16.Net16Session.MaxPeers];
        int low73;
        internal void SetWash73(int slot,V at,float strength){
            if((wake73[slot].w>0)!=(strength>0))low73+=strength>0?1:-1;
            wake73[slot]=new Vector4(at.x,at.z,0,strength);
        }
        // Trees and grass here use the town's own meshes, outside Terrain wind.
        Vector2 Gust73(Vector2 site){
            Vector2 gust=default;
            foreach(var wake in wake73){
                if(wake.w<=0)continue;
                var delta=site-new Vector2(wake.x,wake.y);
                if(delta.sqrMagnitude>=625)continue;
                float d=delta.magnitude;
                float wave=.82f+.18f*Mathf.Sin(12*Time.time-.56f*d);
                gust+=delta*(wave*wake.w*(1-d/25)/Mathf.Max(3,d));
            }
            return gust;
        }
        readonly (Transform tree,Quaternion rest)[] bent73=new (Transform,Quaternion)[64];
        int restore73;
        void BendTrees73(){
            for(int i=0;i<restore73;i++){
                var b=bent73[i];
                if(b.tree)b.tree.rotation=b.rest;
                bent73[i]=default;
            }
            restore73=0;
            if(low73==0)return;
            foreach(var stand in stand18){
                var gust=Gust73(stand.Key);
                if(gust.sqrMagnitude<.0001f||!stand.Value.go)continue;
                var tree=stand.Value.go.transform;
                var rest=tree.rotation;
                bent73[restore73++]=(tree,rest);
                tree.rotation=Quaternion.Euler(4*gust.y,0,-4*gust.x)*rest;
                if(restore73==bent73.Length)break;
            }
        }
    }
}
