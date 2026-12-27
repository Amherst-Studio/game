using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The weather clock also drives replay, pause and host splash timing.
        // Publish its live particles as a single world-space snapshot.
        internal sealed class SeasonCards22
        {
            readonly ParticleSystem.Particle[] particles=new ParticleSystem.Particle[768];
            readonly Mesh[] tiles=new Mesh[4];
            ParticleSystem system;
            ParticleSystemRenderer look;
            Material ink;
            Texture2D atlas;
            internal int count;
            internal void Init(){
                ink=Valley.NewMaterial("Drive10Puff");
                atlas=Season22.ParticleMap();
                ink.SetTexture("_BaseMap",atlas);
                var go=new GameObject("Season22 mist, drops, rings and spray");
                system=go.AddComponent<ParticleSystem>();
                system.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                system.useAutoRandomSeed=false;system.randomSeed=2222;
                var main=system.main;
                main.playOnAwake=false;main.startSpeed=0;main.maxParticles=particles.Length;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.startSize3D=true;main.startRotation3D=true;
                main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
                var emission=system.emission;emission.enabled=false;
                var shape=system.shape;shape.enabled=false;
                look=go.GetComponent<ParticleSystemRenderer>();
                look.sharedMaterial=ink;
                look.renderMode=ParticleSystemRenderMode.Mesh;
                look.alignment=ParticleSystemRenderSpace.World;
                look.shadowCastingMode=ShadowCastingMode.Off;look.receiveShadows=false;
                look.lightProbeUsage=LightProbeUsage.Off;look.reflectionProbeUsage=ReflectionProbeUsage.Off;
                look.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                look.renderingLayerMask=LitMesh.Receives;
                look.applyActiveColorSpace=false;
                for(int i=0;i<tiles.Length;i++){
                    float x=(i&1)*.5f+.004f,y=(i>>1)*.5f+.004f;
                    tiles[i]=new Mesh{name="Season22 particle",
                        vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(-.5f,.5f),new Vector3(.5f,.5f)},
                        uv=new[]{new Vector2(x,y),new Vector2(x+.492f,y),new Vector2(x,y+.492f),new Vector2(x+.492f,y+.492f)},
                        triangles=new[]{0,2,1,1,2,3}};
                    tiles[i].RecalculateNormals();
                }
                look.SetMeshes(tiles);
                system.Play(false);
                system.Pause(false);
            }
            internal void Add(int tile,Vector3 at,Vector3 x,Vector3 y,Color32 tint){
                if(count>=particles.Length||tint.a==0||!system)return;
                var normal=Vector3.Cross(x,y);
                // Tiny new rings can have a normal below Vector3.normalized's cutoff.
                float area=normal.magnitude;
                if(area<1e-8f)return;
                ref var p=ref particles[count++];
                p.position=at;p.startColor=tint;
                p.startLifetime=p.remainingLifetime=1;
                p.startSize3D=new Vector3(2*x.magnitude,2*y.magnitude,1);
                p.rotation3D=Quaternion.LookRotation(normal/area,y).eulerAngles;
                p.SetMeshIndex(tile);
            }
            internal void Draw(){
                // Simulation is paused, so keep the bounds with the weather survey.
                look.bounds=new Bounds(Valley.CamPos,Vector3.one*230);
                system.SetParticles(particles,count);
            }
            internal void Dispose(){
                if(system)Destroy(system.gameObject);
                foreach(var tile in tiles)if(tile)Destroy(tile);
                if(atlas)Destroy(atlas);
                if(ink)Destroy(ink);
            }
        }
    }

    public sealed partial class Season22
    {
        const int SurfaceCapacity=3*480;
        internal bool Exhausted=>ground?.Exhausted==true||flying?.Exhausted==true;
        const int Maple=0,Oak=1,Drift=2,Pool=3,Rill=4;
        const int Air=0,Ripple=1,Bead=2,Sheet=3;
        readonly Mesh[] shapes=new Mesh[5];
        Props22 flying,ground;
        bool wetSurface;
        readonly Homecoming.SeasonCards22 cards=new Homecoming.SeasonCards22();
        Texture2D foliage,film;
        Material leafInk,waterInk;
        int rainFinish,smoothness;
        float finish=-1;
        Vector3 right,up;
        Color haze,silver;
        internal int renderers;

        internal void Init(){
            if(Valley.Headless)return;
            leafInk=Valley.NewMaterial("Lit");
            foliage=Paint(false);
            leafInk.SetTexture("_BaseMap",foliage);
            leafInk.SetFloat("_Smoothness",.21f);
            waterInk=Valley.NewMaterial("LitDecal");
            film=Paint(true);
            waterInk.SetTexture("_BaseMap",film);
            rainFinish=Shader.PropertyToID("_Rain9Pool");
            smoothness=Shader.PropertyToID("_Smoothness");
            for(int k=0;k<shapes.Length;k++)shapes[k]=k<Pool?Leaves(k):Decal(k);
            flying=new Props22("Season22 falling leaves",leaves.Length,false);
            ground=new Props22("Season22 kerbs",SurfaceCapacity,false);
            cards.Init();
        }
        internal void Dispose(){
            ground?.Dispose();flying?.Dispose();
            foreach(var shape in shapes)if(shape)Object.Destroy(shape);
            if(leafInk)Object.Destroy(leafInk);
            if(waterInk)Object.Destroy(waterInk);
            if(foliage)Object.Destroy(foliage);
            if(film)Object.Destroy(film);
            cards.Dispose();
        }
        static Texture2D Texture(string name,int n,Color32[] pixels,bool linear){
            var map=new Texture2D(n,n,TextureFormat.RGBA32,true,linear){
                name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2};
            map.SetPixels32(pixels);map.Apply(true,true);
            return map;
        }
        // Four colour families on one sheet. Dark freckling, a cream midrib
        // and fine chevrons pick up the light when a blade turns over.
        static Texture2D Paint(bool wet){
            const int n=128;
            var pixels=new Color32[n*n];
            Color[] autumn={new Color(.89f,.42f,.075f),new Color(.70f,.20f,.066f),
                new Color(.93f,.64f,.13f),new Color(.49f,.245f,.073f)};
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                int k=j*n+i;
                float noise=Mathf.PerlinNoise(11+i*.09f,8+j*.12f);
                if(wet){
                    float x=(i+.5f)/64-1,y=(j+.5f)/64-1;
                    float core=Ease((1-Mathf.Sqrt(x*x+y*y)+.09f*(noise-.5f))*8);
                    float tint=.78f+.22f*noise;
                    pixels[k]=new Color(.18f*tint,.23f*tint,.255f*tint,.52f*core);
                }else{
                    float x=Mathf.Abs((i%64-31.5f)/32),y=(j%64)/64f;
                    float vein=Mathf.Min(x,Mathf.Abs(Mathf.Repeat(y-x*.34f+.08f,.16f)-.08f)*2);
                    var c=autumn[(i>>6)+2*(j>>6)]*(.76f+noise*.4f-.18f*x);
                    c=Color.Lerp(c,new Color(1,.75f,.32f),.55f*Ease(1-vein*36));
                    if(Valley.Hash01(k,2)<.032f)c*=.53f;
                    c.a=1;pixels[k]=c;
                }
            }
            return Texture(wet?"Rain film":"October veins",n,pixels,false);
        }
        internal static Texture2D ParticleMap(){
            const int n=256;
            var pixels=new Color32[n*n];
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float x=((i%128)+.5f)/64-1,y=((j%128)+.5f)/64-1,r=Mathf.Sqrt(x*x+y*y);
                float noise=Mathf.PerlinNoise(17+x*3,31+y*3);
                float edge=Ease((1-r)*1.4f);
                int tile=(i>>7)+2*(j>>7);
                float a=tile==Air?edge*edge*(.24f+noise):
                    tile==Ripple?Ease(1-Mathf.Abs(r-.83f)*22)+.36f*Ease(1-Mathf.Abs(r-.65f)*30):
                    tile==Bead?edge:Ease((1-Mathf.Abs(y))*3)*(.31f+.83f*noise);
                pixels[j*n+i]=new Color(1,1,1,Mathf.Clamp01(a));
            }
            return Texture("Mist, ring, drop and spray",n,pixels,true);
        }

        // One folded lobed blade in the air, or a scattered mat of blades as
        // one instance at the gutter. Local +Z is the length of a drift.
        static Mesh Leaves(int kind){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            int count=kind==Drift?22:1;
            for(int i=0;i<count;i++){
                int family=kind==Drift?i%4:kind;
                float x=.5f*(family&1)+.25f,y=.5f*(family>>1)+.25f;
                float size=kind==Drift?.085f+.09f*Valley.Hash01(i,4):1;
                float turn=kind==Drift?6.28f*Valley.Hash01(i,8):0;
                var mid=kind==Drift?new Vector3((Valley.Hash01(i,9)-.5f)*.27f,.003f+.009f*Valley.Hash01(i,10),
                    (Valley.Hash01(i,11)-.5f)*1.76f):Vector3.zero;
                var rot=Quaternion.Euler(0,turn*Mathf.Rad2Deg,0);
                int start=v.Count;
                v.Add(mid);uv.Add(new Vector2(x,y));
                const int points=20;
                for(int j=0;j<points;j++){
                    float t=j*2*Mathf.PI/points;
                    float len=family%2==0?(j%4==0?.54f:j%2==0?.28f:.39f):(.47f+.047f*Mathf.Cos(t*10));
                    float u=Mathf.Sin(t)*len*(family%2==0?.95f:.63f),w=Mathf.Cos(t)*len;
                    v.Add(mid+rot*new Vector3(u,.105f*Mathf.Abs(u)+.076f*w*w,w)*size);
                    uv.Add(new Vector2(x+.42f*u,y+.42f*w));
                    tri.Add(start);tri.Add(start+1+j);tri.Add(start+1+(j+1)%points);
                }
            }
            return Make("Folded litter",v,uv,tri);
        }
        // Marks18 projects its own decal shader. Keep the lit rain film and its smoothness.
        // A scuffed perimeter keeps the specular lobe inside the waterline.
        static Mesh Decal(int kind){
            var v=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{Vector2.one*.5f};var tri=new List<int>();
            const int count=40;
            for(int i=0;i<count;i++){
                float a=2*Mathf.PI*i/count;
                float r=.91f+.064f*Mathf.Sin(a*5)+.044f*Mathf.Sin(a*9+.3f);
                float x=Mathf.Sin(a)*r,z=Mathf.Cos(a)*r;
                if(kind==Rill)x+=.13f*Mathf.Sin(z*5);
                v.Add(new Vector3(x,0,z));uv.Add(new Vector2(.5f+.5f*x,.5f+.5f*z));
                tri.Add(0);tri.Add(i+1);tri.Add(1+(i+1)%count);
            }
            return Make("Gutter water",v,uv,tri);
        }
        static Mesh Make(string name,List<Vector3> v,List<Vector2> uv,List<int> tri){
            var m=new Mesh{name=name,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);
            m.RecalculateNormals();m.RecalculateTangents();m.UploadMeshData(true);
            return m;
        }
        void BeginDraw(){
            wetSurface=false;
            cards.count=renderers=0;
            var cam=Valley.Cam;
            right=cam?cam.transform.right:Vector3.right;
            up=cam?cam.transform.up:Vector3.up;
            float value=Mathf.Lerp(1,.14f,Valley.Night);
            haze=new Color(.64f,.7f,.74f)*value;
            silver=new Color(.65f,.78f,.91f)*value;
        }
        void Submit(){
            if(ground==null)return;
            if(wetSurface){
                float rain=Shader.GetGlobalFloat(rainFinish);
                if(rain!=finish){
                    finish=rain;
                    waterInk.SetFloat(smoothness,Mathf.Lerp(.81f,.96f,finish/1.6f));
                }
            }
            flying.End();
            cards.Draw();
            if(cards.count>0)renderers++;
        }
        void Stamp(int kind,Vector3 at,Quaternion rot,Vector3 size){
            if(flying==null||size.x<.001f)return;
            flying.Next(shapes[kind],leafInk,Matrix4x4.TRS(at,rot,size));
            renderers++;
        }

        // Placement belongs to the surveyed page. Only the size envelope
        // changes with weather, distance or the initial fade.
        Props22.Slot Surface(int kind,Vector3 at,Quaternion rot){
            var slot=ground.Rent();
            if(slot==null)return null;
            slot.Bind(shapes[kind],kind==Drift?leafInk:waterInk);
            slot.Anchor(at,rot);
            return slot;
        }
        void Attach(ref Site s){
            if(ground==null||s.kerb==default)return;
            var rot=Quaternion.LookRotation(s.along,s.normal);
            s.leafView=Surface(Drift,s.kerb+s.normal*.013f,rot);
            if(s.drop>.003f)s.runView=Surface(Rill,s.kerb+s.normal*.011f,rot);
            if(s.pool!=default)s.poolView=Surface(Pool,s.pool+s.poolUp*.013f,Quaternion.LookRotation(s.poolLong,s.poolUp));
        }
        void Card(int tile,Vector3 at,Vector3 x,Vector3 y,float opacity){
            var colour=tile==Air?haze:silver;
            colour.a=Mathf.Clamp01(opacity);
            cards.Add(tile,at,x,y,colour);
        }
    }
}
