using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Amherst
{
    // One Animator played by hand, so the game can go on to place hands, feet and heads.
    [DisallowMultipleComponent]
    public sealed class People20Rig : MonoBehaviour
    {
        public Animator animator;
        public SkinnedMeshRenderer skin,mid;
        public Cloth cloth;
        public bool female,hero;
        public Material[] looks;       // civilian outfits
        public Material dark;          // the navy sheet, on Jorge alone: the mugger's clothes (Events20Mugger.cs)
        internal Folk9Pose last;
        internal Homecoming.Face127Actor face127;
        void OnEnable()=>face127?.Show();
        void OnDisable()=>face127?.Hide();
        public const int Outfits=3;
        public void Wear(int look){
            if(looks==null||looks.Length==0)return;
            var set=skin.sharedMaterials;
            for(int i=0;i<set.Length;i++)set[i]=looks[Mathf.Clamp(look,0,Mathf.Min(Outfits,looks.Length)-1)];
            skin.sharedMaterials=set;
        }
        // Off until it is safe: on Epic's shirt a point of the hem shoots 25 cm forward. The shirt then
        // follows the bones like all other clothes. The hero test (Folk9Probe.cs) takes pictures of both.
        void Awake(){if(cloth)cloth.enabled=false;}
        // Bones no clip moves (eyes, lids) go back to rest before every pose.
        Transform[] still;Quaternion[] stillTurn;Vector3[] stillAt;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        struct Port { public Folk9Clip clip;public AnimationClipPlayable play;public float weight; }
        readonly List<Port> ports=new List<Port>(16);
        void Ready(){
            if(graph.IsValid())return;
            ports.Clear();
            animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.keepAnimatorStateOnDisable=true;
            var extra=new List<Transform>();
            foreach(var t in animator.GetComponentsInChildren<Transform>(true))if(t.name.StartsWith("FACIAL_",System.StringComparison.Ordinal))extra.Add(t);
            still=extra.ToArray();stillTurn=new Quaternion[still.Length];stillAt=new Vector3[still.Length];
            for(int i=0;i<still.Length;i++){stillTurn[i]=still[i].localRotation;stillAt[i]=still[i].localPosition;}
            graph=PlayableGraph.Create("People20");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,0);
            AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(mixer);
            graph.Play();
        }
        internal void Play(Folk9Pose pose,bool armsOnly66=false){
            if(pose.count==0)return;
            Ready();
            last=pose;
            // The walking pose resets the face immediately after the speaker's arm sample.
            if(!armsOnly66)for(int i=0;i<still.Length;i++)still[i].SetLocalPositionAndRotation(stillAt[i],stillTurn[i]);
            float total=0;
            for(int i=0;i<pose.count;i++)total+=pose.layers[i].weight;
            for(int i=0;i<ports.Count;i++){var p=ports[i];p.weight=0;ports[i]=p;}
            for(int i=0;i<pose.count;i++){
                ref var layer=ref pose.layers[i];
                int at=-1;
                for(int k=0;k<ports.Count&&at<0;k++)if(ports[k].clip==layer.clip&&ports[k].weight==0)at=k;
                Port port;
                if(at<0){
                    port=new Port{clip=layer.clip,play=AnimationClipPlayable.Create(graph,layer.clip.clip)};
                    at=ports.Count;ports.Add(port);
                    mixer.AddInput(port.play,0,0);
                }else port=ports[at];
                port.weight=layer.weight/total;
                port.play.SetTime(layer.phase*layer.clip.length);
                // Unity's foot goals bend the knees by 6 to 12 degrees more than the walker's were. A walk or run does without
                // them where the game puts the shoes on the ground itself; everywhere else they keep the shoes from sliding.
                port.play.SetApplyFootIK(!pose.planted||layer.clip.cycle<=0);
                ports[at]=port;
            }
            for(int i=0;i<ports.Count;i++)mixer.SetInputWeight(i,ports[i].weight);
            graph.Evaluate(0);
            float close=0;
            for(int i=0;i<pose.count;i++){
                float own=pose.layers[i].clip.close;
                if(own>0||pose.planted)close+=pose.layers[i].weight/total*own;
            }
            if(Mathf.Abs(close)>.01f)Close(close);
        }
        // Epic's neutral clips were made on a smaller, sturdier body: played on these it stands with its feet 47 cm
        // apart and its arms held off the sides. Legs and arms come in from the hip and the shoulder by the same few
        // degrees all through a clip, so steps keep their timing and planted shoes stay planted.
        // Moving, the feet pass each other: less there, or the shoes would touch.
        internal static float CloseOf(string clip,bool female){
            bool Is(string start)=>clip.StartsWith(start,System.StringComparison.Ordinal);
            if(clip=="idle_neutral_01"||clip=="idle_neutral_03")return 5.5f;
            // Rocketbox's walks touch down close to one line and let the shoe drift outwards. The game holds it where it
            // touched, so there the legs go out: 7 to 9 cm between the shoes, as people walk. Other bodies play the drift.
            if(clip=="walk_slow"||clip=="walk_easy")return female?-1:-2.8f;
            if(clip=="run_easy")return 0;
            return clip=="walk_neutral"||Is("walk_start")||Is("walk_stop")||Is("run_")&&clip!="run_fast_01"?3:0;
        }
        Transform hips;readonly Transform[] thighs=new Transform[2],feet=new Transform[2],arms=new Transform[2];
        void Close(float degrees){
            if(!hips){
                hips=animator.GetBoneTransform(HumanBodyBones.Hips);
                thighs[0]=animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);thighs[1]=animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                feet[0]=animator.GetBoneTransform(HumanBodyBones.LeftFoot);feet[1]=animator.GetBoneTransform(HumanBodyBones.RightFoot);
                arms[0]=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);arms[1]=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }
            var ahead=animator.transform.forward;float sunk=0;
            for(int k=0;k<2;k++){
                var turn=Quaternion.AngleAxis(k==0?degrees:-degrees,ahead);
                var shoe=feet[k].rotation;float y=feet[k].position.y;
                thighs[k].rotation=turn*thighs[k].rotation;feet[k].rotation=shoe;
                sunk+=(y-feet[k].position.y)*.5f;
                if(degrees>0)arms[k].rotation=turn*arms[k].rotation;
            }
            hips.position+=Vector3.up*sunk;     // straighter legs reach lower
        }
        // For the editor script that measures the clips.
        public void Sample(AnimationClip clip,float time,string name=""){
            var pose=new Folk9Pose();
            pose.Add(Known(clip,name),Mathf.Min(time/clip.length,.9999f),1);
            Play(pose);
        }
        readonly Dictionary<AnimationClip,Folk9Clip> known=new Dictionary<AnimationClip,Folk9Clip>();
        Folk9Clip Known(AnimationClip clip,string name){
            if(!known.TryGetValue(clip,out var c))known[clip]=c=new Folk9Clip{clip=clip,length=clip.length};
            c.close=CloseOf(name,female);return c;
        }
        void OnDestroy(){if(graph.IsValid())graph.Destroy();}

        // The rest of the game asks for bones by the names of the first people it had.
        static readonly string[] names={"","root"," Pelvis","pelvis"," Spine","spine_01"," Spine1","spine_03"," Spine2","spine_05"," Neck","neck_01"," Head","head"};
        static readonly string[] sides={"Clavicle","clavicle","UpperArm","upperarm","Forearm","lowerarm","Hand","hand","Thigh","thigh","Calf","calf","Foot","foot","Toe0","ball"};
        static readonly string[] fingers={"thumb","index","middle","ring","pinky"};
        public void Name(Dictionary<string,Transform> named){
            var own=new Dictionary<string,Transform>();
            foreach(var t in animator.GetComponentsInChildren<Transform>(true))own[t.name]=t;
            void Put(string name,string bone){if(own.TryGetValue(bone,out var t))named["Bip01"+name]=t;}
            for(int i=0;i<names.Length;i+=2)Put(names[i],names[i+1]);
            for(int s=0;s<2;s++){
                string S=s==0?" L":" R",e=s==0?"_l":"_r";
                for(int i=0;i<sides.Length;i+=2)Put(S+" "+sides[i],sides[i+1]+e);
                for(int f=0;f<5;f++)for(int j=0;j<3;j++)Put(S+" Finger"+f+(j==0?"":j.ToString()),fingers[f]+"_0"+(j+1)+e);
                string face="FACIAL"+S.Replace(' ','_');
                Put(S+"Eye",face+"_Eye");
                Put(S+"Lid127",face+"_EyelidUpperA");
            }
        }
    }
}
