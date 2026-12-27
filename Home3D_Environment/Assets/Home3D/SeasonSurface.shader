Shader "Home/SeasonSurface" {
Properties {
 _Powder("Snow",2D)="white"{}
 _Crystal("Normal",2D)="bump"{}
 _Crust("Height",2D)="gray"{}
 _Rough("Roughness",2D)="white"{}
}
SubShader { Tags {"Queue"="AlphaTest+10" "RenderPipeline"="UniversalPipeline"}
Pass { ZWrite On Offset -1,-1
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
 #pragma multi_compile_fragment _ _LIGHT_COOKIES
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_Powder);SAMPLER(sampler_Powder);
TEXTURE2D(_Crystal);SAMPLER(sampler_Crystal);
TEXTURE2D(_Crust);SAMPLER(sampler_Crust);
TEXTURE2D(_Rough);SAMPLER(sampler_Rough);
TEXTURE2D(_DriftMap);SAMPLER(sampler_DriftMap);
float4 _GardenClimate,_GardenSky,_Tracks[64],_BorderLamps[6];int _SnowTrackCount;
struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float d:TEXCOORD1;half lamp:TEXCOORD2;};
float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
V vert(float3 p:POSITION){
 V o;o.w=TransformObjectToWorld(p);
 o.d=SAMPLE_TEXTURE2D_LOD(_DriftMap,sampler_DriftMap,o.w.xz/160+.5,0).r;
 float ledge=o.w.y>5?.53:1;
 float wind=SAMPLE_TEXTURE2D_LOD(_Crust,sampler_Crust,o.w.xz*.135,2).r;
 o.w.y+=.008+o.d*ledge*(.076+.086*wind+.072*noise(o.w.xz*1.4)+.041*noise(o.w.xz*.62));
 o.lamp=0;
 // Real lamps already selected by the interaction manager. Interpolate the
 // small pools of light from the displaced snow vertices, not screen space.
 [branch] if(_BorderLamps[0].w>.001){
    [unroll]for(int k=0;k<6;k++){
       float3 v=_BorderLamps[k].xyz-o.w;float d2=dot(v,v);
       o.lamp+=_BorderLamps[k].w*saturate(1-d2*.053)*saturate(v.y*rsqrt(d2+.05))/(d2+.7);
    }
 }
 o.p=TransformWorldToHClip(o.w);return o;
}
half4 frag(V i):SV_Target{
 float2 q=i.w.xz;
 float footprint=max(length(ddx(q)),length(ddy(q)));
 float nearby=1-smoothstep(.004,.025,footprint);
 float grains=lerp(.5,hash(floor(q*225)),nearby);
 float2 uv=q*.42+float2(noise(q*.4),noise(q.yx*.34))*.083;float crust=SAMPLE_TEXTURE2D(_Crust,sampler_Crust,uv).r;
 float patch=.105*crust+.095*noise(q*1.5)+.064*noise(q*7.4)+.024*noise(q*39)+.009*grains;
 float powder=smoothstep(.01,.23,i.d);
 patch*=.32+.68*powder;
 clip(i.d-patch);
 float press=0;
 [branch] if(_SnowTrackCount>0&&dot(i.w-_WorldSpaceCameraPos,i.w-_WorldSpaceCameraPos)<196){
 [loop]for(int k=0;k<_SnowTrackCount;k++){
   float2 d=q-_Tracks[k].xy;
   if(dot(d,d)>.037)continue;
   float a=_Tracks[k].z;float2 axis=float2(sin(a),cos(a));
   float2 shoe=float2(dot(axis,d)*6.7,dot(float2(axis.y,-axis.x),d)*15);
   press=max(press,(1-smoothstep(.53,1,dot(shoe,shoe)))*_Tracks[k].w);
 }}
 float3 N=normalize(cross(ddy(i.w),ddx(i.w)));if(N.y<0)N=-N;
 N=normalize(N+float3(.045*(noise(q*17)-.5),0,.045*(noise(q.yx*18)-.5)));
 float3 relief=UnpackNormal(SAMPLE_TEXTURE2D(_Crystal,sampler_Crystal,uv));
 float3 fine=UnpackNormal(SAMPLE_TEXTURE2D(_Crystal,sampler_Crystal,uv*3.51));
 float3 tint=SAMPLE_TEXTURE2D(_Powder,sampler_Powder,uv).rgb;
 float gloss=1-SAMPLE_TEXTURE2D(_Rough,sampler_Rough,uv).r;
 N=normalize(N+float3(relief.x,0,relief.y)*1.4+float3(fine.x,0,fine.y)*.29);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
 l.color*=SampleMainLightCookie(i.w);
 float3 sh=max(SampleSH(N),0);
 float3 ambient=lerp(dot(sh,float3(.2126,.7152,.0722)).xxx,sh,.71)*float3(.862,.945,1.093);
 ambient+=lerp(.009,.072,_GardenSky.x)*saturate(N.y);
 float rim=saturate((i.d-patch)*12);
 ambient*=.63+.37*rim;
 ambient*=lerp(float3(.57,.69,.908),float3(1,1,1),l.shadowAttenuation);
 ambient*=1-.13*saturate(1-i.d);
 float driftLight=.65*noise(q*float2(1.75,5.3))+.35*noise(q*float2(3.8,9.5)+.2);
 float slopeLight=saturate(dot(N,l.direction));
 ambient*=lerp(float3(.82,.923,1.065),float3(1.084,1.036,1.01),saturate(.27+.53*driftLight+.24*slopeLight));
 // Separate wind-packed crust, airy deposits and melt rims with the existing
 // texture samples. Keep the solar face pale and the lee face blue-grey.
 float compact=saturate(.73*press+.47*crust*(1-.71*powder)+.23*(1-rim));
 float powderFace=smoothstep(.12,.89,dot(N,l.direction)*.61+.39)*l.shadowAttenuation;
 float3 snowHue=lerp(float3(.832,.907,1.029),float3(1.085,1.052,.981),powderFace);
 ambient*=snowHue*(1-.109*compact);
 float3 direct=l.color*l.shadowAttenuation*saturate(dot(N,l.direction)*.91+.09)*(.59+.10*rim);
 float specDot=saturate(dot(N,normalize(l.direction+GetWorldSpaceNormalizeViewDir(i.w))));
 float shine=pow(specDot,lerp(22,60,compact))*(.073*gloss+.092*compact+.18*step(.983,grains)*nearby*(1-_GardenSky.z));
 return half4((ambient+direct+i.lamp*float3(.97,.49,.192)*(.44+.31*rim)+shine*l.color*l.shadowAttenuation)*(.68+.39*dot(tint,float3(.28,.6,.12)))*(.746+.163*crust+.027*grains+.059*driftLight-.37*press),1);
}
ENDHLSL
}
}
}
