using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Our hoop, ball, swinging net, marker and thud, all made in code.
namespace Amherst
{
    public sealed partial class Hoops21Host
    {
        const int Hoops21Strings=12,Hoops21Knots=3;
        Mesh hoops21HoopMesh,hoops21BallMesh,hoops21NetMesh,hoops21MarkMesh;
        Material hoops21Steel,hoops21White,hoops21Orange,hoops21Hide,hoops21Seam,hoops21Cord,hoops21Paint;
        GameObject hoops21BallView,hoops21Marker;
        readonly Vector3[] hoops21Knots=new Vector3[Hoops21Strings*(Hoops21Knots+1)];
        Vector3[] hoops21Threads,hoops21Offsets;
        int[] hoops21Ends;
        bool hoops21NetDirty;
        float hoops21Swing,hoops21SwingClock,hoops21ThudWait;
        AudioSource hoops21Sound;
        AudioClip hoops21Clip;

        static Material Hoops21Colour(Color c,float smooth){
            var m=Valley.NewMaterial("Lit");
            if(m!=null){m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);m.enableInstancing=true;}
            return m;
        }
        static void Hoops21Box(List<Vector3> v,List<int> t,Vector3 centre,Vector3 size,Quaternion turn){
            for(int face=0;face<6;face++){
                var n=face<2?Vector3.right:face<4?Vector3.up:Vector3.forward;
                if(face%2==1)n=-n;
                var a=new Vector3(n.y,n.z,n.x);var b=Vector3.Cross(n,a);
                int at=v.Count;
                for(int k=0;k<4;k++){
                    var p=(n+a*(k==1||k==2?1:-1)+b*(k>1?1:-1))*.5f;
                    v.Add(centre+turn*Vector3.Scale(p,size));
                }
                t.Add(at);t.Add(at+1);t.Add(at+2);t.Add(at);t.Add(at+2);t.Add(at+3);
            }
        }
        static Mesh Hoops21Mesh(string name,List<Vector3> v,params List<int>[] parts){
            var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name};
            m.SetVertices(v);m.subMeshCount=parts.Length;
            for(int i=0;i<parts.Length;i++)m.SetTriangles(parts[i],i);
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }

        void Hoops21ArtStart(){
            hoops21Steel=Hoops21Colour(new Color(.14f,.16f,.17f),.4f);
            hoops21White=Hoops21Colour(new Color(.82f,.83f,.79f),.55f);
            hoops21Orange=Hoops21Colour(new Color(.78f,.24f,.07f),.45f);
            hoops21Hide=Hoops21Colour(new Color(.66f,.27f,.06f),.2f);
            hoops21Seam=Hoops21Colour(new Color(.08f,.05f,.04f),.2f);
            hoops21Cord=Hoops21Colour(new Color(.9f,.89f,.83f),.2f);
            hoops21Paint=Hoops21Colour(new Color(.2f,.85f,.75f),.3f);

            var v=new List<Vector3>();var t=new List<int>();
            Hoops21Weave(v,t);

            // The hoop: origin at the middle of the ring, +Z from the pole out over the court.
            v=new List<Vector3>();
            var steel=new List<int>();var white=new List<int>();var orange=new List<int>();
            Hoops21Box(v,steel,new Vector3(0,-1.35f,-1.25f),new Vector3(.12f,3.6f,.12f),Quaternion.identity);
            Hoops21Box(v,steel,new Vector3(0,.38f,-.84f),new Vector3(.09f,.09f,.82f),Quaternion.identity);
            Hoops21Box(v,steel,new Vector3(0,.02f,-.82f),new Vector3(.05f,.05f,.99f),Quaternion.Euler(-32,0,0));
            Hoops21Box(v,white,new Vector3(0,.38f,-.41f),new Vector3(1.8f,1.05f,.05f),Quaternion.identity);
            for(int s=-1;s<=1;s+=2){
                Hoops21Box(v,orange,new Vector3(0,.22f+.22f*s,-.382f),new Vector3(.62f,.04f,.01f),Quaternion.identity);
                Hoops21Box(v,orange,new Vector3(.29f*s,.22f,-.382f),new Vector3(.04f,.48f,.01f),Quaternion.identity);
                Hoops21Box(v,steel,new Vector3(0,.38f+.525f*s,-.41f),new Vector3(1.83f,.04f,.07f),Quaternion.identity);
                Hoops21Box(v,steel,new Vector3(.9f*s,.38f,-.41f),new Vector3(.04f,1.05f,.07f),Quaternion.identity);
            }
            Hoops21Box(v,orange,new Vector3(0,0,-.31f),new Vector3(.16f,.05f,.16f),Quaternion.identity);
            const int sides=28;
            for(int i=0;i<sides;i++){
                float a=(i+.5f)*360f/sides;
                var turn=Quaternion.Euler(0,a,0);
                Hoops21Box(v,orange,turn*new Vector3(0,0,Hoops21Ring+.009f),new Vector3(2*Mathf.PI*Hoops21Ring/sides+.012f,.018f,.018f),turn);
            }
            hoops21HoopMesh=Hoops21Mesh("hoops21 hoop",v,steel,white,orange);

            v=new List<Vector3>();var hide=new List<int>();var seam=new List<int>();
            const int around=20,up=14;
            for(int y=0;y<=up;y++)for(int x=0;x<=around;x++){
                float a=x*Mathf.PI*2/around,b=y*Mathf.PI/up;
                v.Add(new Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a))*Hoops21Radius);
            }
            for(int y=0;y<up;y++)for(int x=0;x<around;x++){
                int a=y*(around+1)+x,b=a+around+1;
                hide.Add(a);hide.Add(a+1);hide.Add(b);hide.Add(a+1);hide.Add(b+1);hide.Add(b);
            }
            const int bits=24;
            for(int ring=0;ring<3;ring++){
                var tilt=ring==0?Quaternion.identity:ring==1?Quaternion.Euler(90,0,0):Quaternion.Euler(0,0,90);
                for(int i=0;i<bits;i++){
                    var turn=tilt*Quaternion.Euler(0,(i+.5f)*360f/bits,0);
                    Hoops21Box(v,seam,turn*new Vector3(0,0,Hoops21Radius),new Vector3(2*Mathf.PI*Hoops21Radius/bits+.002f,.006f,.004f),turn);
                }
            }
            hoops21BallMesh=Hoops21Mesh("hoops21 ball",v,hide,seam);

            v=new List<Vector3>();t=new List<int>();
            for(int i=0;i<24;i++){
                var turn=Quaternion.Euler(0,i*15,0);
                Hoops21Box(v,t,turn*new Vector3(0,0,.55f),new Vector3(.11f,.01f,.07f),turn);
            }
            hoops21MarkMesh=Hoops21Mesh("hoops21 marker",v,t);

            hoops21BallView=Hoops21View(hoops21BallMesh,hoops21Hide,hoops21Seam);
            hoops21Marker=Hoops21View(hoops21MarkMesh,hoops21Paint);
            foreach(var place in hoops21Places){
                place.ball=Hoops21View(hoops21BallMesh,hoops21Hide,hoops21Seam);
                if(!place.made)continue;
                place.hoop=Hoops21View(hoops21HoopMesh,hoops21Steel,hoops21White,hoops21Orange);
                place.net=Hoops21View(hoops21NetMesh,hoops21Cord);
                place.net.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            }

            // A short rubbery thud.
            const int rate=22050;
            var samples=new float[rate/8];
            for(int i=0;i<samples.Length;i++){
                float s=i/(float)rate;
                samples[i]=Mathf.Sin(2*Mathf.PI*(95*s-160*s*s))*Mathf.Exp(-s*38)*.9f;
            }
            hoops21Clip=AudioClip.Create("hoops21 thud",samples.Length,1,rate,false);
            hoops21Clip.SetData(samples,0);
            var go=new GameObject("hoops21 sound");
            go.transform.SetParent(transform,false);
            hoops21Sound=go.AddComponent<AudioSource>();
            hoops21Sound.playOnAwake=false;hoops21Sound.spatialBlend=1;hoops21Sound.rolloffMode=AudioRolloffMode.Linear;
            hoops21Sound.minDistance=3;hoops21Sound.maxDistance=35;hoops21Sound.dopplerLevel=0;
        }
        void Hoops21ArtDispose(){
            if(hoops21HoopMesh)Destroy(hoops21HoopMesh);
            if(hoops21BallMesh)Destroy(hoops21BallMesh);
            if(hoops21NetMesh)Destroy(hoops21NetMesh);
            if(hoops21MarkMesh)Destroy(hoops21MarkMesh);
            if(hoops21Steel)Destroy(hoops21Steel);
            if(hoops21White)Destroy(hoops21White);
            if(hoops21Orange)Destroy(hoops21Orange);
            if(hoops21Hide)Destroy(hoops21Hide);
            if(hoops21Seam)Destroy(hoops21Seam);
            if(hoops21Cord)Destroy(hoops21Cord);
            if(hoops21Paint)Destroy(hoops21Paint);
            if(hoops21Clip)Destroy(hoops21Clip);
        }

        void Hoops21Thud(Vector3 at,float speed){
            if(Valley.Muted||hoops21Sound==null||Time.unscaledTime<hoops21ThudWait)return;
            hoops21ThudWait=Time.unscaledTime+.09f;
            hoops21Sound.transform.position=at;
            hoops21Sound.PlayOneShot(hoops21Clip,Mathf.Clamp01(speed/6));
        }
        void Hoops21NetKick(float strength){hoops21Swing=Mathf.Max(hoops21Swing,strength);}
        void Hoops21NetTick(float dt){
            if(hoops21Swing<=0)return;
            hoops21NetDirty=true;
            hoops21SwingClock+=dt;
            hoops21Swing=Mathf.MoveTowards(hoops21Swing,0,dt*(.25f+hoops21Swing*.9f));
        }
        Vector3 Hoops21Knot(int string_,int level){
            float a=(string_+level*.5f)*Mathf.PI*2/Hoops21Strings;
            float drop=level/(float)Hoops21Knots;
            float r=Mathf.Lerp(Hoops21Ring,.13f,drop)+Mathf.Sin(hoops21SwingClock*17+string_*1.7f)*.02f*hoops21Swing*drop;
            var sway=new Vector3(Mathf.Sin(hoops21SwingClock*9.5f),0,Mathf.Cos(hoops21SwingClock*7.3f))*(.07f*hoops21Swing*drop);
            return new Vector3(Mathf.Cos(a)*r,-.4f*drop-.05f*hoops21Swing*drop,Mathf.Sin(a)*r)+sway;
        }
        // All 72 cords share one mesh. Bind each corner to its nearest knot once.
        void Hoops21Weave(List<Vector3> v,List<int> t){
            hoops21Ends=new int[Hoops21Strings*Hoops21Knots*2*24];
            Hoops21Tie();
            for(int level=0;level<Hoops21Knots;level++)for(int i=0;i<Hoops21Strings;i++){
                int from=level*Hoops21Strings+i;
                for(int k=0;k<2;k++){
                    int to=(level+1)*Hoops21Strings+(i+Hoops21Strings-k)%Hoops21Strings;
                    var a=hoops21Knots[from];var b=hoops21Knots[to];
                    int start=v.Count;
                    Hoops21Box(v,t,(a+b)*.5f,new Vector3(.006f,.006f,(b-a).magnitude),Quaternion.LookRotation(b-a));
                    for(int j=start;j<v.Count;j++)hoops21Ends[j]=(v[j]-a).sqrMagnitude<(v[j]-b).sqrMagnitude?from:to;
                }
            }
            hoops21NetMesh=Hoops21Mesh("hoops21 net",v,t);
            hoops21NetMesh.MarkDynamic();
            hoops21NetMesh.bounds=new Bounds(Vector3.down*.22f,new Vector3(.8f,.55f,.8f));
            hoops21Threads=v.ToArray();hoops21Offsets=v.ToArray();
            for(int i=0;i<v.Count;i++)hoops21Offsets[i]-=hoops21Knots[hoops21Ends[i]];
        }
        void Hoops21Tie(){
            for(int l=0;l<=Hoops21Knots;l++)for(int i=0;i<Hoops21Strings;i++)
                hoops21Knots[l*Hoops21Strings+i]=Hoops21Knot(i,l);
        }
        void Hoops21MoveNet(){
            Hoops21Tie();
            for(int i=0;i<hoops21Threads.Length;i++)hoops21Threads[i]=hoops21Knots[hoops21Ends[i]]+hoops21Offsets[i];
            hoops21NetMesh.SetVertices(hoops21Threads,0,hoops21Threads.Length,MeshUpdateFlags.DontRecalculateBounds);
            hoops21NetDirty=false;
        }

        GameObject Hoops21View(Mesh mesh,params Material[] materials){
            var go=new GameObject(mesh.name);
            go.SetActive(false);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var view=go.AddComponent<MeshRenderer>();
            view.sharedMaterials=materials;
            if(mesh!=hoops21HoopMesh)view.Unbounced();
            return go;
        }
        static void Hoops21Show(GameObject go,bool show){
            if(go.activeSelf!=show)go.SetActive(show);
        }
        static void Hoops21HidePlace(Hoops21Place p){
            Hoops21Show(p.ball,false);
            if(p.made){Hoops21Show(p.hoop,false);Hoops21Show(p.net,false);}
            p.visible=false;
        }
        void Hoops21HideArt(){
            Hoops21Show(hoops21BallView,false);Hoops21Show(hoops21Marker,false);
            foreach(var p in hoops21Places)if(p.visible)Hoops21HidePlace(p);
        }
        void Hoops21Draw(){
            var me=hoops21Game.Events16Player;
            for(int i=0;i<hoops21Places.Length;i++){
                var p=hoops21Places[i];
                if(p.state!=1)continue;
                float d=(p.home-me).sqrMagnitude;
                if(d>(p.made?220*220:90*90)||!hoops21Game.Events16Resident(p.home)){
                    if(p.visible)Hoops21HidePlace(p);
                    continue;
                }
                if(!p.visible){
                    p.visible=true;
                    p.ball.transform.position=Hoops21World(p.home,hoops21Game.Hoops21Ground(p.home)+Hoops21Radius);
                    if(p.made){
                        var r=p.rims[0];
                        var centre=Hoops21World(r.map,r.y);
                        p.hoop.transform.SetPositionAndRotation(centre,Quaternion.LookRotation(new Vector3(r.dir.x,0,-r.dir.y)));
                        p.net.transform.position=centre;
                        Hoops21Show(p.hoop,true);
                    }
                }
                Hoops21Show(p.ball,i!=hoops21At&&d<90*90);
                if(!p.made)continue;
                bool near=(p.rims[0].map-me).sqrMagnitude<=60*60;
                Hoops21Show(p.net,near);
                if(near&&hoops21NetDirty)Hoops21MoveNet();
            }
            bool live=hoops21At>=0&&hoops21Body!=null;
            Hoops21Show(hoops21BallView,live);
            if(live){
                hoops21BallObject.transform.GetPositionAndRotation(out var at,out var rotation);
                hoops21BallView.transform.SetPositionAndRotation(at,rotation);
            }
            bool marker=hoops21GameOn&&(hoops21Mode==Hoops21Mode.World||hoops21Turn==Hoops21Side.YouMatch);
            Hoops21Show(hoops21Marker,marker);
            if(marker)hoops21Marker.transform.position=Hoops21World(hoops21Mark,hoops21Game.Hoops21Ground(hoops21Mark)+.03f);
        }
    }
}
