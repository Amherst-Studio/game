using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Cue76
        {
            internal readonly string group;
            internal readonly int count;
            internal int next;
            internal float baseGain;
            internal Cue76(string group,int count){this.group=group;this.count=count;}
        }
        // Each recording has a slot. Cycling slots avoids repeats even during a burst.
        static readonly Dictionary<string,Cue76> cues76=new Dictionary<string,Cue76>{
            {"gore_light",new Cue76("fx.gore_light",2)},
            {"gore_heavy",new Cue76("fx.gore_heavy",2)},
            {"gore_snap",new Cue76("fx.gore_snap",2)},
            {"gore_tear",new Cue76("fx.gore_tear",2)},
            {"gore_burst",new Cue76("fx.gore_burst",2)},
            {"gore_road",new Cue76("fx.gore_road",2)},
            {"gore_grass",new Cue76("fx.gore_grass",2)},
            {"gore_hood",new Cue76("fx.gore_hood",2)},
            {"gore_slide",new Cue76("fx.gore_slide",2)},
            {"gore_drop",new Cue76("fx.gore_drop",2)},
            {"gore_glass",new Cue76("fx.gore_glass",2)},
            {"gore_crush",new Cue76("fx.gore_crush",2)},
            {"gore_spray",new Cue76("fx.gore_spray",2)},
            {"fist",new Cue76("fx.fist",3)},
            {"face",new Cue76("fx.face",4)},
            {"kick",new Cue76("fx.kick",2)},
            {"stomp",new Cue76("fx.stomp",3)},
            {"bat",new Cue76("fx.bat",4)},
            {"hammer",new Cue76("fx.hammer",3)},
            {"crowbar",new Cue76("fx.crowbar",2)},
            {"ax",new Cue76("fx.ax",2)},
            {"swish",new Cue76("fx.swish",3)},
            {"stab",new Cue76("fx.stab",4)},
            {"fall_asphalt",new Cue76("fx.fall_asphalt",2)},
            {"fall_grass",new Cue76("fx.fall_grass",3)},
            {"fall_wood",new Cue76("fx.fall_wood",2)},
            {"dry",new Cue76("fx.dry",4)},
            {"magout",new Cue76("fx.magout",2)},
            {"magin",new Cue76("fx.magin",2)},
            {"slide",new Cue76("fx.slide",2)},
            {"shell",new Cue76("fx.shell",2)},
            {"metal",new Cue76("fx.metal",2)},
            {"glass",new Cue76("fx.glass",2)},
            {"wood",new Cue76("fx.wood",2)},
            {"dirt",new Cue76("fx.dirt",2)},
            {"water",new Cue76("fx.water",2)},
            {"pass",new Cue76("fx.pass",3)},
            {"ricochet",new Cue76("fx.ricochet",2)},
            {"pistol",new Cue76("fx.pistol",3)},
            {"pistol_far",new Cue76("fx.pistol_far",2)},
            {"revolver",new Cue76("fx.revolver",3)},
            {"revolver_far",new Cue76("fx.revolver_far",2)},
            {"shotgun",new Cue76("fx.shotgun",3)},
            {"shotgun_far",new Cue76("fx.shotgun_far",2)},
            {"rifle",new Cue76("fx.rifle",3)},
            {"rifle_far",new Cue76("fx.rifle_far",2)},
            {"smg",new Cue76("fx.smg",3)},
            {"smg_far",new Cue76("fx.smg_far",2)},
            {"carbine.single",new Cue76("fx.carbine.single",2)},
            {"carbine.burst",new Cue76("fx.carbine.burst",2)},
            {"carbine_far",new Cue76("fx.carbine.far",2)},
            {"open",new Cue76("ui.open",2)},
            {"close",new Cue76("ui.close",2)},
            {"move",new Cue76("ui.move",2)},
            {"choose",new Cue76("ui.choose",2)},
            {"back",new Cue76("ui.back",2)},
            {"error",new Cue76("ui.error",2)},
            {"message",new Cue76("ui.message",2)},
            {"ring",new Cue76("ui.ring",2)},
            {"shutter",new Cue76("ui.shutter",2)},
            {"quest",new Cue76("ui.quest",2)},
            {"step",new Cue76("ui.step",2)},
            {"passed",new Cue76("ui.passed",2)},
            {"failed",new Cue76("ui.failed",2)},
            {"income",new Cue76("ui.income",2)},
            {"expense",new Cue76("ui.expense",2)},
            {"wanted",new Cue76("ui.wanted",2)},
            {"clear",new Cue76("ui.clear",2)},
            {"wheel",new Cue76("ui.wheel",2)},
            {"tick",new Cue76("ui.tick",2)},
            {"equip",new Cue76("ui.equip",2)},
            {"map",new Cue76("ui.map",2)},
            {"waypoint",new Cue76("ui.waypoint",2)},
            {"house",new Cue76("fx.house",2)},
            {"shop",new Cue76("fx.shop",2)},
            {"garage",new Cue76("fx.garage",2)},
            {"gate",new Cue76("fx.gate",2)},
            {"fence",new Cue76("fx.fence",2)},
            {"lamp",new Cue76("fx.lamp",2)},
            {"hydrant",new Cue76("fx.hydrant",2)},
            {"trash",new Cue76("fx.trash",2)},
            {"mailbox",new Cue76("fx.mailbox",2)},
            {"crate",new Cue76("fx.crate",2)},
            {"chop",new Cue76("fx.chop",4)},
            {"tree",new Cue76("fx.tree",2)},
            {"nail",new Cue76("fx.nail",2)},
            {"saw",new Cue76("fx.saw",2)},
            {"lighter",new Cue76("fx.lighter",2)},
            {"crow",new Cue76("fx.crow",2)},
            {"pigeon",new Cue76("fx.pigeon",2)},
            {"geese",new Cue76("fx.geese",2)},
            {"chicken",new Cue76("fx.chicken",2)},
            {"squirrel",new Cue76("fx.squirrel",2)},
            {"dog",new Cue76("fx.dog",4)},
            {"small_dog",new Cue76("fx.small_dog",4)},
            {"cat",new Cue76("fx.cat",2)},
            {"deer",new Cue76("fx.deer",2)},
            {"crickets",new Cue76("fx.crickets",2)},
            {"leaves",new Cue76("fx.leaves",2)},
            {"rain",new Cue76("fx.rain",2)},
            {"storm",new Cue76("fx.storm",2)},
            {"thunder",new Cue76("fx.thunder",2)},
            {"distant",new Cue76("fx.distant",2)},
            {"pond",new Cue76("fx.pond",2)},
            {"train",new Cue76("fx.train",2)},
            {"bell",new Cue76("fx.bell",2)},
            {"market",new Cue76("fx.market",2)},
            {"cafe",new Cue76("fx.cafe",2)},
            {"playground",new Cue76("fx.playground",2)},
            {"bounce",new Cue76("fx.bounce",3)},
            {"rim",new Cue76("fx.rim",2)},
            {"net",new Cue76("fx.net",2)},
            {"register",new Cue76("fx.register",2)},
            {"coins",new Cue76("fx.coins",2)},
            {"notes",new Cue76("fx.notes",2)},
            {"clothes",new Cue76("fx.clothes",2)},
            {"zipper",new Cue76("fx.zipper",2)},
            {"food",new Cue76("fx.food",2)},
            {"drink",new Cue76("fx.drink",2)},
            {"safe",new Cue76("fx.safe",2)},
            {"run_asphalt",new Cue76("fx.run_asphalt",8)},
            {"walk_water",new Cue76("fx.walk_water",8)},
            {"run_water",new Cue76("fx.run_water",8)},
            {"walk_carpet",new Cue76("fx.walk_carpet",8)},
            {"run_carpet",new Cue76("fx.run_carpet",8)},
            {"walk_asphalt",new Cue76("fx.walk_asphalt",8)},
            {"walk_grass",new Cue76("fx.walk_grass",8)},
            {"run_grass",new Cue76("fx.run_grass",8)},
            {"walk_gravel",new Cue76("fx.walk_gravel",8)},
            {"run_gravel",new Cue76("fx.run_gravel",8)},
            {"walk_leaves",new Cue76("fx.walk_leaves",8)},
            {"run_leaves",new Cue76("fx.run_leaves",8)},
            {"walk_wood",new Cue76("fx.walk_wood",8)},
            {"run_wood",new Cue76("fx.run_wood",8)},
            {"dog.bark",new Cue76("fx.dog.bark",4)},
            {"dog.far",new Cue76("fx.dog.far",4)},
            {"dog.growl",new Cue76("fx.dog.growl",1)},
            {"dog.pant",new Cue76("fx.dog.pant",1)},
            {"dog.claws",new Cue76("fx.dog.claws",1)},
            {"dog.snarl",new Cue76("fx.dog.snarl",1)},
            {"dog.leap",new Cue76("fx.dog.leap",2)},
            {"dog.bite",new Cue76("fx.dog.bite",2)},
            {"dog.yelp",new Cue76("fx.dog.yelp",2)},
            {"dog.whimper",new Cue76("fx.dog.whimper",2)},
            {"dog.collar",new Cue76("fx.dog.collar",2)},
        };

        internal static void Register80(string group){
            cues76[group.Substring(3)]=new Cue76(group,2);
        }
        internal static void Fx76(string key,Vector3 at,float strength=1){Effect76(key,at,strength,false);Game?.Layer82(key,at,strength);}
        internal bool InterfaceMuted76=>mute;
        internal static void Ui76(string key)=>Effect76(key,Valley.CamPos,1,true);

        static bool Effect76(string key,Vector3 at,float strength,bool ui){
            if(Valley.Headless||strength<=0||!cues76.TryGetValue(key,out var cue))return false;
            float reach=ui?8:key=="train"?1600:key=="dog.far"?145:key=="stands"||key=="tower"||key=="bell"?280:key.EndsWith("_far",System.StringComparison.Ordinal)?240:65;
            if(!ui&&Game&&Game.rooms19Room!=null)reach*=.5f;
            if((at-Valley.CamPos).sqrMagnitude>reach*reach)return false;
            var line=Voice76.Pick76(cue.group,500+cue.next);
            if(line==null||!line.clip)return false;
            if(cue.baseGain==0)cue.baseGain=line.gain;
            line.gain=cue.baseGain*Mathf.Clamp(strength,0,1.5f)*((cue.next&1)==0?1:.96f);
            // A shot may take the place of a footstep when everything sounds at once.
            int rank=key switch{
                "pistol" or "rifle" or "smg" or "shotgun" or "revolver" or "thunder"=>2,
                "train" or "bell" or "cafe" or "market" or "playground" or "pond" or "rain" or "storm" or "leaves" or "crickets" or "distant"=>-1,
                "wetshoe" or "wetheel" or "parkwet" or "wetjog" or "shell"=>0,
                _=>line.world80?-1:key.StartsWith("walk_",System.StringComparison.Ordinal)||key.StartsWith("run_",System.StringComparison.Ordinal)?0:
                    key.EndsWith("_far",System.StringComparison.Ordinal)?2:1
            };
            if(key=="train")line.near=125;
            else if(key=="bell"||key=="tower"||key=="stands")line.near=25;
            bool played=ui?Game&&!Game.mute&&Game.voice14&&Game.voice14.Cue76(line,cue.next):
                Voice76.Play76(line,0,rank,at,reach);
            if(played)cue.next=(cue.next+1)%cue.count;
            return played;
        }

        static string Reaction76(string action)=>action switch{
            "light"=>"body.light.hurt","hard"=>"body.hard.hurt","shot"=>"body.shot.hurt",
            "stabbed"=>"body.stabbed.hurt","runover"=>"body.runover.hurt","falling"=>"body.falling.afraid",
            "burning"=>"body.burning.hurt","drowning"=>"body.drowning.afraid","dying"=>"body.dying.hurt",
            "punch"=>"body.punch.angry","kick"=>"body.kick.angry","jump"=>"body.jump.breathless",
            "climb"=>"body.climb.breathless","landing"=>"body.landing.hurt",
            "breath"=>"body.breath.breathless","cough"=>"body.cough.hurt",_=>null
        };
        static readonly Dictionary<string,string> alternate76=AlternateNames76();
        static Dictionary<string,string> AlternateNames76(){
            var names=new Dictionary<string,string>();
            foreach(string action in new[]{"light","hard","shot","stabbed","runover","falling","burning","drowning","dying",
                                           "punch","kick","jump","climb","landing","breath","cough"}){
                string group=Reaction76(action);
                names.Add(group,group.Insert(5,"alt."));
            }
            return names;
        }
        static Voice76.Line76 NextBody76(string group,int voice){
            var a=Voice76.Pick76(group,voice);
            var b=Voice76.Pick76(alternate76[group],voice);
            if(a==null||!a.clip)return b;
            return b!=null&&b.clip&&b.last<a.last?b:a;
        }
        static bool Body76(int speaker,int identity,bool female,string action,Vector3 at){
            string group=Reaction76(action);
            if(Valley.Headless||group==null)return false;
            if(action=="climb")LifeFx82("fx.climb82",at+Vector3.up,.26f);
            if(action=="landing")LifeFx82("fx.knee82",at,.27f);
            int voice=400+(female?4:0)+(identity&3);
            var line=NextBody76(group,voice);
            if(line==null||line.female!=female||line.voice!=voice)return false;
            int rank=action switch{
                "dying"=>5,"shot" or "runover" or "stabbed" or "burning" or "drowning"=>4,
                "punch" or "kick" or "jump" or "climb" or "breath"=>1,_=>3
            };
            return Voice76.Play76(line,speaker,rank,at,rank>2?55:22);
        }
        void PlayerBody76(string action,Vector3 at){
            if(activePerson!=null&&activePerson.person)
                Body76(1,traveler,activePerson.person.female,action,at);
        }
        static void RemoteBody76(int seat,int character,bool female,string action,Vector3 at)=>
            Body76(3000+seat,character,female,action,at);

        void HitBody76(int id,string action,Vector3 at){
            if(!folkReady||Valley.Headless||(Valley.CamPos-at).sqrMagnitude>55*55)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.id!=id)continue;
                if(f.near<0||(f.wear&Child22)!=0)return;
                var rig=folkPool[f.near];
                if(rig!=null&&rig.person)Body76(100000+id,id,rig.person.female,action,at);
                return;
            }
        }
    }
}
