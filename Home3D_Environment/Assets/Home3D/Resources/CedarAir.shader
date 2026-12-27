Shader "Home/CedarAir" {
 SubShader { Tags {"Queue"="Transparent-39" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass {
 Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _LIGHT_COOKIES
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float4 _GardenSky,_AirLight,_OrchardAir; TEXTURE2D(_GlenHeight); SAMPLER(sampler_GlenHeight); float _GlenBase;
 float3 _GardenSun; TEXTURE3D(_VaporField); SAMPLER(sampler_VaporField);
 float4 vert(float3 p:POSITION):SV_POSITION{return float4(p.xy*2,0,1);}
 half4 frag(float4 p:SV_POSITION):SV_Target{
   float2 uv=p.xy/_ScaledScreenParams.xy;
   float depth=SampleSceneDepth(uv);
   float3 eye=_WorldSpaceCameraPos;
   float3 ray=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP)-eye;
   float len=length(ray);
   ray/=max(.001,len);
   float reach=min(len,_AirLight.z);
   float jitter=frac(52.982*frac(dot(p.xy,float2(.06711056,.00583715))));
   // Integrate direct radiance and transmittance up to the first visible surface.
   float facing=saturate(dot(ray,_GardenSun));
   float forward=pow(facing,8);
   float phase=.42+.53*facing*facing+1.76*forward+1.65*pow(facing,54);
   float gold=_GardenSky.y,cloud=_GardenSky.z;
   float visibilitySum=0, opticalDepth=0;
   // Coarse along-ray interpolation of the actual directional cloud-cookie
   // transmittance. The physical scene shadow is still sampled at each step.
   const float3 luminance=float3(.2126,.7152,.0722);
   float c0=dot(SampleMainLightCookie(eye),luminance);
   float c1=dot(SampleMainLightCookie(eye+ray*reach*.3333),luminance);
   float c2=dot(SampleMainLightCookie(eye+ray*reach*.6667),luminance);
   float c3=dot(SampleMainLightCookie(eye+ray*reach),luminance);
   float cloudContrast=max(max(c0,c1),max(c2,c3))-min(min(c0,c1),min(c2,c3));
   float veil=0,litVeil=0;
   float dawn=1-smoothstep(7.15,9.25,_GardenSky.w);
   float moisture=max(gold*(.38+.62*dawn)*(1-.64*cloud),.30*_OrchardAir.z+.22*_OrchardAir.w);
   float2 drift=float2(.00163,.00074)*_Time.y;
   int n=(int)_AirLight.w;
   float stepSize=reach/n;
   float extinctionPerM=.0054+.0108*cloud+.0069*gold;
   [loop]for(int k=0;k<n;k++){
     float t=(k+.5+.66*(jitter-.5))*stepSize;
     float3 pos=eye+ray*t;
     float4 sc=TransformWorldToShadowCoord(pos);
     float visibility=MainLightRealtimeShadow(sc);
     float3 room=min(pos-float3(-22,2.5,6.2),float3(12,6.9,28.5)-pos);
     float interior=saturate(min(room.x,min(room.y,room.z))*2);
     float height=exp2(-.255*max(0,pos.y-2.2));
     float atWindow=1-smoothstep(.3,5.2,min(room.x,room.z));
     float rho=height*(1+interior*(1.05+3.2*atWindow))*(1-.42*t/_AirLight.z);
     float fraction=saturate(t/max(.001,reach))*3;
     float c=fraction<1?lerp(c0,c1,fraction):fraction<2?lerp(c1,c2,fraction-1):lerp(c2,c3,fraction-2);
     float lit=saturate((visibility-.105)*1.117)*(.12+.88*saturate(c));
     // Beer-Lambert attenuation from the observer to this world-space sample.
     float transmitted=exp(-opticalDepth*stepSize*extinctionPerM);
     visibilitySum+=lit*rho*transmitted;
     // Pool mist in open, low ground only. Stop at visible geometry.
     if(moisture>.018 && pos.y<5.7 && interior<.99){
         float2 bank=(pos.xz-float2(5,-4))*float2(.116,.178);
         float water=exp2(-dot(bank,bank));
         float3 broad=float3(pos.xz*.024+drift,pos.y*.064);
         float plume=SAMPLE_TEXTURE3D_LOD(_VaporField,sampler_VaporField,broad,0).r;
         float curl=SAMPLE_TEXTURE3D_LOD(_VaporField,sampler_VaporField,broad*2.63+float3(.317-drift.x,.154,.271),0).r;
         float terrainY=SAMPLE_TEXTURE2D_LOD(_GlenHeight,sampler_GlenHeight,pos.xz/160+.5,0).r+_GlenBase;
         float floorY=max(terrainY,1.86*water);
         float clearance=pos.y-floorY;
         float eddy=SAMPLE_TEXTURE3D_LOD(_VaporField,sampler_VaporField,broad*5.71+float3(-drift.y,.15+plume*.065,drift.x),0).r;
         float field=.62*plume+.27*curl+.11*eddy;
         float pockets=smoothstep(.26,.64,field);
         float h=max(0,clearance-.12-.37*pockets);
         float pool=exp2(-h*(1.7+.71*(1-field)))*(.064+.86*pockets)*(.34+.94*water);
         float stream=exp2(-7.3*pow(abs(clearance-.38-.84*curl),2))*smoothstep(.37,.72,eddy+.26*(plume-.45));
         float layer=(pool+.22*stream)*smoothstep(2.7,8,t)*(1-interior);
         layer*=smoothstep(-.15,.11,clearance)*(1-smoothstep(4.2,5.7,pos.y));
         float weight=layer*exp2(-.023*veil*stepSize);
         veil+=weight;litVeil+=weight*lit;
     }
     opticalDepth+=rho*(1-.78*interior);
   }
   float3 key=lerp(float3(1,.87,.67),float3(1,.61,.29),gold);key=lerp(key,float3(.81,.874,.96),.73*_OrchardAir.z+.38*_OrchardAir.w);
   float density=_AirLight.x*stepSize*(1+.47*gold*(1-cloud));
   float scatter=1-exp2(-visibilitySum*density);
   float extinction=1-exp(-opticalDepth*stepSize*extinctionPerM);
   float3 fill=lerp(float3(.397,.482,.58),float3(.437,.398,.406),gold);fill=lerp(fill,float3(.54,.60,.65),.40*_OrchardAir.w);
   float shaft=smoothstep(.08,.70,visibilitySum/max(.001,opticalDepth))*(.18+.82*(1-cloud)+.38*cloudContrast);
   float3 light=key*phase*scatter*(1-.71*cloud)*(.10+.90*_GardenSky.x);
   light*=1+shaft*(.29*gold+.45*cloudContrast)*(1-.50*_AirLight.y);
   fill=lerp(fill,float3(.259,.376,.514),.29*(1-gold)*smoothstep(9,27,reach));
   light+=fill*extinction*(.68+.14*cloud);
   float mist=1-exp2(-veil*stepSize*.067*moisture);
   float illumination=litVeil/max(.001,veil);
   float3 pearl=lerp(float3(.278,.32,.381),float3(.835,.617,.429),illumination*(.52+.46*facing));
   pearl+=key*illumination*forward*.26; light=lerp(light,pearl,mist);
   extinction+=mist*(1-extinction);
   return half4(light,extinction);
 }
 ENDHLSL
 }
 }
}
