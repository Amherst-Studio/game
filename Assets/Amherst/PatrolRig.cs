using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations.Rigging;

namespace Amherst {
    // Targets and pole controls live in the officer prefab in animator space.
    // Only on-foot locomotion requests this layer, before the clip mixer is evaluated.
    public sealed class PatrolRig:MonoBehaviour {
        [System.Serializable] public sealed class Key {
            public Transform hand,elbow;
            [Range(0,1)] public float influence;
        }
        [System.Serializable] public sealed class Side {
            public TwoBoneIKConstraint constraint;
            public Key standing,walkFront,walkPass,walkBack,runFront,runPass,runBack,brake;
            public AnimationCurve stride;
            [Range(.1f,1)] public float hintInfluence=.72f;
            [Range(0,.25f)] public float response=.05f;
            public bool limitTargetSpeed;
            Vector3 hand,elbow;
            float amount;
            int last=-3;
            struct Goal {
                public Vector3 hand,pole; public float strength;
                public Goal(Key key){hand=key.hand.localPosition;pole=key.elbow.localPosition;strength=key.influence;}
                public static Goal Blend(Goal a,Goal b,float t)=>new Goal{
                    hand=Vector3.Lerp(a.hand,b.hand,t),pole=Vector3.Lerp(a.pole,b.pole,t),
                    strength=Mathf.Lerp(a.strength,b.strength,t)};
            }
            internal void Sample(Folk9Gait gait,float stop,float dt){
                float x=stride.Evaluate(Mathf.Repeat(gait.phase,1f));
                float run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.65f,3.5f,gait.speed));
                var walk=Goal.Blend(new Goal(walkPass),new Goal(x>0?walkFront:walkBack),Mathf.Abs(x));
                var sprint=Goal.Blend(new Goal(runPass),new Goal(x>0?runFront:runBack),Mathf.Abs(x));
                var goal=Goal.Blend(new Goal(standing),Goal.Blend(walk,sprint,run),gait.Walking);
                goal=Goal.Blend(goal,new Goal(brake),stop);
                bool reset=Time.frameCount-last>1||response==0;
                float t=reset?1:1-Mathf.Exp(-Mathf.Max(dt,.001f)/response);
                last=Time.frameCount;
                var desired=Vector3.Lerp(hand,goal.hand,t);
                hand=reset||!limitTargetSpeed?desired:Vector3.MoveTowards(hand,desired,dt*Mathf.Lerp(1.9f,3.65f,run));
                elbow=Vector3.Lerp(elbow,goal.pole,t);
                amount=Mathf.Lerp(amount,goal.strength,t);
                Write();
            }
            internal void Write(){
                constraint.data.target.localPosition=hand;
                constraint.data.hint.localPosition=elbow;
                constraint.data.hintWeight=hintInfluence;
                constraint.weight=amount;
            }
        }
        public RigBuilder builder;
        public Rig layer;
        public Side left,right;
        public bool manualControls;
        [Range(0,1)]public float strength=1;
        internal bool eligible;
        internal bool HasRequest=>request&&!manualControls;
        internal void RestoreTargets(){left.Write();right.Write();}
        internal interface IContact : System.IDisposable {
            void Evaluate(PlayableGraph graph);
        }
        internal IContact contact;
        internal void ClearArms(PlayableGraph graph){
            if(wasActive&&!manualControls&&strength>.999f)contact?.Evaluate(graph);
        }
        void OnDestroy(){contact?.Dispose();contact=null;}
        bool request,attached,wasActive;
        public int passes{get;private set;}
        void Attach(PlayableGraph graph){
            if(!builder||builder.enabled||!builder.Build(graph)||!builder.layers[0].isInitialized||
                builder.layers[0].constraints.Length!=2)throw new System.InvalidOperationException("Patrol IK failed to bind");
            attached=true;
            Debug.Log($"PATROL IK {transform.parent.name} two constraints on People20");
        }
        internal void Pose(Folk9Gait gait,float brake,float dt){
            if(!eligible)return;
            if(!manualControls){left.Sample(gait,brake,dt);right.Sample(gait,brake,dt);}
            request=true;
        }
        internal void Sync(PlayableGraph graph){
            // Loading a passenger or inspecting a prefab incurs no rig build or sync.
            if(!request&&!wasActive)return;
            if(!attached)Attach(graph);
            wasActive=request;
            layer.weight=request?strength:0;
            if(request)passes++;
            builder.SyncLayers();
            request=false;
        }
    }
}
