using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Packed rooms have render meshes but no physics walls or furniture. Give
    // Cinemachine the same room-space geometry as Rooms19Room.Airy. These shapes
    // make no contacts and are excluded from ordinary gameplay raycasts.
    sealed class RoomCameraObstacles67 : MonoBehaviour
    {
        const int CameraLayer=2; // Ignore Raycast. Include Physics.IgnoreRaycastLayer in the rig's CollisionFilter.
        BoxCollider door;

        internal static RoomCameraObstacles67 For(Rooms19Live live){
            if(!live.root.TryGetComponent(out RoomCameraObstacles67 obstacles)){
                obstacles=live.root.gameObject.AddComponent<RoomCameraObstacles67>();
                obstacles.Build(live.room);
            }
            return obstacles;
        }

        void Build(Rooms19Room room){
            // Hundreds of seats can share the same rotation. Register each
            // group once, after setting all its local shapes and contact masks.
            var groups=new Dictionary<Quaternion,GameObject>();
            BoxCollider Box(Vector3 center,Vector3 size,Quaternion rotation){
                if(!groups.TryGetValue(rotation,out var go)){
                    go=new GameObject("Room camera obstacles"){layer=CameraLayer};
                    go.SetActive(false);
                    go.transform.SetParent(transform,false);
                    go.transform.localRotation=rotation;
                    groups.Add(rotation,go);
                }
                var box=go.AddComponent<BoxCollider>();
                box.excludeLayers=Physics.AllLayers;
                box.center=Quaternion.Inverse(rotation)*center;
                box.size=size;
                return box;
            }
            void Wall(Vector3 a,Vector3 b,float height){
                if(a==b)return;
                Box((a+b+Vector3.up*height)*.5f,new Vector3(.02f,height,(b-a).magnitude),Quaternion.LookRotation(b-a));
            }

            // Local +Z points into the room. The packed outline is inset from
            // the sill. Leave the passage open up to its lintel, with two jambs.
            bool passage=!room.lift&&(room.doorType=="hinge"||room.doorType=="sliding");
            var p=room.outline;
            float half=room.doorWidth*.5f;
            for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2){
                var a=new Vector3(p[j],0,p[j+1]);
                var b=new Vector3(p[i],0,p[i+1]);
                if(passage&&a.z==b.z&&a.z>0&&a.z<1&&Mathf.Min(a.x,b.x)<=-half&&Mathf.Max(a.x,b.x)>=half){
                    var left=new Vector3(-half,0,a.z);
                    var right=new Vector3(half,0,a.z);
                    Wall(a,a.x<0?left:right,room.height);
                    Wall(b,b.x<0?left:right,room.height);
                    Wall(left,Vector3.left*half,room.height);
                    Wall(right,Vector3.right*half,room.height);
                    Box(new Vector3(0,(room.height+room.doorHeight)*.5f,a.z*.5f),
                        new Vector3(room.doorWidth,room.height-room.doorHeight,a.z),Quaternion.identity);
                    door=Box(new Vector3(0,room.doorHeight*.5f,0),
                        new Vector3(room.doorWidth,room.doorHeight,.06f),Quaternion.identity);
                }else Wall(a,b,room.height);
            }
            foreach(var b in room.boxes)
                Box(new Vector3(b.x,(b.z0+b.z1)*.5f,b.y),new Vector3(2*b.hx,b.z1-b.z0,2*b.hy),
                    Quaternion.Euler(0,-b.yaw,0));
            foreach(var group in groups.Values)group.SetActive(true);
        }

        internal void UpdateDoor(Rooms19Live live,Vector2 player,Vector2 back){
            if(!door)return;
            var host=Rooms19Host.Live;
            door.enabled=!live.leaf||live.leaf.Locked||!live.leaf.IsOpen||host==null||
                !host.OpenSight(player,player+back*1.9f);
        }

        // The third-person shot needs enough room behind the head to show the body.
        internal bool Tight(Vector3 feet,Vector2 back){
            var head=feet+Vector3.up*1.62f;
            return Physics.CheckCapsule(head,head+new Vector3(back.x,0,-back.y)*.65f,
                .11f,Physics.IgnoreRaycastLayer,QueryTriggerInteraction.Ignore);
        }
    }
}
