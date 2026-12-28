using System;
using System.Collections.Generic;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // ------------------------------------------------------------ crimes and wanted
        // True when the crime was passed on instead of counted here.
        bool Coop16Crime(float weight,float least,int victim){
            if(!coop16On)return false;
            if(coop16Client){
                var w=Coop16Begin16(C16Crime);
                new Coop29Crime{weight=weight,least=least,seat=Coop16Me,victim=victim&65535}.Write(w);Coop16Send(w);
                return true;
            }
            var at=coop16PoliceFor>0?coop16Guests[coop16PoliceFor].map:player;
            var mine=player;player=at;
            bool seen=street13Outcome==0&&Street13Witnessed(at,victim);
            player=mine;
            if(seen)Coop16Raise(at,weight,least);
            return true;
        }
        // Everybody within 150 m of a crime is wanted for it.
        void Coop16Raise(Vector2 at,float weight,float least){
            if(!coop16ServerOn&&(player-at).sqrMagnitude<Coop16Shared*Coop16Shared&&coop16PoliceFor<=0){
                street13Heat=Mathf.Min(5.5f,Mathf.Max(street13Heat+weight,least));
                int stars=Mathf.Min(5,Mathf.FloorToInt(street13Heat));
                street13Hidden=0;street13Changed=false;
                if(stars>street13Stars){if(street13Stars==0){street13LastSeen=player;street13Searching=false;}street13Stars=stars;}
            }
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||(g.map-at).sqrMagnitude>=Coop16Shared*Coop16Shared)continue;
                coop16Heat[id]=Mathf.Min(5.5f,Mathf.Max(coop16Heat[id]+weight,least));
                g.stars=Mathf.Max(g.stars,Mathf.Min(5,Mathf.FloorToInt(coop16Heat[id])));
                if(id==coop16PoliceFor){
                    street13Stars=g.stars;street13Heat=coop16Heat[id];
                    street13Hidden=0;street13Changed=false;
                }else{
                    coop29Records[id].street13Hidden=0;coop29Records[id].street13Changed=false;
                }
            }
        }
        void Coop16Cleared(){
            if(!coop16On||!coop16Client)return;
            coop16ClearedAt=Coop16Now;
            Coop29SendOutcome(0);
        }
        // A guest says it when the knock-out begins: the stars are only cleared 1.6 s later.
        void Coop16KnockedOut(){
            if(!coop16On||!coop16Client)return;
            Coop29SendOutcome(coop29FriendDown?3:1);coop29FriendDown=false;
        }
        // The one the mission's stars were set on is being taken away: the engine hears it (Missions13Sense),
        // and no retry until the fade, 3.8 s long, is surely over.
        void Coop16Taken(int id){
            if(id!=missions13HotGuest)return;
            heist29Taken=true;heist29RetryAt=Time.unscaledTime+4.5f;
        }
        // Nobody runs a pursuit at no stars, so what a guest's chase left out is taken away here.
        void Coop16ChaseOver(){
            if(!coop16Chasing||street13Stars!=0)return;
            coop16Chasing=false;Street13PoliceClear();
        }
        // The one police force goes after whoever is wanted most. True when it has been run here.
        bool Coop16Police(float dt){
            if(!coop16On||coop16PoliceFor>=0)return false;
            if(coop16Client){Street13PoliceSubmit();return true;}
            // Riding with a friend, the host's own stars wait; a host indoors does not outrank a guest.
            int best=0,most=coop16ServerOn||aboard14||rooms19Room!=null?0:street13Stars;
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.stars==0)coop16Heat[id]=0;
                if(g.here&&g.heard&&g.stars>most&&(g.flags&F16Indoors)==0){most=g.stars;best=id;}
            }
            // Nobody left to chase (knocked out, gone, or indoors): the force does not stay standing in the town.
            if(best==0){Coop16ChaseOver();return false;}
            coop16Chasing=true;
            var kept=Coop29As(best);
            // Police30 alone updates the last sighting, even far from the search area.
            try{if(kept.active)Street13PoliceTick(dt);}
            finally{Coop29Back(kept);}
            return true;
        }
        bool Coop16GuestWanted(){
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.here&&g.heard&&g.stars>0&&(g.flags&F16Indoors)==0)return true;
            }
            return false;
        }
        // Harm meant for the guest the police are after.
        bool Coop16Harm(float amount){
            if(!coop29Away)return false;
            var w=Coop16Begin16(C16Hurt);w.F32(Coop29Amount(amount));coop16.Send(coop16PoliceFor,w.Data,w.Length,true);
            return true;
        }
        bool Coop16Arrested(int outcome){
            if(!coop29Away||outcome!=2)return false;
            var g=coop16Guests[coop16PoliceFor];
            var w=Coop16Begin16(C16Arrest);new Coop29Arrest().Write(w);coop16.Send(coop16PoliceFor,w.Data,w.Length,true);
            Coop16Taken(coop16PoliceFor);
            street13Stars=g.stars=0;street13Heat=coop16Heat[coop16PoliceFor]=0;Street13PoliceClear();
            return true;
        }
        // Package 2 replaces this compatibility body.
        partial void Coop29HearCrime(int from,in Coop29Crime crime){
            var g=coop16Guests[crime.seat];
            if(g.here&&g.heard)Coop16Raise(g.map,crime.weight,crime.least);
        }
    }
}
