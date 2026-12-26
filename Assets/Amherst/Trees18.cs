using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Street trees as ordinary Unity prefabs: MeshRenderers under a LOD Group (Assets/Resources/Trees18). Unity picks
    // the level, fades between levels, culls and casts the shadows. Off with -notrees18.
    public sealed partial class Neighborhood
    {
        const float Reach18=300,Keep18=440;
        GameObject[] street18;
        readonly Dictionary<Vector2,GameObject> stand18=new Dictionary<Vector2,GameObject>(512);
        readonly List<Vector2> gone18=new List<Vector2>();
        int made18Frame=-1,made18;float sweep18;
        Transform root18;
        // True when a prefab stands there, so nothing else has to draw this tree.
        bool Street18(in Tree tree,int k,float range){
            if(k<Models13)return false;
            if(street18==null){
                street18=new GameObject[Valley.Off("trees18")?0:3];
                for(int i=0;i<street18.Length;i++){
                    street18[i]=Resources.Load<GameObject>("Trees18/StreetTree"+(i==0?"Gold":i==1?"Amber":"Green"));
                    if(!street18[i]){Debug.LogWarning("AMHERST trees18: no prefab");street18=new GameObject[0];break;}
                }
                if(street18.Length>0){root18=new GameObject("Street trees").transform;}
            }
            if(street18.Length==0)return false;
            var m=tree.pose;var at=new Vector2(m.m03,m.m23);
            if(stand18.ContainsKey(at))return true;
            if(range>Reach18*Reach18)return false;
            if(made18Frame!=Time.frameCount){made18Frame=Time.frameCount;made18=0;}
            if(made18++>=(Time.timeSinceLevelLoad<20?40:2))return false;
            float h=Valley.Hash01(at.x,at.y,1801),turn=Valley.Hash01(at.x,at.y,1802);
            float tall=Canopy.Heights[tree.species]*Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            var go=Instantiate(street18[h<.45f?0:h<.8f?1:2],new Vector3(m.m03,m.m13,m.m23),Quaternion.Euler(0,turn*360,0),root18);
            go.transform.localScale=Vector3.one*Mathf.Clamp(tall/12f,.6f,1.35f);
            stand18.Add(at,go);
            if(Valley.Testing&&stand18.Count%25==1)Debug.Log($"AMHERST trees18 {stand18.Count} stand, last {at.x:F0},{-at.y:F0} {tall:F1} m");
            return true;
        }
        void Street18Sweep(Vector3 eye){
            if(stand18.Count==0||Time.unscaledTime<sweep18)return;
            sweep18=Time.unscaledTime+2;gone18.Clear();
            foreach(var s in stand18){float x=s.Key.x-eye.x,z=s.Key.y-eye.z;if(x*x+z*z>Keep18*Keep18)gone18.Add(s.Key);}
            foreach(var at in gone18){Destroy(stand18[at]);stand18.Remove(at);}
        }
    }
}
