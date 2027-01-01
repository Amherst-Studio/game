#if UNITY_EDITOR && AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        [MenuItem("Amherst/Checks/Night lamp membership and timing")]
        static void CheckNightCulling(){
            if(!Application.isPlaying||!Game||Game.nightRig==null||NightRig.Lamps<=0)
                throw new InvalidOperationException("Run in Play Mode at night with the Game view open.");
            Game.StartCoroutine(Game.MeasureNightCulling());
        }
        IEnumerator MeasureNightCulling(){
            const int frames=300;
            var end=new WaitForEndOfFrame();
            var members=new HashSet<NightRig.Lamp>();
            var samples=new double[frames];
            long total=0,near=0,visible=0;
            double sum=0;
            for(int i=0;i<frames;i++){
                yield return end;
                var rig=nightRig;
                if(rig==null||rig.muted||NightRig.Lamps<=0||!lens)throw new InvalidOperationException("Night lights inactive");
                samples[i]=rig.stepMs+rig.drawMs;
                sum+=samples[i];
                var counts=rig.CheckCulling(lens,members);
                total+=rig.Count;near+=counts.near;visible+=counts.visible;
            }
            if(near==0||visible==0)throw new InvalidOperationException("Repeat on a lit street with lamps in view");
            Array.Sort(samples);
            Debug.Log(FormattableString.Invariant($"Night lamps {frames} frames, mean live {total/(double)frames:F1} band zero {near/(double)frames:F1} visible {visible/(double)frames:F1}, Step + draw ms mean {sum/frames:F4} p95 {samples[frames*95/100-1]:F4}"));
        }
    }

    internal sealed partial class NightRig {
        // Check the just-completed camera cull, outside both timed sections.
        internal (int near,int visible) CheckCulling(Camera cam,HashSet<Lamp> members){
            if(rendered!=cam||group.targetCamera!=cam||!group.enabled||cells!=lamps.Count)
                throw new InvalidOperationException("Camera or streamed cells out of date");
            members.Clear();
            foreach(var list in lamps.Values)foreach(var lamp in list)
                if(!members.Add(lamp))throw new InvalidOperationException("Duplicate lamp");
            if(members.Count!=Count)throw new InvalidOperationException("Lamp count mismatch");
            int on=0,held=0;
            foreach(var s in slots){
                if(s.light.enabled)on++;
                if(s.lamp==null){
                    if(s.light.enabled)throw new InvalidOperationException("Empty slot is on");
                    continue;
                }
                if(!members.Contains(s.lamp)||!s.lamp.held||s.light.enabled!=(s.lamp.lit>0))
                    throw new InvalidOperationException("Invalid light slot");
                held++;
            }
            if(on!=activeLights||on+Homecoming.ActiveLights73>MaxLights)throw new InvalidOperationException("Light budget mismatch");
            for(int i=0;i<Count;i++){
                if(!members.Remove(live[i])||spheres[i].position!=live[i].ground)
                    throw new InvalidOperationException("Stale lamp or sphere");
                if(live[i].held)held--;
            }
            if(held!=0)throw new InvalidOperationException("Held lamp count mismatch");
            int Check(bool visual){
                int n=Candidates(visual);
                members.Clear();
                for(int j=0;j<n;j++)members.Add(Candidate(j));
                if(members.Count!=n)throw new InvalidOperationException("Duplicate candidate");
                for(int j=0;j<Count;j++){
                    bool expected=visual?group.IsVisible(j):group.GetDistance(j)==0;
                    if(members.Contains(live[j])!=expected)throw new InvalidOperationException("Native membership mismatch");
                }
                return n;
            }
            return (Check(false),Check(true));
        }
    }
}
#endif
