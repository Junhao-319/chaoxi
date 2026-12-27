Shader "Home/NocturnalWinglight" {Properties{_Streak("Shooting star",Float)=0}SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+32" "RenderType"="Transparent"}Pass{ZWrite Off Cull Off Blend SrcAlpha One
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial)
float _Streak;
CBUFFER_END
struct a{float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};struct b{float4 pos:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};b vert(a i){b o;o.pos=TransformObjectToHClip(i.p.xyz);o.c=i.c;o.uv=i.uv;return o;}half4 frag(b i):SV_Target{float2 d=i.uv*2-1;float r=length(d);float soft=exp(-5.2*r*r);float core=exp(-29*r*r);float tapered=saturate(1-abs(d.y))*smoothstep(0,.55,i.uv.x)*(.30+.70*smoothstep(0,1,i.uv.x));float a=lerp(soft*.32+core*.85,tapered,_Streak);return half4(i.c.rgb*(.9+1.25*core),a*i.c.a);}ENDHLSL
}}}