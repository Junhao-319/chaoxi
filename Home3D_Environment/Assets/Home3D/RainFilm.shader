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
float4 _GardenSky,_CloudWindow,_BorderLamps[6],_BorderLampColors40[6];
float hashRain40(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float wetField40(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hashRain40(i),hashRain40(i+float2(1,0)),f.x),lerp(hashRain40(i+float2(0,1)),hashRain40(i+1),f.x),f.y);}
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
 // World-metre coherent wet depressions at three scales, without the
 // repeating sine-grid of the old puddle lobe.
 float2 warp=q+float2(wetField40(q*.49),wetField40(q.yx*.51))*1.21;
 float noise=.59*wetField40(warp*.91)+.29*wetField40(warp*2.43)+.12*wetField40(q*7.7);
 float3 N=normalize(cross(ddy(i.w),ddx(i.w)));if(N.y<0)N=-N;
 float pool=smoothstep(.54,.82,noise)*wet*smoothstep(.18,.69,wet)*saturate(N.y*12-11);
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
 float grain=wetField40(q*10.2)-.5;
 float3 bend=normalize(N+float3(ring*.051+grain*.041,0,-ring*.032+grain*.019));
 float halfDot=saturate(dot(bend,normalize(l.direction+eye)));
 float sheen=pow(halfDot,lerp(21,82,pool))*(.10+.23*pool)*wet*l.shadowAttenuation*(1-.36*_Rain);
 water+=sheen*l.color+sky*pool*f*.10;
 // Direction-correct broad sky lobe and actually active local lanterns.
 // No invented reflected scenery: the user's pond continues to render a
 // real mirror; this is finite, view-dependent wet wood/ground specularity.
 float cloudGloss=pow(saturate(dot(reflect(-eye,bend),SafeNormalize(_CloudWindow.xyz))),8);
 water+=cloudGloss*pool*f*(_CloudWindow.w*.11+.026)*float3(.84,.92,1);
 float3 local=0;
 [branch] if(_BorderLamps[0].w>.001){
   [unroll]for(int k=0;k<6;k++){
     float3 toLamp=_BorderLamps[k].xyz-i.w;
     float d2=max(.14,dot(toLamp,toLamp));
     float3 L=toLamp*rsqrt(d2);
     float ndl=saturate(dot(bend,L));
     float gate=saturate(1-d2/49)*saturate(N.y*2);
     float ndh=saturate(dot(bend,normalize(L+eye)));
     float glint=pow(ndh,lerp(21,100,pool*(.75+.25*wet)));
     float irradiance=_BorderLamps[k].w*gate*gate*ndl/(.65+d2);
     float3 color=_BorderLampColors40[k].w>.1?_BorderLampColors40[k].rgb:float3(1,.52,.21);
     local+=color*irradiance*(.18+glint*(2.15+3.10*pool)*(.37+.63*f));
   }
 }
 water+=local*wet;
 return half4(max(water,0),saturate(wet*.20+pool*.54));
}
ENDHLSL
} } }
