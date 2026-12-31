using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        [System.Serializable]
        sealed class Life21Lines {
            public Life21Bank[] banks=null;
        }
        [System.Serializable]
        sealed class Life21Bank {
            public string key=null;
            public string[] lines=null;
        }
        static volatile Dictionary<string,string[]> life21Text;
        static bool life21Loading;
        readonly string[] life21Recent=new string[40];
        int life21Next,life21Choice;

        static void Life21LoadLines(){
            if(life21Loading||!Life21On)return;
            life21Loading=true;
            Life21ReadLines(Path.Combine(Application.streamingAssetsPath,"Activities","life21.json"));
        }
        // Keep the captured path in the one-shot method. A closure in the
        // tick guard can allocate even on calls that return immediately.
        static void Life21ReadLines(string path){
            Task.Run(()=>{
                try{
                    var source=JsonUtility.FromJson<Life21Lines>(File.ReadAllText(path));
                    if(source?.banks==null)return;
                    var text=new Dictionary<string,string[]>(System.StringComparer.Ordinal);
                    foreach(var bank in source.banks)
                        if(bank?.key!=null&&bank.lines!=null&&bank.lines.Length!=0)text[bank.key]=bank.lines;
                    life21Text=text;
                }catch(System.Exception){ /* Optional subtitles. No retry in the frame loop. */ }
            });
        }
        partial void Life21Say(int actor,string key,ref bool said){
            said=false;
            if(Life21Has(actor,out var f))said=Life21SpeakLine(life21Cast[actor].slot,f,key);
        }
        bool Life21SpeakLine(int slot,Folk f,string key){
            var text=life21Text;
            if(!Life21On||!Coop29OwnCrowd||text==null||key==null||!text.TryGetValue(key,out var lines)||
                f.rag!=null||(f.map-Coop29Nearest(f.map)).sqrMagnitude>40*40)return false;
            var host=Talk16Host.Instance;
            if(host==null&&!coop16On)return false;
            // Only substitute lines that make sense on either side of the argument.
            string cue76=key switch{
                "rage.exit" or "rage.knock" or "shove"=>Fight76,
                "spill.b"=>Bump76,"giveup" when f.guns27HurtId==f.id=>Hurt76,
                "run" when f.flee>0=>Run76,_=>null
            };
            if(cue76!=null&&(f.wear&Child22)==0){
                var take76=Voice76.Pick76(cue76,Cast76(f));
                if(take76!=null){
                    if(coop16On)return Coop29Speak(1,f.id,f.map,take76.text,take76.clip.length,Face315Partner:f.life21 is 1 or 2 or 3);
                    if(host.Life21Speak(slot,f.id,take76.text,take76.clip.length)){
                        Speak76(slot,take76);return true;
                    }
                }
            }
            int first=Valley.HashInt(unchecked(++life21Choice*197+f.id),lines.Length);
            for(int k=0;k<lines.Length;k++){
                string line=lines[(first+k)%lines.Length];
                // Keep the fast single-line path through Talk16Wrap.
                if(string.IsNullOrEmpty(line)||line.Length>Talk16Host.Talk16MaxLineChars)continue;
                bool repeated=false;
                foreach(string recent in life21Recent)if(recent==line){repeated=true;break;}
                if(repeated)continue;
                bool said=coop16On?Coop29Speak(1,f.id,f.map,line,3,Face315Partner:f.life21 is 1 or 2 or 3):host.Life21Speak(slot,f.id,line);
                if(said){
                    life21Recent[life21Next]=line;
                    life21Next=(life21Next+1)%life21Recent.Length;
                }
                return said;
            }
            return false;
        }
    }
}
