using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Share the same signed distances across water triangles, wet sand,
        // leaf litter and the shrub line. Adjacent tile borders match exactly.
        Vector2[] ShoreProfile(Vector2 origin){
            if(Data.lakes.Nearby(WorldData.Cell(origin))){
                var shore=new Vector2[49*49];
                for(int j=0;j<=48;j++)for(int i=0;i<=48;i++)
                    shore[j*49+i]=new Vector2(Data.lakes.Distance(origin+new Vector2(i*3,j*3)),1);
                return shore;
            }
            bool campus=origin.x>=-1152&&origin.x< -864&&origin.y>=-144&&origin.y<288;
            if(!campus&&(origin.x>=-8||origin.x<=-520||origin.y>=-2808||origin.y<=-3288)){
                return null;
            }
            var values=new Vector2[49*49];
            for(int j=0;j<=48;j++)for(int i=0;i<=48;i++){
                float distance=campus?Data.controls.CampusDepth((int)origin.x+i*3,(int)origin.y+j*3):Data.controls.ShoreNode((int)origin.x+i*3,(int)origin.y+j*3);
                values[j*49+i]=new Vector2(distance,0);
            }
            return values;
        }
        Texture2D BankMask(Vector2[] profile){
            if(profile==null){groundMix.SetFloat("_HasBank",0);return null;}
            var tex=new Texture2D(49,49,TextureFormat.RFloat,false,true){
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            float[] d=new float[profile.Length];
            for(int k=0;k<d.Length;k++)d[k]=profile[k].x;
            tex.SetPixelData(d,0);tex.Apply(false,true);
            groundMix.SetTexture("_BankDepth",tex);
            groundMix.SetFloat("_HasBank",1+profile[0].y);
            return tex;
        }
        void Shoreline(Block block,Vector2 origin,Vector2[] profile){
            var random=new System.Random(block.tile.cell.x*59539+block.tile.cell.y*503);
            float R()=>(float)random.NextDouble();
            for(int j=0;j<48;j++)for(int i=0;i<48;i++){
                int k=j*49+i;
                if(profile[k].x>4||profile[k].x< -19)continue;
                float u=R(),v=R();
                var p=origin+new Vector2((i+u)*3,(j+v)*3);
                float bank=-Mathf.Lerp(Mathf.Lerp(profile[k].x,profile[k+1].x,u),
                    Mathf.Lerp(profile[k+49].x,profile[k+50].x,u),v);
                bool campus=origin.x< -860;
                if(bank<.53f||bank>(campus?3.25f:15.5f)||RiverOpening(p))continue;
                // South and north beach openings, spillway and inlet.
                if((p.x> -198&&p.x< -158&&p.y> -2945)||
                   (p.x< -356&&p.y> -3035&&p.y< -2999)||
                   (p.y> -2842&&p.x< -289)||(p.x> -91&&p.y> -3001))continue;
                float patch=Mathf.PerlinNoise(p.x*.062f,p.y*.062f);
                if(patch+R()*.58f<.39f+bank*.018f)continue;
                var color=block.tile.At(p);
                if(color.b>color.g||color.b>105||color.g<105)continue;
                if(campus){
                    // Fringe of low leaves on the natural banks. Keep the
                    // north and south retaining edges and paths clear.
                    if(p.y< -54||p.y>166||bank>2.38f)continue;
                    for(int shoot=0;shoot<4;shoot++){
                        var point=p+new Vector2(R()-.5f,R()-.5f)*1.85f;
                        var spot=Data.World(point,-.1f);
                        if(spot.y< -29.22f||spot.y> -28.09f)continue;
                        float blade=.069f+R()*.067f;
                        block.Frond(random.Next(6),Matrix4x4.TRS(spot,
                            Quaternion.Euler(0,R()*360,0),new Vector3(blade,blade*1.19f,blade)));
                    }
                    continue;
                }
                if(Data.Height(p)<-28.84f)continue;
                int variety=random.Next(3);
                float radius=.29f+.34f*R()+patch*.16f;
                float scale=.095f+R()*.24f+bank*.012f;
                // Competing shade-tolerant shrubs fill the gaps beneath
                // mature trunks. Sink their lowest branches into the slope.
                block.Add(6+variety,Matrix4x4.TRS(Data.World(p,-.23f-scale*.73f),
                    Quaternion.Euler(0,360*R(),0),new Vector3(radius,scale,radius)));
            }
        }
    }
}
