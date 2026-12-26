using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Amherst;
// Knee bend of every person in the standing and moving clips, against Epic's own files:  -executeMethod People20Knees.Batch
public static class People20Knees
{
    public static void Batch(){
        var library=AssetDatabase.LoadAssetAtPath<People20Library>("Assets/Resources/People20/library.asset");
        foreach(var person in new[]{library.hero}.Concat(library.people)){
            var go=Object.Instantiate(person.prefab);var rig=go.GetComponent<People20Rig>();var animator=rig.animator;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.applyRootMotion=false;
            var b=go.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            float Knee(string k)=>Vector3.Angle(b["calf_"+k].position-b["thigh_"+k].position,b["foot_"+k].position-b["calf_"+k].position);
            float leg=(b["calf_l"].position-b["thigh_l"].position).magnitude+(b["foot_l"].position-b["calf_l"].position).magnitude;
            Debug.Log(System.FormattableString.Invariant($"KNEES {person.name} rest knee {Knee("l"):F0} thigh {b["thigh_l"].position.y:F3} foot {b["foot_l"].position.y:F3} leg {leg:F3} scale {animator.humanScale:F3}"));
            foreach(var name in new[]{"idle_neutral_01","walk_neutral","run_neutral","idle_waiting_01","gestic_talk_neutral_01"})foreach(bool ik in new[]{true,false}){
                var c=library.clips.First(x=>x.name==name);
                var graph=PlayableGraph.Create();graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var play=AnimationClipPlayable.Create(graph,c.clip);play.SetApplyFootIK(ik);
                AnimationPlayableOutput.Create(graph,"o",animator).SetSourcePlayable(play);graph.Play();
                float min=999,max=0,sum=0,hip=0,low=9;
                for(int i=0;i<40;i++){play.SetTime(c.clip.length*i/40.0);graph.Evaluate(0);
                    foreach(var k in new[]{"l","r"}){float a=Knee(k);min=Mathf.Min(min,a);max=Mathf.Max(max,a);sum+=a/80;low=Mathf.Min(low,b["foot_"+k].position.y);}
                    hip+=b["thigh_l"].position.y/40;}
                Debug.Log(System.FormattableString.Invariant($"KNEES {person.name} {name} footik {ik} knee min {min:F0} mean {sum:F0} max {max:F0} thigh {hip:F3} lowest foot {low:F3} hip/leg {(hip-low)/leg:F3}"));
                graph.Destroy();
            }
            Object.DestroyImmediate(go);
        }
        EditorApplication.Exit(0);
    }
}
