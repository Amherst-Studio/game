using Reason=Amherst.Homecoming.Face315Reason;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        internal int Face315Leader(int local)=>events16Joined?(coop29Mirror<0?local:coop29Mirror):-1;

        // These are the same act numbers Pose84 gets from the scene picture.
        internal bool Face315Scene(int i,out Reason reason){
            reason=Reason.Offstage;
            if(!events16LiveOn||(uint)i>=Events16FolkMax||!events16Folk[i].on)return false;
            ref var f=ref events16Folk[i];
            if(f.aboard)reason=Reason.Riding;
            else if(f.down)reason=Reason.Hurt;
            else if(fights84[i])reason=Reason.Fighting;
            else if(events16Kind==Events20Protest&&f.role is Events20RoleProtester or Events20RoleCounter||
                events16Kind==Events20Turkey&&f.role==1)reason=Reason.Carrying;
            else reason=Face315Act(events16Kind,i,f.act84,events16Phase,events16Joined);
            return true;
        }

        internal static Reason Face315Act(int kind,int i,int act,int phase,bool joined){
            switch(kind){
                case 25 when i!=0&&phase==1:return Reason.Partner;
                case Events16Music:return Reason.Music;
                case Events16Bag when i==1:return Reason.Fleeing;
                case Events20Influencer:return Reason.Performing;
                case Events20Proposal when joined&&phase>=2:return Reason.Partner;
                case Events20Mugger:return Reason.Aiming;
                case 20 or 21 when act>=2:return Reason.Performing; // Swimming
                case 22 when i==0&&act is 1 or 3:
                case 23 when act==2:
                case 25 when i==0&&act is 1 or 3 or 14:
                case 30 or 31 or 34 or 35 when act!=0:return Reason.Riding;
                case 27 when i==1||act==4:return Reason.Hands;
                case 28 when i==0&&act is >=5 and <=13:return Reason.Performing;
                case 29 when i==0&&act==1:return Reason.Posing;
                case >=25 and <=29 when act==27:return Reason.Hurt;
                case >=25 and <=29 when act==28:return Reason.Fleeing;
                case >=25 and <=29 when act>=20:return Reason.Fighting;
                case 36 when act!=0:return Reason.Carrying;
                case 37 when act==1:return Reason.Performing;
                case 38 when i==0&&act==1:return Reason.Posing;
                case 39 when act!=0:return Reason.Hands;
                case 40 when i==0&&phase==0:
                case 41 when i==0&&phase is 0 or 1 or 13:return Reason.Hands;
                case 42 when joined&&i==0:return Reason.Pointing;
                case 44 when joined:return Reason.Hands;
                case >=43 and <=45 when act is 2 or 4:return Reason.Pointing;
                case >=43 and <=45 when act!=0:return Reason.Performing;
                case >=46 and <=48 when act==10:return Reason.Seated;
                case >=46 and <=48 when act!=0&&act!=7:return Reason.Posing;
                case 49 when i==0:return Reason.Performing;
                case 49 when act is 2 or 4:return Reason.Hands;
                case 50 or 51 when joined:return Reason.Hands;
                case Lord124Kind when act==1:return Reason.Pointing;
                case Lord124Kind when act is 3 or 6:return Reason.Aiming;
                case Lord124Kind when act is 4 or 5:return Reason.Hurt;
                case 54 or 55 when joined:return Reason.Performing;
                case 56 when act is 4 or 5:return Reason.Seated;
                case 57 when i==1&&act==2:return Reason.Reading;
                case 57 when i==1:return Reason.Seated;
                case 58 when i==1&&act!=1:return Reason.Carrying;
                case 59 or 60 when joined:return Reason.Hands;
                case 61 when i==1:return Reason.Seated;
                case 62 when act==4:return Reason.Seated;
                case 62 when act==6:return Reason.Reading;
                case 62 or 63 when act is 2 or 7:return Reason.Pointing;
                case 63 when joined:return Reason.Performing;
                default:return Reason.Address;
            }
        }
    }
}
