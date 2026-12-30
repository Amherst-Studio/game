using System;
using System.Collections.Generic;
using UnityEngine;
#if AMHERST_TESTS
using Stopwatch=System.Diagnostics.Stopwatch;
#endif

namespace Amherst
{
    // Event actors get their final body and outfit in LateUpdate.
    [DefaultExecutionOrder(240)]
    public sealed class Face127 : MonoBehaviour
    {
        internal Homecoming game;
        void LateUpdate(){if(game&&Homecoming.Game==game)game.Face127Tick();}
        void OnDestroy()=>game?.Face127Dispose();
    }

    public sealed partial class Homecoming
    {
        const int Face127Limit=8;
        static readonly List<Face127Actor> face127Live=new List<Face127Actor>(128);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Face127Clear()=>face127Live.Clear();

        // These two rigs have weighted upper eyelids with pivots at the eye centers.
        readonly struct Face127Lid
        {
            readonly Transform bone;
            readonly Quaternion rest;
            readonly Vector3 axis;
            internal Face127Lid(Transform lid,Vector3 right){
                bone=lid;
                rest=lid?lid.localRotation:Quaternion.identity;
                axis=lid?lid.InverseTransformDirection(right):default;
            }
            internal void Apply(float blink){
                if(bone)bone.localRotation=blink==0?rest:rest*Quaternion.AngleAxis(42*blink,axis);
            }
        }

        internal sealed partial class Face127Actor
        {
            internal readonly Transform head;
            internal readonly Quaternion facing;
            internal readonly SkinnedMeshRenderer skin,teeth,brows;
            internal readonly string model;
            internal readonly Matrix4x4 axes;
            readonly Face127Lid left,right;
            readonly float[] values;
            Mesh worn;
            struct Heads160Surface
            {
                Mesh original,variant;
                internal void Bind(Homecoming game,SkinnedMeshRenderer part){
                    if(!part)return;
                    var mesh=part.sharedMesh;
                    if(!mesh||!game.heads160Finished.TryGetValue(mesh,out var ready))return;
                    original=mesh;variant=ready;
                    // Still163 skips the swap frame. Keep deformation history for later motion.
                    var bounds=part.localBounds;
                    part.sharedMesh=ready;
                    part.localBounds=bounds;
                }
                internal void Release(SkinnedMeshRenderer part){
                    if(!part||!variant)return;
                    if(part.sharedMesh==variant){
                        var bounds=part.localBounds;
                        part.sharedMesh=original;
                        part.localBounds=bounds;
                    }
                    this=default;
                }
            }
            Heads160Surface heads160Skin,heads160Teeth,heads160Brows;
            readonly Transform heads160Root;
            readonly string heads160TeethKey;
            int danny167Skin,danny167Teeth,danny167Brows;
            float until,interval;
            Vector3 glance;
            uint state;
            internal bool selected,speaking;
            internal int sample;
            internal Face127Actor(People20Rig rig,Transform head,Quaternion facing,
                Dictionary<string,Transform> named,SkinnedMeshRenderer[] parts){
                this.head=head;this.facing=facing;
                heads160Root=rig.transform;
                skin=rig.skin;model=skin.name;
                named.TryGetValue("Bip01 LLid127",out var l);
                named.TryGetValue("Bip01 RLid127",out var r);
                left=new Face127Lid(l,rig.transform.right);
                right=new Face127Lid(r,rig.transform.right);
                face132Count=model.StartsWith("Danny",StringComparison.Ordinal)?6:model=="Cameron_near"?8:10;
                values=new float[face132Count];
                if(face132Count==8){
                    named.TryGetValue("Bip01 LEye",out var le);
                    named.TryGetValue("Bip01 REye",out var re);
                    face132Left.bone=le;face132Right.bone=re;
                }
                foreach(var part in parts){
                    var name=part.name;
                    if(name.EndsWith("_near_hair",StringComparison.Ordinal))face132Hair=part;
                    if(name.EndsWith("_headeyeL",StringComparison.Ordinal))face132EyeL=part;
                    if(name.EndsWith("_headeyeR",StringComparison.Ordinal))face132EyeR=part;
                    if(!l||!r)continue;
                    if(name.EndsWith("_headteeth",StringComparison.Ordinal)){teeth=part;heads160TeethKey=name;}
                    if(name.EndsWith("_hairbrows",StringComparison.Ordinal))brows=part;
                }
                // Imported points are in eighths of a millimeter, with +X toward the person's left.
                float unit=(rig.hero?Stature27.HeroImport:1)/8000f;
                axes=skin.transform.worldToLocalMatrix*rig.animator.transform.localToWorldMatrix*
                    Matrix4x4.Scale(new Vector3(-unit,unit,-unit));
                state=unchecked((uint)face127Serial++*2654435761u);
                until=.45f+RandomGap()*3;
                if(face132Count>6){
                    face132Bias=(RandomGap()<.5f?-1:1)*(.48f+.5f*RandomGap());
                    face132Phase=RandomGap()*6.28f;
                    face132Rate=1.26f+.48f*RandomGap();
                }
            }
            static int face127Serial=1;
            float RandomGap(){
                state=unchecked(state*1664525u+1013904223u);
                return (state>>8)*(1f/16777216);
            }
            internal void Show()=>face127Live.Add(this);
            internal void Hide(){
                face127Live.Remove(this);
                if(worn)Rest();
                selected=false;
            }
            internal Vector3 Forward=>head.rotation*facing*Vector3.forward;
            float Blink(float dt,Vector3 look){
                float dot=Vector3.Dot(look,glance);
                if(dot>.1f&&dot<.9659f&&interval>1.15f&&until>0)until=.025f;
                if(dot<.9659f)glance=look;
                interval+=dt;until-=dt;
                if(until<-.19f){
                    interval=0;
                    until=1.85f+3.25f*RandomGap();
                }
                return until>=0?0:Mathf.SmoothStep(0,1,Mathf.Min(-until/.057f,(until+.19f)/.108f));
            }
            internal void Rest(){
                Face132Leave();
                if(skin&&skin.sharedMesh==worn)for(int i=0;i<danny167Skin;i++)
                    if(values[i]!=0)skin.SetBlendShapeWeight(i,0);
                if(teeth&&danny167Teeth>0&&values[0]!=0)teeth.SetBlendShapeWeight(0,0);
                if(brows)for(int i=3;i<3+danny167Brows;i++)if(values[i]!=0)brows.SetBlendShapeWeight(i-3,0);
                left.Apply(0);right.Apply(0);
                Array.Clear(values,0,values.Length);
                // The restored skin must seed its own history before the next object pass.
                if(worn&&heads160Root&&heads160Root.TryGetComponent<Blur129>(out var history))history.Blur129Restart();
                heads160Skin.Release(skin);
                heads160Teeth.Release(teeth);
                heads160Brows.Release(brows);
                worn=null;speaking=false;sample=0;glance=default;
            }
            internal bool Ready=>worn&&skin&&skin.sharedMesh==worn&&danny167Skin>=6;
            static int Danny167Shapes(SkinnedMeshRenderer part,int limit)=>
                part&&part.sharedMesh?Mathf.Min(limit,part.sharedMesh.blendShapeCount):0;
            internal void Pose(Homecoming game,float dt,float range){
                var mesh=skin.sharedMesh;
                if(worn&&mesh!=worn)Rest();
                bool fresh=!worn;
                if(fresh){
                    // Publish the face, teeth and eyebrows as a single pose.
                    if(!game.Heads160Ready(this,skin,face132Count,model)||
                        teeth&&!game.Heads160Ready(this,teeth,1,heads160TeethKey)||
                        brows&&!game.Heads160Ready(this,brows,3,null))return;
                    heads160Skin.Bind(game,skin);
                    heads160Teeth.Bind(game,teeth);
                    heads160Brows.Bind(game,brows);
                    mesh=skin.sharedMesh;
                    danny167Skin=Danny167Shapes(skin,face132Count);
                    danny167Teeth=Danny167Shapes(teeth,1);
                    danny167Brows=Danny167Shapes(brows,3);
                }
                worn=mesh;
                speaking=game.Face127Sample(head,out float open,out float wide,out float angry,
                    out float afraid,out float amused,out sample);
                // Recorded samples already have an attack and release. Only a cut needs a short tail.
                float blink=Blink(dt,Forward);
                if(face132Count>6&&danny167Skin==face132Count)Face132Pose(game,dt,range,blink,open,wide,ref angry,ref afraid,ref amused);
                float release=dt*16,expression=dt*8;
                for(int i=0;i<6;i++){
                    float was=values[i];
                    float value=i switch{
                        0=>speaking?open:Mathf.Max(0,was-release),
                        1=>speaking?wide:Mathf.Max(0,was-release),
                        2=>blink,
                        _=>Mathf.MoveTowards(was,i==3?angry:i==4?afraid:amused,expression)
                    };
                    if(!fresh&&was==value)continue;
                    values[i]=value;
                    if(i<danny167Skin)skin.SetBlendShapeWeight(i,100*value);
                    if(i==0&&teeth&&danny167Teeth>0)teeth.SetBlendShapeWeight(0,100*value);
                    if(i>=3&&i<3+danny167Brows&&brows)brows.SetBlendShapeWeight(i-3,100*value);
                }
                // Body animation restores the rest rotations even when the blink weight stays put.
                left.Apply(blink);right.Apply(blink);
            }
        }

        bool Face127Known(Transform head){
            for(int i=0;i<face127Live.Count;i++)if(ReferenceEquals(face127Live[i].head,head))return true;
            return false;
        }
        Transform Face127Nearest(Vector3 at,float radius){
            float range=radius*radius;
            Transform nearest=null;
            for(int i=0;i<face127Live.Count;i++){
                var actor=face127Live[i];
                float d=(actor.head.position-at).sqrMagnitude;
                if(d<range&&actor.skin.enabled){range=d;nearest=actor.head;}
            }
            return nearest;
        }

        readonly Face127Actor[] face127Pick=new Face127Actor[Face127Limit],face127Last=new Face127Actor[Face127Limit];
        readonly float[] face127Range=new float[Face127Limit];
        int face127Count;
#if AMHERST_TESTS
        long face127Ticks,face127Bytes;
        bool Face127Ready(CastRig rig)=>rig.person.face127.Ready;
        bool Face127Read(CastRig rig,out float open,out int sample){
            var face=rig.person.face127;
            open=face.Ready?face.skin.GetBlendShapeWeight(0)*.01f:0;
            sample=face.sample;
            return face.selected&&face.speaking;
        }
#endif
        internal void Face127Tick(){
#if AMHERST_TESTS
            long begin=Stopwatch.GetTimestamp(),bytes=GC.GetAllocatedBytesForCurrentThread();
#endif
            Idle133Finish();
            Face127Prepare();
            Face127Refresh();
            int count=0,speakers=0;
            var eye=Valley.CamPos;
            for(int i=0;i<face127Live.Count;i++){
                var face=face127Live[i];
                Vector3 at=face.head.position,offset=at-eye;
                float d=offset.sqrMagnitude;
                if(d>196||!face.skin.enabled)continue;
                // A nearby idle face must not take the last speaking slot.
                bool line=Face127Speaking(face.head);
                if(count==Face127Limit){
                    bool lastSpeaks=speakers==count;
                    if(line==lastSpeaks?d>=face127Range[count-1]:lastSpeaks)continue;
                }
                if(!line&&(!Valley.Visible(at,.14f)||Vector3.Dot(offset,face.Forward)>.05f))continue;
                int pos=Mathf.Min(count,Face127Limit-1);
                while(pos>(line?0:speakers)&&(line&&pos>speakers||d<face127Range[pos-1])){
                    face127Range[pos]=face127Range[pos-1];face127Pick[pos]=face127Pick[pos-1];pos--;
                }
                face127Range[pos]=d;face127Pick[pos]=face;
                if(line&&speakers<Face127Limit)speakers++;
                if(count<Face127Limit)count++;
            }
            for(int i=0;i<face127Count;i++)face127Last[i].selected=false;
            for(int i=0;i<count;i++)face127Pick[i].selected=true;
            for(int i=0;i<face127Count;i++){
                if(!face127Last[i].selected)face127Last[i].Rest();
                face127Last[i]=null;
            }
            face127Count=count;
            for(int i=0;i<count;i++){
                var face=face127Last[i]=face127Pick[i];
                face127Pick[i]=null;
                face.Pose(this,Valley.Dt,face127Range[i]);
            }
#if AMHERST_TESTS
            face127Bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            face127Ticks=Stopwatch.GetTimestamp()-begin;
#endif
        }
    }
}

