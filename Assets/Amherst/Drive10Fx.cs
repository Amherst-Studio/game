using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Skid marks, tyre smoke, dust and spray from the real slip of each wheel. Fixed pools:
    // one ring mesh for the marks, one dynamic billboard mesh. -nomarks and -nopuffs.
    public sealed partial class Homecoming
    {
        const int Drive10Quads=3072,Drive10Puffs=220;
        [StructLayout(LayoutKind.Sequential)]
        struct Drive10Vertex { public Vector3 at;public Color32 tint;public Vector2 uv; }
        struct Drive10MarkFade { public float born;public byte start,end; }
        struct Drive10Trail { public Vector3 left,right,at;public float run;public byte strength;public bool live; }
        struct Drive10Puff { public Vector3 at,velocity;public float life,span,size,alpha; }
        Drive10Vertex[] drive10Verts;
        Mesh drive10Marks,drive10Cards;
        Texture2D drive10Tread,drive10Smoke;
        Material drive10Skid,drive10Ink;
        readonly Drive10MarkFade[] drive10Fades=new Drive10MarkFade[Drive10Quads];
        readonly Drive10Trail[] drive10Trails=new Drive10Trail[4];
        readonly Drive10Puff[] drive10Bits=new Drive10Puff[3*Drive10Puffs];
        readonly Drive10Vertex[] drive10Sprites=new Drive10Vertex[3*Drive10Puffs*4];
        readonly int[] drive10NextPuff=new int[3];
        readonly float[] drive10Owed=new float[12];
        int drive10Head,drive10Laid,drive10Seed,drive10Alive;
        bool drive10FxBuilt,drive10FxFailed;
        long drive10LateTicks,drive10LateWorst;int drive10LateCount;

        bool Drive10FxReady(){
            if(drive10FxBuilt)return !drive10FxFailed;
            drive10FxBuilt=true;
            drive10Skid=Valley.NewMaterial("Drive10Skid");
            drive10Ink=Valley.NewMaterial("Drive10Puff");
            if(!drive10Skid||!drive10Ink||!drive10Skid.shader.isSupported||!drive10Ink.shader.isSupported){
                UnityEngine.Debug.LogWarning("AMHERST drive10 effects missing their shaders");drive10FxFailed=true;return false;
            }
            drive10Skid.SetTexture("_BaseMap",drive10Tread=Drive10Mask(true));
            drive10Ink.SetTexture("_BaseMap",drive10Smoke=Drive10Mask(false));
            drive10Verts=new Drive10Vertex[Drive10Quads*4];
            drive10Marks=Drive10Mesh("Skid marks",Drive10Quads);
            drive10Cards=Drive10Mesh("Smoke, dust and spray",3*Drive10Puffs);
            return true;
        }
        // Bake the cross-section and grain once. The ribbon repeats every four metres.
        static Texture2D Drive10Mask(bool tread){
            const int size=128;
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                name=tread?"Tyre tread":"Puff falloff",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            if(tread)map.wrapModeV=TextureWrapMode.Repeat;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=(x+.5f)/size,v=(y+.5f)/size,a,lit=1;
                if(tread){
                    float edge=Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)/.16f);
                    float groove=1-.45f*Mathf.SmoothStep(0,1,(Mathf.Cos(u*25.13f)-.55f)/.35f);
                    float grain=.72f+.55f*Valley.Hash01((int)(u*14),(int)(v*88));
                    a=edge*groove*grain*.92f;
                }else{
                    u=u*2-1;v=v*2-1;
                    float lump=.65f*Mathf.PerlinNoise(7+u*2.3f,7+v*2.3f)+.35f*Mathf.PerlinNoise(14+u*5.1f,14+v*5.1f);
                    float edge=Mathf.Clamp01((1-Mathf.Sqrt(u*u+v*v))*1.5f);
                    a=edge*edge*(lump*1.5f+.15f);
                    lit=.86f+.24f*lump+.1f*v;
                }
                pixels[y*size+x]=new Color(lit,lit,lit,Mathf.Clamp01(a));
            }
            map.SetPixels32(pixels);map.Apply(true,true);
            return map;
        }
        static Mesh Drive10Mesh(string name,int capacity){
            var mesh=new Mesh{name=name};
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(capacity*4,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
            var index=new int[capacity*6];
            for(int q=0;q<capacity;q++){
                int v=q*4,n=q*6;
                index[n]=v;index[n+1]=v+2;index[n+2]=v+1;index[n+3]=v+1;index[n+4]=v+2;index[n+5]=v+3;
            }
            mesh.SetIndexBufferParams(index.Length,IndexFormat.UInt32);
            mesh.SetIndexBufferData(index,0,0,index.Length);
            mesh.subMeshCount=1;
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*90000);
            return mesh;
        }
        // Lays a ribbon behind each sliding wheel. Called at the physics rate; a quad every 30 cm.
        void Drive10Mark(){
            if(Valley.Off("marks")||!Drive10FxReady())return;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                ref var trail=ref drive10Trails[i];
                float strength=0;
                Color32 tint=default;
                if(w.grounded){
                    bool soft=w.surface!=Drive10Surface.Asphalt;
                    float speedOver=Mathf.Abs(w.vx)+Mathf.Abs(w.vy);
                    float slid=Mathf.Clamp01((w.slideSpeed-1.4f)/5)*Mathf.Clamp01(w.load/2500);
                    if(w.surface==Drive10Surface.Asphalt){strength=slid*(1-.7f*drive10Wetness);tint=new Color32(38,37,40,255);}
                    else if(w.surface==Drive10Surface.Grass){strength=Mathf.Max(slid*1.4f,speedOver>2?.16f:0);tint=new Color32(96,66,40,255);}
                    else if(w.surface==Drive10Surface.Mud){strength=Mathf.Max(slid*1.6f,speedOver>1?.3f:0);tint=new Color32(62,44,28,255);}
                    else {strength=Mathf.Max(slid,speedOver>2?.14f:0);tint=new Color32(140,122,100,255);}
                    if(!soft&&strength<.06f)strength=0;
                }
                if(strength<=0){trail.live=false;Marks18.Lift(i);continue;}
                var at=w.point+w.normal*.012f;
                var side=w.right*.115f;
                // Across the direction of travel, so a sideways slide lays a broad band.
                var travel=chassis.GetPointVelocity(w.point);travel=Vector3.ProjectOnPlane(travel,w.normal);
                if(travel.sqrMagnitude>1){
                    var across=Vector3.Cross(w.normal,travel.normalized);
                    float wide=Mathf.Lerp(.115f,.19f,1-Mathf.Abs(Vector3.Dot(travel.normalized,w.forward)));
                    side=across*(Vector3.Dot(across,w.right)<0?-wide:wide);
                }
                if(Marks18.Live){
                    trail.live=false;
                    Marks18.Slide(i,w.point,w.normal,side.magnitude,w.surface==Drive10Surface.Asphalt?0:w.surface==Drive10Surface.Grass?1:2,strength);
                    continue;
                }
                byte alpha=(byte)(255*Mathf.Clamp01(strength));
                if(!trail.live||(at-trail.at).sqrMagnitude>4){
                    trail.live=true;trail.at=at;trail.left=at-side;trail.right=at+side;trail.strength=0;trail.run=0;
                    continue;
                }
                float far=(at-trail.at).magnitude;
                if(far<.3f)continue;
                int v=drive10Head*4;
                float born=Valley.Time,run=trail.run+far;
                drive10Fades[drive10Head]=new Drive10MarkFade{born=born,start=trail.strength,end=alpha};
                Vector3 left=at-side,right=at+side;
                drive10Verts[v]=new Drive10Vertex{at=trail.left,tint=tint,uv=new Vector2(0,trail.run*.25f)};
                drive10Verts[v+1]=new Drive10Vertex{at=trail.right,tint=tint,uv=new Vector2(1,trail.run*.25f)};
                drive10Verts[v+2]=new Drive10Vertex{at=left,tint=tint,uv=new Vector2(0,run*.25f)};
                drive10Verts[v+3]=new Drive10Vertex{at=right,tint=tint,uv=new Vector2(1,run*.25f)};
                trail.at=at;trail.left=left;trail.right=right;trail.strength=alpha;trail.run=run;
                drive10Head=(drive10Head+1)%Drive10Quads;
                drive10Laid++;
            }
        }
        float Drive10Random()=>Valley.Hash01(++drive10Seed,41);
        void Drive10Emit(int kind,int wheel,float rate,float dt,Vector3 at,Vector3 velocity,float size,float life,float alpha){
            int slot=kind*4+wheel;
            drive10Owed[slot]=Mathf.Min(drive10Owed[slot]+rate*dt,3);
            while(drive10Owed[slot]>=1){
                drive10Owed[slot]-=1;
                var scatter=new Vector3(Drive10Random()-.5f,Drive10Random()*.6f,Drive10Random()-.5f);
                if(OnSpray18){kitSpray18.Tyre(kind,at+scatter*.2f,velocity+scatter*1.3f,size*(.7f+.6f*Drive10Random()),life,alpha);continue;}
                int i=kind*Drive10Puffs+(drive10NextPuff[kind]=(drive10NextPuff[kind]+1)%Drive10Puffs);
                drive10Bits[i]=new Drive10Puff{at=at+scatter*.2f,velocity=velocity+scatter*1.3f,life=life,span=life,
                    size=size*(.7f+.6f*Drive10Random()),alpha=alpha};
            }
        }
        void Drive10Late(float dt){
            if(!Drive10On||Valley.Classic||tires[0]==null)return;
            long began=Stopwatch.GetTimestamp();
            bool live=motoring&&!walking;
            // The sound and the other systems read the real slip.
            if(live)for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                float quiet=Mathf.Clamp01((w.slideSpeed-1)/1.2f);    // no squeal from a tyre that barely moves
                Valley.WheelSlipForward[i]=w.slip.x*quiet;Valley.WheelSlipSide[i]=w.slip.y*quiet;
                Valley.WheelSlip[i]=Mathf.Sqrt(w.slip.x*w.slip.x+w.slip.y*w.slip.y)*quiet;
            }else for(int i=0;i<4;i++)drive10Trails[i].live=false;
            if(Drive10FxReady()){
                if(live&&dt>0&&!Valley.Off("puffs"))Drive10Sources(dt);
                Drive10Draw(dt);
            }
            long spent=Stopwatch.GetTimestamp()-began;
            drive10LateTicks+=spent;drive10LateCount++;if(drive10LateCount>30&&spent>drive10LateWorst)drive10LateWorst=spent;
        }
        void Drive10Sources(float dt){
            var carried=chassis.linearVelocity;
            float v=carried.magnitude;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                var at=w.point+w.normal*.18f;
                float spin=w.omega*tires[i].radius-w.vx;
                // Spun-up rubber is thrown back, a sliding tyre's smoke stays behind it.
                var thrown=carried*.12f-w.forward*Mathf.Clamp(spin,-6,6)*.25f+Vector3.up*.5f;
                if(w.surface==Drive10Surface.Asphalt){
                    float heat=Mathf.Clamp01((w.power-9000)/30000)*(1-drive10Wetness);
                    if(heat>0)Drive10Emit(0,i,12+30*heat,dt,at,thrown,.3f+.2f*heat,1.1f+heat,.16f+.2f*heat);
                    if(drive10Wetness>.3f&&v>7&&i>=2)
                        Drive10Emit(2,i,Mathf.Min(34,v*1.4f),dt,at-w.forward*.35f,carried*.45f+Vector3.up*(.6f+v*.04f),.22f,.55f,.2f*drive10Wetness);
                }else if(w.surface!=Drive10Surface.Mud){          // mud raises no dust (Rally21Drive throws clods)
                    float stir=Mathf.Clamp01((v-3)/15)+Mathf.Clamp01((w.slideSpeed-1)/5);
                    float dry=1-.85f*drive10Wetness;
                    if(stir>.05f)Drive10Emit(1,i,(w.surface==Drive10Surface.Grass?5:16)*stir,dt,at,thrown+carried*.15f,.35f,1.2f,
                        (w.surface==Drive10Surface.Grass?.18f:.34f)*dry);
                }
            }
        }
        static void Drive10Upload(Mesh mesh,Material ink,Drive10Vertex[] verts,int count,Bounds bounds){
            if(count==0)return;
            const MeshUpdateFlags keep=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertexBufferData(verts,0,0,count*4,0,keep);
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,count*6){vertexCount=count*4,bounds=bounds},keep);
            var rp=new RenderParams(ink){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,worldBounds=bounds};
            Graphics.RenderMesh(rp,mesh,0,Matrix4x4.identity);
        }
        void Drive10Draw(float dt){
            var eye=lens.transform.position;
            var bounds=new Bounds(eye,Vector3.one*900);
            float fog=Valley.FogDensity*.6f;
            int marks=Mathf.Min(drive10Laid,Drive10Quads);
            if(!Marks18.Live&&marks>0&&Valley.Time-drive10Fades[(drive10Head+Drive10Quads-1)%Drive10Quads].born<150){
                for(int q=0;q<marks;q++){
                    var fade=drive10Fades[q];
                    int v=q*4;
                    float factor=Mathf.SmoothStep(1,0,(Valley.Time-fade.born-60)/90);
                    if(factor>0)factor*=Mathf.Exp(-Vector3.Distance(eye,drive10Verts[v].at)*fog);
                    drive10Verts[v].tint.a=drive10Verts[v+1].tint.a=(byte)(fade.start*factor);
                    drive10Verts[v+2].tint.a=drive10Verts[v+3].tint.a=(byte)(fade.end*factor);
                }
                Drive10Upload(drive10Marks,drive10Skid,drive10Verts,marks,bounds);
            }
            if(TyreFrameSpray18(dt))return;       // Spray18.cs; the cards below are the old way
            var right=lens.transform.right;
            var up=lens.transform.up;
            float night=Mathf.Clamp01(Valley.Night);
            drive10Alive=0;
            for(int kind=0;kind<3;kind++){
                var tint=kind==0?new Color(.62f,.62f,.64f):kind==1?new Color(.36f,.29f,.2f):new Color(.5f,.56f,.62f);
                tint*=Mathf.Lerp(1,.1f,night);
                for(int k=0;k<Drive10Puffs;k++){
                    ref var bit=ref drive10Bits[kind*Drive10Puffs+k];
                    if(bit.life<=0)continue;
                    bit.life-=dt;
                    if(bit.life<=0)continue;
                    bit.velocity*=Mathf.Exp(-dt*(kind==2?1.2f:2.2f));
                    bit.velocity.y+=(kind==0?1.1f:kind==1?.3f:-5f)*dt;
                    bit.at+=bit.velocity*dt;
                    float age=1-bit.life/bit.span;
                    float size=bit.size*(1+age*(kind==2?1.6f:3.2f));
                    float alpha=bit.alpha*Mathf.Clamp01(age*7)*(1-age)*(1-age*.3f);
                    float distance=Vector3.Distance(eye,bit.at);
                    tint.a=alpha*Mathf.Clamp01((distance-1.2f)*.6f)*Mathf.Exp(-distance*fog);
                    // Vary orientation without disturbing the wheel simulation's random stream.
                    float angle=k*2.4f;
                    var x=(right*Mathf.Cos(angle)+up*Mathf.Sin(angle))*size;
                    var y=(up*Mathf.Cos(angle)-right*Mathf.Sin(angle))*size;
                    int v=drive10Alive++*4;
                    drive10Sprites[v]=new Drive10Vertex{at=bit.at-x-y,tint=tint,uv=Vector2.zero};
                    drive10Sprites[v+1]=new Drive10Vertex{at=bit.at+x-y,tint=tint,uv=Vector2.right};
                    drive10Sprites[v+2]=new Drive10Vertex{at=bit.at-x+y,tint=tint,uv=Vector2.up};
                    drive10Sprites[v+3]=new Drive10Vertex{at=bit.at+x+y,tint=tint,uv=Vector2.one};
                }
            }
            Drive10Upload(drive10Cards,drive10Ink,drive10Sprites,drive10Alive,bounds);
        }
        void Drive10Dispose(){
            if(drive10Marks)Destroy(drive10Marks);
            if(drive10Cards)Destroy(drive10Cards);
            if(drive10Tread)Destroy(drive10Tread);
            if(drive10Smoke)Destroy(drive10Smoke);
            if(drive10Skid)Destroy(drive10Skid);
            if(drive10Ink)Destroy(drive10Ink);
        }
    }
}
