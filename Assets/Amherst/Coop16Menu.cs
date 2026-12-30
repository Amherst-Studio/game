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
        string coop16MyName="",coop16Address="",coop16JoinAddress="",coop16JoinCode="";

        void Coop16Boot(){
            if(coop16ServerOn){Coop16ServerBoot();return;}
            coop16JoinAddress=PlayerPrefs.GetString("coop16.address","");
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-coop16Name");
            if(at>=0&&at+1<args.Length)coop16MyName=args[at+1];
            else if(!testing){
                string saved=PlayerPrefs.GetString("coop16.name","");
                // Keep old automatic names out of the suggestion.
                if(saved!="Player"&&!string.Equals(saved,Environment.UserName,StringComparison.OrdinalIgnoreCase))coop16MyName=saved;
            }
            if(Name132Error(coop16MyName)!=null)coop16MyName="";
            int host=Array.IndexOf(args,"-coop16Host"),join=Array.IndexOf(args,"-coop16Join");
            if(host>=0&&host+2<args.Length&&int.TryParse(args[host+1],out int port)){
                string code=args[host+2].ToUpperInvariant();
                if(testing){
                    if(coop16MyName=="")coop16MyName="Host";
                    Coop16Host(port,code);
                }else StartCoroutine(Name132Startup(Name132Action.Host,port,code));
            }else if(join>=0&&join+2<args.Length){
                coop16JoinAddress=args[join+1];coop16JoinCode=args[join+2].ToUpperInvariant();
                if(testing){
                    if(coop16MyName=="")coop16MyName="Guest";
                    Coop16ProbeName(args);
                    // The probe tries a wrong code itself before the right one.
                    if(!Valley.Probe("-coop16Probe"))Coop16JoinTyped();
                }else StartCoroutine(Name132Startup(Name132Action.Join));
            }
            Coop16ProbeStart();
        }
        System.Collections.IEnumerator Name132Startup(Name132Action action,int port=0,string code=null){
            // Arrival takes focus and dismisses an open lobby.
            yield return null;
            while(active72||openingOn||Intro30Covers||cleanFrame)yield return null;
            Coop16Open();
            Name132Ask(action,port,code);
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
            page=Coop16PageId;coop16Why="";name132Action=Name132Action.None;
        }
        void Coop16ClosePage(int to){
            if(name132Action!=Name132Action.None&&to!=0){Name132Back();return;}
            name132Action=Name132Action.None;
            page=to;
            if(coop16!=null&&(coop16.State==Net16State.Searching||coop16==resolving126))Coop16Stop();
            resolving126=null;
        }
        TextField i5aAddress,i5aCode,name132Field;
        enum Name132Action { None,Host,Join,Rename }
        Name132Action name132Action;
        VisualElement name132Card,name132Lobby;
        Label name132Rule,name132Hint;
        UiButton name132Rename;
        int name132Port,name132Frame;
        string name132Code,name132HostLabel;
        readonly string[] name132Rows=new string[Net16Session.MaxPeers];
        readonly int[] name132Ping=new int[Net16Session.MaxPeers];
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
            name132Lobby=i2Root.Q("coop");
            name132Card=i2Root.Q("name132");
            name132Field=i2Root.Q<TextField>("name132-field");
            name132Rule=i2Root.Q<Label>("name132-rule");
            name132Hint=i2Root.Q<Label>("name132-hint");
            name132Field.RegisterValueChangedCallback(ev=>Name132Rule(null));
            name132Field.RegisterCallback<NavigationSubmitEvent>(ev=>{
                ev.StopImmediatePropagation();
                if(Pad16.UsingPad||Actions.Tap(Cmd.Select))Name132Continue();
            },TrickleDown.TrickleDown);
            name132Field.RegisterCallback<NavigationMoveEvent>(ev=>{
                if(!Pad16.UsingPad||i5aEditing!=null)return;
                i2Root.focusController.IgnoreEvent(ev);ev.StopImmediatePropagation();
                I5aKeys(name132Field);
            },TrickleDown.TrickleDown);
            I2Bind("name132-continue",Name132Continue);
            I2Bind("name132-back",Name132Back);
            name132Rename=I2Bind("name132-rename",()=>Name132Ask(Name132Action.Rename));
            name132HostLabel=null;
            Array.Clear(name132Rows,0,name132Rows.Length);
            Array.Fill(name132Ping,-1);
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
            I2Bind("host",()=>Name132Ask(Name132Action.Host));
            i5aSearch=I2Bind("search",Coop16Search);
            I2Bind("join",()=>Name132Ask(Name132Action.Join));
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
            if(name132Action!=Name132Action.None)Name132Show();
            else i5aBack.Focus();
        }
        void I5aJoinFound(int index){
            if(coop16==null||index>=coop16.Found.Count)return;
            var f=coop16.Found[index];
            if(!f.CanJoin126)return;
            coop16JoinAddress=f.Address.ToString();
            i5aAddress.SetValueWithoutNotify(coop16JoinAddress);
            if(Net16Session.GoodCode(coop16JoinCode)){Name132Ask(Name132Action.Join);return;}
            coop16Why="Type the host's session code first";
            i5aCode.Focus();
        }
        static string Name132Error(string name){
            if(string.IsNullOrEmpty(name)||name.Length<2)return "Enter at least 2 characters.";
            if(name.Length>Net16Session.NameLength)return "Use no more than 16 characters.";
            if(name[0]==' '||name[name.Length-1]==' ')return "Remove spaces at the start or end.";
            return name==Net16Session.CleanName(name)?null:"Use only A-Z, 0-9, spaces, dashes and apostrophes.";
        }
        void Name132Rule(string error){
            name132Rule.EnableInClassList("invalid",error!=null);
            I5aText(name132Rule,error??"2 to 16 characters. Letters, numbers, spaces, dashes and apostrophes.");
        }
        void Name132Ask(Name132Action action,int port=Net16Session.DefaultPort,string code=null){
            if(name132Action!=Name132Action.None)return;
            name132Action=action;name132Port=port;name132Code=code;
            if(i2Page==Coop16PageId)Name132Show();
        }
        void Name132Show(){
            if(i5aEditing!=null)I5aKey("OK");
            name132Frame=Time.frameCount;
            string value=coop16MyName;
            if(value.Length==0){
                value=Switch30Name(traveler)??"";
                int space=value.IndexOf(' ');
                if(space>=0)value=value.Substring(0,space);
                if(Name132Error(value)!=null)value="";
            }
            name132Field.SetValueWithoutNotify(value);
            Name132Rule(null);
            I5aShow(name132Lobby,false);I5aShow(name132Card,true);
            name132Field.schedule.Execute(Name132Focus);
        }
        bool name132Replace;
        void Name132Keys(bool open){
            name132Card.EnableInClassList("editing",open);
            if(open)name132Replace=name132Field.textSelection.cursorIndex!=name132Field.textSelection.selectIndex;
            else{
                // Done belongs to the keyboard even when focus returns to the name this frame.
                name132Frame=Time.frameCount;
                if(((UiButton)i5aKeyboard[0]).text=="a")Name132Key("SHIFT");
            }
            I5aText((UiButton)i5aKeyboard[36],open?"-":".");
            I5aText((UiButton)i5aKeyboard[37],open?"'":":");
            I5aText((UiButton)i5aKeyboard[38],open?"SPACE":"-");
            I5aText((UiButton)i5aKeyboard[39],open?"SHIFT":" ");
        }
        void Name132Key(string key){
            if(key=="SHIFT"){
                for(int i=0;i<26;i++){
                    var button=(UiButton)i5aKeyboard[i];
                    button.text=char.IsUpper(button.text[0])?button.text.ToLowerInvariant():button.text.ToUpperInvariant();
                }
                return;
            }
            if(key=="SPACE")key=" ";
            string value=name132Replace?"":name132Field.value;
            name132Replace=false;
            if(key=="DEL")name132Field.value=value.Substring(0,Math.Max(0,value.Length-1));
            else if(value.Length>=Net16Session.NameLength)Name132Rule("Use no more than 16 characters.");
            else name132Field.value=value+key;
        }
        void Name132Focus(){
            if(name132Action==Name132Action.None||i5aEditing!=null)return;
            name132Field.Focus();name132Field.SelectAll();
        }
        void Name132Back(){
            if(i5aEditing!=null)I5aKey("OK");
            name132Action=Name132Action.None;
            I5aShow(name132Card,false);I5aShow(name132Lobby,true);
            i5aBack.Focus();
        }
        void Name132Continue(){
            var action=name132Action;
            if(action==Name132Action.None||page!=Coop16PageId||Time.frameCount==name132Frame||
                i5aEditing!=null||Pad16.Lost||Actions.Blocked)return;
            string value=name132Field.value;
            string error=Name132Error(value);
            if(error!=null){
                Name132Rule(error);
                if(Pad16.UsingPad)I5aKeys(name132Field);else name132Field.Focus();
                return;
            }
            Name132Back();
            if(action==Name132Action.Rename&&!coop16On)return;
            coop16MyName=value;
            if(!testing){
                PlayerPrefs.SetString("coop16.name",value);
                if(action==Name132Action.Join)PlayerPrefs.SetString("coop16.address",coop16JoinAddress);
                PlayerPrefs.Save();
            }
            if(action==Name132Action.Host)Coop16Host(name132Port,name132Code);
            else if(action==Name132Action.Join)Coop16JoinTyped();
            else Name132Rename(value);
        }
        void I5aCoopUpdate(){
            if(name132Action==Name132Action.Rename&&!coop16On)Name132Back();
            if(name132Action!=Name132Action.None){
                if(Time.frameCount!=name132Frame&&!Pad16.Lost){
                    if(Pad16.UsingPad&&Actions.Tap(Cmd.Pin)){
                        if(i5aEditing==null)I5aKeys(name132Field);else I5aKey("OK");
                    }else if(i5aEditing==null&&Actions.Tap(Cmd.Select))Name132Continue();
                }
                I5aText(name132Hint,Pad16.Text(i5aEditing!=null?"{Move} Choose    {Click} Type    {Close} Delete    {Pin} Done":
                    Pad16Hints.Either("{Select} Continue    {Pause} Back","{Click} Continue    {Pin} Edit name    {Close} Back")));
                return;
            }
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
                if(name132HostLabel!=coop16.Code){
                    name132HostLabel=coop16.Code;
                    I5aText(i5aHostAddress,coop16Address+" : "+coop16.Port);
                }
                I5aText(i5aHostCode,coop16.Code);
            }
            if(joined&&name132HostLabel!=coop16.Peers[0].Name){
                name132HostLabel=coop16.Peers[0].Name;
                I5aText(i5aJoined,"In "+name132HostLabel+"'s game");
            }
            if(!host&&!joined)name132HostLabel=null;
            I5aShow(name132Rename,host||joined&&coop16Guests[Coop16Me].gen>=0);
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
        void I5aPlayerRows(bool host){
            i5aPlayers.parent.EnableInClassList("host",host);
            int row=0;
            for(int id=0;id<Net16Session.MaxPeers;id++){
                string name;float ping;
                if(host){var p=coop16.Peers[id];if(!p.Live)continue;name=p.Name;ping=p.Ping;}
                else{var g=coop16Guests[id];if(!g.here&&id!=Coop16Me)continue;name=g.name.Length==0?coop16MyName:g.name;ping=id==Coop16Me?coop16.Peers[0].Ping:g.ping;}
                var item=i5aPlayers[row];
                I5aShow(item,true);
                if(name132Rows[row]!=name||i5aPeerIds[row]!=id){
                    name132Rows[row]=name;i5aPeerIds[row]=id;
                    item[0].style.backgroundColor=coop16Colors[id];
                    item[1].style.fontSize=name.Length>12?18:22;
                    I5aText((Label)item[1],name+(id==Coop16Me?"   (you)":id==0?"   (host)":""));
                }
                int ms=id==0?-1:Mathf.RoundToInt(ping);
                if(name132Ping[row]!=ms){
                    name132Ping[row]=ms;
                    I5aText((Label)item[2],ms<0?"":ms+" ms");
                }
                row++;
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
