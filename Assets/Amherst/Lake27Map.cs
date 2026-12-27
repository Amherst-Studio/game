using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    // The big map's picture ends at the old map's edge. The lake's part is a second sheet above it (lake/map.png, in the
    // same colours, clear beside roads and water), on the pause map and on the phone.
    public sealed partial class Homecoming
    {
        static readonly Vector2 Lake27MapFrom=new Vector2(5040,-14544),Lake27MapSize=new Vector2(4752,6144);
        Texture2D lake27Map;Image lake27Sheet;bool lake27MapTried;
        Texture2D Lake27MapPicture(){
            if(lake27MapTried)return lake27Map;
            lake27MapTried=true;
            string file=Path.Combine(Application.streamingAssetsPath,"Amherst","lake","map.png");
            if(data?.lake27==null)return null;
            var t=new Texture2D(2,2,TextureFormat.RGBA32,true){name="Lake map",wrapMode=TextureWrapMode.Clamp};
            try{
                if(!ImageConversion.LoadImage(t,File.ReadAllBytes(file),true))throw new InvalidDataException("lake/map.png");
                lake27Map=t;
            }catch(Exception e){Debug.LogException(e);Destroy(t);}
            return lake27Map;
        }
        void Lake27MapSheet(){
            lake27Sheet=null;
            if(!Lake27MapPicture())return;
            lake27Sheet=new Image{image=lake27Map,scaleMode=ScaleMode.StretchToFill,pickingMode=PickingMode.Ignore};
            lake27Sheet.style.position=Position.Absolute;
            i5aAtlas.parent.Insert(i5aAtlas.parent.IndexOf(i5aAtlas)+1,lake27Sheet);
        }
        void Lake27MapPlace(){
            if(lake27Sheet==null)return;
            var at=i5aView.Project(Lake27MapFrom);
            lake27Sheet.style.left=at.x;lake27Sheet.style.top=at.y;
            lake27Sheet.style.width=Lake27MapSize.x*zoom;lake27Sheet.style.height=Lake27MapSize.y*zoom;
        }
    }
}
