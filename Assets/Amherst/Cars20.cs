using System;
using UnityEngine;

namespace Amherst
{
    // The setting "Manual cars: I shift / shift for me", on the pause card beside CONTROLS. Works with the mouse
    // and with the pad's focus ring, also when the pad is switched off.
    public sealed class Cars20Host:MonoBehaviour
    {
        GUIStyle label;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(Manual20.Off)return;
            var go=new GameObject("Manual cars");
            DontDestroyOnLoad(go);
            go.AddComponent<Cars20Host>();
        }
        void OnGUI(){
            if(Homecoming.Game==null||Valley.Page!=3||Pad16.Host!=null&&Pad16.Host.pad16Settings)return;
            GUI.depth=-90;       // over the card's dim, under the pad's focus ring (-100)
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float w=Screen.width/scale,h=Screen.height/scale;
            var keep=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            label??=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset(),alignment=TextAnchor.MiddleCenter,font=Resources.Load<Font>("barlow800"),fontSize=14};
            var r=new Rect(w*.5f+112f,(h+594f)*.5f+12f,282f,36f);
            bool hover=r.Contains(Event.current.mousePosition);
            GUI.color=hover?new Color(1,.956f,.838f):new Color(.16f,.232f,.26f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
            label.normal.textColor=hover?new Color(.045f,.092f,.136f):new Color(1,.956f,.838f);
            GUI.Label(r,Manual20.ShiftForMe?"MANUAL CARS: SHIFT FOR ME":"MANUAL CARS: I SHIFT",label);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)|Pad16.Press("MANUAL CARS",r))Manual20.ShiftForMe=!Manual20.ShiftForMe;
            GUI.matrix=keep;
        }
    }
}
