using UnityEngine;

namespace Amherst
{
    // The aluminium boat in numbers: 50 patches of hull skin, weights, outboard and drag. Worked out from the model and
    // fitted to published figures of 14 foot aluminium boats with 6 hp. Written by a script from table.json, not by hand.
    static class Lake27Table
    {
        internal struct Patch{public Vector3 at,normal;public float area,soft;internal Patch(float x,float y,float z,float a,float nx,float ny,float nz,float s){at=new Vector3(x,y,z);area=a;normal=new Vector3(nx,ny,nz);soft=s;}}
        internal static readonly Patch[] Hull={
            new Patch(0.1713f,0.1288f,-2.0524f,0.1007f,0f,-0.225f,-0.9744f,0.1111f),new Patch(0.1993f,0.3764f,-2.1095f,0.1926f,0f,-0.225f,-0.9744f,0.1536f),
            new Patch(0.1908f,0.0215f,-1.7391f,0.1922f,0.1327f,-0.9912f,-0.0019f,0.1534f),new Patch(0.4511f,0.0705f,-1.7395f,0.1379f,0.322f,-0.9467f,-0.0119f,0.13f),
            new Patch(0.5976f,0.1981f,-1.7565f,0.105f,0.9423f,-0.3296f,-0.0586f,0.1134f),new Patch(0.6304f,0.409f,-1.7815f,0.1733f,0.9825f,-0.17f,-0.0766f,0.1457f),
            new Patch(0.1909f,0.0207f,-1.1003f,0.2331f,0.1282f,-0.9917f,-0.0008f,0.169f),new Patch(0.4613f,0.0709f,-1.0994f,0.1777f,0.3057f,-0.9521f,0.0004f,0.1475f),
            new Patch(0.625f,0.1985f,-1.0975f,0.1215f,0.9223f,-0.3859f,-0.0206f,0.122f),new Patch(0.6687f,0.4151f,-1.0952f,0.1937f,0.9797f,-0.198f,-0.0302f,0.154f),
            new Patch(0.1901f,0.0212f,-0.3996f,0.2321f,0.1343f,-0.9909f,0.0041f,0.1686f),new Patch(0.4523f,0.0744f,-0.4112f,0.169f,0.3101f,-0.9504f,0.0234f,0.1439f),
            new Patch(0.6211f,0.2007f,-0.3986f,0.1285f,0.8695f,-0.4921f,0.0434f,0.1255f),new Patch(0.674f,0.4269f,-0.3924f,0.2113f,0.9821f,-0.1862f,0.0299f,0.1609f),
            new Patch(0.1914f,0.0291f,0.301f,0.2359f,0.1938f,-0.9808f,0.0207f,0.17f),new Patch(0.4055f,0.0878f,0.2351f,0.0973f,0.385f,-0.9198f,0.076f,0.1092f),
            new Patch(0.5351f,0.2017f,0.2976f,0.1488f,0.7536f,-0.6388f,0.1547f,0.135f),new Patch(0.6134f,0.4391f,0.3125f,0.2326f,0.9714f,-0.1791f,0.1562f,0.1688f),
            new Patch(0.1736f,0.0486f,0.9308f,0.1849f,0.3664f,-0.9278f,0.0698f,0.1505f),new Patch(0.3458f,0.1102f,0.7102f,0.005f,0.5526f,-0.8211f,0.1432f,0.0247f),
            new Patch(0.364f,0.1946f,0.9486f,0.1212f,0.7922f,-0.5603f,0.2417f,0.1218f),new Patch(0.4684f,0.4507f,0.9556f,0.2401f,0.9152f,-0.2854f,0.2846f,0.1715f),
            new Patch(0.0988f,0.0838f,1.5182f,0.1259f,0.7084f,-0.6816f,0.1836f,0.1242f),new Patch(0.1821f,0.2628f,1.6232f,0.175f,0.8758f,-0.34f,0.3427f,0.1464f),
            new Patch(0.2267f,0.5273f,1.6875f,0.3228f,0.8917f,-0.1812f,0.4148f,0.1989f),new Patch(-0.1754f,0.1323f,-2.0532f,0.1051f,0f,-0.225f,-0.9744f,0.1135f),
            new Patch(-0.1995f,0.3778f,-2.1099f,0.1863f,0f,-0.225f,-0.9744f,0.1511f),new Patch(-0.1908f,0.0215f,-1.7391f,0.1922f,-0.1327f,-0.9912f,-0.0019f,0.1534f),
            new Patch(-0.4511f,0.0705f,-1.7395f,0.1379f,-0.322f,-0.9467f,-0.0119f,0.13f),new Patch(-0.5976f,0.1981f,-1.7565f,0.105f,-0.9423f,-0.3296f,-0.0586f,0.1134f),
            new Patch(-0.6304f,0.409f,-1.7815f,0.1733f,-0.9825f,-0.17f,-0.0766f,0.1457f),new Patch(-0.1909f,0.0207f,-1.1003f,0.2331f,-0.1282f,-0.9917f,-0.0008f,0.169f),
            new Patch(-0.4613f,0.0709f,-1.0994f,0.1777f,-0.3057f,-0.9521f,0.0004f,0.1475f),new Patch(-0.625f,0.1985f,-1.0975f,0.1215f,-0.9223f,-0.3859f,-0.0206f,0.122f),
            new Patch(-0.6687f,0.4151f,-1.0952f,0.1937f,-0.9797f,-0.198f,-0.0302f,0.154f),new Patch(-0.1901f,0.0212f,-0.3996f,0.2321f,-0.1343f,-0.9909f,0.0041f,0.1686f),
            new Patch(-0.4523f,0.0744f,-0.4112f,0.169f,-0.3101f,-0.9504f,0.0234f,0.1439f),new Patch(-0.6211f,0.2007f,-0.3986f,0.1285f,-0.8695f,-0.4921f,0.0434f,0.1255f),
            new Patch(-0.674f,0.4269f,-0.3924f,0.2113f,-0.9821f,-0.1862f,0.0299f,0.1609f),new Patch(-0.1914f,0.0291f,0.301f,0.2359f,-0.1938f,-0.9808f,0.0207f,0.17f),
            new Patch(-0.4055f,0.0878f,0.2351f,0.0973f,-0.385f,-0.9198f,0.076f,0.1092f),new Patch(-0.5351f,0.2017f,0.2976f,0.1488f,-0.7536f,-0.6388f,0.1547f,0.135f),
            new Patch(-0.6134f,0.4391f,0.3125f,0.2326f,-0.9714f,-0.1791f,0.1562f,0.1688f),new Patch(-0.1736f,0.0486f,0.9308f,0.1849f,-0.3664f,-0.9278f,0.0698f,0.1505f),
            new Patch(-0.3458f,0.1102f,0.7102f,0.005f,-0.5526f,-0.8211f,0.1432f,0.0247f),new Patch(-0.364f,0.1946f,0.9486f,0.1212f,-0.7922f,-0.5603f,0.2417f,0.1218f),
            new Patch(-0.4684f,0.4507f,0.9556f,0.2401f,-0.9152f,-0.2854f,0.2846f,0.1715f),new Patch(-0.0988f,0.0838f,1.5182f,0.1259f,-0.7084f,-0.6816f,0.1836f,0.1242f),
            new Patch(-0.1821f,0.2628f,1.6232f,0.175f,-0.8758f,-0.34f,0.3427f,0.1464f),new Patch(-0.2267f,0.5273f,1.6875f,0.3228f,-0.8917f,-0.1812f,0.4148f,0.1989f),
        };
        internal static readonly Vector4[] Mass={new Vector4(0f,0.24f,-0.08f,66.7f),new Vector4(0f,0.55f,-2.33f,26.3f),new Vector4(0.03f,0.18f,0.42f,8f),new Vector4(0f,0.25f,-0.3f,6f)};      // where, kilograms
        internal static readonly Vector3[] Keel={new Vector3(0f,0.05f,1.1f),new Vector3(0f,0.02f,-0.2f),new Vector3(0f,0.02f,-1.6f)};
        internal static readonly Vector3[] Cleats={new Vector3(0.6f,0.5f,-1.95f),new Vector3(-0.6f,0.5f,-1.95f)};
        internal static readonly Vector3 Seat=new Vector3(0.24f,0.347f,-1.5f),BowEye=new Vector3(0f,0.3231f,2.0895f),Pivot=new Vector3(0f,0.45f,-2.25f),TiltPivot=new Vector3(0f,0.47f,-2.176f),Prop=new Vector3(0f,-0.15f,-2.478f);
        internal static readonly Vector2[] Torque={new Vector2(0f,6f),new Vector2(2000f,7.4f),new Vector2(3500f,7.95f),new Vector2(4500f,8f),new Vector2(5500f,7.77f),new Vector2(6000f,6.6f),new Vector2(6300f,0f)};
        internal static readonly Vector3 HullSpin=new Vector3(1.55f,1.7f,0.34f);       // square metres of inertia about right, up, ahead
        internal static readonly Vector3 Added=new Vector3(0.35f,0.9f,0.06f);          // water carried along, share of the mass
        internal static readonly Vector3 AddedSpin=new Vector3(1.1f,0.5f,0.8f);
        internal const float VPlane0=1.6f,VPlane1=4.2f;
        internal const float CLow=0.1f,CPlane=1.4f,CDamp=1.1f,Cf=0.0036f,Hump=0.042f,HumpBow=0.5f;
        internal const float VHump=2.9f,WHump=1.1f,KeelArea=0.055f,KeelLift=1.7f,KeelDrag=2f,Gear=2.08f;
        internal const float GearEff=0.95f,PropD=0.1956f,Kt0=0.416f,J0=1.14f,Kq0=0.06f,Jq=1.527f;
        internal const float Inertia=0.01f,Idle=900f,Skeg=0.032f,SkegLift=2.6f,LegDrag=0.004f,WindSide=1.55f;
        internal const float WindFront=0.85f,WindCd=1.05f;
    }
}
