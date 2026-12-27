using UnityEngine;
using Amherst.Net16;

namespace Amherst
{
    // Once in a long while a pedestrian who is knocked down lets out a famous old scream. The host decides, so that
    // everybody near hears the same one; a guest hears it where the host says it happened.
    public sealed partial class Homecoming
    {
        const byte C16Wilhelm20=29;
        const int Wilhelm20Odds=40;
        const float Wilhelm20Rest=600;
        static AudioClip wilhelm20Clip;
        float wilhelm20Next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Wilhelm20Load(){
            wilhelm20Clip=null;
            var request=Resources.LoadAsync<AudioClip>("Audio20/wilhelm");
            request.completed+=_=>wilhelm20Clip=request.asset as AudioClip;
        }

        void Wilhelm20Hit(Vector2 map,float lift,Vector3 push,float speedIn){
            // Car sweeps pass no impulse; punches and relayed punches use 3 m/s. Anything else is a second body
            // falling on somebody, or a guest's copy of a fall that happened elsewhere.
            if(push!=default&&speedIn!=3f)return;
            try{
                var point=data.World(map,lift+1.5f);
                if(coop16Client){
                    // Shared folk already report their knockdown to the host.
                    if(coop16FolkLocal)Wilhelm20Send(point);
                    return;
                }
                Wilhelm20Roll(point);
            }catch(System.Exception e){Debug.LogException(e);}
        }

        void Wilhelm20Send(Vector3 p){
            var w=Coop16Begin16(C16Wilhelm20);
            w.F32(p.x);w.F32(p.y);w.F32(p.z);
            Coop16Send(w);
        }

        void Wilhelm20Hear(int from,Net16Reader r){
            var p=new Vector3(r.F32(-Coop16Edge,Coop16Edge),r.F32(-1000,5000),r.F32(-Coop16Edge,Coop16Edge));
            if(!r.Ok)return;
            if(coop16Client){Wilhelm20Play(p);return;}
            // A guest's own pedestrian, too far from the host to be one of his.
            var g=coop16Guests[from];
            if(g.heard&&(g.map-player).sqrMagnitude>Coop16Full*Coop16Full&&
                (g.map-new Vector2(p.x,-p.z)).sqrMagnitude<100)Wilhelm20Roll(p);
        }

        void Wilhelm20Roll(Vector3 p){
            if(Valley.Time<wilhelm20Next||Random.Range(0,Wilhelm20Odds)!=0)return;
            wilhelm20Next=Valley.Time+Wilhelm20Rest;
            if(coop16On)Wilhelm20Send(p);
            Wilhelm20Play(p);
        }

        static void Wilhelm20Play(Vector3 p){
            if(!wilhelm20Clip||Valley.Muted||Valley.Headless)return;
            var source=new GameObject("Street voice").AddComponent<AudioSource>();
            source.transform.position=p;
            source.spatialBlend=1;source.dopplerLevel=0;
            source.minDistance=6;source.maxDistance=120;
            source.volume=.65f*MixBus.AmbienceVolume;
            source.clip=wilhelm20Clip;
            source.Play();
            Destroy(source.gameObject,wilhelm20Clip.length+.2f);
        }
    }
}
