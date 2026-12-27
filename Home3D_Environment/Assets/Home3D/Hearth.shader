Shader "Home/Hearth" {
Properties { _Write("Depth",Float)=1  [HDR] _Glow("Light",Color)=(5,2,.4,1) _Pane("Glass",Float)=0 }
SubShader { Tags {"Queue"="Transparent" "RenderPipeline"="UniversalPipeline"}
Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite [_Write]
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
float4 _Glow,_GardenClimate,_GardenAir;
float _Rain;
float3 bead(float2 p,float t){
 float2 cell=floor(p); float seed=frac(sin(dot(cell,float2(56.2,188.3)))*4179);
 float2 local=frac(p)-.5; local.x+=(seed-.5)*.54;
 local.y+=.23*sin(seed*13+t*(.41+seed));
 float d=length(local*float2(1.34,.88));
 return float3(local,1-smoothstep(.04,.11+.11*seed,d));
}
float _Pane;
struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
V vert(float3 p:POSITION,float3 n:NORMAL){
 V o;o.pos=TransformObjectToHClip(p);o.w=TransformObjectToWorld(p);o.n=TransformObjectToWorldNormal(n);return o;
}
half4 frag(V i):SV_Target{
 float x=i.w.x+i.w.z;
 float y=i.w.y-2;
 float f=pow(1-saturate(abs(dot(GetWorldSpaceNormalizeViewDir(i.w),normalize(i.n)))),4);
 float curtain=.78+.105*cos(17*x)+.07*sin(x*9+y)+.08*cos(x*3);
 float shade=saturate(.94-.34*(y-(y>3.9?4.7:1.7)));
 float glow=curtain*shade;
 if(_Pane>.5){
    float2 uv=i.pos.xy/_ScaledScreenParams.xy;
    float2 q=float2(x,y);
    float3 b=bead(q*float2(14,6)+float2(0,_Time.y*.67),_Time.y);
    float3 small=bead(q*float2(29,16),0);
    float amount=(_Rain*.7+.3*_GardenClimate.z)*saturate(b.z+small.z);
    float stream=sin(q.x*65+sin(q.y*8+_Time.y)*.63+sin(q.x*7)*2);
    float trail=smoothstep(.952,1,stream)*_GardenClimate.z*smoothstep(.21,.83,.5+.5*sin(q.y*2+_Time.y+q.x*18));
    float3 scene=SampleSceneColor(uv+amount*(b.xy*b.z+small.xy*small.z)*.054+float2(trail*.0013,0));
    float3 reflected=SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0,samplerunity_SpecCube0,reflect(normalize(i.w-_WorldSpaceCameraPos),normalize(i.n)),2).rgb;
    float mist=saturate((6-_GardenAir.x)*.067)*_GardenAir.y*saturate(1.46-y*.68);
    scene=lerp(scene,float3(.68,.76,.78),mist);
    return half4(lerp(scene,reflected,.041+.74*f)+_Glow.rgb*glow*.082+amount*.061+trail*.032,.44+.42*f+.13*amount);
 }
 return half4(lerp(_Glow.rgb*(1-.4*f),_Glow.rgb*glow*float3(1,.5+.53*shade,.32+.58*shade)+f*float3(.24,.32,.5),_Pane),lerp(1,.27+.13*f,_Pane));
}
ENDHLSL
} } }
