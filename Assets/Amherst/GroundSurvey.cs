using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Offline bake only. A single scratch block reuses the same terrain
        // compositor and measured fields as a promoted street. Omit transient
        // tree-root contact. Keep the game tile window and player save intact.
        internal IEnumerator WriteGroundSurvey(string folder){
            const int n=512;
            var b=new Block{grove=new List<Tree>()};
            var save=new Texture2D(n,n,TextureFormat.RGBA32,false,false);
            var rt=TakePage(n);
            var scratch=new byte[WorldData.Pixels*WorldData.Pixels*4];
            var apron=new byte[290*290*4];
            var walk=new byte[290*290*4];
            var pixels=new byte[256*256*4];
            var list=File.ReadAllLines(Path.Combine(folder,"cells.csv"));
            int done=0;
            using(var file=new FileStream(Path.Combine(folder,"base.rgba"),FileMode.CreateNew,FileAccess.Write,FileShare.Read)){
                foreach(string line in list){
                    string[] pair=line.Split(',');
                    var key=new Vector2Int(int.Parse(pair[0]),int.Parse(pair[1]));
                    var origin=WorldData.Origin(key);
                    var tile=Data.Read(key,scratch,null,apron,walk,null,true);
                    if(tile.pixels==null)throw new InvalidDataException("Unknown terrain cell "+key);
                    b.tile=tile;
                    b.condition=tile.repairs?.field;b.frontage=tile.repairs?.frontage;b.mown=tile.garden?.bed;
                    groundMix.SetVector("_Tile",new Vector4(key.x,key.y,0,0));
                    WallProfile(origin);
                    var bank=BankMask(ShoreProfile(origin));
                    BindPavement(b);BindAprons(b);BindGroundwork(b);BindGarden(b);StampRoots(b,origin);
                    var old=RenderTexture.active;
                    Graphics.Blit(UploadTile(tile),rt,groundMix,0);
                    RenderTexture.active=rt;
                    save.ReadPixels(new Rect(0,0,n,n),0,0,false);
                    RenderTexture.active=old;
                    if(bank!=null)Destroy(bank);
                    // Average four samples in approximately linear light.
                    // Row zero is the north side of a block in world space.
                    var raw=save.GetRawTextureData<Color32>();
                    for(int j=0;j<256;j++)for(int i=0;i<256;i++){
                        int a=2*(i+j*n),k=4*(i+j*256);
                        var p=raw[a];var q=raw[a+1];var r=raw[a+n];var s=raw[a+n+1];
                        pixels[k]=SurveyMix(p.r,q.r,r.r,s.r);pixels[k+1]=SurveyMix(p.g,q.g,r.g,s.g);
                        pixels[k+2]=SurveyMix(p.b,q.b,r.b,s.b);pixels[k+3]=255;
                    }
                    file.Write(pixels,0,pixels.Length);
                    done++;
                    if(done%128==0)Debug.Log($"AMHERST survey {done}/{list.Length}");
                    if(done%12==0)yield return null;
                }
            }
            Destroy(save);ReturnPage(rt);
            Debug.Log($"AMHERST ground survey passed {done} pages");
        }
        static byte SurveyMix(byte a,byte b,byte c,byte d)=>(byte)(Mathf.Sqrt((a*a+b*b+c*c+d*d)*.25f)+.5f);
    }
}
