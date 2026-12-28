using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using FontAsset=UnityEngine.TextCore.Text.FontAsset;

// Makes the font that draws the control pictures from pad-glyphs.png and atlas.json (tools/make-pad-glyphs.py), and gives
// it to both UI Toolkit panels. Run again after the pictures change:
//   -executeMethod BuildPadGlyphs.Batch
// The font file holds the pictures as colour bitmaps (OpenType CBDT/CBLC, each a PNG), one character each.
public static class BuildPadGlyphs
{
    const string Home="Assets/Amherst/UI/Resources/Glyphs/";
    // Pixels in one em of the label's font. A cell of 96 is 1.5 em, so that a disc is 1.375 em: about 19 pixels beside
    // words of size 14, large enough to be seen as the button itself. It reaches a little past the line of Barlow.
    const int Em=48;
    const float Tall=1.5f,Middle=.35f;      // the middle of a capital, above the baseline

    [Serializable] sealed class Picture { public string name; public int unicode,x,y,w,h,@base; }
    [Serializable] sealed class Sheet { public Picture[] items; }

    [MenuItem("Amherst/Build control pictures")]
    public static void Make(){
        var list=new List<Picture>(JsonUtility.FromJson<Sheet>("{\"items\":"+File.ReadAllText(Home+"atlas.json")+"}").items);
        list.Sort((a,b)=>a.unicode.CompareTo(b.unicode));
        var sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
        sheet.LoadImage(File.ReadAllBytes("tools/pad-glyphs.png"));
        string ttf=Home+"PadGlyphs.ttf",fontPath=Home+"PadGlyphFont.asset",textPath=Home+"PadGlyphText.asset";
        File.WriteAllBytes(ttf,FontFile(list,sheet));
        AssetDatabase.ImportAsset(ttf,ImportAssetOptions.ForceSynchronousImport);
        var source=AssetDatabase.LoadAssetAtPath<Font>(ttf);
        FontEngine.InitializeFontEngine();
        var made=FontAsset.CreateFontAsset(source,Em,4,GlyphRenderMode.COLOR,2048,1024,AtlasPopulationMode.Dynamic,false);
        made.dynamicDataPersistence=DynamicDataPersistence.SessionOnly;
        var all=new StringBuilder();
        foreach(var p in list)all.Append((char)p.unicode);
        if(!made.TryAddCharacters(all.ToString(),out string missing))throw new Exception(missing.Length+" pictures did not go into the font atlas");
        made.ClearFontAssetData(true);
        // Written beside the old one and copied over its file: the meta file, and so what points at the font, stays.
        bool there=File.Exists(fontPath);
        string writePath=there?Home+"PadGlyphFontNew.asset":fontPath;
        made.name="PadGlyphFont";
        AssetDatabase.CreateAsset(made,writePath);
        made.name="PadGlyphFont";      // CreateAsset named it after the file
        made.atlasTextures[0].name="PadGlyphFont Atlas";made.material.name="PadGlyphFont Material";
        AssetDatabase.AddObjectToAsset(made.atlasTextures[0],made);AssetDatabase.AddObjectToAsset(made.material,made);
        EditorUtility.SetDirty(made);
        AssetDatabase.SaveAssets();
        if(there){
            File.Copy(writePath,fontPath,true);
            AssetDatabase.DeleteAsset(writePath);
            AssetDatabase.ImportAsset(fontPath,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
        }
        made=AssetDatabase.LoadAssetAtPath<FontAsset>(fontPath);
        var text=AssetDatabase.LoadAssetAtPath<PanelTextSettings>(textPath);
        if(text==null){text=ScriptableObject.CreateInstance<PanelTextSettings>();AssetDatabase.CreateAsset(text,textPath);}
        text.fallbackFontAssets=new List<FontAsset>{made};
        EditorUtility.SetDirty(text);
        foreach(string name in new[]{"AmherstPanel","Phone14Panel"}){
            var panel=AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Amherst/UI/Resources/"+name+".asset");
            panel.textSettings=text;
            EditorUtility.SetDirty(panel);
        }
        AssetDatabase.SaveAssets();
        UnityEngine.Object.DestroyImmediate(sheet);
        Debug.Log($"AMHERST pad glyphs: {list.Count} pictures, OK");
    }

    public static void Batch(){
        int code=0;
        try{Make();}catch(Exception e){Debug.LogException(e);code=1;}
        EditorApplication.Exit(code);
    }

    // One picture cut out of the sheet and scaled, averaged in premultiplied colour so that edges keep their own.
    static byte[] Png(Texture2D sheet,Picture p,int w,int h){
        var from=sheet.GetPixels32();
        var o=new Texture2D(w,h,TextureFormat.RGBA32,false);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            Vector4 sum=Vector4.zero;const int k=4;
            for(int j=0;j<k;j++)for(int i=0;i<k;i++){
                int sx=p.x+Mathf.Min(p.w-1,(int)((x+(i+.5f)/k)/w*p.w));
                int sy=sheet.height-p.y-p.h+Mathf.Min(p.h-1,(int)((y+(j+.5f)/k)/h*p.h));      // the sheet counts from the top
                Color c=from[sy*sheet.width+sx];
                sum+=new Vector4(c.r*c.a,c.g*c.a,c.b*c.a,c.a);
            }
            float a=Mathf.Max(sum.w,1e-5f);
            o.SetPixel(x,y,new Color(sum.x/a,sum.y/a,sum.z/a,sum.w/(k*k)));
        }
        var bytes=o.EncodeToPNG();UnityEngine.Object.DestroyImmediate(o);return bytes;
    }

    static void U16(List<byte> b,int v){b.Add((byte)(v>>8));b.Add((byte)v);}
    static void U32(List<byte> b,uint v){U16(b,(int)(v>>16));U16(b,(int)(v&0xFFFF));}
    static byte[] FontFile(List<Picture> list,Texture2D sheet){
        const int upem=1000;
        int count=list.Count,side=Mathf.RoundToInt(Em*Tall),top=Mathf.RoundToInt(Em*Middle+side*.5f),widest=0;
        int Unit(int px)=>Mathf.RoundToInt(px*(float)upem/Em);
        var tables=new SortedDictionary<string,List<byte>>(StringComparer.Ordinal);
        List<byte> T(string tag){var l=new List<byte>();tables.Add(tag,l);return l;}

        var data=T("CBDT");U32(data,0x00030000);
        var offsets=new List<uint>();var wide=new int[count];
        for(int i=0;i<count;i++){
            var p=list[i];
            int w=Mathf.RoundToInt(p.w*side/(float)p.h);wide[i]=w;widest=Mathf.Max(widest,w);
            offsets.Add((uint)data.Count-4);
            var png=Png(sheet,p,w,side);
            data.Add((byte)side);data.Add((byte)w);data.Add(0);data.Add((byte)top);data.Add((byte)w);      // height, width, left, top, advance
            U32(data,(uint)png.Length);data.AddRange(png);
        }
        offsets.Add((uint)data.Count-4);

        // One strike; glyph n+1 is picture n (glyph 0 is the empty one).
        var loc=T("CBLC");U32(loc,0x00030000);U32(loc,1);
        U32(loc,8+48);U32(loc,(uint)(8+8+4*offsets.Count));U32(loc,1);U32(loc,0);
        for(int i=0;i<2;i++){loc.Add((byte)top);loc.Add((byte)(sbyte)(top-side));loc.Add((byte)widest);for(int k=0;k<9;k++)loc.Add(0);}
        U16(loc,1);U16(loc,count);loc.Add(Em);loc.Add(Em);loc.Add(32);loc.Add(1);
        U16(loc,1);U16(loc,count);U32(loc,8);
        U16(loc,1);U16(loc,17);U32(loc,4);foreach(var o in offsets)U32(loc,o);

        // Characters to glyphs: one segment for each run of code points.
        var runs=new List<(int first,int last,int glyph)>();
        for(int i=0;i<count;i++){
            int u=list[i].unicode;
            if(runs.Count>0&&runs[runs.Count-1].last==u-1)runs[runs.Count-1]=(runs[runs.Count-1].first,u,runs[runs.Count-1].glyph);
            else runs.Add((u,u,i+1));
        }
        runs.Add((0xFFFF,0xFFFF,0));
        int segments=runs.Count,power=1,log=0;
        while(power*2<=segments){power*=2;log++;}
        var cmap=T("cmap");U16(cmap,0);U16(cmap,1);U16(cmap,3);U16(cmap,1);U32(cmap,12);
        U16(cmap,4);U16(cmap,16+8*segments);U16(cmap,0);U16(cmap,segments*2);U16(cmap,power*2);U16(cmap,log);U16(cmap,(segments-power)*2);
        foreach(var r in runs)U16(cmap,r.last);
        U16(cmap,0);
        foreach(var r in runs)U16(cmap,r.first);
        foreach(var r in runs)U16(cmap,(r.glyph-r.first)&0xFFFF);
        foreach(var r in runs)U16(cmap,0);

        int first=list[0].unicode,last=list[count-1].unicode,ascent=Unit(top),descent=Unit(top-side),most=Unit(widest);
        var os2=T("OS/2");U16(os2,4);U16(os2,most);U16(os2,400);U16(os2,5);U16(os2,0);
        foreach(int v in new[]{650,600,0,75,650,600,0,350,50,300})U16(os2,v);U16(os2,0);
        for(int i=0;i<10;i++)os2.Add(0);U32(os2,0);U32(os2,0x10000000);U32(os2,0);U32(os2,0);os2.AddRange(Encoding.ASCII.GetBytes("NONE"));
        U16(os2,0x40);U16(os2,first);U16(os2,last);U16(os2,ascent);U16(os2,descent);U16(os2,0);U16(os2,ascent);U16(os2,-descent);U32(os2,1);U32(os2,0);
        U16(os2,500);U16(os2,700);U16(os2,0);U16(os2,32);U16(os2,1);

        var head=T("head");U32(head,0x00010000);U32(head,0x00010000);U32(head,0);U32(head,0x5F0F3CF5);U16(head,3);U16(head,upem);
        for(int i=0;i<16;i++)head.Add(0);U16(head,0);U16(head,descent);U16(head,most);U16(head,ascent);U16(head,0);U16(head,8);U16(head,2);U16(head,0);U16(head,0);
        var hhea=T("hhea");U32(hhea,0x00010000);U16(hhea,ascent);U16(hhea,descent);U16(hhea,0);U16(hhea,most);for(int i=0;i<3;i++)U16(hhea,0);U16(hhea,1);
        for(int i=0;i<7;i++)U16(hhea,0);U16(hhea,count+1);
        var hmtx=T("hmtx");U16(hmtx,0);U16(hmtx,0);for(int i=0;i<count;i++){U16(hmtx,Unit(wide[i]));U16(hmtx,0);}
        var maxp=T("maxp");U32(maxp,0x00010000);U16(maxp,count+1);U16(maxp,0);U16(maxp,0);U16(maxp,0);U16(maxp,0);U16(maxp,2);for(int i=0;i<8;i++)U16(maxp,0);
        var names=T("name");var texts=new[]{(1,"PadGlyphs"),(2,"Regular"),(3,"PadGlyphs"),(4,"PadGlyphs"),(6,"PadGlyphs")};
        U16(names,0);U16(names,texts.Length);U16(names,6+12*texts.Length);int at=0;
        foreach(var (id,s) in texts){U16(names,3);U16(names,1);U16(names,0x409);U16(names,id);U16(names,s.Length*2);U16(names,at);at+=s.Length*2;}
        foreach(var (_,s) in texts)names.AddRange(Encoding.BigEndianUnicode.GetBytes(s));
        var post=T("post");U32(post,0x00030000);for(int i=0;i<7;i++)U32(post,0);

        uint Sum(List<byte> b){uint s=0;for(int i=0;i<b.Count;i+=4)s+=((uint)b[i]<<24)|((uint)(i+1<b.Count?b[i+1]:0)<<16)|((uint)(i+2<b.Count?b[i+2]:0)<<8)|(uint)(i+3<b.Count?b[i+3]:0);return s;}
        var file=new List<byte>();power=1;log=0;while(power*2<=tables.Count){power*=2;log++;}
        U32(file,0x00010000);U16(file,tables.Count);U16(file,power*16);U16(file,log);U16(file,(tables.Count-power)*16);
        uint offset=(uint)(12+16*tables.Count);
        foreach(var (tag,b) in tables){file.AddRange(Encoding.ASCII.GetBytes(tag));U32(file,Sum(b));U32(file,offset);U32(file,(uint)b.Count);offset+=(uint)((b.Count+3)&~3);}
        int headAt=0;
        foreach(var (tag,b) in tables){if(tag=="head")headAt=file.Count;file.AddRange(b);while(file.Count%4!=0)file.Add(0);}
        uint check=0xB1B0AFBA-Sum(file);var end=new List<byte>();U32(end,check);for(int i=0;i<4;i++)file[headAt+8+i]=end[i];
        return file.ToArray();
    }
}
