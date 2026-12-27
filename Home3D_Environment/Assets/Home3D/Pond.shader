Shader "Home/Pond" {
Properties { _Reflection("Reflection",2D)="white"{} }
SubShader { Tags {"Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline"}
Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
HLSLPROGRAM
#pragma target 4.5
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fragment _ _LIGHT_COOKIES
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _GardenClimate,_GardenSky;
float4 _CloudWindow;
float _Rain,_DropClock;float4 _Feed,_KoiRing;
float4 _PondPortWake,_PondStarboardWake; float2 BladeWake(float2 p,float t,float4 source){float age=t-source.z;if(source.w<=0||age<0||age>1.65)return 0;float2 d=p-source.xy;float r=length(d),front=r-age*.78;float ring=sin(front*48)*exp2(-abs(front)*18)*saturate(1-age/1.65);return d/max(r,.008)*ring*source.w*.069;}
TEXTURE2D(_DropContacts);SAMPLER(sampler_DropContacts);
float2 hitWave(float2 p,float2 cell,inout float sparkle){
 float4 s=SAMPLE_TEXTURE2D_LOD(_DropContacts,sampler_DropContacts,frac((cell+.5)/32.),0);
 float a=_DropClock-s.z;
 if(s.w<=0||a<0||a>.6)return 0;
 float2 off=p-s.xy;float d=length(off);
 float r=a*(.61-.14*a),u=d-r;
 float decay=saturate(1-a/.6)*s.w;
 float train=sin(u*136)*exp2(-abs(u)*64)+.26*sin((u+.049)*144)*exp2(-abs(u+.049)*67);
 sparkle+=decay*(.78*exp2(-dot(off,off)*8700)*saturate(1-a*19)+.13*exp2(-abs(u)*121));
 return off/max(d,.008)*train*decay;
}
sampler2D _Reflection;
float4x4 _PondCapture;
struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float4 screen:TEXCOORD1;};
V vert(float3 p:POSITION){
 V o;o.w=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.w);o.screen=ComputeScreenPos(o.p);return o;
}
float2 pulse(float2 q,float t,float seed,inout float sparkle){
 float2 cell=floor(q),xy=frac(q);
 float phase=frac(sin(dot(cell,float2(92.37,34.33))+seed)*3389.17);
 float tick=t*(.81+.36*phase)+phase;
 float age=frac(tick);
 float drop=frac(phase*19.72+floor(tick)*.618);
 float2 at=xy-.5-.245*float2(sin(48*drop),cos(31*drop));
 float dist=length(at);
 float diff=dist-.248*pow(age,.77);
 float fade=1-smoothstep(.18,.25,dist);
 sparkle+=exp2(-dist*dist*1150)*saturate(1-age*8)+.27*exp2(-abs(diff)*120)*(1-age);
 float train=sin(diff*161)*exp(-abs(diff)*42)+.31*sin((diff+.06)*145)*exp(-abs(diff+.06)*37);
 return at*rsqrt(dot(at,at)+.0002)*train*fade*(1-age)*smoothstep(.002,.036,dist);
}
float WaterDepth(float2 uv,float plane){
 float raw=SampleSceneDepth(uv);
 float z=unity_OrthoParams.w>.5?LinearDepthToEyeDepth(raw):LinearEyeDepth(raw,_ZBufferParams);
 return z-plane;
}
half4 frag(V i):SV_Target{
 float2 p=i.w.xz;
 float t=_Time.y;
 float2 q=float2(dot(p,float2(.873,.487)),dot(p,float2(-.487,.873)));
 float swell=sin(.934*q.y+.41*t+sin(.52*q.x))*.76;
 float2 slope=float2(.012*cos(q.x*5.24-t*2.18+swell)+.007*sin(q.y*11.8+1.28*t+.77*q.x),
                      .018*sin(q.x*8.43+q.y*2.03-t*2.85+swell)+.006*cos(q.y*20.13+q.x*3.5+t*3.4));
 slope+=.004*float2(cos(q.x*28.9-t*4+q.y*9),sin(51*q.x+17*q.y-t*5+swell));
 slope*=.62+1.14*_GardenClimate.y;
 float sparkle=0;
 [branch] if(_Rain>.002){
    float remote=smoothstep(7.6,9.3,length(_WorldSpaceCameraPos.xz-p));
    [branch] if(remote<1){
       float2 g=p/.72,c=floor(g),n=step(.5,frac(g))*2-1;
       float localSpark=0;
       float2 rings=hitWave(p,c,localSpark)+hitWave(p,c+float2(n.x,0),localSpark);
       rings+=hitWave(p,c+float2(0,n.y),localSpark)+hitWave(p,c+n,localSpark);
       slope+=.119*(1-remote)*rings;sparkle+=localSpark*(1-remote);
    }
    [branch] if(remote>0){
       float farSpark=0;
       float2 rings=pulse(p*1.74,t*1.51,2.4,farSpark);
       rings+=pulse(q*2.63+3.82,t*1.86,6.2,farSpark);
       slope+=_Rain*.108*remote*rings;sparkle+=remote*farSpark;
    }
 }
 float detail=1-smoothstep(3.5,13,distance(_WorldSpaceCameraPos,i.w));
 float2 drift=float2(sin(q.y*5.3+t*.7),cos(q.x*4.1-t*.6));
 float windPatch=.55+.26*sin(q.x*1.19+t*.61)+.19*cos(q.y*1.47-.48*t);
 slope+=detail*(.001+.004*windPatch)*_GardenClimate.y*float2(sin(q.x*68+q.y*23-7*t+drift.x),cos(q.y*79+q.x*48+8*t+drift.y));
 float age=t-_Feed.z;
 float r=distance(p,_Feed.xy);
 float ring=_Feed.w*saturate(1-age*.4)*saturate(1-abs(r-age*.8)*3)*sin(32*(r-age*.8));
 slope+=.11*ring*(p-_Feed.xy)/max(r,.001);
 float dt=t-_KoiRing.z;
 float wave=distance(p,_KoiRing.xy)-dt*.32;
 slope+=.037*_KoiRing.w*saturate(1-dt*.55)*saturate(1-abs(wave)*7)*sin(wave*63)*(p-_KoiRing.xy)/max(.001,distance(p,_KoiRing.xy));
 slope+=BladeWake(p,t,_PondPortWake)+BladeWake(p,t,_PondStarboardWake);
float2 uv=i.screen.xy/i.screen.w;
 float plane=-TransformWorldToView(i.w).z;
 float depth=max(0,WaterDepth(uv,plane));
 float3 viewDir=GetWorldSpaceNormalizeViewDir(i.w);
 float3 N=normalize(float3(slope.x,1,slope.y));
 float2 offset=mul((float3x3)UNITY_MATRIX_V,float3(slope.x,0,slope.y)).xy;
 float2 shifted=uv+offset*lerp(.118,.185,max(_Rain,_GardenClimate.y*.45))*saturate(depth*2);
 float behind=WaterDepth(shifted,plane);
 shifted=behind<.002?uv:shifted;
 depth=behind<.002?depth:behind;
 float3 bed=SampleSceneColor(shifted);
 float4 capture=mul(_PondCapture,float4(i.w,1));
 float2 reflected=capture.xy/max(.001,capture.w)*.5+.5;
 #if UNITY_UV_STARTS_AT_TOP
 reflected.y=1-reflected.y;
 #endif
 float2 edge=min(reflected,1-reflected);
 float valid=smoothstep(0,.085,min(edge.x,edge.y));
 float2 waveDistortion=lerp(float2(.105,.146),float2(.205,.30),saturate(max(_Rain*.88,_GardenClimate.y*.52)));
 float2 reflUV=clamp(reflected+offset*waveDistortion*valid,.003,.997);
 float3 image=tex2D(_Reflection,reflUV).rgb;
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
 float3 beam=sun.color*sun.shadowAttenuation*SampleMainLightCookie(i.w);
 float3 pattern=sin(float3(q.x*15+sin(9*q.y+t),q.y*18+cos(11*q.x-.77*t),dot(q,float2(13,21))+swell)+float3(.83,-.54,1.11)*t);
 float causticBand=pow(saturate(1-abs(pattern.x+pattern.y+pattern.z)*.57),6);
 bed*=1+beam*.166*causticBand*exp(-depth*.56)*(1-_Rain);
 float path=depth/max(.32,dot(viewDir,-UNITY_MATRIX_V[2].xyz));
 float storm=_CloudWindow.w;
 float3 filterLight=exp(-lerp(float3(1.54,.61,.713),float3(.98,.73,.78),storm)*path);
 float3 body=lerp(float3(.013,.041,.038),float3(.026,.078,.066),_GardenSky.x)*(.48+.52*sun.shadowAttenuation);
 body=lerp(body,lerp(float3(.014,.022,.024),float3(.039,.061,.060),_GardenSky.x)*(.59+.41*sun.shadowAttenuation),storm*.91);
 float contact=1-smoothstep(.01,.21,path);
 float3 water=lerp(body*float3(.78,1.07,1.12),bed,filterLight);
 water*=1-.18*contact;
 water+=float3(.004,.012,.011)*sun.shadowAttenuation*_GardenSky.x*(1-exp(-path*.68));
 float fresnel=.025+.965*pow(1-saturate(dot(viewDir,N)),5);
 float spec=saturate(dot(reflect(-sun.direction,N),viewDir));
 float sunspot=.093*pow(spec,72)+1.38*pow(spec,1120)+detail*1.78*pow(spec,3200);
 float3 sky=max(0,SampleSH(reflect(-viewDir,N)));
 image=lerp(sky,image,valid);
 float shallow=1-smoothstep(.035,.46,path);
 water*=1-.26*shallow;
 float3 result=lerp(water,image,saturate(fresnel+.037+.052*_Rain+.038*storm))+beam*sunspot*(.68-.46*storm);
 // A wide, soft reflection from the cloud opening follows the actual perturbed normal.
 float skylobe=pow(saturate(dot(reflect(-viewDir,N),_CloudWindow.xyz)),7);
 result+=storm*skylobe*(.012+.048*fresnel)*float3(1,.955,.871);
 result+=sparkle*_Rain*(.23+.77*detail)*(.027+.285*_GardenSky.x)*float3(.78,.924,1);
 return half4(result,lerp(.47,.965,smoothstep(.001,.171,depth)));
}
ENDHLSL
} } }
