Shader "Home/FurnitureContact" {
 Properties { _Area("Soft shadows",2D)="black"{}  _Visibility("Visibility",2D)="black"{} }
 SubShader { Tags {"Queue"="Transparent-43" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass {
 Blend DstColor Zero ZWrite Off
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 float4 _InteriorFlux;TEXTURE2D(_Area);SAMPLER(sampler_Area);
 TEXTURE2D(_Visibility);SAMPLER(sampler_Visibility);
 float4 vert(float3 p:POSITION):SV_POSITION{return TransformObjectToHClip(p);}
 half4 frag(float4 p:SV_POSITION):SV_Target{
    float2 uv=p.xy/_ScaledScreenParams.xy;
    float3 worldPos=ComputeWorldSpacePosition(uv,SampleSceneDepth(uv),UNITY_MATRIX_I_VP);
    float2 st=(worldPos.xz-float2(-23,5))/float2(35.84,25.6);
    float shade=SAMPLE_TEXTURE2D(_Visibility,sampler_Visibility,st).r;
    shade*=smoothstep(2.55,2.58,worldPos.y)*(1-smoothstep(2.64,2.66,worldPos.y));
    float4 lightMask=SAMPLE_TEXTURE2D_LOD(_Area,sampler_Area,st,1.24);
    float4 spread=SAMPLE_TEXTURE2D_LOD(_Area,sampler_Area,st,2.93);
    lightMask=lerp(lightMask,spread,.32);
    float day=_InteriorFlux.x;
    float night=_InteriorFlux.y*(1-.67*day);
    float shadow=day*lightMask.r*.512+night*lightMask.g*.485;
    float3 pool=day*(lightMask.b-.279)*float3(.86,.94,.984)+night*(lightMask.a-.286)*float3(.72,.59,.48);
    float3 factor=(1-shade*half3(.89,.921,.941))*(1-shadow*float3(.994,.969,.909))*(1+pool);
    float floorOnly=smoothstep(2.55,2.58,worldPos.y)*(1-smoothstep(2.64,2.66,worldPos.y));
    return half4(lerp(float3(1,1,1),max(.14,factor),floorOnly),1);
 }
 ENDHLSL
 }
 }
}

