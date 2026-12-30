using System;
using UnityEngine;
using Amherst.Net16;
using UnityEngine.UIElements;
using UiButton=UnityEngine.UIElements.Button;

// "Play together" from the pause menu, the line in the HUD, and the command line:
// -coop16Host <port> <code>   -coop16Join <address:port> <code>   -coop16Name <name>
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Coop16PageId=31;
        string coop16MyName="Player",coop16Address="",coop16JoinAddress="",coop16JoinCode="";

        void Coop16Boot(){
            if(coop16ServerOn){Coop16ServerBoot();return;}
            coop16MyName=Coop16UserName();
            coop16JoinAddress=PlayerPrefs.GetString("coop16.address","");
            var args=Environment.GetCommandLineArgs();
            int host=Array.IndexOf(args,"-coop16Host"),join=Array.IndexOf(args,"-coop16Join");
            if(host>=0&&host+2<args.Length&&int.TryParse(args[host+1],out int port)){coop16MyName="Host";Coop16Host(port,args[host+2].ToUpperInvariant());}
            else if(join>=0&&join+2<args.Length){
                coop16MyName="Guest";Coop16ProbeName(args);coop16JoinAddress=args[join+1];coop16JoinCode=args[join+2].ToUpperInvariant();
                // The probe tries a wrong code itself before the right one.
                if(!Valley.Probe("-coop16Probe"))Coop16JoinTyped();
            }
            Coop16ProbeStart();
        }
        Net16Session resolving126;
        async void Coop16JoinTyped(){
            var lookup=Net16Address.Resolve126(coop16JoinAddress,Net16Session.DefaultPort);
            if(lookup==null){coop16Why="Type an address like 192.168.1.20";return;}
            string code=coop16JoinCode;
            bool menu=page==Coop16PageId;
            // Cancel, Back and a new session all retire the old lookup.
            var pending=resolving126=lookup.IsCompleted?null:Coop16Session();
            if(pending!=null)coop16Why="Looking up "+coop16JoinAddress+" ...";
            var address=await lookup;
            if(this==null||pending!=null&&pending!=coop16)return;
            resolving126=null;
            if(menu&&page!=Coop16PageId){Coop16Stop();return;}
            if(address.Port==0){Coop16Stop();coop16Why="Could not find that host";return;}
            bool startup=joining72;
            if(Coop16Join(address,code)&&startup)joining72=true;
        }
        void Coop16Open(){
            page=Coop16PageId;coop16Why="";
        }
        void Coop16ClosePage(int to){
            page=to;
            if(coop16!=null&&(coop16.State==Net16State.Searching||coop16==resolving126))Coop16Stop();
            resolving126=null;
        }
        TextField i5aName,i5aAddress,i5aCode;
        VisualElement i5aLobby,i5aHosting,i5aPlayers,i5aFound;
        Label i5aWhy,i5aHostAddress,i5aHostCode,i5aJoined,i5aJoining,i5aEmpty;
        UiButton i5aSearch,i5aStop,i5aPlay,i5aBack;
        readonly int[] i5aPeerIds=new int[Net16Session.MaxPeers];

        TextField I5aCoopField(string id,string value,int limit,Func<char,bool> valid,Action<string> save){
            var field=i2Root.Q<TextField>(id);
            field.maxLength=limit;
            field.SetValueWithoutNotify(value);
            field.RegisterValueChangedCallback(ev=>{
                var clean=new System.Text.StringBuilder(limit);
                foreach(char c in ev.newValue)if(valid(c)&&clean.Length<limit)clean.Append(id=="code"?char.ToUpperInvariant(c):c);
                string result=clean.ToString();
                if(result!=ev.newValue)field.SetValueWithoutNotify(result);
                save(result);
            });
            I5aPadField(field);
            return field;
        }
        void I5aCoopOpen(){
            i5aName=I5aCoopField("user",coop16MyName,16,c=>c>=32&&c<127,v=>coop16MyName=v);
            i5aAddress=I5aCoopField("address",coop16JoinAddress,40,c=>char.IsLetterOrDigit(c)||c=='.'||c==':'||c=='-',v=>coop16JoinAddress=v);
            i5aCode=I5aCoopField("code",coop16JoinCode,Net16Session.CodeLength,c=>c<127&&char.IsLetterOrDigit(c),v=>coop16JoinCode=v);
            i5aLobby=i2Root.Q("lobby");
            i5aHosting=i2Root.Q("hosting");
            i5aPlayers=i2Root.Q("players");
            i5aFound=i2Root.Q("found");
            i5aWhy=i2Root.Q<Label>("why");
            i5aHostAddress=i2Root.Q<Label>("host-address");
            i5aHostCode=i2Root.Q<Label>("host-code");
            i5aJoined=i2Root.Q<Label>("joined");
            i5aJoined.enableRichText=false;
            i5aJoining=i2Root.Q<Label>("joining");
            i5aEmpty=i2Root.Q<Label>("empty");
            I2Bind("host",()=>{Coop16Keep();Coop16Host(Net16Session.DefaultPort);});
            i5aSearch=I2Bind("search",()=>{Coop16Keep();Coop16Search();});
            I2Bind("join",()=>{Coop16Keep();Coop16JoinTyped();});
            i5aStop=I2Bind("stop",()=>{
                if(coop16==null)return;
                var state=coop16.State;
                Coop16Stop();
                if(state==Net16State.Joined)Coop16Say("You left the game");
                if(state==Net16State.Joining||resolving126!=null)coop16Why="";
                resolving126=null;
            });
            i5aPlay=I2Bind("play",()=>Coop16ClosePage(0));
            i5aBack=I2Bind("coop-back",I4Back);
            for(int i=0;i<Net16Session.MaxPeers;i++){
                int slot=i;
                var row=new VisualElement();
                row.AddToClassList("peer");
                row.Add(new VisualElement());
                row[0].AddToClassList("swatch");
                row.Add(new Label{enableRichText=false});
                row.Add(new Label());
                row[2].AddToClassList("ping");
                row.Add(new UiButton(()=>coop16.Kick(i5aPeerIds[slot])){text="KICK"});
                row.Add(new UiButton(()=>Talk132ToggleMute(i5aPeerIds[slot])){text="MUTE"});
                row[1].style.width=275;row[2].style.left=311;
                row[4].style.left=434;
                i5aPlayers.Add(row);
                if(i>=4)continue;
                var found=new VisualElement();
                found.AddToClassList("session");
                found.Add(new Label{enableRichText=false});
                found.Add(new UiButton(()=>I5aJoinFound(slot)){text="JOIN"});
                i5aFound.Add(found);
            }
            i5aBack.Focus();
        }
        void I5aJoinFound(int index){
            if(coop16==null||index>=coop16.Found.Count)return;
            var f=coop16.Found[index];
            if(!f.CanJoin126)return;
            coop16JoinAddress=f.Address.ToString();
            i5aAddress.SetValueWithoutNotify(coop16JoinAddress);
            Coop16Keep();
            if(Net16Session.GoodCode(coop16JoinCode)){Coop16Join(f.Address,coop16JoinCode);return;}
            coop16Why="Type the host's session code first";
            i5aCode.Focus();
        }
        void I5aCoopUpdate(){
            var state=coop16==null?Net16State.Off:coop16==resolving126?Net16State.Joining:coop16.State;
            bool host=state==Net16State.Hosting,joined=state==Net16State.Joined,joining=state==Net16State.Joining;
            bool lobby=!host&&!joined&&!joining,searching=state==Net16State.Searching;
            if(!lobby&&i5aEditing!=null)I5aKey("OK");
            if(i5aLobby.style.display.keyword!=StyleKeyword.Null&&
                (i5aLobby.style.display.value==DisplayStyle.Flex)!=lobby)i5aBack.Focus();
            I5aShow(i5aLobby,lobby);
            I5aShow(i5aHosting,host);
            I5aShow(i5aJoined,joined);
            I5aShow(i5aJoining,joining);
            I5aShow(i5aStop,!lobby);
            I5aShow(i5aPlay,coop16On);
            I5aShow(i5aPlayers.parent,host||joined);
            I5aText(i5aStop,host?"END THE GAME":joined?"LEAVE":"CANCEL");
            if(host){
                I5aText(i5aHostAddress,coop16Address+" : "+coop16.Port);
                I5aText(i5aHostCode,coop16.Code);
            }
            if(joined)I5aText(i5aJoined,"In "+coop16.Peers[0].Name+"'s game");
            if(joining)I5aText(i5aJoining,coop16Why);
            if(joined||host)I5aPlayerRows(host);
            if(!lobby)return;
            I5aText(i5aWhy,coop16Why);
            I5aText(i5aSearch,searching?"LOOKING ...":"FIND ON THIS NETWORK");
            I5aShow(i5aEmpty,searching&&coop16.Found.Count==0);
            I5aShow(i5aFound,searching);
            if(!searching)return;
            for(int i=0;i<4;i++){
                var row=i5aFound[i];
                I5aShow(row,i<coop16.Found.Count);
                if(i>=coop16.Found.Count)continue;
                var f=coop16.Found[i];
                I5aText((Label)row[0],f.Listing126);
                I5aShow(row[1],f.CanJoin126);
            }
        }
        void Coop16Keep(){
            coop16MyName=Net16Session.CleanName(coop16MyName);
            i5aName.SetValueWithoutNotify(coop16MyName);
            PlayerPrefs.SetString("coop16.name",coop16MyName);
            PlayerPrefs.SetString("coop16.address",coop16JoinAddress);
        }
        void I5aPlayerRows(bool host){
            i5aPlayers.parent.EnableInClassList("host",host);
            int row=0;
            for(int id=0;id<Net16Session.MaxPeers;id++){
                string name;float ping;
                if(host){var p=coop16.Peers[id];if(!p.Live)continue;name=p.Name;ping=p.Ping;}
                else{var g=coop16Guests[id];if(!g.here&&id!=Coop16Me)continue;name=id==Coop16Me?coop16MyName:g.name;ping=id==Coop16Me?coop16.Peers[0].Ping:g.ping;}
                i5aPeerIds[row]=id;
                var item=i5aPlayers[row++];
                I5aShow(item,true);
                item[0].style.backgroundColor=coop16Colors[id];
                I5aText((Label)item[1],name+(id==Coop16Me?"   (you)":id==0?"   (host)":""));
                I5aText((Label)item[2],id==0?"":Mathf.RoundToInt(ping)+" ms");
                I5aShow(item[3],host&&id!=0);
                I5aShow(item[4],id!=Coop16Me);
                I5aText((UiButton)item[4],(talk132Muted&(1<<id))!=0?"UNMUTE":"MUTE");
            }
            for(;row<i5aPlayers.childCount;row++)I5aShow(i5aPlayers[row],false);
        }
        void Coop16Hud(){
            Coop16Names();Talk132Hud();
            if(Time.unscaledTime<coop16LineUntil&&coop16Line.Length>0){
                Fill(W-386,96,362,34,new Color(.018f,.03f,.044f,.85f));
                Center(coop16Line,W-386,96,362,34,15,Milk,bold);
            }
        }
    }
}
