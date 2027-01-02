using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UIElements;

// Builds the game on URP. Converted town cells go into the build as scenes of their own.
public static class BuildAmherst {
    const string MainScene="Assets/Amherst.unity";
    [MenuItem("Amherst/Build for Apple Silicon")]
    public static void Mac(){
        var scenes=Ready();
        bool preview=Environment.GetEnvironmentVariable("AMHERST_PREVIEW")=="bridges";
        var options=BuildOptions.CompressWithLz4;
        if(Environment.GetEnvironmentVariable("AMHERST_TRACE")=="1"){
            if(!preview)throw new BuildFailedException("Use a preview player for the state trace");
            options|=BuildOptions.Development;
        }
        // The built-in tests are only in a player that asks for them. The game people install is built without.
        bool tests=Tests23;
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            extraScriptingDefines=tests?new[]{"AMHERST_TESTS"}:null,
            scenes=scenes,
            locationPathName=Path.GetFullPath(preview?"../Amherst Bridges.app":"../Amherst.app"),
            target=BuildTarget.StandaloneOSX,options=options
        });
        Debug.Log($"AMHERST build {report.summary.result}, {report.summary.totalSize/1048576} MiB, {report.summary.totalTime.TotalSeconds:F1} s");
        if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Mac build failed");
    }
    [MenuItem("Amherst/Prepare menu panel")]
    public static void PrepareMenuPanel(){
        const string root="Assets/Amherst/UI/Resources/";
        const string path=root+"AmherstPanel.asset";
        var theme=AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(root+"Amherst.tss");
        if(!theme||!AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(root+"AmherstMenus.uxml")
            ||!AssetDatabase.LoadAssetAtPath<StyleSheet>(root+"Screens.uss"))
            throw new BuildFailedException("Missing Amherst menu layout or styles in "+root);

        // Both panels render private-use characters from PadGlyph. A fresh checkout
        // must work without first regenerating the icon font in BuildPadGlyphs.
        var text=AssetDatabase.LoadAssetAtPath<PanelTextSettings>(root+"Glyphs/PadGlyphText.asset");
        var font=AssetDatabase.LoadAssetAtPath<UnityEngine.TextCore.Text.FontAsset>(root+"Glyphs/PadGlyphFont.asset");
        if(!text||!font||text.fallbackFontAssets==null||text.fallbackFontAssets.Count==0||text.fallbackFontAssets[0]!=font)
            throw new BuildFailedException("Missing control icons. Check PadGlyphText and its first fallback PadGlyphFont in "+root+"Glyphs/");

        var panel=AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
        if(!panel){
            panel=ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel,path);
        }
        panel.themeStyleSheet=theme;
        panel.textSettings=text;
        panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution=new Vector2Int(1280,720);
        panel.screenMatchMode=PanelScreenMatchMode.Expand;
        EditorUtility.SetDirty(panel);
        AssetDatabase.SaveAssetIfDirty(panel);
        I5bPreparePhonePanel(root,theme,text);
    }

    static void I5bPreparePhonePanel(string root,ThemeStyleSheet theme,PanelTextSettings text){
        if(!AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(root+"Phone14.uxml")
            ||!AssetDatabase.LoadAssetAtPath<StyleSheet>(root+"Phone14Styles.uss"))
            throw new BuildFailedException("Missing phone layout or styles in "+root);
        string path=root+"Phone14Panel.asset";
        var panel=AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
        if(!panel){
            panel=ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel,path);
        }
        panel.themeStyleSheet=theme;
        panel.textSettings=text;
        panel.scaleMode=PanelScaleMode.ConstantPixelSize;
        panel.scale=2;
        panel.clearColor=true;
        panel.colorClearValue=Color.clear;
        panel.clearDepthStencil=true;
        EditorUtility.SetDirty(panel);
        AssetDatabase.SaveAssetIfDirty(panel);
    }

    internal static bool Tests23=>Environment.GetEnvironmentVariable("AMHERST_TESTS")=="1";
    internal static string[] Ready(bool server=false){
        if(!server){
            const string folder="Assets/StreamingAssets/Sound";
            try{Amherst.TownSound.Bank.Load23(folder);}
            catch(Exception e){
                string message="Incomplete town sound bank in "+folder+". Run scripts/restore-assets. "+e.Message;
                if(!Tests23)throw new BuildFailedException(message);
                Debug.LogWarning(message);
            }
        }
        PrepareMenuPanel();
        Amherst.Town.UrpSetup.Apply();
        PlayerSettings.fullScreenMode=UnityEngine.FullScreenMode.FullScreenWindow;PlayerSettings.resizableWindow=true;
        PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;PlayerSettings.enableFrameTimingStats=true;
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(MainScene,true)};
        AssetDatabase.SaveAssets();
        return EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
    }
    // For the build queue (tools/bake.sh): builds and closes Unity.
    public static void Lab(){
        try{Mac();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);Debug.Log("AMHERST build FAILED");EditorApplication.Exit(1);}
    }
}
