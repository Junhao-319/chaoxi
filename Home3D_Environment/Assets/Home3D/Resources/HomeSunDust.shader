Shader "Home/SunDust" {
 SubShader {
 Tags {"Queue"="Transparent+4" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass {
 Blend One One ZWrite Off Cull Off ZTest LEqual
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float4 _GardenSky;
 float3 _GardenSun;
 struct V { float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;float gain:TEXCOORD2; };
 V vert(float3 p:POSITION,float4 data:TEXCOORD0){
    V o;
    float t=_Time.y*.38+data.z;
    p+=float3(.42*sin(t),.246*sin(t*.73+data.z),.23*cos(1.4*t));
    float3 d=p-_WorldSpaceCameraPos;
    float dist=length(d);
    float sun=saturate(dot(d/max(dist,.01),_GardenSun));
    o.gain=smoothstep(.48,1.65,dist)*(1-smoothstep(7,15,dist))*_GardenSky.x*pow(saturate(1-_GardenSky.z),3);
    o.gain*=(.18+1.83*pow(sun,4)+.55*_GardenSky.y)*(.48+.42*sin(t*2.7));
    float3 view=TransformWorldToView(p);
    view.xy+=data.xy*data.w;
    o.p=mul(UNITY_MATRIX_P,float4(view,1));o.uv=data.xy;o.world=p;
    return o;
 }
 half4 frag(V i):SV_Target{
    float r=dot(i.uv,i.uv);
    float lit=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
    float energy=(3.6*exp2(-56*r)+.18*exp2(-7*r))*i.gain*lit*lit;
    return half4(float3(1,.684,.327)*energy,0);
 }
 ENDHLSL
 }
 }
}
