using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Amherst
{
    // One local profile per streamed interior. All boxes on the same Volume contribute
    // the nearest distance, so overlapping parts of a room never double the adjustment.
    sealed class InteriorVolume : MonoBehaviour
    {
        VolumeProfile profile;
        float exposure,temperature;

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

        static void Grade(GameObject go,float blend,float ev,float warmth){
            var volume=go.AddComponent<Volume>();
            volume.isGlobal=false;
            volume.priority=105; // Above Day (100), below Night (110): the rig still owns dark adaptation.
            volume.blendDistance=blend;
            var owner=go.AddComponent<InteriorVolume>();
            owner.exposure=ev;
            owner.temperature=warmth;
            go.SetActive(true);
        }

        // A room can stream out without ever activating. Only allocate its profile on first use.
        void Awake(){
            profile=GetComponent<Volume>().profile;
            profile.name=gameObject.name;
            profile.Add<ColorAdjustments>().postExposure.Override(exposure);
            profile.Add<WhiteBalance>().temperature.Override(temperature);
        }

        void OnDestroy(){
            if(!profile)return;
            foreach(var component in profile.components)Destroy(component);
            Destroy(profile);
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

            // Packed room IDs, not the shared "shop" kind. Keep whites close to neutral.
            var (ev,warmth)=room.name switch {
                "antonios" => (.12f,3),
                "cvs" => (.07f,-2),
                "cinemark" => (.05f,1),
                "homedepot" => (.10f,-1),
                "walmart" => (.08f,-2),
                "townhall" => (.10f,1),
                "library" or "books" => (.11f,2),
                "tower" or "franklin" => (.08f,1),
                "diner" or "lookout" => (.10f,2),
                "garage" or "dicks" => (.09f,-1),
                "barber" or "store" => (.08f,0),
                _ => (.06f,0)
            };
            Grade(go,blend,ev,warmth);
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
            Grade(go,blend,.16f,-1);
        }
    }
}
