using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst
{
    // "-kerbProbe": visit a downtown block and a residential street, wait for the
    // furniture to build, then check every prop against the pavement, the roads and
    // the buildings, and report density and cost. Quits the player when done.
    public sealed partial class Homecoming
    {
        // "-kerbGallery": one of every prop in a row on Cherry Lane, facing north, for mesh close-ups.
        void KerbGallery(){
            var bucket=kerbside.field.Cell(new Vector2Int(9999,9999));
            for(int i=0;i<(int)Kind.Count;i++){
                var p=new Vector2(668+1.8f*i,-1040.3f);
                kerbside.field.Add(bucket,i,Matrix4x4.TRS(data.World(p,town.WalkLift(p)),Quaternion.identity,Vector3.one));
            }
            Debug.Log("AMHERST kerbside probe gallery placed "+(int)Kind.Count+" types from x 668 eastward, 1.8 m apart");
        }
        IEnumerator KerbProbe(){
            while(!ready||Valley.Frame<30)yield return null;
            yield return new WaitForSecondsRealtime(6);
            var sites=new[]{(name:"downtown",at:new Vector2(-398,1500)),(name:"northpleasant",at:new Vector2(-398,1360)),
                (name:"residential",at:new Vector2(660,-1045))};
            foreach(var site in sites){
                Teleport(site.at,0);
                float began=Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(3);
                while(!kerbside.Idle(player)&&Time.realtimeSinceStartup-began<90)yield return null;
                float took=Time.realtimeSinceStartup-began;
                for(int i=0;i<30;i++)yield return null;
                KerbReport(site.name,WorldData.Cell(site.at),took);
                // What the walk field and walk height say across the street at three stations.
                var tile=town.Tile(site.at);
                for(int station=-1;station<=1;station++){
                    var road=data.Nearest(tile,site.at+new Vector2(0,station*12));
                    var axis=WorldData.Direction(road.heading);
                    for(int side=-1;side<=1;side+=2){
                        var outward=new Vector2(-axis.y,axis.x)*side;
                        var text=new StringBuilder("AMHERST kerbside probe profile ").Append(road.name).Append(" z ").Append((int)road.point.y)
                            .Append(" side ").Append(side).Append(" halfwidth ").Append(road.width.ToString("F1",CultureInfo.InvariantCulture)).Append(" :");
                        for(float d=road.width-.5f;d<road.width+4.5f;d+=.4f){
                            var q=road.point+outward*d;
                            text.Append(' ').Append(town.Paving(q)).Append('/').Append(Mathf.RoundToInt(town.WalkLift(q)*100));
                        }
                        Debug.Log(text.ToString());
                    }
                }
                double draw=0,worst=0;
                for(int i=0;i<120;i++){
                    yield return null;
                    draw+=kerbside.field.LastDrawMs;worst=System.Math.Max(worst,kerbside.field.LastDrawMs);
                }
                Debug.Log(System.FormattableString.Invariant($"AMHERST kerbside probe {site.name} steady draw cpu mean {draw/120:F3} ms max {worst:F3} ms, drawn {kerbside.field.Drawn} instances in {kerbside.field.Calls} calls"));
                long before=System.GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<20;i++){kerbside.Work(player);kerbside.field.Draw(town.Frustum,lens.transform.position,Valley.Quality);}
                Debug.Log("AMHERST kerbside probe "+site.name+" bytes allocated by 20 steady work+draw calls "+(System.GC.GetAllocatedBytesForCurrentThread()-before));
            }
            var hits=new List<KerbsideProps.Hit>();
            KerbsideProps.Near(player,30,hits);
            int loose=0;foreach(var h in hits)if(h.loose)loose++;
            Debug.Log($"AMHERST kerbside probe near30 {hits.Count} props, {loose} loose");
            Debug.Log(System.FormattableString.Invariant($"AMHERST kerbside probe build worst slice {kerbside.worstSlice:F2} ms worst step {kerbside.worstStep:F2} ms, landmark meshes scanned {kerbside.scanned} failed {kerbside.unscanned}, cells built {kerbside.built} max per cell {kerbside.maxPerCell}"));
            var stages=kerbside.stageTime;var peaks=kerbside.stageWorst;
            Debug.Log(System.FormattableString.Invariant($"AMHERST kerbside probe stage total/worst ms: readback {stages[0]:F0}/{peaks[0]:F1} raster {stages[1]:F0}/{peaks[1]:F1} context {stages[2]:F0}/{peaks[2]:F1} streets {stages[3]:F0}/{peaks[3]:F1} yards {stages[4]:F0}/{peaks[4]:F1}, triangles {kerbside.triangles}, building frames {kerbside.busySlices}, frames over 2 ms {kerbside.slow} of which with a garbage collection {kerbside.slowWithCollect}"));
            Debug.Log($"AMHERST kerbside probe rejected onRoad {kerbside.rejected[0]} inBuilding {kerbside.rejected[1]} blocked {kerbside.rejected[2]} junction {kerbside.rejected[3]}");
            Debug.Log("AMHERST kerbside probe done");
            Application.Quit();
        }
        void KerbReport(string name,Vector2Int key,float seconds){
            var plain=CultureInfo.InvariantCulture;
            float urban=0,other=0;int urbanProps=0,otherProps=0,total=0,asphalt=0,onRoad=0,inside=0,floating=0;
            var kinds=new int[(int)Kind.Count];
            foreach(var pair in kerbside.cells){
                foreach(var p in pair.Value.placed){
                    total++;
                    var tile=town.Tile(p.position);
                    if(town.Paving(p.position)==1)asphalt++;
                    if(tile!=null){
                        var road=data.Nearest(tile,p.position);
                        if(road.distance<road.width)onRoad++;
                        foreach(var h in tile.houses)if(h.half.x>2.6f&&h.half.y>2.6f&&h.Contains(p.position,0)){inside++;break;}
                    }
                }
            }
            if(kerbside.cells.TryGetValue(key,out var cell)){
                urban=cell.urbanRoad;other=cell.otherRoad;
                foreach(var p in cell.placed){
                    kinds[(int)p.kind]++;
                    if(p.urban)urbanProps++;else otherProps++;
                }
            }
            var line=new StringBuilder();
            for(int i=0;i<kinds.Length;i++)if(kinds[i]>0)line.Append(' ').Append(KerbsideKit.Info[i].name).Append('=').Append(kinds[i]);
            Debug.Log("AMHERST kerbside probe "+name+" cell "+key+" built in "+seconds.ToString("F1",plain)+" s:"+line);
            Debug.Log(string.Format(plain,"AMHERST kerbside probe {0} density: downtown road {1:F0} m, {2} props, {3:F1} per 100 m; other road {4:F0} m, {5} props, {6:F1} per 100 m",
                name,urban,urbanProps,urban>0?urbanProps*100/urban:0,other,otherProps,other>0?otherProps*100/other:0));
            Debug.Log("AMHERST kerbside probe "+name+" all "+total+" resident props: on asphalt paving "+asphalt+", inside road width "+onRoad+", inside a building "+inside);
        }
    }
}
