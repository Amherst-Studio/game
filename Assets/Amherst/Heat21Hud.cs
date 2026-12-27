using UnityEngine;
using static Amherst.WorldData;

// What Heat21.cs shows and sounds like: the two clue icons under the stars, hollow stars,
// the phone over a caller's head, the dialing, the prompt, and the red circle on the maps.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Texture2D heat21Ring,heat21Phone,heat21Face,heat21Car;
        AudioSource heat21Voice;
        AudioClip heat21Dialing;

        void Heat21ArtStart(){
            var corner=new Vector2[10];
            for(int i=0;i<10;i++){
                float a=i*Mathf.PI/5,r=i%2==0?23:10;
                corner[i]=new Vector2(Mathf.Sin(a)*r,Mathf.Cos(a)*r);
            }
            bool Star(Vector2 p){
                bool inside=false;
                for(int i=0,j=9;i<10;j=i++){
                    var a=corner[i];var b=corner[j];
                    if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                }
                return inside;
            }
            // Points are measured from the middle of a 48 pixel square, y up.
            heat21Ring=Heat21Art(p=>Star(p)&&!Star(p*1.5f));
            heat21Phone=Heat21Art(p=>Mathf.Abs(p.x)<11&&Mathf.Abs(p.y)<20&&!(Mathf.Abs(p.x)<8&&p.y>-12&&p.y<15)&&(p-new Vector2(0,-16)).sqrMagnitude>6);
            // A head with a fringe over a pair of shoulders.
            heat21Face=Heat21Art(p=>(p-new Vector2(0,8)).sqrMagnitude<100&&!(p.y<10&&p.y>7&&Mathf.Abs(p.x)<7)
                ||p.y<-4&&p.y>-20&&Mathf.Abs(p.x)<18-Mathf.Max(0,p.y+11));
            heat21Car=Heat21Art(p=>p.y>-7&&p.y<3&&Mathf.Abs(p.x)<21||p.y>=3&&p.y<13&&Mathf.Abs(p.x)<15-(p.y-3)*.6f&&!(p.y<10&&Mathf.Abs(p.x)>1.5f&&Mathf.Abs(p.x)<9)
                ||(new Vector2(Mathf.Abs(p.x)-12,p.y+8)).sqrMagnitude<30);

            // Three dialing tones and a wait, two seconds round.
            const int rate=22050;
            var samples=new float[rate*2];
            for(int i=0;i<samples.Length;i++){
                float t=(float)i/rate;
                int beat=(int)(t/.22f);
                float part=t-beat*.22f;
                if(beat>2||part>.13f)continue;
                float tone=beat==0?852:697;
                samples[i]=(Mathf.Sin(t*tone*Mathf.PI*2)+Mathf.Sin(t*(beat==0?1477:1209)*Mathf.PI*2))*.22f*Mathf.Min(1,Mathf.Min(part,.13f-part)*200);
            }
            heat21Dialing=AudioClip.Create("Heat21 dialing",samples.Length,1,rate,false);
            heat21Dialing.SetData(samples,0);
            var go=new GameObject("Heat21 phone");
            heat21Voice=go.AddComponent<AudioSource>();
            heat21Voice.clip=heat21Dialing;heat21Voice.loop=true;heat21Voice.playOnAwake=false;
            heat21Voice.spatialBlend=.8f;heat21Voice.minDistance=4;heat21Voice.maxDistance=45;heat21Voice.rolloffMode=AudioRolloffMode.Linear;
        }
        static Texture2D Heat21Art(System.Func<Vector2,bool> inside){
            const int size=48;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                int hit=0;
                for(int s=0;s<4;s++)if(inside(new Vector2(x+.25f+.5f*(s%2)-size*.5f,y+.25f+.5f*(s/2)-size*.5f)))hit++;
                pixels[y*size+x]=new Color32(255,255,255,(byte)(hit*255/4));
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return tex;
        }
        void Heat21ArtDispose(){
            if(heat21Ring)Destroy(heat21Ring);
            if(heat21Phone)Destroy(heat21Phone);
            if(heat21Face)Destroy(heat21Face);
            if(heat21Car)Destroy(heat21Car);
            if(heat21Voice)Destroy(heat21Voice.gameObject);
            if(heat21Dialing)Destroy(heat21Dialing);
        }
        // Each frame, also while paused.
        void Heat21Late(){
            if(!heat21On||heat21Voice==null)return;
            bool sound=Heat21Calling&&!aboard14&&!Valley.Muted&&!Valley.Paused&&street13Outcome==0;
            if(sound){
                int i=heat21Calls[0].on?0:1;
                heat21Voice.transform.position=data.World(heat21Calls[i].map,1.6f);
                heat21Voice.volume=.7f*MixBus.UiVolume;
                if(!heat21Voice.isPlaying)heat21Voice.Play();
            }else if(heat21Voice.isPlaying)heat21Voice.Stop();
        }

        Texture2D Heat21Star(int i)=>i<street13Stars&&Heat21Hollow?heat21Ring:street13Star;
        // x, y: the corner of the box the stars are in (Street13Hud.cs).
        void Heat21Hud(float x,float y){
            if(!Heat21Live)return;
            if(heat21Tracked&&(street13Stars>0||heat21Circle)){
                var dim=new Color(.3f,.32f,.36f,.7f);
                Fill(x+10,y+35,23,23,heat21LookTrue?Milk:dim,heat21Face);
                Fill(x+40,y+35,25,25,heat21CarTrue?Milk:dim,heat21Car);
            }
            if(street13Outcome!=0||cleanFrame)return;
            for(int i=0;i<heat21Calls.Length;i++){
                if(!heat21Calls[i].on)continue;
                var f=Heat21Caller(heat21Calls[i]);
                var head=f!=null&&f.near>=0?folkPool[f.near].head.position+Vector3.up*.45f:
                    data.World(heat21Calls[i].map,(f!=null?f.lift:0)+2.15f);
                var point=lens.WorldToScreenPoint(head);
                if(point.z<=0||point.z>90)continue;
                var p=new Vector2(point.x/scale,H-point.y/scale);
                Circle(p,17,Ink,dot);
                Fill(p.x-11,p.y-12,22,22,Gold,heat21Phone);
                Fill(p.x-16,p.y+19,32,4,Ink);
                Fill(p.x-16,p.y+19,32*Mathf.Clamp01(heat21Calls[i].clock/Heat21CallTime),4,new Color(.95f,.35f,.3f));
            }
            if(heat21Prompt==0)return;
            string key=Pad16.UsingPad?"E":Actions.Label(Cmd.Interact,"E");
            string line=heat21Prompt==1?key+"   TALK THEM OUT OF IT":heat21Give==2?"MASH "+key+"   TO BREAK FREE":"HOLD "+key+"   TO GIVE UP";
            Fill(W*.5f-150,H-162,300,34,Ink);Fill(W*.5f-150,H-162,3,34,Gold);
            Center(Pad16.Text(line),W*.5f-150,H-162,300,34,15,Milk,bold);
            if(heat21Give==0)return;
            float part=Mathf.Clamp01(heat21GiveClock/(heat21Give==1?Heat21GiveHold:Heat21CuffTime));
            Fill(W*.5f-80,H-124,160,5,Ink);
            Fill(W*.5f-80,H-124,160*part,5,heat21Give==1?Mint:new Color(.45f,.66f,1));
        }
        // The circle on the full map (I5aMap.cs).
        void Heat21Map(in Valley.MapView view){
            if(!Heat21CircleOn||aboard14)return;
            var red=new Color(.95f,.25f,.2f,.95f);
            for(int i=0;i<128;i++){
                var p=view.Project(heat21CircleAt+Direction(i*Mathf.PI/64)*Heat21CircleRadius);
                if(view.Inside(p))I5aMark(p,2.6f,red);
            }
            if(!Heat21Patrol(out var cop))return;
            var at=view.Project(cop);
            if(view.Inside(at))I5aDot(at,6,new Color(.25f,.45f,1));
        }
    }

    public sealed partial class Radar15
    {
        void Heat21Marks(Homecoming game,Vector2 player,float heading,float x,float y,float w,float h){
            if(!game.Heat21CircleOn)return;
            for(int i=0;i<64;i++)
                Radar15Mark(game.Heat21CircleCentre+WorldData.Direction(i*Mathf.PI/32)*150,player,heading,x,y,w,h,new Color(.95f,.25f,.2f),1.9f,false);
            if(game.Heat21Patrol(out var cop))Radar15Mark(cop,player,heading,x,y,w,h,new Color(.28f,.48f,1),5f,true);
        }
    }
}
