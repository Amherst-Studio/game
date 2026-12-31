using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Odd84(Quest84[] q){
            q[35-Quest84First]=new ValetOdd84();
            q[36-Quest84First]=new GhostOdd84();
            q[37-Quest84First]=new PhotoOdd84();
            q[38-Quest84First]=new WrestleOdd84();
            q[39-Quest84First]=new UfoOdd84();
            q[Lord124Kind-Quest84First]=new Lord124();
        }

        static readonly string[] namesOdd84={"Valet","Hunter","Sound tech","Client","Challenger","Champion","Sky watcher","Husband"};
        static readonly string[][] linesOdd84={
            new[]{
                "Good evening. Complimentary valet for the restaurant.",
                "The slippers? Quiet on the gravel.",
                "Oh, this one's got heated seats!",
                "Terribly sorry! Which pedal makes it park?",
                "Your car, as promised. I took the liberty of moving it.",
                "Fine. You caught me. Keep the tips.",
                "Thank you. I'll steal something with a bus pass next time.",
            },
            new[]{
                "Hey! Hold this light! Something in there just asked for my mother.",
                "Keep it on that noise. My meter just peed a little.",
                "It's a raccoon. That's a hell of a vocabulary.",
                "Fine! Keep the light! I'll grow new eyes!",
            },
            new[]{
                "Count our shadows. Why are there four?",
                "We split the money three ways. It wanted cash.",
                "You sold the tape? I look like a damn sock in night vision!",
            },
            new[]{
                "That guy! Three pictures. Two hundred bucks. Don't let him see you.",
                "He comes home sweaty on Tuesdays. We don't own a treadmill.",
                "Dance lessons? For me? Oh, that sneaky little sweetheart.",
                "Another hundred to see the pictures? You absolute parasite.",
                "A second family? Good. They can have his laundry.",
                "He waved at you. Hell of a detective.",
            },
            new[]{
                "Hey! Wear my mask and fight him. You can have my half!",
                "The folding chair was supposed to fold. He's serious.",
                "You won! My mother can finally watch the replay!",
                "You took a dive? Hell, I could've done that.",
            },
            new[]{
                "Nice cape! Did your bathroom lose a curtain?",
                "Stay down for five seconds. I'll make it worth your while.",
                "You owe the grass an apology.",
            },
            new[]{
                "They're coming back tonight! I bet my car on it.",
                "Out in the field. Stand still. They hate fidgeting.",
                "Look up! There!",
                "Police helicopter. Same damn searchlight as last time.",
                "Student drone club. I paid taxes for that.",
                "Why's my watch running backwards?",
                "Keep the car. I'm walking home under cover.",
            },
            new[]{
                "One, two, three. Her birthday's Friday. Please tell me I'm getting better.",
            },
        };
        void SayOdd84(int voice,int index){
            string line=linesOdd84[voice-370][index];
            Events16Say(namesOdd84[voice-370],line,Mathf.Max(3.4f,line.Length*.066f));
            SpeakOdd84();
        }
        void SpeakOdd84(){
            if(events16Kind==Lord124Kind){Lord124Speak();return;}
            if(events16Kind<35||events16Kind>39||events16SayLeft<=0)return;
            // A quick answer can arrive before the greeting finishes.
            Voice76.Hush76(840370);
            var line=Voice76.Find76(events16Say);
            if(line==null||line.voice<370||line.voice>377)return;
            int i=line.voice is 372 or 375 or 377?1:0;
            events16Game.SpeakOdd84(line,i,events16Folk[i].at);
        }
    }

    public sealed partial class Homecoming
    {
        internal void SpeakOdd84(Voice76.Line76 line,int folk,Vector2 at){
            var head=PerformerOdd84(folk,-1)?.head;
            Voice76.Play76(line,840370,2,head?head.position:data.World(at,1.6f+town.WalkLift(at)),follow:head);
        }
        partial void PoseOdd84(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if(kind==Events16Host.Lord124Kind)Lord124Pose(rig,folk,act);
            else if(kind==35||kind==39)PoseCarsOdd84(rig,kind,folk,role,act,dt);
            else if(kind==36||kind==38)PoseOddNight84(rig,kind,folk,role,act,dt);
            else if(kind==37&&act==1){
                // Both dancers hold a ballroom frame through the side steps.
                rig.left.upper.localRotation*=Quaternion.Euler(0,-48,42);
                rig.right.upper.localRotation*=Quaternion.Euler(0,48,-42);
                rig.left.lower.localRotation*=Quaternion.Euler(0,-56,0);
                rig.right.lower.localRotation*=Quaternion.Euler(0,56,0);
                rig.spine.localRotation*=Quaternion.Euler(0,0,7*Mathf.Sin(Valley.Time*4));
            }
        }
    }
}
