#ifndef AMHERST_TOWNROOM_INCLUDED
#define AMHERST_TOWNROOM_INCLUDED

// A single town triangle can cover several storeys. Select in world space per fragment.
float TownPick(float2 p)
{
    float3 q=frac(float3(p.xyx)*.1031);
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}

void TownRoom_float(float3 PositionWS, float4 RoomLight, out float3 Radiance, out float Visibility)
{
    float3 site=PositionWS+(PositionWS-_WorldSpaceCameraPos)*(.001/.999);
    float3 grid=site/float3(2.6,3.1,2.6)+float3(.13,.37,.71);
    float3 room=floor(grid);
    float pick=TownPick(room.xz+room.y*19.19);
    Visibility=step(pick,RoomLight.x*.8)*step(.0001,RoomLight.y);
    float other=TownPick(room.zx*1.7+room.y*7.3+3.1);
    float3 tone=float3(1.,.72,.44)*lerp(float3(1,1,1),float3(.86,1.12,1.7),step(.8,other));
    Radiance=tone*(.55+.45*frac(grid.y))*(.55+.7*frac(other*5.3))*RoomLight.y
        *exp(-distance(site,_WorldSpaceCameraPos)*RoomLight.z*.7);
}

#endif
