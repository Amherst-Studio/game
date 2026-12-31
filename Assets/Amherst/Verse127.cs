using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Verse127(Quest84[] q){
            q[62-Quest84First]=new ReadingVerse127();
            q[63-Quest84First]=new ListVerse127();
        }

        // Recording sheet. Voice76 uses the caption as its key.
        static readonly Civic124Line[] linesVerse127={
            new(0,"Coach","F",58,"calling","Somebody stop this poem!"),
            new(1,"Reader","M",43,"breathless","I've had this foot up since breakfast."),
            new(0,"Coach","F",58,"brisk","Hit both commas. That's where he gets air."),
            new(1,"Reader","M",43,"solemn","All four words. In one go."),
            new(0,"Coach","F",58,"flat","Tomorrow we dine alone."),
            new(1,"Reader","M",43,"resigned","I'll cancel the other fork."),
            new(1,"Reader","M",43,"tentative","Alone dine we tomorrow?"),
            new(0,"Coach","F",58,"softening","Six is fine. Bring the fork."),
            new(0,"Librarian","M",36,"urgent","We're out of falcon. Still plenty of name."),
            new(1,"Archivist","F",61,"dry","I said one name. They formed a committee."),
            new(0,"Librarian","M",36,"wary","Go easy. That's just the first degree."),
            new(1,"Archivist","F",61,"conspiring","We could get away with an initial."),
            new(0,"Librarian","M",36,"puzzled","Who gets the period?"),
            new(1,"Archivist","F",61,"satisfied","The one who ends the meetings."),
            new(1,"Archivist","F",61,"impressed","Look at that. A joint appointment."),
            new(0,"Librarian","M",36,"proud","First parade that fits on a shelf.")
        };

        abstract class ShowVerse127:ShowExhibits124
        {
            protected override string Folder=>"Verse127/";
            int Offset=>(kind-62)*8;
            protected override string CallerName=>linesVerse127[Offset].speaker;
            protected override void Say(int i){
                var line=linesVerse127[Offset+i];
                host.Events16Say(line.speaker,line.text,4);
            }
            internal override int Body(Homecoming g,int folk,byte role)=>
                g.Events16Body(162+folk*8+(kind-62)*4,linesVerse127[Offset+folk].sex=="F");

            protected override bool Room(Homecoming g,Vector2 at,Vector2 f){
                // Leave the walk in front open. The back edge carries the performers.
                if(!Near(at,Seed,40)||g.DistrictOf(at)!=(kind==62?Valley.District.College:Valley.District.Campus))return false;
                // The model tower can move out to either verge of its 130 m search.
                if(kind==63&&(Near(at,g.TownView.Campus124Library,182)||g.TownView.Paving(at)!=2))return false;
                var side=new Vector2(-f.y,f.x);
                for(int x=-4;x<=4;x++){
                    int ground=g.TownView.Paving(at+side*x);
                    if(ground==1||kind==62&&ground==2)return false;
                }
                return base.Room(g,at,f);
            }
            protected void Walk(ref Events16Folk actor,float x,float z,float pace){
                actor.goal=At(x,z);
                actor.pace=Near(actor.at,actor.goal,.41f)?0:pace;
            }
            internal override void Tick(Homecoming g,float dt){
                // Keep repeated cues within the picture's unsigned tenths.
                if(Phase==0)Stage.speed=Mathf.Repeat(Beat+dt,6);
                else if(Phase==20&&Beat>=12)Stage.speed-=12;
                base.Tick(g,dt);
            }
        }

        sealed partial class ReadingVerse127:ShowVerse127
        {
            internal override string Id=>"verse127reading";
            internal override string Title=>"A Reading in Both Directions";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>17,Prize.Answer2=>19,_=>0};
            // Start at the flat stretch of the Johnson Chapel Road verge.
            internal override Vector2 Seed=>new(-363,2026);
            protected override string File=>"Reading";
            protected override Vector2 Caller=>At(-3.34f,-.85f);
            protected override Vector2 Partner=>At(-2.45f,-.96f);
            Vector2 Comma(bool last)=>At(last?1.04f:-1.6f,0);
            protected override string Offer=>"{Use} Cue the walking poem";
            protected override string Choice=>"{Use} Period   Hold {Use} Question mark";
            protected override float Radius=>Phase==0?2.5f:1.24f;
            protected override string Action=>Phase is 3 or 6?"{Use} Press the raised comma":null;
            internal override void Begin(Homecoming g,Vector2 at,float turn){
                base.Begin(g,at,turn);
                PartnerFolk.tint=new Color(.32f,.09f,.19f);
            }
            protected override void StartShow(){
                Say(2);
                Step(2,Comma(false),"Walk to the first comma on the red rug",2,2);
            }
            protected override void Press(Homecoming g){
                if(Phase==3)Step(4,Comma(true),"[Click] One breath. Follow him to comma two",6,6);
                else if(Phase==6){
                    Step(7,At(3.05f,.75f),"[Click] Two breaths. Meet at the round seat",6,6);
                    Say(3);
                }
            }
            void Lift(bool last){
                Step(last?6:3,Comma(last),last?"[Bell] Press the second comma now":"[Bell] Press the first comma now",7,7);
            }
            protected override void Advance(Homecoming g,float dt){
                bool last=Phase is 4 or 6 or 9;
                if(Phase==7){
                    Walk(ref CallerFolk,2.75f,.82f,1.05f);
                    Walk(ref PartnerFolk,3.36f,.9f,1.1f);
                    if(Beat>=5.3f){
                        CallerFolk.pace=PartnerFolk.pace=0;
                        Decide(At(3.05f,1.32f),"At the seat, end the poem or turn it around");
                    }
                    return;
                }
                Walk(ref CallerFolk,last?.53f:-2.13f,-1.13f,.86f);
                Walk(ref PartnerFolk,last?1.55f:-1.08f,-1.14f,.93f);
                if(Phase==2&&Beat>=5||Phase==4&&Beat>=5.8f)Lift(last);
                else if(Phase is 3 or 6&&Beat>=5)
                    Step(last?9:8,Comma(last),"Missed a breath. Stay by the comma for the bell",2,2);
                else if(Phase is 8 or 9&&Beat>=2.4f)Lift(Phase==9);
            }
            protected override void Finale(bool second){
                host.events16GoalLine=second?"[Click] Read it backward":"[Click] Full stop";
                if(second)Walk(ref PartnerFolk,-2.9f,.34f,.94f);
            }
            internal override void Tick(Homecoming g,float dt){
                if(Other&&Near(PartnerFolk.at,PartnerFolk.goal,.41f))PartnerFolk.pace=0;
                base.Tick(g,dt);
            }
        }

        sealed partial class ListVerse127:ShowVerse127
        {
            internal override string Id=>"verse127list";
            internal override string Title=>"The Short List";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>15,Prize.Answer2=>18,_=>0};
            // The southern Hicks Way walks have room for both the bench and the approach.
            internal override Vector2 Seed=>new(-1110,380);
            protected override string File=>"List";
            protected override Vector2 Caller=>At(-3.27f,-.89f);
            protected override Vector2 Partner=>At(2.57f,-1.02f);
            Vector2 Feed=>At(-3.42f,.74f);
            Vector2 Stop=>At(3.6f,.7f);
            protected override string Offer=>"{Use} Help name two falcons";
            protected override string Choice=>"{Use} Initial   Hold {Use} Full title";
            protected override string Action=>Phase switch{
                2=>"{Use} Feed the label",4=>"{Use} Hit the red stop",_=>null};
            protected override float Radius=>Phase==0?2.5f:1.48f;
            protected override void StartShow()=>Step(2,Feed,"Turn the crank by the paper rolls",2,1);
            protected override void Press(Homecoming g){
                if(Phase==2){
                    Step(3,Stop,"[Ratchet] Follow the paper to the red stop",6,2);
                    Say(2);
                }else if(Phase==4){
                    Step(6,At(2.6f,.85f),"[Clack] Look under the paper cover",3,6);
                }
            }
            protected override void Advance(Homecoming g,float dt){
                if(Phase==2){if(Beat>=12)Stage.speed-=12;return;}
                Walk(ref CallerFolk,1.25f,-1.05f,.79f);
                if(Phase==3&&Beat>=7.6f||Phase==5&&Beat>=3)
                    Step(4,Stop,"[Bell] Hit the red stop at the end of the strip",7,7);
                else if(Phase==4&&Beat>=6)
                    Step(5,Stop,"Label slipped. Wait at the red stop for the bell",2,2);
                else if(Phase==6&&Beat>=3.1f){
                    Say(3);Step(7,At(2.6f,.85f),"Two birds, one label. Stand by the perches",3,3);
                }else if(Phase==7&&Beat>=4.3f)
                    Decide(At(2.6f,.85f),"At the perches, shorten the name or print it all");
            }
            protected override void Finale(bool second){
                host.events16GoalLine=second?"[Ratchet] Make way for the faculty":"[Clack] One character each";
            }
        }
    }
}
