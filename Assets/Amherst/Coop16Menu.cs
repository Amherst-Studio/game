using System;
using UnityEngine;
using Amherst.Net16;

// "Play together" from the pause menu, the line in the HUD, and the command line:
// -coop16Host <port> <code>   -coop16Join <address:port> <code>   -coop16Name <name>
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Coop16PageId=31;
        string coop16MyName="Player",coop16Address="",coop16JoinAddress="",coop16JoinCode="";
        int coop16Field;                                   // 1 name, 2 address, 3 code

        void Coop16Boot(){
            if(coop16ServerOn){Coop16ServerBoot();return;}
            if(Valley.Off("coop"))return;
            coop16MyName=Coop16UserName();
            coop16JoinAddress=PlayerPrefs.GetString("coop16.address","");
            var args=Environment.GetCommandLineArgs();
            int host=Array.IndexOf(args,"-coop16Host"),join=Array.IndexOf(args,"-coop16Join");
            if(host>=0&&host+2<args.Length&&int.TryParse(args[host+1],out int port)){coop16MyName="Host";Coop16Host(port,args[host+2].ToUpperInvariant());}
            else if(join>=0&&join+2<args.Length){
                int duo=Array.IndexOf(args,"-coop16Duo");
                if(duo>=0&&duo+1<args.Length)int.TryParse(args[duo+1],out coop16Duo);
                coop16MyName="Guest"+(coop16Duo>0?coop16Duo.ToString():"");coop16JoinAddress=args[join+1];coop16JoinCode=args[join+2].ToUpperInvariant();
                // The probe tries a wrong code itself before the right one.
                if(!Valley.Has("-coop16Probe"))Coop16JoinTyped();
            }
            Coop16ProbeStart();
        }
        void Coop16JoinTyped(){
            if(!Net16Address.TryParse(coop16JoinAddress.Trim(),Net16Session.DefaultPort,out var address)){coop16Why="Type an address like 192.168.1.20";return;}
            Coop16Join(address,coop16JoinCode);
        }
        void Coop16Open(){
            page=Coop16PageId;coop16Field=0;coop16Why="";
            if(Keys!=null){Keys.onTextInput-=Coop16Type;Keys.onTextInput+=Coop16Type;}
        }
        void Coop16ClosePage(int to){
            page=to;coop16Field=0;
            if(Keys!=null)Keys.onTextInput-=Coop16Type;
            if(coop16!=null&&coop16.State==Net16State.Searching)Coop16Stop();
        }
        void Coop16Type(char c){
            if(page!=Coop16PageId){if(Keys!=null)Keys.onTextInput-=Coop16Type;return;}
            if(coop16Field==1){coop16MyName=Coop16Edit(coop16MyName,c,16,c>=32&&c<127);}
            else if(coop16Field==2){coop16JoinAddress=Coop16Edit(coop16JoinAddress,c,40,char.IsLetterOrDigit(c)||c=='.'||c==':');}
            else if(coop16Field==3){coop16JoinCode=Coop16Edit(coop16JoinCode,char.ToUpperInvariant(c),Net16Session.CodeLength,c<127&&char.IsLetterOrDigit(c));}
        }
        static string Coop16Edit(string text,char c,int most,bool fits){
            if(c=='\b')return text.Length>0?text.Substring(0,text.Length-1):text;
            return fits&&text.Length<most?text+c:text;
        }

        void Coop16PauseButton(Rect panel){
            if(Valley.Off("coop"))return;
            if(Button(coop16On?"PLAYERS":"PLAY TOGETHER",new Rect(panel.x+292,panel.y+36,176,42),coop16On))Coop16Open();
        }
        void Coop16Box(string name,ref string value,int field,float x,float y,float w){
            Text(name,x,y-24,w,22,14,Mint,bold);
            var r=new Rect(x,y,w,40);
            Fill(r.x,r.y,r.width,r.height,coop16Field==field?new Color(.2f,.29f,.33f):new Color(.09f,.14f,.17f));
            Text(coop16Field==field?value+"_":value,x+12,y,w-20,40,20,Milk,bold);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)||Pad16.Field(name,r))coop16Field=field;
        }
        bool Coop16PageDraw(){
            if(page!=Coop16PageId)return false;
            var state=coop16==null?Net16State.Off:coop16.State;
            Fill(0,0,W,H,Glass);
            float left=(W-788)/2,top=(H-594)/2;
            Fill(left,top,788,594,Ink);
            Text("Play together",left+42,top+10,520,80,50,Gold,script);
            Right("2 TO 4 PLAYERS",left+354,top+40,393,37,17,Muted,bold);
            if(state==Net16State.Hosting){
                Text("YOUR ADDRESS",left+44,top+108,340,22,14,Mint,bold);
                Text(coop16Address+" : "+coop16.Port,left+44,top+132,360,40,26,Milk,bold);
                Text("SESSION CODE",left+430,top+108,300,22,14,Mint,bold);
                Text(coop16.Code,left+430,top+128,300,48,38,Gold,bold);
                Text("Give both to your friends. The port is UDP.",left+44,top+180,700,24,16,Muted);
                Coop16Players(left,top+224,true);
                if(Button("END THE GAME",new Rect(left+522,top+520,223,48)))Coop16Stop();
            }else if(state==Net16State.Joined){
                Text("In "+coop16.Peers[0].Name+"'s game",left+44,top+120,700,40,26,Milk,bold);
                Coop16Players(left,top+200,false);
                if(Button("LEAVE",new Rect(left+522,top+520,223,48))){Coop16Stop();Coop16Say("You left the game");}
            }else if(state==Net16State.Joining){
                Text(coop16Why,left+44,top+180,700,40,24,Milk,bold);
                if(Button("CANCEL",new Rect(left+522,top+520,223,48))){Coop16Stop();coop16Why="";}
            }else{
                Coop16Box("YOUR NAME",ref coop16MyName,1,left+44,top+134,240);
                if(Button("HOST A GAME",new Rect(left+310,top+132,210,44),true)){Coop16Keep();Coop16Host(Net16Session.DefaultPort);}
                if(Button(state==Net16State.Searching?"LOOKING ...":"FIND ON THIS NETWORK",new Rect(left+536,top+132,209,44))){Coop16Keep();Coop16Search();}
                Coop16Box("SESSION CODE",ref coop16JoinCode,3,left+44,top+216,150);
                Coop16Box("ADDRESS",ref coop16JoinAddress,2,left+214,top+216,306);
                if(Button("JOIN BY ADDRESS",new Rect(left+536,top+214,209,44))){Coop16Keep();Coop16JoinTyped();}
                Text(coop16Why,left+44,top+270,700,28,18,Gold,bold);
                if(state==Net16State.Searching){
                    if(coop16.Found.Count==0)Text("No games found yet. The host must be on the same network.",left+44,top+310,700,30,17,Muted);
                    for(int i=0;i<coop16.Found.Count&&i<4;i++){
                        var f=coop16.Found[i];float y=top+306+48*i;
                        Fill(left+44,y+42,701,1,new Color(.4f,.5f,.6f,.3f));
                        Text($"{f.Name}   {f.Address.Host}   {f.Players} / 4{(f.SameContent?"":"   different version")}",left+48,y,520,40,19,Milk,bold);
                        if(f.SameContent&&f.Players<4&&Button("JOIN",new Rect(left+620,y+2,125,36))){
                            coop16JoinAddress=f.Address.ToString();Coop16Keep();
                            if(Net16Session.GoodCode(coop16JoinCode)){Coop16Join(f.Address,coop16JoinCode);break;}
                            coop16Why="Type the host's session code first";coop16Field=3;
                        }
                    }
                }
            }
            if(Button("BACK",new Rect(left+44,top+520,209,48)))Coop16ClosePage(3);
            if(coop16On&&Button("PLAY",new Rect(left+270,top+520,235,48),true))Coop16ClosePage(0);
            // Escape, seen by the game's own loop, turns this page into no page at all.
            return true;
        }
        void Coop16Keep(){
            coop16MyName=Net16Session.CleanName(coop16MyName);
            PlayerPrefs.SetString("coop16.name",coop16MyName);
            PlayerPrefs.SetString("coop16.address",coop16JoinAddress);
        }
        void Coop16Players(float left,float top,bool host){
            Text("PLAYERS",left+44,top,300,22,14,Mint,bold);
            int row=0;
            for(int id=0;id<Net16Session.MaxPeers;id++){
                string name;float ping;
                if(host){var p=coop16.Peers[id];if(!p.Live)continue;name=p.Name;ping=p.Ping;}
                else{var g=coop16Guests[id];if(!g.here&&id!=Coop16Me)continue;name=id==Coop16Me?coop16MyName:g.name;ping=id==Coop16Me?coop16.Peers[0].Ping:g.ping;}
                float y=top+30+50*row++;
                Fill(left+44,y+6,26,26,coop16Colors[id]);
                Text(name+(id==Coop16Me?"   (you)":id==0?"   (host)":""),left+86,y,380,40,22,Milk,bold);
                Right(id==0?"":Mathf.RoundToInt(ping)+" ms",left+440,y,110,40,17,Muted,bold);
                if(host&&id!=0&&Button("KICK",new Rect(left+620,y+2,125,36))){coop16.Kick(id);break;}
                Fill(left+44,y+44,701,1,new Color(.4f,.5f,.6f,.3f));
            }
        }
        void Coop16Hud(){
            Coop16Names();
            if(Time.unscaledTime<coop16LineUntil&&coop16Line.Length>0){
                Fill(W-386,96,362,34,new Color(.018f,.03f,.044f,.85f));
                Center(coop16Line,W-386,96,362,34,15,Milk,bold);
            }
        }
    }
}
