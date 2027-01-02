using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // One local profile per streamed interior. All boxes on the same Volume contribute
    // the nearest distance, so overlapping parts of a room never double the adjustment.
    static class InteriorVolume
    {
        static GameObject Site(Transform parent,string name){
            var go=new GameObject(name){layer=2}; // Ignore Raycast
            go.SetActive(false);
            go.transform.SetParent(parent,false);
            return go;
        }

        static void Box(GameObject go,float left,float right,float bottom,float top,float zMin,float zMax){
            var box=go.AddComponent<BoxCollider>();
            box.isTrigger=true;
            box.excludeLayers=Physics.AllLayers;
            box.center=new Vector3(left+right,bottom+top,zMin+zMax)*.5f;
            box.size=new Vector3(right-left,top-bottom,zMax-zMin);
        }

        static void AddVolume(GameObject go, float blend, string profileName)
        {
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.priority = 105;
            volume.blendDistance = blend;
            volume.sharedProfile = Resources.Load<VolumeProfile>("TownLight/" + profileName);
            go.SetActive(true);
        }

        internal static void Room(Rooms19Live live,float x0,float x1,float z0,float z1){
            var room=live.room;
            var go=Site(live.root,room.title+" interior");
            // Room-local +Z points in from the sill. Blend starts outside a collider,
            // so place its near face one blend distance inside the door.
            const float blend=1.2f;
            Box(go,x0,x1,-.1f,room.height,Mathf.Max(z0,blend),z1);
            if(z0<0){
                // Walmart's sales floor and Cinemark's auditoriums wrap behind the door
                // on opposite sides. Extend just that wing, leaving the approach clear.
                float left=x1,right=x0;
                for(int i=0;i<room.outline.Length;i+=2){
                    if(room.outline[i+1]>=0)continue;
                    left=Mathf.Min(left,room.outline[i]);
                    right=Mathf.Max(right,room.outline[i]);
                }
                if(left<right)Box(go,left,right,-.1f,room.height,z0,blend);
            }

            AddVolume(go, blend, "RoomExposure");
        }

        internal static void Parking(Transform root,BoltwoodGarage garage){
            var go=Site(root,"Boltwood parking interior");
            var walls=garage.walls;
            var edge=garage.contact;
            // The roof starts at the toe. Blend up the last stretch of open ramp only
            // between the retaining walls. Keep the vertical blend below the soffit.
            const float blend=1.5f;
            float low=garage.floor-.2f,high=garage.ceiling-blend;
            float aisle=walls[5][3]+blend;
            Box(go,edge.Left,edge.Right,low,high,-aisle,-edge.Toe);
            Box(go,walls[0][2],walls[1][0],low,high,-walls[2][1],-aisle);
            AddVolume(go, blend, "ParkingExposure");
        }
    }
}
