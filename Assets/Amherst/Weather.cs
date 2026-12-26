using UnityEngine;
using UnityEngine.Rendering;
namespace Amherst {
    public sealed partial class Homecoming {
        readonly string[] conditions={"Fair","Overcast","Rain","Valley fog"};
        int weather;
        WeatherCurtain drops;
        float rain;
        void InitWeather(){
            drops=new WeatherCurtain();
            InitSpray18();
        }
        void ChangeWeather(int n){
            weather=Mathf.Clamp(n,0,3);
            LightingPreset();
            Tell(conditions[weather]+"    /    Y   Weather     T   Time of day",2.6f);
        }
        void Climate(float dt){
            rain=Mathf.MoveTowards(rain,weather==2?1:0,dt*.66f);
            town.Rain(testing && strollWetOnly ? 1f : rain);
            if(rooms19Room!=null)return;     // no rain falls indoors (Rooms19Walk.cs)
            Rooms19RainFrame=Time.frameCount;
            if(RainSpray18(dt))return;       // Spray18.cs; the curtain below is the old way
            if(rain>0)drops.Draw(lens,rain,dt,data.shelter);
        }
        // A moving volume of wind-driven rain. Each drop has a fixed world-space
        // path, a depth-tested surface and a finite streak length. Wrap only
        // outside the visible range so turning the camera doesn't reset the rain.
        sealed class WeatherCurtain {
            const int Count=4608;
            readonly Mesh mesh=new Mesh{name="Pioneer Valley · shower"};
            readonly Material glass=new Material(Resources.Load<Material>("Fx/Shower"));
            readonly Vector3[] points=new Vector3[Count*3],seeds=new Vector3[Count];
            readonly Color32[] tint=new Color32[Count*3];
            float seconds;
            public WeatherCurtain(){
                var random=new System.Random(748513);
                var idx=new int[Count*3];var uv=new Vector2[Count*3];
                for(int i=0;i<Count;i++){
                    seeds[i]=new Vector3((float)random.NextDouble()*34,(float)random.NextDouble()*14,(float)random.NextDouble()*34);
                    int k=i*3;idx[k]=k;idx[k+1]=k+1;idx[k+2]=k+2;
                    uv[k]=Vector2.zero;uv[k+1]=Vector2.right;uv[k+2]=new Vector2(.5f,1);
                }
                mesh.MarkDynamic();mesh.vertices=points;mesh.triangles=idx;mesh.uv=uv;
                mesh.bounds=new Bounds(Vector3.zero,new Vector3(40,20,40));
            }
            public void Dispose(){Object.Destroy(mesh);Object.Destroy(glass);}
            public void Draw(Camera camera,float wet,float dt,SolarShelter shelter){
                seconds+=dt;
                var eye=camera.transform.position;
                shelter.Near(eye);
                var right=camera.transform.right;
                float drift=1.6f*seconds+.34f*Mathf.Sin(seconds*.67f);
                for(int i=0;i<Count;i++){
                    var v=seeds[i]-eye;
                    v.x=Mathf.Repeat(v.x+drift,34)-17;
                    v.y=Mathf.Repeat(v.y-seconds*(8.25f+(i%5)*.76f),14)-7;
                    v.z=Mathf.Repeat(v.z+seconds*.47f,34)-17;
                    if(shelter.Dry(eye+v)){
                        points[i*3]=points[i*3+1]=points[i*3+2]=Vector3.zero;
                        continue;
                    }
                    float distance=v.magnitude;
                    float fade=NightRig.Ramp(.85f,3,distance)*(1-NightRig.Ramp(10,17,distance));
                    tint[i*3]=tint[i*3+1]=tint[i*3+2]=new Color32(255,255,255,(byte)(255*fade));
                    var side=right*(.008f+.00065f*distance);
                    var tail=new Vector3(-.034f,.212f,-.009f)*(.67f+.092f*(i%7));
                    int k=i*3;points[k]=v-side;points[k+1]=v+side;points[k+2]=v+tail;
                }
                mesh.vertices=points;
                mesh.colors32=tint;
                bool boost=!Valley.Off("wetstreets");
                float night=Valley.Night;
                Color color=new Color(.61f,.73f,.88f)*Mathf.Lerp(1,boost?.3f:.13f,night);
                color.a=wet*Mathf.Lerp(.65f,.42f,night)*(boost?1.7f:1);
                glass.SetColor("_BaseColor",color.gamma);
                var args=new RenderParams(glass){camera=camera,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
                Graphics.RenderMesh(args,mesh,0,Matrix4x4.Translate(eye));
            }
        }
    }
}
