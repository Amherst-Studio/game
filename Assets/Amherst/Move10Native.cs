using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Amherst
{
    // Walk shapes include solid faces beyond the driving collider pool. Publish
    // only the nearby, foot-level barriers to an isolated native contact scene.
    // The town scene continues to own terrain, other bodies and camera queries.
    internal sealed class Move10Native : MonoBehaviour
    {
        const float Skin=.025f, WallHeight=4;
        readonly List<Homecoming.Solid8Slot> boxes=new(), circles=new();
        Scene scene;
        Transform root;
        CharacterController capsule;
        float radius;
        int boxCount,circleCount,activeBoxes,activeCircles;
        bool transformsDirty;

        internal void Begin(float bodyRadius){
            if(!capsule){
                radius=bodyRadius;
                scene=SceneManager.CreateScene("Walk contacts "+GetEntityId(),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
                root=new GameObject("Walk contact geometry").transform;
                SceneManager.MoveGameObjectToScene(root.gameObject,scene);
                var body=new GameObject("Walking capsule");
                body.SetActive(false);
                body.transform.SetParent(root,false);
                capsule=body.AddComponent<CharacterController>();
                capsule.radius=radius;
                capsule.height=1.7f;
                capsule.skinWidth=Skin;
                capsule.stepOffset=0;
                capsule.minMoveDistance=0;
                body.SetActive(true);
            }
            boxCount=circleCount=0;
        }
        Homecoming.Solid8Slot Slot(List<Homecoming.Solid8Slot> pool,int i,int kind){
            if(i==pool.Count)pool.Add(new Homecoming.Solid8Slot("Walk barrier",0,root,kind));
            return pool[i];
        }
        void Place(Homecoming.Solid8Slot slot,Vector2 center,Quaternion rotation){
            var where=new Vector3(center.x,0,-center.y);
            if(slot.t.position!=where||slot.t.rotation!=rotation){
                slot.t.SetPositionAndRotation(where,rotation);
                transformsDirty=true;
            }
            if(!slot.t.gameObject.activeSelf){
                slot.t.gameObject.SetActive(true);
                transformsDirty=true;
            }
        }
        internal void Circle(Vector2 center,float obstacleRadius,float clearance){
            var slot=Slot(circles,circleCount++,1);
            float size=Mathf.Max(.01f,obstacleRadius+clearance-radius-Skin);
            if(slot.capsule.radius!=size){
                slot.capsule.radius=size;
                slot.capsule.height=Mathf.Max(WallHeight,size*2);
                transformsDirty=true;
            }
            Place(slot,center,Quaternion.identity);
        }
        internal void Box(Vector2 center,Vector2 axis,float x,float z,float clearance,Vector2 walker,bool car){
            float inset=clearance-radius-Skin;
            x=Mathf.Max(.006f,x+inset);
            z=Mathf.Max(.006f,z+inset);
            if(car){
                // Traffic can enter a stationary capsule between input steps.
                // At an initial overlap, put the nearest vehicle face at
                // contact so the native sweep permits escape along that face.
                var forward=new Vector2(-axis.y,axis.x);
                var relative=walker-center;
                float side=Vector2.Dot(relative,axis),along=Vector2.Dot(relative,forward);
                float sideGap=Mathf.Abs(side)-x,alongGap=Mathf.Abs(along)-z;
                float atSide=Mathf.Max(0,sideGap),atEnd=Mathf.Max(0,alongGap);
                float contact=radius+Skin;
                if(atSide*atSide+atEnd*atEnd<contact*contact){
                    if(sideGap>=alongGap){
                        float trim=Mathf.Min(x-.006f,(contact-sideGap)*.5f);
                        center-=axis*(trim*Mathf.Sign(side));
                        x-=trim;
                    }else{
                        float trim=Mathf.Min(z-.006f,(contact-alongGap)*.5f);
                        center-=forward*(trim*Mathf.Sign(along));
                        z-=trim;
                    }
                }
            }
            var slot=Slot(boxes,boxCount++,0);
            var size=new Vector3(x*2,WallHeight,z*2);
            if(slot.box.size!=size){
                slot.box.size=size;
                transformsDirty=true;
            }
            Place(slot,center,Quaternion.LookRotation(new Vector3(-axis.y,0,-axis.x),Vector3.up));
        }
        internal Vector2 Move(Vector2 at,Vector2 move,out bool hit){
            for(int i=boxCount;i<activeBoxes;i++)boxes[i].t.gameObject.SetActive(false);
            for(int i=circleCount;i<activeCircles;i++)circles[i].t.gameObject.SetActive(false);
            activeBoxes=boxCount;
            activeCircles=circleCount;
            var start=new Vector3(at.x,0,-at.y);
            if(capsule.transform.position!=start){
                capsule.transform.position=start;
                transformsDirty=true;
            }
            // Reuse the synced poses on successive sweeps along an unchanged
            // surface. A rearranged proxy or player teleport needs one flush.
            if(transformsDirty){
                Physics.SyncTransforms();
                transformsDirty=false;
            }
            hit=(capsule.Move(new Vector3(move.x,0,-move.y))&CollisionFlags.Sides)!=0;
            var end=capsule.transform.position;
            var actual=new Vector2(end.x,-end.z);
            float limit=move.magnitude;
            if((actual-at).sqrMagnitude>(limit+.001f)*(limit+.001f)){
                // Keep overlap recovery within this step's movement budget.
                hit=true;
                return at+Vector2.ClampMagnitude(actual-at,limit);
            }
            return actual;
        }
        void OnDestroy(){
            if(root)root.gameObject.SetActive(false);
            if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
        }
    }
}
