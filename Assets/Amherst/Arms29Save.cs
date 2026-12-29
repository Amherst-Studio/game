using System;
using System.Globalization;
using System.Text;

// What was found is kept: one short text beside the pistol's and the knife's own keys, which stay
// the truth for those two. Which rows are owned, rounds and magazine of the found guns, and for
// every place and box the minutes of play until it is full again.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const string Arms29Key="arms29.v1";
        const int Arms29OwnMask=(1<<Arms29.Count)-1&~(1|1<<1|1<<7);

        partial void Arms29SaveTo(Valley.Store s){
            var text=new StringBuilder("1;").Append(arms29Own&Arms29OwnMask);
            for(int i=8;i<Arms29.Count;i++)text.Append(';').Append(arms29Rounds[i]).Append(';').Append(arms29Mag[i]);
            var minutes=new int[Arms29.PlaceCount+Arms29.BoxCount];
            Arms29PlacesPack(false,minutes);
            foreach(int m in minutes)text.Append(';').Append(m);
            s.SetString(Arms29Key,text.ToString());
        }
        // A save from before, or a broken one: no new weapons and every place full. Never an error.
        partial void Arms29LoadFrom(Valley.Store s){
            arms29Own&=~Arms29OwnMask;
            for(int i=2;i<Arms29.Count;i++)if(i!=7)arms29Rounds[i]=arms29Mag[i]=0;
            arms29Held=0;arms29Refill=0;
            var parts=(s.GetString(Arms29Key,"")??"").Split(';');
            int Read(int i)=>i<parts.Length&&int.TryParse(parts[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out int v)?v:0;
            bool known=Read(0)==1;
            if(known){
                arms29Own|=Read(1)&Arms29OwnMask;
                for(int i=8;i<Arms29.Count;i++){
                    if(!Arms29Owns(i))continue;
                    ref readonly var r=ref Arms29.Rows[i];
                    arms29Rounds[i]=Math.Clamp(Read(2+(i-8)*2),0,r.most);
                    arms29Mag[i]=Math.Clamp(Read(3+(i-8)*2),0,Math.Min(r.magazine,arms29Rounds[i]));
                    if(arms29Mag[i]==0&&arms29Rounds[i]>0)arms29Refill|=1<<i;
                }
            }
            var minutes=new int[Arms29.PlaceCount+Arms29.BoxCount];
            // The location timers follow the last saved gun, including in older saves.
            int start=parts.Length-minutes.Length;
            if(known&&start>=10)for(int i=0;i<minutes.Length;i++)minutes[i]=Read(start+i);
            Arms29PlacesPack(true,minutes);
        }
    }
}
