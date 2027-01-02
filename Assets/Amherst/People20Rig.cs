using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;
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
        internal PatrolRig patrol;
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
            int previousPorts=ports.Count;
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
            // Adding a new clip can rebind the animator and clear scene controls.
            // Resolve new bindings before supplying wrist and pole controls.
            if(patrol&&patrol.HasRequest&&ports.Count!=previousPorts){
                graph.Evaluate(0);
                patrol.RestoreTargets();
            }
            if(patrol)patrol.Sync(graph);
            graph.Evaluate(0);
            if(patrol)patrol.ClearArms(graph);
            float close=0;
            for(int i=0;i<pose.count;i++){
                float own=pose.layers[i].clip.close;
                if(own>0||pose.planted)close+=pose.layers[i].weight/total*own;
            }
            if(Mathf.Abs(close)>.01f)Close(close);
            if(!armsOnly66&&Application.isPlaying&&isActiveAndEnabled&&animator.isHuman)
                CheckHinge(pose.planted);
        }
        struct FootBinding {
            internal ReadWriteTransformHandle thigh,knee,ankle;
            internal bool bound;

            internal void Bind(Animator animator,Transform upper,Transform lower,Transform foot){
                thigh=ReadWriteTransformHandle.Bind(animator,upper);
                knee=ReadWriteTransformHandle.Bind(animator,lower);
                ankle=ReadWriteTransformHandle.Bind(animator,foot);
                bound=true;
            }
        }
        readonly struct StreamPose {
            readonly Vector3 position,scale;
            readonly Quaternion rotation;

            internal StreamPose(AnimationStream stream,ReadWriteTransformHandle bone){
                bone.GetLocalTRS(stream,out position,out rotation,out scale);
            }

            internal void Restore(AnimationStream stream,ReadWriteTransformHandle bone)=>
                bone.SetLocalTRS(stream,position,rotation,scale);
        }
        FootBinding leftFoot,rightFoot;
        Transform footGoal,footPole;
        ReadOnlyTransformHandle footGoalHandle,footPoleHandle;

        internal bool SolveFoot(int side,Transform thigh,Transform knee,Transform ankle,Vector3 goal,Vector3 pole){
            if(!graph.IsValid()||!animator.isHuman||!animator.isActiveAndEnabled)return false;
            ref var leg=ref (side<0?ref leftFoot:ref rightFoot);
            if(!leg.bound)leg.Bind(animator,thigh,knee,ankle);
            if(!footGoal){
                // Scene handles reference controls outside the Animator's hierarchy.
                footGoal=new GameObject("Foot IK Target"){hideFlags=HideFlags.HideAndDontSave}.transform;
                footPole=new GameObject("Foot IK Hint"){hideFlags=HideFlags.HideAndDontSave}.transform;
                footPole.SetParent(footGoal,false);
                footGoalHandle=ReadOnlyTransformHandle.Bind(animator,footGoal);
                footPoleHandle=ReadOnlyTransformHandle.Bind(animator,footPole);
            }
            footGoal.position=goal;
            footPole.position=pole;
            var stream=default(AnimationStream);
            if(!animator.OpenAnimationStream(ref stream))return false;
            Vector3 hipAt,kneeAt,solvedKnee,solvedAnkle;
            Quaternion hipTurn;
            try{
                if(!stream.isValid||!stream.isHumanStream||!leg.thigh.IsValid(stream)||!leg.knee.IsValid(stream)||
                    !leg.ankle.IsValid(stream)||!footGoalHandle.IsValid(stream)||!footPoleHandle.IsValid(stream))return false;
                thigh.GetPositionAndRotation(out hipAt,out hipTurn);
                knee.GetPositionAndRotation(out kneeAt,out var kneeTurn);
                ankle.GetPositionAndRotation(out var ankleAt,out var ankleTurn);
                var hipPose=new StreamPose(stream,leg.thigh);
                var kneePose=new StreamPose(stream,leg.knee);
                var anklePose=new StreamPose(stream,leg.ankle);
                try{
                    // Seed from the posed scene after hip and gait corrections. Replaying
                    // the clip here would discard those layers and move the other foot.
                    leg.thigh.SetGlobalTR(stream,hipAt,hipTurn);
                    leg.knee.SetGlobalTR(stream,kneeAt,kneeTurn);
                    leg.ankle.SetGlobalTR(stream,ankleAt,ankleTurn);
                    AnimationRuntimeUtils.SolveTwoBoneIK(stream,leg.thigh,leg.knee,leg.ankle,
                        footGoalHandle,footPoleHandle,1,0,1,AffineTransform.identity);
                    solvedKnee=leg.knee.GetPosition(stream);
                    solvedAnkle=leg.ankle.GetPosition(stream);
                }finally{
                    hipPose.Restore(stream,leg.thigh);
                    kneePose.Restore(stream,leg.knee);
                    anklePose.Restore(stream,leg.ankle);
                }
            }finally{animator.CloseAnimationStream(ref stream);}
            // Apply the native joint positions while preserving the clip's bone roll.
            thigh.rotation=Quaternion.FromToRotation(kneeAt-hipAt,solvedKnee-hipAt)*hipTurn;
            knee.rotation=Quaternion.FromToRotation(ankle.position-knee.position,solvedAnkle-solvedKnee)*knee.rotation;
            return true;
        }

        HandContactIK contact;
        Transform[] posed;
        Vector3[] positions;
        Quaternion[] rotations;
        Vector3 doorPoint,doorNormal;
        bool rightDoor;
        float doorBlend;
        int doorFrame=-1;

        // Once per character, before the timed boarding sequence or on first approach.
        internal void PrepareContact(){
            if(contact||!animator||!animator.isHuman)return;
            if(!animator.TryGetComponent(out contact))contact=animator.gameObject.AddComponent<HandContactIK>();
            // Save only the avatar and its ancestors. Props parented to the head or
            // hands may be detached or destroyed between two boardings.
            var bones=new HashSet<Transform>{animator.transform};
            for(int i=0;i<(int)HumanBodyBones.LastBone;i++){
                var bone=animator.GetBoneTransform((HumanBodyBones)i);
                while(bone&&bones.Add(bone))bone=bone.parent;
            }
            posed=new Transform[bones.Count];
            bones.CopyTo(posed);
            positions=new Vector3[posed.Length];
            rotations=new Quaternion[posed.Length];
        }

        void CheckHinge(bool standing){
            var game=Homecoming.Game;
            if(!game||!game.FreeForHinge(this)){
                doorBlend=0;
                return;
            }
            if(Time.frameCount==doorFrame)return;
            if(Time.frameCount-doorFrame>2)doorBlend=0;
            Vector3 point=default,normal=default;
            bool push=standing&&Doorway.TryGrip(transform.position,transform.forward,out point,out normal);
            if(push){doorPoint=point;doorNormal=normal;}
            if(!push&&doorBlend<=0)return;
            if(push&&doorBlend<=0)rightDoor=Vector3.Dot(doorPoint-transform.position,transform.right)>=-.04f;
            doorFrame=Time.frameCount;
            doorBlend=Mathf.MoveTowards(doorBlend,push?1:0,Time.deltaTime*(push?10:8));
            if(doorBlend<=0)return;
            PrepareContact();
            if(contact)contact.QueueDoor(this);
        }

#if AMHERST_TESTS
        internal static int HingeSamples;
#endif
        internal void PushDoor(){
            if(doorFrame==Time.frameCount&&doorBlend>0)
            {
                if(!HandTarget(rightDoor,doorPoint,doorNormal,Mathf.SmoothStep(0,1,doorBlend)))return;
#if AMHERST_TESTS
                HingeSamples++;
#endif
            }
        }

        // Both the foot plant and the car's seated/standing blend have already been
        // staged by this point. Map the target into the clip's shoulder frame and
        // keep only the solved arm. Resampling at zero time must not move the shoes,
        // shift a passenger across the bench or overwrite the other hand.
        internal bool HandTarget(bool right,Vector3 point,Vector3 face,float blend){
            if(!contact||!graph.IsValid()||!animator.isActiveAndEnabled||blend<=0)return false;
            var solved=false;
            var upper=animator.GetBoneTransform(right?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
            var fore=animator.GetBoneTransform(right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);
            var hand=animator.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
            var middle=animator.GetBoneTransform(right?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal);
            var index=animator.GetBoneTransform(right?HumanBodyBones.RightIndexProximal:HumanBodyBones.LeftIndexProximal);
            var little=animator.GetBoneTransform(right?HumanBodyBones.RightLittleProximal:HumanBodyBones.LeftLittleProximal);
            if(!upper||!fore||!hand)return false;
            var shoulder=upper.position;
            var parent=upper.parent.rotation;
            var elbowOut=transform.right*(right?.25f:-.25f)-Vector3.up*.35f-transform.forward*.15f;
            for(int i=0;i<posed.Length;i++)
                posed[i].GetLocalPositionAndRotation(out positions[i],out rotations[i]);
            try{
                graph.Evaluate(0);
                var toClip=upper.parent.rotation*Quaternion.Inverse(parent);
                var target=upper.position+toClip*(point-shoulder);
                // Finger bones are optional on Humanoid avatars.
                var handAxis=middle?middle.position-hand.position:(hand.position-fore.position).normalized*.085f;
                var turn=Quaternion.FromToRotation(handAxis,target-upper.position);
                if(face.sqrMagnitude>.5f&&index&&little){
                    // Open palm on the push bar. Use the actual hand frame so mirrored
                    // bones and differently sized avatars share a world-space target.
                    var palm=Vector3.Cross(handAxis,index.position-little.position)*(right?1:-1);
                    if(palm.sqrMagnitude>1e-10f)
                        turn=Quaternion.LookRotation(toClip*(-face),toClip*Vector3.up)
                            *Quaternion.Inverse(Quaternion.LookRotation(palm,handAxis));
                }
                var wrist=target-turn*(handAxis*.75f);
                contact.Request(animator,right,wrist,turn,upper.position+toClip*elbowOut,blend);
                for(int i=0;i<ports.Count;i++)
                    if(ports[i].weight>0)ports[i].play.SetApplyPlayableIK(true);
                graph.Evaluate(0);
                solved=contact.Applied;
            }finally{
                for(int i=0;i<ports.Count;i++)
                    if(ports[i].weight>0)ports[i].play.SetApplyPlayableIK(false);
                contact.Clear();
                for(int i=0;i<posed.Length;i++){
                    var t=posed[i];
                    if(solved&&(t==upper||t==fore||t==hand))t.localPosition=positions[i];
                    else t.SetLocalPositionAndRotation(positions[i],rotations[i]);
                }
            }
            return solved;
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
                // Fitted patrol arms use their authored poses, even during a partial blend.
                // Keep the legacy stance correction for the other avatars.
                if(!patrol&&degrees>0)arms[k].rotation=turn*arms[k].rotation;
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
        void OnDestroy(){
            if(graph.IsValid())graph.Destroy();
            if(footGoal)Destroy(footGoal.gameObject);
        }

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

    public sealed partial class Homecoming
    {
        internal bool FreeForHinge(People20Rig rig)=>activePerson?.person!=rig||
            (Rooms19Walking&&!Playing55&&!ShopCart.Pushing&&!guns27Aiming&&!Move10Busy);
    }
}
