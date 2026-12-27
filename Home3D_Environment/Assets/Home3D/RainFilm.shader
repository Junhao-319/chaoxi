Shader "Home/RainFilm" {
SubShader { Tags {"Queue"="Transparent-130" "RenderPipeline"="UniversalPipeline"}
Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -1,-1
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fragment _ _LIGHT_COOKIES
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _GardenClimate,_SurfaceReservoirs;
float _Rain;
float4 _GardenSky;
float ripple(float2 q,float rate){
 float2 cell=floor(q);float seed=frac(sin(dot(cell,float2(63.721,99.181)))*1308.48);
 float tick=_Time.y*rate*(.8+.4*seed)+seed;float r=frac(tick);seed=frac(17.87*seed+.618*floor(tick));
 float2 offset=.183*float2(sin(19*seed),cos(55*seed));
 float delta=length(frac(q)-.5-offset)-.317*r;
 return (1-r)*sin(134*delta)*exp(-abs(delta)*36)*(1-smoothstep(.18,.31,delta+.317*r));
}
struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;};
V vert(float3 p:POSITION){
 V o;o.w=TransformObjectToWorld(p);
 o.w.y+=.009;
 o.p=TransformWorldToHClip(o.w);return o;
}
half4 frag(V i):SV_Target{
 float shelter=.5+.25*sin(i.w.x*.93+i.w.z*.37)+.25*cos(i.w.z*1.27-i.w.x*.49);
 float wet=lerp(_SurfaceReservoirs.x,_SurfaceReservoirs.y,.45*shelter);
 clip(wet-.01);
 float2 q=i.w.xz;
 float noise=.46+.19*sin(q.x*3+sin(q.y*5))+.19*cos(q.y*4-q.x)+.09*sin(q.y*17+q.x*31);
 float3 N=normalize(cross(ddy(i.w),ddx(i.w)));if(N.y<0)N=-N;
 float pool=smoothstep(.566,.873,noise)*wet*smoothstep(.18,.69,wet)*saturate(N.y*12-11);
 float ring=_Rain*(ripple(q*2.16,1.51)+ripple(q*3.113+.65,1.91));
 float3 eye=GetWorldSpaceNormalizeViewDir(i.w);
 float f=pow(1-saturate(dot(N,eye)),3);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.w));l.color*=SampleMainLightCookie(i.w);
 float3 sky=max(SampleSH(N),0);
 float3 lit=sky+.57*l.color*l.shadowAttenuation;
 wet*=1-.36*l.shadowAttenuation*_GardenSky.x*(1-_Rain)*(1-wet);
 // Separate dark saturated porous wood/soil from smooth water in the low
 // patches. Daylight and actual shadowed sun make a view-dependent highlight
 // without falsely claiming screen-space reflections for every puddle.
 float3 damp=lerp(float3(.028,.026,.023),float3(.037,.044,.046),shelter*.68);
 float3 water=lerp(damp,lit*(.29+.37*ring)+float3(.070,.082,.096)*_GardenSky.x,pool*(.32+.68*f));
 float3 bend=normalize(N+float3(ring*.048,0,-ring*.029));
 float halfDot=saturate(dot(bend,normalize(l.direction+eye)));
 float sheen=pow(halfDot,lerp(21,82,pool))*(.10+.23*pool)*wet*l.shadowAttenuation*(1-.36*_Rain);
 water+=sheen*l.color+sky*pool*f*.10;
 return half4(max(water,0),saturate(wet*.20+pool*.54));
}
ENDHLSL
} } }
