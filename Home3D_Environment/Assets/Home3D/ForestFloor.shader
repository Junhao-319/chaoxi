Shader "Home/Forest floor" {
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
Pass { Tags {"LightMode"="UniversalForward"} Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fragment _ _LIGHT_COOKIES
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _GardenClimate,_GardenSky,_SurfaceReservoirs;
struct A{float3 p:POSITION;float3 n:NORMAL;half4 color:COLOR;float2 st:TEXCOORD0;};
struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;half3 dye:COLOR;float2 st:TEXCOORD2;};
V vert(A a){V o;o.w=TransformObjectToWorld(a.p);o.pos=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.dye=a.color.rgb;o.st=a.st;return o;}
float noise(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
half4 frag(V i,bool front:SV_IsFrontFace):SV_Target{
 float3 n=SafeNormalize(i.n)*(front?1:-1);float3 v=GetWorldSpaceNormalizeViewDir(i.w);
 float grain=noise(floor(i.w.xz*118+i.w.y*37));float patch=noise(floor(i.w.xz*17));
 float fresh=step(3.5,i.st.x),stone=step(2.5,i.st.x)*(1-fresh),moss=step(1.5,i.st.x)*(1-step(2.5,i.st.x));
 float wet=saturate(lerp(_SurfaceReservoirs.y,_SurfaceReservoirs.x,saturate(.35+.65*n.y))*(.61+.39*patch));
 float3 pigment=i.dye*(.82+.22*grain+.10*patch)*lerp(1,.58+.10*moss,wet);
 float snow=smoothstep(.35,.84,_GardenClimate.w)*smoothstep(.38,.9,n.y+.28*patch);pigment=lerp(pigment,float3(.79,.815,.85),snow*(.77+.18*grain));
 Light light=GetMainLight(TransformWorldToShadowCoord(i.w));light.color*=SampleMainLightCookie(i.w);
 float lambert=saturate(dot(n,light.direction));float3 irradiance=max(0,SampleSH(n))*.86+light.color*light.shadowAttenuation*lambert;
 float highlight=pow(saturate(dot(n,SafeNormalize(v+light.direction))),lerp(7,42,wet))*(.018+.13*wet)*(1-.66*moss);
 float through=fresh*.12*saturate(dot(-n,light.direction));
 return half4(pigment*(irradiance+light.color*through)+highlight*light.color*light.shadowAttenuation*(1-snow),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
}
}