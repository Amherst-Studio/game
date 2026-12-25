using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// -grassProbe (with -detail): jumps to many places, lets the grass build, and checks every sampled blade root against
// road centrelines, the paving raster, drawn walks, water and house footprints.
namespace Amherst {
    public sealed partial class Homecoming {
        static readonly Vector2[] grass9Places={
            new Vector2(508,1038),new Vector2(-619.5f,1095),new Vector2(-975,1965),new Vector2(697,-1041.8f),new Vector2(-525,2172),
            new Vector2(677,-1038),new Vector2(655,-1075),new Vector2(-895.9f,2092),new Vector2(-1038,143),new Vector2(-578,2262),
            new Vector2(-4600,2752),new Vector2(-545,-2318),new Vector2(-389.5f,1568),new Vector2(-367.5f,1601.6f),new Vector2(-1043.8f,2083),
            new Vector2(1323.9f,2892.7f),new Vector2(-2060,2895),new Vector2(-2560,3560),new Vector2(331,1176),new Vector2(-5585,454),
            new Vector2(-931.9f,-2213),new Vector2(-2620.5f,-739),new Vector2(-177,-2884),new Vector2(-1194.8f,5916),new Vector2(2764,3078),
            new Vector2(-1369.5f,-2544.5f),new Vector2(-1625.9f,-1373.7f),new Vector2(250,-2606),new Vector2(-784,4053),new Vector2(-567,13)};
        IEnumerator Grass9Probe(){
            mute=true;
            yield return Settle(20);
            var roots=new List<Vector2>(200000);var kinds=new List<int>(200000);
            int total=0,road=0,paved=0,walk=0,water=0,house=0,places=0;
            var perKind=new int[4];
            var worst=new Dictionary<string,int>();
            foreach(var place in grass9Places){
                Teleport(place,0);
                town.Grass9Clear9();
                int waited=0;
                for(;waited<900;waited++){yield return null;if(waited>60&&town.Grass9Missing==0)break;}
                roots.Clear();kinds.Clear();
                town.Grass9Sample(roots,kinds,7);
                int r=0,p=0,w=0,a=0,h=0;
                for(int i=0;i<roots.Count;i++){
                    town.Grass9Check(roots[i],out bool onRoad,out bool onPaving,out bool onWalk,out bool onWater,out bool inHouse);
                    if(onRoad)r++;if(onPaving)p++;if(onWalk)w++;if(onWater)a++;if(inHouse)h++;
                    perKind[kinds[i]]++;
                }
                int m0=0,m1=0,m2=0,m3=0;
                foreach(var k in kinds){if(k==0)m0++;else if(k==1)m1++;else if(k==2)m2++;else m3++;}
                Debug.Log($"AMHERST grassProbe looks at {place.x:F0},{place.y:F0}: mown {m0} verge {m1} field {m2} woods {m3}");
                var field=Vector2.zero;var verge=Vector2.zero;
                for(int i=0;i<roots.Count;i++){if(kinds[i]==2)field+=roots[i]-place;if(kinds[i]==1)verge+=roots[i]-place;}
                if(m2>0)Debug.Log($"AMHERST grassProbe field centre {place.x+field.x/m2:F0},{place.y+field.y/m2:F0}");
                if(m1>500)Debug.Log($"AMHERST grassProbe verge centre {place.x+verge.x/m1:F0},{place.y+verge.y/m1:F0} from {place.x:F0},{place.y:F0}");
                total+=roots.Count;road+=r;paved+=p;walk+=w;water+=a;house+=h;if(roots.Count>0)places++;
                Debug.Log($"AMHERST grassProbe at {place.x:F0},{place.y:F0}: {roots.Count} roots, road {r} paving {p} walk {w} water {a} house {h}, waited {waited} missing {town.Grass9Missing}");
            }
            // A walk and then a drive across lawns: is anything near the camera still unbuilt when it gets there?
            foreach(float step in new[]{.03f,.22f}){
                Teleport(new Vector2(-4600,2752),0);
                for(int i=0;i<200;i++)yield return null;
                float nearest=1e9f;int frames=0,short17=0;
                for(int i=0;i<300;i++){
                    Teleport(new Vector2(-4600,2752-i*step),0);
                    yield return null;
                    frames++;
                    nearest=Mathf.Min(nearest,town.Grass9Nearest);
                    if(town.Grass9Nearest<13)short17++;
                }
                Debug.Log(FormattableString.Invariant($"AMHERST grassProbe {(short17==0?"PASS":"FAIL")} no late grass at {step*60:F1} m/s: nearest unbuilt patch {(nearest>1e8f?0:nearest):F1} m (0 = none), {short17} of {frames} frames with one inside 13 m"));
            }
            Grass9Line("road",road,total);Grass9Line("paved drive or lot",paved,total);Grass9Line("sidewalk or walk",walk,total);
            Grass9Line("water",water,total);Grass9Line("inside a building",house,total);
            Debug.Log($"AMHERST grassProbe {(places>grass9Places.Length/2&&total>20000?"PASS":"FAIL")} coverage: {total} roots at {places} of {grass9Places.Length} places; mown {perKind[0]} verge {perKind[1]} field {perKind[2]} woods {perKind[3]}");
        }
        static void Grass9Line(string what,int count,int total){
            float share=total>0?count*100f/total:100;
            Debug.Log(FormattableString.Invariant($"AMHERST grassProbe {(count==0?"PASS":"FAIL")} none on {what}: {count} of {total} ({share:F3}%)"));
        }
    }
    public sealed partial class Neighborhood {
        internal void Grass9Check(Vector2 p,out bool road,out bool paving,out bool walk,out bool water,out bool house){
            road=paving=walk=water=house=false;
            var cell=WorldData.Cell(p);
            if(!active.TryGetValue(cell,out var block))return;
            var tile=block.tile;
            var near=Data.Nearest(tile,p);
            road=near.distance<near.width-.02f;
            var local=p-WorldData.Origin(cell);
            paving=Groundwork.Paved(tile.ground,local,0);
            GatherSolid(cell,p-Vector2.one,p+Vector2.one);
            walk=YardWalk(p,0);
            Color32 c=tile.At(p);
            water=c.b>c.r*1.65f||Data.lakes.Nearby(cell)&&Data.lakes.Distance(p)>0;
            foreach(var h in nearHouses)if(h.Contains(p,0,true)){house=true;break;}
        }
    }
}
