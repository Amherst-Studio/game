using System;
using UnityEngine;

namespace Amherst
{
    // The player's own car, left standing in a lane. The town's cars used to stand behind it until they were taken away,
    // a minute and a half each, and the friend's car behind them. Now they go round it, the way they go round a wreck.
    public sealed partial class Homecoming
    {
        const int OwnUid16=-1;                     // in crash8Past: going round the player's own car
        static readonly bool ownRound16=!Valley.Has("-noround16");
        // True while it is the own car that is being passed.
        bool OwnRound16(Neighbor car){
            var rel=shellMap-car.lane;
            float ahead=Vector2.Dot(rel,car.forward);
            if(car.crash8Past==OwnUid16){
                if(ahead<-6.5f||rel.sqrMagnitude>20*20){car.crash8Past=0;car.crash8Want=0;}
                return true;
            }
            if(!ownRound16||!walking||car.ride14||car.crash8Past!=0||car.stuck<3.5f||car.curving||parkFloor!=car.deck||ahead<0||ahead>13)return false;
            var right=new Vector2(-car.forward.y,car.forward.x);
            float turned=Mathf.Abs(Vector2.Dot(shellForward,right)),with=Mathf.Abs(Vector2.Dot(shellForward,car.forward));
            // Only the car right behind it, not the queue.
            if(ahead-.5f*(shellLength*with+shellWidth*turned+BodyLength(car))>3.4f)return false;
            float want=Vector2.Dot(rel,right)-.5f*(shellLength*turned+shellWidth*with+BodyWidth(car))-.45f;
            if(want< -4.6f||want>0)return false;
            // Nobody coming the other way, or beside it.
            for(int k=0;k<traffic.Count;k++){
                var o=traffic[k];
                if(o==car||o.crash8!=0||o.deck!=car.deck)continue;
                var at=o.lane-car.lane;
                float a=Vector2.Dot(at,car.forward);
                if(a>-5&&a<38&&Mathf.Abs(Vector2.Dot(at,right)-want)<2.1f)return false;
            }
            car.crash8Past=OwnUid16;car.crash8Want=want;
            return true;
        }
        // For the test's log: what holds a town car that stands in the friend's way.
        string Held16(Neighbor c){
            var rel=shellMap-c.lane;var right=new Vector2(-c.forward.y,c.forward.x);var park=parkedMap-c.lane;
            float folk=99;
            for(int w=0;w<Valley.WalkerCount&&w<Valley.Walkers.Length;w++)if(Valley.Walkers[w].crossing)folk=Mathf.Min(folk,Vector2.Distance(Valley.Walkers[w].map,c.lane));
            return FormattableString.Invariant($"[town car {c.uid} {BodyLength(c):F2}x{BodyWidth(c):F2} stands {c.stuck:F0} s, own car {Vector2.Dot(rel,c.forward):F2} ahead {Vector2.Dot(rel,right):F2} right, lane test {Vector2.Dot(park,right):F2} right, body stop {SolidBlocks(c,c.lane+c.forward*.2f,c.forward,c.deck)}, passing {c.crash8Past}, held {c.held}, signs {c.want}, nearest person crossing {folk:F1} m]");
        }
    }
}
