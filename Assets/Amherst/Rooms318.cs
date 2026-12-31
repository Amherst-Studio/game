using UnityEngine;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
        string rooms128Caption;

        // A talk card stays open after the person finishes speaking.
        internal void Rooms128Caption(){
            if(rooms128Caption==Card)return;
            if(!string.IsNullOrEmpty(rooms128Caption))game?.Face127Stop(rooms128Caption);
            rooms128Caption=Card;
            if(inside==null||string.IsNullOrEmpty(Card)||System.Array.IndexOf(Said,Card)<0)return;
            var actions=inside.room.actions;
            if((uint)offerAction>=actions.Length)return;
            var a=actions[offerAction];
            if(a.verb!="talk")return;
            float best=1.7f*1.7f;
            Rooms19Guest speaker=null;
            foreach(var g in inside.guests){
                float d=new Vector2(g.spot.x-a.x,g.spot.y-a.y).sqrMagnitude;
                if(d>=best)continue;
                speaker=g;best=d;
            }
            if(speaker!=null)game.Rooms128Line(speaker,Card);
        }
    }

    public sealed partial class Homecoming
    {
        internal void Rooms128Line(Rooms19Guest guest,string words){
            var head=((CastRig)guest.rig).head;
            Face127Say(1271900,head,head.position,words,"calm",duration:Amherst.Activities.Engine.Reading(words));
        }
    }
}
