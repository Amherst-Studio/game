using System;
using UnityEngine;
using UnityEngine.UIElements;
using Button=UnityEngine.UIElements.Button;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Talk132Page=132;
        int talk132Mode,talk132Volume=10;
        bool talk132Loaded;
        string talk132Device="";
        Button talk132ModeButton,talk132GainButton,talk132SoundButton;
        Label talk132ModeHint,talk132DeviceName,talk132MeterLabel;
        int talk132SettingsStamp=-1;
        static readonly string[] talk132Modes={"Voice chat   /   Off","Push to talk","Open microphone"};
        static readonly string[] talk132Bars={"[             ]","[ |           ]","[ ||          ]","[ |||         ]","[ ||||        ]",
            "[ |||||       ]","[ ||||||      ]","[ |||||||     ]","[ ||||||||    ]","[ |||||||||   ]","[ ||||||||||  ]"};

        void Talk132Load(){
            if(talk132Loaded)return;
            talk132Loaded=true;
            if(testing)return;
            if(int.TryParse(U4Save.Get("talk132.mode"),out int mode))talk132Mode=Mathf.Clamp(mode,0,2);
            if(int.TryParse(U4Save.Get("talk132.volume"),out int volume))talk132Volume=Mathf.Clamp(volume,0,10);
            Echo17RealMic.Preferred=talk132Device=U4Save.Get("talk132.mic")??"";
        }

        void Talk132Save(){
            talk132SettingsStamp=-1;
            if(testing)return;
            U4Save.Set("talk132.mode",talk132Mode.ToString());
            U4Save.Set("talk132.volume",talk132Volume.ToString());
            U4Save.Set("talk132.mic",talk132Device);
            U4Save.Flush();
        }
        void Talk132Reset(){
            talk132Loaded=true;talk132MicMuted=false;talk132Mode=0;talk132Volume=10;
            Talk132Device("");Talk132Save();
        }
        void Talk132Device(string name){
            Talk132CloseMic();
            Echo17Host.Live?.Talk132ChangeDevice();
            Echo17RealMic.Preferred=talk132Device=name;
            talk132Retry=0;
        }
        void Talk132Choose(){
            var devices=Microphone.devices;
            int next=Array.IndexOf(devices,talk132Device)+1;
            Talk132Device(next<devices.Length?devices[next]:"");
            Talk132Save();
        }

        void Talk132ToggleMute(int id){
            if(id==Coop16Me||!Talk132Live(id))return;
            talk132Muted^=1<<id;
            if((talk132Muted&(1<<id))!=0)Talk132Silence(id);
        }

        void Talk132Options(){
            Talk132Load();
            talk132SettingsStamp=-1;
            var root=i2Root.Q("settings74");
            root.Q<Label>(className:"title").text="Sound and voice";
            var notes=root.Query<Label>(className:"explain74").ToList();
            talk132SoundButton=I2Bind("graphics-link",()=>{mute=!mute;talk132SettingsStamp=-1;});
            notes[0].text="Turn all game audio on or off.";
            talk132ModeButton=I2Bind("sound74",()=>{
                talk132Mode=(talk132Mode+1)%3;
                if(talk132Mode==0){
                    Talk132CloseMic();
                    for(int id=0;id<talk132Ears.Length;id++)Talk132Silence(id);
                }
                Talk132Save();
            });
            talk132ModeHint=notes[1];
            talk132GainButton=I2Bind("input74",()=>{talk132Volume=(talk132Volume+1)%11;Talk132Save();});
            notes[2].text="How loud other players sound nearby and on calls.";
            I2Bind("game74",Talk132Choose).text="Microphone";
            talk132DeviceName=notes[3];talk132DeviceName.enableRichText=false;
            I2Bind("gore80",()=>{talk132MicMuted=!talk132MicMuted;talk132SettingsStamp=-1;});
            talk132MeterLabel=notes[4];
            I2Bind("friends74",Coop16Open).text="Players";
            notes[5].text="Mute or unmute individual players in your session.";
            I2Bind("return74",I4Back);
            I2Bind("reset74",Talk132Reset).text="Reset voice";
            root.Q<Label>("note74").text="Your mic level appears in multiplayer. Change bindings in Controls.";
            talk132ModeButton.Focus();
        }
        void Talk132OptionsUpdate(){
            I5aText(talk132MeterLabel,!coop16On?"Join a session to check your mic.":talk132Mode==0?"Voice chat is off.":
                !talk132Opened?"Microphone unavailable":talk132Bars[Mathf.Clamp(Mathf.RoundToInt(talk132Meter*10),0,10)]);
            if(talk132SettingsStamp==Pad16Hints.Stamp)return;
            talk132SettingsStamp=Pad16Hints.Stamp;
            i2Root.Q<Label>("help74").text=MenuHint74();
            talk132SoundButton.text=mute?"Game sound   /   Off":"Game sound   /   On";
            talk132ModeButton.text=talk132Modes[talk132Mode];
            talk132ModeHint.text=Pad16.Text("Hold {Talk132} or {PadTalk132} + {PadTalk132Hold} to talk to people nearby. A call stays open, and only the people on it hear you.");
            talk132GainButton.text="Voice volume   /   "+(talk132Volume*10)+"%";
            talk132DeviceName.text=talk132Device.Length==0?"Default microphone":talk132Device;
            i2Root.Q<Button>("gore80").text=talk132MicMuted?"Unmute my mic":"Mute my mic";
        }
    }
}
