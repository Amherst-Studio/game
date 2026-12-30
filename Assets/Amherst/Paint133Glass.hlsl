#include "Assets/Amherst/Paint133Common.hlsl"

float4 tint = SAMPLE_TEXTURE2D(BaseMap.tex,BaseMap.samplerstate,Coords.xy) * BaseColor;
float front = smoothstep(.38,.77,abs(n.z)) * step(.02,p.z);
float side = saturate(abs(n.x));
float height = (p.y - Paint133State.z) / max(.65,width);
float x = p.x / max(.65,width);
float2 left = float2(x + .18,height + .11);
float2 right = float2(x - .50,height + .11);
// The blades pivot in the same direction. The unswept passenger corner keeps a dust crescent.
float blade = min(max(length(left)-.70,-left.x-.42*left.y),max(length(right)-.67,-right.x-.42*right.y));
float sweep = front * (1-smoothstep(-.012,.012,blade)) * smoothstep(-.05,.02,height);
float edge = saturate(1-abs(blade-.012)*87) * front * detail;
float filmMask = saturate(1 - .93*sweep + edge*.58);
float filmDust = film.x * (.073 + .07*grain.a) * filmMask * (1-.61*wet);
float filmWet = wet * filmMask;
OutBaseColor = tint.rgb * float3(.82,1.05,1.09) + filmDust * float3(.35,.28,.19);
OutAlpha = saturate(tint.a * (1 - .29*front) + filmDust + side*(seed-.5)*.095);
OutSmoothness = saturate(Smoothness - filmDust*.88 - .055*filmWet);
OutNormalWS = TransformObjectToWorldNormal(n + deltaN * (.45 * filmMask));
OutOcclusion = 1;
OutMetallic = 0;
OutEmission = 0;

