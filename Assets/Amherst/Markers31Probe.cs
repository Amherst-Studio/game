#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static bool measure31;
        static long elapsed31,collected31,sighted31;
        readonly Dictionary<(int,Kind31,string,Vector2),int> emitted31=new Dictionary<(int,Kind31,string,Vector2),int>();
        readonly HashSet<(Kind31,string,int)>[] coverage31={
            new HashSet<(Kind31,string,int)>(),new HashSet<(Kind31,string,int)>(),new HashSet<(Kind31,string,int)>()};
        // Two objectives may share a title, and a moving objective can change position.
        // Give each occurrence a separate identity while accepting movement between frames.
        static (Kind31,string,int) Identity31(List<Mark31> entries,int row){
            var m=entries[row];
            int ordinal=0;
            for(int i=0;i<row;i++){
                var other=entries[i];
                if(other.open&&other.kind==m.kind&&(other.id??other.name)==(m.id??m.name))ordinal++;
            }
            return (m.kind,m.id??m.name,ordinal);
        }
        bool audit31;
        int closed31,duplicates31;
        partial void Drawn31(int surface,int row){
            if(!audit31)return;
            var m=marks31[row];
            if(!m.open)closed31++;
            var key=(surface,m.kind,m.name,m.at);
            if(emitted31.TryGetValue(key,out int frame)&&frame==Time.frameCount)duplicates31++;
            emitted31[key]=Time.frameCount;
            coverage31[surface].Add(Identity31(marks31,row));
        }
        IEnumerator Markers31Probe(){
            Directory.CreateDirectory(TestFolder);
            yield return Settle(36);
            mode31=0;page=0;cleanFrame=false;
            if(auditTarget!=null){Debug.LogError("PROBE FAIL markers31 needs a window for the UI Toolkit panels");yield break;}
            yield return Settle(10);
            Collect31();
            var offers=new List<Mark31>();
            int shut=0;
            foreach(var m in marks31)if(!m.open)shut++;else if(!m.grouped&&!m.yard)offers.Add(m);
            int failures=0;
            void Check(bool ok,string label){
                if(!ok)failures++;
                Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"markers31 "+label);
            }
            Check(offers.Count>0,"open="+offers.Count+" closed="+shut);
            int waiting=0,listed=0;
            if(missions13!=null)for(int i=0;i<missions13Starts.Length;i++)
                if(missions13HasStart[i]&&Missions13Waiting(i))waiting++;
            foreach(var m in offers)if(m.Story&&m.id!="cvs")listed+=m.count;
            Check(waiting==listed,"mission offers="+waiting+" listed="+listed);
            audit31=true;
            OpenMap();zoom=.019f;mapCenter=new Vector2(0,0);
            yield return Settle(5);
            Pad30Collect();
            int snaps=0;
            foreach(var p in pad30Marks)if(p.row>0)snaps++;
            JournalCount31();
            Check(snaps==offers.Count,"snaps="+snaps+" journal="+journal31.Count);
            for(int i=1;i<journal31.Count;i++)if(JournalAfter31(journal31[i-1],journal31[i]))Check(false,"journal order");
            int all=snaps;
            mode31=2;
            Pad30Collect();
            Check(!pad30Marks.Exists(m=>m.row>0&&!marks31[m.row-1].objective),"Off keeps only objectives");
            mode31=0;
            Pad30Collect();
            int groups=0;
            for(int g=First31;g<People31;g++){
                Filter31(g);
                foreach(var m in marks31)if(MapVisible31(m)&&Group31(m)==g)groups++;
            }
            Filter31(0);
            Check(groups==all,"filtered rows="+groups+" all="+all);
            if(journal31.Count>0){
                var entry=offers[offers.Count-1];
                Route31(entry);
                Check(target==PinId&&Pin31(pin.position)&&pad30PinAim==entry.at,"journal route preserves selected destination");
                Navigate(-1);pad30Placed=null;
            }
            page=0;
            // Exercise real range, projection and draw calls. Do not count membership as a draw.
            // Start above the ground facing the point, then try the other side if a wall intervenes.
            for(int index=0;index<offers.Count;index++){
                var offer=offers[index];
                var key=Identity31(offers,index);
                if(coverage31[1].Contains(key)&&coverage31[2].Contains(key))continue;
                for(int side=0;side<4;side++){
                    float step=Mathf.Min(offer.range-10,(side&1)==0?60:32);
                    Vector2 from=offer.at+(side<2?new Vector2(0,side==0?step:-step):new Vector2(side==2?step:-step,0));
                    Place(from,WorldData.Heading(offer.at-from));
                    for(int f=0;f<60;f++){        // one sight line every eighth frame, shared by all markers in view
                        HoldCamera(data.World(from,17),data.World(offer.at,3),55);
                        yield return null;
                    }
                    if(coverage31[1].Contains(key)&&coverage31[2].Contains(key))break;
                }
            }
            int[] counts=new int[3];
            for(int i=0;i<offers.Count;i++)for(int s=0;s<3;s++){
                var m=offers[i];
                if(coverage31[s].Contains(Identity31(offers,i)))counts[s]++;
                else Debug.Log("markers31 missed surface "+s+" "+m.kind+" "+m.name);
            }
            Check(counts[0]==offers.Count&&counts[1]==offers.Count&&counts[2]==offers.Count,
                $"open={offers.Count} map={counts[0]} radar={counts[1]} world={counts[2]}");
            Check(duplicates31==0&&closed31==0,$"duplicates={duplicates31} closed drawn={closed31}");
            audit31=false;
            ReleaseCamera();
            Vector2 focus=new Vector2(-374,1580);
            foreach(var m in offers)if(m.Story){focus=m.at;break;}
            Vector2 eye=focus+Vector2.up*22;
            Place(eye,0);yield return Settle(10);
            elapsed31=collected31=sighted31=0;measure31=true;
            const int frames=120;
            for(int i=0;i<frames;i++){
                HoldCamera(data.World(eye,4),data.World(focus,2.5f),55);
                yield return null;
            }
            measure31=false;
            double ms=elapsed31*1000.0/System.Diagnostics.Stopwatch.Frequency/frames;
            Check(ms<.2,$"HUD collection + projection + symbols {ms:F4} ms/frame, of it collecting {collected31*1000.0/System.Diagnostics.Stopwatch.Frequency/frames:F4} looking {sighted31*1000.0/System.Diagnostics.Stopwatch.Frequency/frames:F4} ({frames} frames)");
            var old=new Vector2Int(Screen.width,Screen.height);
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(3840,2160),new Vector2Int(3440,1440)}){
                Screen.SetResolution(size.x,size.y,false);
                for(int i=0;i<12;i++){
                    HoldCamera(data.World(eye,4),data.World(focus,2.5f),55);
                    yield return null;
                }
                string tag="markers31-"+size.x;
                Check(Screen.width==size.x&&Screen.height==size.y,tag+" actual="+Screen.width+"x"+Screen.height);
                yield return Shot(tag+"-street");
                OpenMap();mapCenter=focus;zoom=.43f;
                yield return Settle(5);
                pointer31=i5aView.mid;over31=true;
                yield return null;
                Check(legend31.childCount==Pad30Groups.Length&&legend31[legend31.childCount-1].worldBound.xMax<=legend31.worldBound.xMax+1,
                    tag+" legend fits");
                yield return Shot(tag+"-map");
                page=0;yield return null;
                if(live14){
                    Raise14();Go14(Screen14.Home,true);
                    yield return Settle(36);
                    yield return Shot(tag+"-home");
                    Go14(Screen14.Map,true);
                    yield return Settle(5);
                    yield return Shot(tag+"-phone-map");
                    Go14(Screen14.Journal,true);
                    yield return Settle(36);
                    yield return Shot(tag+"-journal");
                    Lower14();yield return Settle(27);
                }
            }
            ReleaseCamera();
            Screen.SetResolution(old.x,old.y,false);
            Debug.Log((failures==0?"PROBE PASS ":"PROBE FAIL ")+"markers31 complete failures="+failures);
            Debug.Log("AMHERST markers31 probe done");
        }
    }
}
#endif
