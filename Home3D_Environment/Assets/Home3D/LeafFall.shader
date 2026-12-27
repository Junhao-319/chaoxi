Shader "Home/LeafFall" {
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+4"}
 Pass { Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float _Phenology;
 float4 _GardenClimate,_OrchardAir;
 struct V {float4 clip:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;half3 color:COLOR;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0,float4 tag:TEXCOORD1,half4 dye:COLOR){
    V o;o.world=TransformObjectToWorld(p);o.uv=uv;o.color=dye.rgb*dye.rgb;
    float season=tag.x<.5?saturate(1-abs(_Phenology-2)):saturate(1-min(_Phenology,4-_Phenology));
    if(season<tag.y*.93+.03||_GardenClimate.w>.116){o.clip=float4(2,2,2,1);return o;}
    if(tag.z>0){
       float t=frac(_Time.y*(.096+.048*tag.y)+tag.y*17);
       float wave=t*19+tag.w;
       o.world.y+=tag.z*(1-t)+.021*uv.x*sin(wave*2.74);
       o.world.xz+=_OrchardAir.xy*t*_GardenClimate.y*1.9+float2(sin(wave),cos(wave*1.45))*.243;
       o.world.y-=smoothstep(.89,1,t)*.36;
    }
    o.clip=TransformWorldToHClip(o.world);return o;
 }
 half4 frag(V i):SV_Target{
    clip(distance(i.world,_WorldSpaceCameraPos)-.56);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float vein=1-smoothstep(.012,.089,abs(i.uv.x));
    return half4(i.color*(1+.341*vein)*(1-.29*_GardenClimate.z)*(SampleSH(float3(0,1,0))+.53*sun.color*sun.shadowAttenuation),1);
 }
 ENDHLSL
 }
 }
}

