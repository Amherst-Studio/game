using UnityEngine;
namespace Amherst {
    public sealed partial class Neighborhood {
        // Estimate the local reflection from the same visible tree placements
        // as the street. No extra camera, cubemap rendering or probe refresh.
        public void ReflectedCanopy(Vector3 car,Vector4[] points){
            int count=0;float far=36*36;
            foreach(var b in active.Values){
                var c=WorldData.Origin(b.tile.cell)+Vector2.one*72;
                if(Mathf.Abs(c.x-car.x)>110||Mathf.Abs(c.y+car.z)>110)continue;
                foreach(var entry in b.grove){
                    var m=entry.pose;
                    int species=entry.species;
                    if(entry.brushRange>0)continue;
                    Vector3 root=m.GetColumn(3);
                    var t=root-car;
                    float d=t.x*t.x+t.z*t.z;
                    if(d>=far)continue;
                    float h=Canopy.Heights[species]*m.m11;
                    var tree=new Vector4(t.x,t.y+.725f*h,t.z,Mathf.Min(h*.365f,(species>=15?3.19f:5.15f)*Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20)));
                    if(count<points.Length)points[count++]=tree;
                    else{
                        int k=0;float score=0;
                        for(int j=0;j<points.Length;j++){
                            float q=points[j].x*points[j].x+points[j].z*points[j].z;
                            if(q>score){score=q;k=j;}
                        }
                        if(score>d)points[k]=tree;
                        far=score;
                    }
                }
            }
            while(count<points.Length)points[count++]=Vector4.zero;
        }
    }
    public sealed partial class Homecoming {
        readonly Vector4[] crownsInGlass=new Vector4[24];
        Material windshield;
        Vector3 reflectionOrigin=new Vector3(-100000,0,0);
        int reflectionTileCount=-1;
        float glassWet=-1;
        void CabinSky(){
            if(!windshield)return;
            windshield.SetTexture("_SkyLayer",sky.hdriSky.value);
            windshield.SetFloat("_Grey",weather==0?0:1);
            windshield.SetFloat("_Mist",weather==3?1:weather==2?.31f:0);
            windshield.SetFloat("_Evening",clearDay?0:1);
            windshield.SetVector("_SunVector",-sun.transform.forward);
        }
        void CabinPose(){
            var p=walking?parked:player;
            var deck=walking?parkFloor:floor;
            town.Contact=Matrix4x4.TRS(data.spans.Position(p,deck,.048f),data.spans.Rotation(p,walking?parkedHeading:heading,deck),Vector3.one);
            // Keep the origin paired with its tree positions. The shader
            // computes per-pixel rays from world space, so the reflection
            // still moves every frame between updates to the set of trees.
            if((car.position-reflectionOrigin).sqrMagnitude>1.44f||reflectionTileCount!=town.LiveCount){
                reflectionOrigin=car.position;
                reflectionTileCount=town.LiveCount;
                town.ReflectedCanopy(reflectionOrigin,crownsInGlass);
                windshield.SetVectorArray("_TreeCaps",crownsInGlass);
                windshield.SetVector("_CarCenter",reflectionOrigin);
            }
            if(glassWet!=rain){
                windshield.SetFloat("_Drops",rain);
                glassWet=rain;
            }
        }
    }
}
