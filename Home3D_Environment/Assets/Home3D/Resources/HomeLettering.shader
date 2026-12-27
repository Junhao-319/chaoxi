Shader "Home/Lettering" {
 Properties { [MainTexture] _MainTex("Glyph atlas",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off ZWrite Off ZTest LEqual
 Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
 struct V{float4 clip:SV_POSITION;float2 atlas:TEXCOORD0;half4 ink:COLOR;float facing:TEXCOORD1;half fog:TEXCOORD2;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR){
    V o;
    float3 pos=TransformObjectToWorld(p);
    o.clip=TransformWorldToHClip(pos);
    o.atlas=uv;
    float3 front=TransformObjectToWorldNormal(float3(0,0,-1));
    o.facing=dot(_WorldSpaceCameraPos-pos,front);
    o.ink=c;o.fog=ComputeFogFactor(o.clip.z);
    return o;
 }
 half4 frag(V i):SV_Target{
    clip(i.facing);
    half alpha=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.atlas).a;
    half3 paper=half3(.92,.808,.62)*(.27+min(1.0,SampleSH(half3(0,1,0))*2.1));
    return half4(MixFog(paper*i.ink.rgb,i.fog),alpha*i.ink.a);
 }
 ENDHLSL
 }
 }
}
