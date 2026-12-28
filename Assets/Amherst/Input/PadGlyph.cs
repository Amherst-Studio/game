using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;
using FontAsset=UnityEngine.TextCore.Text.FontAsset;

namespace Amherst
{
    // The one place that says which picture stands for a key, a mouse button or a pad's button. A picture is one
    // character of the private use area; UI Toolkit draws it from the font BuildPadGlyphs makes (tools/make-pad-glyphs.py
    // draws the pictures). Text is measured, wrapped and cached like any other. Test: -icons29Probe (Icons29Probe.cs).
    public static class PadGlyph
    {
        [System.Serializable] sealed class Picture { public string name; public int unicode,x,y,w,h,@base; }
        [System.Serializable] sealed class Sheet { public Picture[] items; }

        static Dictionary<string,string> all;
        internal static IReadOnlyDictionary<string,string> All {
            get{
                if(all!=null)return all;
                all=new Dictionary<string,string>(System.StringComparer.OrdinalIgnoreCase);
                var json=Resources.Load<TextAsset>("Glyphs/atlas");
                foreach(var p in JsonUtility.FromJson<Sheet>("{\"items\":"+json.text+"}").items)all[p.name]=((char)p.unicode).ToString();
                return all;
            }
        }

        internal static FontAsset Font=>Resources.Load<PanelTextSettings>("Glyphs/PadGlyphText").fallbackFontAssets[0];

        // Small text needs smaller copies of the pictures, and Unity's colour font atlas has none: put every picture in
        // it once and give the same texture its mip maps.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Sharpen(){
            InputSystem.onDeviceChange-=Changed;InputSystem.onDeviceChange+=Changed;
            var font=Font;
            if(!font.TryAddCharacters(string.Concat(All.Values),out string missing))Debug.LogError("Amherst glyphs: "+missing.Length+" pictures did not fit the font atlas");
            var atlas=font.atlasTexture;
            var pixels=atlas.GetPixels32();
            atlas.Reinitialize(atlas.width,atlas.height,TextureFormat.RGBA32,true);
            atlas.filterMode=FilterMode.Trilinear;atlas.mipMapBias=-.5f;
            atlas.SetPixels32(pixels);atlas.Apply(true);
        }

        // Order: Xbox, PlayStation, Switch, as Pad16Hints.Kind counts them.
        static readonly Dictionary<string,string[]> pads=new Dictionary<string,string[]>(System.StringComparer.OrdinalIgnoreCase){
            {"buttonSouth",new[]{"xb_a","ps_cross","sw_b"}},{"buttonEast",new[]{"xb_b","ps_circle","sw_a"}},
            {"buttonWest",new[]{"xb_x","ps_square","sw_y"}},{"buttonNorth",new[]{"xb_y","ps_triangle","sw_x"}},
            {"leftShoulder",new[]{"xb_lb","ps_l1","sw_l"}},{"rightShoulder",new[]{"xb_rb","ps_r1","sw_r"}},
            {"leftTrigger",new[]{"xb_lt","ps_l2","sw_zl"}},{"rightTrigger",new[]{"xb_rt","ps_r2","sw_zr"}},
            {"leftStickPress",new[]{"xb_ls","ps_l3","sw_ls"}},{"rightStickPress",new[]{"xb_rs","ps_r3","sw_rs"}},
            {"select",new[]{"xb_view","ps_create","sw_minus"}},{"start",new[]{"xb_menu","ps_options","sw_plus"}}
        };
        static readonly Dictionary<string,string> others=new Dictionary<string,string>(System.StringComparer.OrdinalIgnoreCase){
            {"touchpadButton","ps_touch"},{"leftStick","pad_left"},{"rightStick","pad_right"},{"dpad","pad_dpad"},
            {"dpad/up","pad_up"},{"dpad/down","pad_down"},{"dpad/left","pad_dleft"},{"dpad/right","pad_dright"},
            {"leftButton","mouse_left"},{"rightButton","mouse_right"},{"middleButton","mouse_middle"},{"scroll","mouse_wheel"},
            {"delta","mouse_move"},{"position","mouse_move"},{"backButton","mouse_back"},{"forwardButton","mouse_forward"}
        };

        // The picture of a control, from its path ("<Gamepad>/buttonSouth", "<Keyboard>/e"); null if none is drawn.
        internal static string Path(string path){
            if(string.IsNullOrEmpty(path))return null;
            int cut=path.IndexOf('/');
            if(cut<0)return null;
            string control=path.Substring(cut+1),name;
            if(path.StartsWith("<Keyboard>",System.StringComparison.OrdinalIgnoreCase))return Cap(control);
            if(pads.TryGetValue(control,out var kinds))name=kinds[Pad16Hints.Kind()];
            else if(!others.TryGetValue(control,out name)){
                int part=control.LastIndexOf('/');      // one direction of a stick
                if(part<0||!others.TryGetValue(control.Substring(0,part),out name))return null;
            }
            return All.TryGetValue(name,out var glyph)?glyph:null;
        }

        static void Changed(InputDevice device,InputDeviceChange change){
            if(change==InputDeviceChange.ConfigurationChanged&&device is Keyboard)Pad16Hints.Relabel();
        }

        // The keys that type a character, apart from the letters: the character, and the name of its cap.
        static readonly Dictionary<string,string> marks=new Dictionary<string,string>{
            {"`","backquote"},{"'","quote"},{";","semicolon"},{",","comma"},{".","period"},{"/","slash"},
            {"\\","backslash"},{"[","leftBracket"},{"]","rightBracket"},{"-","minus"},{"=","equals"}
        };

        // A key that types a character shows the one it types on the player's own layout; null if there is no cap for
        // that one, so that Unity's own name is shown.
        static string Cap(string control){
            if(control=="shift"||control=="ctrl"||control=="alt")control="left"+char.ToUpperInvariant(control[0])+control.Substring(1);
            bool typed=control.Length==1&&char.IsLetter(control[0])||marks.ContainsValue(control)||control.StartsWith("oem",System.StringComparison.OrdinalIgnoreCase);
            string shown=typed?(InputSystem.FindControl("<Keyboard>/"+control) as KeyControl)?.displayName:null;
            if(shown!=null&&shown.Length==1){      // a longer name is a placeholder, not a character of the layout
                string name=char.IsLetterOrDigit(shown[0])?shown:marks.TryGetValue(shown,out var mark)?mark:null;
                return name!=null&&All.TryGetValue("key_"+name,out var own)?own:null;
            }
            return All.TryGetValue("key_"+control,out var glyph)?glyph:null;
        }
    }
}
