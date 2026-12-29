using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Amherst.TownSound;

namespace Amherst
{
    public sealed partial class TownAudio
    {
        // Bound simultaneous decoders and release the temporary Unity clips behind the loading card.
        internal IEnumerator LoadCars75(){
            string path=Path.Combine(folder,"cars");
            string book=Path.Combine(path,"cars.json");
            var list=File.Exists(book)?Json.List(Json.Map(Json.Read(File.ReadAllText(book)))["sounds"]):new System.Collections.Generic.List<object>();
            if(list.Count==0)Debug.LogError("AMHERST car sounds are missing: "+path);
            var requests=new UnityWebRequest[6];
            var cars=new Cars75();
            try{
                for(int i=0;i<list.Count;i+=requests.Length){
                    int count=Math.Min(requests.Length,list.Count-i);
                    for(int j=0;j<count;j++){
                        string file=Json.Str(Json.Map(list[i+j]),"name")+".ogg";
                        var req=requests[j]=UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.Combine(path,file)).AbsoluteUri,AudioType.OGGVORBIS);
                        ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio=false;
                        req.SendWebRequest();
                    }
                    for(int j=0;j<count;j++){
                        var req=requests[j];
                        while(!req.isDone)yield return null;
                        // One bad file costs one sound. Thrown from here it would hold the loading screen for good.
                        if(req.result!=UnityWebRequest.Result.Success){Debug.LogError("AMHERST car sound: "+req.error);req.Dispose();requests[j]=null;continue;}
                        var clip=DownloadHandlerAudioClip.GetContent(req);
                        try{
                            while(clip.loadState==AudioDataLoadState.Loading)yield return null;
                            var data=new float[clip.samples];
                            if(clip.channels!=1||(clip.frequency!=48000&&clip.frequency!=44100)||!clip.GetData(data,0)){Debug.LogError("AMHERST car sound unusable: "+Json.Str(Json.Map(list[i+j]),"name"));continue;}
                            // Keep the bank clock independent of the source file rate.
                            var pcm=new short[(int)((long)data.Length*48000/clip.frequency)];
                            for(int k=0;k<pcm.Length;k++){
                                double pos83=k*(double)clip.frequency/48000;
                                int h83=(int)pos83;
                                float value83=Mathf.Lerp(data[h83],data[Math.Min(h83+1,data.Length-1)],(float)(pos83-h83));
                                pcm[k]=(short)Mathf.Clamp(value83*32767,-32767,32767);
                            }
                            cars.Add75(Json.Map(list[i+j]),pcm);
                        }finally{UnityEngine.Object.Destroy(clip);}
                        req.Dispose();requests[j]=null;
                    }
                    yield return null;
                }
                while(phase==0)yield return null;
                if(phase==1){
                    d.Install75(cars);
                    Prepare23(d.bank);
                    ready75=true;
                }
            }finally{foreach(var req in requests)req?.Dispose();}
        }
        bool ready75;
    }
}
