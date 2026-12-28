#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // -amherstTest -detail -menuTour: opens every full-screen menu once and saves a picture of each.
    public sealed partial class Shops15Host { internal void Tour21(int index)=>Shops15Open(index); internal UnityEngine.UIElements.VisualElement Root74=>i3Shop.Root; }
    public sealed partial class Homes16Host { internal void Tour21(int index)=>Homes16Open(index); internal UnityEngine.UIElements.VisualElement Root74=>i3Home.Root; }
    public sealed partial class Skills16 { internal UnityEngine.UIElements.VisualElement Root74=>i3Skills.Root; }
    public sealed partial class Homecoming
    {
        IEnumerator MenuTour21(){
            mute=true;yield return Settle(60);
            foreach(var (id,name) in new[]{(3,"pause"),(Gfx15Page,"graphics"),(1,"map"),(2,"journal"),(Options74,"options"),(Coop16PageId,"coop"),(I4PadPage,"controls"),(I4KeysPage,"keys")}){
                if(id==1)OpenMap();else page=id;
                yield return MenuPicture21(name);page=0;yield return null;yield return null;
            }
            var shops=FindAnyObjectByType<Shops15Host>();var homes=FindAnyObjectByType<Homes16Host>();var skills=FindAnyObjectByType<Skills16>();
            var seen=new HashSet<string>();
            for(int i=0;shops!=null&&i<Shops15Places.All.Length;i++){
                string kind=Shops15Places.All[i].kind.ToString();if(!seen.Add(kind))continue;
                shops.Tour21(i);yield return MenuPicture21("shop-"+kind);shops.Shops15Close();yield return null;yield return null;
            }
            if(homes!=null){homes.Tour21(0);yield return MenuPicture21("home");homes.Homes16Close();yield return null;yield return null;}
            if(skills!=null){skills.Skills16OpenPage();yield return MenuPicture21("skills");skills.Skills16ClosePage();}
            Debug.Log($"AMHERST menu tour done: shops {shops!=null}, homes {homes!=null}, skills {skills!=null}");
        }
        IEnumerator MenuPicture21(string name){for(int i=0;i<25;i++)yield return null;yield return Gfx15Picture("menu-"+name);}
    }
}
#endif
