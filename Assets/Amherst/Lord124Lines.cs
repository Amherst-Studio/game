using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        // Recording direction only. Each subtitle is also the Voice76 lookup key.
        internal const string Lord124Voice="old British officer, invented, no real person";
        internal static readonly (int actor,string mood,string text)[] Lord124Lines={
            (0,"dazed","Where's my horse? I was in Montreal a moment ago."),
            (0,"imperious","You there. Stand to attention. Whose green is this?"),
            (1,"dry","It's the Common. We all use it."),
            (0,"delighted","Amherst! Well, that's settled. It belongs to me."),
            (1,"formal","The meeting will come to order. First up, the sidewalks."),
            (0,"indignant","I call this meeting to order! Who's been sitting in my chair?"),
            (2,"firm","Sir, you get two minutes, same as everybody else."),
            (0,"baffled","Two minutes? I had an entire province."),
            (1,"quiet","Here's that book you wanted. The letters are in the back."),
            (0,"pleased","My biography! Read me the dedication."),
            (2,"level","It's a history of the people who lived here before you."),
            (0,"uneasy","I see. Perhaps we'll skip the reading."),
            (0,"proud","Lord Jeffery Amherst. General of His Majesty's forces. It's 1760."),
            (1,"flat","I know who you are. I've read what you wrote."),
            (1,"serious","In 1763, you urged the use of smallpox against Native people."),
            (2,"firm","People here remember that. You don't speak for this town."),
            (0,"brisk","You. I'll require an aide."),
            (0,"commanding","First, fetch my tribute from the shop. I'll accept pies."),
            (1,"amused","They'll give you a receipt. That's about it."),
            (0,"outraged","A bill? For me?"),
            (0,"stern","Second, arrest that iron fellow taking coins by the road."),
            (0,"cross","Parking meter, I place you under arrest!"),
            (2,"dry","He's got another forty minutes on the clock."),
            (0,"urgent","Third, flag down the prison coach. The long one with all the windows."),
            (1,"patient","That's the bus. It's free. You still have to wait in line."),
            (0,"anxious","The prisoners are getting off. Why is nobody stopping them?"),
            (2,"pleased","They voted. You can be in charge of the lost and found."),
            (0,"deflated","My first appointment, and I've already lost my hat."),
            (0,"furious","You dispute my title? I demand satisfaction."),
            (0,"pompous","Ten paces. Turn on my word."),
            (0,"determined","Ready. Aim. Fire!"),
            (0,"stunned","That was the flint."),
            (0,"embarrassed","I distinctly remember loading this in June."),
            (1,"dry","Want me to stand here till next June?"),
            (0,"tentative","Do they really know what I wrote?"),
            (1,"level","Yes. We read your letters. We teach them."),
            (0,"shaken","Then where might I be welcome?"),
            (2,"flat","Nowhere."),
            (0,"quiet","I'll go."),
            (0,"frightened","Stand back! I'm leaving!"),
            (0,"panicked","Where's that blasted circle?"),
            (2,"relieved","There he goes. Give him room."),
            (0,"worried","My machine came apart. Have you seen a gold watch?"),
            (1,"helpful","Something landed over there. I heard it ticking."),
            (0,"hopeful","Wind it backward, please. Just to 1760."),
            (2,"curious","Hear that? It's ticking the other way."),
            (0,"relieved","Ah. There's Montreal."),
            (1,"calm","Shut it behind you."),
            (0,"alarmed","It's going without me!"),
            (1,"matter-of-fact","He left a mark on the grass."),
            (2,"calm","Let's get back to the meeting."),
            (1,"quiet","I'll put the book back."),
            (0,"confused","I asked for a coach. What do you mean, out of service?"),
            (0,"offended","This is a most irregular town."),
            (0,"flustered","Never mind the meter. It seems to have escaped."),
        };

        void Lord124Speak(){
            Voice76.Hush76(840370);
            if(events16SayLeft<=0)return;
            var line=Voice76.Find76(events16Say);
            if(line==null)return;
            // Let the officer finish before the next reply cuts him off.
            if(line.clip)events16SayLeft=Mathf.Max(events16SayLeft,line.clip.length+.12f);
            foreach(var row in Lord124Lines)if(row.text==events16Say){
                events16Game.SpeakOdd84(line,row.actor,events16Folk[row.actor].at);
                break;
            }
        }
    }
}
