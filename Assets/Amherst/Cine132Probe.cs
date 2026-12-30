#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int cine132Failures;
        void Cine132Check(bool ok,string label){
            if(!ok)cine132Failures++;
            Debug.Log("PROBE "+(ok?"PASS ":"FAIL ")+"cine132 "+label);
        }

        // Visit both marks without completing jobs, paying the player or changing the clock.
        IEnumerator Cine132Probe(){
            Require(missions13!=null,"cine132 mission book missing");
            string[] args=Environment.GetCommandLineArgs();
            int option=Array.IndexOf(args,"-cine132Only");
            string only=option>=0&&option+1<args.Length?args[option+1]:null;
            string folder=Path.Combine(TestFolder,"cine132");
            Directory.CreateDirectory(folder);
            page=0;
            Array.Fill(missions13.Offered,true);
            missions13.Still(3600);
            int pictures=0,scenes=0;
            foreach(var activity in missions13Book.Activities)
                Cine132Check(Cine132Find(activity.Id)>=0,activity.Id+" in shot table");
            for(int i=0;i<Cine132Book.Length;i++){
                var row=Cine132Book[i];
                if(only!=null&&only!=row.id)continue;
                int job=missions13Book.Find(row.id);
                var a=job<0?null:missions13Book.Activities[job];
                if(a==null&&row.id!="cvs"){Cine132Check(false,row.id+" missing");continue;}
                for(int phase=0;phase<2;phase++){
                    bool end=phase==1;
                    string name=row.id+(end?"-end":"-open");
                    var at=CandidoSpot;
                    if(a!=null){
                        int place=missions13Book.FindPlace(end?row.finish:row.start);
                        if(place<0){Cine132Check(false,name+" place");continue;}
                        at=Missions13Kerb(missions13Book.Places[place]);
                    }
                    Cine132Stop();StopTalk32();
                    introShotVisited=true;introShotSite=at;
                    missions13Offer=missions13Later=-1;
                    missions13SaidLeft=0;
                    Place(at,0);
                    yield return Settle(6);
                    bool placed=false;
                    for(int take=0;take<8&&!placed;take++){
                        var look=WorldData.Direction(take*Mathf.PI/4);
                        var stand=at-look*2.15f;
                        if(!Missions13Free(stand)||ParkedAt(stand,.4f))continue;
                        Place(stand,WorldData.Heading(look));
                        ParkAside(stand-look*14,look);
                        walking=true;SetView33(0);Pose(1);
                        yield return Settle(5);
                        if(cine132Seen!=null)cine132Seen[2*i+phase]=0;
                        Cine132Queue(i,end,at);
                        yield return null;
                        placed=Cine132Active;
                        if(!placed)Cine132Stop();
                    }
                    if(!placed){Cine132Check(false,name+" no clear pair");continue;}
                    scenes++;
                    yield return new WaitForEndOfFrame();
                    Cine132Check(cine134CutFrame==Time.frameCount&&Blur129.cut&&!gfx15Blur.active&&
                        Hud.GameOpacity36==0&&Hud.VisibleLayers36(out _,"","")=="caption36",name+" first frame");
                    if(a==null){
                        Missions13Said(cine132Who,end?Cine132CandidoEnd:Cine132CandidoHello,5);
                    }else if(end||row.step){
                        var line=end?a.Ending[0]:a.Steps[0].Lines[0];
                        string text=a.Texts[line.Text];
                        foreach(var pick in a.Picks)
                            for(int n=0;n<pick.Count;n++)
                                text=text.Replace("{"+pick.Id+"."+(n+1)+"}",missions13Book.Places[pick.From[n]].Label);
                        Missions13Said(cine132Who,text,A13.Engine.Reading(text));
                    }
                    var saved=parked;
                    int weapon=arms29Held,count=cine132Count;
                    float health=street13Health;
                    Street13Hurt(1);
                    Cine132Check(street13Health==health&&!GameOwnsInput&&cine132Length>=5&&cine132Length<=12,name+" protection and duration");
                    for(int cut=0;cut<count;cut++){
                        if(!Cine132Active)break;
                        float fraction=cut==0?.16f:cut==count-1?1-1/cine132Length:cine132End?.52f:.38f;
                        cine132Time=fraction*cine132Length;
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        if(!Cine132Active||cine132Cut!=cut){Cine132Check(false,name+" missed cut "+cut);break;}
                        Cine132Check(Hud.GameOpacity36==0&&Blur129.cut&&!gfx15Blur.active&&
                            Time.frameCount-cine134CutFrame<=(cut==0?1:0),name+" HUD and shutter "+cut);
                        var uv=lens.WorldToViewportPoint(EyesTalk32(cine132Body.rig));
                        string file=name+"-"+cut+"-"+cine132Shots[cut].angle+".png";
                        Cine132Check(uv.z>0&&uv.x>.04f&&uv.x<.96f&&uv.y>.09f&&uv.y<.91f&&
                            Cine132Clear(new ViewTalk32(lens),cine132Shots[cut].angle),file+" sight and framing");
                        var image=CaptureView();
                        if(!image){Cine132Check(false,file+" no image");continue;}
                        try{File.WriteAllBytes(Path.Combine(folder,file),image.EncodeToPNG());pictures++;}
                        finally{Destroy(image);}
                    }
                    if(scenes<=2&&Cine132Active){
                        cine132Time=cine132Length-2;
                        yield return Cine132SkipProbe(end);
                    }
                    Cine132Stop();
                    Cine132Queue(i,end,at);
                    Cine132Check(cine132Row<0&&!shotCamera&&weapon==arms29Held&&saved==parked,name+" repeat and release");
                    yield return null;
                }
            }
            Cine132Check(scenes==(only==null?Cine132Book.Length*2:2)&&pictures>=2*scenes,"coverage");
            Debug.Log($"AMHERST cine132 done scenes={scenes} pictures={pictures} failures={cine132Failures} folder={folder}");
        }
        IEnumerator Cine132SkipProbe(bool pad){
            InputDevice device=pad?InputSystem.AddDevice<Gamepad>():InputSystem.AddDevice<Keyboard>();
            try{
                void Press(bool down){
                    if(pad)InputSystem.QueueStateEvent(device,down?new GamepadState(GamepadButton.East):new GamepadState());
                    else InputSystem.QueueStateEvent(device,down?new KeyboardState(Actions.Legacy(Cmd.Phone)):new KeyboardState());
                }
                Press(true);yield return null;
                Press(false);yield return null;
                Cine132Check(Cine132Active&&cine132Held==0,device.layout+" tap resets the ring");
                Press(true);yield return new WaitForSecondsRealtime(.95f);
                Cine132Check(!Cine132Active&&!shotCamera&&page==0&&!up14,device.layout+" local hold releases camera");
                Press(false);yield return null;
            }finally{InputSystem.RemoveDevice(device);}
        }
    }
}
#endif
