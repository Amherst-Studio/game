using System.Collections.Generic;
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
        // Flat water over the ground grid of one square, wherever the shore profile is wet. null on dry squares.
        Mesh PondWater(Vector3[] ground,Vector2[] depths,int[] indices,float level){
            var bed=new List<Vector3>(ground.Length);
            var tris=new List<int>();
            foreach(var pt in ground)bed.Add(new Vector3(pt.x,level,pt.z));
            for(int k=0;k<indices.Length;k+=3){
                int a=indices[k],b=indices[k+1],c=indices[k+2];
                if(depths[a].x<0&&depths[b].x<0&&depths[c].x<0)continue;
                WaterTriangle(bed,tris,a,b,c);
            }
            if(tris.Count==0)return null;
            var water=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            water.SetVertices(bed);
            water.SetTriangles(tris,0);
            WaterFrame(water,bed);
            water.RecalculateBounds();
            return water;
        }
        GameObject PondFace(Transform parent,Vector2 origin,Mesh water){
            var face=Make(parent,origin.x< -860?"Campus Pond · surface":"Puffer’s Pond · surface",water,lake);
            face.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return face;
        }
        // Only live squares bring their pond water. Beyond them a flight looked at the painted background, in squares.
        // So each square also has a sheet of its own, shown while the live one is not there: never both at once.
        readonly List<(Vector2Int cell,GameObject face)> pondFar=new List<(Vector2Int,GameObject)>();
        void PondSurfaces(){
            void Span(int x0,int x1,int y0,int y1){
                var ground=new Vector3[49*49];
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    var cell=new Vector2Int(x,y);var origin=WorldData.Origin(cell);
                    var depths=ShoreProfile(origin);
                    if(depths==null||depths[0].y>0)continue;
                    for(int k=0;k<ground.Length;k++)ground[k]=new Vector3(origin.x+k%49*3,0,-(origin.y+k/49*3));
                    var water=PondWater(ground,depths,gridIndices,Swim21PondLevel(origin.x< -860));
                    if(!water)continue;
                    openWater.Add(water);
                    pondFar.Add((cell,PondFace(transform,origin,water)));
                }
            }
            Span(-3,-1,-22,-20);     // Puffer's Pond
            Span(-8,-7,-1,1);        // Campus Pond
        }
        void PondFarSync(){
            foreach(var (cell,face) in pondFar){
                bool on=!active.ContainsKey(cell);
                if(face.activeSelf!=on)face.SetActive(on);
            }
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
