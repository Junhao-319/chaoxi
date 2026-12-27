Shader "Home/LinenShade" {
 Properties { _BaseMap("Weave",2D)="white"{} }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 float4 _InteriorFlux;
 struct Vertex {float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
 Vertex vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
   Vertex o;o.ws=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.ws);
   o.n=TransformObjectToWorldNormal(n);o.uv=uv;return o;
 }
 half4 frag(Vertex i):SV_Target{
   float3 n=normalize(i.n);float3 v=GetWorldSpaceNormalizeViewDir(i.ws);
   float day=saturate(_InteriorFlux.x*1.23);
   float fabric=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv*float2(20,7)).r;
   float fine=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv*float2(39,14)+float2(.13,.48)).r;
   float2 yarn=i.uv*float2(260,116); float detail=1-saturate(max(fwidth(yarn.x),fwidth(yarn.y))*.7); float fibers=(sin(2*PI*yarn.x)*sin(2*PI*yarn.y))*.038*detail; float linen=.79+.34*fabric+.10*fine+fibers;
   Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
   float direct=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
   float indirect=0.10+0.19*day+0.075*n.y*day;
   float3 ambient=max(indirect,SampleSH(n)*.53);
   float3 cloth=float3(.80,.697,.535);
   float3 lit=cloth*(ambient+day*sun.color*min(.32,.35*direct));
   // Subdued weave transmission rather than a uniform incandescent flat color.
   float upGradient=.69+.31*sin(PI*saturate(i.uv.y));
   float grazing=.62+.38*sqrt(saturate(abs(dot(n,v))));
   float3 glow=float3(.57,.35,.145)*upGradient*grazing;
   float emit=smoothstep(0,1,_InteriorFlux.y);
   return half4(linen*(lit+glow*emit),1);
 }
 ENDHLSL
 }
 }
}
