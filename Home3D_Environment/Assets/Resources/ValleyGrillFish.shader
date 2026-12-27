Shader "Home/StillCatch"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }
        Pass
        {
            Name "Still fish forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
struct A{float3 pos:POSITION;half3 normal:NORMAL;half4 color:COLOR;};struct V{float4 pos:SV_POSITION;float3 xyz:TEXCOORD0;half3 n:TEXCOORD1;half4 c:COLOR;};V vert(A a){V o;o.xyz=TransformObjectToWorld(a.pos);o.pos=TransformWorldToHClip(o.xyz);o.n=TransformObjectToWorldNormal(a.normal);o.c=a.color;return o;}
half4 frag(V i):SV_Target{half3 n=normalize(i.n);Light l=GetMainLight(TransformWorldToShadowCoord(i.xyz));half ndl=saturate(dot(n,l.direction));half3 v=GetWorldSpaceNormalizeViewDir(i.xyz);half sheen=.055*pow(saturate(dot(n,normalize(v+l.direction))),17);half3 lighting=max(.12,SampleSH(n))+.82*l.color*ndl*l.shadowAttenuation;return half4(i.c.rgb*lighting+sheen*l.color*l.shadowAttenuation,1);}
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}