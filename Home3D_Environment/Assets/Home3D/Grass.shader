Shader "Home/Grass" {
SubShader { Tags {"RenderPipeline"="UniversalPipeline"}
Pass { Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
 #pragma multi_compile_fragment _ _LIGHT_COOKIES
#pragma multi_compile_instancing
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
struct A {float3 p:POSITION; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V {float4 p:SV_POSITION; half3 c:COLOR; float3 w:TEXCOORD0;};
V vert(A a){
 UNITY_SETUP_INSTANCE_ID(a);
 V o;o.w=TransformObjectToWorld(a.p);o.p=TransformWorldToHClip(o.w);o.c=a.c.rgb;return o;
}
half4 frag(V i):SV_Target{
 Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
 l.color*=SampleMainLightCookie(i.w);
 return half4(lerp(i.c*i.c,half3(.102,.157,.052),.32)*(max(SampleSH(half3(0,1,0)),.04)*.84+l.color*.34*l.shadowAttenuation),1);
}
ENDHLSL
} } }
