using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Amherst.Net16;

// An airplane over the town now and then: a jet high up with its vapour trail, a small propeller plane lower down, or
// three transports in file. The host picks each flight and tells the guests, so everybody sees the same one. A guest
// who joins in the middle of a flight sees the next one. A fault switches the planes off and nothing else.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte C16Plane20=32;
        internal bool Plane20Ready=>ready&&data!=null;
        internal bool Plane20Guest=>coop16Client;

        // Where the next flight passes: about the player, or on a server about one of those playing.
        internal bool Plane20About(out Vector2 map){
            map=player;
            if(!coop16ServerOn)return true;
            for(int id=1;id<coop16Guests.Length;id++)
                if(coop16Guests[id].here&&coop16Guests[id].heard){map=coop16Guests[id].map;return true;}
            return false;
        }
        internal float Plane20Ground(Vector3 p)=>data.Height(new Vector2(p.x,-p.z));

        internal void Plane20Send(int kind,Vector3 centre,float yaw){
            if(!coop16On||coop16Client)return;
            var w=Coop16Begin16(C16Plane20);
            w.Byte((byte)kind);w.F32(centre.x);w.F32(centre.y);w.F32(centre.z);w.F32(yaw);
            Coop16Send(w);
        }
        void Plane20Hear(Net16Reader r){
            int kind=r.Byte();
            var centre=new Vector3(r.F32(-Coop16Edge,Coop16Edge),r.F32(-1000,8000),r.F32(-Coop16Edge,Coop16Edge));
            float yaw=r.F32(0,360);
            if(r.Ok&&kind<=2)Planes20.Told(kind,centre,yaw);
        }
    }

    [DefaultExecutionOrder(500)]
    internal sealed class Planes20:MonoBehaviour
    {
        const int Jet=0,Prop=1,Transport=2,Most=3,Rate=22050,Seconds=4;
        const float Gap=270;
        static Planes20 live;
        readonly System.Random random=new System.Random();
        readonly Mesh[] models=new Mesh[3];
        readonly Transform[] planes=new Transform[Most];
        readonly GameObject[][] lamps=new GameObject[Most][];
        readonly GameObject[] trails=new GameObject[Most];
        readonly List<UnityEngine.Object> made=new List<UnityEngine.Object>();
        Material vapour;
        AudioSource engine;
        AudioClip rumble,buzz;
        int kind,count;
        float next,started,speed,run;
        Vector3 centre,along;
        Quaternion rotation;
        bool flying,built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(live)return;
            var go=new GameObject("Overflights");
            DontDestroyOnLoad(go);
            live=go.AddComponent<Planes20>();
            live.next=Valley.Time+live.Range(120,360);
        }

        // A guest is told what the host started.
        internal static void Told(int kind,Vector3 centre,float yaw){
            if(!live||!live.enabled)return;
            try{live.Fly(kind,centre,yaw);}catch(Exception e){live.Fail(e);}
        }

        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());

        void LateUpdate(){
            try{
                var game=Homecoming.Game;
                if(!game||!game.Plane20Ready)return;
                if(!built&&!Valley.Headless)Build();   // as play starts, not at the first flight
                if(!flying){
                    if(Valley.Time<next)return;
                    next=Valley.Time+Range(120,360);
                    if(!game.Plane20Guest)Launch(game);
                    return;
                }
                Frame();
            }catch(Exception e){Fail(e);}
        }
        void Fail(Exception e){
            enabled=false;
            foreach(var plane in planes)if(plane)plane.gameObject.SetActive(false);
            if(engine)engine.Stop();
            Debug.LogException(e);
            Debug.Log("AMHERST planes disabled: "+e.Message);
        }

        void Launch(Homecoming game){
            if(!game.Plane20About(out var about))return;
            int roll=random.Next(100),what=roll<76?Jet:roll<97?Prop:Transport;
            float yaw=Range(0,360);
            var turned=Quaternion.Euler(0,yaw,0);
            var at=new Vector3(about.x,0,-about.y)+turned*Vector3.right*Range(-1500,1500);
            float height=what==Jet?Range(2500,4000):what==Prop?Range(380,470):1050;
            // Over the highest ground it passes.
            float ground=game.Plane20Ground(at);
            for(int i=-10;i<=10;i++)ground=Mathf.Max(ground,game.Plane20Ground(at+turned*Vector3.forward*(i*300)));
            at.y=ground+height;
            game.Plane20Send(what,at,yaw);
            Fly(what,at,yaw);
        }

        void Fly(int what,Vector3 at,float yaw){
            kind=what;centre=at;
            count=kind==Transport?Most:1;
            speed=kind==Jet?215:kind==Prop?62:155;
            run=kind==Jet?8400:kind==Prop?2950:5700;
            rotation=Quaternion.Euler(0,yaw,0);along=rotation*Vector3.forward;
            started=Valley.Time;flying=true;
            if(Valley.Headless)return;
            if(!built)Build();
            for(int i=0;i<Most;i++){
                planes[i].GetComponent<MeshFilter>().sharedMesh=models[kind];
                float span=Span(kind),sweep=Sweep(kind);
                lamps[i][0].transform.localPosition=new Vector3(-span,0,-sweep);
                lamps[i][1].transform.localPosition=new Vector3(span,0,-sweep);
                lamps[i][2].transform.localPosition=new Vector3(0,0,-Length(kind)*.5f);
            }
            engine.clip=kind==Prop?buzz:rumble;
            engine.volume=0;engine.Play();
        }

        void Frame(){
            float age=Valley.Time-started,z=age*speed-run;
            float end=run+(count-1)*Gap;
            // Time for the last sound to arrive.
            if(z>end+speed*(kind==Prop?20:32)){
                flying=false;
                if(engine)engine.Stop();
                foreach(var plane in planes)if(plane)plane.gameObject.SetActive(false);
                return;
            }
            var cam=Valley.Cam;
            if(Valley.Headless||!cam)return;
            Vector3 eye=cam.transform.position,p=centre+along*z;
            Sound(p,eye,cam.transform.right,age);
            // Drawn nearer and smaller by the same measure for the whole pass, so that it stays within the far plane.
            float scale=Mathf.Min(kind==Jet?.16f:kind==Prop?.65f:.29f,
                cam.farClipPlane*.96f/((centre-eye).magnitude+run+2*Gap+speed*20));
            bool night=Valley.Night>.25f,clear=kind==Jet&&Valley.Weather==0&&Valley.Rain<=.01f;
            if(clear){
                float light=Mathf.Lerp(1,.12f,Valley.Night);
                vapour.SetColor("_BaseColor",new Color(light,light,light,1));
            }
            for(int i=0;i<Most;i++){
                float size=i<count?Mathf.Clamp01((run-Mathf.Abs(z-i*Gap))/(speed*3)):0;
                var plane=planes[i];
                if(plane.gameObject.activeSelf!=size>0)plane.gameObject.SetActive(size>0);
                if(size<=0)continue;
                Vector3 pos=eye+(p-along*(i*Gap)-eye)*scale;
                plane.SetPositionAndRotation(pos,rotation);
                plane.localScale=Vector3.one*(scale*size);
                trails[i].SetActive(clear);
                // Lamps keep a size the eye can find, however far off.
                float radius=(pos-eye).magnitude*.004f/scale;
                for(int k=0;k<3;k++){
                    bool on=night&&(k<2||Mathf.Repeat(age+i*.33f,1.2f)<.09f);
                    lamps[i][k].SetActive(on);
                    if(on)lamps[i][k].transform.localScale=Vector3.one*(k<2?radius:radius*1.45f);
                }
            }
        }

        // The roar arrives late: solve |p - eye - v*delay| = c*delay for what is heard now.
        void Sound(Vector3 p,Vector3 eye,Vector3 right,float age){
            Vector3 delta=p-eye;
            float b=Vector3.Dot(delta,along)*speed,a=343*343-speed*speed;
            float delay=(Mathf.Sqrt(b*b+a*delta.sqrMagnitude)-b)/a;
            delta-=along*(delay*speed);
            float emitted=age-delay;
            float left=(2*run+(count-1)*Gap)/speed-emitted;
            float envelope=Mathf.Clamp01(Mathf.Min(emitted,left)/4);
            float range=kind==Jet?3200:kind==Prop?520:1300;
            float level=envelope/(1+delta.sqrMagnitude/(range*range));
            engine.panStereo=Vector3.Dot(delta.normalized,right)*.8f;
            engine.pitch=343/Mathf.Max(230,343+Vector3.Dot(delta.normalized,along)*speed);
            engine.volume=Valley.Paused||Valley.Muted?0:level*MixBus.AmbienceVolume;
        }

        T Keep<T>(T thing) where T:UnityEngine.Object{made.Add(thing);return thing;}

        GameObject Part(string name,Transform home,Mesh mesh,Material material){
            var go=new GameObject(name);
            go.transform.SetParent(home,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var view=go.AddComponent<MeshRenderer>().Unbounced();   // it moves: it only receives bounced light
            view.sharedMaterial=material;view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;
            return go;
        }

        void Build(){
            var paint=Keep(Valley.NewMaterial("Lit"));
            paint.SetColor("_BaseColor",new Color(.73f,.76f,.79f));
            vapour=Keep(Valley.NewMaterial("Drive10Puff"));
            var colours=new[]{new Color(5,.03f,.01f),new Color(.02f,4,.35f),new Color(6,6,6)};
            var glows=new Material[3];
            for(int k=0;k<3;k++){
                glows[k]=Keep(Valley.NewMaterial("CarLampGlow"));
                glows[k].SetColor("_BaseColor",colours[k]);
            }
            for(int i=0;i<3;i++)models[i]=Keep(Build(i));
            var bulb=Keep(Bulb());
            var ribbons=Keep(Ribbons());
            for(int i=0;i<Most;i++){
                var go=Part("Aircraft",transform,models[0],paint);
                planes[i]=go.transform;
                lamps[i]=new GameObject[3];
                for(int k=0;k<3;k++)lamps[i][k]=Part("Lamp",go.transform,bulb,glows[k]);
                trails[i]=Part("Vapour",go.transform,ribbons,vapour);
                go.SetActive(false);
            }
            engine=gameObject.AddComponent<AudioSource>();
            engine.playOnAwake=false;engine.loop=true;engine.spatialBlend=0;engine.dopplerLevel=0;
            rumble=Keep(Loop("Jet roar",false));
            buzz=Keep(Loop("Propeller",true));
            built=true;
        }
        void OnDestroy(){foreach(var thing in made)if(thing)Destroy(thing);}

        // Unity's bounced light reads every drawn mesh (LitMesh.cs).
        static Mesh Blank(string name){
            var mesh=new Mesh{name=name};
            mesh.vertexBufferTarget|=LitMesh.Vertices;mesh.indexBufferTarget|=LitMesh.Indices;
            return mesh;
        }
        // A small eight-sided bead, white, so that its material gives the colour.
        static Mesh Bulb(){
            var mesh=Blank("Plane lamp");
            mesh.vertices=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white,Color.white,Color.white};
            mesh.triangles=new[]{2,4,0,2,1,4,2,5,1,2,0,5,3,0,4,3,4,1,3,1,5,3,5,0};
            return mesh;
        }
        // Two flat trails behind a jet's engines, widening and fading. In the plane's own metres.
        static Mesh Ribbons(){
            const int Steps=14;
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            for(int side=-1;side<=1;side+=2){
                int start=v.Count;
                for(int j=0;j<=Steps;j++){
                    float u=(float)j/Steps,half=4+22*u,z=-30-2800*u;
                    var tint=new Color(1,1,1,j==0?0:.46f*(1-u)*(1-u));
                    v.Add(new Vector3(side*9-half,-1,z));v.Add(new Vector3(side*9+half,-1,z));
                    c.Add(tint);c.Add(tint);
                    if(j==0)continue;
                    int a=start+(j-1)*2;
                    t.Add(a);t.Add(a+2);t.Add(a+1);t.Add(a+1);t.Add(a+2);t.Add(a+3);
                }
            }
            var mesh=Blank("Vapour trails");
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);
            return mesh;
        }
        // A few seconds of engine that repeat without a seam: rumbling noise, and for the propeller two hums.
        static AudioClip Loop(string name,bool prop){
            int n=Rate*Seconds,fade=Rate/2;
            var noise=new float[n+fade];
            var draw=new System.Random(20343);
            float low=0,soft=0,coef=1-Mathf.Exp(-2*Mathf.PI*(prop?145:210)/Rate);
            for(int i=0;i<noise.Length;i++){
                low+=((float)draw.NextDouble()*2-1-low)*coef;
                soft+=(low-soft)*coef;
                noise[i]=soft;
            }
            var samples=new float[n];
            for(int i=0;i<n;i++){
                float x=noise[i];
                if(i<fade){float f=(float)i/fade;x=x*Mathf.Sqrt(f)+noise[n+i]*Mathf.Sqrt(1-f);}
                float turn=2*Mathf.PI*i/Rate;       // whole cycles in the loop
                samples[i]=prop?x*.25f+.03f*(Mathf.Sin(78*turn)+.36f*Mathf.Sin(156*turn)):x*.75f;
            }
            var clip=AudioClip.Create(name,n,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        static float Length(int k)=>k==Jet?48:k==Prop?8:34;
        static float Span(int k)=>k==Jet?23:k==Prop?5.6f:21;
        static float Sweep(int k)=>k==Jet?7:k==Prop?.1f:2;

        static Mesh Build(int k){
            var vertices=new List<Vector3>();
            var indices=new List<int>();
            float length=Length(k),span=Span(k),radius=k==Jet?2.45f:k==Prop?.65f:2.8f;
            void Face(int a,int b,int c){
                indices.Add(a);indices.Add(b);indices.Add(c);
            }
            // Circular sections, from the raised tail cone to the nose.
            void Pod(Vector3 at,float len,float r,int sides,int rings,bool body){
                int start=vertices.Count;
                for(int j=0;j<=rings;j++){
                    float u=(float)j/rings;
                    float taper=body?Mathf.Min(u*3.2f,(1-u)*5):Mathf.Min(u,1-u)*7;
                    float w=r*Mathf.Sqrt(Mathf.Clamp01(taper));
                    float lift=body?r*Mathf.Max(0,1-u*4):0;
                    for(int i=0;i<sides;i++){
                        float angle=i*2*Mathf.PI/sides;
                        vertices.Add(at+new Vector3(w*Mathf.Cos(angle),lift+w*Mathf.Sin(angle),(u-.5f)*len));
                        if(j==0)continue;
                        int a=start+(j-1)*sides+i,b=start+(j-1)*sides+(i+1)%sides;
                        if(j>1)Face(a,b,a+sides);
                        if(j<rings)Face(b,b+sides,a+sides);
                    }
                }
            }
            void Foil(Vector3 root,Vector3 tip,float chord,float end,float thickness){
                Vector3 normal=Vector3.Cross(tip-root,Vector3.forward).normalized*thickness;
                int v=vertices.Count;
                for(int side=-1;side<=1;side+=2){
                    vertices.Add(root+normal*side-Vector3.forward*chord);
                    vertices.Add(tip+normal*side*.3f-Vector3.forward*end);
                    vertices.Add(tip+normal*side*.3f+Vector3.forward*end);
                    vertices.Add(root+normal*side+Vector3.forward*chord);
                }
                Face(v,v+2,v+1);Face(v,v+3,v+2);
                Face(v+4,v+5,v+6);Face(v+4,v+6,v+7);
                for(int i=0;i<4;i++){
                    int a=v+i,b=v+(i+1)%4;
                    Face(a,b,b+4);Face(a,b+4,a+4);
                }
            }
            Pod(default,length,radius,k==Prop?18:16,k==Transport?10:k==Jet?11:12,true);
            float wingY=k==Jet?-.8f:radius*.65f;
            var tail=new Vector3(0,radius*.45f,-length*.39f);
            for(int side=-1;side<=1;side+=2){
                Foil(new Vector3(0,wingY,length*.05f),new Vector3(span*side,0,-Sweep(k)),
                    length*.103f,length*.031f,radius*.16f);
                Foil(tail,tail+new Vector3(span*.36f*side,.15f*radius,-length*.07f),
                    length*.06f,length*.023f,radius*.08f);
                if(k!=Prop)Pod(new Vector3(side*9,wingY-1.15f,1),5,1.25f,10,k==Jet?7:4,false);
                if(k==Transport)Pod(new Vector3(side*15,wingY-1.15f,0),5,1.2f,10,4,false);
            }
            if(k==Prop){
                var hub=new Vector3(0,0,4.1f);
                Pod(new Vector3(0,0,3.55f),1.45f,.48f,12,6,false);
                for(int blade=0;blade<3;blade++){
                    var direction=Quaternion.AngleAxis(120*blade,Vector3.forward)*Vector3.up;
                    Foil(hub,hub+direction*1.14f,.08f,.035f,.065f);
                }
            }
            Foil(tail,tail+new Vector3(0,length*.22f,-length*.09f),length*.08f,length*.028f,radius*.1f);
            var mesh=Blank("Aircraft "+k);
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            return mesh;
        }
    }
}
