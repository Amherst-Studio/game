namespace Amherst
{
    // A horn is a timed request on the traffic mover. The host publishes the
    // current pulse with the brakes so both listeners hear the same taps.
    public struct TrafficHorn
    {
        float start23,end23;
        bool pair23;
        public void Request23(float now,int taps){
            pair23=taps>1;
            start23=now;
            end23=now+(pair23?.55f:.4f);
        }
        public bool Active23(float now)=>now<end23&&now>=start23&&
            (!pair23||now-start23<.2f||now-start23>=.33f);
    }
}
