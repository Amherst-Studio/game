using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const string Danny27Id="highlander",Danny27Resource="People20/Danny",Danny27Portrait="People20/DannyPortrait";
        const int Danny27Driver=-2;
        // From head pivot to the highest waves, with room for the idle and a glance.
        const float Danny27Crown=.246f,Danny27Recline=-10f;
        // The imported SUV has no roof18. Its fabric lining starts at 1.564 m above the road.
        const float Danny27Lining=1.56f;
        // Offsets from the driver seat to the two foot points in the Highlander model.
        const float Danny27FootSide=.11f,Danny27FootDrop=.295f,Danny27FootAhead=.66f;
        bool danny27Loaded,danny27PictureLoaded;
        GameObject danny27Model;
        Texture2D danny27Picture;

        GameObject Danny27Prefab(){
            if(!danny27Loaded){
                danny27Model=Resources.Load<GameObject>(Danny27Resource);
                danny27Loaded=true;
            }
            return danny27Model;
        }
        static bool Danny27Friend(Friends14.Friend14 f)=>f.id==Danny27Id&&f.drives.driver==-1;
        Texture2D Danny27Picture(Friends14.Friend14 f){
            if(f.picture!=Danny27Portrait||!Danny27Friend(f))return null;
            if(!danny27PictureLoaded){
                danny27Picture=Resources.Load<Texture2D>(Danny27Portrait);
                danny27PictureLoaded=true;
            }
            return danny27Picture;
        }
        bool Danny27Face(ScreenLayer layer,Friends14.Friend14 f,float x,float y,float size){
            var picture=Danny27Picture(f);
            if(!picture)return false;
            layer.Block(x,y,size,size,size*.5f,Color.white,picture);
            return true;
        }
        float Danny27Roof=>body14.roof18>0?body14.roof18:Danny27Lining;
        Vector3 Danny27Foot(int side)=>body14.driverSeat+new Vector3(side*Danny27FootSide,-Danny27FootDrop,Danny27FootAhead);
    }
}
